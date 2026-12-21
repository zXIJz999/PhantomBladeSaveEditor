using System.Text.Json.Nodes;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PbSaveEditor.Save;

namespace PbSaveEditor;

public sealed class SettingRow : PanelControl
{
    static readonly Color Accent = Color.FromArgb(255, 176, 66);
    static readonly Color Dim = Color.FromArgb(140, 146, 160);

    readonly Setting s;
    readonly SaveDoc doc;
    readonly Action changed;
    readonly Func<JsonObject?> cur;
    readonly Func<JsonObject?> orig;
    readonly Action<JsonObject>? attach;
    readonly PanelControl bar = new() { Dock = DockStyle.Left, Width = 3, BorderStyle = BorderStyles.NoBorder };
    readonly LabelControl title = new() { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Top, Height = 24 };
    readonly LabelControl help = new() { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
    readonly PanelControl editorHost = new() { Dock = DockStyle.Right, Width = 360, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0, 14, 16, 0) };
    bool busy;
    ToggleSwitch? toggle;
    SpinEdit? spin;
    TrackBarControl? track;
    ComboBoxEdit? combo;
    List<(string val, string text)> opts = new();

    public string Key => s.Key;
    public string SearchText => (s.Label + " " + s.Help + " " + s.Key).ToLowerInvariant();

    public SettingRow(Setting setting, SaveDoc document, Action onChanged, Func<JsonObject?>? current = null, Func<JsonObject?>? original = null, Action<JsonObject>? attach = null)
    {
        this.attach = attach;
        s = setting; doc = document; changed = onChanged;
        cur = current ?? (() => doc.Root);
        orig = original ?? (() => doc.Original);
        Dock = DockStyle.Top;
        Height = 66;
        BorderStyle = BorderStyles.NoBorder;
        Padding = new Padding(0, 6, 0, 0);

        title.Text = s.Label;
        title.Appearance.Font = new Font(title.Appearance.Font.FontFamily, 10.5f, FontStyle.Bold);
        title.Padding = new Padding(14, 4, 0, 0);
        help.Text = s.Help;
        help.Appearance.ForeColor = Dim;
        help.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        help.Padding = new Padding(14, 0, 0, 0);

        Controls.Add(help);
        Controls.Add(title);
        Controls.Add(editorHost);
        Controls.Add(bar);
        BuildEditor();
        Pull();
    }

    void BuildEditor()
    {
        switch (s.Kind)
        {
            case Kind.Toggle:
                toggle = new ToggleSwitch { Dock = DockStyle.Right, Width = 120 };
                toggle.Properties.OnText = "On";
                toggle.Properties.OffText = "Off";
                toggle.Toggled += (_, _) => { if (!busy) Push(toggle.IsOn ? JsonValue.Create(true) : JsonValue.Create(false)); };
                editorHost.Controls.Add(toggle);
                break;
            case Kind.Percent:
            case Kind.Number:
                bool pct = s.Kind == Kind.Percent;
                double scale = pct ? 100 : 1;
                spin = new SpinEdit { Dock = DockStyle.Right, Width = 150 };
                spin.Properties.MinValue = (decimal)(s.Min * scale);
                spin.Properties.MaxValue = (decimal)(s.Max * scale);
                spin.Properties.Increment = (decimal)(pct ? 1 : s.Step);
                spin.Properties.IsFloatValue = pct ? false : s.Step < 1;
                spin.Properties.Mask.EditMask = pct ? "n0" : (s.Step < 1 ? "n2" : "n0");
                spin.Properties.Mask.UseMaskAsDisplayFormat = true;
                if (pct) spin.Properties.Mask.EditMask = "n0";
                track = new TrackBarControl { Dock = DockStyle.Fill };
                track.Properties.Minimum = 0;
                track.Properties.Maximum = 1000;
                track.Properties.TickStyle = System.Windows.Forms.TickStyle.None;
                track.Properties.ShowLabels = false;
                track.Properties.LargeChange = 50;
                track.Properties.SmallChange = 5;
                track.Properties.AutoSize = false;
                track.Height = 30;
                double span = (s.Max - s.Min) * scale;
                track.EditValueChanged += (_, _) =>
                {
                    if (busy || track == null) return;
                    double v = s.Min * scale + track.Value / 1000.0 * span;
                    v = pct ? Math.Round(v) : (s.Step >= 1 ? Math.Round(v) : Math.Round(v / s.Step) * s.Step);
                    busy = true; spin.Value = (decimal)v; busy = false;
                    Push(MakeNum(v / scale));
                };
                spin.EditValueChanged += (_, _) =>
                {
                    if (busy) return;
                    double v = (double)spin.Value;
                    busy = true; SetTrack(v * 1.0 / scale); busy = false;
                    Push(MakeNum(v / scale));
                };
                var unit = new LabelControl { Dock = DockStyle.Right, AutoSizeMode = LabelAutoSizeMode.None, Width = pct ? 22 : (s.Unit.Length > 0 ? 40 : 4), Text = pct ? "%" : s.Unit };
                unit.Appearance.ForeColor = Dim;
                unit.Padding = new Padding(4, 4, 0, 0);
                if ((s.Max - s.Min) <= 1e6) editorHost.Controls.Add(track); else track = null;
                editorHost.Controls.Add(spin);
                editorHost.Controls.Add(unit);
                break;
            case Kind.Choice:
                opts = s.Options!.Select(o => { var i = o.IndexOf('='); return (o[..i], o[(i + 1)..]); }).ToList();
                combo = new ComboBoxEdit { Dock = DockStyle.Right, Width = 240 };
                combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
                foreach (var o in opts) combo.Properties.Items.Add(o.text);
                combo.SelectedIndexChanged += (_, _) =>
                {
                    if (busy || combo.SelectedIndex < 0 || combo.SelectedIndex >= opts.Count) return;
                    Push(JsonValue.Create(opts[combo.SelectedIndex].val));
                };
                editorHost.Controls.Add(combo);
                break;
            default:
                combo = new ComboBoxEdit { Dock = DockStyle.Right, Width = 240 };
                combo.Properties.TextEditStyle = TextEditStyles.Standard;
                foreach (var o in s.Options ?? Array.Empty<string>()) combo.Properties.Items.Add(o);
                combo.EditValueChanged += (_, _) => { if (!busy) Push(JsonValue.Create(combo.Text)); };
                editorHost.Controls.Add(combo);
                break;
        }
    }

