using PbzSaveCrypto;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PbSaveEditor.Save;

public sealed class SaveDoc
{
    static readonly JsonSerializerOptions StrOpt = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    const long MaxSize = 8 * 1024 * 1024;

    public string Path { get; private set; } = "";
    public JsonObject Root { get; private set; } = new();
    public JsonObject Original { get; private set; } = new();
    public bool Framed { get; private set; }
    public bool Dirty { get; set; }
    public PbzArchive? Archive { get; private set; }
    public Dictionary<string, bool> EntryFramed { get; } = new();
    public List<string> Skipped { get; } = new();

    static JsonObject? ParseJson(byte[] plain, out bool framed)
    {
        framed = plain.Length >= 4 && BitConverter.ToUInt32(plain, 0) == (uint)(plain.Length - 4);
        var body = framed ? plain.AsSpan(4) : plain.AsSpan();
        int n = body.Length;
        while (n > 0 && body[n - 1] == 0) n--;
        if (n == 0 || body[0] != '{') return null;
        try { return JsonNode.Parse(Encoding.UTF8.GetString(body[..n]), null, new JsonDocumentOptions { AllowTrailingCommas = true }) as JsonObject; }
        catch (JsonException) { return null; }
    }

    static byte[] Frame(JsonObject o, bool framed)
    {
        var json = Encoding.UTF8.GetBytes(Write(o));
        var plain = new byte[(framed ? 4 : 0) + json.Length + 1];
        if (framed) BitConverter.GetBytes((uint)(json.Length + 1)).CopyTo(plain, 0);
        json.CopyTo(plain, framed ? 4 : 0);
        return plain;
    }

    static SaveDoc OpenArchive(string path, byte[] raw)
    {
        PbzArchive arc;
        try { arc = PbzArchive.Parse(raw); }
        catch (SaveFormatException) { throw; }
        catch (Exception) { throw new SaveFormatException("Save is damaged", "The save index could not be read."); }
        var root = new JsonObject();
        var doc = new SaveDoc { Path = path, Archive = arc };
        foreach (var e in arc.Entries)
        {
            try
            {
                var raw2 = Oodle.Decompress(arc.Unlock(e), (int)e.RawSize);
                var obj = ParseJson(raw2, out bool fr);
                if (obj == null) { doc.Skipped.Add(e.Name); continue; }
                root[e.Name] = obj;
                doc.EntryFramed[e.Name] = fr;
            }
            catch (SaveFormatException) { doc.Skipped.Add(e.Name); }
        }
        doc.Root = root;
        doc.Original = (JsonObject)root.DeepClone();
        return doc;
    }

    public static SaveDoc Open(string path)
    {
        if (Directory.Exists(path))
        {
            var hit = Directory.EnumerateFiles(path, "*.sav", SearchOption.AllDirectories).FirstOrDefault(f => !f.Contains("sce_sys"));
            if (hit == null) throw new SaveFormatException("No save found in that folder", "Open the folder that holds the decrypted save, or pick the .sav file itself (for example ue4savegame.dpx.sav).");
            path = hit;
        }
        var fi = new FileInfo(path);
        if (!fi.Exists) throw new SaveFormatException("File not found", "That file does not exist.");
        var name = fi.Name.ToLowerInvariant();
        if (fi.Length > MaxSize)
            throw new SaveFormatException("This is still an encrypted PS5 save", "That file is the encrypted PS5 save image. Decrypt it first with your save tool, then open the file inside it called ue4savegame.dpx.sav (or the other .sav files).");
        byte[] raw = File.ReadAllBytes(path);
        if (raw.Length >= 2 && raw[0] == 'P' && raw[1] == 'K')
            throw new SaveFormatException("This is a zip file", "Unzip it first, then open the .sav file inside the decrypted save folder.");
        if (raw.Length >= 4 && raw[0] == 0 && raw[1] == 'P' && raw[2] == 'S' && raw[3] == 'F')
            throw new SaveFormatException("This is not the save file", "That is the param.sfo info file. Open the .sav file instead.");
        if (!PbzContainer.HasMagic(raw))
            throw new SaveFormatException("Not a Phantom Blade save", "That file is not a decrypted Phantom Blade save. It should be a .sav file such as ue4savegame.dpx.sav that comes out of your save decrypt tool.");

        if (PbzArchive.IsArchive(raw)) return OpenArchive(path, raw);
        var plain = PbzContainer.Decrypt(raw);
        bool framed = plain.Length >= 4 && BitConverter.ToUInt32(plain, 0) == (uint)(plain.Length - 4);
        var body = framed ? plain.AsSpan(4) : plain.AsSpan();
        int n = body.Length;
        while (n > 0 && body[n - 1] == 0) n--;
        JsonNode? node;
        try { node = JsonNode.Parse(Encoding.UTF8.GetString(body[..n]), null, new JsonDocumentOptions { AllowTrailingCommas = true }); }
        catch (JsonException) { throw new SaveFormatException("Unknown save contents", "The save unlocked fine but its contents are not in a format this editor understands."); }
        if (node is not JsonObject obj) throw new SaveFormatException("Unknown save contents", "The save unlocked fine but its contents are not in a format this editor understands.");

        return new SaveDoc { Path = path, Root = obj, Original = (JsonObject)obj.DeepClone(), Framed = framed };
    }

