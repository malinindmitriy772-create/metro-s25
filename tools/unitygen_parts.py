#!/usr/bin/env python3
"""Builds the MetroS25 tunnel vertical slice: materials, VFX prefabs, the full scene, and every .meta file."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from unitygen_core import *  # noqa

MAT_LIT = "Assets/Materials/"
M = {
    "TunnelConcrete": dict(base=(0.19, 0.19, 0.18, 1), metallic=0.0, smooth=0.12),
    "TunnelRust": dict(base=(0.26, 0.15, 0.09, 1), metallic=0.25, smooth=0.22),
    "TunnelPipe": dict(base=(0.13, 0.14, 0.14, 1), metallic=0.65, smooth=0.45),
    "WeaponMetal": dict(base=(0.09, 0.09, 0.10, 1), metallic=0.80, smooth=0.55),
    "EnemyFlesh": dict(base=(0.28, 0.22, 0.19, 1), metallic=0.0, smooth=0.30),
    "EnemyRag": dict(base=(0.16, 0.14, 0.12, 1), metallic=0.0, smooth=0.18),
    "LampEmissive": dict(base=(0.9, 0.75, 0.45, 1), metallic=0.0, smooth=0.5,
                         emission=(1.0, 0.78, 0.42, 1), keyword=True),
    "FlameEmissive": dict(base=(1.0, 0.55, 0.15, 1), metallic=0.0, smooth=0.2,
                          emission=(1.0, 0.52, 0.14, 1), keyword=True),
    "LedEmissive": dict(base=(0.15, 1.0, 0.3, 1), metallic=0.0, smooth=0.4,
                        emission=(0.15, 1.0, 0.3, 1), keyword=True),
}
CUSTOM_MATS = {
    "VolumetricCone": ("Assets/Shaders/VolumetricLightCone.shader",
                       [("_Intensity", 1.15), ("_DepthFadeDistance", 1.25), ("_EdgeSoftness", 2.4),
                        ("_DistanceFade", 1.8), ("_NoiseStrength", 0.45)],
                       [("_ConeColor", (1.0, 0.90, 0.72, 0.22))]),
    "GasMaskGlass": ("Assets/Shaders/GasMaskGlass.shader",
                     [("_MaskOpacity", 0.0), ("_Condensation", 0.25), ("_CrackLevel", 0.0),
                      ("_WipeProgress", 0.0), ("_BreathFog", 0.12), ("_ChromaticAmount", 0.006),
                      ("_VignetteStrength", 0.85)],
                     [("_TintColor", (0.06, 0.09, 0.08, 0.55))]),
}

PREFABS = {
    "Bullet": ("Sphere", (0.03, 0.03, 0.06), "VfxSpark" if False else "WeaponMetal"),
    "Tracer": ("Cube", (0.012, 0.012, 1.2), "LampEmissive"),
    "MuzzleFlash": ("Sphere", (0.16, 0.16, 0.16), "LampEmissive"),
    "ShellCasing": ("Cylinder", (0.02, 0.035, 0.02), "TunnelPipe"),
    "Spark": ("Sphere", (0.05, 0.05, 0.05), "FlameEmissive"),
    "WallDecal": ("Quad", (0.28, 0.28, 0.28), "TunnelRust"),
}


# --------------------------------------------------------------------- materials
def material_text(name, shader, floats, colors, keywords):
    lines = [
        "%YAML 1.1",
        "%TAG !u! tag:unity3d.com,2011:",
        "--- !u!21 &2100000",
        "Material:",
        "  serializedVersion: 8",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_Name: %s" % name,
        "  m_Shader: %s" % shader,
        "  m_Parent: {fileID: 0}",
        "  m_ModifiedSerializedProperties: 0",
        "  m_ValidKeywords:" if keywords else "  m_ValidKeywords: []",
    ]
    for kw in keywords:
        lines.append("  - %s" % kw)
    lines += [
        "  m_InvalidKeywords: []",
        "  m_LightmapFlags: 4",
        "  m_EnableInstancingVariants: 0",
        "  m_DoubleSidedGI: 0",
        "  m_CustomRenderQueue: -1",
        "  stringTagMap: {}",
        "  disabledShaderPasses: []",
        "  m_LockedProperties: ",
        "  m_SavedProperties:",
        "    serializedVersion: 3",
        "    m_TexEnvs: []",
        "    m_Ints: []",
    ]
    if floats:
        lines.append("    m_Floats:")
        for k, v in floats:
            lines.append("    - %s: %s" % (k, flo(v)))
    else:
        lines.append("    m_Floats: []")
    if colors:
        lines.append("    m_Colors:")
        for k, v in colors:
            lines.append("    - %s: %s" % (k, v4(v)))
    else:
        lines.append("    m_Colors: []")
    return "\n".join(lines) + "\n"


def write_materials():
    os.makedirs(os.path.join(ASSETS, "Materials"), exist_ok=True)
    for name, cfg in M.items():
        floats = [("_Metallic", cfg["metallic"]), ("_Smoothness", cfg["smooth"])]
        colors = [("_BaseColor", cfg["base"])]
        keywords = []
        if cfg.get("emission"):
            floats.append(("_EmissionEnabled", 1))
            colors.append(("_EmissionColor", cfg["emission"]))
        if cfg.get("keyword"):
            keywords.append("_EMISSION")
        path = os.path.join(ASSETS, "Materials", name + ".mat")
        with open(path, "w", encoding="utf-8") as f:
            f.write(material_text(name, "{fileID: 4800000, guid: %s, type: 3}" % GUID_URP_LIT,
                                  floats, colors, keywords))
    for name, (shader, floats, colors) in CUSTOM_MATS.items():
        path = os.path.join(ASSETS, "Materials", name + ".mat")
        with open(path, "w", encoding="utf-8") as f:
            f.write(material_text(name, shader_ref(shader), floats, colors, []))


# ---------------------------------------------------------------------- prefabs
def mesh_fields(mesh_name):
    return {"m_Mesh": "{fileID: %d, guid: %s, type: 0}" % (MESH[mesh_name], BUILTIN_RESOURCES)}


def renderer_fields(mat_names, cast_shadows=1):
    """MeshRenderer body, 2-space base indentation (fits emit_raw_component)."""
    mats = ["  - %s" % aref(m if m.startswith("Assets/") else MAT_LIT + m + ".mat") for m in mat_names]
    return [
        "  m_Enabled: 1",
        "  m_CastShadows: %d" % cast_shadows,
        "  m_ReceiveShadows: 1",
        "  m_DynamicOccludee: 1",
        "  m_StaticShadowCaster: 0",
        "  m_MotionVectors: 1",
        "  m_LightProbeUsage: 1",
        "  m_ReflectionProbeUsage: 1",
        "  m_RayTracingMode: 2",
        "  m_RayTraceProcedural: 0",
        "  m_RenderingLayerMask: 1",
        "  m_RendererPriority: 0",
        "  m_Materials:",
    ] + mats + [
        "  m_StaticBatchInfo:",
        "    firstSubMesh: 0",
        "    subMeshCount: 0",
        "  m_StaticBatchRoot: {fileID: 0}",
        "  m_ProbeAnchor: {fileID: 0}",
        "  m_LightProbeVolumeOverride: {fileID: 0}",
        "  m_ScaleInLightmap: 1",
        "  m_ReceiveGI: 1",
        "  m_PreserveUVs: 0",
        "  m_IgnoreNormalsForChartDetection: 0",
        "  m_ImportantGI: 0",
        "  m_StitchLightmapSeams: 0",
        "  m_SelectedEditorRenderState: 3",
        "  m_MinimumChartSize: 4",
        "  m_AutoUVMaxDistance: 0.5",
        "  m_AutoUVMaxAngle: 89",
        "  m_LightmapParameters: {fileID: 0}",
        "  m_SortingLayerID: 0",
        "  m_SortingLayer: 0",
        "  m_SortingOrder: 0",
        "  m_AdditionalVertexStreams: {fileID: 0}",
    ]


def emit_raw_component(kind, tag, fid, go_id, extra_lines):
    # Class 114 documents always use "MonoBehaviour:" as their root key in Unity's YAML - the
    # concrete component type is identified by m_Script. Writing e.g. "Image:" instead makes the
    # Editor report a parser failure / broken GameObject reference for the whole scene.
    root_key = "MonoBehaviour" if tag == 114 else kind
    head = [
        "--- !u!%d &%d" % (tag, fid),
        "%s:" % root_key,
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: %d}" % go_id,
    ]
    extra = list(extra_lines)
    if tag == 114:
        joined = "\n".join(extra)
        for key, default in (("m_Enabled", "  m_Enabled: 1"),
                             ("m_EditorHideFlags", "  m_EditorHideFlags: 0"),
                             ("m_Name", "  m_Name: "),
                             ("m_EditorClassIdentifier", "  m_EditorClassIdentifier: ")):
            if key not in joined:
                extra.append(default)
    return "\n".join(head + extra)


class RawComp:
    _next = 900000

    def __init__(self, kind, tag, lines):
        RawComp._next += 2
        self.fid = RawComp._next
        self.kind, self.tag, self.lines = kind, tag, lines


def build_prefab(name, mesh, scale, material):
    root = Node(name)
    root.add("MeshFilter", mesh_fields(mesh))
    rc = RawComp("MeshRenderer", 23, renderer_fields([material]))
    root.comps.append(rc)
    root.scale = scale

    extra = ""
    if name == "MuzzleFlash":
        light = Node("FlashLight", root)
        light.comps.append(LightComp("Point", (1.0, 0.78, 0.45, 1), 6.0, 4.0, 0))
    if name == "Tracer":
        root.rot = (0, 0, 0)

    body = [emit_go(root), emit_transform(root)]
    children_extra = []
    for ch in root.children:
        children_extra.append(emit_tree(ch))
    for c in root.comps:
        if isinstance(c, RawComp):
            body.append(emit_raw_component(c.kind, c.tag, c.fid, root.go_id, c.lines))
        else:
            body.append(emit_comp(root, c))
    body += children_extra
    return "\n".join(["%YAML 1.1", "%TAG !u! tag:unity3d.com,2011:"] + body) + "\n"


def write_prefabs():
    os.makedirs(os.path.join(ASSETS, "Prefabs"), exist_ok=True)
    for name, (mesh, scale, mat) in PREFABS.items():
        with open(os.path.join(ASSETS, "Prefabs", name + ".prefab"), "w", encoding="utf-8") as f:
            f.write(build_prefab(name, mesh, scale, mat))


# ---------------------------------------------------------------- component lib
def light_fields(light_type, color, intensity, range_, spot_angle, shadows=2):
    """light_type: Spot / Point / Directional."""
    kind = {"Spot": 0, "Directional": 1, "Point": 2}[light_type]
    lines = [
        "  m_Enabled: 1",
        "  serializedVersion: 11",
        "  m_Type: %d" % kind,
        "  m_Shape: 0",
        "  m_Color: %s" % v4(color),
        "  m_Intensity: %s" % flo(intensity),
        "  m_Range: %s" % flo(range_),
        "  m_SpotAngle: %s" % flo(spot_angle if spot_angle else 30),
        "  m_InnerSpotAngle: %s" % flo((spot_angle or 30) * 0.55),
        "  m_CookieSize: 10",
        "  m_Shadows:",
        "    m_Type: %d" % shadows,
        "    m_Resolution: -1",
        "    m_CustomResolution: -1",
        "    m_Strength: 1",
        "    m_Bias: 0.05",
        "    m_NormalBias: 0.4",
        "    m_NearPlane: 0.2",
        "    m_CullingMatrixOverride:",
        "      e00: 1",
        "      e01: 0",
        "      e02: 0",
        "      e03: 0",
        "      e10: 0",
        "      e11: 1",
        "      e12: 0",
        "      e13: 0",
        "      e20: 0",
        "      e21: 0",
        "      e22: 1",
        "      e23: 0",
        "      e30: 0",
        "      e31: 0",
        "      e32: 0",
        "      e33: 1",
        "    m_UseCullingMatrixOverride: 0",
        "  m_Cookie: {fileID: 0}",
        "  m_DrawHalo: 0",
        "  m_Flare: {fileID: 0}",
        "  m_RenderMode: 0",
        "  m_CullingMask:",
        "    serializedVersion: 2",
        "    m_Bits: %d" % MASK_ALL,
        "  m_RenderingLayerMask: 1",
        "  m_Lightmapping: 4",
        "  m_LightShadowCasterMode: 0",
        "  m_AreaSize: {x: 1, y: 1}",
        "  m_BounceIntensity: 1",
        "  m_ColorTemperature: 6570",
        "  m_UseColorTemperature: 0",
        "  m_BoundingSphereOverride: {x: 0, y: 0, z: 0, w: 0}",
        "  m_UseBoundingSphereOverride: 0",
        "  m_UseViewFrustumForShadowCasterCull: 1",
        "  m_ShadowRadius: 0",
        "  m_ShadowAngle: 0",
    ]
    return lines


class LightComp(RawComp):
    def __init__(self, light_type, color, intensity, range_, spot_angle, shadows=2):
        RawComp.__init__(self, "Light", 108,
                         light_fields(light_type, color, intensity, range_, spot_angle, shadows))


class RendererComp(RawComp):
    def __init__(self, material, cast_shadows=1):
        RawComp.__init__(self, "MeshRenderer", 23, renderer_fields([material], cast_shadows))


def add_mesh(node, mesh, material, cast_shadows=1):
    node.add("MeshFilter", mesh_fields(mesh))
    node.comps.append(RendererComp(material, cast_shadows))


def emit_tree(n):
    out = [emit_go(n), emit_transform(n)]
    for c in n.comps:
        if isinstance(c, RawComp):
            out.append(emit_raw_component(c.kind, c.tag, c.fid, n.go_id, c.lines))
        else:
            out.append(emit_comp(n, c))
    for ch in n.children:
        out.append(emit_tree(ch))
    return "\n".join(out)
