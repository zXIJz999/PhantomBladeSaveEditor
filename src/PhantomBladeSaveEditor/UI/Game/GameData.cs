using System.ComponentModel;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using PbSaveEditor.Save;

namespace PbSaveEditor;

public sealed partial class MainForm
{
    string? slot;
    readonly ComboBoxEdit slotCombo = new() { Width = 200, Visible = false };
    readonly Dictionary<string, JsonObject> stubs = new();

    const string PgCurrency = "Currency & Resources";
    const string PgAdd = "Add Items";
    const string PgOwned = "My Items";
    const string PgEquip = "Equipment";
    const string PgAbility = "Ability Training";
    const string PgBoss = "Boss Records";
    const string PgProgress = "Progress & World";

    JsonObject? Pick(JsonNode? root, params string[] path)
    {
        var n = root;
        foreach (var p in path) n = (n as JsonObject)?[p];
        return n as JsonObject;
    }

    Func<JsonObject?> Cur(params string[] path) => () => doc == null || slot == null ? null : Pick(doc.Root[slot], path);
    Func<JsonObject?> Orig(params string[] path) => () => doc == null || slot == null ? null : Pick(doc.Original[slot], path);

    SettingRow R(string page, string key, string label, string help, Kind kind, string[] path, double min = 0, double max = 2000000000, double step = 1, string[]? opts = null, string unit = "")
        => new(new Setting(key, page, label, help, kind, min, max, step, opts, unit), doc!, Touched, Cur(path), Orig(path));

    JsonObject? Inv() => doc == null || slot == null ? null : Pick(doc.Root[slot], "Inventory");

    static string Section(string cat) => cat switch { "items" => "InventoryInfos", "medicine" => "MedicineInfos", "accessories" => "AccessoryInfos", "phantom" => "ShaChiWeaponInfo", _ => "MainWeaponInfos" };

    JsonObject? Bag(string cat)
    {
        var inv = Inv();
        if (inv == null) return null;
        var sec = Section(cat);
        if (inv[sec] is not JsonObject o) { o = new JsonObject(); inv[sec] = o; }
        return o;
    }

    bool Owned(string cat, string id) => (Inv()?[Section(cat)] as JsonObject)?.ContainsKey(id) == true;

    static string Now() => DateTime.Now.ToString("yyyy.MM.dd-HH.mm.ss");

    JsonObject NewEntry(string cat, long n, long max)
    {
        var now = Now();
        return cat switch
        {
            "items" => new JsonObject { ["CurrentAmount"] = n, ["MaxAmount"] = max, ["FirstAddTime"] = now, ["DirtyTime"] = now, ["AcquiredCycle"] = 0 },
            "medicine" => new JsonObject { ["CurrentLevel"] = 0, ["AlreadyHasUIRedPoint"] = false, ["CurrentTime"] = 2, ["MaxTime"] = 2, ["BuffRemainTime"] = 0, ["DirtyTime"] = now, ["AcquiredCycle"] = 0 },
            "accessories" => new JsonObject { ["CurrentLevel"] = 0, ["DirtyTime"] = now, ["AcquiredCycle"] = 0, ["GrantedByEntitlement"] = false },
            _ => new JsonObject { ["DateTime"] = now, ["AlreadySnapSoul"] = 0, ["AcquiredCycle"] = 0, ["FirstAcquiredCycle"] = 0 },
        };
    }

    static long Num(JsonNode? n) => n is JsonValue v && v.TryGetValue<double>(out var d) ? (long)d : 0;

    static long StackMax(CatItem? it, long n) => Math.Max(n, it != null && ItemDb.Stackable(it.Group) ? 999 : 1);

    bool Give(CatItem it, int n)
    {
        var bag = Bag(it.Cat);
        if (bag == null) return false;
        if (it.Cat == "items")
        {
            if (bag[it.Id] is JsonObject e)
            {
                long total = Num(e["CurrentAmount"]) + n;
                e["CurrentAmount"] = total;
                e["MaxAmount"] = Math.Max(Num(e["MaxAmount"]), StackMax(it, total));
                e["DirtyTime"] = Now();
            }
            else bag[it.Id] = NewEntry("items", n, StackMax(it, n));
            return true;
        }
        if (bag.ContainsKey(it.Id)) return false;
        bag[it.Id] = NewEntry(it.Cat, 0, 0);
        if (it.Cat == "phantom" && Inv() is JsonObject pv)
        {
            if (pv["ShaqiWeapons"] is not JsonArray sa) pv["ShaqiWeapons"] = sa = new JsonArray();
            if (sa.Count < 2 && !sa.Any(x => x?.ToString() == it.Id)) sa.Add(it.Id);
        }
        return true;
    }
}
