using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PbSaveEditor;

public sealed class DbItem
{
    [JsonPropertyName("n")] public string N { get; set; } = "";
    [JsonPropertyName("g")] public string G { get; set; } = "";
    [JsonPropertyName("d")] public string D { get; set; } = "";
}

public sealed record CatItem(string Cat, string Id, string Name, string Group, string Desc);

public static class ItemDb
{
    public static readonly string[] Cats = { "items", "weapons", "phantom", "medicine", "accessories" };

    public static readonly string[] GroupOrder =
    {
        "Currency & Ability Materials", "Weapon Upgrade Materials", "One-Handed Weapons", "Two-Handed Weapons", "Dual-Wield Weapons", "Phantom Edges", "Medicine", "Accessories",
        "Pages", "Books", "Memory Flowers", "Keys & Special Items", "Quest Items & Herbs", "Letters & Documents", "Other Items",
    };

    static readonly Dictionary<string, Dictionary<string, DbItem>> Data = Load();

    static Dictionary<string, Dictionary<string, DbItem>> Load()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("items_db.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, DbItem>>>(s)!;
    }

    public static string Name(string cat, string id) =>
        Data.TryGetValue(cat, out var m) && m.TryGetValue(id, out var n) ? n.N : Names.Pretty(id);

    public static CatItem? Get(string cat, string id) =>
        Data.TryGetValue(cat, out var m) && m.TryGetValue(id, out var n) ? new CatItem(cat, id, n.N, n.G, n.D) : null;

    public static bool Known(string cat, string id) => Data.TryGetValue(cat, out var m) && m.ContainsKey(id);

    public static IEnumerable<CatItem> All(string cat) =>
        (Data.TryGetValue(cat, out var m) ? m : new()).Select(kv => new CatItem(cat, kv.Key, kv.Value.N, kv.Value.G, kv.Value.D));

    public static IEnumerable<CatItem> Everything() => Cats.SelectMany(All);

    public static int GroupIndex(string g)
    {
        int i = Array.IndexOf(GroupOrder, g);
        return i < 0 ? 99 : i;
    }

    public static bool Stackable(string group) => group is "Currency & Ability Materials" or "Weapon Upgrade Materials" or "Other Items";
}
