"""Builds src/PhantomBladeSaveEditor/Resources/items_db.json.

Input:
  --assets  folder with the extracted zen packages (DT_InventoryData.uasset, DT_WeaponData.uasset, ...)
  --locres  Game.locres exported as JSON ({"Default|Key": "English text"})
  --out     output items_db.json

Every table stores a row as: display name (Chinese FName), its FText keys, and the
row ID as the last name token of the row. Names therefore come from the keys that
sit before an ID token, not after it.
"""
import argparse
import collections
import json
import re
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from zen import export_data

KEY_RE = re.compile(rb"\x08\x00\x00\x00Default\x00(.)\x00\x00\x00", re.S)
NAME_FIXES = {"Congeal talisman": "Congeal Talisman", "Puppet's Wooden Heart·Refine": "Puppet's Wooden Heart"}
JUNK_PREFIX = ("/", "T_", "GE_", "BP_", "M_", "MI_", "Icon_", "CA_", "SetBy", "SKM")


def load_tokens(path):
    names, ex = export_data(path)
    tokens = {}
    for p in range(len(ex) - 8):
        a, b = struct.unpack_from("<II", ex, p)
        if b == 0 and 0 < a < len(names):
            tokens[p] = a
    keys = []
    for m in KEY_RE.finditer(ex):
        n = struct.unpack_from("<i", ex, m.end() - 4)[0]
        if 0 < n < 100:
            keys.append((m.start(), ex[m.end():m.end() + n - 1].decode("latin1")))
    return names, ex, tokens, keys


def clean(text):
    text = text.replace("\ufffd", "'")
    text = re.sub(r"<[^>]+>", "", text).replace("\n", " ").strip()
    if text.isupper():
        text = text.title()
    text = re.sub(r"(?<=[A-Za-z]')S\b", "s", text)
    text = NAME_FIXES.get(text, text)
    return re.sub(r"\b(Ii|Iii|Iv|Vi|Vii|Viii|Ix)\b", lambda m: m.group(1).upper(), text)


