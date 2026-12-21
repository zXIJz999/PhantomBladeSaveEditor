namespace PbzSaveCrypto;

// one decrypted piece of a save: the whole file for a plain save, one entry for an archive
public sealed class SavePart
{
    public string Name = "";
    public bool Framed = true;
    public byte[] Json = Array.Empty<byte>();

    // plaintext as the game stores it: [u32 length] + json + NUL
    public byte[] ToPlain()
    {
        var plain = new byte[(Framed ? 4 : 0) + Json.Length + 1];
        if (Framed) BitConverter.GetBytes((uint)(Json.Length + 1)).CopyTo(plain, 0);
        Json.CopyTo(plain, Framed ? 4 : 0);
        return plain;
    }

    public static SavePart FromPlain(string name, byte[] plain)
    {
        bool framed = plain.Length >= 4 && BitConverter.ToUInt32(plain, 0) == (uint)(plain.Length - 4);
        var body = framed ? plain.AsSpan(4) : plain.AsSpan();
        int n = body.Length;
        while (n > 0 && body[n - 1] == 0) n--;
        return new SavePart { Name = name, Framed = framed, Json = body[..n].ToArray() };
    }
}

public sealed class DecryptedSave
{
    public bool IsArchive;
    public List<SavePart> Parts = new();
}

public static class PbzSave
{
    public static bool IsPbz(byte[] file) => PbzContainer.HasMagic(file);

    public static DecryptedSave Decrypt(byte[] file)
    {
        if (!PbzContainer.HasMagic(file)) throw new SaveFormatException("Not a Phantom Blade save", "This file does not start with the Phantom Blade save header (PBZS).");
        var result = new DecryptedSave();
        if (PbzArchive.IsArchive(file))
        {
            result.IsArchive = true;
            var arc = PbzArchive.Parse(file);
            foreach (var e in arc.Entries)
                result.Parts.Add(SavePart.FromPlain(e.Name, Oodle.Decompress(arc.Unlock(e), (int)e.RawSize)));
        }
        else
        {
            result.Parts.Add(SavePart.FromPlain("save", PbzContainer.Decrypt(file)));
        }
        return result;
    }

    // template is the original file the parts came from. an archive needs it for the index and flags
    public static byte[] Encrypt(DecryptedSave save, byte[]? template = null)
    {
        if (!save.IsArchive) return PbzContainer.Encrypt(save.Parts[0].ToPlain());
        if (template == null || !PbzArchive.IsArchive(template))
            throw new SaveFormatException("Template needed", "An archive save has to be rebuilt from the original archive file.");
        var arc = PbzArchive.Parse(template);
        foreach (var e in arc.Entries)
        {
            var part = save.Parts.FirstOrDefault(p => p.Name == e.Name);
            if (part == null) continue;
            var plain = part.ToPlain();
            e.RawSize = (uint)plain.Length;
            e.Packed = PbzContainer.Encrypt(Oodle.Store(plain));
        }
        var rebuilt = arc.Rebuild();
        PbzArchive.Parse(rebuilt);
        return rebuilt;
    }
}
