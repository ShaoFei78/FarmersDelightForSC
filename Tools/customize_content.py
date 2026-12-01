"""Apply the repository-specific item/recipe removals and renames.

Run after Tools/gen_items.py and Tools/gen_recipes.py.
"""
from __future__ import annotations

import json
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "Assets")
FD = os.path.join(ASSETS, "FD")
JAVA_ASSETS = os.path.abspath(os.path.join(ROOT, "..", "FarmersDelight-1.21", "src", "main", "resources", "assets", "farmersdelight"))

RENAME = {
    "mutton_chops": "venison_chops",
    "cooked_mutton_chops": "cooked_venison_chops",
    "mutton_wrap": "venison_wrap",
    "pasta_with_mutton_chop": "pasta_with_venison_chop",
    "roasted_mutton_chops": "roasted_venison_chops",
    "mutton": "venison",
}
REMOVE = {
    "gold_ingot", "gold_nugget", "netherite_ingot",
    "golden_knife", "netherite_knife",
}
NEW_ITEMS = ["venison", "cooked_venison"]
ITEM_NAMES = {
    "venison": ("Raw Venison", "生鹿肉"),
    "cooked_venison": ("Cooked Venison", "熟鹿肉"),
    "venison_chops": ("Raw Venison Chop", "生鹿排"),
    "cooked_venison_chops": ("Cooked Venison Chop", "熟鹿排"),
    "venison_wrap": ("Venison Wrap", "鹿肉卷饼"),
    "pasta_with_venison_chop": ("Pasta with Venison Chop", "鹿排意面"),
    "roasted_venison_chops": ("Roasted Venison Chops", "烤鹿排"),
}
ITEM_DESC_EN = {
    "venison": "Raw venison. Cut it into venison chops, or cook it.",
    "cooked_venison": "Cooked venison. Eat it directly.",
    "venison_chops": "Raw venison chop. Cut from venison; cook before eating.",
    "cooked_venison_chops": "Cooked venison chop. Eat it directly.",
}
ITEM_DESC_ZH = {
    "venison": "生鹿肉。可在切菜板上切成生鹿排，或烤熟后食用。",
    "cooked_venison": "熟鹿肉，可直接食用。",
    "venison_chops": "生鹿排。由鹿肉在切菜板上切制，烤熟后食用。",
    "cooked_venison_chops": "熟鹿排，可直接食用。",
}

def rename(value):
    if isinstance(value, str):
        return RENAME.get(value, value)
    if isinstance(value, list):
        return [rename(x) for x in value]
    if isinstance(value, dict):
        return {k: rename(v) for k, v in value.items()}
    return value

def load(name):
    return json.load(open(os.path.join(FD, name), encoding="utf-8"))

def save(name, value):
    json.dump(value, open(os.path.join(FD, name), "w", encoding="utf-8"), ensure_ascii=False, indent=2)

