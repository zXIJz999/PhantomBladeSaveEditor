namespace PbzSaveCrypto;

// layer 2: "PBZS" 03 01 05 00 | u32 index length | encrypted index | encrypted entries

public sealed class ArchiveEntry
{
    public string Name = "";
    public byte[] Flags = new byte[2];
    public uint RawSize;
    public byte[] Packed = Array.Empty<byte>();
}

public sealed class PbzArchive
{
    public byte Version, Flags;
    public ushort Revision;
    public List<ArchiveEntry> Entries = new();

    public static bool IsArchive(byte[] d) => PbzContainer.HasMagic(d) && d.Length > 12 && d[4] == 3;

    public static PbzArchive Parse(byte[] d)
    {
        var a = new PbzArchive { Version = d[4], Flags = d[5], Revision = BitConverter.ToUInt16(d, 6) };
        int indexLen = (int)BitConverter.ToUInt32(d, 8);
        var index = PbzContainer.Decrypt(d.AsSpan(12, indexLen).ToArray());
        int dataStart = 12 + indexLen;
        int p = 12;
        while (p + 2 <= index.Length)
        {
            int nl = BitConverter.ToUInt16(index, p); p += 2;
            var e = new ArchiveEntry { Name = System.Text.Encoding.UTF8.GetString(index, p, nl) };
            p += nl;
            e.Flags = new[] { index[p], index[p + 1] }; p += 2;
            e.RawSize = BitConverter.ToUInt32(index, p); p += 4;
            uint off = BitConverter.ToUInt32(index, p); p += 4;
            uint len = BitConverter.ToUInt32(index, p); p += 4;
            e.Packed = d.AsSpan(dataStart + (int)off, (int)len).ToArray();
            a.Entries.Add(e);
        }
        return a;
    }

    public byte[] Unlock(ArchiveEntry e) => PbzContainer.Decrypt(e.Packed);

    public byte[] Rebuild()
    {
        var idx = new List<byte> { (byte)'P', (byte)'B', (byte)'Z', (byte)'S', Version, Flags };
        idx.AddRange(BitConverter.GetBytes(Revision));
        idx.AddRange(new byte[4]);
        uint off = 0;
        foreach (var e in Entries)
        {
            var nb = System.Text.Encoding.UTF8.GetBytes(e.Name);
            idx.AddRange(BitConverter.GetBytes((ushort)nb.Length));
            idx.AddRange(nb);
            idx.AddRange(e.Flags);
            idx.AddRange(BitConverter.GetBytes(e.RawSize));
            idx.AddRange(BitConverter.GetBytes(off));
            idx.AddRange(BitConverter.GetBytes((uint)e.Packed.Length));
            off += (uint)e.Packed.Length;
        }
        uint encLen = (uint)(0x24 + idx.Count);
        var arr = idx.ToArray();
        BitConverter.GetBytes(encLen).CopyTo(arr, 8);
        var encIdx = PbzContainer.Encrypt(arr);
        using var ms = new MemoryStream();
        ms.Write(new byte[] { (byte)'P', (byte)'B', (byte)'Z', (byte)'S', Version, Flags }, 0, 6);
        ms.Write(BitConverter.GetBytes(Revision));
        ms.Write(BitConverter.GetBytes((uint)encIdx.Length));
        ms.Write(encIdx);
        foreach (var e in Entries) ms.Write(e.Packed);
        return ms.ToArray();
    }
}
