using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ChargeTray;

// Read only the 373E:001E Maya X 8K's documented FFFF:0000 FEATURE=65.
// No DPI, RGB or device configuration commands are sent.
internal sealed class LamzuBatteryReader {
    private Task<(int? Percent, bool Charging, string Detail)>? _pending;
    private string[] _paths = [];
    private string[] _pendingPaths = [];
    private DateTime _next = DateTime.MinValue;
    private (int? Percent, bool Charging, string Detail) _last = (null, false, "ожидание ответа");

    internal async Task<(bool Found, int? Percent, bool Charging, string Detail)> Read(bool force) {
        var paths = RazerReceiver.PresentInterfaces(p => {
            const string prefix = @"\\?\hid#vid_373e&pid_001e";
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

    private static (int? Percent, bool Charging, string Detail) QueryOnce(string[] paths) {
        foreach (var path in paths.Take(12)) {
            if (!path.Contains("&mi_02", StringComparison.OrdinalIgnoreCase)) continue;
            using var metadata = RazerReceiver.Open(path, 0);
            if (RazerReceiver.GetCaps(metadata) is not RazerReceiver.Caps caps ||
                caps.Page != 0xFFFF || caps.Usage != 0x0000 || caps.Feature != LamzuBatteryPacket.Length)
                continue;
            using var rw = RazerReceiver.Open(path, 0xc0000000);
            if (rw.IsInvalid) return (null, false, "нет доступа к LAMZU FEATURE");
            byte[] command = LamzuBatteryPacket.Query();
            if (!HidD_SetFeature(rw, command, (uint)command.Length))
                return (null, false, "LAMZU 0x83: запрос отклонён");
            Thread.Sleep(100);
            byte[] response = new byte[LamzuBatteryPacket.Length];
            if (!HidD_GetFeature(rw, response, (uint)response.Length))
                return (null, false, "LAMZU 0x83: драйвер не вернул ответ");
            if (LamzuBatteryPacket.Decode(response) is { } battery)
                return (battery.Percent, battery.Charging, battery.Percent + "% · Aurora 0x83");
            return (null, false, "LAMZU 0x83: неподтверждённый или пустой ответ");
        }
        return (null, false, "нет FFFF:0000 FEATURE=65 на MI_02");
    }

    [DllImport("hid.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_SetFeature(SafeFileHandle h, byte[] report, uint length);
    [DllImport("hid.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_GetFeature(SafeFileHandle h, [In, Out] byte[] report, uint length);
}
