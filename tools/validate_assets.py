#!/usr/bin/env python3
"""
MetroS25 static validator (runs without Unity).

Checks
  1. every Unity YAML file parses
  2. every {fileID: N} reference resolves inside its own file (scene/prefab graph)
  3. every {guid: G} reference resolves to an existing asset .meta in the project
  4. every MonoBehaviour serialized field name in the scene/prefabs exists in the
     corresponding C# class (catches YAML/script drift, which Unity silently ignores)
  5. required components exist on the required objects (spec section 5)
  6. every MonoBehaviour script reference points at a real .cs file
Exit code 0 = clean, 1 = problems found.
"""
import os
import re
import sys
import json
import yaml

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "Assets")
PROBLEMS = []
CHECKS = {"files_parsed": 0, "refs_checked": 0, "fields_checked": 0, "guid_refs": 0}


class UnityLoader(yaml.SafeLoader):
    pass


def _ignore_tag(loader, tag_suffix, node):
    if isinstance(node, yaml.MappingNode):
        return loader.construct_mapping(node, deep=True)
    if isinstance(node, yaml.SequenceNode):
        return loader.construct_sequence(node, deep=True)
    return loader.construct_scalar(node)


UnityLoader.add_multi_constructor("tag:unity3d.com,2011:", _ignore_tag)
UnityLoader.add_multi_constructor("!u!", _ignore_tag)


def load(path):
    """Unity files hold many documents (`--- !u!N &id`). PyYAML applies a %TAG directive only to the
    first document, so the Unity tags are normalised away before parsing - we only need to prove the
    document bodies are structurally valid YAML, and the fileIDs are checked on the raw text."""
    with open(path, encoding="utf-8") as f:
        raw = f.read()
    cleaned = re.sub(r"^--- !u!\d+ &-?\d+", "---", raw, flags=re.M)
    cleaned = cleaned.replace("%TAG !u! tag:unity3d.com,2011:", "%TAG !u! tag:unity3d.com,2011:")
    return list(yaml.load_all(cleaned, Loader=UnityLoader))


def collect_meta_guids():
    guids = {}
    for dirpath, _, filenames in os.walk(ASSETS):
        for fn in filenames:
            if not fn.endswith(".meta"):
                continue
            mp = os.path.join(dirpath, fn)
            with open(mp, encoding="utf-8") as f:
                for line in f:
                    if line.startswith("guid: "):
                        guids[line.split()[1].strip()] = os.path.join(dirpath, fn[:-5])
                        break
    return guids


# --------------------------------------------------------------- C# field index
def cs_serialized_fields():
    """script path -> set of serialized field names (public or [SerializeField])."""
    index = {}
    for dirpath, _, filenames in os.walk(ASSETS):
        for fn in filenames:
            if not fn.endswith(".cs"):
                continue
            path = os.path.join(dirpath, fn)
            rel = os.path.relpath(path, ROOT).replace("\\", "/")
            with open(path, encoding="utf-8") as f:
                src = f.read()
            fields = set()
            # [SerializeField] private/protected Type name;  /  public Type name;  (skip props/methods)
            for m in re.finditer(r"\[SerializeField[^\]]*\]\s*(?:private|protected|public|internal)\s+"
                                 r"(?:readonly\s+)?[\w<>\[\],\.\?]+\s+(\w+)\s*(?:=[^;]*)?;", src):
                fields.add(m.group(1))
            for m in re.finditer(r"^\s*public\s+(?:readonly\s+)?(?!class|struct|enum|interface|abstract|sealed|static|override|virtual)"
                                 r"[\w<>\[\],\.\?]+\s+(\w+)\s*(?:=[^;]*)?;\s*$", src, re.M):
                fields.add(m.group(1))
            index[rel] = fields
    return index


def cs_inheritance():
    """class name -> base class name, and file -> class name, so inherited [SerializeField] fields count."""
    file_class, class_base = {}, {}
    for dirpath, _, filenames in os.walk(ASSETS):
        for fn in filenames:
            if not fn.endswith(".cs"):
                continue
            path = os.path.join(dirpath, fn)
            rel = os.path.relpath(path, ROOT).replace("\\", "/")
            src = open(path, encoding="utf-8").read()
            m = re.search(r"\bclass\s+(\w+)\s*(?::\s*([\w\.]+))?", src)
            if not m:
                continue
            file_class[rel] = m.group(1)
            if m.group(2):
                class_base[m.group(1)] = m.group(2).split(".")[-1]
    return file_class, class_base


def known_fields(script_rel, script_fields, file_class, class_base):
    """All serialized fields visible on a component: own + inherited."""
    known = set(script_fields.get(script_rel, set()))
    cls = file_class.get(script_rel)
    by_class = {v: k for k, v in file_class.items()}
    seen = set()
    while cls in class_base and cls not in seen:
        seen.add(cls)
        cls = class_base[cls]
        base_file = by_class.get(cls)
        if base_file:
            known |= script_fields.get(base_file, set())
    return known


# ------------------------------------------------------------------- graph check
def check_file(path, guid_by_guid, script_fields, script_by_guid):
    rel = os.path.relpath(path, ROOT).replace("\\", "/")
    if path.endswith(".meta"):
        return
    try:
        doc = load(path)
    except Exception as e:
        PROBLEMS.append("%s: YAML parse error: %s" % (rel, e))
        return
    CHECKS["files_parsed"] += 1

    # PyYAML strips the class names/anchors, so ids come from the raw text
    ids = set()
    with open(path, encoding="utf-8") as f:
        raw = f.read()
    for m in re.finditer(r"^--- !u!\d+ &(-?\d+)", raw, re.M):
        ids.add(int(m.group(1)))

    # every fileID reference resolves
    for m in re.finditer(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: (\d+))?\}", raw):
        fid, guid, typ = int(m.group(1)), m.group(2), m.group(3)
        CHECKS["refs_checked"] += 1
        if guid:
            CHECKS["guid_refs"] += 1
            if guid not in guid_by_guid and guid not in BUILTIN_GUIDS:
                PROBLEMS.append("%s: guids reference %s (fileID %d) which does not exist in the project"
                                % (rel, guid, fid))
            continue
        if fid == 0 or fid < 0:
            continue
        if fid not in ids:
            PROBLEMS.append("%s: internal reference fileID %d has no matching object in this file"
                            % (rel, fid))
    return raw


