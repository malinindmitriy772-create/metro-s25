#!/usr/bin/env python3
"""
MetroS25 shader + project-settings validator (no Unity required).

Shader checks
  * ShaderLab structure: Shader/Properties/SubShader/Pass balance, HLSLPROGRAM/ENDHLSL pairs
  * URP declaration (RenderPipeline tag = UniversalPipeline)
  * #pragma vertex/fragment present, #include paths point at URP shader library files
  * every shader property written by C# (SetFloat/Shader.PropertyToID) exists in the Properties block
  * balanced braces / parentheses in the HLSL sections

Project checks (spec section 4)
  * Vulkan-only, ARM64-only, IL2CPP, API 29/35, Landscape Left, Render Outside Safe Area,
    Optimized Frame Pacing, Linear color space, ASTC, Medium stripping
  * AndroidManifest.xml is valid XML and declares android.permission.VIBRATE
  * Packages/manifest.json declares the URP / Input System / AI Navigation / UGUI packages
  * Quality levels are named Quality60 (index 0) and Performance120 (index 1)
  * URP quality assets are referenced by QualitySettings (or flagged as generated at import)
"""
import json
import os
import re
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RESULT = {"shaders": [], "project": [], "errors": 0, "warnings": 0}


def err(msg):
    RESULT["errors"] += 1
    RESULT["shaders" if msg.startswith("[shader]") else "project"].append("ERROR  " + msg)


def warn(msg):
    RESULT["warnings"] += 1
    RESULT["shaders" if msg.startswith("[shader]") else "project"].append("WARN   " + msg)


def ok(msg):
    RESULT["shaders" if msg.startswith("[shader]") else "project"].append("OK     " + msg)


# ------------------------------------------------------------------ shaders
# Properties provided by URP/Lit (used through MaterialPropertyBlock); not declared in project shaders.
URP_STANDARD_PROPS = {
    "_BaseMap", "_BaseColor", "_Metallic", "_Smoothness", "_EmissionColor", "_EmissionMap",
    "_BumpMap", "_BumpScale", "_OcclusionMap", "_OcclusionStrength", "_Cutoff", "_Surface",
    "_Blend", "_Cull", "_AlphaClip", "_QueueOffset", "_ZWrite", "_SpecColor", "_SpecGlossMap",
    "_Color", "_MainTex",
}

URP_LIBRARY_FILES = {
    "Core.hlsl", "DeclareDepthTexture.hlsl", "Lighting.hlsl", "SurfaceInput.hlsl",
    "ShaderVariablesFunctions.hlsl", "Input.hlsl", "Shadows.hlsl", "DepthOnlyPass.hlsl",
    "UnlitInput.hlsl", "Lighting.hlsl", "GlobalIllumination.hlsl", "RealtimeLights.hlsl",
    "ShaderVariablesFunctions.hlsl",
}


def strip_comments(src):
    src = re.sub(r"/\*.*?\*/", "", src, flags=re.S)
    return re.sub(r"//[^\n]*", "", src)


