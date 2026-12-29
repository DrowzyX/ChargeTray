using System.Runtime.InteropServices;

namespace ChargeTray;

internal sealed class AjazzBatteryReader() : FeatureBatteryReader(@"\\?\hid#vid_3151&pid_402d") {
    protected override (int? Percent, bool Charging, string Detail) QueryOnce(string[] paths) {
        string detail = "MI_02 не найден";
        foreach (var path in paths.Where(AjazzBatteryPacket.IsInterface)) {
            using var metadata = RazerReceiver.Open(path, 0);
            if (metadata.IsInvalid) {
                detail = $"MI_02: ошибка открытия Windows {Marshal.GetLastPInvokeError()}";
                continue;
            }
            if (RazerReceiver.GetCaps(metadata) is not RazerReceiver.Caps c) {
                detail = "MI_02: дескриптор недоступен";
                continue;
            }
            var product = RazerReceiver.Product(metadata);
            if (!AjazzBatteryPacket.Matches(product, c.Page, c.Usage, c.Input, c.Output, c.Feature)) {
                detail = string.IsNullOrWhiteSpace(product) ? "MI_02: имя устройства недоступно" :
                    "MI_02: имя или параметры HID не соответствуют AJAZZ 2.4G 8K";
                continue;
            }
            using var handle = RazerReceiver.Open(path, 0xc0000000);
            if (handle.IsInvalid)
                return (null, false, $"MI_02: ошибка доступа Windows {Marshal.GetLastPInvokeError()}. Закройте фирменную утилиту и повторите опрос.");
            byte[] request = AjazzBatteryPacket.Query();
            for (int attempt = 0; attempt < 3; attempt++) {
                if (attempt > 0) Thread.Sleep(100);
                if (!HidD_SetFeature(handle, request, (uint)request.Length)) {
                    detail = $"SetFeature: ошибка Windows {Marshal.GetLastPInvokeError()}";
                    continue;
                }
                Thread.Sleep(20);
                var reply = new byte[AjazzBatteryPacket.Length];
                if (!HidD_GetFeature(handle, reply, (uint)reply.Length)) {
                    detail = $"GetFeature: ошибка Windows {Marshal.GetLastPInvokeError()}";
                    continue;
                }
                if (AjazzBatteryPacket.Decode(reply) is int level)
                    return (level, false, $"MI_02 0xF7: мышь {level}% · состояние зарядки неизвестно");
                detail = AjazzBatteryPacket.Rejection(reply);
            }
            return (null, false, "MI_02 0xF7: " + detail);
        }
        return (null, false, detail);
    }
}
