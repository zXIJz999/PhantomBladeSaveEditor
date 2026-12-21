# Phantom Blade Save Editor

Dark-theme save editor for **Phantom Blade (PS5)**. Everything shows in plain English, no raw IDs.

## What it edits

- Currencies: Remnant Dust, The Banyan's Heart, Blackstone, Sha-Chi Amber and more
- Add items from a searchable catalog: tick as many as you want, set the amount
- Weapons (one-handed, two-handed, dual-wield), Phantom Edges, medicine, accessories
- Ability training, boss records, progress, difficulty
- Settings saves, plus an "Every Value" tree for anything else

## Screenshots

![Add Items](docs/images/add-items.png)

| | |
|---|---|
| ![Currency](docs/images/currency.png) | ![My Items](docs/images/my-items.png) |
| ![Equipment](docs/images/equipment.png) | ![Ability Training](docs/images/ability-training.png) |

## Use it

1. Decrypt your save with GarlicMgr (or similar). You get folders like `sdimg_PBZSaveGame`.
2. Run `PhantomBladeSaveEditor.exe`, press **Open Folder**, pick the folder that holds them.
3. Edit, press **Save**. A `.bak` backup is made the first time.
4. Import the `<folder>_READY_FOR_GARLIC\<save>` folders back with GarlicMgr, one at a time.

It refuses encrypted saves and tells you what file it wants. Windows x64, nothing to install.

## Build

.NET 9 SDK, a DevExpress WinForms 25.2 license, git and g++ (MinGW-w64).

```powershell
powershell -ExecutionPolicy Bypass -File publish.ps1
```

Output: `publish\PhantomBladeSaveEditor.exe`, one file.

## Layout

```
src/PhantomBladeSaveEditor   the app (Save, Data, UI, Resources)
lib/PbzSaveCrypto            save decryption library, copy of the PbzSaveCrypto repo
tools/data                   rebuilds items_db.json from extracted game data
docs/FORMAT.md               what is inside a save
```

## Notes

Fan tool, not affiliated with the developer or publisher. No game files or saves included. Back up your saves.

## License

MIT with a credit requirement: if you use this code, credit zXIJz and link back here. See [LICENSE](LICENSE).
