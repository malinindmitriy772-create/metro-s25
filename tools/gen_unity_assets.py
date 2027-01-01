#!/usr/bin/env python3
"""Entry point: generates Assets/Scenes/TunnelVerticalSlice.unity, prefabs, materials and all .meta files."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from unitygen_core import *   # noqa
import unitygen_parts as P     # noqa
from unitygen_parts import RawComp, LightComp, RendererComp, add_mesh, mesh_fields, renderer_fields  # noqa

SCENE_REL = "Assets/Scenes/TunnelVerticalSlice.unity"
MAT_LIT = P.MAT_LIT


# ------------------------------------------------------------------- components
def camera_fields():
    return [
        "  m_Enabled: 1",
        "  serializedVersion: 2",
        "  m_ClearFlags: 1",
        "  m_BackGroundColor: {r: 0.02, g: 0.02, b: 0.025, a: 1}",
        "  m_projectionMatrixMode: 1",
        "  m_GateFitMode: 2",
        "  m_FOVAxisMode: 0",
        "  m_Iso: 200",
        "  m_ShutterSpeed: 0.005",
        "  m_Aperture: 16",
        "  m_FocusDistance: 10",
        "  m_FocalLength: 50",
        "  m_BladeCount: 5",
        "  m_Curvature: {x: 2, y: 11}",
        "  m_BarrelClipping: 0.25",
        "  m_Anamorphism: 0",
        "  m_SensorSize: {x: 36, y: 24}",
        "  m_LensShift: {x: 0, y: 0}",
        "  m_NormalizedViewPortRect:",
        "    serializedVersion: 2",
        "    x: 0",
        "    y: 0",
        "    width: 1",
        "    height: 1",
        "  near clip plane: 0.03",
        "  far clip plane: 120",
        "  field of view: 72",
        "  orthographic: 0",
        "  orthographic size: 5",
        "  m_Depth: -1",
        "  m_CullingMask:",
        "    serializedVersion: 2",
        "    m_Bits: %d" % MASK_ALL,
        "  m_RenderingPath: -1",
        "  m_TargetTexture: {fileID: 0}",
        "  m_TargetDisplay: 0",
        "  m_TargetEye: 3",
        "  m_HDR: 1",
        "  m_AllowMSAA: 0",
        "  m_AllowDynamicResolution: 1",
        "  m_ForceIntoRT: 0",
        "  m_OcclusionCulling: 1",
        "  m_StereoConvergence: 10",
        "  m_StereoSeparation: 0.022",
    ]


def audio_source_fields(volume=0.7, loop=1, spatial=1, min_dist=1.0, max_dist=35.0):
    def curve(t0, v0, t1, v1):
        return [
            "    serializedVersion: 2",
            "    m_Curve:",
            "    - serializedVersion: 3",
            "      time: %s" % t0,
            "      value: %s" % v0,
            "      inSlope: 0",
            "      outSlope: 0",
            "      tangentMode: 0",
            "      weightedMode: 0",
            "      inWeight: 0.33333334",
            "      outWeight: 0.33333334",
            "    - serializedVersion: 3",
            "      time: %s" % t1,
            "      value: %s" % v1,
            "      inSlope: 0",
            "      outSlope: 0",
            "      tangentMode: 0",
            "      weightedMode: 0",
            "      inWeight: 0.33333334",
            "      outWeight: 0.33333334",
            "    m_PreInfinity: 2",
            "    m_PostInfinity: 2",
            "    m_RotationOrder: 4",
        ]

    lines = [
        "  m_Enabled: 1",
        "  serializedVersion: 4",
        "  OutputAudioMixerGroup: {fileID: 0}",
        "  m_audioClip: {fileID: 0}",
        "  m_PlayOnAwake: 0",
        "  m_Volume: %s" % flo(volume),
        "  m_Pitch: 1",
        "  Loop: %d" % loop,
        "  Mute: 0",
        "  Spatialize: 0",
        "  SpatializePostEffects: 0",
        "  Priority: 128",
        "  DopplerLevel: 1",
        "  MinDistance: %s" % flo(min_dist),
        "  MaxDistance: %s" % flo(max_dist),
        "  Pan2D: 0",
        "  rolloffMode: %d" % spatial,
        "  BypassEffects: 0",
        "  BypassListenerEffects: 0",
        "  BypassReverbZones: 0",
        "  rolloffCustomCurve:",
    ]
    lines += curve("0", "1", "1", "0")
    lines += [
        "  panLevelCustomCurve:",
        "    serializedVersion: 2",
        "    m_Curve:",
        "    - serializedVersion: 3",
        "      time: 0",
        "      value: 1",
        "      inSlope: 0",
        "      outSlope: 0",
        "      tangentMode: 0",
        "      weightedMode: 0",
        "      inWeight: 0.33333334",
        "      outWeight: 0.33333334",
        "    m_PreInfinity: 2",
        "    m_PostInfinity: 2",
        "    m_RotationOrder: 4",
        "  spreadCustomCurve:",
        "    serializedVersion: 2",
        "    m_Curve:",
        "    - serializedVersion: 3",
        "      time: 0",
        "      value: 0",
        "      inSlope: 0",
        "      outSlope: 0",
        "      tangentMode: 0",
        "      weightedMode: 0",
        "      inWeight: 0.33333334",
        "      outWeight: 0.33333334",
        "    m_PreInfinity: 2",
        "    m_PostInfinity: 2",
        "    m_RotationOrder: 4",
        "  reverbZoneMixCustomCurve:",
        "    serializedVersion: 2",
        "    m_Curve:",
        "    - serializedVersion: 3",
        "      time: 0",
        "      value: 1",
        "      inSlope: 0",
        "      outSlope: 0",
        "      tangentMode: 0",
        "      weightedMode: 0",
        "      inWeight: 0.33333334",
        "      outWeight: 0.33333334",
        "    m_PreInfinity: 2",
        "    m_PostInfinity: 2",
        "    m_RotationOrder: 4",
    ]
    return lines


def capsule_collider_fields(radius, height, center):
    """Unity 6 CapsuleCollider block (field order taken from a stock Unity 6 prefab)."""
    return {
        "m_Material": "{fileID: 0}",
        "m_IncludeLayers": "{serializedVersion: 2, m_Bits: 0}",
        "m_ExcludeLayers": "{serializedVersion: 2, m_Bits: 0}",
        "m_LayerOverridePriority": 0,
        "m_IsTrigger": 0,
        "m_ProvidesContacts": 0,
        "m_Enabled": 1,
        "serializedVersion": 2,
        "m_Radius": radius,
        "m_Height": height,
        "m_Direction": 1,
        "m_Center": v3(center),
    }


def ui_image_fields(color, raycast=1, material=None):
    return {
        "m_Material": material if material else "{fileID: 0}",
        "m_Color": v4(color),
        "m_RaycastTarget": raycast,
        "m_RaycastPadding": "{x: 0, y: 0, z: 0, w: 0}",
        "m_Maskable": 1,
        "m_OnCullStateChanged": "{m_PersistentCalls: {m_Calls: []}}",
        "m_Sprite": "{fileID: 0}",
        "m_Type": 0,
        "m_PreserveAspect": 0,
        "m_FillCenter": 1,
        "m_FillMethod": 4,
        "m_FillAmount": 1,
        "m_FillClockwise": 1,
        "m_FillOrigin": 0,
        "m_UseSpriteMesh": 0,
        "m_PixelsPerUnitMultiplier": 1,
    }


def ui_text_fields(text, size=30, anchor=4):
    return {
        "m_Material": "{fileID: 0}",
        "m_Color": v4((1, 1, 1, 0.9)),
        "m_RaycastTarget": 0,
        "m_RaycastPadding": "{x: 0, y: 0, z: 0, w: 0}",
        "m_Maskable": 1,
        "m_OnCullStateChanged": "{m_PersistentCalls: {m_Calls: []}}",
        "m_FontData": BlockMap({
            "m_Font": "{fileID: %d, guid: %s, type: 0}" % (FONT_DEFAULT, BUILTIN_RESOURCES),
            "m_FontSize": size, "m_FontStyle": 1, "m_BestFit": 0,
            "m_MinSize": 10, "m_MaxSize": 60, "m_Alignment": anchor,
            "m_AlignByGeometry": 0, "m_RichText": 1,
            "m_HorizontalOverflow": 1, "m_VerticalOverflow": 1, "m_LineSpacing": 1,
        }),
        "m_Text": text,
    }


class FieldsComp(RawComp):
    def __init__(self, kind, tag, fields):
        lines = []
        for k, v in fields.items():
            lines.append(emit_value(k, v, 2))
        RawComp.__init__(self, kind, tag, lines)


def add_ui_image(node, color, material=None, raycast=1):
    node.comps.append(FieldsComp("Image", 114,
                                 {"m_Script": "{fileID: 11500000, guid: %s, type: 3}" % GUID_UI_IMAGE,
                                  **ui_image_fields(color, raycast, material)}))


def add_ui_text(node, text, size=30):
    node.comps.append(FieldsComp("Text", 114,
                                 {"m_Script": "{fileID: 11500000, guid: %s, type: 3}" % GUID_UI_TEXT,
                                  **ui_text_fields(text, size)}))


def add_canvas_renderer(node):
    node.comps.append(FieldsComp("CanvasRenderer", 222,
                                 {"m_CullTransparentMesh": 1}))


# ------------------------------------------------------------------ scene build
def build_scene():
    roots = []

    # ============================================================ PLAYER
    player = Node("Player", None, pos=(0, 0, 2), layer=LAYER_PLAYER, tag="Player")
    player.add("CharacterController", {
        "m_Radius": 0.32, "m_Height": 1.78, "m_Center": v3((0, 0.89, 0)),
        "m_SlopeLimit": 45, "m_StepOffset": 0.3, "m_SkinWidth": 0.02,
        "m_MinMoveDistance": 0, "m_DetectCollisions": 1, "m_EnableOverlapRecovery": 1,
    })
    fps = player.mono("Scripts/Player/FirstPersonController.cs")
    router = player.mono("Scripts/Player/MobileInputRouter.cs")
    health = player.mono("Scripts/Survival/DiegeticHealthSystem.cs")
    mask = player.mono("Scripts/Survival/GasMaskSystem.cs")
    light_detector = player.mono("Scripts/Stealth/PlayerLightDetector.cs")

    pivot = Node("CameraPivot", player, pos=(0, 1.60, 0))
    camera = Node("Main Camera", pivot, tag="MainCamera")
    camera.comps.append(FieldsComp("Camera", 20, {}))
    camera.comps[0].lines = camera_fields()

    weapon_rig = Node("WeaponRig", player, pos=(-0.22, -0.18, 0.42))
    weapon_mgr = weapon_rig.mono("Scripts/Weapons/WeaponManager.cs")

    smg = Node("BastardSMG", weapon_rig)
    smg_mesh = Node("SMG_Body", smg, pos=(0, -0.02, 0.12), scale=(0.06, 0.10, 0.42))
    P.add_mesh(smg_mesh, "Cube", MAT_LIT + "WeaponMetal.mat")
    smg_muzzle = Node("muzzlePoint", smg, pos=(0, 0.04, 0.36))
    smg_shell = Node("shellEjectPoint", smg, pos=(0.05, 0.0, 0.10))
    smg_comp = smg.mono("Scripts/Weapons/BastardSMG.cs")

    duplet = Node("DupletShotgun", weapon_rig, pos=(0.05, -0.02, 0.1))
    duplet_mesh = Node("Duplet_Body", duplet, pos=(0, 0, 0.14), scale=(0.05, 0.07, 0.5))
    P.add_mesh(duplet_mesh, "Cube", MAT_LIT + "TunnelPipe.mat")
    duplet_muzzle = Node("muzzlePoint", duplet, pos=(0, 0.03, 0.42))
    duplet_shell = Node("shellEjectPoint", duplet, pos=(0.04, 0.0, 0.12))
    duplet_comp = duplet.mono("Scripts/Weapons/DupletShotgun.cs")

    flashlight = Node("Flashlight", player)
    fl_comp = flashlight.mono("Scripts/Survival/FlashlightAndDynamo.cs")
    fl_light = Node("Spot Light", flashlight, pos=(0, 0, 0.1))
    fl_light.comps.append(P.LightComp("Spot", (1.0, 0.86, 0.66, 1), 18.0, 24.0, 44.0, 2))
    cone = Node("VolumetricLightCone", flashlight, pos=(0, 0, 0.15), rot=(90, 0, 0), scale=(0.55, 2.6, 0.55))
    P.add_mesh(cone, "Cylinder", MAT_LIT + "VolumetricCone.mat", cast_shadows=0)

    lighter = Node("Lighter", player, pos=(0.14, -0.12, 0.35))
    lighter_comp = lighter.mono("Scripts/Survival/LighterController.cs")
    flame_light = Node("FlameLight", lighter, pos=(0, 0.05, 0))
    flame_light.comps.append(P.LightComp("Point", (1.0, 0.62, 0.25, 1), 3.2, 5.0, 0, 2))
    flame_visual = Node("FlameVisual", lighter, pos=(0, 0.03, 0), scale=(0.035, 0.09, 0.035))
    P.add_mesh(flame_visual, "Sphere", MAT_LIT + "FlameEmissive.mat", cast_shadows=0)

    watch = Node("WristWatch", player, pos=(0.16, -0.06, 0.30), rot=(0, -18, 0))
    watch_comp = watch.mono("Scripts/Survival/WristWatchController.cs")
    watch_body = Node("WatchBody", watch, scale=(0.07, 0.02, 0.07))
    P.add_mesh(watch_body, "Cylinder", MAT_LIT + "TunnelPipe.mat", cast_shadows=0)
    minute_hand = Node("minuteHand", watch, pos=(0, 0.012, 0.01), scale=(0.006, 0.002, 0.028))
    P.add_mesh(minute_hand, "Cube", MAT_LIT + "LampEmissive.mat", cast_shadows=0)
    second_hand = Node("secondHand", watch, pos=(0, 0.014, 0.01), scale=(0.004, 0.002, 0.034))
    P.add_mesh(second_hand, "Cube", MAT_LIT + "FlameEmissive.mat", cast_shadows=0)
    led = Node("StealthLed", watch, pos=(0, 0.012, -0.028), scale=(0.012, 0.006, 0.012))
    P.add_mesh(led, "Sphere", MAT_LIT + "LedEmissive.mat", cast_shadows=0)

    # ============================================================ HUD
    hud = Node("HUD", None, ui=True)   # Canvas lives on a RectTransform, not a Transform
    hud.comps.append(FieldsComp("Canvas", 223, {
        "m_RenderMode": 0, "m_Camera": "{fileID: 0}", "m_PlaneDistance": 100,
        "m_PixelPerfect": 0, "m_ReceivesEvents": 1, "m_OverrideSorting": 0,
        "m_OverridePixelPerfect": 0, "m_SortingBucketNormalizedSize": 0,
        "m_VertexColorAlwaysGammaSpace": 1, "m_AdditionalShaderChannelsFlag": 25,
        "m_UpdateRectTransformForStandalone": 0, "m_SortingLayerID": 0,
        "m_SortingOrder": 0, "m_TargetDisplay": 0,
    }))
    hud.comps.append(FieldsComp("CanvasScaler", 114, {
        "m_Script": "{fileID: 11500000, guid: %s, type: 3}" % GUID_UI_CANVASSCALER,
        "m_UiScaleMode": 1, "m_ReferencePixelsPerUnit": 100, "m_ScaleFactor": 1,
        "m_ReferenceResolution": "{x: 2340, y: 1080}", "m_ScreenMatchMode": 0,
        "m_MatchWidthOrHeight": 0.5, "m_PhysicalUnit": 3, "m_FallbackScreenDPI": 96,
        "m_DefaultSpriteDPI": 96, "m_DynamicPixelsPerUnit": 1, "m_PresetInfoIsWorld": 0,
    }))
    hud.comps.append(FieldsComp("GraphicRaycaster", 114, {
        "m_Script": "{fileID: 11500000, guid: %s, type: 3}" % GUID_UI_RAYCASTER,
        "m_IgnoreReversedGraphics": 1, "m_BlockingObjects": 0,
        "m_BlockingMask": "{serializedVersion: 2, m_Bits: %d}" % MASK_ALL,
    }))

    safe = Node("SafeAreaRoot", hud, ui=True)
    safe.anchor_min, safe.anchor_max = (0, 0), (1, 1)
    safe.size_delta = (0, 0)

    glass = Node("GasMaskGlass", safe, ui=True)
    glass.anchor_min, glass.anchor_max = (0, 0), (1, 1)
    glass.size_delta = (0, 0)
    add_ui_image(glass, (1, 1, 1, 1), material=aref("Assets/Materials/GasMaskGlass.mat"), raycast=0)
    add_canvas_renderer(glass)

    vignette = Node("DamageVignette", safe, ui=True)
    vignette.anchor_min, vignette.anchor_max = (0, 0), (1, 1)
    vignette.size_delta = (0, 0)
    add_ui_image(vignette, (0.55, 0.02, 0.02, 0.0), raycast=0)
    add_canvas_renderer(vignette)

    joy_base = Node("JoystickBase", safe, ui=True)
    joy_base.anchor_min = joy_base.anchor_max = (0, 0)
    joy_base.size_delta = (300, 300)
    joy_base.anchored_pos = (300, 300)
    add_ui_image(joy_base, (1, 1, 1, 0.10), raycast=0)
    add_canvas_renderer(joy_base)

    joy_knob = Node("JoystickKnob", safe, ui=True)
    joy_knob.anchor_min = joy_knob.anchor_max = (0, 0)
    joy_knob.size_delta = (130, 130)
    joy_knob.anchored_pos = (300, 300)
    add_ui_image(joy_knob, (1, 1, 1, 0.20), raycast=0)
    add_canvas_renderer(joy_knob)

    buttons_root = Node("Buttons", safe, ui=True)
    buttons_root.anchor_min, buttons_root.anchor_max = (0, 0), (1, 1)
    buttons_root.size_delta = (0, 0)

    # action, label, anchored position (bottom-right cluster + top-right row)
    button_specs = [
        ("Fire", "FIRE", (-190, 190), (240, 240)),
        ("Aim", "AIM", (-460, 170), (180, 180)),
        ("SprintToggle", "SPRINT", (-460, 380), (180, 130)),
        ("Dynamo", "DYNAMO", (-660, 190), (150, 150)),
        ("Crouch", "CROUCH", (-190, 450), (180, 130)),
        ("Reload", "RELOAD", (-660, 380), (150, 130)),
        ("SwitchAmmo", "AMMO", (-660, 540), (150, 120)),
        ("GasMask", "MASK", (-120, 960), (170, 120)),
        ("WipeMask", "WIPE", (-310, 960), (170, 120)),
        ("Flashlight", "LAMP", (-500, 960), (170, 120)),
        ("Lighter", "FIRE?", (-690, 960), (170, 120)),
        ("StealthMelee", "MELEE", (-880, 960), (170, 120)),
        ("SwitchWeapon", "SWAP", (-1070, 960), (170, 120)),
        ("FireMode", "MODE", (-1260, 960), (170, 120)),
        ("SwapFilter", "FILTER", (-120, 840), (170, 120)),
    ]
    hud_buttons = []
    for action, label, apos, size in button_specs:
        b = Node("Btn" + action, buttons_root, ui=True)
        b.anchor_min = b.anchor_max = (1, 0)
        b.size_delta = size
        b.anchored_pos = apos
        add_ui_image(b, (0.9, 0.9, 0.9, 0.38), raycast=1)
        add_canvas_renderer(b)
        btn = b.mono("Scripts/UI/S25HudButton.cs", {"router": None, "action": len(hud_buttons),
                                                    "targetGraphic": None})
        txt = Node("Label", b, ui=True)
        txt.anchor_min, txt.anchor_max = (0, 0), (1, 1)
        txt.size_delta = (0, 0)
        add_ui_text(txt, label, 28)
        add_canvas_renderer(txt)
        hud_buttons.append((b, btn))

    # ============================================================ GAME SYSTEMS
    systems = Node("GameSystems", None)

    pool = systems.mono("Scripts/Core/ObjectPoolManager.cs")
    pool_entries = []
    for vfx, name, init, cap in [(0, "Bullet", 48, 160), (1, "Tracer", 24, 96),
                                 (2, "MuzzleFlash", 16, 64), (3, "ShellCasing", 24, 96),
                                 (4, "Spark", 32, 128), (5, "WallDecal", 32, 64)]:
        pool_entries.append({"Type": vfx,
                             "Prefab": aref({"fileID": 100100000,
                                             "guid": guid_of("Assets/Prefabs/%s.prefab" % name),
                                             "type": 3}),
                             "InitialCapacity": init, "MaxCapacity": cap})

    perf = systems.mono("Scripts/Performance/S25PerformanceManager.cs")
    atmos = systems.mono("Scripts/Audio/AtmosphereAudioController.cs")

    ambient_src = Node("AmbientSource", systems)
    ambient_src.comps.append(FieldsComp("AudioSource", 82, {}))
    ambient_src.comps[0].lines = audio_source_fields(0.55, 1, 0, 1, 40)
    drip_src = Node("DripSource", systems, pos=(0, 2.6, 20))
    drip_src.comps.append(FieldsComp("AudioSource", 82, {}))
    drip_src.comps[0].lines = audio_source_fields(0.5, 0, 2, 1, 30)
    breath_src = Node("MaskBreathSource", systems)
    breath_src.comps.append(FieldsComp("AudioSource", 82, {}))
    breath_src.comps[0].lines = audio_source_fields(0.5, 1, 0, 1, 10)
    dynamo_src = Node("DynamoCrankSource", systems)
    dynamo_src.comps.append(FieldsComp("AudioSource", 82, {}))
    dynamo_src.comps[0].lines = audio_source_fields(0.45, 1, 0, 1, 10)
    sfx_src = Node("SfxOneShotSource", systems)
    sfx_src.comps.append(FieldsComp("AudioSource", 82, {}))
    sfx_src.comps[0].lines = audio_source_fields(0.8, 0, 0, 1, 20)

    # ============================================================ TUNNEL
    tunnel = Node("Tunnel", None)
    surface = tunnel.mono("Scripts/_package/NavMeshSurface.placeholder")  # replaced below
    tunnel.comps.remove(surface)
    nav = FieldsComp("NavMeshSurface", 114, {
        "m_Script": "{fileID: 11500000, guid: %s, type: 3}" % GUID_NAVMESH_SURFACE,
        "m_SerializedVersion": 0, "m_AgentTypeID": 0, "m_CollectObjects": 2,
        "m_Size": v3((10, 10, 10)), "m_Center": v3((0, 2, 0)),
        "m_LayerMask": "{serializedVersion: 2, m_Bits: %d}" % MASK_ALL,
        "m_UseGeometry": 0, "m_DefaultArea": 0, "m_GenerateLinks": 0,
        "m_IgnoreNavMeshAgent": 1, "m_IgnoreNavMeshObstacle": 1,
        "m_OverrideTileSize": 0, "m_TileSize": 256, "m_OverrideVoxelSize": 0,
        "m_VoxelSize": 0.16666667, "m_MinRegionArea": 2,
        "m_NavMeshData": "{fileID: 0}", "m_BuildHeightMesh": 0,
    })
    tunnel.comps.append(nav)

    def box(name, pos, scale, material, rot=(0, 0, 0), layer=LAYER_ENV, collider=True):
        n = Node(name, tunnel, pos=pos, rot=rot, scale=scale, layer=layer)
        P.add_mesh(n, "Cube", MAT_LIT + material + ".mat")
        if collider:
            n.add("BoxCollider", {"m_Material": "{fileID: 0}", "m_IncludeLayers": "{serializedVersion: 2, m_Bits: 0}",
                                  "m_ExcludeLayers": "{serializedVersion: 2, m_Bits: 0}",
                                  "m_LayerOverridePriority": 0, "m_IsTrigger": 0,
                                  "m_ProvidesContacts": 0, "m_Enabled": 1,
                                  "serializedVersion": 2,
                                  "m_Size": v3((1, 1, 1)), "m_Center": v3((0, 0, 0))})
        return n

    # corridor: 4.4 m wide, 3.0 m tall, 60 m long along +Z
    box("Floor", (0, -0.1, 25), (4.4, 0.2, 60), "TunnelConcrete")
    box("Ceiling", (0, 3.1, 25), (4.4, 0.2, 60), "TunnelConcrete")
    box("WallLeft", (-2.2, 1.5, 25), (0.2, 3.2, 60), "TunnelConcrete")
    box("WallRight", (2.2, 1.5, 25), (0.2, 3.2, 60), "TunnelConcrete")
    box("WallEnd", (0, 1.5, 55.1), (4.4, 3.2, 0.2), "TunnelConcrete")
    box("WallStart", (0, 1.5, -5.1), (4.4, 3.2, 0.2), "TunnelConcrete")

    # pipes + cross beams + debris (visual + collider, they also shape the NavMesh)
    for i, (x, y) in enumerate([(1.75, 2.75), (1.55, 2.62), (-1.8, 2.7)]):
        pipe = Node("Pipe_%d" % i, tunnel, pos=(x, y, 25), rot=(90, 0, 0), scale=(0.14, 30, 0.14), layer=LAYER_ENV)
        P.add_mesh(pipe, "Cylinder", MAT_LIT + "TunnelPipe.mat")
    for i in range(6):
        box("Beam_%d" % i, (0, 2.92, 2 + i * 10), (4.2, 0.16, 0.16), "TunnelRust")
    for i, (x, z) in enumerate([(-1.6, 9), (1.5, 17), (-1.2, 31), (1.7, 44)]):
        box("Crate_%d" % i, (x, 0.45, z), (0.9, 0.9, 0.9), "TunnelRust")

    # tunnel lamps (point lights) - drive stealth/light detection + distant light culling
    tunnel_lights = []
    for i in range(6):
        z = 2 + i * 10
        lamp = Node("Lamp_%d" % i, tunnel, pos=(0, 2.78, z), layer=LAYER_ENV)
        lamp.comps.append(P.LightComp("Point", (1.0, 0.72, 0.42, 1), 3.4, 14.0, 0, 2))
        bulb = Node("Bulb", lamp, scale=(0.16, 0.1, 0.16), layer=LAYER_ENV)
        P.add_mesh(bulb, "Sphere", MAT_LIT + "LampEmissive.mat", cast_shadows=0)
        tunnel_lights.append(lamp)
    # one dim directional fill so the tunnel is never pitch black before lights are culled
    fill = Node("FillDirectional", tunnel, pos=(0, 8, 0), rot=(35, -30, 0), layer=LAYER_ENV)
    fill.comps.append(P.LightComp("Directional", (0.24, 0.26, 0.30, 1), 0.18, 0, 0, 0))

    # ============================================================ ENEMIES
    enemies = Node("Enemies", None)
    patrol_root = Node("PatrolPoints", enemies)
    patrol = []
    for i, (x, z) in enumerate([(0, 6), (1.6, 20), (-1.6, 34), (0, 48)]):
        pp = Node("Patrol_%d" % i, patrol_root, pos=(x, 0, z))
        patrol.append(pp)

    def enemy_body(parent, mat, scale):
        body = Node("Body", parent, pos=(0, 0.95, 0), scale=scale)
        P.add_mesh(body, "Capsule", MAT_LIT + mat + ".mat")

    humanoid = Node("HumanoidEnemy_01", enemies, pos=(0.9, 0, 18), layer=LAYER_ENEMY, tag="Enemy")
    humanoid.add("NavMeshAgent", {
        "m_AgentTypeID": 0, "m_Radius": 0.4, "m_Speed": 2.0, "m_Acceleration": 8,
        "m_AvoidancePriority": 50, "m_AngularSpeed": 240, "m_StoppingDistance": 0.5,
        "m_AutoTraverseOffMeshLink": 1, "m_AutoBraking": 1, "m_AutoRepath": 1,
        "m_Height": 1.85, "m_BaseOffset": 0, "m_WalkableMask": MASK_ALL,
        "m_ObstacleAvoidanceType": 4,
    })
    humanoid.add("CapsuleCollider", capsule_collider_fields(0.38, 1.8, (0, 0.9, 0)))
    humanoid_comp = humanoid.mono("Scripts/AI/HumanoidEnemy.cs")
    enemy_body(humanoid, "EnemyRag", (0.34, 0.9, 0.34))
    h_muzzle = Node("muzzlePoint", humanoid, pos=(0.16, 1.35, 0.32))

    mutants = []
    for i, (x, z) in enumerate([(0, 28), (-1.1, 40)]):
        mut = Node("MutantNosalis_%02d" % (i + 1), enemies, pos=(x, 0, z), layer=LAYER_ENEMY, tag="Enemy")
        mut.add("NavMeshAgent", {
            "m_AgentTypeID": 0, "m_Radius": 0.35, "m_Speed": 2.4, "m_Acceleration": 10,
            "m_AvoidancePriority": 50, "m_AngularSpeed": 300, "m_StoppingDistance": 0.35,
            "m_AutoTraverseOffMeshLink": 1, "m_AutoBraking": 1, "m_AutoRepath": 1,
            "m_Height": 1.6, "m_BaseOffset": 0, "m_WalkableMask": MASK_ALL,
            "m_ObstacleAvoidanceType": 4,
        })
        mut.add("CapsuleCollider", capsule_collider_fields(0.45, 1.1, (0, 0.55, 0)))
        mut_comp = mut.mono("Scripts/AI/MutantNosalis.cs")
        enemy_body(mut, "EnemyFlesh", (0.42, 0.75, 0.42))
        mutants.append((mut, mut_comp))

    # ============================================================ WIRING
    fps.fields.update({
        "input": ref(router.fid), "cameraPivot": ref(pivot.tr_id), "weaponRig": ref(weapon_rig.tr_id),
        "walkSpeed": 3.2, "crouchSpeed": 1.65, "sprintSpeed": 5.4, "acceleration": 11.0, "gravity": -18.0,
        "standingHeight": 1.78, "crouchingHeight": 1.12, "standingCameraY": 1.60, "crouchingCameraY": 0.96,
        "crouchTransitionSpeed": 9.0, "maxPitchDegrees": 82.0, "bobFrequencyWalk": 7.5,
        "bobFrequencySprint": 11.5, "bobAmplitudeWalk": 0.032, "bobAmplitudeSprint": 0.058,
        "strafeRollDegrees": 1.8, "weaponSwayAmount": 0.015, "weaponSwaySmoothing": 10.0,
        "recoilRecoverySpeed": 12.0,
    })
    router.fields.update({
        "hudSafeAreaRoot": ref(safe.tr_id), "touchLookSensitivity": 0.14, "gamepadLookSensitivity": 165.0,
        "gyroscopeEnabled": 1, "gyroSensitivity": 18.0, "gyroSmoothing": 14.0, "gyroDeadzone": 0.025,
        "leftJoystickScreenSplit": 0.42, "joystickMaxRadiusPixels": 135.0,
        "joystickBase": ref(joy_base.tr_id), "joystickKnob": ref(joy_knob.tr_id),
    })
    health.fields.update({
        "maxHealth": 100.0, "regenDelaySeconds": 4.5, "regenPerSecond": 8.0,
        "damageVignetteImage": ref(vignette.comps[0].fid), "masterMixer": "{fileID: 0}",
        "lowPassParamName": "MasterLowPassCutoff", "healthyCutoffHz": 22000.0,
        "criticalCutoffHz": 520.0, "gasMask": ref(mask.fid),
    })
    mask.fields.update({
        "input": ref(router.fid), "gasMaskGlassMaterial": aref("Assets/Materials/GasMaskGlass.mat"),
        "gasMaskOverlayObject": ref(glass.go_id), "maxFilterSeconds": 180.0, "spareFilters": 3,
        "condensationRatePerSecond": 0.014, "wipeDuration": 0.55, "equipTransitionDuration": 0.45,
    })
    light_detector.fields.update({
        "samplePoint": ref(pivot.tr_id), "flashlight": ref(fl_comp.fid), "lighter": ref(lighter_comp.fid),
        "sceneLights": [ref(l.comps[0].fid) for l in tunnel_lights],
        "ambientBaseline": 0.06, "updateIntervalSeconds": 0.12,
        "occlusionMask": "{serializedVersion: 2, m_Bits: %d}" % MASK_VISION_GEOMETRY,
    })

    base_weapon = {
        "aimCamera": ref(camera.comps[0].fid), "fpsController": ref(fps.fid), "haptics": ref(health.fid),
        "recoilPitch": 1.4, "recoilYaw": 0.5,
        "hitMask": "{serializedVersion: 2, m_Bits: %d}" % MASK_NO_PLAYER,
    }
    smg_comp.fields.update({
        **base_weapon, "muzzlePoint": ref(smg_muzzle.tr_id), "shellEjectPoint": ref(smg_shell.tr_id),
        "baseDamage": 24.0, "fireRateRpm": 480.0, "range": 65.0, "magazineSize": 20,
        "reloadDuration": 1.9, "spreadDegrees": 2.0, "adsSpreadMultiplier": 0.42,
        "startingDirtyReserve": 120, "startingMgrReserve": 40, "mgrDamageMultiplier": 1.6,
    })
    duplet_comp.fields.update({
        **base_weapon, "muzzlePoint": ref(duplet_muzzle.tr_id), "shellEjectPoint": ref(duplet_shell.tr_id),
        "baseDamage": 14.0, "fireRateRpm": 120.0, "range": 22.0, "magazineSize": 2,
        "reloadDuration": 2.6, "spreadDegrees": 6.5, "adsSpreadMultiplier": 0.5,
        "startingShellReserve": 24, "pelletsPerShell": 7, "pelletDamage": 14.0,
        "doubleBarrelSpreadMultiplier": 1.35,
    })
    weapon_mgr.fields.update({
        "input": ref(router.fid), "weapons": [ref(smg_comp.fid), ref(duplet_comp.fid)],
        "playerCamera": ref(camera.comps[0].fid), "meleeRange": 2.1, "meleeDamage": 85.0,
        "enemyMask": "{serializedVersion: 2, m_Bits: %d}" % MASK_ENEMY_ONLY,
    })

    fl_comp.fields.update({
        "input": ref(router.fid), "flashlightSpot": ref(fl_light.comps[0].fid),
        "volumetricConeObject": ref(cone.go_id), "drainRatePerSecond": 0.011,
        "dynamoChargeRatePerSecond": 0.32, "maxIntensity": 18.0, "beamRange": 24.0,
        "beamHalfAngleDegrees": 22.0,
    })
    lighter_comp.fields.update({
        "input": ref(router.fid), "flameLight": ref(flame_light.comps[0].fid),
        "flameVisual": ref(flame_visual.go_id), "baseIntensity": 3.2, "flickerAmount": 0.7,
        "flickerSpeed": 12.0,
    })
    watch_comp.fields.update({
        "gasMask": ref(mask.fid), "lightDetector": ref(light_detector.fid),
        "minuteHand": ref(minute_hand.tr_id), "secondHand": ref(second_hand.tr_id),
        "stealthLedRenderer": ref(led.comps[1].fid),
        "hiddenColor": v4((0.15, 1.0, 0.3, 1)), "cautionColor": v4((1.0, 0.72, 0.1, 1)),
        "exposedColor": v4((1.0, 0.12, 0.08, 1)), "emissionIntensity": 2.6,
    })

    pool.fields.update({"entries": pool_entries})
    perf.fields.update({
        "activePreset": 0, "urpAsset": "{fileID: 0}", "playerCameraTransform": ref(camera.tr_id),
        "lightDetector": ref(light_detector.fid), "enableDrs": 1,
        "qualityMinScale": 0.85, "qualityMaxScale": 1.0, "perfMinScale": 0.67, "perfMaxScale": 0.75,
        "drsAdjustInterval": 0.75, "drsStep": 0.03,
        "tunnelLights": [ref(l.comps[0].fid) for l in tunnel_lights],
        "lightCullDistanceQuality": 38.0, "lightCullDistancePerformance": 26.0,
        "lightCullCheckInterval": 0.25,
    })
    atmos.fields.update({
        "playerFps": ref(fps.fid), "gasMask": ref(mask.fid), "flashlight": ref(fl_comp.fid),
        "weapons": [ref(smg_comp.fid), ref(duplet_comp.fid)],
        "tunnelAmbientSource": ref(ambient_src.comps[0].fid),
        "waterDripSource": ref(drip_src.comps[0].fid),
        "maskBreathSource": ref(breath_src.comps[0].fid),
        "dynamoCrankSource": ref(dynamo_src.comps[0].fid),
        "sfxOneShotSource": ref(sfx_src.comps[0].fid),
        "minDripInterval": 2.5, "maxDripInterval": 8.5,
    })

    enemy_common = {
        "maxHealth": 100.0, "visionRange": 18.0, "visionHalfAngle": 55.0,
        "awarenessRiseRate": 0.8, "awarenessDecayRate": 0.25,
        "suspiciousThreshold": 0.35, "combatThreshold": 0.9,
        "patrolPoints": [ref(p.tr_id) for p in patrol],
        "visionMask": "{serializedVersion: 2, m_Bits: %d}" % MASK_VISION_GEOMETRY,
        "playerTarget": ref(player.tr_id), "playerLight": ref(light_detector.fid),
        "playerFps": ref(fps.fid), "playerFlashlight": ref(fl_comp.fid),
    }
    humanoid_comp.fields.update({
        **enemy_common, "muzzlePoint": ref(h_muzzle.tr_id), "preferredCombatDistance": 10.0,
        "damagePerShot": 11.0, "burstIntervalSeconds": 1.6, "shotsPerBurst": 3,
        "shotCooldownSeconds": 0.14, "accuracySpreadDegrees": 3.8,
        "attackMask": "{serializedVersion: 2, m_Bits: %d}" % MASK_ATTACK,
    })
    for mut, comp in mutants:
        comp.fields.update({
            **enemy_common, "meleeRange": 1.9, "meleeDamage": 18.0, "attackCooldown": 1.15,
            "lightExposureToFlee": 0.75, "fleeDurationSeconds": 3.2, "fleeDistance": 12.0,
        })

    # HUD button -> router binding
    for node, comp in hud_buttons:
        comp.fields["router"] = ref(router.fid)
        comp.fields["targetGraphic"] = ref(node.comps[0].fid)

    # ============================================================ EVENT SYSTEM
    es = Node("EventSystem", None)
    es.mono("Scripts/_package/EventSystem.placeholder")
    es.comps.remove(es.comps[-1])
    es.comps.append(FieldsComp("EventSystem", 114, {
        "m_Script": "{fileID: 11500000, guid: %s, type: 3}" % GUID_UI_EVENTSYSTEM,
        "m_FirstSelected": "{fileID: 0}", "m_sendNavigationEvents": 1, "m_DragThreshold": 10,
    }))

    roots += [player, hud, systems, tunnel, enemies, es]
    return roots


PREAMBLE = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!29 &1
OcclusionCullingSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_OcclusionBakeSettings:
    smallestOccluder: 5
    smallestHole: 0.25
    backfaceThreshold: 100
  m_SceneGUID: 00000000000000000000000000000000
  m_OcclusionCullingData: {fileID: 0}
--- !u!104 &2
RenderSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 9
  m_Fog: 1
  m_FogColor: {r: 0.035, g: 0.038, b: 0.045, a: 1}
  m_FogMode: 3
  m_FogDensity: 0.045
  m_LinearFogStart: 0
  m_LinearFogEnd: 60
  m_AmbientSkyColor: {r: 0.055, g: 0.058, b: 0.065, a: 1}
  m_AmbientEquatorColor: {r: 0.032, g: 0.034, b: 0.038, a: 1}
  m_AmbientGroundColor: {r: 0.018, g: 0.018, b: 0.02, a: 1}
  m_AmbientIntensity: 1
  m_AmbientMode: 3
  m_SubtractiveShadowColor: {r: 0.42, g: 0.478, b: 0.627, a: 1}
  m_SkyboxMaterial: {fileID: 0}
  m_HaloStrength: 0.5
  m_FlareStrength: 1
  m_FlareFadeSpeed: 3
  m_HaloTexture: {fileID: 0}
  m_SpotCookie: {fileID: 10001, guid: 0000000000000000e000000000000000, type: 0}
  m_DefaultReflectionMode: 0
  m_DefaultReflectionResolution: 128
  m_ReflectionBounces: 1
  m_ReflectionIntensity: 1
  m_CustomReflection: {fileID: 0}
  m_Sun: {fileID: 0}
  m_IndirectSpecularColor: {r: 0, g: 0, b: 0, a: 1}
  m_UseRadianceAmbientProbe: 0
--- !u!157 &3
LightmapSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 12
  m_GIWorkflowMode: 1
  m_GISettings:
    serializedVersion: 2
    m_BounceScale: 1
    m_IndirectOutputScale: 1
    m_AlbedoBoost: 1
    m_EnvironmentLightingMode: 0
    m_EnableBakedLightmaps: 0
    m_EnableRealtimeLightmaps: 0
  m_LightmapEditorSettings:
    serializedVersion: 12
    m_Resolution: 2
    m_BakeResolution: 40
    m_AtlasSize: 1024
    m_AO: 0
    m_AOMaxDistance: 1
    m_CompAOExponent: 0
    m_CompAOExponentDirect: 0
    m_ExtractAmbientOcclusion: 0
    m_Padding: 2
    m_LightmapParameters: {fileID: 0}
    m_LightmapsBakeMode: 1
    m_TextureCompression: 1
    m_FinalGather: 0
    m_FinalGatherFiltering: 1
    m_FinalGatherRayCount: 1024
    m_ReflectionCompression: 2
    m_MixedBakeMode: 2
    m_BakeBackend: 1
    m_PVRSampling: 1
    m_PVRDirectSampleCount: 32
    m_PVRSampleCount: 512
    m_PVRBounces: 2
    m_PVREnvironmentSampleCount: 256
    m_PVREnvironmentReferencePointCount: 2048
    m_PVRFilteringMode: 1
    m_PVRDenoiserTypeDirect: 1
    m_PVRDenoiserTypeIndirect: 1
    m_PVRDenoiserTypeAO: 1
    m_PVRFilterTypeDirect: 0
    m_PVRFilterTypeIndirect: 0
    m_PVRFilterTypeAO: 0
    m_PVREnvironmentMIS: 1
    m_PVRCulling: 1
    m_PVRFilteringGaussRadiusDirect: 1
    m_PVRFilteringGaussRadiusIndirect: 5
    m_PVRFilteringGaussRadiusAO: 2
    m_PVRFilteringAtrousPositionSigmaDirect: 0.5
    m_PVRFilteringAtrousPositionSigmaIndirect: 2
    m_PVRFilteringAtrousPositionSigmaAO: 1
    m_ExportTrainingData: 0
    m_TrainingDataDestination: TrainingData
    m_LightProbeSampleCountMultiplier: 4
  m_LightingDataAsset: {fileID: 0}
  m_LightingSettings: {fileID: 0}
--- !u!196 &4
NavMeshSettings:
  serializedVersion: 2
  m_ObjectHideFlags: 0
  m_BuildSettings:
    serializedVersion: 3
    agentTypeID: 0
    agentRadius: 0.4
    agentHeight: 1.85
    agentSlope: 45
    agentClimb: 0.45
    ledgeDropHeight: 0
    maxJumpAcrossDistance: 0
    minRegionArea: 2
    manualCellSize: 0
    cellSize: 0.16666667
    manualTileSize: 0
    tileSize: 256
    buildHeightMesh: 0
    maxJobWorkers: 0
    preserveTilesOutsideBounds: 0
    debug:
      m_Flags: 0
  m_NavMeshData: {fileID: 0}
"""


