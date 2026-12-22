from math import radians
from pathlib import Path

import bpy
from mathutils import Vector

out = Path(__file__).resolve().parents[2] / "Assets" / "Racing" / "Tokyo" / "StreetProps"
out.mkdir(parents=True, exist_ok=True)


def palette():
    colors = {
        "Ink": (0.026, 0.041, 0.08), "Cream": (0.70, 0.76, 0.79),
        "Red": (0.36, 0.028, 0.047), "Glass": (0.034, 0.09, 0.14),
        "Cyan": (0.18, 0.78, 0.96), "Pink": (0.98, 0.14, 0.48),
        "Amber": (1.0, 0.58, 0.25), "Lilac": (0.56, 0.27, 0.91),
    }
    mats = {}
    for name, rgb in colors.items():
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*rgb, 1.0)
        mats[name] = mat
    return mats


def surface(obj, name, mat):
    obj.name = name
    obj.data.materials.append(mats[mat])
    return obj


def box(name, position, size, mat, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = surface(bpy.context.object, name, mat)
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        modifier = obj.modifiers.new("Edge bevel", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
    return obj


def cylinder(name, position, radius, depth, mat, vertices=12):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=position)
    return surface(bpy.context.object, name, mat)


def type_mesh(text, position, size, mat):
    bpy.ops.object.text_add(location=position, rotation=(radians(90), 0, 0))
    obj = bpy.context.object
    obj.data.body = text
    obj.data.align_x = "CENTER"
    obj.data.align_y = "CENTER"
    obj.data.size = size
    obj.data.extrude = 0.002
    surface(obj, text, mat)
    bpy.ops.object.convert(target="MESH")


def vending():
    box("Cabinet", (0, 0, 1.03), (1.17, .74, 2.04), "Red", .04)
    box("Product Display", (-.1, -.378, 1.36), (.80, .032, 1.05), "Glass", .025)
    box("Top Light Box", (0, -.39, 1.92), (1.03, .036, .16), "Cyan", .018)
    box("Price Screen", (.424, -.396, 1.43), (.145, .033, .25), "Ink", .013)
    type_mesh("120", (.423, -.419, 1.47), .071, "Cyan")
    box("Dispensing Slot", (-.035, -.389, .47), (.67, .052, .19), "Ink", .025)
    box("Lower Panel", (0, -.38, .22), (1.06, .034, .21), "Cream", .02)
    for row in range(3):
        for column in range(6):
            x = -.40 + .117 * column
            z = 1.11 + row * .29
            mat = ("Cyan", "Pink", "Amber", "Cream", "Lilac", "Red")[(row * 2 + column) % 6]
            cylinder("Can", (x, -.416, z), .033, .116, mat, 8)
        box("Lit Shelf", (-.105, -.399, 1.035 + row * .29), (.73, .027, .017), "Cyan")


def ramen():
    box("Kiosk Building", (0, 0, 1.6), (5.4, 2.72, 3.2), "Ink", .065)
    box("Service Window", (0, -1.372, 1.74), (4.70, .027, 1.47), "Glass")
    for x in (-2.22, -.74, .74, 2.22):
        box("Window Mullion", (x, -1.43, 1.76), (.075, .075, 1.49), "Red")
    box("Counter", (0, -1.59, 1.07), (5.07, .53, .16), "Cream", .025)
    box("Awning", (0, -1.67, 2.75), (5.60, .99, .13), "Red", .025)
    box("Awning Light", (0, -2.16, 2.73), (5.49, .038, .045), "Pink")
    box("Roof Sign", (0, -1.38, 3.62), (4.18, .2, .73), "Red", .045)
    type_mesh("MIDNIGHT RAMEN", (0, -1.487, 3.63), .39, "Amber")
    for x in (-2.01, 2.01):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=.20, location=(x, -1.99, 2.31))
        lamp = surface(bpy.context.object, "Paper Lantern", "Amber")
        lamp.scale.z = 1.38
        for z in (2.09, 2.53):
            cylinder("Lantern Cap", (x, -1.99, z), .12, .033, "Ink")
    for x in (-1.38, 0, 1.38):
        cylinder("Stool Base", (x, -2, .285), .081, .57, "Ink", 8)
        cylinder("Stool Seat", (x, -2, .59), .22, .094, "Red", 12)


def turn_board():
    for x in (-.86, .86):
        box("Post", (x, 0, .62), (.13, .17, 1.24), "Ink", .012)
        box("Foot", (x, 0, .07), (.36, .49, .13), "Cream", .016)
    box("Chevron Board", (0, 0, 1.22), (2.37, .16, .72), "Ink", .037)
    for x in (-.68, 0, .68):
        for z in (-.135, .135):
            start = Vector((x - .12, -.100, 1.22 + z))
            end = Vector((x + .12, -.100, 1.22))
            segment = box("Chevron", (start + end) / 2, (.07, .043, (end - start).length + .032), "Pink", .006)
            segment.rotation_euler = (end - start).to_track_quat("Z", "Y").to_euler()


for asset, builder in (("VendingMachine", vending), ("RamenKiosk", ramen), ("TurnBoard", turn_board)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = palette()
    builder()
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=str(out / (asset + ".fbx")), use_selection=True,
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             apply_unit_scale=True, bake_space_transform=True, add_leaf_bones=False)
