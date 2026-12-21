# Save contents

The container and archive layers are described in [lib/PbzSaveCrypto](../lib/PbzSaveCrypto). This is what is inside a decrypted game save slot.

| path | meaning |
|---|---|
| `Player.Dust` | Remnant Dust |
| `Player.SpiritShadow`, `RemainingDays`, `Ultimate*` | counters |
| `Inventory.InventoryInfos` | item id: `CurrentAmount, MaxAmount, FirstAddTime, DirtyTime, AcquiredCycle` |
| `Inventory.MainWeaponInfos` | owned main weapons |
| `Inventory.MainWeapons` | equipped main weapons (not the same as owned) |
| `Inventory.ShaChiWeaponInfo`, `ShaqiWeapons` | Phantom Edges owned / equipped |
| `Inventory.MedicineInfos`, `AccessoryInfos` | medicine and accessories |
| `AbilityNode_RenewalHun*.AbilityNodes` | ability training steps (0/1) |
| `BossRecord` | boss fight history |
| `PBZGameSystem` | difficulty, cycle, play time, current area |

## Item names

`src/PhantomBladeSaveEditor/Resources/items_db.json` maps save IDs to English names. `tools/data/build_item_db.py` builds it from the
game's DataTables and localisation. A table row is stored as display name, text keys, then the row ID, so a name is the text before its ID.