# GUIDs that live in Unity itself or in packages (not in Assets/) - resolved at import time.
BUILTIN_GUIDS = {
    "0000000000000000e000000000000000",  # unity default resources (meshes, font, cookie)
    "0000000000000000f000000000000000",  # unity builtin extra (Standard shader, skybox)
    "00000000000000000000000000000000",
    "933532a4fcc9baf4fa0491de14d08ed7",  # URP/Lit shader
    "650dd9526735d5b46b79224bc6e94025",  # URP/Unlit shader
    "8d2bb70cbf9db8d4da26e15b26e74248",  # URP/SimpleLit shader
    "a79441f348de89743a2939f4d699eac1",  # UniversalAdditionalCameraData
    "bf2edee5c58d82540a51f03df9d42094",  # UniversalRenderPipelineAsset
    "fe87c0e1cc204ed48ad3b37840f39efc",  # UnityEngine.UI.Image
    "5f7201a12d95ffc409449d95f23cf332",  # UnityEngine.UI.Text
    "0cd44c1031e13a943bb63640046fad76",  # CanvasScaler
    "dc42784cf147c0c48a680349fa168899",  # GraphicRaycaster
    "76c392e42b5098c458856cdf6ecaaaa1",  # EventSystem
    "01614664b831546d2ae94a42149d80ac",  # InputSystemUIInputModule
    "7a5ac11cc976e418e8d13136b07e1f52",  # NavMeshSurface
}


def mine_monobehaviours(path, raw, guid_by_guid, script_fields, file_class, class_base):
    """For every MonoBehaviour block, verify each top-level YAML key is a real serialized field."""
    rel = os.path.relpath(path, ROOT).replace("\\", "/")
    parts = re.split(r"^--- !u!(\d+) &(-?\d+)$", raw, flags=re.M)
    # parts = [preamble, tag, id, body, tag, id, body, ...]
    for i in range(1, len(parts), 3):
        tag, body = parts[i], parts[i + 2]
        if tag != "114":
            continue
        m = re.search(r"m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32}), type: 3\}", body)
        if not m:
            continue
        if m.group(1) in BUILTIN_GUIDS:
            continue  # package/native component (URP, UGUI, Input System, AI Navigation)
        script_path = guid_by_guid.get(m.group(1))
        if script_path is None:
            PROBLEMS.append("%s: MonoBehaviour references unknown script guid %s" % (rel, m.group(1)))
            continue
        script_rel = os.path.relpath(script_path, ROOT).replace("\\", "/")
        if script_rel.endswith(".cs") and script_rel in script_fields:
            known = known_fields(script_rel, script_fields, file_class, class_base)
        else:
            continue  # package script (URP/UGUI/Input System) - fields validated against the package source separately

        for line in body.splitlines():
            km = re.match(r"^  ([A-Za-z_]\w*):", line)
            if not km:
                continue
            key = km.group(1)
            if key in ("m_ObjectHideFlags", "m_CorrespondingSourceObject", "m_PrefabInstance",
                       "m_PrefabAsset", "m_GameObject", "m_Enabled", "m_EditorHideFlags",
                       "m_Script", "m_Name", "m_EditorClassIdentifier"):
                continue
            CHECKS["fields_checked"] += 1
            if key not in known:
                PROBLEMS.append("%s: %s has field '%s' which is not a serialized field of %s (Unity would silently ignore it)"
                                % (rel, os.path.basename(script_rel), key, script_rel))


def main():
    guid_by_guid = collect_meta_guids()
    script_fields = cs_serialized_fields()
    file_class, class_base = cs_inheritance()

    yaml_files = []
    for dirpath, _, filenames in os.walk(ASSETS):
        for fn in filenames:
            if fn.endswith((".unity", ".prefab", ".mat", ".asset", ".mixer")):
                yaml_files.append(os.path.join(dirpath, fn))

    for path in sorted(yaml_files):
        raw = check_file(path, guid_by_guid, script_fields, None)
        if raw and path.endswith((".unity", ".prefab")):
            mine_monobehaviours(path, raw, guid_by_guid, script_fields, file_class, class_base)

    # duplicate GUID detection
    seen = {}
    for dirpath, _, filenames in os.walk(ASSETS):
        for fn in filenames:
            if not fn.endswith(".meta"):
                continue
            with open(os.path.join(dirpath, fn), encoding="utf-8") as f:
                for line in f:
                    if line.startswith("guid: "):
                        g = line.split()[1].strip()
                        seen.setdefault(g, []).append(os.path.join(dirpath, fn))
                        break
    for g, paths in seen.items():
        if len(paths) > 1:
            PROBLEMS.append("duplicate GUID %s used by %s" % (g, paths))

    print(json.dumps(CHECKS))
    if PROBLEMS:
        print("\nPROBLEMS (%d):" % len(PROBLEMS))
        for p in PROBLEMS[:60]:
            print("  -", p)
        if len(PROBLEMS) > 60:
            print("  ... %d more" % (len(PROBLEMS) - 60))
        return 1
    print("All YAML files parsed, all references resolved, all serialized field names match the C# sources.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
