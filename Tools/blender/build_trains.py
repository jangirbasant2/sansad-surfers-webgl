import bpy
import bmesh
import math
import os

OUT_FBX_DIR = r"C:\Users\jangi\OneDrive\Desktop\Sansad surfer\Assets\Models\Trains"
os.makedirs(OUT_FBX_DIR, exist_ok=True)

MAT_COLORS = {
    "Mat_VB_Body": (0.95, 0.94, 0.90, 1.0),
    "Mat_VB_Stripe": (0.11, 0.31, 0.62, 1.0),
    "Mat_VB_Visor": (0.10, 0.12, 0.18, 1.0),
    "Mat_VB_NoseBand": (0.96, 0.45, 0.10, 1.0),
    "Mat_ICFBlue": (0.12, 0.36, 0.67, 1.0),
    "Mat_RajdhaniRed": (0.72, 0.15, 0.18, 1.0),
    "Mat_CreamBand": (0.95, 0.92, 0.84, 1.0),
    "Mat_GoldStripe": (0.92, 0.68, 0.14, 1.0),
    "Mat_SteelGrey": (0.72, 0.75, 0.79, 1.0),
    "Mat_MaroonBand": (0.49, 0.13, 0.23, 1.0),
    "Mat_HazardYellow": (0.97, 0.77, 0.06, 1.0),
    "Mat_RoofGrey": (0.50, 0.53, 0.57, 1.0),
    "Mat_WindowDark": (0.14, 0.18, 0.26, 1.0),
    "Mat_BogieDark": (0.17, 0.18, 0.23, 1.0),
    "Mat_SteelBar": (0.85, 0.87, 0.90, 1.0),
    "Mat_HeadlightGlow": (1.0, 0.95, 0.72, 1.0),
    "Mat_TailRed": (0.92, 0.12, 0.12, 1.0),
}


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)


