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
    void BuildGamePages()
    {
        var slots = doc!.Root.Select(kv => kv.Key).Where(k => k.Contains("Save", StringComparison.OrdinalIgnoreCase) && !k.StartsWith("__")).ToList();
        if (slots.Count == 0) { slot = null; return; }
        slotCombo.Properties.Items.Clear();
        foreach (var s in slots) slotCombo.Properties.Items.Add(s);
        if (slot == null || !slots.Contains(slot))
        {
            var last = (doc.Root["__Advanced__"] as JsonObject)?["LastContinueSlot"]?.ToString();
            slot = last != null && slots.Contains(last) ? last : slots[0];
        }
        slotCombo.Visible = true;
        loading = true;
        slotCombo.SelectedItem = slot;
        loading = false;
        stubs.Clear();

        BuildCurrency();
        AddGridPage(PgAdd, "Tick everything you want, set how many, then press the Add button. Use the search box or the category list to narrow it down.", BuildAddGrid());
        AddGridPage(PgOwned, "Everything you already own. Change the numbers right in the table, or tick items and press Remove.", BuildOwnedGrid());
        BuildEquipment();
        BuildAbilities();
        BuildBosses();
        BuildProgress();
    }

    void BuildCurrency()
    {
        var res = new List<SettingRow>
        {
            R(PgCurrency, "Dust", "Remnant Dust", "The main currency. Spend it on upgrades and ability training.", Kind.Number, new[] { "Player" }),
        };
        foreach (var it in ItemDb.All("items").Where(i => i.Group == "Currency & Ability Materials").OrderBy(i => i.Name))
            res.Add(ItemRow(PgCurrency, it));
        res.Add(R(PgCurrency, "SpiritShadow", "Spirit Shadow", "", Kind.Number, new[] { "Player" }));
        res.Add(R(PgCurrency, "RemainingDays", "Days Remaining", "Story days left on the clock.", Kind.Number, new[] { "Player" }));
        res.Add(R(PgCurrency, "UltimateCharge", "Ultimate Charge", "Current charge of your ultimate.", Kind.Number, new[] { "Player" }, 0, 100000, 0.1));
        res.Add(R(PgCurrency, "UltimateChargeCount", "Ultimate Charges Stored", "", Kind.Number, new[] { "Player" }));
        res.Add(R(PgCurrency, "CurrentUltimateCharge", "Ultimate Charges Ready", "", Kind.Number, new[] { "Inventory" }));
        res.Add(R(PgCurrency, "MaxUltimateCharge", "Max Ultimate Charges", "", Kind.Number, new[] { "Inventory" }));
        AddPage(PgCurrency, "All your currencies. Remnant Dust and The Banyan's Heart are the two shown at the top of the ability screen.", res);
    }

    SettingRow ItemRow(string page, CatItem it)
    {
        var st = new Setting("CurrentAmount", page, it.Name, it.Desc, Kind.Number, 0, 2000000000, 1);
        return new SettingRow(st, doc!, Touched,
            () =>
            {
                var bag = Bag("items");
                if (bag == null) return null;
                if (bag[it.Id] is JsonObject e) return e;
                if (!stubs.TryGetValue(it.Id, out var s)) stubs[it.Id] = s = NewEntry("items", 0, 0);
                return s;
            },
            () => (Pick(doc!.Original[slot!], "Inventory", "InventoryInfos") as JsonObject)?[it.Id] as JsonObject ?? new JsonObject { ["CurrentAmount"] = 0 },
            e =>
            {
                var bag = Bag("items");
                if (bag == null) return;
                if (!bag.ContainsKey(it.Id) && Num(e["CurrentAmount"]) > 0) bag[it.Id] = e;
                if (!bag.ContainsKey(it.Id)) return;
                e["MaxAmount"] = Math.Max(Num(e["MaxAmount"]), StackMax(it, Num(e["CurrentAmount"])));
            });
    }

    void AddGridPage(string name, string sub, Control content)
    {
        var page = new DevExpress.XtraEditors.PanelControl { BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0) };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        page.Controls.Add(PageHeader(name, sub));
        pages[pfx + name] = page;
        AddHost(page);
        grp!.Elements.Add(new DevExpress.XtraBars.Navigation.AccordionControlElement { Text = name, Style = DevExpress.XtraBars.Navigation.ElementStyle.Item, Tag = pfx + name });
    }

    static SimpleButton Btn(string text, int w) => new() { Text = text, Width = w, Dock = DockStyle.Left };
    static PanelControl Gap() => new() { Dock = DockStyle.Left, Width = 8, BorderStyle = BorderStyles.NoBorder };

    void AddPage(string name, string sub, List<SettingRow> list, Func<Control?>? extra = null)
    {
        if (list.Count == 0) return;
        var page = MakePage(name, sub, list, extra?.Invoke());
        pages[pfx + name] = page;
        AddHost(page);
        grp!.Elements.Add(new DevExpress.XtraBars.Navigation.AccordionControlElement { Text = name, Style = DevExpress.XtraBars.Navigation.ElementStyle.Item, Tag = pfx + name });
        rows.AddRange(list);
    }
}
