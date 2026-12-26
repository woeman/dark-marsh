#!/usr/bin/env python3
"""Render all 12 Shaft shots at 1280x720 JPG using Blender Cycles in a single load pass.

Run with Blender's bundled Python:
    /Applications/Blender.app/Contents/MacOS/Blender --background --python tools/shaft/ShaftRender.py -- /tmp/shaft_scene.bin docs/notes/shaft
"""
import math
import os
import struct
import sys

import bpy
import mathutils
import numpy as np

argv = sys.argv
args = argv[argv.index("--") + 1:] if "--" in argv else []
if len(args) < 2:
    sys.exit("Usage: Blender --background --python ShaftRender.py -- <scene.bin> <out_dir> [samples]")

BIN_PATH = args[0]
OUT_DIR = args[1]
SAMPLES = int(args[2]) if len(args) > 2 else 40
ONLY_SHOT = args[3] if len(args) > 3 else None

os.makedirs(OUT_DIR, exist_ok=True)
data = open(BIN_PATH, "rb").read()
at = 0


def take(fmt):
    global at
    out = struct.unpack_from("<" + fmt, data, at)
    at += struct.calcsize("<" + fmt)
    return out if len(out) > 1 else out[0]


def text():
    global at
    n = take("i")
    s = data[at:at + n].decode("utf-8")
    at += n
    return s


def block(dtype, count):
    global at
    out = np.frombuffer(data, dtype, count, at)
    at += out.nbytes
    return out


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

pieces = []
for _ in range(take("i")):
    name, slot = text(), text()
    verts = block("<f4", take("i") * 8).reshape(-1, 8)
    tris = block("<i4", take("i")).reshape(-1, 3)
    pieces.append((name, slot, verts, tris))

looks = {}
for _ in range(take("i")):
    slot, kind = text(), text()
    looks[slot] = (kind, take("12f"))

images = {}
for _ in range(take("i")):
    kind, size, bumpy = text(), take("i"), take("?")
    for suffix in ("", " normal")[:1 + bumpy]:
        pixels = block("u1", size * size * 4)
        img = bpy.data.images.new(kind + suffix, size, size, alpha=True)
        if suffix:
            img.colorspace_settings.name = "Non-Color"
        img.pixels.foreach_set((pixels / 255.0).astype("f4"))
        img.pack()
        images[kind + suffix] = img

crawler_pos = take("3f")
crawler_dir = take("3f")

