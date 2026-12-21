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
    static void StyleGrid(GridView v)
    {
        v.OptionsView.ShowGroupPanel = false;
        v.OptionsView.ColumnAutoWidth = true;
        v.OptionsView.ShowIndicator = false;
        v.OptionsBehavior.EditorShowMode = DevExpress.Utils.EditorShowMode.MouseDown;
        v.OptionsFind.AlwaysVisible = true;
        v.OptionsFind.FindNullPrompt = "Search by name...";
        v.OptionsFind.ShowCloseButton = false;
        v.OptionsSelection.EnableAppearanceFocusedCell = false;
        v.OptionsView.AllowCellMerge = false;
        v.RowHeight = 26;
    }

    Control BuildAddGrid()
    {
        var data = new BindingList<CatRow>();
        foreach (var it in ItemDb.Everything().OrderBy(i => ItemDb.GroupIndex(i.Group)).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
        {
            string status = "";
            if (Owned(it.Cat, it.Id))
            {
                var e = (Inv()?[Section(it.Cat)] as JsonObject)?[it.Id] as JsonObject;
                status = it.Cat == "items" ? "You have " + Num(e?["CurrentAmount"]) : "You have this";
            }
            data.Add(new CatRow { Name = it.Name, Group = it.Group, Description = it.Desc, Status = status, Amount = ItemDb.Stackable(it.Group) ? 10 : 1, Cat = it.Cat, Id = it.Id });
        }

        var root = new PanelControl { BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0) };
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        grid.DataSource = data;
        StyleGrid(view);
        foreach (var f in new[] { "Pick", "Name", "Amount", "Status", "Description", "Group" }) view.Columns.AddField(f);
        var cPick = view.Columns[nameof(CatRow.Pick)]; cPick.Caption = "Add?"; cPick.Width = 50; cPick.MaxWidth = 70; cPick.VisibleIndex = 0;
        var cName = view.Columns[nameof(CatRow.Name)]; cName.Caption = "Name"; cName.Width = 260; cName.VisibleIndex = 1; cName.OptionsColumn.AllowEdit = false;
        var cAmt = view.Columns[nameof(CatRow.Amount)]; cAmt.Caption = "How many"; cAmt.Width = 90; cAmt.MaxWidth = 120; cAmt.VisibleIndex = 2;
        var cStat = view.Columns[nameof(CatRow.Status)]; cStat.Caption = "In your save"; cStat.Width = 110; cStat.MaxWidth = 160; cStat.VisibleIndex = 3; cStat.OptionsColumn.AllowEdit = false;
        var cDesc = view.Columns[nameof(CatRow.Description)]; cDesc.Caption = "What it is"; cDesc.Width = 420; cDesc.VisibleIndex = 4; cDesc.OptionsColumn.AllowEdit = false;
        var cGrp = view.Columns[nameof(CatRow.Group)]; cGrp.Caption = "Category"; cGrp.GroupIndex = 0; cGrp.SortMode = DevExpress.XtraGrid.ColumnSortMode.Custom; cGrp.OptionsColumn.AllowEdit = false;
        var spin = new DevExpress.XtraEditors.Repository.RepositoryItemSpinEdit { MinValue = 1, MaxValue = 2000000000, IsFloatValue = false };
        grid.RepositoryItems.Add(spin);
        cAmt.ColumnEdit = spin;
        view.CustomColumnSort += (_, e) =>
        {
            if (e.Column != cGrp) return;
            e.Result = ItemDb.GroupIndex(e.Value1?.ToString() ?? "") - ItemDb.GroupIndex(e.Value2?.ToString() ?? "");
            e.Handled = true;
        };

        var top = new PanelControl { Dock = DockStyle.Top, Height = 54, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(14, 8, 14, 8) };
        var cat = new ComboBoxEdit { Dock = DockStyle.Left, Width = 210 };
        cat.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        cat.Properties.Items.Add("All categories");
        foreach (var g in ItemDb.GroupOrder) cat.Properties.Items.Add(g);
        cat.SelectedIndex = 0;
        cat.SelectedIndexChanged += (_, _) =>
        {
            view.ActiveFilterString = cat.SelectedIndex <= 0 ? "" : "[Group] = '" + cat.Text.Replace("'", "''") + "'";
            view.ExpandAllGroups();
        };
        var all = Btn("Tick all", 80);
        var none = Btn("Untick all", 90);
        var amtAll = new SpinEdit { Dock = DockStyle.Left, Width = 80 };
        amtAll.Properties.MinValue = 1; amtAll.Properties.MaxValue = 2000000000; amtAll.Properties.IsFloatValue = false; amtAll.Value = 10;
        var setAmt = Btn("Set amount", 100);
        var add = new SimpleButton { Dock = DockStyle.Right, Width = 250, Text = "Add ticked items to my save" };
        add.Appearance.ForeColor = Accent;
        add.Appearance.Font = new Font(add.Appearance.Font, FontStyle.Bold);

        void Count() => add.Text = data.Count(r => r.Pick) is var n && n > 0 ? $"Add {n} ticked item{(n == 1 ? "" : "s")} to my save" : "Add ticked items to my save";
        IEnumerable<CatRow> Shown() { for (int i = 0; i < view.DataRowCount; i++) if (view.GetRow(i) is CatRow r) yield return r; }
        all.Click += (_, _) => { foreach (var r in Shown()) r.Pick = true; view.RefreshData(); Count(); };
        none.Click += (_, _) => { foreach (var r in data) r.Pick = false; view.RefreshData(); Count(); };
        setAmt.Click += (_, _) => { foreach (var r in data.Where(r => r.Pick)) r.Amount = (int)amtAll.Value; view.RefreshData(); };
        view.CellValueChanged += (_, e) => { if (e.Column == cPick) Count(); };
        view.RowCellClick += (_, e) =>
        {
            if (e.Column == cPick || e.RowHandle < 0) return;
            if (view.GetRow(e.RowHandle) is CatRow r && e.Column != cAmt) { r.Pick = !r.Pick; view.RefreshRow(e.RowHandle); Count(); }
        };
        add.Click += (_, _) =>
        {
            view.CloseEditor();
            var picked = data.Where(r => r.Pick).ToList();
            if (picked.Count == 0) { Say("Tick at least one item first.", true); return; }
            int added = 0, skipped = 0;
            foreach (var r in picked)
            {
                var it = ItemDb.Get(r.Cat, r.Id);
                if (it == null) continue;
                if (Give(it, Math.Max(1, r.Amount))) added++; else skipped++;
            }
            doc!.Dirty = true;
            var name = pfx + PgAdd;
            BuildPages();
            if (pages.TryGetValue(name, out var pg)) ShowPage(pg);
            Touched();
            Say($"Added {added} item{(added == 1 ? "" : "s")}." + (skipped > 0 ? $" {skipped} skipped because you already have them." : "") + " Press Save to keep it.");
        };

        top.Controls.Add(add);
        top.Controls.Add(setAmt); top.Controls.Add(Gap());
        top.Controls.Add(amtAll); top.Controls.Add(Gap());
        top.Controls.Add(none); top.Controls.Add(Gap());
        top.Controls.Add(all); top.Controls.Add(Gap());
        top.Controls.Add(cat);
        root.Controls.Add(grid);
        root.Controls.Add(top);
        grid.HandleCreated += (_, _) => view.ExpandAllGroups();
        grid.VisibleChanged += (_, _) => { if (grid.Visible) view.ExpandAllGroups(); };
        return root;
    }

    Control BuildOwnedGrid()
    {
        var data = new BindingList<OwnRow>();
        void Collect(string cat, string type, Func<string, JsonObject, (long a, long m)> read)
        {
            if (Inv()?[Section(cat)] is not JsonObject bag) return;
            foreach (var kv in bag)
            {
                if (kv.Value is not JsonObject e) continue;
                var it = ItemDb.Get(cat, kv.Key);
                var (a, m) = read(kv.Key, e);
                data.Add(new OwnRow { Name = it?.Name ?? Names.Pretty(kv.Key), Type = it?.Group ?? type, Amount = a, Max = m, Cat = cat, Id = kv.Key });
            }
        }
        Collect("items", "Items", (_, e) => (Num(e["CurrentAmount"]), Num(e["MaxAmount"])));
        Collect("weapons", "Main Weapons", (_, e) => (Num(e["AlreadySnapSoul"]), 0));
        Collect("phantom", "Phantom Edges", (_, e) => (Num(e["AlreadySnapSoul"]), 0));
        Collect("medicine", "Medicine", (_, e) => (Num(e["CurrentLevel"]), 0));
        Collect("accessories", "Accessories", (_, e) => (Num(e["CurrentLevel"]), 0));
        var ordered = data.OrderBy(r => ItemDb.GroupIndex(r.Type)).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        data.Clear();
        foreach (var r in ordered) data.Add(r);

        var root = new PanelControl { BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0) };
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        grid.DataSource = data;
        StyleGrid(view);
        foreach (var f in new[] { "Remove", "Name", "Amount", "Max", "Type" }) view.Columns.AddField(f);
        var cRem = view.Columns[nameof(OwnRow.Remove)]; cRem.Caption = "Remove?"; cRem.Width = 70; cRem.MaxWidth = 90; cRem.VisibleIndex = 0;
        var cName = view.Columns[nameof(OwnRow.Name)]; cName.Caption = "Name"; cName.Width = 300; cName.VisibleIndex = 1; cName.OptionsColumn.AllowEdit = false;
        var cAmt = view.Columns[nameof(OwnRow.Amount)]; cAmt.Caption = "Amount / Level"; cAmt.Width = 110; cAmt.VisibleIndex = 2;
        var cMax = view.Columns[nameof(OwnRow.Max)]; cMax.Caption = "Max you can carry"; cMax.Width = 130; cMax.VisibleIndex = 3;
        var cType = view.Columns[nameof(OwnRow.Type)]; cType.Caption = "Category"; cType.GroupIndex = 0; cType.SortMode = DevExpress.XtraGrid.ColumnSortMode.Custom; cType.OptionsColumn.AllowEdit = false;
        var spin = new DevExpress.XtraEditors.Repository.RepositoryItemSpinEdit { MinValue = 0, MaxValue = 2000000000, IsFloatValue = false };
        grid.RepositoryItems.Add(spin);
        cAmt.ColumnEdit = spin; cMax.ColumnEdit = spin;
        view.CustomColumnSort += (_, e) =>
        {
            if (e.Column != cType) return;
            e.Result = ItemDb.GroupIndex(e.Value1?.ToString() ?? "") - ItemDb.GroupIndex(e.Value2?.ToString() ?? "");
            e.Handled = true;
        };
        view.CustomRowCellEdit += (_, e) =>
        {
            if (e.Column == cMax && view.GetRow(e.RowHandle) is OwnRow r && r.Cat != "items") e.RepositoryItem = new DevExpress.XtraEditors.Repository.RepositoryItemTextEdit { ReadOnly = true, NullText = "" };
        };
        view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column == cMax && e.ListSourceRowIndex >= 0 && data[e.ListSourceRowIndex].Cat != "items") e.DisplayText = "";
        };
        view.ShowingEditor += (_, e) =>
        {
            if (view.FocusedColumn == cMax && view.GetFocusedRow() is OwnRow r && r.Cat != "items") e.Cancel = true;
        };
        view.CellValueChanged += (_, e) =>
        {
            if (e.Column == cRem || view.GetRow(e.RowHandle) is not OwnRow r) return;
            if (Bag(r.Cat)?[r.Id] is not JsonObject o) return;
            if (e.Column == cAmt) o[r.Cat switch { "items" => "CurrentAmount", "weapons" or "phantom" => "AlreadySnapSoul", _ => "CurrentLevel" }] = r.Amount;
            else if (e.Column == cMax && r.Cat == "items") o["MaxAmount"] = r.Max;
            doc!.Dirty = true;
            Touched();
        };

        var top = new PanelControl { Dock = DockStyle.Top, Height = 54, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(14, 8, 14, 8) };
        var rem = new SimpleButton { Dock = DockStyle.Right, Width = 230, Text = "Remove ticked items" };
        var hint = new LabelControl { Dock = DockStyle.Fill, Text = data.Count + " things in your save. Weapons show how much Soul is snapped, medicine and accessories show their level.", AutoSizeMode = LabelAutoSizeMode.None };
        hint.Appearance.ForeColor = Dim;
        hint.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        rem.Click += (_, _) =>
        {
            view.CloseEditor();
            var picked = data.Where(r => r.Remove).ToList();
            if (picked.Count == 0) { Say("Tick what you want to remove first.", true); return; }
            if (XtraMessageBox.Show(this, $"Remove {picked.Count} item{(picked.Count == 1 ? "" : "s")} from this save?", "Remove items", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (var r in picked)
            {
                Bag(r.Cat)?.Remove(r.Id);
                if (r.Cat == "phantom" && Inv()?["ShaqiWeapons"] is JsonArray sq) for (int i = sq.Count - 1; i >= 0; i--) if (sq[i]?.ToString() == r.Id) sq.RemoveAt(i);
                if (r.Cat == "weapons" && Inv()?["MainWeapons"] is JsonArray wa) for (int i = wa.Count - 1; i >= 0; i--) if (wa[i]?.ToString() == r.Id) wa.RemoveAt(i);
            }
            doc!.Dirty = true;
            var name = pfx + PgOwned;
            BuildPages();
            if (pages.TryGetValue(name, out var pg)) ShowPage(pg);
            Touched();
            Say($"Removed {picked.Count}. Press Save to keep it.");
        };
        var fix = new SimpleButton { Dock = DockStyle.Right, Width = 250, Text = "Fix gear (remove broken, unequip extras)" };
        fix.Click += (_, _) =>
        {
            int removed = 0;
            foreach (var cat in new[] { "weapons", "phantom", "accessories", "medicine" })
            {
                if (Bag(cat) is not JsonObject bag) continue;
                foreach (var k in bag.Select(kv => kv.Key).Where(k => !ItemDb.Known(cat, k)).ToList()) { bag.Remove(k); removed++; }
            }
            if (Inv() is JsonObject iv)
            {
                var mw = iv["MainWeaponInfos"] as JsonObject;
                var keep = mw?.ContainsKey("Tang") == true ? "Tang" : mw?.Select(kv => kv.Key).FirstOrDefault();
                iv["MainWeapons"] = keep == null ? new JsonArray() : new JsonArray(JsonValue.Create(keep));
                iv["CurrentWeaponIndex"] = 0;
                var sw = iv["ShaChiWeaponInfo"] as JsonObject;
                if (iv["ShaqiWeapons"] is JsonArray sq) for (int i = sq.Count - 1; i >= 0; i--) if (sq[i]?.ToString() is not { } id || sw?.ContainsKey(id) != true) sq.RemoveAt(i);
                var ai = iv["AccessoryInfos"] as JsonObject;
                if (iv["AccessoryIDs"] is JsonArray aa) for (int i = 0; i < aa.Count; i++) if (aa[i]?.ToString() is { } id && id != "None" && ai?.ContainsKey(id) != true) aa[i] = "None";
                if (iv["MedicineInfos"] is JsonObject mi)
                {
                    foreach (var f in new[] { "TopMedicine", "BottomMedicine" })
                        if (iv[f]?.ToString() is { } m && m != "None" && !mi.ContainsKey(m)) iv[f] = "None";
                }
            }
            doc!.Dirty = true;
            var name = pfx + PgOwned;
            BuildPages();
            if (pages.TryGetValue(name, out var pg)) ShowPage(pg);
            Touched();
            Say($"Removed {removed} broken item{(removed == 1 ? "" : "s")}. Only Sanguine is equipped now, everything else is just owned. Press Save to keep it.");
        };
        top.Controls.Add(fix); top.Controls.Add(Gap());
        top.Controls.Add(rem);
        top.Controls.Add(hint);
        root.Controls.Add(grid);
        root.Controls.Add(top);
        grid.HandleCreated += (_, _) => view.ExpandAllGroups();
        grid.VisibleChanged += (_, _) => { if (grid.Visible) view.ExpandAllGroups(); };
        return root;
    }
}