def get_mat(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = MAT_COLORS.get(name, (0.8, 0.8, 0.8, 1.0))
    return mat


def make_empty(name, loc=(0, 0, 0), parent=None):
    obj = bpy.data.objects.new(name, None)
    obj.location = loc
    bpy.context.collection.objects.link(obj)
    if parent:
        obj.parent = parent
    return obj


def finalize_mesh_data(bm, uv_scale=0.45):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    if len(bm.verts) > 3 and bm.calc_volume(signed=True) < -1e-7:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        bm.normal_update()
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            c = loop.vert.co
            if az >= ax and az >= ay:
                u, v = c.x, c.y
            elif ax >= ay:
                u, v = c.y, c.z
            else:
                u, v = c.x, c.z
            loop[uv_layer].uv = (u * uv_scale + 0.5, v * uv_scale + 0.5)


def make_mesh(name, bm, mat_name, loc=(0, 0, 0), rot=(0, 0, 0), parent=None, uv_scale=0.45):
    finalize_mesh_data(bm, uv_scale=uv_scale)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(get_mat(mat_name))
    if parent:
        obj.parent = parent
    return obj


def bm_box(sx, sy, sz, offset=(0, 0, 0), bevel=0.04):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES')
    for v in bm.verts:
        v.co.x += offset[0]
        v.co.y += offset[1]
        v.co.z += offset[2]
    return bm


def bm_cyl(r, depth, segs=16, axis='Z', offset=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r, radius2=r, depth=depth)
    for v in bm.verts:
        if axis == 'X':
            v.co.x, v.co.z = v.co.z, -v.co.x
        elif axis == 'Y':
            v.co.y, v.co.z = -v.co.z, v.co.y
        v.co.x += offset[0]
        v.co.y += offset[1]
        v.co.z += offset[2]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    if bm.calc_volume(signed=True) < -1e-7:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    return bm


def add_bogies(root, length):
    for b_idx, by in enumerate([-length * 0.32, length * 0.32]):
        bogie = make_empty(f"Bogie_{b_idx}", (0, by, 0.36), root)
        make_mesh(f"BogieFrame_{b_idx}", bm_box(1.75, 2.2, 0.24, (0, 0, 0.02), 0.03), "Mat_BogieDark", parent=bogie, uv_scale=0.8)
        for w_idx, wy in enumerate([-0.72, 0.72]):
            axle = make_empty(f"Axle_{b_idx}_{w_idx}", (0, wy, -0.05), bogie)
            for sx_name, sx in [("L", 0.76), ("R", -0.76)]:
                make_mesh(f"Wheel_{b_idx}_{w_idx}_{sx_name}", bm_cyl(0.30, 0.14, 16, 'X', (sx, 0, 0)), "Mat_SteelGrey", parent=axle, uv_scale=1.6)


def build_vande_bharat():
    clear_scene()
    root = make_empty("Root")
    length = 12.6
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 2.16
        v.co.y *= length
        v.co.z *= 2.55
    for v in bm.verts:
        if v.co.y < -length * 0.25:
            if v.co.z > 0.2:
                v.co.y += 1.65
                v.co.x *= 0.80
                v.co.z -= 0.48
            else:
                v.co.y -= 0.35
                v.co.x *= 0.82
                v.co.z -= 0.15
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.14, segments=3, affect='EDGES')
    for v in bm.verts:
        v.co.z += 1.85
    make_mesh("VB_Body", bm, "Mat_VB_Body", parent=root, uv_scale=0.32)

    make_mesh("VB_Roof", bm_box(1.94, length - 3.4, 0.24, (0, 1.25, 3.06), 0.08), "Mat_VB_Body", parent=root, uv_scale=0.35)
    # Proud band & flush side windows cleanly offset >= 0.025m to prevent any Z-fighting
    make_mesh("VB_WindowBand", bm_box(2.22, length - 3.2, 0.65, (0, 0.9, 2.12), 0.02), "Mat_VB_Stripe", parent=root, uv_scale=0.38)
    for side in (-1.135, 1.135):
        for wi in range(5):
            wy = -2.2 + wi * 1.9
            make_mesh(f"VB_Win_{side}_{wi}", bm_box(0.05, 1.25, 0.46, (side, wy, 2.12), 0.01), "Mat_WindowDark", parent=root, uv_scale=0.9)

    make_mesh("VB_CabinVisor", bm_box(1.58, 1.35, 0.22, (0, 0, 0), 0.04), "Mat_VB_Visor", loc=(0, -5.28, 2.04), rot=(0.82, 0, 0), parent=root, uv_scale=0.7)
    make_mesh("VB_NoseAccent", bm_box(1.92, 2.15, 0.32, (0, -length * 0.41, 1.15), 0.06), "Mat_VB_NoseBand", parent=root, uv_scale=0.5)
    for sx in (-0.64, 0.64):
        make_mesh(f"VB_Headlight_{sx}", bm_box(0.32, 0.18, 0.14, (sx, -length * 0.515, 1.28), 0.03), "Mat_HeadlightGlow", parent=root, uv_scale=1.5)
    make_mesh("VB_Skirt", bm_box(1.98, length - 0.6, 0.42, (0, 0.1, 0.62), 0.04), "Mat_BogieDark", parent=root, uv_scale=0.5)
    add_bogies(root, length - 1.2)
    return "Train_VandeBharat"


def build_icf_blue():
    clear_scene()
    root = make_empty("Root")
    length = 12.0
    make_mesh("ICF_Body", bm_box(2.14, length, 2.52, (0, 0, 1.88), 0.09), "Mat_ICFBlue", parent=root, uv_scale=0.35)
    make_mesh("ICF_WindowBand", bm_box(2.21, length - 0.12, 0.64, (0, 0, 2.18), 0.02), "Mat_CreamBand", parent=root, uv_scale=0.4)
    for ey in (-length * 0.44, length * 0.44):
        make_mesh(f"ICF_YellowStripe_{ey}", bm_box(2.24, 0.85, 1.25, (0, ey, 1.65), 0.02), "Mat_HazardYellow", parent=root, uv_scale=0.5)
    for side in (-1.125, 1.125):
        for wi in range(6):
            wy = -4.2 + wi * 1.68
            make_mesh(f"ICF_Win_{side}_{wi}", bm_box(0.05, 0.96, 0.48, (side, wy, 2.18), 0.01), "Mat_WindowDark", parent=root, uv_scale=0.9)
            make_mesh(f"ICF_Bar_{side}_{wi}", bm_box(0.07, 0.98, 0.04, (side, wy, 2.18), 0.005), "Mat_SteelBar", parent=root, uv_scale=1.2)
    make_mesh("ICF_Roof", bm_box(1.96, length - 0.15, 0.24, (0, 0, 3.16), 0.08), "Mat_RoofGrey", parent=root, uv_scale=0.42)
    for vi in range(6):
        vy = -4.5 + vi * 1.8
        make_mesh(f"ICF_Vent_{vi}", bm_cyl(0.18, 0.14, 12, 'Z', (0, vy, 3.31)), "Mat_SteelGrey", parent=root, uv_scale=1.2)
    for sx in (-0.65, 0.65):
        make_mesh(f"ICF_Headlight_{sx}", bm_cyl(0.13, 0.14, 12, 'Y', (sx, -length * 0.505, 1.35)), "Mat_HeadlightGlow", parent=root, uv_scale=1.6)
        make_mesh(f"ICF_Buffer_{sx}", bm_cyl(0.12, 0.26, 10, 'Y', (sx, -length * 0.515, 0.85)), "Mat_BogieDark", parent=root, uv_scale=1.2)
    make_mesh("ICF_TopLamp", bm_cyl(0.16, 0.16, 12, 'Y', (0, -length * 0.505, 2.86)), "Mat_HeadlightGlow", parent=root, uv_scale=1.6)
    make_mesh("ICF_Chassis", bm_box(2.04, length - 0.2, 0.28, (0, 0, 0.58), 0.02), "Mat_BogieDark", parent=root, uv_scale=0.5)
    add_bogies(root, length)
    return "Train_ICFBlue"


