#!/usr/bin/env python3
"""
MetroS25 AI mask / collider semantics check (no Unity required).

Decodes the LayerMask values that are actually serialized in the scene and asserts the invariants the
design depends on:

  * enemy VISION mask  = geometry only  -> must NOT contain Player or Enemy
    (a Linecast that hits the player's own capsule would freeze awareness at 0)
  * enemy ATTACK mask  = geometry + Player, no Enemy
    (bullets must reach the player and must not detonate on the shooter)
  * player weapon hitMask = includes Enemy, excludes Player
    (players must be able to shoot enemies, not themselves)
  * WeaponManager.enemyMask includes Enemy (stealth melee)
  * every enemy has a CapsuleCollider with the documented size, on the Enemy layer

Exit code 0 = all invariants hold.
"""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCENE = os.path.join(ROOT, "Assets", "Scenes", "TunnelVerticalSlice.unity")

# layer indices from ProjectSettings/TagManager.asset
LAYERS = {0: "Default", 5: "UI", 8: "Player", 9: "Enemy", 10: "Environment"}
bit = lambda name: 1 << [k for k, v in LAYERS.items() if v == name][0]

PLAYER, ENEMY, ENV, DEFAULT = bit("Player"), bit("Enemy"), bit("Environment"), bit("Default")

FAILS = []
NOTES = []


def guid_of(rel):
    import hashlib
    return hashlib.md5(rel.encode()).hexdigest()


def decode(mask):
    return sorted(LAYERS.get(i, "layer%d" % i) for i in range(32) if mask & (1 << i))


def check(name, cond, detail):
    (NOTES if cond else FAILS).append(("OK   " if cond else "FAIL ") + name + ": " + detail)


