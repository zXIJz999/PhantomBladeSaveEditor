using DevExpress.LookAndFeel;

namespace PbSaveEditor;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--dump")
        {
            var dd = Save.SaveDoc.Open(args[1]);
            Directory.CreateDirectory(args[2]);
            foreach (var kv in dd.Root) File.WriteAllText(Path.Combine(args[2], kv.Key + ".json"), Save.SaveDoc.Write(kv.Value!));
            return;
        }
        if (args.Length == 3 && args[0] == "--roundtrip")
        {
            var a = Save.SaveDoc.Open(args[1]);
            var tmp = args[2];
            File.WriteAllBytes(tmp, a.Build());
            var b = Save.SaveDoc.Open(tmp);
            bool same = Save.SaveDoc.Write(a.Root) == Save.SaveDoc.Write(b.Root);
            File.WriteAllText(tmp + ".txt", "same=" + same + " entries=" + b.Root.Count + " skipped=" + b.Skipped.Count + " bytes=" + new FileInfo(tmp).Length);
            return;
        }
        if (args.Length >= 3 && args[0] == "--screenshots")
        {
            ApplicationConfiguration.Initialize();
            DevExpress.XtraEditors.WindowsFormsSettings.EnableFormSkins();
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Darkness);
            new MainForm().CaptureAll(args[1], args[2], args.Length > 3 ? args[3] : null);
            return;
        }
        if (args.Length == 2 && args[0] == "--selftest") { SelfTest(args[1]); return; }
        ApplicationConfiguration.Initialize();
        DevExpress.XtraEditors.WindowsFormsSettings.EnableFormSkins();
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Darkness);
        Application.Run(new MainForm(args.Length > 0 ? args[0] : null));
    }

    static void SelfTest(string path)
    {
        var o = new System.Text.StringBuilder();
        var raw = File.ReadAllBytes(path);
        var d = Save.SaveDoc.Open(path);
        o.AppendLine("framed=" + d.Framed + " keys=" + d.Root.Count);
        var plain = PbzSaveCrypto.PbzContainer.Decrypt(raw);
        var rebuilt = d.Build();
        var plain2 = PbzSaveCrypto.PbzContainer.Decrypt(rebuilt);
        o.AppendLine("plaintext identical after rewrite = " + plain.AsSpan().SequenceEqual(plain2));
        o.AppendLine("len " + plain.Length + " vs " + plain2.Length);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(path)!, "selftest.txt"), o.ToString());
    }
}
