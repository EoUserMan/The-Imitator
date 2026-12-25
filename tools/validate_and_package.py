from __future__ import annotations

import json
import zipfile
from pathlib import Path
from io import BytesIO

ROOT = Path(__file__).resolve().parents[1]
BEDROCK = ROOT / "bedrock"
BP = BEDROCK / "The-Imitator-BP"
RP = BEDROCK / "The-Imitator-RP"
BUILD = ROOT / "build"
ENTITY_ID = "eouser:imitator"


def load_json(path: Path):
    with path.open("r", encoding="utf-8") as handle:
        return json.load(handle)


def require(condition: bool, message: str) -> None:
    if not condition:
        raise SystemExit("VALIDATION ERROR: " + message)


def validate() -> None:
    json_files = list(BEDROCK.rglob("*.json"))
    require(bool(json_files), "no JSON files found under bedrock/")
    for path in json_files:
        load_json(path)
        print("JSON OK:", path.relative_to(ROOT))

    bp_manifest = load_json(BP / "manifest.json")
    rp_manifest = load_json(RP / "manifest.json")
    require(bp_manifest["format_version"] == 2, "behavior manifest must use format_version 2")
    require(rp_manifest["format_version"] == 2, "resource manifest must use format_version 2")

    rp_uuid = rp_manifest["header"]["uuid"]
    dependencies = bp_manifest.get("dependencies", [])
    require(
        any(item.get("uuid") == rp_uuid for item in dependencies),
        "behavior pack must depend on the resource pack UUID",
    )

    module_uuids = [bp_manifest["header"]["uuid"], rp_manifest["header"]["uuid"]]
    module_uuids += [module["uuid"] for module in bp_manifest["modules"]]
    module_uuids += [module["uuid"] for module in rp_manifest["modules"]]
    require(len(module_uuids) == len(set(module_uuids)), "pack and module UUIDs must be unique")

    script_modules = [m for m in bp_manifest["modules"] if m.get("type") == "script"]
    require(len(script_modules) == 1, "exactly one script module is expected")
    script_path = BP / script_modules[0]["entry"]
    require(script_path.is_file(), "script entry does not exist: " + str(script_path))

    bp_entity = load_json(BP / "entities" / "imitator.json")
    rp_entity = load_json(RP / "entity" / "imitator.entity.json")
    bp_desc = bp_entity["minecraft:entity"]["description"]
    rp_desc = rp_entity["minecraft:client_entity"]["description"]
    require(bp_desc["identifier"] == ENTITY_ID, "behavior entity identifier mismatch")
    require(rp_desc["identifier"] == ENTITY_ID, "resource entity identifier mismatch")

    properties = bp_desc.get("properties", {})
    require(
        properties.get("eouser:revealed", {}).get("client_sync") is True,
        "the reveal property must be client-synced",
    )
    require(
        "eouser:revealed" in bp_entity["minecraft:entity"].get("events", {}).get("eouser:awaken", {}).get("set_property", {}),
        "awaken event must set the reveal property",
    )

    for texture_path in rp_desc["textures"].values():
        require((RP / (texture_path + ".png")).is_file(), "entity texture is missing: " + texture_path)

    geometry_key = rp_desc["geometry"]["default"]
    geometry = load_json(RP / "models" / "entity" / "imitator.geo.json")
    geometry_ids = {entry["description"]["identifier"] for entry in geometry["minecraft:geometry"]}
    require(geometry_key in geometry_ids, "client entity geometry does not exist in geometry file")

    require((RP / "animations" / "imitator.animation.json").is_file(), "animation file missing")
    require((RP / "animation_controllers" / "imitator.controller.json").is_file(), "animation controller missing")
    require((RP / "render_controllers" / "imitator.render.json").is_file(), "render controller missing")
    require((BP / "pack_icon.png").is_file(), "behavior pack icon missing")
    require((RP / "pack_icon.png").is_file(), "resource pack icon missing")
    require((RP / "texts" / "languages.json").is_file(), "resource pack language list missing")
    require((RP / "texts" / "pt_BR.lang").is_file(), "Portuguese localization missing")

    print("Cross-pack references and reveal property OK.")
    print("Script entry OK:", script_path.relative_to(ROOT))


def write_pack(source: Path, destination: Path) -> None:
    with zipfile.ZipFile(destination, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for path in sorted(source.rglob("*")):
            if path.is_file():
                archive.write(path, path.relative_to(source).as_posix())


def package() -> Path:
    BUILD.mkdir(exist_ok=True)
    bp_file = BUILD / "The-Imitator-BP.mcpack"
    rp_file = BUILD / "The-Imitator-RP.mcpack"
    addon_file = BUILD / "The-Imitator-Bedrock.mcaddon"

    write_pack(BP, bp_file)
    write_pack(RP, rp_file)

    with zipfile.ZipFile(addon_file, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        archive.write(bp_file, bp_file.name)
        archive.write(rp_file, rp_file.name)

    with zipfile.ZipFile(addon_file, "r") as outer:
        names = set(outer.namelist())
        require(bp_file.name in names and rp_file.name in names, ".mcaddon must contain both .mcpack files")
        for pack_name in (bp_file.name, rp_file.name):
            data = outer.read(pack_name)
            with zipfile.ZipFile(BytesIO(data), "r") as pack:
                require("manifest.json" in pack.namelist(), pack_name + " must contain manifest.json at its root")

    print("PACKAGE OK:", addon_file.relative_to(ROOT))
    print("SIZE:", addon_file.stat().st_size, "bytes")
    return addon_file


if __name__ == "__main__":
    validate()
    package()
