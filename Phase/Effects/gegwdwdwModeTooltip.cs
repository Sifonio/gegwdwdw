using System;

namespace gegwdwdw;

internal static class SetBonusText
{
    // Заголовок Terraria остаётся на первой строке. Длина описания и язык могут меняться.
    internal static bool Split(string text, string spirit, out string mode, out string stats)
    {
        mode = stats = string.Empty;
        if (string.IsNullOrEmpty(spirit)) return false;
        text = text.Replace("\r\n", "\n");
        spirit = spirit.Replace("\r\n", "\n").TrimEnd();
        if (spirit.Length == 0) return false;
        int start = text.IndexOf(spirit, StringComparison.Ordinal);
        if (start < 0) return false;
        int end = start + spirit.Length;
        mode = text.Substring(0, end);
        stats = text.Substring(end).Trim();
        return true;
    }
}
