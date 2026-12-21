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

public sealed partial class MainForm : XtraForm
{
    static readonly Color Accent = Color.FromArgb(255, 176, 66);
    static readonly Color Bad = Color.FromArgb(255, 107, 107);
    static readonly Color Dim = Color.FromArgb(140, 146, 160);

    SaveDoc? doc;
    readonly List<SaveDoc> docs = new();
    string pfx = "";
    AccordionControlElement? grp;
    string? loadedFrom;
    Control? curPage;
    bool loading;

    readonly SimpleButton openBtn = new() { Text = "Open File", Width = 100 };
    readonly SimpleButton folderBtn = new() { Text = "Open Folder", Width = 110 };
    readonly SimpleButton saveBtn = new() { Text = "Save", Width = 90, Enabled = false };
    readonly SimpleButton saveAsBtn = new() { Text = "Save As", Width = 90, Enabled = false };
    readonly SimpleButton revertBtn = new() { Text = "Undo All Changes", Width = 140, Enabled = false };
    readonly LabelControl fileLbl = new() { AutoSizeMode = LabelAutoSizeMode.None };
    readonly LabelControl status = new() { AutoSizeMode = LabelAutoSizeMode.None };
    readonly AccordionControl nav = new();
    readonly PanelControl host = new();
    readonly PanelControl welcome = new();
    readonly LabelControl welcomeError = new() { AutoSizeMode = LabelAutoSizeMode.Vertical };
    readonly TreeList tree = new();
    readonly PanelControl treePage = new();
    readonly List<SettingRow> rows = new();
    readonly Dictionary<string, Control> pages = new();
    readonly RepositoryItemCheckEdit repoBool = new();
    readonly RepositoryItemSpinEdit repoNum = new();
    readonly RepositoryItemTextEdit repoText = new();

    public MainForm(string? startFile = null)
    {
        Text = "Phantom Blade Save Editor";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Size = new Size(1180, 800);
        MinimumSize = new Size(960, 580);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (_, e) => { if (e.Data?.GetData(DataFormats.FileDrop) is string[] f && f.Length > 0) LoadFrom(f[0]); };

        repoNum.IsFloatValue = true;
        repoNum.MinValue = -1000000000;
        repoNum.MaxValue = 1000000000;
        repoNum.Increment = 1;
        repoNum.Mask.EditMask = "g";
        repoNum.Mask.UseMaskAsDisplayFormat = true;

        BuildTop();
        BuildBody();
        BuildBottom();
        ShowPage(welcome);
        FormClosing += (_, e) =>
        {
            if (docs.Any(d => d.Dirty) && XtraMessageBox.Show(this, "You have changes that are not saved. Close anyway?", "Unsaved changes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                e.Cancel = true;
        };
        if (startFile != null) Shown += (_, _) => BeginInvoke(new Action(() => LoadFrom(startFile)));
    }

    void BuildTop()
    {
        var bar = new PanelControl { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12, 10, 12, 10), BorderStyle = BorderStyles.NoBorder };
        foreach (var b in new[] { folderBtn, openBtn, saveBtn, saveAsBtn, revertBtn }) b.Dock = DockStyle.Left;
        fileLbl.Dock = DockStyle.Fill;
        fileLbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        fileLbl.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisPath;
        fileLbl.Padding = new Padding(14, 0, 0, 0);
        fileLbl.Text = "No save open";
        bar.Controls.Add(fileLbl);
        slotCombo.Dock = DockStyle.Right;
        slotCombo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        slotCombo.SelectedIndexChanged += (_, _) => { if (!loading && slotCombo.SelectedItem is string s && s != slot) { slot = s; BuildPages(); } };
        bar.Controls.Add(slotCombo);
        PanelControl gap() => new() { Dock = DockStyle.Left, Width = 8, BorderStyle = BorderStyles.NoBorder };
        bar.Controls.Add(revertBtn); bar.Controls.Add(gap());
        bar.Controls.Add(saveAsBtn); bar.Controls.Add(gap());
        bar.Controls.Add(saveBtn); bar.Controls.Add(gap());
        bar.Controls.Add(openBtn); bar.Controls.Add(gap());
        bar.Controls.Add(folderBtn);
        Controls.Add(bar);
        openBtn.Click += (_, _) => PickFile();
        folderBtn.Click += (_, _) => PickFolder();
        saveBtn.Click += (_, _) => SaveCurrent(false);
        saveAsBtn.Click += (_, _) => SaveCurrent(true);
        revertBtn.Click += (_, _) => RevertAll();
    }

    void BuildBottom()
    {
        status.Dock = DockStyle.Bottom;
        status.Height = 30;
        status.Padding = new Padding(14, 0, 0, 0);
        status.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        Say("Click Open Save, or drag your decrypted save file into this window.");
        Controls.Add(status);
    }

    void BuildBody()
    {
        nav.Dock = DockStyle.Left;
        nav.Width = 230;
        nav.ViewType = AccordionControlViewType.HamburgerMenu;
        nav.OptionsMinimizing.AllowMinimizeMode = DevExpress.Utils.DefaultBoolean.False;
        nav.OptionsHamburgerMenu.DisplayMode = AccordionControlDisplayMode.Inline;
        nav.ElementClick += (_, e) => { if (e.Element.Tag is string k && pages.TryGetValue(k, out var p)) ShowPage(p); };

        host.Dock = DockStyle.Fill;
        host.BorderStyle = BorderStyles.NoBorder;
        host.Padding = new Padding(0);

        BuildWelcome();
        BuildTree();
        AddHost(welcome);
        AddHost(treePage);

        Controls.Add(host);
        Controls.Add(nav);
        host.BringToFront();
    }

    void AddHost(Control c)
    {
        c.Dock = DockStyle.Fill;
        c.Visible = false;
        host.Controls.Add(c);
    }

    void BuildWelcome()
    {
        welcome.BorderStyle = BorderStyles.NoBorder;
        welcome.Padding = new Padding(40, 30, 40, 30);

        var card = new PanelControl { Dock = DockStyle.Top, Height = 470, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0) };
        var h = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Top, Height = 46, Text = "Open your Phantom Blade save" };
        h.Appearance.Font = new Font(h.Appearance.Font.FontFamily, 20f, FontStyle.Bold);

