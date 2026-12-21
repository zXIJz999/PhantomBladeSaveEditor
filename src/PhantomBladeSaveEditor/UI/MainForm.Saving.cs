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
    void ShowImportHelp(string outDir, List<string> dirs)
    {
        var msg = "YOUR EDITS ARE SAVED, BUT NOT ON YOUR PS5 YET.\n\n" +
            "The game will not see them until you put them back with GarlicMgr:\n\n" +
            "1.  Close the game on your PS5 completely.\n" +
            "2.  In GarlicMgr, choose Import.\n" +
            "3.  Pick ONE save folder from the list below, not the big folder around them.\n" +
            "     GarlicMgr only accepts a single save folder at a time.\n" +
            "4.  Repeat for each save you changed.\n\n" +
            "Save folders:\n    " + string.Join("\n    ", dirs) + "\n\n" +
            "They are in:\n" + outDir + "\n\n" +
            "Open that folder now?";
        if (XtraMessageBox.Show(this, msg, "Read this: now import it with GarlicMgr", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            System.Diagnostics.Process.Start("explorer.exe", "\"" + outDir + "\"");
    }

    string? ExportReady()
    {
        var dirs = docs.Select(d => Path.GetDirectoryName(d.Path)!).Where(d => Directory.Exists(Path.Combine(d, "sce_sys"))).Distinct().ToList();
        if (dirs.Count == 0) return null;
        var root = loadedFrom != null && Directory.Exists(loadedFrom) ? loadedFrom.TrimEnd('\\', '/') : Path.GetDirectoryName(dirs[0])!;
        var outRoot = root + "_READY_FOR_GARLIC";
        if (Directory.Exists(outRoot)) Directory.Delete(outRoot, true);
        foreach (var d in dirs)
        {
            var dest = Path.Combine(outRoot, Path.GetFileName(d));
            foreach (var f in Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
            {
                if (f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase)) continue;
                var to = Path.Combine(dest, Path.GetRelativePath(d, f));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(f, to, true);
            }
        }
        return outRoot;
    }

    static int ChangeCount(SaveDoc d)
    {
        int n = 0;
        foreach (var kv in d.Root)
            if (kv.Value?.ToJsonString() != d.Original[kv.Key]?.ToJsonString()) n++;
        return n;
    }

    void Touched()
    {
        if (docs.Count == 0) return;
        int n = 0;
        foreach (var d in docs) { int c = ChangeCount(d); d.Dirty = c > 0; n += c; }
        saveBtn.Enabled = n > 0;
        revertBtn.Enabled = n > 0;
        Say(n == 0 ? "No changes yet." : $"{n} setting{(n == 1 ? "" : "s")} changed. Press Save to write them to the file.");
    }

    void RevertAll()
    {
        foreach (var d in docs)
            foreach (var kv in d.Original) d.Root[kv.Key] = kv.Value?.DeepClone();
        foreach (var r in rows) r.Pull();
        FillTree();
        Touched();
    }

    void SaveCurrent(bool asNew)
    {
        if (docs.Count == 0) return;
        string? target = null;
        if (asNew)
        {
            var d0 = docs[0];
            using var dlg = new SaveFileDialog { Title = "Save as", Filter = "Phantom Blade save (*.sav)|*.sav|All files (*.*)|*.*", FileName = Path.GetFileName(d0.Path), InitialDirectory = Path.GetDirectoryName(d0.Path) };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            target = dlg.FileName;
        }
        try
        {
            var saved = new List<string>();
            foreach (var d in docs)
            {
                if (!d.Dirty && !asNew) continue;
                var t = target ?? d.Path;
                d.Save(t);
                saved.Add(FriendlyName(t));
            }
            if (asNew) fileLbl.Text = target!;
            foreach (var r in rows) r.Pull();
            Touched();
            var outDir = asNew ? null : ExportReady();
            Say("Saved " + string.Join(", ", saved) + "." + (outDir != null ? " Ready for GarlicMgr: " + outDir : ""));
            if (outDir != null) ShowImportHelp(outDir, dirs: Directory.GetDirectories(outDir).Select(Path.GetFileName).ToList()!);
        }
        catch (Exception ex)
        {
            Say("Save failed: " + ex.Message, true);
            XtraMessageBox.Show(this, ex.Message, "Could not save", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
