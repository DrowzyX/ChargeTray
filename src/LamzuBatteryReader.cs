namespace ChargeTray;

// Read only the 373E:001E Maya X 8K's documented FFFF:0000 FEATURE=65.
// No DPI, RGB or device configuration commands are sent.
internal sealed class LamzuBatteryReader() : FeatureBatteryReader(@"\\?\hid#vid_373e&pid_001e") {
    protected override (int? Percent, bool Charging, string Detail) QueryOnce(string[] paths) {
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
}
