import bpy
import bmesh
import math
import os
from mathutils import Vector

OUT_FBX_DIR = r"C:\Users\jangi\OneDrive\Desktop\Sansad surfer\Assets\Models\Characters"
os.makedirs(OUT_FBX_DIR, exist_ok=True)

MAT_COLORS = {
    "Mat_SkinWarm": (0.86, 0.62, 0.44, 1.0),
    "Mat_SkinFair": (0.91, 0.70, 0.54, 1.0),
    "Mat_SkinDeep": (0.72, 0.48, 0.32, 1.0),
    "Mat_SaffronJacket": (1.0, 0.43, 0.10, 1.0),
    "Mat_KurtaCream": (0.96, 0.93, 0.86, 1.0),
    "Mat_WhiteHair": (0.94, 0.94, 0.96, 1.0),
    "Mat_DarkHair": (0.14, 0.13, 0.17, 1.0),
    "Mat_EyeWhite": (0.98, 0.98, 0.98, 1.0),
    "Mat_InkDark": (0.12, 0.13, 0.22, 1.0),
    "Mat_GlassLens": (0.58, 0.82, 0.96, 1.0),
    "Mat_GoldTrim": (0.96, 0.78, 0.20, 1.0),
    "Mat_CobaltBlue": (0.11, 0.34, 0.66, 1.0),
    "Mat_CoralAccent": (0.95, 0.34, 0.24, 1.0),
    "Mat_NavySuit": (0.15, 0.20, 0.35, 1.0),
    "Mat_TealSweater": (0.16, 0.48, 0.46, 1.0),
    "Mat_RedStripe": (0.77, 0.17, 0.19, 1.0),
    "Mat_YellowBright": (0.97, 0.78, 0.08, 1.0),
    "Mat_Khaki": (0.70, 0.60, 0.39, 1.0),
    "Mat_MaroonCap": (0.56, 0.14, 0.19, 1.0),
    "Mat_WoodLathi": (0.48, 0.29, 0.16, 1.0),
    "Mat_Terracotta": (0.76, 0.38, 0.22, 1.0),
    "Mat_CowCream": (0.95, 0.92, 0.86, 1.0),
    "Mat_CowSpot": (0.24, 0.18, 0.16, 1.0),
    "Mat_CowPink": (0.95, 0.65, 0.62, 1.0),
    "Mat_Marigold": (0.98, 0.56, 0.08, 1.0),
}


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)


def get_mat(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = MAT_COLORS.get(name, (0.8, 0.8, 0.8, 1.0))
    bsdf.inputs["Roughness"].default_value = 0.62
    return mat


def make_empty(name, loc=(0, 0, 0), parent=None):
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_size = 0.05
    empty.location = loc
    bpy.context.collection.objects.link(empty)
    if parent:
        empty.parent = parent
    return empty


def finalize_bmesh_uvs_and_normals(bm, uv_scale=1.4):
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


def make_mesh_obj(name, bm, mat_name, loc=(0, 0, 0), rot=(0, 0, 0), parent=None, uv_scale=1.4):
    finalize_bmesh_uvs_and_normals(bm, uv_scale=uv_scale)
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


def bm_ellipsoid(rx, ry, rz, segs=18, rings=12, offset=(0, 0, 0), belly_bulge=0.0, taper_z=0.0):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=1.0)
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        t_factor = 1.0 + taper_z * z
        b_factor = 1.0 + belly_bulge * max(0.0, -z + 0.35) * (1.0 if y < 0 else 0.4)
        v.co.x = x * rx * t_factor * b_factor + offset[0]
        v.co.y = y * ry * b_factor + offset[1]
        v.co.z = z * rz + offset[2]
    return bm


def bm_capsule(r_top, r_bot, length, segs=14, rings=10, offset=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=1.0)
    half_l = length * 0.5
    for v in bm.verts:
        t = (v.co.z + 1.0) * 0.5
        r = r_bot + (r_top - r_bot) * t
        v.co.x = v.co.x * r + offset[0]
        v.co.y = v.co.y * r + offset[1]
        v.co.z = v.co.z * half_l + offset[2] - half_l
    return bm


def bm_box_rounded(sx, sy, sz, offset=(0, 0, 0), bevel_amt=0.015):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
    max_b = min(sx, sy, sz) * 0.35
    b_val = min(bevel_amt, max_b)
    if b_val > 0.002:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b_val, segments=2, affect='EDGES')
    for v in bm.verts:
        v.co.x += offset[0]
        v.co.y += offset[1]
        v.co.z += offset[2]
    return bm