        var body = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Top,
            Height = 330,
            AllowHtmlString = true,
            Text =
                "<size=12><b>What this editor needs</b></size>\r\n\r\n" +
                "<size=11>A <b>decrypted</b> save file ending in <b>.sav</b>, for example <b>ue4savegame.dpx.sav</b>.\r\n" +
                "On PS5 this is the file inside the decrypted save folder, such as <b>sdimg_PBZSharedSetting</b>.\r\n\r\n" +
                "<b>What it will not accept</b>\r\n" +
                "   \u2022  The encrypted PS5 save image (the big file starting with <b>sdimg_</b>)\r\n" +
                "   \u2022  A .zip file. Unzip it first.\r\n" +
                "   \u2022  param.sfo, keystone or any other helper file\r\n\r\n" +
                "<b>Good to know</b>\r\n" +
                "   \u2022  The first time you save, a backup copy named <b>.bak</b> is made next to your file.\r\n" +
                "   \u2022  Changed settings are highlighted in orange so you can see what you touched.\r\n" +
                "   \u2022  Put the saved file back into your PS5 save with your save tool and re-encrypt it.</size>",
        };
        body.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        welcomeError.Dock = DockStyle.Top;
        welcomeError.Appearance.ForeColor = Bad;
        welcomeError.Appearance.Font = new Font(welcomeError.Appearance.Font.FontFamily, 11f, FontStyle.Bold);
        welcomeError.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        welcomeError.Visible = false;
        welcomeError.Padding = new Padding(0, 8, 0, 0);

        card.Controls.Add(welcomeError);
        card.Controls.Add(body);
        card.Controls.Add(h);
        welcome.Controls.Add(card);
    }

    static Control PageHeader(string title, string sub)
    {
        var p = new PanelControl { Dock = DockStyle.Top, Height = 84, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(14, 14, 14, 0) };
        var t = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 36, Text = title.Replace("&", "&&") };
        t.Appearance.Font = new Font(t.Appearance.Font.FontFamily, 17f, FontStyle.Bold);
        var s = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Text = sub };
        s.Appearance.ForeColor = Dim;
        s.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        p.Controls.Add(s);
        p.Controls.Add(t);
        return p;
    }

    void ShowPage(Control page)
    {
        page.Visible = true;
        page.BringToFront();
        foreach (Control c in host.Controls) if (c != page) c.Visible = false;
        curPage = page;
        page.PerformLayout();
        page.Invalidate(true);
        page.Update();
    }

    void Say(string msg, bool bad = false)
    {
        status.Text = msg;
        status.Appearance.ForeColor = bad ? Bad : Color.Empty;
    }
}
