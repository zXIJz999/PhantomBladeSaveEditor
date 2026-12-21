using System.Text.Json.Nodes;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraTreeList;
using DevExpress.XtraTreeList.Columns;
using DevExpress.XtraTreeList.Nodes;
using PbSaveEditor.Save;

namespace PbSaveEditor;

public sealed partial class MainForm
{
    void BuildTree()
    {
        treePage.BorderStyle = BorderStyles.NoBorder;
        treePage.Padding = new Padding(0);
        var head = PageHeader("Every Value", "Every single value in the save, including ones the other tabs do not show. Double click a value to change it.");
        tree.Dock = DockStyle.Fill;
        tree.OptionsView.ShowIndicator = false;
        tree.OptionsView.ShowHorzLines = true;
        tree.OptionsView.ShowVertLines = false;
        tree.OptionsBehavior.Editable = true;
        tree.OptionsSelection.EnableAppearanceFocusedCell = true;
        tree.Columns.Add(new TreeListColumn { Caption = "Setting", FieldName = "name", Visible = true, VisibleIndex = 0, Width = 340, OptionsColumn = { AllowEdit = false } });
        tree.Columns.Add(new TreeListColumn { Caption = "Value", FieldName = "value", Visible = true, VisibleIndex = 1, Width = 260 });
        tree.Columns.Add(new TreeListColumn { Caption = "Kind", FieldName = "kind", Visible = true, VisibleIndex = 2, Width = 110, OptionsColumn = { AllowEdit = false } });
        tree.CustomNodeCellEdit += (_, e) =>
        {
            if (e.Column.FieldName != "value" || e.Node.Tag is not JsonNode n) return;
            e.RepositoryItem = n is JsonValue v ? (v.TryGetValue<bool>(out bool _b) ? repoBool : v.TryGetValue<double>(out double _d) ? repoNum : repoText) : repoText;
        };
        tree.ShowingEditor += (_, e) => { if (tree.FocusedNode?.Tag is not JsonValue) e.Cancel = true; };
        tree.CellValueChanged += (_, e) =>
        {
            if (loading || e.Column.FieldName != "value" || e.Node.Tag is not JsonValue v || docs.Count == 0) return;
            var parent = v.Parent;
            JsonNode? nv = e.Value switch
            {
                bool b => JsonValue.Create(b),
                double or decimal or float or int or long => SaveDoc.Num(Convert.ToDouble(e.Value)),
                _ => JsonValue.Create(e.Value?.ToString() ?? ""),
            };
            if (parent is JsonObject po) { var key = po.First(kv => ReferenceEquals(kv.Value, v)).Key; po[key] = nv; }
            else if (parent is JsonArray pa) { int i = pa.IndexOf(v); pa[i] = nv; }
            e.Node.Tag = nv;
            foreach (var r in rows) r.Pull();
            Touched();
        };
        treePage.Controls.Add(tree);
        treePage.Controls.Add(head);
    }

    void BuildPages()
    {
        foreach (var p in pages.Values.ToList()) { if (p == treePage) continue; host.Controls.Remove(p); p.Dispose(); }
        pages.Clear();
        rows.Clear();
        nav.Elements.Clear();
        slotCombo.Visible = false;

        var known = new HashSet<string>(Catalog.All.Select(s => s.Key));
        for (int di = 0; di < docs.Count; di++)
        {
            doc = docs[di];
            pfx = di + ":";
            grp = new AccordionControlElement { Text = FriendlyName(doc.Path), Style = ElementStyle.Group, Expanded = true };
            nav.Elements.Add(grp);
            if (doc.Archive != null) { BuildGamePages(); continue; }
            foreach (var pg in Catalog.PageOrder)
            {
                var list = new List<SettingRow>();
                foreach (var s in Catalog.All.Where(s => s.Page == pg))
                    if (doc.Root.ContainsKey(s.Key)) list.Add(new SettingRow(s, doc, Touched));
                if (pg == Catalog.Other)
                    foreach (var kv in doc.Root)
                        if (!known.Contains(kv.Key) && (kv.Value is JsonValue)) list.Add(SettingRow.ForUnknown(kv.Key, kv.Value, doc, Touched));
                if (list.Count == 0) continue;
                var page = MakePage(pg, Catalog.PageHelp[pg], list);
                pages[pfx + pg] = page;
                AddHost(page);
                grp.Elements.Add(new AccordionControlElement { Text = pg, Style = ElementStyle.Item, Tag = pfx + pg });
                rows.AddRange(list);
            }
        }
        doc = docs.FirstOrDefault();

        pages["tree"] = treePage;
        nav.Elements.Add(new AccordionControlElement { Text = "Every Value", Style = ElementStyle.Item, Tag = "tree" });
        FillTree();
        var first = nav.Elements.SelectMany(e => e.Style == ElementStyle.Group ? e.Elements.ToList() : new List<AccordionControlElement> { e }).FirstOrDefault(e => e.Tag is string k && pages.ContainsKey(k));
        if (first != null) { ShowPage(pages[(string)first.Tag]); nav.SelectedElement = first; }
        host.PerformLayout();
        Refresh();
    }

    Control MakePage(string title, string sub, List<SettingRow> list, Control? extra = null)
    {
        var page = new PanelControl { BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0) };
        var scroll = new XtraScrollableControl { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 12) };
        for (int i = list.Count - 1; i >= 0; i--) scroll.Controls.Add(list[i]);
        page.Controls.Add(scroll);
        if (extra != null) page.Controls.Add(extra);
        page.Controls.Add(PageHeader(title, sub));
        return page;
    }

    void FillTree()
    {
        loading = true;
        tree.BeginUnboundLoad();
        tree.Nodes.Clear();
        void Add(TreeListNode? parent, string name, JsonNode? n)
        {
            switch (n)
            {
                case JsonObject o:
                    var on = tree.AppendNode(new object?[] { name, null, "Group" }, parent);
                    on.Tag = o;
                    foreach (var kv in o) Add(on, Names.Pretty(kv.Key), kv.Value);
                    break;
                case JsonArray a:
                    var an = tree.AppendNode(new object?[] { name, null, $"List ({a.Count})" }, parent);
                    an.Tag = a;
                    for (int i = 0; i < a.Count; i++) Add(an, $"Item {i + 1}", a[i]);
                    break;
                case JsonValue v:
                    object? shown; string kind;
                    if (v.TryGetValue<bool>(out var b)) { shown = b; kind = "Yes / No"; }
                    else if (v.TryGetValue<double>(out var d)) { shown = d; kind = "Number"; }
                    else { shown = v.ToString(); kind = "Text"; }
                    var ln = tree.AppendNode(new object?[] { name, shown, kind }, parent);
                    ln.Tag = v;
                    break;
                default:
                    var nn = tree.AppendNode(new object?[] { name, "(empty)", "Empty" }, parent);
                    nn.Tag = n;
                    break;
            }
        }
        foreach (var d in docs)
            if (docs.Count == 1) foreach (var kv in d.Root) Add(null, Names.Pretty(kv.Key), kv.Value);
            else Add(null, FriendlyName(d.Path), d.Root);
        tree.EndUnboundLoad();
        tree.ExpandAll();
        loading = false;
    }
}
