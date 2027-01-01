#!/usr/bin/env python3
"""
MetroS25 - Unity asset generator (scene / prefabs / materials / .meta).

Why a generator instead of hand-written YAML:
  * deterministic GUIDs (md5 of asset path) so scene <-> script references never drift
  * every fileID cross-reference is resolved programmatically, so the scene cannot
    contain a dangling reference that a human typo would introduce
  * the same script can re-emit the scene after any change

Run:  python3 tools/gen_unity_assets.py
"""
import hashlib
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "Assets")

# ---------------------------------------------------------------- GUID registry
BUILTIN_RESOURCES = "0000000000000000e000000000000000"  # unity default resources
BUILTIN_EXTRA = "0000000000000000f000000000000000"      # unity builtin extra

GUID_URP_LIT = "933532a4fcc9baf4fa0491de14d08ed7"
GUID_URP_UNLIT = "650dd9526735d5b46b79224bc6e94025"
GUID_UI_IMAGE = "fe87c0e1cc204ed48ad3b37840f39efc"
GUID_UI_TEXT = "5f7201a12d95ffc409449d95f23cf332"
GUID_UI_CANVASSCALER = "0cd44c1031e13a943bb63640046fad76"
GUID_UI_RAYCASTER = "dc42784cf147c0c48a680349fa168899"
GUID_UI_EVENTSYSTEM = "76c392e42b5098c458856cdf6ecaaaa1"
GUID_INPUT_UI_MODULE = "01614664b831546d2ae94a42149d80ac"
GUID_NAVMESH_SURFACE = "7a5ac11cc976e418e8d13136b07e1f52"
GUID_URP_CAMERA_DATA = "a79441f348de89743a2939f4d699eac1"

MESH = {"Cube": 10202, "Cylinder": 10206, "Sphere": 10207,
        "Capsule": 10208, "Plane": 10209, "Quad": 10210}
FONT_DEFAULT = 10102

LAYER_DEFAULT, LAYER_UI, LAYER_PLAYER, LAYER_ENEMY, LAYER_ENV = 0, 5, 8, 9, 10
MASK_ALL = 4294967295
MASK_NO_PLAYER = 4294967295 & ~(1 << LAYER_PLAYER)   # player must not block own shots
MASK_ENV_ONLY = 1 << LAYER_ENV
MASK_ENV_DEFAULT = (1 << LAYER_ENV) | 1               # enemy LOS / vision
MASK_ENEMY_ONLY = 1 << LAYER_ENEMY
# Enemy vision: geometry only (Default + Environment). Player and Enemy are excluded, otherwise the
# LOS Linecast hits the player's own capsule and awareness can never rise.
MASK_VISION_GEOMETRY = (1 << LAYER_ENV) | 1
# Enemy attack: geometry + Player. Enemy layer excluded so a shot never detonates on the shooter.
MASK_ATTACK = (1 << LAYER_ENV) | 1 | (1 << LAYER_PLAYER)


def guid_of(rel_path):
    return hashlib.md5(rel_path.replace("\\", "/").encode("utf-8")).hexdigest()


def asset_ref(rel_path, file_id=2100000, type_=2):
    """Reference to a project asset (material/shader/mesh/prefab)."""
    return {"fileID": file_id, "guid": guid_of(rel_path), "type": type_}


# ---------------------------------------------------------------- scene builder
class Node:
    _next = 100000

    def __init__(self, name, parent=None, pos=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1),
                 layer=LAYER_DEFAULT, tag="Untagged", active=True, ui=False):
        Node._next += 2
        self.go_id = Node._next
        self.tr_id = Node._next + 1
        self.name = name
        self.parent = parent
        self.children = []
        self.pos, self.rot, self.scale = pos, rot, scale
        self.layer, self.tag, self.active, self.ui = layer, tag, active, ui
        self.anchor_min = (0, 0)
        self.anchor_max = (1, 1)
        self.offset_min = (0, 0)
        self.offset_max = (0, 0)
        self.pivot = (0.5, 0.5)
        self.anchored_pos = (0, 0)
        self.size_delta = (100, 100)
        self.comps = []
        if parent is not None:
            parent.children.append(self)

    # -- component helpers ---------------------------------------------------
    def add(self, kind, fields=None):
        c = Comp(kind, fields or {}, None)
        self.comps.append(c)
        return c

    def mono(self, script_rel, fields=None):
        c = Comp("MonoBehaviour", fields or {}, script_rel)
        self.comps.append(c)
        return c

    def comp(self, kind):
        for c in self.comps:
            if c.kind == kind:
                return c
        return None

    # -- convenience references ---------------------------------------------
    def t(self):
        return {"fileID": self.tr_id}

    def g(self):
        return {"fileID": self.go_id}

    def c(self, kind):
        return {"fileID": self.comp(kind).fid}