def write_scene(roots):
    parts = [PREAMBLE]
    for r in roots:
        parts.append(P.emit_tree(r))
    text = "\n".join(parts) + "\n"
    os.makedirs(os.path.join(ASSETS, "Scenes"), exist_ok=True)
    with open(os.path.join(ROOT, SCENE_REL), "w", encoding="utf-8") as f:
        f.write(text)
    return len(text)


# ------------------------------------------------------------------- meta files
IMPORTERS = {
    ".cs": ("MonoImporter", "serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}"),
    ".shader": ("ShaderImporter", "serializedVersion: 2\n  defaultTextures: []\n  nonModifiableTextures: []\n  preprocessorOverride: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: "),
    ".prefab": ("PrefabImporter", "serializedVersion: 2\n  userData: \n  assetBundleName: \n  assetBundleVariant: "),
    ".mat": ("NativeFormatImporter", "externalObjects: {}\n  mainObjectFileID: 2100000"),
    ".asset": ("NativeFormatImporter", "externalObjects: {}\n  mainObjectFileID: 11400000"),
    ".mixer": ("NativeFormatImporter", "externalObjects: {}\n  mainObjectFileID: 2400000"),
    ".unity": ("DefaultImporter", "userData: \n  assetBundleName: \n  assetBundleVariant: "),
    ".xml": ("DefaultImporter", "userData: \n  assetBundleName: \n  assetBundleVariant: "),
    ".wav": ("AudioImporter", "serializedVersion: 6"),
    ".png": ("TextureImporter", "serializedVersion: 12"),
}