materials = {}
for slot, (kind, v) in looks.items():
    r, g, b, smooth, metal, bump, tile, gr, gg, gb, textured, cutout = v
    m = materials[slot] = bpy.data.materials.new(slot)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = nodes["Principled BSDF"]

    if slot == "ShaftWingMembrane":
        # Thin gossamer translucent wing membrane: transparent core with delicate pale silver-violet Fresnel sheen!
        nodes.clear()
        out = nodes.new("ShaderNodeOutputMaterial")
        mix = nodes.new("ShaderNodeMixShader")
        transp = nodes.new("ShaderNodeBsdfTransparent")
        pale = nodes.new("ShaderNodeBsdfPrincipled")
        pale.inputs["Base Color"].default_value = (0.76, 0.78, 0.92, 1.0)
        pale.inputs["Roughness"].default_value = 0.28
        pale.inputs["Emission Color"].default_value = (0.24, 0.22, 0.42, 1.0)
        pale.inputs["Emission Strength"].default_value = 0.32
        fres = nodes.new("ShaderNodeLayerWeight")
        fres.inputs["Blend"].default_value = 0.36
        add_fac = nodes.new("ShaderNodeMath")
        add_fac.operation = "ADD"
        add_fac.inputs[1].default_value = 0.18
        clamp_fac = nodes.new("ShaderNodeClamp")
        clamp_fac.inputs["Max"].default_value = 0.58
        links.new(fres.outputs["Facing"], add_fac.inputs[0])
        links.new(add_fac.outputs[0], clamp_fac.inputs["Value"])
        links.new(clamp_fac.outputs[0], mix.inputs["Fac"])
        links.new(transp.outputs[0], mix.inputs[1])
        links.new(pale.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], out.inputs["Surface"])
        continue

    if slot == "ShaftWater":
        # Gossamer falling water: transparent with cool specular edge sheen, never an opaque white wall!
        nodes.clear()
        out = nodes.new("ShaderNodeOutputMaterial")
        mix = nodes.new("ShaderNodeMixShader")
        transp = nodes.new("ShaderNodeBsdfTransparent")
        glossy = nodes.new("ShaderNodeBsdfGlossy")
        glossy.inputs["Color"].default_value = (0.72, 0.76, 1.0, 1.0)
        glossy.inputs["Roughness"].default_value = 0.08
        fres = nodes.new("ShaderNodeLayerWeight")
        fres.inputs["Blend"].default_value = 0.22
        links.new(fres.outputs["Facing"], mix.inputs["Fac"])
        links.new(transp.outputs[0], mix.inputs[1])
        links.new(glossy.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], out.inputs["Surface"])
        continue

    uv, scale = nodes.new("ShaderNodeUVMap"), nodes.new("ShaderNodeMapping")
    scale.inputs["Scale"].default_value = (tile, tile, 1.0)
    links.new(uv.outputs[0], scale.inputs[0])

    tex = nodes.new("ShaderNodeTexImage")
    tex.image = images[kind]
    links.new(scale.outputs[0], tex.inputs[0])

    tint = nodes.new("ShaderNodeVectorMath")
    tint.operation = "MULTIPLY"
    tint.inputs[1].default_value = [c ** 2.2 for c in (r, g, b)]
    links.new(tex.outputs[0], tint.inputs[0])
    links.new(tint.outputs[0], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = max(0.06, 1.0 - smooth * 0.9)
    shader.inputs["Metallic"].default_value = metal

    if kind + " normal" in images and bump > 0.0:
        nmap = nodes.new("ShaderNodeTexImage")
        nmap.image = images[kind + " normal"]
        nbump = nodes.new("ShaderNodeNormalMap")
        nbump.inputs["Strength"].default_value = bump
        links.new(scale.outputs[0], nmap.inputs[0])
        links.new(nmap.outputs[0], nbump.inputs["Color"])
        links.new(nbump.outputs[0], shader.inputs["Normal"])

    if gr + gg + gb > 0.0:
        if slot == "ShaftColdGlass":
            # Modulate cold ice-white glow by the leaded diamond quarry pattern so black lead mullions stand out!
            glow_mul = nodes.new("ShaderNodeVectorMath")
            glow_mul.operation = "MULTIPLY"
            glow_mul.inputs[1].default_value = (gr, gg, gb)
            # Desaturate the warm glass texture into luminance so stained glass reads cold white/silver-violet!
            bw = nodes.new("ShaderNodeRGBToBW")
            links.new(tex.outputs[0], bw.inputs[0])
            links.new(bw.outputs[0], glow_mul.inputs[0])
            links.new(glow_mul.outputs[0], shader.inputs["Emission Color"])
            shader.inputs["Emission Strength"].default_value = 1.65
        elif textured:
            glow_mul = nodes.new("ShaderNodeVectorMath")
            glow_mul.operation = "MULTIPLY"
            glow_mul.inputs[1].default_value = (gr, gg, gb)
            links.new(tex.outputs[0], glow_mul.inputs[0])
            links.new(glow_mul.outputs[0], shader.inputs["Emission Color"])
            shader.inputs["Emission Strength"].default_value = 1.15
        else:
            shader.inputs["Emission Color"].default_value = (gr, gg, gb, 1.0)
            shader.inputs["Emission Strength"].default_value = 1.0
    if cutout:
        links.new(tex.outputs[1], shader.inputs["Alpha"])

# Merge pieces by material group for super-fast Cycles BVH construction while keeping separate hero visibility if needed.
flip = [0, 2, 1]  # Unity (x, y, z) -> Blender (x, z, y)
total_tris = 0
for name, slot, v, t in pieces:
    if not len(t):
        continue
    total_tris += len(t)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(v[:, :3][:, flip].tolist(), [], t[:, ::-1].tolist())
    mesh.uv_layers.new().data.foreach_set("uv", v[t[:, ::-1].ravel(), 6:8].ravel())
    mesh.materials.append(materials[slot])
    mesh.shade_smooth()
    mesh.normals_split_custom_set_from_vertices(v[:, 3:6][:, flip].tolist())
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)

