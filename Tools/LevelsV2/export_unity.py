"""Write LevelsV2 (JSON + .meta) and LevelCatalogV2.asset into a Unity project.
Usage: python3 export_unity.py LEVEL_DIR UNITY_PROJECT_ROOT"""
import json
import os
import shutil
import sys
import uuid

CATALOG_SCRIPT_GUID = "56b33c75f6a5f9d48963a331a6b3fc25"


def guid():
    return uuid.uuid4().hex


def existing_guid(meta_path):
    if os.path.exists(meta_path):
        for line in open(meta_path):
            if line.startswith("guid:"):
                return line.split()[1]
    return None


def write_meta(path, g, importer):
    with open(path, "w", newline="\n") as f:
        if importer == "folder":
            f.write("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % g)
        elif importer == "text":
            f.write("fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % g)
        else:
            f.write("fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % g)


def main():
    src, root = sys.argv[1], sys.argv[2]
    data = os.path.join(root, "Assets", "Game", "Data")
    out = os.path.join(data, "LevelsV2")
    os.makedirs(out, exist_ok=True)
    if not os.path.exists(out + ".meta"):
        write_meta(out + ".meta", guid(), "folder")
    guids = []
    for lv in range(1, 51):
        name = "Level_%03d.json" % lv
        dst = os.path.join(out, name)
        if lv == 1:
            shutil.copyfile(os.path.join(data, "Levels", name), dst)
        else:
            level = json.load(open(os.path.join(src, name)))
            level["level"] = lv
            with open(dst, "w", newline="\n") as f:
                json.dump(level, f, ensure_ascii=False, indent=2)
                f.write("\n")
        g = existing_guid(dst + ".meta") or guid()
        write_meta(dst + ".meta", g, "text")
        guids.append(g)
    cat = os.path.join(data, "LevelCatalogV2.asset")
    with open(cat, "w", newline="\n") as f:
        f.write("%%YAML 1.1\n%%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n"
                "  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n"
                "  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n"
                "  m_Script: {fileID: 11500000, guid: %s, type: 3}\n  m_Name: LevelCatalogV2\n"
                "  m_EditorClassIdentifier: Assembly-CSharp::CarJam.LevelCatalog\n  levels:\n" % CATALOG_SCRIPT_GUID)
        for g in guids:
            f.write("  - {fileID: 4900000, guid: %s, type: 3}\n" % g)
    g = existing_guid(cat + ".meta") or guid()
    write_meta(cat + ".meta", g, "asset")
    print("wrote", len(guids), "levels to", out)


if __name__ == "__main__":
    main()
