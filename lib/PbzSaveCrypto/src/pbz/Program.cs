using PbzSaveCrypto;

const string Usage = @"pbz - Phantom Blade save decrypt / encrypt

  pbz decrypt <save.sav> [out]
      plain save   -> out is a .json file (default: <save>.json)
      archive save -> out is a folder with one .json per entry (default: <save>_json)

  pbz encrypt <json or folder> <out.sav> [--template original.sav]
      plain save   -> pbz encrypt save.json out.sav
      archive save -> pbz encrypt folder out.sav --template original.sav
                      (the original gives the index; entries missing from the folder are kept as is)

  pbz info <save.sav>
";

try
{
    return Run(args);
}
catch (SaveFormatException e)
{
    Console.Error.WriteLine($"{e.Title}: {e.Message}");
    return 1;
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static int Run(string[] a)
{
    if (a.Length < 2) { Console.WriteLine(Usage); return a.Length == 0 ? 0 : 1; }
    switch (a[0])
    {
        case "decrypt": return Decrypt(a);
        case "encrypt": return Encrypt(a);
        case "info": return Info(a);
        default: Console.WriteLine(Usage); return 1;
    }
}

static int Info(string[] a)
{
    var file = File.ReadAllBytes(a[1]);
    var save = PbzSave.Decrypt(file);
    Console.WriteLine(save.IsArchive ? "archive (PBZS v3), entries:" : "plain container (PBZS v1)");
    foreach (var p in save.Parts) Console.WriteLine($"  {p.Name}  {p.Json.Length} bytes json  framed={p.Framed}");
    return 0;
}

static int Decrypt(string[] a)
{
    var file = File.ReadAllBytes(a[1]);
    var save = PbzSave.Decrypt(file);
    if (save.IsArchive)
    {
        var dir = a.Length > 2 ? a[2] : a[1] + "_json";
        Directory.CreateDirectory(dir);
        foreach (var p in save.Parts) File.WriteAllBytes(Path.Combine(dir, p.Name + ".json"), p.Json);
        Console.WriteLine($"wrote {save.Parts.Count} files to {dir}");
    }
    else
    {
        var path = a.Length > 2 ? a[2] : a[1] + ".json";
        File.WriteAllBytes(path, save.Parts[0].Json);
        Console.WriteLine($"wrote {path}");
    }
    return 0;
}

static int Encrypt(string[] a)
{
    if (a.Length < 3) { Console.WriteLine(Usage); return 1; }
    string? templatePath = null;
    for (int i = 3; i < a.Length - 1; i++) if (a[i] == "--template") templatePath = a[i + 1];
    var template = templatePath == null ? null : File.ReadAllBytes(templatePath);

    DecryptedSave save;
    if (Directory.Exists(a[1]))
    {
        if (template == null) throw new SaveFormatException("Template needed", "Folder input is an archive save. Add --template <original save file>.");
        save = PbzSave.Decrypt(template);
        foreach (var p in save.Parts)
        {
            var f = Path.Combine(a[1], p.Name + ".json");
            if (File.Exists(f)) p.Json = File.ReadAllBytes(f);
        }
    }
    else
    {
        save = new DecryptedSave();
        var framed = true;
        if (template != null && !PbzArchive.IsArchive(template)) framed = PbzSave.Decrypt(template).Parts[0].Framed;
        save.Parts.Add(new SavePart { Name = "save", Framed = framed, Json = File.ReadAllBytes(a[1]) });
    }
    File.WriteAllBytes(a[2], PbzSave.Encrypt(save, template));
    Console.WriteLine($"wrote {a[2]}");
    return 0;
}
