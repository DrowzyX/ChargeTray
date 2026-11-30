namespace ChargeTray;

// SONiX 2.4G keyboard family. Strictly scoped to the known 0C45:FDFD
// receiver + FF60:0061, 33-byte Input/Output HID interface.
// The 20 01 battery query is shared by verified SONiX keyboard models.
// A valid, checksummed reply is required; no charging flag is inferred.
internal sealed class SonixBatteryReader {
    private const string Prefix = @"\\?\hid#vid_0c45&pid_fdfd";
    private Task<(int? Percent, string Detail)>? _pending;
    private string[] _paths = [];
    private DateTime _next = DateTime.MinValue;
    private (int? Percent, string Detail) _last = (null, "нет проверенного ответа");

    internal async Task<(bool Found, int? Percent, string Detail)> Read(bool force) {
        var paths = RazerReceiver.PresentInterfaces(p =>
            p.Length > Prefix.Length &&
            p.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) &&
            p[Prefix.Length] is '&' or '#');
        if (!_paths.SequenceEqual(paths, StringComparer.OrdinalIgnoreCase)) {
            _paths = paths;
            _last = (null, "ресивер переподключён");
            _next = DateTime.MinValue;
        }
        if (paths.Length == 0) return (false, null, "нет ресивера");
        if (_pending is null && (force || DateTime.UtcNow >= _next))
            _pending = Task.Run(() => Query(paths));
        if (_pending is not null) {
            try {
                var response = await _pending.WaitAsync(TimeSpan.FromSeconds(2));
                _pending = null;
                if (!_paths.SequenceEqual(paths, StringComparer.OrdinalIgnoreCase))
                    return (true, null, "набор HID-интерфейсов изменился");
                _last = response;
                _next = DateTime.UtcNow.AddSeconds(response.Percent.HasValue ? 55 : 20);
            } catch (TimeoutException) {
                // A stuck driver must not spawn unbounded background probes.
                return (true, null, "таймаут HID; повторные запросы не накапливаются");
            } catch (Exception ex) {
                _pending = null;
                _last = (null, ex.GetType().Name);
                _next = DateTime.UtcNow.AddSeconds(25);
            }
        }
        return (true, _last.Percent, _last.Detail);
    }

    private static async Task<(int? Percent, string Detail)> Query(string[] paths) {
        foreach (var path in paths.Take(12)) {
            using var metadata = RazerReceiver.Open(path, 0);
            if (RazerReceiver.GetCaps(metadata) is not RazerReceiver.Caps caps ||
                caps.Page != 0xFF60 || caps.Usage != 0x0061 || caps.Input != 33 || caps.Output != 33)
                continue;
            using var handle = RazerReceiver.Open(path, 0xc0000000, overlapped: true);
            if (handle.IsInvalid) return (null, "FF60 найден, доступ к чтению/записи закрыт");
            try {
                using var stream = new FileStream(handle, FileAccess.ReadWrite, 1, isAsync: true);
                using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(850));
                byte[] buffer = new byte[caps.Input];
                // Arm input first; keep any keyboard events strictly out of diagnostics.
                var read = stream.ReadAsync(buffer.AsMemory(), timeout.Token);
                await stream.WriteAsync(AulaBatteryPacket.Query(caps.Output), timeout.Token);
                for (int i = 0; i < 6; i++) {
                    int received = await read;
                    if (received <= 0) break;
                    if (AulaBatteryPacket.Percent(buffer.AsSpan(0, received)) is int level)
                        return (level, "SONiX FF60 · проверенный ответ 20 01 (зарядка неизвестна)");
                    if (i < 5) read = stream.ReadAsync(buffer.AsMemory(), timeout.Token);
                }
                return (null, "SONiX FF60 · нет корректного ответа 20 01");
            } catch (OperationCanceledException) {
                return (null, "SONiX FF60 · таймаут ответа");
            } catch (IOException) {
                return (null, "SONiX FF60 · ошибка обмена");
            }
        }
        return (null, "нет совместимого FF60:0061 IN=33 OUT=33");
    }
}