    public byte[] Build()
    {
        if (Archive != null)
        {
            foreach (var e in Archive.Entries)
            {
                if (Root[e.Name] is not JsonObject o) continue;
                var ep = Frame(o, EntryFramed[e.Name]);
                e.RawSize = (uint)ep.Length;
                e.Packed = PbzContainer.Encrypt(Oodle.Store(ep));
            }
            var outBytes = Archive.Rebuild();
            PbzArchive.Parse(outBytes);
            return outBytes;
        }
        var json = Encoding.UTF8.GetBytes(Write(Root));
        byte[] plain;
        if (Framed)
        {
            plain = new byte[4 + json.Length + 1];
            BitConverter.GetBytes((uint)(json.Length + 1)).CopyTo(plain, 0);
            json.CopyTo(plain, 4);
        }
        else
        {
            plain = new byte[json.Length + 1];
            json.CopyTo(plain, 0);
        }
        var enc = PbzContainer.Encrypt(plain);
        if (!PbzContainer.Decrypt(enc).AsSpan().SequenceEqual(plain)) throw new InvalidOperationException("Self check failed, nothing was written.");
        return enc;
    }

    public void Save(string path)
    {
        var bytes = Build();
        if (File.Exists(path))
        {
            var bak = path + ".bak";
            if (!File.Exists(bak)) File.Copy(path, bak);
        }
        var tmp = path + ".tmp";
        File.WriteAllBytes(tmp, bytes);
        File.Move(tmp, path, true);
        Path = path;
        Original = (JsonObject)Root.DeepClone();
        Dirty = false;
    }

    public static string Write(JsonNode n)
    {
        var sb = new StringBuilder();
        Node(sb, n, 0);
        return sb.ToString();
    }

    static void Node(StringBuilder sb, JsonNode? n, int d)
    {
        switch (n)
        {
            case JsonObject o:
                if (o.Count == 0) { sb.Append("{}"); return; }
                sb.Append("{\n");
                int i = 0;
                foreach (var kv in o)
                {
                    sb.Append('\t', d + 1).Append(JsonSerializer.Serialize(kv.Key, StrOpt)).Append(": ");
                    Node(sb, kv.Value, d + 1);
                    sb.Append(++i < o.Count ? ",\n" : "\n");
                }
                sb.Append('\t', d).Append('}');
                break;
            case JsonArray a:
                if (a.Count == 0) { sb.Append("[]"); return; }
                sb.Append("[\n");
                for (int k = 0; k < a.Count; k++)
                {
                    sb.Append('\t', d + 1);
                    Node(sb, a[k], d + 1);
                    sb.Append(k + 1 < a.Count ? ",\n" : "\n");
                }
                sb.Append('\t', d).Append(']');
                break;
            case null:
                sb.Append("null");
                break;
            default:
                sb.Append(n.ToJsonString(StrOpt));
                break;
        }
    }

    public static JsonNode Num(double v)
    {
        v = (double)(float)v;
        return JsonNode.Parse(Fmt(v))!;
    }

    public static string Fmt(double v) => v.ToString("G17", CultureInfo.InvariantCulture);
}