print(f"Loaded {len(pieces)} objects, {total_tris:,} triangles")


def u2b(x, y, z):
    return np.array([x, z, y], dtype=np.float64)


def add_light(kind, energy, color, place=None, target=None, size=1.5, spot_deg=45.0):
    lamp = bpy.data.lights.new(kind, kind)
    lamp.energy = energy
    lamp.color = color
    if kind == "SUN":
        lamp.angle = 0.25
    elif kind == "SPOT":
        lamp.spot_size = math.radians(spot_deg)
        lamp.spot_blend = 0.45
        lamp.shadow_soft_size = size
    else:
        lamp.shadow_soft_size = size
    obj = bpy.data.objects.new(kind, lamp)
    if place is not None:
        obj.location = place
    if target is not None and place is not None:
        d = mathutils.Vector(target - place)
        obj.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(obj)
    return obj


# Top dark marsh water plane at y = 0 (with a circular hole at r < 16.9 m so we see right down the Shaft!).
water_mesh = bpy.data.meshes.new("TopMarshWater")
segs, rings = 72, 2
wv, wf = [], []
for j in range(rings):
    rad_r = 16.95 if j == 0 else 120.0
    for i in range(segs):
        a = i / segs * math.tau
        wv.append((math.cos(a) * rad_r, math.sin(a) * rad_r, 0.0))
for i in range(segs):
    ni = (i + 1) % segs
    wf.append((i, ni, segs + ni, segs + i))
water_mesh.from_pydata(wv, [], wf)
wmat = bpy.data.materials.new("TopMarshWaterMat")
wmat.use_nodes = True
wbsdf = wmat.node_tree.nodes["Principled BSDF"]
wbsdf.inputs["Base Color"].default_value = (0.012, 0.015, 0.022, 1.0)
wbsdf.inputs["Roughness"].default_value = 0.09
wnoise = wmat.node_tree.nodes.new("ShaderNodeTexNoise")
wnoise.inputs["Scale"].default_value = 2.6
wbump = wmat.node_tree.nodes.new("ShaderNodeBump")
wbump.inputs["Strength"].default_value = 0.09
wmat.node_tree.links.new(wnoise.outputs[0], wbump.inputs["Height"])
wmat.node_tree.links.new(wbump.outputs[0], wbsdf.inputs["Normal"])
water_mesh.materials.append(wmat)
scene.collection.objects.link(bpy.data.objects.new("TopMarshWater", water_mesh))

# World sky: procedural mottled overcast pre-dawn first grey light (never a flat uniform grey disc!).
world = scene.world = bpy.data.worlds.new("ShaftSky")
world.use_nodes = True
wn, wl = world.node_tree.nodes, world.node_tree.links
bg = wn["Background"]
tcoord = wn.new("ShaderNodeTexCoord")
cloud = wn.new("ShaderNodeTexNoise")
cloud.inputs["Scale"].default_value = 3.2
cloud.inputs["Detail"].default_value = 6.0
cloud.inputs["Roughness"].default_value = 0.62
ramp = wn.new("ShaderNodeValToRGB")
ramp.color_ramp.elements[0].position = 0.30
ramp.color_ramp.elements[0].color = (0.045, 0.062, 0.095, 1.0)
ramp.color_ramp.elements[1].position = 0.78
ramp.color_ramp.elements[1].color = (0.18, 0.22, 0.29, 1.0)
wl.new(tcoord.outputs["Generated"], cloud.inputs["Vector"])
wl.new(cloud.outputs["Fac"], ramp.inputs["Fac"])
wl.new(ramp.outputs["Color"], bg.inputs["Color"])
bg.inputs["Strength"].default_value = 1.25

# Cold overcast first-grey-light sky grazing the top 25 m marsh & rim coping, leaving the deep Shaft dark & violet-lit!
sun = bpy.data.lights.new("FirstGreyLight", "SUN")
sun.energy = 1.85
sun.color = (0.76, 0.85, 1.0)
sun.angle = 0.26
sun_obj = bpy.data.objects.new("FirstGreyLight", sun)
sun_obj.rotation_euler = np.radians((20, 0, -24))
scene.collection.objects.link(sun_obj)

