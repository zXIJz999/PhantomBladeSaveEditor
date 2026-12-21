using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace PbzSaveCrypto;

public static unsafe class Oodle
{
    delegate int DecodeFn(byte* src, nuint srcLen, byte* dst, nuint dstLen);
    static DecodeFn? decode;
    const int Quantum = 0x40000;

    static DecodeFn Load()
    {
        if (decode != null) return decode;
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ooz.dll")!;
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        var bytes = ms.ToArray();
        var path = Path.Combine(Path.GetTempPath(), "pbz_ooz_" + Convert.ToHexString(SHA1.HashData(bytes))[..10] + ".dll");
        if (!File.Exists(path)) File.WriteAllBytes(path, bytes);
        var h = NativeLibrary.Load(path);
        decode = Marshal.GetDelegateForFunctionPointer<DecodeFn>(NativeLibrary.GetExport(h, "pbz_oodle_decompress"));
        return decode;
    }

    public static byte[] Decompress(byte[] src, int rawSize)
    {
        var f = Load();
        var dst = new byte[rawSize + 64];
        int r;
        fixed (byte* s = src) fixed (byte* d = dst) r = f(s, (nuint)src.Length, d, (nuint)rawSize);
        if (r < 0) throw new SaveFormatException("Save data could not be unpacked", "The compressed data inside the save is damaged or in an unknown format.");
        return dst.AsSpan(0, rawSize).ToArray();
    }

    public static byte[] Store(byte[] raw)
    {
        using var ms = new MemoryStream();
        for (int o = 0; o < raw.Length; o += Quantum)
        {
            int n = Math.Min(Quantum, raw.Length - o);
            ms.WriteByte(0xCC);
            ms.WriteByte(0x0A);
            ms.Write(raw, o, n);
        }
        return ms.ToArray();
    }
}
