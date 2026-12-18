namespace ChargeTray;

// LAMZU Aurora protocol for Maya X 8K dongle 373E:001E.
// 65-byte HID FEATURE, report ID 0, command 0x83.
// Source: https://github.com/maoleng/Wireless-Device-Battery-Monitor/blob/main/src/drivers/lamzu.cpp
internal static class LamzuBatteryPacket {
    internal const int Length = 65;
    internal static byte[] Query() {
        var request = new byte[Length];
        request[3] = 0x02;
        request[4] = 0x02;
        request[6] = 0x83;
        return request;
    }

    internal static (int Percent, bool Charging)? Decode(ReadOnlySpan<byte> report) {
        if (report.Length < 9 || report.Length > Length) return null;
        int offset;
        if (report.Length >= 9 && report[0] == 0 && report[1] == 0xA1 &&
            report[4] == 0x02 && report[6] == 0x83)
            offset = 1;
        else if (report[0] == 0xA1 && report[3] == 0x02 && report[5] == 0x83)
            offset = 0;
        else
            return null;
        int charging = report[offset + 6];
        int percent = report[offset + 7];
        // 0 on the wireless receiver means asleep or disconnected.
        if (charging is not (0 or 1) || percent is < 1 or > 100) return null;
        return (percent, charging == 1);
    }
}