def build_rajdhani_lhb():
    clear_scene()
    root = make_empty("Root")
    length = 12.2
    make_mesh("LHB_Body", bm_box(2.16, length, 2.52, (0, 0, 1.88), 0.07), "Mat_RajdhaniRed", parent=root, uv_scale=0.35)
    make_mesh("LHB_CreamBand", bm_box(2.22, length - 0.06, 0.72, (0, 0, 2.15), 0.01), "Mat_CreamBand", parent=root, uv_scale=0.4)
    make_mesh("LHB_GoldStripe", bm_box(2.25, length - 0.08, 0.12, (0, 0, 1.56), 0.01), "Mat_GoldStripe", parent=root, uv_scale=0.6)
    for side in (-1.13, 1.13):
        for wi in range(6):
            wy = -4.3 + wi * 1.72
            make_mesh(f"LHB_Win_{side}_{wi}", bm_box(0.05, 1.15, 0.50, (side, wy, 2.15), 0.01), "Mat_WindowDark", parent=root, uv_scale=0.9)
    make_mesh("LHB_Roof", bm_box(2.02, length - 0.1, 0.22, (0, 0, 3.16), 0.06), "Mat_SteelGrey", parent=root, uv_scale=0.42)
    for ay in (-3.2, 3.2):
        make_mesh(f"LHB_RMPU_{ay}", bm_box(1.38, 1.65, 0.24, (0, ay, 3.31), 0.04), "Mat_RoofGrey", parent=root, uv_scale=0.7)
    make_mesh("LHB_Bumper", bm_box(2.16, 0.24, 0.26, (0, -length * 0.505, 0.85), 0.02), "Mat_HazardYellow", parent=root, uv_scale=0.7)
    for sx in (-0.64, 0.64):
        make_mesh(f"LHB_Lamp_{sx}", bm_box(0.24, 0.14, 0.16, (sx, -length * 0.505, 1.38), 0.02), "Mat_HeadlightGlow", parent=root, uv_scale=1.6)
    make_mesh("LHB_Chassis", bm_box(2.04, length - 0.2, 0.28, (0, 0, 0.58), 0.02), "Mat_BogieDark", parent=root, uv_scale=0.5)
    add_bogies(root, length)
    return "Train_RajdhaniLHB"