def main():
    items = load("items.json")
    # Rename existing entries first.
    for item in items:
        item["name"] = RENAME.get(item["name"], item["name"])
    # Remove old items.
    items = [item for item in items if item["name"] not in REMOVE]
    for item in items:
        item["rot"] = 0
        if item["name"] == "sweet_berries":
            item.update(nutrition=1, saturation=0.1, foodType="Fruit", sickness=0.0)
        elif item["name"] == "milk_bottle":
            item.update(nutrition=1, saturation=0.1, foodType="None", sickness=0.0)
        elif item["name"] == "honey_bottle":
            item.update(nutrition=2, saturation=0.2, foodType="None", sickness=0.0)
        elif item["name"] in ("apple_cider", "melon_juice"):
            item.update(nutrition=2, saturation=0.2, foodType="Fruit", sickness=0.0)
        elif item["name"] == "hot_cocoa":
            item.update(nutrition=6, saturation=0.6, foodType="None", sickness=0.0)
        elif item["name"] in ("apple_pie_slice", "sweet_berry_cheesecake_slice",
                              "chocolate_pie_slice", "pumpkin_pie_slice"):
            item.update(nutrition=3, saturation=0.3, foodType="Bread", sickness=0.0)
        elif item["name"] in ("honey_cookie", "sweet_berry_cookie"):
            item.update(nutrition=2, saturation=0.3, foodType="Bread", sickness=0.0)
        elif item["name"] == "melon_popsicle":
            item.update(nutrition=3, saturation=0.3, foodType="Fruit", sickness=0.0)
        elif item["name"] == "carrot":
            item.update(nutrition=3, saturation=0.3, foodType="Fruit", sickness=0.0)
        elif item["name"] in ("potato", "beetroot"):
            item.update(nutrition=1, saturation=0.3, foodType="Fruit", sickness=0.0)
        elif item["name"] == "apple":
            item.update(nutrition=4, saturation=0.3, foodType="Fruit", sickness=0.0)
        elif item["name"] == "glow_berries":
            item.update(nutrition=2, saturation=0.1, foodType="Fruit", sickness=0.0)
    by_name = {item["name"]: item for item in items}
    max_index = max(item["index"] for item in items)
    slot = max(item["slot"] for item in items) + 1
    new_defs = []
    for offset, name in enumerate(NEW_ITEMS):
        if name in by_name:
            continue
        nutrition, saturation, food_type, sickness = (2, 0.3, "Meat", 0.2) if name == "venison" else (8, 0.8, "Meat", 0.0)
        new_defs.append({
            "index": max_index + 1 + offset,
            "name": name,
            "kind": "item",
            "slot": slot + offset,
            "nutrition": nutrition,
            "saturation": saturation,
            "stack": 40,
            "foodType": food_type,
            "sickness": sickness,
            "rot": 0,
        })
    items.extend(new_defs)
    save("items.json", items)

    # Add oval venison icons at their new atlas slots.
    atlas_path = os.path.join(ASSETS, "Textures", "FD", "Items.png")
    atlas = Image.open(atlas_path).convert("RGBA")
    for item in [x for x in items if x["name"] in NEW_ITEMS]:
        name = item["name"]
        source = os.path.join(JAVA_ASSETS, "textures", "item", "mutton_chops.png" if name == "venison" else "cooked_mutton_chops.png")
        if not os.path.exists(source):
            continue
        im = Image.open(source).convert("RGBA").resize((16, 16), Image.NEAREST)
        mask = Image.new("L", (16, 16), 0)
        ImageDraw.Draw(mask).ellipse((1, 3, 14, 13), fill=255)
        im.putalpha(mask)
        atlas.alpha_composite(im, ((item["slot"] % 16) * 16, (item["slot"] // 16) * 16))
    atlas.save(atlas_path)

    # Recipes: rename, remove, and add the custom venison/crate/bale recipes.
    for filename in ("crafting.json", "cooking.json", "cutting.json", "smelting.json"):
        recipes = rename(load(filename))
        filtered = []
        for recipe in recipes:
            text = json.dumps(recipe, ensure_ascii=False)
            if any(f'"{name}"' in text for name in REMOVE):
                continue
            result = recipe.get("result")
            if isinstance(result, str):
                if result.endswith("_cabinet") and result != "oak_cabinet":
                    continue
                if result.endswith("_canvas_sign") and result != "canvas_sign":
                    continue
                if "wall_sign" in result or "hanging_canvas_sign" in result:
                    continue
            filtered.append(recipe)
        recipes = filtered
        if filename == "cutting.json":
            recipes = [r for r in recipes if not (r.get("input") == "pumpkin")]
            recipes = [r for r in recipes if not (r.get("input") in ("beef", "cooked_beef") and any(x.get("name") in ("venison_chops", "cooked_venison_chops") for x in r.get("results", [])))]
            recipes.append({"input": "pumpkin", "tool": 0, "results": [{"name": "pumpkin_slice", "count": 4}]})
            recipes.append({"input": "venison", "tool": 0, "results": [{"name": "venison_chops", "count": 2}]})
            recipes.append({"input": "cooked_venison", "tool": 0, "results": [{"name": "cooked_venison_chops", "count": 2}]})
        if filename == "smelting.json":
            recipes.append({"ingredients": [["venison"]], "result": "cooked_venison", "count": 1, "time": 200})
        if filename == "cooking.json":
            for recipe in recipes:
                if recipe.get("result") in ("pasta_with_venison_chop", "roasted_venison_chops"):
                    recipe["ingredients"] = rename(recipe.get("ingredients", []))
                    for options in recipe.get("ingredients", []):
                        if "beef" in options:
                            options.remove("beef")
                            if "venison" not in options:
                                options.insert(0, "venison")
        if filename == "crafting.json":
            for recipe in recipes:
                if recipe.get("result") == "venison_wrap":
                    for options in recipe.get("ingredients", []):
                        if "cooked_beef" in options:
                            options.remove("cooked_beef")
                            if "cooked_venison_chops" not in options:
                                options.insert(0, "cooked_venison_chops")
        if filename == "crafting.json":
            recipes = [r for r in recipes if r.get("result") not in {
                "carrot_crate", "potato_crate", "beetroot_crate", "cabbage_crate", "tomato_crate", "onion_crate",
                "rice_bale", "rice_bag", "straw_bale",
            }]
            for result, ingredient in (
                ("carrot_crate", "carrot"), ("potato_crate", "potato"), ("beetroot_crate", "beetroot"),
                ("cabbage_crate", "cabbage"), ("tomato_crate", "tomato"), ("onion_crate", "onion"),
                ("rice_bale", "rice_panicle"), ("rice_bag", "rice"), ("straw_bale", "straw"),
            ):
                recipes.append({"ingredients": [[ingredient]] * 9, "result": result, "count": 1})
        save(filename, recipes)

    # Language entries: keep names in sync with renamed items and remove old items.
    for lang_file in ("en-US.json", "zh-CN.json"):
        path = os.path.join(ASSETS, "Lang", lang_file)
        lang = json.load(open(path, encoding="utf-8"))
        blocks = lang.get("Blocks", {})
        new_blocks = {}
        old_by_name = {}
        for key, value in blocks.items():
            if key.startswith("FDItemBlock:"):
                index = int(key.split(":")[1])
                old = next((x for x in items if x["index"] == index), None)
                if old is not None:
                    old_by_name[old["name"]] = (key, value)
            if key.startswith("FDCabinetBlock:") and key not in ("FDCabinetBlock:0",):
                continue
            if key.startswith("FDCanvasSignBlock:") and key != "FDCanvasSignBlock:0":
                continue
            new_blocks[key] = value
        # Remove keys whose item no longer exists.
        for key in list(new_blocks):
            if key.startswith("FDItemBlock:"):
                index = int(key.split(":")[1])
                if not any(x["index"] == index for x in items):
                    new_blocks.pop(key, None)
        for item in items:
            key = f"FDItemBlock:{item['index']}"
            if key in new_blocks and item["name"] in ITEM_NAMES:
                en_name, zh_name = ITEM_NAMES[item["name"]]
                new_blocks[key]["DisplayName"] = zh_name if lang_file.startswith("zh") else en_name
            if key in new_blocks and item["name"] in ITEM_DESC_EN:
                new_blocks[key]["Description"] = ITEM_DESC_ZH[item["name"]] if lang_file.startswith("zh") else ITEM_DESC_EN[item["name"]]
            if key in new_blocks:
                continue
            cn = lang_file.startswith("zh")
            if item["name"] == "venison":
                new_blocks[key] = {"DisplayName": "生鹿肉" if cn else "Raw Venison", "Description": "生鹿肉。可在切菜板上切成生鹿排，也可烤熟后食用。" if cn else "Raw venison. Cut it into venison chops, or cook it."}
            elif item["name"] == "cooked_venison":
                new_blocks[key] = {"DisplayName": "熟鹿肉" if cn else "Cooked Venison", "Description": "熟鹿肉，可直接食用。" if cn else "Cooked venison. Can be eaten directly."}
            elif item["name"] == "venison_chops":
                new_blocks[key] = {"DisplayName": "生鹿排" if cn else "Raw Venison Chop", "Description": "生鹿排。由鹿肉在切菜板上切制，可烤熟。" if cn else "Raw venison chop. Cut from venison; cook it before eating."}
            elif item["name"] == "cooked_venison_chops":
                new_blocks[key] = {"DisplayName": "熟鹿排" if cn else "Cooked Venison Chop", "Description": "熟鹿排，可直接食用。" if cn else "Cooked venison chop. Can be eaten directly."}
        lang["Blocks"] = new_blocks
        json.dump(lang, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=2)

    print("customized items:", len(items), "recipes done")

if __name__ == "__main__":
    main()
