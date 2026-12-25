#!/usr/bin/env python3
"""Draw posed models written by `playtest export`, using Blender's Python module (pip install bpy).

    dotnet run -- export /tmp/a.bin "giant@0,0,180{Anger=1}" "hunter@3,-5,200"
    python3 render.py /tmp/a.bin /tmp/a.jpg --mood marsh --from 0,1.7,-14 --look 0,5,0

Positions are the game's: x right, y up, z forward. Models face +z, so a camera at negative z needs yaw 180.
"""
import argparse
import struct

import bpy
import numpy as np

p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
p.add_argument("file")
p.add_argument("out")
p.add_argument("--mood", choices=["studio", "marsh"], default="studio", help="studio shows form, marsh is how the dark first beat feels")
p.add_argument("--from", dest="eye", default="0,1.7,-10")
p.add_argument("--look", default="0,1.5,0")
p.add_argument("--fov", type=float, default=45, help="vertical degrees")
p.add_argument("--size", default="800x600")
p.add_argument("--samples", type=int, default=48)
p.add_argument("--exposure", type=float, default=0)
p.add_argument("--fog", type=float, default=0, help="fog density, for example 0.02. Slow")
p.add_argument("--lamp", action="append", default=[], help="x,y,z,watts[,r,g,b] extra light, for example a cage fire or the lantern")
a = p.parse_args()

data = open(a.file, "rb").read()
at = 0


def take(fmt):
    global at
    out = struct.unpack_from("<" + fmt, data, at)
    at += struct.calcsize("<" + fmt)
    return out if len(out) > 1 else out[0]


def text():
    global at
    n = take("i")
    s = data[at:at + n].decode()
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
    vertices = block("<f4", take("i") * 8).reshape(-1, 8)
    pieces.append((name, slot, vertices, block("<i4", take("i")).reshape(-1, 3)))
looks = {}
for _ in range(take("i")):
    slot, kind = text(), text()
    looks[slot] = (kind, take("12f"))
images = {}
for _ in range(take("i")):
    kind, size, bumpy = text(), take("i"), take("?")
    for suffix in ("", " normal")[:1 + bumpy]:
        pixels = block("u1", size * size * 4)
        image = bpy.data.images.new(kind + suffix, size, size, alpha=True)
        if suffix:
            image.colorspace_settings.name = "Non-Color"
        image.pixels.foreach_set((pixels / 255).astype("f4"))
        image.pack()
        images[kind + suffix] = image

