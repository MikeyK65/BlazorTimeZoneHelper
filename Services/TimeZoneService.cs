using BlazorTimeZoneHelper.Models;

namespace BlazorTimeZoneHelper.Services;

public class TimeZoneService
{
    private const string SELECTED_TIMEZONES_KEY = "timeZoneHelper_selectedTimezones";
    private const string DISPLAY_MODE_KEY = "timeZoneHelper_displayMode";

    public enum DisplayMode
    {
        Grid,
        List,
        Compact
    }

    private readonly List<(string Id, string DisplayName)> _availableTimeZones;
    private readonly LocalStorageService _localStorage;

    // In-memory storage for selected timezones and display preferences
    private HashSet<string> _selectedTimeZoneIds = new();
    private DisplayMode _displayMode = DisplayMode.Grid;
    private bool _isInitialized = false;

    public TimeZoneService(LocalStorageService localStorage)
    {
        _localStorage = localStorage;
        
        // Load all time zones the runtime knows. In the browser these use IANA IDs, e.g. "Europe/London".
        _availableTimeZones = TimeZoneInfo.GetSystemTimeZones()
            .Where(tz => tz.Id.Contains('/') && !tz.Id.StartsWith("Etc/", StringComparison.Ordinal))
            .OrderBy(tz => tz.BaseUtcOffset).ThenBy(tz => tz.Id, StringComparer.Ordinal)
            .Select(tz => (tz.Id, Describe(tz)))
            .ToList();

        // Default: select initial timezones (will be overridden by LoadSettingsAsync if available)
        _selectedTimeZoneIds = new HashSet<string>(new[]
        {
            LondonTimeZoneId,
            "America/New_York",
            "Europe/Madrid",
            "Australia/Sydney",
            "Europe/Warsaw",
            "Asia/Kolkata"
        });
    }

    /// <summary>The reference time zone for the time picker.</summary>
    public const string LondonTimeZoneId = "Europe/London";

    /// <summary>"(UTC+05:30) Asia/Kolkata": the standard offset plus the IANA ID, which names a city people can search for.</summary>
    private static string Describe(TimeZoneInfo tz)
    {
        var offset = tz.BaseUtcOffset;
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        return $"(UTC{sign}{offset.Duration():hh\\:mm}) {tz.Id.Replace('_', ' ')}";
    }

    /// <summary>Settings saved by the old server version used Windows IDs ("GMT Standard Time"); convert them.</summary>
    private string? Normalise(string id)
    {
        if (_availableTimeZones.Any(tz => tz.Id == id))
            return id;
        return TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var iana) && _availableTimeZones.Any(tz => tz.Id == iana)
            ? iana
            : null;
    }

    public async Task InitializeAsync()
    {
        if (_isInitialized)
            return;

        await LoadSettingsAsync();
        _isInitialized = true;
    }

    private async Task LoadSettingsAsync()
    {
        // Load selected timezones
        var savedTimeZones = await _localStorage.GetItemAsync<List<string>>(SELECTED_TIMEZONES_KEY);
        if (savedTimeZones != null && savedTimeZones.Any())
        {
            var ids = savedTimeZones.Select(Normalise).OfType<string>().ToHashSet();
            if (ids.Count > 0)
                _selectedTimeZoneIds = ids;
        }

        // Load display mode
        var savedMode = await _localStorage.GetItemAsync<string>(DISPLAY_MODE_KEY);
        if (!string.IsNullOrEmpty(savedMode) && Enum.TryParse<DisplayMode>(savedMode, out var mode))
        {
            _displayMode = mode;
        }
    }

    public List<(string Id, string DisplayName)> GetAvailableTimeZones()
    {
        return _availableTimeZones;
    }

    public List<string> GetSelectedTimeZoneIds()
    {
        return _selectedTimeZoneIds.ToList();
    }

    public async Task SetSelectedTimeZonesAsync(IEnumerable<string> timeZoneIds)
    {
        _selectedTimeZoneIds = new HashSet<string>(timeZoneIds);
        await _localStorage.SetItemAsync(SELECTED_TIMEZONES_KEY, _selectedTimeZoneIds.ToList());
    }

    public DisplayMode GetDisplayMode()
    {
        return _displayMode;
    }

    public async Task SetDisplayModeAsync(DisplayMode mode)
    {
        _displayMode = mode;
        await _localStorage.SetItemAsync(DISPLAY_MODE_KEY, mode.ToString());
    }

    public List<TimeZoneDisplayModel> GetTimeZonesForReference(DateTime referenceTime, string referenceTimeZoneId)
    {
        var results = new List<TimeZoneDisplayModel>();
        
        // Get the reference timezone info
        TimeZoneInfo referenceTimeZone;
        try
        {
            referenceTimeZone = TimeZoneInfo.FindSystemTimeZoneById(referenceTimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            // Fallback to UTC if timezone not found
            referenceTimeZone = TimeZoneInfo.Utc;
        }

        // Convert reference time to UTC first (assumes referenceTime is in the reference timezone)
        DateTimeOffset referenceDto = new DateTimeOffset(
            DateTime.SpecifyKind(referenceTime, DateTimeKind.Unspecified),
            referenceTimeZone.GetUtcOffset(referenceTime)
        );
        DateTimeOffset utcTime = referenceDto.ToUniversalTime();

        // Convert to each selected timezone
        foreach (var (tzId, displayName) in _availableTimeZones)
        {
            // Only include if selected
            if (!_selectedTimeZoneIds.Contains(tzId))
                continue;

            try
            {
                var targetTz = TimeZoneInfo.FindSystemTimeZoneById(tzId);
                var targetTime = TimeZoneInfo.ConvertTime(utcTime, targetTz);
                
                var isWithinWorkingHours = IsWithinWorkingHours(targetTime.DateTime);

                results.Add(new TimeZoneDisplayModel
                {
                    TimeZoneId = tzId,
                    DisplayName = displayName,
                    CurrentTime = targetTime.DateTime,
                    IsWithinWorkingHours = isWithinWorkingHours,
                    TimeZoneInfo = targetTz
                });
            }
            catch (TimeZoneNotFoundException)
            {
                // Skip timezones that can't be found
                continue;
            }
        }

        return results;
    }

    public DateTime GetDefaultLondonTime()
    {
        // Get current date and time in London timezone
        var londonTz = TimeZoneInfo.FindSystemTimeZoneById(LondonTimeZoneId);
        var nowUtc = DateTime.UtcNow;
        var nowLondon = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, londonTz);
        
        // Return the current time in London (not hardcoded to 9 AM)
        return new DateTime(
            nowLondon.Year,
            nowLondon.Month,
            nowLondon.Day,
            nowLondon.Hour,
            nowLondon.Minute,
            nowLondon.Second,
            DateTimeKind.Unspecified
        );
    }

    private bool IsWithinWorkingHours(DateTime time)
    {
        // Working hours: 9 AM to 5 PM (17:00)
        var hour = time.Hour;
        return hour >= 9 && hour < 17;
    }

    public string FormatTimeWithOffset(DateTime time, TimeZoneInfo timeZone)
    {
        var offset = timeZone.GetUtcOffset(time);
        var offsetString = $"UTC{(offset.TotalHours >= 0 ? "+" : "")}{offset.TotalHours:0.##}";
        
        return $"{time:hh:mm tt} ({offsetString})";
    }
}
