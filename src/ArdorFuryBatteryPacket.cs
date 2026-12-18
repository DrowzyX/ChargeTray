namespace ChargeTray;

// ARDOR Fury V2 passive 1D57:FA60 reports on 000A:0000 IN=5.
// No command is sent to the device.
// Real-captured tiers: 03 00 40 33 07 -> 50%; 03 00 40 73 08 -> 75%.
// 25 and 100 tiers are reported by vendor decoding and user validation.
// Reference: https://github.com/maoleng/Wireless-Device-Battery-Monitor/blob/main/docs/ardor_fury_v2.md
internal static class ArdorFuryBatteryPacket {
    internal static int? Percent(ReadOnlySpan<byte> report) {
        if (report.Length != 5 || report[0] != 0x03 || report[1] != 0 ||
            report[2] != 0x40 || (report[3] & 0x0F) != 0x03)
            return null;
        return (report[3] >> 4) switch {
            1 => 25, 3 => 50, 7 => 75, 15 => 100, _ => null
        };
    }
}