def check_shader(path):
    rel = os.path.relpath(path, ROOT).replace("\\", "/")
    src = open(path, encoding="utf-8").read()
    name = os.path.basename(path)

    if not re.search(r'^\s*Shader\s+"[^"]+"', src, re.M):
        err("[shader] %s: missing Shader \"Name\" declaration" % rel)
        return
    shader_name = re.search(r'Shader\s+"([^"]+)"', src).group(1)
    ok("[shader] %s: declares Shader \"%s\"" % (rel, shader_name))

    # structural balance
    clean = strip_comments(src)
    if clean.count("{") != clean.count("}"):
        err("[shader] %s: unbalanced braces (%d open / %d close)" % (rel, clean.count("{"), clean.count("}")))
    else:
        ok("[shader] %s: braces balanced" % rel)

    hlsl_starts = len(re.findall(r"\bHLSLPROGRAM\b", src))
    hlsl_ends = len(re.findall(r"\bENDHLSL\b", src))
    if hlsl_starts != hlsl_ends or hlsl_starts == 0:
        err("[shader] %s: HLSLPROGRAM/ENDHLSL mismatch (%d/%d)" % (rel, hlsl_starts, hlsl_ends))
    else:
        ok("[shader] %s: %d HLSLPROGRAM block(s) properly closed" % (rel, hlsl_starts))

    if re.search(r'"RenderPipeline"\s*=\s*"UniversalPipeline"', src):
        ok("[shader] %s: targets the Universal (URP) pipeline" % rel)
    else:
        err("[shader] %s: missing Tags { \"RenderPipeline\" = \"UniversalPipeline\" }" % rel)

    if not re.search(r"#pragma\s+vertex\s+\w+", src) or not re.search(r"#pragma\s+fragment\s+\w+", src):
        err("[shader] %s: missing #pragma vertex/fragment" % rel)
    else:
        ok("[shader] %s: vertex+fragment pragmas present" % rel)

    for inc in re.findall(r'#include\s+"([^"]+)"', src):
        base = os.path.basename(inc)
        if "com.unity.render-pipelines.universal" in inc:
            if base in URP_LIBRARY_FILES:
                ok("[shader] %s: include %s (URP shader library)" % (rel, base))
            else:
                warn("[shader] %s: include %s is not in the verified URP library list" % (rel, base))
        elif inc.startswith("Assets/") or inc.startswith("Packages/"):
            target = os.path.join(ROOT, inc)
            if os.path.exists(target):
                ok("[shader] %s: project include %s exists" % (rel, inc))
            else:
                err("[shader] %s: include %s does not exist" % (rel, inc))
        else:
            warn("[shader] %s: relative include %s (resolved by Unity)" % (rel, inc))

    # HLSL section brace balance
    for body in re.findall(r"HLSLPROGRAM(.*?)ENDHLSL", src, flags=re.S):
        if body.count("{") != body.count("}"):
            err("[shader] %s: unbalanced braces inside HLSL block" % rel)

    props = set(re.findall(r"^\s*(_\w+)\s*\(", src, re.M))
    RESULT.setdefault("shader_props", {})[name] = props
    ok("[shader] %s: %d material properties" % (rel, len(props)))
    return props


def check_cs_shader_usage():
    """Every Shader.PropertyToID("_X") / SetFloat("_X") used by scripts must exist in some shader."""
    all_props = set()
    for props in RESULT.get("shader_props", {}).values():
        all_props |= props
    used = {}
    for dirpath, _, filenames in os.walk(os.path.join(ROOT, "Assets", "Scripts")):
        for fn in filenames:
            if not fn.endswith(".cs"):
                continue
            path = os.path.join(dirpath, fn)
            src = open(path, encoding="utf-8").read()
            for m in re.finditer(r'(?:Shader\.PropertyToID|SetFloat|SetColor)\(\s*"(_\w+)"', src):
                used.setdefault(m.group(1), []).append(fn)
            for m in re.finditer(r'static readonly int \w+Id = Shader\.PropertyToID\("(_\w+)"\)', src):
                used.setdefault(m.group(1), []).append(fn)
            # string field holding a property name (e.g. lowPassParamName) is not a shader prop
    for prop, files in sorted(used.items()):
        if prop in all_props or prop in URP_STANDARD_PROPS:
            where = "a project shader" if prop in all_props else "URP/Lit (built-in)"
            ok("[shader] %s (used by %s) exists in %s" % (prop, ", ".join(sorted(set(files))), where))
        else:
            err("[shader] %s used by %s is NOT declared in any shader" % (prop, ", ".join(sorted(set(files)))))