# COLD VIOLET UPWELLING BIOLUMINESCENCE FROM BELOW (NO TORCHES ANYWHERE!)
add_light("POINT", 420000.0, (0.42, 0.18, 1.0), place=u2b(0, -162, 0), size=16.0)
add_light("POINT", 240000.0, (0.50, 0.28, 1.0), place=u2b(20, -130, -16), size=12.0)
add_light("POINT", 240000.0, (0.46, 0.24, 1.0), place=u2b(-20, -130, 18), size=12.0)
add_light("POINT", 115000.0, (0.56, 0.36, 1.0), place=u2b(0, -96, 0), size=10.0)
add_light("POINT", 32000.0, (0.54, 0.36, 1.0), place=u2b(0, -56, 0), size=6.0)
add_light("POINT", 12000.0, (0.56, 0.40, 1.0), place=u2b(0, -28, 0), size=5.0)
add_light("POINT", 6500.0, (0.64, 0.52, 1.0), place=u2b(0, -10, 0), size=4.0)
# Subtle violet bounce under Jump Gap 1 so shattered stair edges gleam clearly against the abyss!
add_light("POINT", 16000.0, (0.58, 0.40, 1.0), place=u2b(-11.2, -8.5, -10.8), size=2.4)

# Upward violet column spotlights grazing the undersides of arches, corbels, roots and the Great Bell from below!
add_light("SPOT", 190000.0, (0.52, 0.28, 1.0), place=u2b(0, -110, 0), target=u2b(0, 10, 0), size=5.0, spot_deg=60.0)
add_light("SPOT", 42000.0, (0.64, 0.46, 1.0), place=u2b(-11, -14, -4), target=u2b(-7.6, -8.2, 0), size=1.8, spot_deg=55.0)

# Wax Chapel still candle warm ivory local glow + cold-white apse lancet backlight.
add_light("POINT", 1800.0, (1.0, 0.78, 0.44), place=u2b(19.2, -29.0, 0.0), size=1.4)
add_light("POINT", 650.0, (0.74, 0.86, 1.0), place=u2b(21.6, -26.4, 0.0), size=1.2)

# Root Bridge subtle pulsing violet underside glow.
add_light("POINT", 1800.0, (0.52, 0.26, 1.0), place=u2b(0, -21.2, 0), size=2.2)

# Sealed Door low-angle cold violet rim grazing up across the 3 storeys of closed hands so every knuckle casts dramatic relief shadows!
add_light("SPOT", 26000.0, (0.56, 0.38, 1.0), place=u2b(0, -40.2, -13.0), target=u2b(0, -34.5, -17.4), size=1.4, spot_deg=72.0)

# Wall Crawler's strong narrow amber-orange spotlight slashing dramatically across the dark gothic wall ahead of it!
cp = u2b(*crawler_pos)
cd = u2b(*crawler_dir)
add_light("SPOT", 76000.0, (1.0, 0.42, 0.06), place=cp - cd * 0.45 + np.array([0, 0, 0.35]), target=cp + cd * 6.5, size=0.22, spot_deg=32.0)
add_light("POINT", 1250.0, (1.0, 0.40, 0.08), place=cp + np.array([0, 0, 0.22]), size=0.16)

# Subtle layered violet atmospheric haze strata (transparent enough to reveal ALL THREE city layers with rich depth!).
haze_specs = [
    (-32.0, 38.0, 26.0, 0.00055, (0.24, 0.16, 0.48)),
    (-70.0, 44.0, 36.0, 0.00095, (0.30, 0.16, 0.66)),
    (-110.0, 82.0, 36.0, 0.00135, (0.34, 0.16, 0.74)),
    (-154.0, 140.0, 44.0, 0.00175, (0.30, 0.14, 0.68)),
]
for idx, (hy, span, tall, dens, col) in enumerate(haze_specs):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, hy))
    box = bpy.context.object
    box.name = f"HazeLayer_{idx}"
    box.scale = (span, span, tall)
    hmat = bpy.data.materials.new(f"HazeMat_{idx}")
    hmat.use_nodes = True
    hmat.node_tree.nodes.clear()
    out = hmat.node_tree.nodes.new("ShaderNodeOutputMaterial")
    scat = hmat.node_tree.nodes.new("ShaderNodeVolumeScatter")
    scat.inputs["Color"].default_value = (*col, 1.0)
    scat.inputs["Density"].default_value = dens
    scat.inputs["Anisotropy"].default_value = 0.25
    hmat.node_tree.links.new(scat.outputs[0], out.inputs["Volume"])
    box.data.materials.append(hmat)