def write_metas():
    count = 0
    for dirpath, dirnames, filenames in os.walk(ASSETS):
        rel_dir = os.path.relpath(dirpath, ROOT).replace("\\", "/")
        if os.path.basename(dirpath) == "Assets" or True:
            mpath = os.path.join(dirpath + ".meta")
            if rel_dir != "Assets" and not os.path.exists(mpath):
                with open(mpath, "w", encoding="utf-8") as f:
                    f.write(make_meta(rel_dir, folder=True))
                count += 1
        for fn in filenames:
            if fn.endswith(".meta"):
                continue
            rel = rel_dir + "/" + fn
            mpath = os.path.join(dirpath, fn + ".meta")
            if not os.path.exists(mpath):
                with open(mpath, "w", encoding="utf-8") as f:
                    f.write(make_meta(rel, folder=False))
                count += 1
    return count


def make_meta(rel_path, folder):
    g = guid_of(rel_path)
    if folder:
        return _meta_text(g, "DefaultImporter", "userData: \n  assetBundleName: \n  assetBundleVariant: \n  folderAsset: yes", folder=True)
    ext = os.path.splitext(rel_path)[1]
    importer, body = IMPORTERS.get(ext, ("DefaultImporter", "userData: \n  assetBundleName: \n  assetBundleVariant: "))
    return _meta_text(g, importer, body, folder=False)


def _meta_text(g, importer, body, folder):
    head = ["fileFormatVersion: 2", "guid: " + g]
    if folder:
        head.append("folderAsset: yes")
        return "\n".join(head + ["DefaultImporter:", "  externalObjects: {}", "  userData: ",
                                 "  assetBundleName: ", "  assetBundleVariant: "]) + "\n"
    return "\n".join(head + [importer + ":", "  " + body.replace("\n  ", "\n  ")]) + "\n"


def main():
    P.write_materials()
    P.write_prefabs()
    roots = build_scene()
    size = write_scene(roots)
    metas = write_metas()
    print("materials: %d, prefabs: %d, scene: %d bytes, metas written: %d"
          % (len(P.M) + len(P.CUSTOM_MATS), len(P.PREFABS), size, metas))


if __name__ == "__main__":
    main()
