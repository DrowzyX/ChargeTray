namespace ChargeTray;

internal sealed class AjazzBatteryReader() : FeatureBatteryReader(@"\\?\hid#vid_3151&pid_402d") {
    protected override (int? Percent, bool Charging, string Detail) QueryOnce(string[] paths) {
        foreach (var path in paths) {
            if (!path.Contains("&mi_02#", StringComparison.OrdinalIgnoreCase)) continue;
            using var metadata = RazerReceiver.Open(path, 0);
            if (RazerReceiver.GetCaps(metadata) is not RazerReceiver.Caps c ||
                !AjazzBatteryPacket.Matches(RazerReceiver.Product(metadata), c.Page, c.Usage, c.Input, c.Output, c.Feature))
                continue;
            using var handle = RazerReceiver.Open(path, 0xc0000000);
            if (handle.IsInvalid) return (null, false, "MI_02: нет доступа к FEATURE");
            byte[] request = AjazzBatteryPacket.Query();
            for (int attempt = 0; attempt < 3; attempt++) {
                if (attempt > 0) Thread.Sleep(100);
                if (!HidD_SetFeature(handle, request, (uint)request.Length))
                    return (null, false, "0xF7: запрос статуса отклонён");
                Thread.Sleep(20);
                var reply = new byte[AjazzBatteryPacket.Length];
                if (!HidD_GetFeature(handle, reply, (uint)reply.Length)) continue;
                if (AjazzBatteryPacket.Decode(reply) is int level)
                    return (level, false, $"0xF7: мышь {level}% · состояние зарядки неизвестно");
                if (reply[5] == 1) return (null, false, "0xF7: мышь не в сети или спит");
            }
            return (null, false, "0xF7: нет подтверждённого уровня заряда");
        }
        return (null, false, "профиль AJAZZ MI_02 FFFF:0002 FEATURE=65 не подтверждён");
    }
}