def main():
    raw = open(SCENE, encoding="utf-8").read()
    parts = re.split(r"^--- !u!(\d+) &(-?\d+)$", raw, flags=re.M)
    blocks = {}
    gameobjects = {}
    order = []
    for i in range(1, len(parts), 3):
        tag, fid, body = parts[i], int(parts[i + 1]), parts[i + 2]
        blocks[fid] = (tag, body)
        order.append((tag, fid, body))
        if tag == "1":
            nm = re.search(r"^  m_Name: (.*)$", body, re.M)
            layer = re.search(r"^  m_Layer: (\d+)$", body, re.M)
            comps = [int(x) for x in re.findall(r"^\s*- component: \{fileID: (-?\d+)\}", body, re.M)]
            gameobjects[fid] = {
                "name": nm.group(1).strip() if nm else "?",
                "layer": int(layer.group(1)) if layer else 0,
                "components": comps,
            }

    script_guid = {name: guid_of("Assets/Scripts/%s" % path) for name, path in {
        "HumanoidEnemy": "AI/HumanoidEnemy.cs",
        "MutantNosalis": "AI/MutantNosalis.cs",
        "WeaponBase": "Weapons/WeaponBase.cs",
        "BastardSMG": "Weapons/BastardSMG.cs",
        "DupletShotgun": "Weapons/DupletShotgun.cs",
        "WeaponManager": "Weapons/WeaponManager.cs",
        "PlayerLightDetector": "Stealth/PlayerLightDetector.cs",
    }.items()}

    found = {k: [] for k in script_guid}
    for tag, fid, body in order:
        if tag != "114":
            continue
        m = re.search(r"m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32}), type: 3\}", body)
        if not m:
            continue
        goid = int(re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body).group(1))
        for name, g in script_guid.items():
            if m.group(1) == g:
                found[name].append((goid, body))

    def mask_field(body, field):
        m = re.search(r"^  %s:\s*\n\s*serializedVersion: 2\s*\n\s*m_Bits: (-?\d+)" % field, body, re.M)
        if not m:  # single-line form
            m = re.search(r"^  %s: \{serializedVersion: 2, m_Bits: (-?\d+)\}" % field, body, re.M)
        return int(m.group(1)) & 0xFFFFFFFF if m else None

    # ---------------------------------------------------------------- enemies
    assert len(found["HumanoidEnemy"]) == 1, "expected 1 HumanoidEnemy, found %d" % len(found["HumanoidEnemy"])
    for comp_name in ("HumanoidEnemy", "MutantNosalis"):
        for goid, body in found[comp_name]:
            go = gameobjects.get(goid, {})
            vis = mask_field(body, "visionMask")
            check("%s(%s).visionMask excludes Player" % (comp_name, go.get("name")),
                  vis is not None and vis & PLAYER == 0,
                  "mask=%d -> %s" % (vis, decode(vis or 0)))
            check("%s(%s).visionMask excludes Enemy" % (comp_name, go.get("name")),
                  vis is not None and vis & ENEMY == 0,
                  "mask=%d -> %s" % (vis, decode(vis or 0)))
            check("%s(%s).visionMask keeps geometry" % (comp_name, go.get("name")),
                  vis is not None and (vis & ENV) != 0,
                  "Environment bit present")

    for goid, body in found["HumanoidEnemy"]:
        atk = mask_field(body, "attackMask")
        check("HumanoidEnemy.attackMask includes Player",
              atk is not None and (atk & PLAYER) != 0,
              "mask=%s -> %s" % (atk, decode(atk or 0)))
        check("HumanoidEnemy.attackMask includes geometry",
              atk is not None and (atk & (ENV | DEFAULT)) != 0, "Environment/Default bit present")
        check("HumanoidEnemy.attackMask excludes Enemy (no self-hits)",
              atk is not None and (atk & ENEMY) == 0, "no Enemy bit")

    # ---------------------------------------------------------------- player weapons
    for wname in ("BastardSMG", "DupletShotgun"):
        for goid, body in found[wname]:
            hm = mask_field(body, "hitMask")
            go = gameobjects.get(goid, {})
            check("%s(%s).hitMask includes Enemy" % (wname, go.get("name")),
                  hm is not None and (hm & ENEMY) != 0, "mask=%s" % hm)
            check("%s(%s).hitMask excludes Player" % (wname, go.get("name")),
                  hm is not None and (hm & PLAYER) == 0, "mask=%s" % hm)

    for goid, body in found["WeaponManager"]:
        em = mask_field(body, "enemyMask")
        check("WeaponManager.enemyMask includes Enemy", em is not None and (em & ENEMY) != 0, "mask=%s" % em)
        check("WeaponManager.enemyMask excludes Player", em is not None and (em & PLAYER) == 0, "mask=%s" % em)

    for goid, body in found["PlayerLightDetector"]:
        om = mask_field(body, "occlusionMask")
        check("PlayerLightDetector.occlusionMask is geometry-only",
              om is not None and (om & (PLAYER | ENEMY)) == 0, "mask=%s -> %s" % (om, decode(om or 0)))

    # ---------------------------------------------------------------- colliders
    expected = {"HumanoidEnemy": (0.38, 1.8, 0.9), "MutantNosalis": (0.45, 1.1, 0.55)}
    for comp_name, (radius, height, center_y) in expected.items():
        for goid, _ in found[comp_name]:
            go = gameobjects.get(goid, {})
            capsule = None
            for cid in go.get("components", []):
                tag, body = blocks.get(cid, (None, ""))
                if tag == "136":
                    capsule = body
            check("%s(%s) has a CapsuleCollider" % (comp_name, go.get("name")), capsule is not None,
                  "found" if capsule else "MISSING - enemies would be unshootable")
            if capsule:
                r = re.search(r"m_Radius: ([\d\.]+)", capsule)
                h = re.search(r"m_Height: ([\d\.]+)", capsule)
                cy = re.search(r"m_Center: \{x: [-\d\.]+, y: ([-\d\.]+)", capsule)
                check("%s collider radius == %s" % (comp_name, radius),
                      r and abs(float(r.group(1)) - radius) < 1e-3, "got %s" % (r.group(1) if r else "?"))
                check("%s collider height == %s" % (comp_name, height),
                      h and abs(float(h.group(1)) - height) < 1e-3, "got %s" % (h.group(1) if h else "?"))
                check("%s collider center.y == %s" % (comp_name, center_y),
                      cy and abs(float(cy.group(1)) - center_y) < 1e-3, "got %s" % (cy.group(1) if cy else "?"))
            check("%s(%s) is on the Enemy layer" % (comp_name, go.get("name")),
                  go.get("layer") == 9, "layer=%s" % go.get("layer"))

    for line in NOTES + FAILS:
        print(line)
    print("\nlayer indices: " + ", ".join("%d=%s" % (k, v) for k, v in sorted(LAYERS.items())))
    print("%d checks passed, %d failed" % (len(NOTES), len(FAILS)))
    return 1 if FAILS else 0


if __name__ == "__main__":
    sys.exit(main())