def bm_torus_ring(rx, ry, rz_thick, segs=24, offset=(0, 0, 0)):
    bm = bmesh.new()
    ring_segs = 10
    verts_grid = []
    for i in range(segs):
        a = (i / segs) * math.pi * 2.0
        ca, sa = math.cos(a), math.sin(a)
        loop = []
        for j in range(ring_segs):
            b = (j / ring_segs) * math.pi * 2.0
            cb, sb = math.cos(b), math.sin(b)
            x = (rx + rz_thick * cb) * ca + offset[0]
            y = (ry + rz_thick * cb) * sa + offset[1]
            z = rz_thick * sb + offset[2]
            loop.append(bm.verts.new((x, y, z)))
        verts_grid.append(loop)
    for i in range(segs):
        ni = (i + 1) % segs
        for j in range(ring_segs):
            nj = (j + 1) % ring_segs
            bm.faces.new((verts_grid[i][j], verts_grid[ni][j], verts_grid[ni][nj], verts_grid[i][nj]))
    return bm


def add_facial_features(head_pivot, skin_mat, hair_mat, glasses_type="none", beard_type="none", hat_type="none", extra_color="Mat_GoldTrim"):
    make_mesh_obj("Nose", bm_ellipsoid(0.050, 0.062, 0.046, 12, 8, offset=(0, -0.222, 0.098)), skin_mat, parent=head_pivot)
    for side, sgn in [("L", 1), ("R", -1)]:
        make_mesh_obj(f"Ear_{side}", bm_ellipsoid(0.036, 0.034, 0.056, 10, 8, offset=(sgn * 0.205, 0.0, 0.11)), skin_mat, parent=head_pivot)

    for side, sgn in [("L", 1), ("R", -1)]:
        make_mesh_obj(f"Eye_{side}", bm_ellipsoid(0.042, 0.026, 0.048, 12, 8, offset=(sgn * 0.072, -0.192, 0.148)), "Mat_EyeWhite", parent=head_pivot)
        make_mesh_obj(f"Pupil_{side}", bm_ellipsoid(0.022, 0.018, 0.026, 10, 8, offset=(sgn * 0.070, -0.214, 0.146)), "Mat_InkDark", parent=head_pivot)
        make_mesh_obj(f"Brow_{side}", bm_box_rounded(0.078, 0.025, 0.024, offset=(sgn * 0.075, -0.202, 0.206), bevel_amt=0.008), hair_mat, rot=(0, sgn * 0.14, 0), parent=head_pivot)

    make_mesh_obj("Mouth", bm_box_rounded(0.078, 0.02, 0.018, offset=(0, -0.205, 0.034), bevel_amt=0.006), "Mat_InkDark", parent=head_pivot)

    if glasses_type in ("rimless", "round"):
        frame_mat = "Mat_GoldTrim" if glasses_type == "rimless" else "Mat_InkDark"
        for side, sgn in [("L", 1), ("R", -1)]:
            make_mesh_obj(f"GlassFrame_{side}", bm_box_rounded(0.090, 0.016, 0.070, offset=(sgn * 0.074, -0.228, 0.146), bevel_amt=0.010), frame_mat, parent=head_pivot)
            make_mesh_obj(f"GlassLens_{side}", bm_box_rounded(0.074, 0.020, 0.054, offset=(sgn * 0.074, -0.236, 0.146), bevel_amt=0.007), "Mat_GlassLens", parent=head_pivot)
        make_mesh_obj("GlassBridge", bm_box_rounded(0.048, 0.014, 0.014, offset=(0, -0.232, 0.156), bevel_amt=0.004), frame_mat, parent=head_pivot)

    if beard_type == "full_white":
        make_mesh_obj("Beard", bm_ellipsoid(0.188, 0.172, 0.145, 16, 10, offset=(0, -0.062, 0.018), taper_z=-0.18), hair_mat, parent=head_pivot)
        make_mesh_obj("Mustache", bm_box_rounded(0.145, 0.045, 0.034, offset=(0, -0.214, 0.064), bevel_amt=0.011), hair_mat, parent=head_pivot)
    elif beard_type == "handlebar":
        for side, sgn in [("L", 1), ("R", -1)]:
            make_mesh_obj(f"Handlebar_{side}", bm_ellipsoid(0.075, 0.028, 0.028, 12, 8, offset=(sgn * 0.055, -0.220, 0.062)), hair_mat, rot=(0, -sgn * 0.28, sgn * 0.2), parent=head_pivot)
    elif beard_type == "neat_stache":
        make_mesh_obj("Mustache", bm_box_rounded(0.108, 0.032, 0.026, offset=(0, -0.212, 0.062), bevel_amt=0.008), hair_mat, parent=head_pivot)

    if hat_type == "crest_white":
        make_mesh_obj("HairCrest", bm_ellipsoid(0.208, 0.214, 0.118, 18, 10, offset=(0, 0.025, 0.262)), hair_mat, parent=head_pivot)
    elif hat_type == "tuft_dark":
        make_mesh_obj("HairCap", bm_ellipsoid(0.208, 0.214, 0.115, 18, 10, offset=(0, 0.02, 0.252)), hair_mat, parent=head_pivot)
        make_mesh_obj("HairTuft", bm_ellipsoid(0.082, 0.105, 0.075, 12, 8, offset=(0.03, -0.10, 0.34)), hair_mat, rot=(-0.3, 0.2, 0), parent=head_pivot)
    elif hat_type == "fringe_seth":
        make_mesh_obj("HairFringe", bm_ellipsoid(0.212, 0.194, 0.065, 18, 8, offset=(0, 0.055, 0.185)), hair_mat, parent=head_pivot)
    elif hat_type == "headband":
        make_mesh_obj("HairBase", bm_ellipsoid(0.204, 0.212, 0.105, 18, 10, offset=(0, 0.02, 0.252)), hair_mat, parent=head_pivot)
        make_mesh_obj("Headband", bm_torus_ring(0.202, 0.208, 0.032, 24, offset=(0, 0.008, 0.228)), extra_color, parent=head_pivot)
    elif hat_type == "rpf_cap":
        make_mesh_obj("CapCrown", bm_ellipsoid(0.224, 0.234, 0.098, 18, 10, offset=(0, 0.015, 0.270)), "Mat_MaroonCap", parent=head_pivot)
        make_mesh_obj("CapVisor", bm_box_rounded(0.24, 0.14, 0.024, offset=(0, -0.218, 0.218), bevel_amt=0.008), "Mat_InkDark", rot=(0.15, 0, 0), parent=head_pivot)
        make_mesh_obj("CapBadge", bm_box_rounded(0.05, 0.024, 0.05, offset=(0, -0.228, 0.268), bevel_amt=0.005), "Mat_GoldTrim", parent=head_pivot)