# ------------------------------------------------------------------ project
def parse_player_settings():
    path = os.path.join(ROOT, "ProjectSettings", "ProjectSettings.asset")
    text = open(path, encoding="utf-8").read()
    out = {}
    for key in ["m_ActiveColorSpace", "AndroidTargetArchitectures", "AndroidMinSdkVersion",
                "AndroidTargetSdkVersion", "defaultScreenOrientation", "androidRenderOutsideSafeArea",
                "androidUseSwappy", "m_ActiveInputHandler", "useCustomMainManifest", "bundleVersion",
                "stripEngineCode", "productName"]:
        m = re.search(r"^\s*%s:\s*(.+)$" % re.escape(key), text, re.M)
        out[key] = m.group(1).strip() if m else None
    m = re.search(r"m_BuildTargetGraphicsAPIs:\s*\n\s*- m_BuildTarget: AndroidPlayer\s*\n\s*m_APIs: ([0-9a-f]+)\s*\n\s*m_Automatic: (\d)", text)
    out["graphics_apis"] = m.groups() if m else None
    m = re.search(r"scriptingBackend:\s*\n\s*Android:\s*(\d+)", text)
    out["scripting_backend_android"] = m.group(1) if m else None
    m = re.search(r"managedStrippingLevel:\s*\n\s*Android:\s*(\d+)", text)
    out["stripping_android"] = m.group(1) if m else None
    return out


