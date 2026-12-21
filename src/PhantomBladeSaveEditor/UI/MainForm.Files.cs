using PbzSaveCrypto;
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
    void PickFile()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Open a decrypted Phantom Blade save",
            Filter = "Phantom Blade save (*.sav)|*.sav|All files (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) == DialogResult.OK) LoadFrom(dlg.FileName);
    }

    void PickFolder()
    {
        using var dlg = new FolderBrowserDialog { Description = "Pick the folder that holds your decrypted Phantom Blade saves", UseDescriptionForTitle = true };
        if (dlg.ShowDialog(this) == DialogResult.OK) LoadFrom(dlg.SelectedPath);
    }

    static string FriendlyName(string path)
    {
        var n = (Path.GetFileName(Path.GetDirectoryName(path)) + "|" + Path.GetFileName(path)).ToLowerInvariant();
        if (n.Contains("pbzsavegame") || n.StartsWith("|") && n.Contains("savegame")) return "Game Save";
        if (n.Contains("pbzshared")) return "Shared Settings";
        if (n.Contains("pbzlocal")) return "Local Settings";
        return Path.GetFileName(Path.GetDirectoryName(path)) is { Length: > 0 } d ? d : Path.GetFileName(path);
    }

    void LoadFrom(string path)
    {
        if (docs.Any(d => d.Dirty) && XtraMessageBox.Show(this, "You have changes that are not saved. Open another save anyway?", "Unsaved changes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var found = new List<SaveDoc>();
        var skipped = new List<string>();
        SaveFormatException? firstErr = null;
        var files = Directory.Exists(path)
            ? Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Where(f => !f.Contains("sce_sys") && !f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) && !f.EndsWith(".sfo", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f).ToList()
            : new List<string> { path };
        foreach (var f in files)
        {
            try { found.Add(SaveDoc.Open(f)); }
            catch (SaveFormatException ex) { firstErr ??= ex; if (f.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)) skipped.Add(Path.GetFileName(Path.GetDirectoryName(f)) + "\\" + Path.GetFileName(f)); }
            catch (Exception ex)
            {
                Say("Could not open: " + ex.Message, true);
                if (files.Count == 1) XtraMessageBox.Show(this, ex.Message, "Could not open the file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                skipped.Add(Path.GetFileName(f));
            }
        }
        if (found.Count == 0)
        {
            var ex = firstErr ?? new SaveFormatException("No save found in that folder", "Open the folder that holds your decrypted saves, or pick a save file.");
            welcomeError.Text = ex.Title + ". " + ex.Message;
            welcomeError.Visible = true;
            if (docs.Count == 0) ShowPage(welcome);
            Say(ex.Title, true);
            XtraMessageBox.Show(this, ex.Message, ex.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        found.Sort((a, b) => Order(a).CompareTo(Order(b)));
        docs.Clear();
        docs.AddRange(found);
        loadedFrom = path;
        welcomeError.Visible = false;
        try { BuildPages(); }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "PhantomBladeSaveEditor-error.log"), ex.ToString());
            Say("Could not build the pages: " + ex.Message, true);
            XtraMessageBox.Show(this, ex.ToString(), "Something went wrong", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        fileLbl.Text = path;
        saveAsBtn.Enabled = docs.Count == 1;
        Touched();
        var msg = docs.Count == 1 ? $"Opened. {CountValues(docs[0].Root)} values found. Change anything you like, then press Save." : $"Opened {docs.Count} saves. Change anything you like, then press Save.";
        if (skipped.Count > 0) msg += " Skipped: " + string.Join(", ", skipped) + ".";
        Say(msg);
    }

    static int Order(SaveDoc d) => FriendlyName(d.Path) switch { "Game Save" => 0, "Shared Settings" => 1, "Local Settings" => 2, _ => 3 };

    static int CountValues(JsonNode n) => n switch
    {
        JsonObject o => o.Sum(kv => kv.Value == null ? 1 : CountValues(kv.Value)),
        JsonArray a => a.Sum(x => x == null ? 1 : CountValues(x)),
        _ => 1,
    };
}