def build_humanoid_character(cfg):
    clear_scene()
    root = make_empty("Root", (0, 0, 0))
    pelvis = make_empty("Pelvis", (0, 0, 0.42), root)
    torso = make_empty("Torso", (0, 0, 0.04), pelvis)

    rx = cfg.get("torso_rx", 0.30)
    ry = cfg.get("torso_ry", 0.28)
    rz = cfg.get("torso_rz", 0.32)
    bulge = cfg.get("belly_bulge", 0.22)

    if cfg.get("vest_mat"):
        make_mesh_obj("VestMesh", bm_ellipsoid(rx * 1.03, ry * 1.03, rz, 20, 14, offset=(0, 0, 0.24), belly_bulge=bulge, taper_z=-0.16), cfg["vest_mat"], parent=torso)
        # Clear front offset so kurta placket never z-fights against vest
        make_mesh_obj("ShirtFrontPanel", bm_ellipsoid(rx * 0.40, ry * 0.88, rz * 0.86, 14, 10, offset=(0, -ry * 0.30, 0.24), belly_bulge=bulge * 0.90, taper_z=-0.14), cfg["shirt_mat"], parent=torso)
        make_mesh_obj("Collar", bm_torus_ring(0.140, 0.140, 0.036, 20, offset=(0, -0.01, 0.545)), cfg["vest_mat"], parent=torso)
    else:
        make_mesh_obj("TorsoMesh", bm_ellipsoid(rx, ry, rz, 20, 14, offset=(0, 0, 0.24), belly_bulge=bulge, taper_z=-0.16), cfg["shirt_mat"], parent=torso)

    make_empty("Belly", (0, -0.10, 0.18), torso)
    if cfg.get("belt_mat"):
        belt_rx = rx * 1.02
        belt_ry = ry * (1.03 + bulge * 0.42)
        make_mesh_obj("Belt", bm_torus_ring(belt_rx, belt_ry, 0.038, 24, offset=(0, -0.025, 0.17)), cfg["belt_mat"], parent=torso)
        make_mesh_obj("BeltBuckle", bm_box_rounded(0.11, 0.048, 0.085, offset=(0, -belt_ry - 0.032, 0.17), bevel_amt=0.01), "Mat_GoldTrim", parent=torso)

    head = make_empty("Head", (0, -0.01, 0.56), torso)
    make_mesh_obj("HeadMesh", bm_ellipsoid(0.195, 0.202, 0.215, 20, 14, offset=(0, 0, 0.14), belly_bulge=0.08), cfg["skin_mat"], parent=head)
    add_facial_features(
        head, cfg["skin_mat"], cfg["hair_mat"],
        glasses_type=cfg.get("glasses", "none"), beard_type=cfg.get("beard", "none"),
        hat_type=cfg.get("hat", "none"), extra_color=cfg.get("extra_mat", "Mat_GoldTrim"),
    )

    # Widen shoulder clearance cleanly and make Shoulder sphere seat nicely with chest & arm sleeve
    sh_x = rx * 0.98
    for side, sgn in [("L", 1), ("R", -1)]:
        arm_piv = make_empty(f"Arm_{side}", (sgn * sh_x, 0.0, 0.43), torso)
        make_mesh_obj(f"Shoulder_{side}", bm_ellipsoid(0.095, 0.095, 0.095, 12, 8, offset=(-sgn * 0.015, 0, 0)), cfg.get("sleeve_mat", cfg["shirt_mat"]), parent=arm_piv)
        make_mesh_obj(f"Sleeve_{side}", bm_capsule(0.088, 0.068, 0.34, 14, 10, offset=(sgn * 0.04, 0, 0)), cfg.get("sleeve_mat", cfg["shirt_mat"]), rot=(0, -sgn * 0.20, 0), parent=arm_piv)
        make_mesh_obj(f"Hand_{side}", bm_ellipsoid(0.064, 0.064, 0.068, 12, 8, offset=(sgn * 0.098, -0.02, -0.34)), cfg["skin_mat"], parent=arm_piv)

    hip_x = rx * 0.44
    for side, sgn in [("L", 1), ("R", -1)]:
        leg_piv = make_empty(f"Leg_{side}", (sgn * hip_x, 0.0, 0.04), pelvis)
        make_mesh_obj(f"Pant_{side}", bm_capsule(0.105, 0.076, 0.38, 14, 10, offset=(0, 0, 0)), cfg["pant_mat"], parent=leg_piv)
        make_mesh_obj(f"Shoe_{side}", bm_ellipsoid(0.082, 0.135, 0.056, 14, 10, offset=(0, -0.042, -0.39)), cfg["shoe_mat"], parent=leg_piv)
        make_mesh_obj(f"ShoeSole_{side}", bm_box_rounded(0.135, 0.235, 0.032, offset=(0, -0.042, -0.446), bevel_amt=0.012), "Mat_KurtaCream", parent=leg_piv)

    prop = cfg.get("prop")
    if prop == "backpack":
        bp = make_empty("Backpack", (0, 0.26, 0.24), torso)
        make_mesh_obj("BackpackMesh", bm_box_rounded(0.35, 0.18, 0.36, offset=(0, 0.04, 0), bevel_amt=0.045), "Mat_CobaltBlue", parent=bp)
        make_mesh_obj("Bedroll", bm_ellipsoid(0.185, 0.065, 0.065, 14, 8, offset=(0, 0.05, 0.21)), "Mat_SaffronJacket", parent=bp)
    elif prop == "briefcase":
        arm_r = bpy.data.objects.get("Arm_R")
        case_piv = make_empty("Briefcase", (-0.11, -0.03, -0.40), arm_r)
        make_mesh_obj("BriefcaseMesh", bm_box_rounded(0.09, 0.25, 0.19, offset=(0, 0, -0.08), bevel_amt=0.018), "Mat_GoldTrim", parent=case_piv)
    elif prop == "muffler":
        make_mesh_obj("MufflerCollar", bm_torus_ring(0.168, 0.168, 0.052, 22, offset=(0, -0.01, 0.535)), "Mat_RedStripe", parent=torso)
        prev_piv = torso
        for i in range(3):
            px = 0.11 if i == 0 else 0.0
            py = (ry * 0.90) if i == 0 else 0.045
            pz = 0.49 if i == 0 else -0.14
            seg_piv = make_empty(f"Muffler_{i}", (px, py, pz), prev_piv)
            m_mat = "Mat_YellowBright" if i % 2 == 1 else "Mat_RedStripe"
            make_mesh_obj(f"MufflerSeg_{i}", bm_box_rounded(0.13, 0.048, 0.16, offset=(0, 0.025, -0.07), bevel_amt=0.014), m_mat, rot=(-0.18 if i == 0 else -0.06, 0, 0), parent=seg_piv)
            prev_piv = seg_piv
    elif prop == "chaitray":
        arm_r = bpy.data.objects.get("Arm_R")
        tray_piv = make_empty("ChaiTray", (-0.10, -0.18, -0.30), arm_r)
        make_mesh_obj("TrayBase", bm_ellipsoid(0.21, 0.21, 0.022, 18, 6, offset=(0, 0, 0)), "Mat_GoldTrim", parent=tray_piv)
        for k, (kx, ky) in enumerate([(-0.07, -0.04), (0.07, -0.04), (0.0, 0.07)]):
            make_mesh_obj(f"Kulhad_{k}", bm_capsule(0.042, 0.028, 0.075, 12, 6, offset=(kx, ky, 0.09)), "Mat_Terracotta", parent=tray_piv)
    elif prop == "lathi":
        arm_r = bpy.data.objects.get("Arm_R")
        lathi_piv = make_empty("Lathi", (-0.10, -0.02, -0.34), arm_r)
        make_mesh_obj("LathiMesh", bm_capsule(0.024, 0.022, 0.72, 10, 8, offset=(0, 0.0, 0.0)), "Mat_WoodLathi", rot=(1.35, 0, 0), parent=lathi_piv)
        make_mesh_obj("Whistle", bm_box_rounded(0.045, 0.065, 0.045, offset=(0, -ry * 0.88, 0.41), bevel_amt=0.01), "Mat_GoldTrim", parent=torso)

    return cfg["filename"]


