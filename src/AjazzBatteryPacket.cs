namespace ChargeTray;

// Rongyuan receiver status layout (including Windows report ID).
// https://github.com/ahizechi/Battery/blob/main/src/drivers/rongyuan.cpp
internal static class AjazzBatteryPacket {
    internal const string Hardware = "3151:402D";
    internal const int Length = 65;
    internal static bool Matches(string? product, ushort page, ushort usage, ushort input, ushort output, ushort feature) =>
        string.Equals(product?.Trim(), "AJAZZ 2.4G 8K", StringComparison.OrdinalIgnoreCase) &&
        page == 0xFFFF && usage == 2 && input == 0 && output == 0 && feature == Length;

    internal static byte[] Query() {
        var request = new byte[Length];
        request[1] = 0xF7;
        return request;
    }

    // Byte 2 belongs to the keyboard. Offline slots can retain an old percentage.
    internal static int? Decode(ReadOnlySpan<byte> data) =>
        data.Length == Length && data[0] == 0 && data[1] <= 1 &&
        data[4] <= 1 && data[5] == 0 && data[6] <= 1 &&
        data[3] is >= 1 and <= 100 ? data[3] : null;
}