class Comp:
    _next = 700000

    def __init__(self, kind, fields, script_rel):
        Comp._next += 2
        self.fid = Comp._next
        self.kind = kind
        self.fields = fields
        self.script_rel = script_rel


# ---------------------------------------------------------------- YAML writers
def v3(t):
    return "{x: %s, y: %s, z: %s}" % tuple(flo(x) for x in t)


def v2(t):
    return "{x: %s, y: %s}" % tuple(flo(x) for x in t)


def v4(t):
    return "{r: %s, g: %s, b: %s, a: %s}" % tuple(flo(x) for x in t)


def flo(x):
    if isinstance(x, bool):
        return "1" if x else "0"
    if isinstance(x, int):
        return str(x)
    s = ("%.6f" % float(x)).rstrip("0").rstrip(".")
    return s if s not in ("-0", "") else "0"


def ref(o):
    return "{fileID: %d}" % o


def rref(o):
    """Serialized object reference (may be null)."""
    if o is None:
        return "{fileID: 0}"
    return "{fileID: %d}" % o


def aref(a):
    """Asset reference: fileID + guid + type."""
    if isinstance(a, str):
        return "{fileID: 2100000, guid: %s, type: 2}" % guid_of(a)
    if isinstance(a, dict):
        return "{fileID: %d, guid: %s, type: %d}" % (a.get("fileID", 2100000), a.get("guid"), a.get("type", 2))
    return "{fileID: 0}"


def shader_ref(shader_path):
    return "{fileID: 4800000, guid: %s, type: 3}" % guid_of(shader_path)


def script_ref(script_rel):
    return "{fileID: 11500000, guid: %s, type: 3}" % guid_of("Assets/" + script_rel)


class BlockMap(dict):
    """A mapping that must be written in YAML *block* style.

    Unity writes built-in value types (Vector2/3/4, Color, Quaternion) inline as {...}, but
    serializable classes such as UnityEngine.UI.FontData are always written as nested blocks:

        m_FontData:
          m_Font: {fileID: 10102, guid: 0000000000000000e000000000000000, type: 0}
          m_FontSize: 28
          ...

    Inline style there makes the Editor reject the whole scene with
    "Parser Failure ... Expected closing '}'".
    """


def emit_value(key, val, indent):
    pad = " " * indent
    if isinstance(val, BlockMap):
        lines = ["%s%s:" % (pad, key)]
        for k, v in val.items():
            if isinstance(v, dict):
                inner = ", ".join("%s: %s" % (ik, iv) for ik, iv in v.items())
                lines.append("%s  %s: {%s}" % (pad, k, inner))
            elif isinstance(v, (int, float)) and not isinstance(v, bool):
                lines.append("%s  %s: %s" % (pad, k, flo(v)))
            else:
                lines.append("%s  %s: %s" % (pad, k, v))
        return "\n".join(lines)
    if isinstance(val, dict):
        inner = ", ".join("%s: %s" % (k, v if isinstance(v, (int, float)) else v) for k, v in val.items())
        return "%s%s: %s" % (pad, key, "{" + inner + "}")
    if isinstance(val, bool):
        return "%s%s: %d" % (pad, key, 1 if val else 0)
    if isinstance(val, str):
        return "%s%s: %s" % (pad, key, val)
    if isinstance(val, (int, float)):
        return "%s%s: %s" % (pad, key, flo(val))
    if isinstance(val, list):
        lines = ["%s%s:" % (pad, key)]
        for item in val:
            if isinstance(item, dict):
                # single-key mapping (arrays of structs)
                first = True
                for k, v in item.items():
                    if first:
                        lines.append("%s- %s: %s" % (pad, k, v if isinstance(v, str) else flo(v)))
                        first = False
                    else:
                        lines.append("%s  %s: %s" % (pad, k, v if isinstance(v, str) else flo(v)))
            else:
                lines.append("%s- %s" % (pad, item))
        return "\n".join(lines)
    raise TypeError("unsupported value type %r" % (val,))