def build_gaiyya_cow():
    clear_scene()
    root = make_empty("Root", (0, 0, 0))
    body = make_empty("Body", (0, 0, 0.67), root)
    make_mesh_obj("CowBody", bm_ellipsoid(0.38, 0.56, 0.36, 20, 14, offset=(0, 0, 0), belly_bulge=0.12), "Mat_CowCream", parent=body)

    for idx, pos in enumerate([(0.245, -0.08, 0.145), (-0.255, 0.16, 0.105), (0.08, 0.285, 0.235)]):
        make_mesh_obj(f"Spot_{idx}", bm_ellipsoid(0.14, 0.17, 0.12, 12, 8, offset=pos), "Mat_CowSpot", parent=body)

    head = make_empty("Head", (0, -0.52, 0.22), body)
    make_mesh_obj("CowHead", bm_ellipsoid(0.20, 0.22, 0.19, 16, 12, offset=(0, -0.08, 0)), "Mat_CowCream", parent=head)
    make_mesh_obj("CowSnout", bm_box_rounded(0.24, 0.15, 0.14, offset=(0, -0.255, -0.06), bevel_amt=0.045), "Mat_CowPink", parent=head)
    for side, sgn in [("L", 1), ("R", -1)]:
        make_mesh_obj(f"CowEye_{side}", bm_ellipsoid(0.036, 0.025, 0.04, 10, 8, offset=(sgn * 0.14, -0.215, 0.05)), "Mat_InkDark", parent=head)
        make_mesh_obj(f"CowHorn_{side}", bm_capsule(0.014, 0.034, 0.16, 10, 6, offset=(sgn * 0.12, -0.03, 0.26)), "Mat_GoldTrim", rot=(0.25, sgn * 0.42, 0), parent=head)
        make_mesh_obj(f"CowEar_{side}", bm_ellipsoid(0.09, 0.04, 0.045, 10, 8, offset=(sgn * 0.22, 0.0, 0.06)), "Mat_CowSpot", rot=(0, sgn * 0.25, 0), parent=head)

    for i in range(10):
        ang = (i / 10.0) * math.pi * 2.0
        gx = math.sin(ang) * 0.245
        gz = math.cos(ang) * 0.225 + 0.06
        gy = -0.445 + math.cos(ang) * 0.04
        make_mesh_obj(f"Garland_{i}", bm_ellipsoid(0.055, 0.055, 0.055, 10, 8, offset=(gx, gy, gz)), "Mat_Marigold" if i % 2 == 0 else "Mat_RedStripe", parent=body)

    for idx, (lx, ly) in enumerate([(-0.20, -0.30), (0.20, -0.30), (-0.20, 0.30), (0.20, 0.30)]):
        leg = make_empty(f"CowLeg_{idx}", (lx, ly, -0.22), body)
        make_mesh_obj(f"LegMesh_{idx}", bm_capsule(0.078, 0.058, 0.42, 10, 8, offset=(0, 0, 0)), "Mat_CowCream", parent=leg)
        make_mesh_obj(f"Hoof_{idx}", bm_ellipsoid(0.062, 0.068, 0.042, 10, 8, offset=(0, -0.01, -0.41)), "Mat_InkDark", parent=leg)

    tail = make_empty("Tail", (0, 0.54, 0.12), body)
    make_mesh_obj("CowTail", bm_capsule(0.024, 0.016, 0.42, 8, 6, offset=(0, 0.04, 0)), "Mat_CowSpot", rot=(-0.25, 0, 0), parent=tail)
    return "Char_GaiyyaCow"


