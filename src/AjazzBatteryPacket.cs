namespace ChargeTray;

// Rongyuan receiver status layout (including Windows report ID).
// https://github.com/ahizechi/Battery/blob/main/src/drivers/rongyuan.cpp
internal static class AjazzBatteryPacket {
    internal const string Hardware = "3151:402D";
    internal const int Length = 65;
    internal static bool IsInterface(string path) {
        const string prefix = @"\\?\hid#vid_3151&pid_402d&mi_02";
        return path.StartsWith(prefix + "#", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(prefix + "&col", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool Matches(string? product, ushort page, ushort usage, ushort input, ushort output, ushort feature) =>
        string.Equals(product?.Trim(), "AJAZZ 2.4G 8K", StringComparison.OrdinalIgnoreCase) &&
        page == 0xFFFF && usage == 2 && input == 0 && output == 0 && feature == Length;

    internal static Accessory Apply(Accessory card, int? percent, string detail) {
        if (!card.Key.Equals("community:" + Hardware, StringComparison.OrdinalIgnoreCase)) return card;
        if (percent is >= 1 and <= 100)
            return card with { Percent = percent, Via = "Донгл 2,4 ГГц · Rongyuan", Detail = detail };
        return card.HasCurrentReading ? card : card with { Detail = detail };
    }

    internal static byte[] Query() {
        var request = new byte[Length];
        request[1] = 0xF7;
        return request;
    }

    // Byte 2 belongs to the keyboard. Offline slots can retain an old percentage.
    // Byte 6 describes command readiness, not battery validity.
    internal static int? Decode(ReadOnlySpan<byte> data) =>
        Rejection(data) == "" ? data[3] : null;

    internal static string Rejection(ReadOnlySpan<byte> data) {
        if (data.Length != Length || data[0] != 0 || data[1] > 1)
            return "неожиданный формат ответа";
        if (data[2..7].IndexOfAnyExcept((byte)0) < 0)
            return "пустой ответ ресивера";
        if (data[5] != 0) return "мышь не в сети или спит. Подвигайте мышью и повторите опрос.";
        if (data[3] == 0) return "ресивер не сообщил уровень заряда мыши";
        return data[3] > 100 ? "уровень вне диапазона" : "";
    }
}
