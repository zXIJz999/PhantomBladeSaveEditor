using System.Text;

namespace PbSaveEditor;

public static class Names
{
    public static string Pretty(string key)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < key.Length; i++)
        {
            char c = key[i];
            if (c == '_' || c == '-') { sb.Append(' '); continue; }
            if (i > 0 && char.IsUpper(c) && key[i - 1] != '_' && (char.IsLower(key[i - 1]) || char.IsDigit(key[i - 1]) || (char.IsUpper(key[i - 1]) && i + 1 < key.Length && char.IsLower(key[i + 1]))))
                sb.Append(' ');
            sb.Append(c);
        }
        var s = sb.ToString().Trim();
        return s.Length == 0 ? key : char.ToUpperInvariant(s[0]) + s[1..];
    }
}
