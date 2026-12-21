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
    string[] PickOptions(string cat, bool withNone)
    {
        var list = new List<string>();
        if (withNone) list.Add("None=Nothing equipped");
        if (Inv()?[Section(cat)] is JsonObject bag) foreach (var kv in bag) list.Add(kv.Key + "=" + ItemDb.Name(cat, kv.Key));
        return list.ToArray();
    }

    void BuildEquipment()
    {
        var list = new List<SettingRow>();
        var inv = new[] { "Inventory" };
        var wopts = PickOptions("weapons", true);
        var cw = Inv()?["CurrentMainWeaponID"]?.ToString();
        if (cw != null && !wopts.Any(o => o.StartsWith(cw + "="))) wopts = wopts.Append(cw + "=" + Names.Pretty(cw)).ToArray();
        list.Add(R(PgEquip, "CurrentMainWeaponID", "Weapon In Hand", "Which main weapon you are holding.", Kind.Choice, inv, opts: wopts));
        var mopts = PickOptions("medicine", true);
        list.Add(R(PgEquip, "TopMedicine", "Top Medicine Slot", "", Kind.Choice, inv, opts: mopts));
        list.Add(R(PgEquip, "BottomMedicine", "Bottom Medicine Slot", "", Kind.Choice, inv, opts: mopts));
        if (Inv()?["MainWeaponInfos"] is JsonObject ws)
            foreach (var kv in ws)
                if (kv.Value is JsonObject)
                    list.Add(R(PgEquip, "AlreadySnapSoul", ItemDb.Name("weapons", kv.Key) + ": Soul Snapped", "Soul snapped into this weapon.", Kind.Number, new[] { "Inventory", "MainWeaponInfos", kv.Key }));
        if (Inv()?["MedicineInfos"] is JsonObject ms)
            foreach (var kv in ms)
                if (kv.Value is JsonObject)
                {
                    var path = new[] { "Inventory", "MedicineInfos", kv.Key };
                    var n = ItemDb.Name("medicine", kv.Key);
                    list.Add(R(PgEquip, "CurrentLevel", n + ": Level", "Upgrade level.", Kind.Number, path, 0, 99));
                    list.Add(R(PgEquip, "CurrentTime", n + ": Uses Left", "", Kind.Number, path));
                    list.Add(R(PgEquip, "MaxTime", n + ": Max Uses", "", Kind.Number, path));
                }
        if (Inv()?["AccessoryInfos"] is JsonObject acs)
            foreach (var kv in acs)
                if (kv.Value is JsonObject)
                    list.Add(R(PgEquip, "CurrentLevel", ItemDb.Name("accessories", kv.Key) + ": Level", "Accessory level.", Kind.Number, new[] { "Inventory", "AccessoryInfos", kv.Key }, 0, 99));
        AddPage(PgEquip, "What you are holding and wearing, and how upgraded it is. To get new gear use Add Items.", list);
    }

    static string AbilityName(string id)
    {
        var m = Regex.Match(id, @"^(Top|Bottom)?(.*?)(\d+)$");
        if (!m.Success) return Names.Pretty(id);
        string path = m.Groups[2].Value switch
        {
            "HeiShi" => "Blackstone Path",
            "ShaChiHuPo" => "Sha-Chi Amber Path",
            "MemoryFlower" => "Memory Flower Path",
            "RongShuZhiXin" => "Banyan Heart Path",
            var o => Names.Pretty(o),
        };
        var side = m.Groups[1].Value switch { "Top" => " (upper)", "Bottom" => " (lower)", _ => "" };
        return path + side + ": Step " + m.Groups[3].Value;
    }

    void BuildAbilities()
    {
        var list = new List<SettingRow>();
        var secs = new List<string>();
        foreach (var (key, label) in new[] { ("AbilityNode_RenewalHun", "Main"), ("AbilityNode_RenewalHun_Climax", "Climax") })
        {
            if (Pick(doc!.Root[slot!], key, "AbilityNodes") is not JsonObject nodes) continue;
            secs.Add(key);
            foreach (var kv in nodes)
                list.Add(R(PgAbility, kv.Key, label + " tree - " + AbilityName(kv.Key), "0 = locked, 1 = unlocked.", Kind.Number, new[] { key, "AbilityNodes" }, 0, 5));
        }
        if (list.Count == 0) return;
        Func<Control?> bar = () =>
        {
            var p = new PanelControl { Dock = DockStyle.Top, Height = 54, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(14, 8, 14, 8) };
            var unlock = Btn("Unlock every step", 160);
            var lockAll = Btn("Lock every step", 150);
            void SetAll(int v)
            {
                foreach (var key in secs)
                    if (Pick(doc!.Root[slot!], key, "AbilityNodes") is JsonObject o)
                        foreach (var k in o.Select(x => x.Key).ToList()) o[k] = v;
                doc!.Dirty = true;
                foreach (var r in rows) r.Pull();
                Touched();
            }
            unlock.Click += (_, _) => SetAll(1);
            lockAll.Click += (_, _) => SetAll(0);
            p.Controls.Add(lockAll); p.Controls.Add(Gap()); p.Controls.Add(unlock);
            return p;
        };
        AddPage(PgAbility, "The ability training screen. Each step is 0 (locked) or 1 (unlocked).", list, bar);
    }

    void BuildBosses()
    {
        if (doc!.Root[slot!] is not JsonObject so || so["BossRecord"] is not JsonObject br) return;
        var list = new List<SettingRow>();
        foreach (var boss in br)
        {
            if (boss.Value is not JsonObject bo || bo["Records"] is not JsonObject recs) continue;
            var nm = Names.Pretty(Regex.Replace(boss.Key, @"^BP_Monster_", ""));
            foreach (var rec in recs)
            {
                var path = new[] { "BossRecord", boss.Key, "Records", rec.Key };
                list.Add(R(PgBoss, "AttemptCount", nm + ": Times Fought", "", Kind.Number, path));
                list.Add(R(PgBoss, "KillCount", nm + ": Times Beaten", "", Kind.Number, path));
                list.Add(R(PgBoss, "BestTimeMs", nm + ": Best Time (milliseconds)", "", Kind.Number, path));
            }
        }
        AddPage(PgBoss, "Your boss fight history.", list);
    }

    void BuildProgress()
    {
        var gs = new[] { "PBZGameSystem" };
        var prog = new List<SettingRow>
        {
            R(PgProgress, "DifficultModeByte", "Difficulty", "Difficulty number as the game stores it.", Kind.Number, gs, 0, 10, 1),
            R(PgProgress, "CycleCount", "New Game Plus Cycle", "How many times you have restarted with your gear.", Kind.Number, gs),
            R(PgProgress, "HasGameTime", "Play Time (seconds)", "", Kind.Number, gs),
            R(PgProgress, "CurrentCycleGameTime", "Play Time This Cycle (seconds)", "", Kind.Number, gs),
            R(PgProgress, "NarrativePercentage", "Story Progress", "", Kind.Number, gs),
            R(PgProgress, "bIsFinishGame", "Game Finished", "", Kind.Toggle, gs),
            R(PgProgress, "bCanSelectNightMare", "Nightmare Mode Unlocked", "", Kind.Toggle, gs),
            R(PgProgress, "CurrentLevelName", "Current Area", "Map the save loads into.", Kind.Text, gs),
            R(PgProgress, "DiedTimes", "Times Died", "", Kind.Number, new[] { "PBZDeathMeta" }),
            R(PgProgress, "IsCompleteRespawnSequence", "Respawn Sequence Done", "", Kind.Toggle, new[] { "Player" }),
            R(PgProgress, "SkinColor", "Skin Colour", "Skin colour number.", Kind.Number, new[] { "PBZAppearanceComponent" }, 0, 50),
        };
        AddPage(PgProgress, "Where you are and how far you have got. Anything not listed anywhere is under Every Value.", prog);
    }
}