def build_mumbai_local():
    clear_scene()
    root = make_empty("Root")
    length = 12.0
    make_mesh("EMU_Body", bm_box(2.16, length, 2.52, (0, 0, 1.88), 0.11), "Mat_SteelGrey", parent=root, uv_scale=0.35)
    make_mesh("EMU_Maroon", bm_box(2.22, length - 0.08, 0.42, (0, 0, 1.48), 0.01), "Mat_MaroonBand", parent=root, uv_scale=0.45)
    make_mesh("EMU_YellowBand", bm_box(2.24, length - 0.10, 0.16, (0, 0, 2.58), 0.01), "Mat_HazardYellow", parent=root, uv_scale=0.6)
    make_mesh("EMU_FrontWarn", bm_box(2.14, 0.18, 0.45, (0, -length * 0.505, 0.92), 0.02), "Mat_HazardYellow", parent=root, uv_scale=0.6)
    for sx in (-0.52, 0.52):
        make_mesh(f"EMU_CabWin_{sx}", bm_box(0.68, 0.10, 0.55, (sx, -length * 0.505, 2.15), 0.01), "Mat_WindowDark", parent=root, uv_scale=0.9)
        for g in (-0.18, 0.0, 0.18):
            make_mesh(f"EMU_Grill_{sx}_{g}", bm_box(0.035, 0.14, 0.58, (sx + g, -length * 0.515, 2.15), 0.005), "Mat_SteelBar", parent=root, uv_scale=1.2)
    make_mesh("EMU_Headlight", bm_cyl(0.18, 0.16, 12, 'Y', (0, -length * 0.505, 2.78)), "Mat_HeadlightGlow", parent=root, uv_scale=1.6)
    for side in (-1.125, 1.125):
        for wi in range(5):
            wy = -3.8 + wi * 1.9
            make_mesh(f"EMU_Door_{side}_{wi}", bm_box(0.05, 1.05, 1.42, (side, wy, 1.85), 0.01), "Mat_WindowDark", parent=root, uv_scale=0.8)
    make_mesh("EMU_Roof", bm_box(1.98, length - 0.15, 0.20, (0, 0, 3.15), 0.06), "Mat_RoofGrey", parent=root, uv_scale=0.42)
    panto = make_empty("Pantograph", (0, -2.5, 3.28), root)
    make_mesh("PantoBase", bm_box(1.1, 1.2, 0.10, (0, 0, 0.05), 0.01), "Mat_BogieDark", parent=panto, uv_scale=1.0)
    make_mesh("PantoArm1", bm_box(0.08, 1.25, 0.06, (0, 0.2, 0.38), 0.01), "Mat_RajdhaniRed", rot=(0.55, 0, 0), parent=panto, uv_scale=1.2)
    make_mesh("PantoArm2", bm_box(0.08, 1.25, 0.06, (0, -0.2, 0.72), 0.01), "Mat_RajdhaniRed", rot=(-0.55, 0, 0), parent=panto, uv_scale=1.2)
    make_mesh("PantoShoe", bm_box(1.45, 0.22, 0.05, (0, 0, 1.02), 0.01), "Mat_SteelBar", parent=panto, uv_scale=1.2)
    make_mesh("EMU_Chassis", bm_box(2.04, length - 0.2, 0.28, (0, 0, 0.58), 0.02), "Mat_BogieDark", parent=root, uv_scale=0.5)
    add_bogies(root, length)
    return "Train_MumbaiLocal"


def build_ramp():
    clear_scene()
    root = make_empty("Root")
    bm = bmesh.new()
    w = 1.04
    v0 = bm.verts.new((-w, -3.0, 0.0))
    v1 = bm.verts.new((w, -3.0, 0.0))
    v2 = bm.verts.new((w, 3.0, 3.16))
    v3 = bm.verts.new((-w, 3.0, 3.16))
    v4 = bm.verts.new((-w, 3.0, 0.0))
    v5 = bm.verts.new((w, 3.0, 0.0))
    bm.faces.new((v0, v1, v2, v3))
    bm.faces.new((v3, v2, v5, v4))
    bm.faces.new((v0, v3, v4))
    bm.faces.new((v1, v5, v2))
    bm.faces.new((v0, v4, v5, v1))
    make_mesh("RampDeck", bm, "Mat_BogieDark", parent=root, uv_scale=0.6)
    slope_ang = math.atan2(3.16, 6.0)
    ramp_len = math.hypot(6.0, 3.16)
    for sx in (-1.02, 1.02):
        make_mesh(f"RampRail_{sx}", bm_box(0.12, ramp_len, 0.22, (0, 0, 0), 0.02), "Mat_HazardYellow", loc=(sx, 0.0, 1.66), rot=(slope_ang, 0, 0), parent=root, uv_scale=0.8)
    for i in range(7):
        t = (i + 0.5) / 7.0
        ry = -3.0 + t * 6.0
        rz = t * 3.16 + 0.045
        make_mesh(f"RampCleat_{i}", bm_box(1.85, 0.22, 0.06, (0, 0, 0), 0.01), "Mat_HazardYellow", loc=(0, ry, rz), rot=(slope_ang, 0, 0), parent=root, uv_scale=0.9)
    return "Train_Ramp"


def export_fbx(name):
    out_path = os.path.join(OUT_FBX_DIR, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=False,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="Y",
        axis_up="Z",
        bake_space_transform=False,
        object_types={"EMPTY", "MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
    )
    print("EXPORTED:", out_path)


if __name__ == "__main__":
    for builder in [build_vande_bharat, build_icf_blue, build_rajdhani_lhb, build_mumbai_local, build_ramp]:
        export_fbx(builder())
    print("ALL TRAINS UV-FIXED & NORMALS VERIFIED.")
