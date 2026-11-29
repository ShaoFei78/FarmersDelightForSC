"""Convert Java block models (pies, feasts, pot, board, skillet) to a compact spec."""
from __future__ import annotations
import json, os
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
JAVA = os.path.abspath(os.path.join(ROOT, "..", "FarmersDelight-1.21"))
SRC = os.path.join(JAVA, "src", "main", "resources", "assets", "farmersdelight")
GEN = os.path.join(JAVA, "src", "generated", "resources", "assets", "farmersdelight")
OUT = os.path.join(ROOT, "Assets", "FD", "models")
os.makedirs(OUT, exist_ok=True)

def read(path):
    return json.load(open(path, encoding="utf-8"))

def tex(v):
    if v.startswith("#"): return v[1:]
    return v.split(":", 1)[-1].split("/", 1)[-1]

def model(path):
    m = read(path)
    textures = {k: tex(v) for k, v in m.get("textures", {}).items()}
    elements = []
    for e in m.get("elements", []):
        faces = {}
        for name, f in e.get("faces", {}).items():
            faces[name] = {"uv": f.get("uv", [0,0,16,16]), "texture": tex(f.get("texture", "")), "rotation": f.get("rotation", 0)}
        item = {"from": e["from"], "to": e["to"], "faces": faces}
        if "rotation" in e: item["rotation"] = e["rotation"]
        elements.append(item)
    return {"textures": textures, "elements": elements}

def resolve(m):
    textures = m.get("textures", {})
    for e in m.get("elements", []):
        for f in e.get("faces", {}).values():
            key = f.get("texture", "")
            f["texture"] = textures.get(key, key)
    return m

def main():
    models = {}
    pie_types = ["apple_pie", "sweet_berry_cheesecake", "chocolate_pie", "pumpkin_pie"]
    for t in pie_types:
        for servings, template in ((4, "template_pie.json"), (3, "template_pie_slice1.json"), (2, "template_pie_slice2.json"), (1, "template_pie_slice3.json")):
            m = model(os.path.join(SRC, "models", "block", template))
            concrete_path = os.path.join(SRC, "models", "block", t + ("" if servings == 4 else f"_slice{4-servings}") + ".json")
            if not os.path.exists(concrete_path):
                concrete_path = os.path.join(GEN, "models", "block", t + ("" if servings == 4 else f"_slice{4-servings}") + ".json")
            concrete = read(concrete_path)
            m["textures"].update({k: tex(v) for k, v in concrete.get("textures", {}).items()})
            models[f"{t}:{servings}"] = resolve(m)
    feasts = ["roast_chicken_block", "stuffed_pumpkin_block", "honey_glazed_ham_block", "shepherds_pie_block", "gleaming_salad_block", "rice_roll_medley_block"]
    for base in feasts:
        max_serv = 8 if base == "rice_roll_medley_block" else 4
        for servings in range(max_serv + 1):
            stage_index = max_serv - servings
            suffix = "leftovers" if servings == 0 else f"stage{stage_index}"
            path = os.path.join(SRC, "models", "block", f"{base}_{suffix}.json")
            if not os.path.exists(path):
                continue
            models[f"{base}:{servings}"] = resolve(model(path))
    for name in ("cooking_pot", "cutting_board", "skillet"):
        models[name] = resolve(model(os.path.join(SRC, "models", "block", name + ".json")))
    with open(os.path.join(OUT, "blocks.json"), "w", encoding="utf-8") as f:
        json.dump({"models": models}, f, ensure_ascii=False, indent=2)
    print("models", len(models), "bytes", os.path.getsize(os.path.join(OUT, "blocks.json")))

if __name__ == "__main__":
    main()