class Builder:
    def __init__(self, assets, locres):
        self.assets = Path(assets)
        raw = json.load(open(locres, encoding="utf8"))
        self.loc = {k.split("|")[1]: v for k, v in raw.items()}

    def english(self, keys):
        for k in keys:
            if k in self.loc and not re.search(r"Des|Detail|Desc|Function|Tip|UI_(?!Map_)", k):
                return self.loc[k]
        return None

    def description(self, keys):
        for k in keys:
            if k in self.loc and re.search(r"Des|Detail|Desc", k) and "Function" not in k and self.loc[k].strip():
                return clean(self.loc[k])
        return ""

    def display_rows(self, names, tokens, unique=False):
        counts = collections.Counter(tokens.values())
        return sorted(p for p, a in tokens.items() if not names[a].isascii() and (not unique or counts[a] == 1))

    def items(self):
        names, ex, tokens, keys = load_tokens(self.assets / "DT_InventoryData.uasset")
        rows = self.display_rows(names, tokens)
        out = {}
        for i in range(len(rows) - 1):
            ident = names[tokens[rows[i + 1] - 17]] if (rows[i + 1] - 17) in tokens else None
            row_keys = [k for p, k in keys if rows[i] < p < rows[i + 1]]
            english = self.english(row_keys)
            if not ident or not ident.isascii() or not english:
                continue
            out[ident] = {"n": clean(english), "g": self.item_group(ident), "d": self.description(row_keys)}
        return out

    @staticmethod
    def item_group(ident):
        if ident in ("Item_001", "Item_002", "Item_Piece_001", "Item_Piece_002", "ShaqiHexin", "I_060002"):
            return "Currency & Ability Materials"
        if ident.startswith(("Weapon_Material", "TU_")):
            return "Weapon Upgrade Materials"
        if ident.startswith(("F_", "FA_")):
            return "Memory Flowers"
        if ident.startswith("K_") or ident == "Bell_Item_PlaceHolder":
            return "Keys & Special Items"
        if ident.startswith("R_"):
            return "Letters & Documents"
        if ident.startswith("Page_"):
            return "Pages"
        if ident.startswith("Book"):
            return "Books"
        if ident.startswith("I_"):
            return "Quest Items & Herbs"
        return "Other Items"

    def medicine(self):
        names, ex, tokens, keys = load_tokens(self.assets / "DT_MedicineTable.uasset")
        counts = collections.Counter(tokens.values())
        rows = self.display_rows(names, tokens, unique=True)
        out = {}
        for i, start in enumerate(rows):
            end = rows[i + 1] if i + 1 < len(rows) else len(ex)
            ids = sorted((p, names[a]) for p, a in tokens.items()
                         if start < p < end and names[a].isascii() and names[a] != "None"
                         and not names[a].startswith(JUNK_PREFIX + ("Hun_", "Pt_", "ABP_")) and counts[a] <= 2)
            row_keys = [k for p, k in keys if start < p < end]
            english = self.english(row_keys)
            if ids and english:
                desc = next((clean(self.loc[k]) for k in row_keys if "MedicineDes" in k and "Function" not in k and k in self.loc), "")
                out[ids[-1][1]] = {"n": clean(english), "g": "Medicine", "d": desc}
        return out

    def accessories(self):
        names, ex, tokens, keys = load_tokens(self.assets / "DT_Accessory.uasset")
        ids = sorted((p, names[a]) for p, a in tokens.items() if names[a].startswith("AC_"))
        out, prev = {}, 0
        for pos, ident in ids:
            row_keys = [k for p, k in keys if prev < p < pos]
            prev = pos
            named = sorted((k for k in row_keys if re.fullmatch(r"Item_Accessory_\d+(_\d)?", k) and k in self.loc), key=len)
            if not named or ident in out:
                continue
            num = named[0].split("_")[2]
            desc = self.loc.get("Item_AccessoryDes_UI_" + num) or self.loc.get("Item_AccessoryDes_" + num) or ""
            out[ident] = {"n": clean(self.loc[named[0]]), "g": "Accessories", "d": clean(desc)}
        return out

    def slot_rows(self, table, slot_name, key_pattern):
        names, ex, tokens, keys = load_tokens(self.assets / table)
        slot = names.index(slot_name)
        ids = sorted((p, names[a]) for p, a in tokens.items() if (p + 10) in tokens and tokens[p + 10] == slot)
        prev = 0
        for pos, ident in ids:
            row_keys = [k for p, k in keys if prev < p < pos]
            prev = pos
            named = [k for k in row_keys if re.fullmatch(key_pattern, k) and k in self.loc]
            yield ident, row_keys, named

    def weapons(self):
        skip = {"WoodenSword", "Tang_HorseCartCombat", "TangPrologue", "HeiMoShangPrologue"}
        out = {}
        for ident, row_keys, named in self.slot_rows("DT_WeaponData.uasset", "Weapon.Slot.Main", r"Weapon_\d+"):
            if ident in skip or not named:
                continue
            group = "One-Handed Weapons"
            if "Dual" in ident or "Shuang" in ident or any("ShuangChi" in k for k in row_keys):
                group = "Dual-Wield Weapons"
            elif any("ShuangShou" in k for k in row_keys):
                group = "Two-Handed Weapons"
            num = named[0].split("_")[1]
            out[ident] = {"n": clean(self.loc[named[0]]), "g": group, "d": clean(self.loc.get("WeaponDes_" + num, ""))}
        return out

    def phantom_edges(self):
        out = {}
        for ident, row_keys, named in self.slot_rows("DT_ShaqiWeaponData.uasset", "Weapon.Slot.ShaChi", r"PhantomEdges_\d+"):
            if not named:
                continue
            num = named[0].split("_")[1]
            desc = next((self.loc[k] for k in (f"PhantomEdgesDes_UI_{num}", f"PhantomEdgesDes_{num}") if k in self.loc), "")
            out[ident] = {"n": clean(self.loc[named[0]]), "g": "Phantom Edges", "d": clean(desc)}
        return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--assets", required=True)
    ap.add_argument("--locres", required=True)
    ap.add_argument("--out", required=True)
    args = ap.parse_args()
    b = Builder(args.assets, args.locres)
    db = {"items": b.items(), "weapons": b.weapons(), "phantom": b.phantom_edges(), "medicine": b.medicine(), "accessories": b.accessories()}
    Path(args.out).write_text(json.dumps(db, ensure_ascii=False), encoding="utf8")
    print({k: len(v) for k, v in db.items()})


if __name__ == "__main__":
    main()
