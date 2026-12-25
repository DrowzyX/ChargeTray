using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ChargeTray;

internal abstract class FeatureBatteryReader(string prefix) {
    private Task<(int? Percent, bool Charging, string Detail)>? _pending;
    private string[] _paths = [];
    private string[] _pendingPaths = [];
    private DateTime _next = DateTime.MinValue;
    private (int? Percent, bool Charging, string Detail) _last = (null, false, "ожидание ответа");

    internal async Task<(bool Found, int? Percent, bool Charging, string Detail)> Read(bool force) {
        var paths = RazerReceiver.PresentInterfaces(p => {
            return p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                p.Length > prefix.Length && p[prefix.Length] is '&' or '#';
        });
        if (!_paths.SequenceEqual(paths, StringComparer.OrdinalIgnoreCase)) {
            _paths = paths;
            _last = (null, false, "интерфейсы изменились");
            _next = DateTime.MinValue;
        }
        if (paths.Length == 0) return (false, null, false, "ресивер отключён");
        if (_pending is null && (force || DateTime.UtcNow >= _next)) {
            _pendingPaths = paths;
            _pending = Task.Run(() => QueryOnce(paths));
        }
        if (_pending is not null) {
            try {
                var response = await _pending.WaitAsync(TimeSpan.FromSeconds(2));
                _pending = null;
                if (!_pendingPaths.SequenceEqual(paths, StringComparer.OrdinalIgnoreCase))
                    return (true, null, false, "ресивер переподключён");
                _last = response;
                _next = DateTime.UtcNow.AddSeconds(response.Percent.HasValue ? 45 : 20);
            } catch (TimeoutException) {
                // A kernel driver can block synchronously. Do not start another worker.
                return (true, null, false, "таймаут драйвера; ожидание без накопления запросов");
            } catch (Exception ex) {
                _pending = null;
                _last = (null, false, ex.GetType().Name);
                _next = DateTime.UtcNow.AddSeconds(25);
            }
        }
        return (true, _last.Percent, _last.Charging, _last.Detail);
    }

    protected abstract (int? Percent, bool Charging, string Detail) QueryOnce(string[] paths);

    [DllImport("hid.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    protected static extern bool HidD_SetFeature(SafeFileHandle h, byte[] report, uint length);
    [DllImport("hid.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    protected static extern bool HidD_GetFeature(SafeFileHandle h, [In, Out] byte[] report, uint length);
}