# Configure Cycles with Metal GPU if available, AgX color management, 1280x720 JPG!
scene.render.engine = "CYCLES"
scene.cycles.samples = SAMPLES
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 4
scene.cycles.volume_bounces = 0
scene.cycles.volume_step_rate = 3.0
scene.cycles.volume_max_steps = 36
try:
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "METAL"
    prefs.get_devices()
    metal_found = False
    for dev in prefs.devices:
        if dev.type == "METAL":
            dev.use = True
            metal_found = True
    if metal_found:
        scene.cycles.device = "GPU"
        print("Cycles using Apple Silicon METAL GPU")
except Exception as e:
    print("Cycles CPU fallback:", e)

scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.view_settings.view_transform = "AgX"
scene.view_settings.exposure = 0.15
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 90

cam_data = bpy.data.cameras.new("ShaftCamera")
cam_data.sensor_fit = "VERTICAL"
cam_data.clip_start = 0.1
cam_data.clip_end = 500.0
cam_obj = bpy.data.objects.new("ShaftCamera", cam_data)
scene.collection.objects.link(cam_obj)
scene.camera = cam_obj

# Twelve honest, cleanly framed inspection shots covering every ledge, architectural motif, and all 3 city layers!
cx, cy, cz = crawler_pos
SHOTS = [
    ("shaft-01-rim-overlook.jpg",        (0.0, 2.7, -25.2),     (0.0, -4.5, 10.0),    52, 0.55),
    ("shaft-02-straight-down-city.jpg",  (3.4, -2.0, -11.6),    (0.0, -142.0, 2.0),   62, 0.42),
    ("shaft-03-bell-ledge.jpg",          (-11.4, -8.3, -2.5),   (-5.4, -10.8, 0.8),   54, 0.35),
    ("shaft-04-broken-stair.jpg",        (-6.2, -2.6, -12.4),   (-13.6, -8.4, -3.8),  56, 0.55),
    ("shaft-05-root-bridge.jpg",         (3.0, -17.5, 13.8),    (-0.5, -21.2, -14.0), 56, 0.32),
    ("shaft-06-bridge-city-parallax.jpg",(3.4, -17.8, 1.5),     (-3.0, -145.0, -2.0), 62, 0.46),
    ("shaft-07-wax-chapel.jpg",          (14.0, -28.4, 0.5),    (22.0, -28.8, 0.0),   54, 0.10),
    ("shaft-08-sealed-door.jpg",         (-0.8, -38.6, -9.2),   (0.0, -35.0, -17.35), 62, 0.34),
    ("shaft-09-wall-cathedral-detail.jpg",(-6.5, -11.5, -4.5),  (14.5, -14.8, 7.5),   56, 0.40),
    ("shaft-10-crawler-on-wall.jpg",     (cx * 0.44, cy + 1.0, cz * 0.44), (cx, cy, cz), 46, 0.14),
    ("shaft-11-deep-city-close.jpg",     (0.0, -76.0, -7.5),    (4.0, -138.0, 10.0),  62, 0.48),
    ("shaft-12-looking-up-throat.jpg",   (2.5, -38.4, -11.4),   (-1.5, 2.0, 3.5),     62, 0.25),
]

only_list = [s.strip() for s in ONLY_SHOT.split(",")] if ONLY_SHOT else None
for fname, eye_u, look_u, fov, exp in SHOTS:
    if only_list and not any(tok in fname for tok in only_list):
        continue
    eye_b = u2b(*eye_u)
    look_b = u2b(*look_u)
    cam_data.angle = math.radians(fov)
    cam_obj.location = eye_b
    cam_obj.rotation_euler = mathutils.Vector(look_b - eye_b).to_track_quat("-Z", "Y").to_euler()
    scene.view_settings.exposure = exp
    out_path = os.path.join(OUT_DIR, fname)
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print("saved", out_path)