def emit_go(n, is_scene=True):
    comps = ["%s- component: {fileID: %d}" % (" " * 2, n.tr_id)]
    comps += ["%s- component: {fileID: %d}" % (" " * 2, c.fid) for c in n.comps]
    return "\n".join([
        "--- !u!1 &%d" % n.go_id,
        "GameObject:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  serializedVersion: 6",
        "  m_Component:",
    ] + comps + [
        "  m_Layer: %d" % n.layer,
        "  m_Name: %s" % n.name,
        "  m_TagString: %s" % n.tag,
        "  m_Icon: {fileID: 0}",
        "  m_NavMeshLayer: 0",
        "  m_StaticEditorFlags: 0",
        "  m_IsActive: %d" % (1 if n.active else 0),
    ])


def emit_transform(n):
    children = ["%s- {fileID: %d}" % (" " * 4, ch.tr_id) for ch in n.children]
    lines = [
        "--- !u!%d &%d" % (224 if n.ui else 4, n.tr_id),
        "%s:" % ("RectTransform" if n.ui else "Transform"),
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: %d}" % n.go_id,
        "  serializedVersion: 2",
        "  m_LocalRotation: %s" % euler_to_quat(n.rot),
        "  m_LocalPosition: %s" % v3(n.pos),
        "  m_LocalScale: %s" % v3(n.scale),
        "  m_ConstrainProportionsScale: 0",
        "  m_Children:" if children else "  m_Children: []",
    ]
    lines += children
    lines += [
        "  m_Father: {fileID: %d}" % (n.parent.tr_id if n.parent else 0),
    ]
    if n.ui:
        lines += [
            "  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}",
            "  m_AnchorMin: %s" % v2(n.anchor_min),
            "  m_AnchorMax: %s" % v2(n.anchor_max),
            "  m_AnchoredPosition: %s" % v2(n.anchored_pos),
            "  m_SizeDelta: %s" % v2(n.size_delta),
            "  m_Pivot: %s" % v2(n.pivot),
        ]
    else:
        lines += ["  m_LocalEulerAnglesHint: {x: %s, y: %s, z: %s}" % tuple(flo(x) for x in n.rot)]
    return "\n".join(lines)


def euler_to_quat(rot):
    import math
    rx, ry, rz = [math.radians(a) for a in rot]
    cx, sx = math.cos(rx / 2), math.sin(rx / 2)
    cy, sy = math.cos(ry / 2), math.sin(ry / 2)
    cz, sz = math.cos(rz / 2), math.sin(rz / 2)
    w = cx * cy * cz + sx * sy * sz
    x = sx * cy * cz - cx * sy * sz
    y = cx * sy * cz + sx * cy * sz
    z = cx * cy * sz - sx * sy * cz
    return "{x: %s, y: %s, z: %s, w: %s}" % (flo(x), flo(y), flo(z), flo(w))


def emit_comp(n, c):
    # Unity always writes "MonoBehaviour:" as the document root key for class 114 - the concrete
    # type (Text, Image, CanvasScaler, NavMeshSurface, ...) is identified by m_Script's guid.
    # Emitting the type name instead makes the Editor bail out with
    # "Parser Failure ... Expected closing '}'" and "broken GameObject reference. Fixing.".
    class_id = "114" if c.kind == "MonoBehaviour" else str(c.kind_tag())
    root_key = "MonoBehaviour" if class_id == "114" else c.kind
    head = [
        "--- !u!%s &%d" % (class_id, c.fid),
        "%s:" % root_key,
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: %d}" % n.go_id,
        "  m_Enabled: %d" % c.fields.pop("_enabled", 1),
    ]
    if c.kind == "MonoBehaviour":
        head += [
            "  m_EditorHideFlags: 0",
            "  m_Script: %s" % script_ref(c.script_rel),
            "  m_Name: ",
            "  m_EditorClassIdentifier: ",
        ]
    elif class_id == "114":
        # m_Script already lives in c.fields; only the remaining boilerplate is missing.
        head += [
            "  m_EditorHideFlags: 0",
            "  m_Name: ",
            "  m_EditorClassIdentifier: ",
        ]
    body = []
    for k, v in c.fields.items():
        body.append(emit_value(k, v, 2))
    return "\n".join(head + body)


KIND_TAGS = {
    "Transform": 4, "RectTransform": 224, "Camera": 20, "Light": 108, "MeshFilter": 33,
    "MeshRenderer": 23, "BoxCollider": 65, "MeshCollider": 64, "CapsuleCollider": 136,
    "CharacterController": 143, "AudioSource": 82, "Canvas": 223, "CanvasRenderer": 222,
    "NavMeshAgent": 195, "MonoBehaviour": 114, "SphereCollider": 135,
}
Comp.kind_tag = lambda self: KIND_TAGS[self.kind]