def flip_character_to_plus_y_forward():
    for ob in bpy.data.objects:
        if ob.name == "Root":
            continue
        ob.location.x = -ob.location.x
        ob.location.y = -ob.location.y
        ob.rotation_euler.x = -ob.rotation_euler.x
        ob.rotation_euler.y = -ob.rotation_euler.y
        if ob.type == "MESH" and ob.data is not None:
            for v in ob.data.vertices:
                v.co.x = -v.co.x
                v.co.y = -v.co.y
            ob.data.update()


def export_fbx(name):
    flip_character_to_plus_y_forward()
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
    print(f"EXPORTED: {out_path}")


CHARACTERS = [
    {"filename": "Char_MitraRunner", "skin_mat": "Mat_SkinWarm", "hair_mat": "Mat_WhiteHair", "shirt_mat": "Mat_KurtaCream", "vest_mat": "Mat_SaffronJacket", "sleeve_mat": "Mat_KurtaCream", "pant_mat": "Mat_KurtaCream", "shoe_mat": "Mat_GoldTrim", "glasses": "rimless", "beard": "full_white", "hat": "crest_white", "torso_rx": 0.32, "torso_ry": 0.29, "belly_bulge": 0.26},
    {"filename": "Char_PadyatraPal", "skin_mat": "Mat_SkinFair", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_KurtaCream", "pant_mat": "Mat_NavySuit", "shoe_mat": "Mat_CoralAccent", "glasses": "none", "beard": "none", "hat": "tuft_dark", "prop": "backpack", "torso_rx": 0.28, "torso_ry": 0.26, "belly_bulge": 0.16},
    {"filename": "Char_MegaSeth", "skin_mat": "Mat_SkinWarm", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_GoldTrim", "vest_mat": "Mat_NavySuit", "sleeve_mat": "Mat_NavySuit", "pant_mat": "Mat_NavySuit", "shoe_mat": "Mat_InkDark", "glasses": "round", "beard": "neat_stache", "hat": "fringe_seth", "prop": "briefcase", "torso_rx": 0.36, "torso_ry": 0.34, "belly_bulge": 0.34},
    {"filename": "Char_MufflerUncle", "skin_mat": "Mat_SkinFair", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_TealSweater", "pant_mat": "Mat_Khaki", "shoe_mat": "Mat_WoodLathi", "glasses": "round", "beard": "neat_stache", "hat": "tuft_dark", "prop": "muffler", "torso_rx": 0.31, "torso_ry": 0.29, "belly_bulge": 0.22},
    {"filename": "Char_ChaiBhaiya", "skin_mat": "Mat_SkinDeep", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_NavySuit", "vest_mat": "Mat_YellowBright", "sleeve_mat": "Mat_NavySuit", "pant_mat": "Mat_CobaltBlue", "shoe_mat": "Mat_CoralAccent", "glasses": "none", "beard": "handlebar", "hat": "headband", "extra_mat": "Mat_SaffronJacket", "prop": "chaitray", "torso_rx": 0.27, "torso_ry": 0.25, "belly_bulge": 0.14},
    {"filename": "Char_GuardWhistle", "skin_mat": "Mat_SkinWarm", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_Khaki", "belt_mat": "Mat_WoodLathi", "pant_mat": "Mat_Khaki", "shoe_mat": "Mat_InkDark", "glasses": "none", "beard": "handlebar", "hat": "rpf_cap", "prop": "lathi", "torso_rx": 0.34, "torso_ry": 0.32, "belly_bulge": 0.30},
]

if __name__ == "__main__":
    for cfg in CHARACTERS:
        export_fbx(build_humanoid_character(cfg))
    export_fbx(build_gaiyya_cow())
    print("ALL CHARACTERS UV-UNWRAPPED & EXPORTED.")