materials = {}
for slot, (kind, v) in looks.items():
    r, g, b, smooth, metal, bump, tile, gr, gg, gb, textured, cutout = v
    m = materials[slot] = bpy.data.materials.new(slot)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = nodes["Principled BSDF"]
    uv, scale = nodes.new("ShaderNodeUVMap"), nodes.new("ShaderNodeMapping")
    scale.inputs["Scale"].default_value = (tile, tile, 1)
    links.new(uv.outputs[0], scale.inputs[0])
    colour = nodes.new("ShaderNodeTexImage")
    colour.image = images[kind]
    links.new(scale.outputs[0], colour.inputs[0])
    tint = nodes.new("ShaderNodeVectorMath")
    tint.operation = "MULTIPLY"
    # Unity's material colours are sRGB values.
    tint.inputs[1].default_value = [c ** 2.2 for c in (r, g, b)]
    links.new(colour.outputs[0], tint.inputs[0])
    links.new(tint.outputs[0], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = 1 - smooth * 0.9
    shader.inputs["Metallic"].default_value = metal
    if kind + " normal" in images:
        normal, turn = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeNormalMap")
        normal.image = images[kind + " normal"]
        turn.inputs["Strength"].default_value = bump
        links.new(scale.outputs[0], normal.inputs[0])
        links.new(normal.outputs[0], turn.inputs["Color"])
        links.new(turn.outputs[0], shader.inputs["Normal"])
    if gr + gg + gb > 0:
        shader.inputs["Emission Color"].default_value = (gr, gg, gb, 1)
        shader.inputs["Emission Strength"].default_value = 1
        if textured:
            glow = nodes.new("ShaderNodeVectorMath")
            glow.operation = "MULTIPLY"
            glow.inputs[1].default_value = (gr, gg, gb)
            links.new(colour.outputs[0], glow.inputs[0])
            links.new(glow.outputs[0], shader.inputs["Emission Color"])
    if cutout:
        links.new(colour.outputs[1], shader.inputs["Alpha"])

flip = [0, 2, 1]  # Unity is left-handed with y up. Swapping y and z gives Blender's axes.
for name, slot, v, t in pieces:
    if not len(t):
        continue
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(v[:, :3][:, flip].tolist(), [], t[:, ::-1].tolist())
    mesh.uv_layers.new().data.foreach_set("uv", v[t[:, ::-1].ravel(), 6:8].ravel())
    mesh.materials.append(materials[slot])
    mesh.shade_smooth()
    mesh.normals_split_custom_set_from_vertices(v[:, 3:6][:, flip].tolist())
    scene.collection.objects.link(bpy.data.objects.new(name, mesh))


def vec(s):
    x, y, z = (float(n) for n in s.split(",")[:3])
    return np.array([x, z, y])


def light(kind, energy, colour, place=None, turn=None, size=1.0):
    lamp = bpy.data.lights.new(kind, kind)
    lamp.energy, lamp.color = energy, colour
    if kind == "SUN":
        lamp.angle = 0.1
    else:
        lamp.shadow_soft_size = size
    o = bpy.data.objects.new(kind, lamp)
    if place is not None:
        o.location = place
    if turn is not None:
        o.rotation_euler = np.radians(turn)
    scene.collection.objects.link(o)


world = scene.world = bpy.data.worlds.new("Sky")
world.use_nodes = True
sky = world.node_tree.nodes["Background"]
floor = bpy.data.materials.new("Floor")
floor.use_nodes = True
ground = floor.node_tree.nodes["Principled BSDF"]
if a.mood == "studio":
    sky.inputs[0].default_value = (0.32, 0.36, 0.42, 1)
    light("SUN", 3.0, (1, 0.96, 0.9), turn=(50, 0, -35))
    light("SUN", 1.0, (0.7, 0.8, 1), turn=(60, 0, 140))
    ground.inputs["Base Color"].default_value = (0.12, 0.13, 0.13, 1)
    ground.inputs["Roughness"].default_value = 0.7
else:
    sky.inputs[0].default_value = (0.018, 0.030, 0.042, 1)
    # A cold rim from behind, as the dawn does, and black water.
    light("SUN", 0.55, (0.62, 0.76, 1), turn=(-62, 0, 24))
    light("SUN", 0.12, (0.62, 0.76, 1), turn=(48, 0, -30))
    ground.inputs["Base Color"].default_value = (0.006, 0.008, 0.007, 1)
    ground.inputs["Roughness"].default_value = 0.12
    noise, bumps = floor.node_tree.nodes.new("ShaderNodeTexNoise"), floor.node_tree.nodes.new("ShaderNodeBump")
    noise.inputs["Scale"].default_value = 2.2
    bumps.inputs["Strength"].default_value = 0.12
    floor.node_tree.links.new(noise.outputs[0], bumps.inputs["Height"])
    floor.node_tree.links.new(bumps.outputs[0], ground.inputs["Normal"])
bpy.ops.mesh.primitive_plane_add(size=600)
bpy.context.object.data.materials.append(floor)
for spec in a.lamp:
    n = [float(x) for x in spec.split(",")]
    light("POINT", n[3], n[4:7] or (1, 0.45, 0.15), place=(n[0], n[2], n[1]), size=0.15)
if a.fog:
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 14))
    box = bpy.context.object
    box.scale = (160, 160, 30)
    air = bpy.data.materials.new("Air")
    air.use_nodes = True
    air.node_tree.nodes.clear()
    out, scatter = air.node_tree.nodes.new("ShaderNodeOutputMaterial"), air.node_tree.nodes.new("ShaderNodeVolumeScatter")
    scatter.inputs["Density"].default_value = a.fog
    scatter.inputs["Anisotropy"].default_value = 0.35
    air.node_tree.links.new(scatter.outputs[0], out.inputs["Volume"])
    box.data.materials.append(air)

camera = bpy.data.cameras.new("Camera")
camera.sensor_fit = "VERTICAL"
camera.angle = np.radians(a.fov)
eye = bpy.data.objects.new("Camera", camera)
eye.location = vec(a.eye)
import mathutils
eye.rotation_euler = mathutils.Vector(vec(a.look) - vec(a.eye)).to_track_quat("-Z", "Y").to_euler()
scene.collection.objects.link(eye)
scene.camera = eye
scene.render.engine = "CYCLES"
scene.cycles.samples = a.samples
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 4
scene.render.resolution_x, scene.render.resolution_y = (int(n) for n in a.size.split("x"))
scene.view_settings.view_transform = "AgX"
scene.view_settings.exposure = a.exposure
scene.render.image_settings.file_format = "JPEG" if a.out.lower().endswith(("jpg", "jpeg")) else "PNG"
scene.render.image_settings.quality = 90
scene.render.filepath = a.out
bpy.ops.render.render(write_still=True)
print("saved", a.out)
