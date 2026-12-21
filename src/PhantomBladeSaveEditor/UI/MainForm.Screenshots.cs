using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PbSaveEditor;

public sealed partial class MainForm
{
    [DllImport("user32.dll")]
    static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    void Pump(int ms = 700)
    {
        var end = DateTime.UtcNow.AddMilliseconds(ms);
        while (DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(20); }
    }

    void Shoot(string file)
    {
        Pump();
        using var bmp = new Bitmap(Width, Height);
        using (var g = Graphics.FromImage(bmp))
        {
            var dc = g.GetHdc();
            PrintWindow(Handle, dc, 2);
            g.ReleaseHdc(dc);
        }
        bmp.Save(file, ImageFormat.Png);
    }

    internal void CaptureAll(string folder, string outDir, string? wantSlot)
    {
        Directory.CreateDirectory(outDir);
        Show();
        Pump(1500);
        Shoot(Path.Combine(outDir, "00-welcome.png"));
        LoadFrom(folder);
        Pump(1500);
        if (wantSlot != null && slotCombo.Properties.Items.Contains(wantSlot)) { slotCombo.SelectedItem = wantSlot; Pump(1500); }
        int n = 1;
        foreach (var k in pages.Keys.Where(k => k.StartsWith("0:")).ToList())
        {
            ShowPage(pages[k]);
            Shoot(Path.Combine(outDir, $"{n++:00}-{k[2..].ToLowerInvariant().Replace(' ', '-').Replace("&", "and")}.png"));
        }
    }
}
