using System.Security.Cryptography;

namespace PbzSaveCrypto;

// layer 1: "PBZS" 01 01 00 00 | iv[12] | tag[16] | aes-256-gcm ciphertext, no aad
public static class PbzContainer
{
    public static readonly byte[] Key = Convert.FromHexString("15a1fe0f55e0eb298e7c9461548351696a2a0700ed2d17ba1f871457e8f93e2d");
    public const int HeaderSize = 0x24;

    public static bool HasMagic(ReadOnlySpan<byte> d) => d.Length >= 4 && d[0] == 'P' && d[1] == 'B' && d[2] == 'Z' && d[3] == 'S';

    public static byte[] Decrypt(byte[] d)
    {
        if (!HasMagic(d)) throw new SaveFormatException("Not a Phantom Blade save", "This file does not start with the Phantom Blade save header.");
        if (d.Length < HeaderSize + 1) throw new SaveFormatException("Save is cut off", "The file is too short to be a complete save.");
        if (d[4] != 1 || d[5] != 1)
            throw new SaveFormatException("Unsupported save version", $"Save format {d[4]}.{d[5]} is not a plain container.");
        var iv = d.AsSpan(8, 12);
        var tag = d.AsSpan(0x14, 16);
        var ct = d.AsSpan(HeaderSize);
        var pt = new byte[ct.Length];
        try
        {
            using var gcm = new AesGcm(Key, 16);
            gcm.Decrypt(iv, ct, tag, pt);
        }
        catch (CryptographicException)
        {
            throw new SaveFormatException("Save could not be unlocked", "The save is damaged, or it was made by a game version with a different key.");
        }
        return pt;
    }

    public static byte[] Encrypt(byte[] plain)
    {
        var iv = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var ct = new byte[plain.Length];
        using (var gcm = new AesGcm(Key, 16)) gcm.Encrypt(iv, plain, ct, tag);
        var o = new byte[HeaderSize + ct.Length];
        o[0] = (byte)'P'; o[1] = (byte)'B'; o[2] = (byte)'Z'; o[3] = (byte)'S';
        o[4] = 1; o[5] = 1;
        iv.CopyTo(o, 8);
        tag.CopyTo(o, 0x14);
        ct.CopyTo(o, HeaderSize);
        return o;
    }
}
