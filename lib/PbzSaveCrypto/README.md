# PbzSaveCrypto

Decrypt and re-encrypt **Phantom Blade (PS5)** save files: the game's own second encryption layer, under the PS5 save encryption.
Command line tool and .NET library.

Use it on the files your save tool (GarlicMgr, Save Wizard) gives you after removing the console encryption:
`ue4savegame.dpx.sav` in `sdimg_PBZSaveGame`, `sdimg_PBZSharedSetting` and `sdimg_PBZLocalSetting`.

## Command line

```
pbz info    <save.sav>
pbz decrypt <save.sav> [out]
pbz encrypt <json or folder> <out.sav> [--template original.sav]
```

Settings saves are one JSON file:

```
pbz decrypt ue4savegame.dpx.sav settings.json
pbz encrypt settings.json new.sav --template ue4savegame.dpx.sav
```

The game save is an archive, one JSON per slot (`AutoSave0`, `AutoSave1`, `ManualSave1`, `__Advanced__`, `__Achievements__`).
Rebuilding needs the original as `--template`:

```
pbz decrypt ue4savegame.dpx.sav save_json
pbz encrypt save_json new.sav --template ue4savegame.dpx.sav
```

Only change values, keep the JSON layout. Back up your save first.

## Library

```csharp
var save = PbzSave.Decrypt(File.ReadAllBytes("ue4savegame.dpx.sav"));
foreach (var part in save.Parts) Console.WriteLine(part.Name);   // part.Json: JSON bytes
File.WriteAllBytes("new.sav", PbzSave.Encrypt(save, template: original));
```

Lower level: `PbzContainer`, `PbzArchive`, `Oodle`.

## Build

.NET 9 SDK, git, g++ (MinGW-w64). Windows x64.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1    # dist\pbz.exe
```

The Oodle decompressor is [ooz](https://github.com/powzix/ooz), built from source by `native/build.ps1` (it has no license file, so the DLL is not in this repo).

## Format

```
container   "PBZS" 01 01 00 00 | iv[12] | tag[16] | ciphertext     AES-256-GCM, no AAD
            plaintext = [u32 length] JSON 00   (some entries have no length)
key         15a1fe0f55e0eb298e7c9461548351696a2a0700ed2d17ba1f871457e8f93e2d

archive     "PBZS" 03 01 05 00 | u32 index length | index container | entry containers
index       "PBZS" 03 01 05 00 | u32 length | { u16 nameLen, name, flags[2], u32 rawSize, u32 offset, u32 packedLen }...
entry       container whose plaintext is an Oodle (Kraken) stream of the JSON
```

Writing uses stored Oodle blocks (`CC 0A` + up to 0x40000 bytes), so rebuilt saves are larger than the originals.

Fan tool, not affiliated with the developer or publisher. No game files or saves included.

## License

MIT with a credit requirement: if you use this code, credit zXIJz and link back here. See [LICENSE](LICENSE).
