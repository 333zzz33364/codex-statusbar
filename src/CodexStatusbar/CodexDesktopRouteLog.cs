using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CodexStatusbar;

internal sealed class CodexDesktopRouteLog(string root)
{
    private const int TailBytes = 768 * 1024;
    private static readonly Regex OwnerSync = new(
        @"^(?<time>\S+) info \[electron-message-handler\] IAB_LIFECYCLE received browser sidebar owner sync\b.*\bownerRoutePath=(?<path>\S+) windowId=[1-9][0-9]*$",
        RegexOptions.CultureInvariant);
    private readonly Dictionary<string, (long Length, DateTime CreationUtc, RouteEvent? Route)> _files = new();
    private uint _processId;
    private DateTimeOffset _nextPoll;
    private RouteEvent? _lastRoute;

    public RouteEvent? Poll(uint processId, DateTimeOffset now)
    {
        if (processId != _processId)
        {
            _files.Clear();
            _lastRoute = null;
            _nextPoll = default;
            _processId = processId;
        }

        if (processId == 0 || now < _nextPoll)
        {
            return _lastRoute;
        }

        _nextPoll = now.AddMilliseconds(600);
        try
        {
            using var process = Process.GetProcessById(checked((int)processId));
            var started = new DateTimeOffset(process.StartTime).ToUniversalTime();
            return _lastRoute = ReadRoute(processId, started, now);
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException
            or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return _lastRoute = null;
        }
    }

    internal RouteEvent? ReadRoute(uint processId, DateTimeOffset started, DateTimeOffset now)
    {
        RouteEvent? latest = null;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var today = now.UtcDateTime.Date;
        for (var day = today.AddDays(-1); day <= today; day = day.AddDays(1))
        {
            var directory = Path.Combine(root, day.ToString("yyyy", CultureInfo.InvariantCulture),
                day.ToString("MM", CultureInfo.InvariantCulture), day.ToString("dd", CultureInfo.InvariantCulture));
            if (!Directory.Exists(directory))
            {
                continue;
            }

            foreach (var path in Directory.EnumerateFiles(directory, $"codex-desktop-*-{processId}-t0-*.log"))
            {
                paths.Add(path);
                var route = ReadFile(path);
                if (route is { } candidate && candidate.Time >= started && candidate.Time <= now
                    && (latest is null || candidate.Time >= latest.Value.Time))
                {
                    latest = candidate;
                }
            }
        }

        foreach (var path in _files.Keys.Where(path => !paths.Contains(path)).ToArray())
        {
            _files.Remove(path);
        }

        return latest;
    }

    private RouteEvent? ReadFile(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = stream.Length;
        var creationUtc = File.GetCreationTimeUtc(path);
        if (_files.TryGetValue(path, out var cached) && length == cached.Length && creationUtc == cached.CreationUtc)
        {
            return cached.Route;
        }

        var start = Math.Max(0, length - TailBytes);
        stream.Position = start;
        using var reader = new StreamReader(stream);
        if (start > 0)
        {
            reader.ReadLine();
        }

        RouteEvent? latest = null;
        while (reader.ReadLine() is { } line)
        {
            latest = Parse(line) ?? latest;
        }

        // If the previous record merely moved outside the bounded tail, keep it. A file replacement
        // or an unobserved jump larger than the tail makes that older record unsafe to reuse.
        if (latest is null && creationUtc == cached.CreationUtc
            && length >= cached.Length && length - cached.Length <= TailBytes)
        {
            latest = cached.Route;
        }

        _files[path] = (length, creationUtc, latest);
        return latest;
    }

    internal static RouteEvent? Parse(string line)
    {
        if (!line.Contains("received browser sidebar owner sync", StringComparison.Ordinal))
        {
            return null;
        }

        var match = OwnerSync.Match(line);
        if (!match.Success || !DateTimeOffset.TryParse(match.Groups["time"].Value,
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time))
        {
            return null;
        }

        var path = match.Groups["path"].Value;
        const string prefix = "/local/";
        var threadId = path.StartsWith(prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(path.AsSpan(prefix.Length), "D", out var id)
            ? id.ToString("D")
            : null;
        return new RouteEvent(time, threadId);
    }

    internal readonly record struct RouteEvent(DateTimeOffset Time, string? ThreadId);
}