    void SetTrack(double v)
    {
        if (track == null) return;
        double scale = s.Kind == Kind.Percent ? 100 : 1;
        double lo = s.Min * scale, hi = s.Max * scale;
        double t = hi > lo ? ((v * scale) - lo) / (hi - lo) * 1000 : 0;
        track.Value = (int)Math.Clamp(Math.Round(t), 0, 1000);
    }

    public void Add(Control c) => editorHost.Controls.Add(c);

    public static SettingRow ForUnknown(string key, JsonNode? value, SaveDoc doc, Action changed)
    {
        Setting st = value switch
        {
            JsonValue v when v.TryGetValue<bool>(out _) => new Setting(key, Catalog.Other, Names.Pretty(key), "", Kind.Toggle),
            JsonValue v when v.TryGetValue<double>(out _) => new Setting(key, Catalog.Other, Names.Pretty(key), "", Kind.Number, -1e9, 1e9, 1),
            _ => new Setting(key, Catalog.Other, Names.Pretty(key), "", Kind.Text),
        };
        return new SettingRow(st, doc, changed);
    }

    JsonNode MakeNum(double x) => s.Kind == Kind.Number && s.Step >= 1 ? JsonValue.Create((long)Math.Round(x)) : SaveDoc.Num(x);

    void Push(JsonNode? n)
    {
        if (cur() is JsonObject co) { co[s.Key] = n; attach?.Invoke(co); }
        doc.Dirty = true;
        Mark();
        changed();
    }

    bool IsModified()
    {
        var a = cur()?[s.Key]?.ToJsonString();
        var b = orig()?[s.Key]?.ToJsonString();
        return a != b;
    }

    void Mark()
    {
        bool m = IsModified();
        bar.BackColor = m ? Accent : Color.Transparent;
        bar.Visible = true;
        title.Appearance.ForeColor = m ? Accent : Color.Empty;
    }

    public void Pull()
    {
        busy = true;
        try
        {
            var n = cur()?[s.Key];
            switch (s.Kind)
            {
                case Kind.Toggle:
                    toggle!.IsOn = n is JsonValue b && b.TryGetValue<bool>(out var bv) && bv;
                    break;
                case Kind.Percent:
                case Kind.Number:
                    double v = n is JsonValue nv && nv.TryGetValue<double>(out var dv) ? dv : 0;
                    double scale = s.Kind == Kind.Percent ? 100 : 1;
                    double shown = Math.Round(v * scale, 4);
                    spin!.Properties.MaxValue = Math.Max(spin.Properties.MaxValue, (decimal)shown);
                    spin.Properties.MinValue = Math.Min(spin.Properties.MinValue, (decimal)shown);
                    spin.Value = (decimal)shown;
                    SetTrack(v);
                    break;
                case Kind.Choice:
                    var cur = n?.GetValue<string>() ?? "";
                    int idx = opts.FindIndex(o => o.val == cur);
                    if (idx < 0)
                    {
                        opts.Add((cur, cur + " (not recognised)"));
                        combo!.Properties.Items.Add(cur + " (not recognised)");
                        idx = opts.Count - 1;
                    }
                    combo!.SelectedIndex = idx;
                    break;
                default:
                    combo!.Text = n is JsonValue sv && sv.TryGetValue<string>(out var str) ? str : n?.ToJsonString() ?? "";
                    break;
            }
            Mark();
        }
        finally { busy = false; }
    }

    public void Revert()
    {
        var o = orig()?[s.Key];
        if (cur() is JsonObject co) co[s.Key] = o?.DeepClone();
        Pull();
    }
}