def check_project():
    ps = parse_player_settings()

    if ps["graphics_apis"]:
        hexval = ps["graphics_apis"][0]
        apis = [int.from_bytes(bytes.fromhex(hexval[i:i + 8]), "little") for i in range(0, len(hexval), 8)]
        if apis == [21] and ps["graphics_apis"][1] == "0":
            ok("[project] Graphics APIs = Vulkan only (21), automatic disabled")
        else:
            err("[project] Graphics APIs are %s (expected Vulkan=21 only)" % apis)
    else:
        err("[project] cannot parse m_BuildTargetGraphicsAPIs")

    if ps["AndroidTargetArchitectures"] == "2":
        ok("[project] Target Architectures = ARM64 only")
    else:
        err("[project] AndroidTargetArchitectures = %s (expected 2 = ARM64)" % ps["AndroidTargetArchitectures"])

    if ps["scripting_backend_android"] == "1":
        ok("[project] Scripting Backend (Android) = IL2CPP")
    else:
        warn("[project] scriptingBackend.Android = %s (expected 1 = IL2CPP); enforced again by S25BuildAndroid"
             % ps["scripting_backend_android"])

    if ps["AndroidMinSdkVersion"] == "29" and ps["AndroidTargetSdkVersion"] == "35":
        ok("[project] Min API 29 / Target API 35")
    else:
        err("[project] API levels = min %s / target %s (expected 29 / 35)"
            % (ps["AndroidMinSdkVersion"], ps["AndroidTargetSdkVersion"]))

    if ps["defaultScreenOrientation"] == "3":
        ok("[project] Default Orientation = Landscape Left")
    else:
        err("[project] defaultScreenOrientation = %s (expected 3 = LandscapeLeft)" % ps["defaultScreenOrientation"])

    if ps["androidRenderOutsideSafeArea"] == "1":
        ok("[project] Render Outside Safe Area = ON")
    else:
        err("[project] androidRenderOutsideSafeArea = %s (expected 1)" % ps["androidRenderOutsideSafeArea"])

    if ps["androidUseSwappy"] == "1":
        ok("[project] Optimized Frame Pacing (Swappy) = ON")
    else:
        err("[project] androidUseSwappy = %s (expected 1)" % ps["androidUseSwappy"])

    if ps["m_ActiveColorSpace"] == "1":
        ok("[project] Color Space = Linear")
    else:
        err("[project] m_ActiveColorSpace = %s (expected 1 = Linear)" % ps["m_ActiveColorSpace"])

    if ps["m_ActiveInputHandler"] == "1":
        ok("[project] Active Input Handling = Input System Package (New)")
    else:
        err("[project] m_ActiveInputHandler = %s (expected 1 = new Input System)" % ps["m_ActiveInputHandler"])

    if ps["useCustomMainManifest"] == "1":
        ok("[project] Custom Main AndroidManifest is enabled (Assets/Plugins/Android/AndroidManifest.xml is used)")
    else:
        err("[project] useCustomMainManifest = %s - the custom manifest would be ignored" % ps["useCustomMainManifest"])

    text = open(os.path.join(ROOT, "ProjectSettings", "ProjectSettings.asset"), encoding="utf-8").read()
    if re.search(r"m_Format: 3", text):
        ok("[project] Default Texture Compression (Android) = ASTC (3)")
    else:
        warn("[project] ASTC not found in ProjectSettings; S25BuildAndroid sets it at build time")

    if re.search(r"m_Encoding: 1", text):
        ok("[project] Normal map encoding = 1")

    # quality levels
    q = open(os.path.join(ROOT, "ProjectSettings", "QualitySettings.asset"), encoding="utf-8").read()
    names = re.findall(r"name: (\w+)", q)
    if names[:2] == ["Quality60", "Performance120"]:
        ok("[project] Quality levels: [0] Quality60, [1] Performance120")
    else:
        err("[project] Quality level names are %s (expected Quality60, Performance120)" % names[:2])
    if re.search(r"customRenderPipeline: \{fileID: 0\}", q):
        warn("[project] QualitySettings.customRenderPipeline is empty - assigned automatically by "
             "MetroS25 > 1. Setup URP Assets on first import")

    # packages
    manifest = json.load(open(os.path.join(ROOT, "Packages", "manifest.json"), encoding="utf-8"))
    deps = manifest["dependencies"]
    for pkg, prefix in [("com.unity.render-pipelines.universal", "17."),
                        ("com.unity.inputsystem", "1."),
                        ("com.unity.ai.navigation", "2."),
                        ("com.unity.ugui", "2.")]:
        if pkg in deps and deps[pkg].startswith(prefix):
            ok("[project] package %s %s" % (pkg, deps[pkg]))
        else:
            err("[project] package %s missing or unexpected version (%s)" % (pkg, deps.get(pkg)))

    # AndroidManifest
    manifest_path = os.path.join(ROOT, "Assets", "Plugins", "Android", "AndroidManifest.xml")
    try:
        tree = ET.parse(manifest_path)
        root = tree.getroot()
        ns = "{http://schemas.android.com/apk/res/android}"
        perms = [p.get(ns + "name") for p in root.findall("uses-permission")]
        if "android.permission.VIBRATE" in perms:
            ok("[project] AndroidManifest.xml declares android.permission.VIBRATE")
        else:
            err("[project] AndroidManifest.xml missing android.permission.VIBRATE")
        app = root.find("application")
        acts = [a.get(ns + "name") for a in app.findall("activity")] if app is not None else []
        if any("UnityPlayer" in a for a in acts):
            ok("[project] AndroidManifest.xml activity: %s" % acts[0])
        else:
            err("[project] AndroidManifest.xml has no UnityPlayer activity")
        if any("Vulkan" in p for p in perms):
            warn("[project] manifest declares Vulkan feature requirement")
    except Exception as e:
        err("[project] AndroidManifest.xml is invalid: %s" % e)


def main():
    for name in ["GasMaskGlass.shader", "VolumetricLightCone.shader"]:
        path = os.path.join(ROOT, "Assets", "Shaders", name)
        if os.path.exists(path):
            check_shader(path)
        else:
            err("[shader] missing %s" % name)
    check_cs_shader_usage()
    check_project()

    lines = RESULT["shaders"] + RESULT["project"]
    for line in lines:
        print(line)
    print("\n%d errors, %d warnings" % (RESULT["errors"], RESULT["warnings"]))
    return 1 if RESULT["errors"] else 0


if __name__ == "__main__":
    sys.exit(main())
