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
    "Mat_SaffronJacket": (0.92, 0.42, 0.14, 1.0),
    "Mat_KurtaCream": (0.95, 0.91, 0.84, 1.0),
    "Mat_WhiteHair": (0.93, 0.93, 0.95, 1.0),
    "Mat_DarkHair": (0.14, 0.13, 0.17, 1.0),
    "Mat_EyeWhite": (0.96, 0.96, 0.96, 1.0),
    "Mat_InkDark": (0.12, 0.13, 0.22, 1.0),
    "Mat_GlassLens": (0.58, 0.82, 0.96, 1.0),
    "Mat_GoldTrim": (0.88, 0.70, 0.22, 1.0),
    "Mat_CobaltBlue": (0.16, 0.36, 0.62, 1.0),
    "Mat_CoralAccent": (0.86, 0.36, 0.26, 1.0),
    "Mat_NavySuit": (0.17, 0.22, 0.36, 1.0),
    "Mat_TealSweater": (0.18, 0.46, 0.44, 1.0),
    "Mat_RedStripe": (0.74, 0.20, 0.20, 1.0),
    "Mat_YellowBright": (0.84, 0.62, 0.22, 1.0),
    "Mat_Khaki": (0.64, 0.54, 0.36, 1.0),
    "Mat_MaroonCap": (0.54, 0.15, 0.20, 1.0),
    "Mat_WoodLathi": (0.44, 0.27, 0.15, 1.0),
    "Mat_Terracotta": (0.74, 0.38, 0.22, 1.0),
    "Mat_SteelGrey": (0.74, 0.77, 0.80, 1.0),
    "Mat_White": (0.96, 0.96, 0.95, 1.0),
    "Mat_CowCream": (0.94, 0.90, 0.84, 1.0),
    "Mat_CowSpot": (0.24, 0.18, 0.16, 1.0),
    "Mat_CowPink": (0.92, 0.65, 0.62, 1.0),
    "Mat_Marigold": (0.96, 0.56, 0.10, 1.0),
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
    bsdf.inputs["Roughness"].default_value = 0.68
    return mat


def make_empty(name, loc=(0, 0, 0), parent=None):
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_size = 0.05
    empty.location = loc
    bpy.context.collection.objects.link(empty)
    if parent:
        empty.parent = parent
    return empty


def finalize_bmesh_uvs_and_normals(bm, uv_scale=2.8):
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


def make_mesh_obj(name, bm, mat_name, loc=(0, 0, 0), rot=(0, 0, 0), parent=None, uv_scale=2.8):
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


def bm_loft(rings, segs=22, cap_bot=True, cap_top=True):
    """Build a watertight contoured loft from a sequence of (z, rx, ry, x_off, y_off, fold_amp, fold_freq)."""
    bm = bmesh.new()
    grid = []
    for ring in rings:
        z, rx, ry = ring[0], ring[1], ring[2]
        xo = ring[3] if len(ring) > 3 else 0.0
        yo = ring[4] if len(ring) > 4 else 0.0
        f_amp = ring[5] if len(ring) > 5 else 0.0
        f_freq = ring[6] if len(ring) > 6 else 6
        loop = []
        for i in range(segs):
            a = (i / segs) * math.pi * 2.0
            ca, sa = math.cos(a), math.sin(a)
            fold = 1.0 + f_amp * math.sin(a * f_freq)
            # Slightly fuller front belly (-y) than flat back (+y)
            belly_bias = 1.0 + (0.06 if sa < 0 else -0.04)
            px = xo + ca * rx * fold
            py = yo + sa * ry * fold * belly_bias
            loop.append(bm.verts.new((px, py, z)))
        grid.append(loop)

    for r in range(len(grid) - 1):
        l0, l1 = grid[r], grid[r + 1]
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((l0[i], l0[ni], l1[ni], l1[i]))

    if cap_bot:
        bz = rings[0][0] - 0.008
        bxo = rings[0][3] if len(rings[0]) > 3 else 0.0
        byo = rings[0][4] if len(rings[0]) > 4 else 0.0
        bc = bm.verts.new((bxo, byo, bz))
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((bc, grid[0][ni], grid[0][i]))
    if cap_top:
        tz = rings[-1][0] + 0.008
        txo = rings[-1][3] if len(rings[-1]) > 3 else 0.0
        tyo = rings[-1][4] if len(rings[-1]) > 4 else 0.0
        tc = bm.verts.new((txo, tyo, tz))
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((tc, grid[-1][i], grid[-1][ni]))
    return bm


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


def bm_cyl(r1, r2, depth, segs=16, offset=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    for v in bm.verts:
        v.co.x += offset[0]
        v.co.y += offset[1]
        v.co.z += offset[2]
    return bm


def bm_sculpted_hand(sgn):
    """Build palm + tapered wrist insert + articulated thumb + closed finger block so hand joins wrist cleanly."""
    bm = bmesh.new()
    # Palm & finger block seated neatly upward into wrist cuff
    rings = [
        (0.032, 0.044, 0.038, 0.0, 0.0, 0.0, 4),   # overlaps cleanly inside sleeve cuff
        (0.005, 0.052, 0.044, 0.0, -0.005, 0.0, 4),
        (-0.032, 0.054, 0.036, 0.0, -0.012, 0.02, 4),
        (-0.068, 0.046, 0.028, 0.0, -0.018, 0.03, 4),
    ]
    lo = bm_loft(rings, segs=16)
    for f in lo.faces:
        verts = [bm.verts.new(v.co) for v in f.verts]
        bm.faces.new(verts)
    lo.free()

    # Thumb tucked slightly inward-forward
    th = bm_ellipsoid(0.020, 0.026, 0.034, 10, 8, offset=(-sgn * 0.044, -0.028, -0.016))
    for f in th.faces:
        verts = [bm.verts.new(v.co) for v in f.verts]
        bm.faces.new(verts)
    th.free()
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0005)
    return bm


def bm_sculpted_shoe(sgn):
    """Build sculpted Indian jutti / sneaker upper with heel collar hugging ankle."""
    rings = [
        (0.055, 0.072, 0.088, 0.0, 0.005, 0.0, 4),   # ankle collar tucked into trouser cuff
        (0.015, 0.078, 0.115, 0.0, -0.020, 0.0, 4),
        (-0.020, 0.084, 0.145, 0.0, -0.045, 0.02, 4),
        (-0.042, 0.080, 0.142, 0.0, -0.048, 0.0, 4),
    ]
    return bm_loft(rings, segs=18)


def bm_sculpted_sole(sgn):
    """Build matching contoured rubber sole under shoe without protruding box corners."""
    rings = [
        (-0.040, 0.083, 0.146, 0.0, -0.048, 0.0, 4),
        (-0.058, 0.081, 0.143, 0.0, -0.048, 0.0, 4),
    ]
    return bm_loft(rings, segs=18)


def add_facial_features(head_pivot, skin_mat, hair_mat, glasses_type="none", beard_type="none", hat_type="none", extra_color="Mat_GoldTrim"):
    # Sculpted nose bridge + tip smoothly seated in face
    make_mesh_obj("Nose", bm_ellipsoid(0.042, 0.055, 0.044, 14, 10, offset=(0, -0.195, 0.108)), skin_mat, rot=(-0.15, 0, 0), parent=head_pivot, uv_scale=2.4)
    # Sculpted warm cheeks for caricatured charm
    for side, sgn in [("L", 1), ("R", -1)]:
        make_mesh_obj(f"Cheek_{side}", bm_ellipsoid(0.058, 0.045, 0.044, 12, 8, offset=(sgn * 0.102, -0.150, 0.078)), skin_mat, parent=head_pivot, uv_scale=2.4)
        make_mesh_obj(f"Ear_{side}", bm_ellipsoid(0.032, 0.038, 0.054, 10, 8, offset=(sgn * 0.194, 0.008, 0.112)), skin_mat, parent=head_pivot, uv_scale=2.4)

    # Recessed eye whites + high warm brow lids + dark irises + tiny catchlights (NO googly protruding spheres)
    for side, sgn in [("L", 1), ("R", -1)]:
        make_mesh_obj(f"Eye_{side}", bm_ellipsoid(0.033, 0.018, 0.034, 12, 8, offset=(sgn * 0.068, -0.178, 0.145)), "Mat_EyeWhite", rot=(0, sgn * 0.16, 0), parent=head_pivot)
        make_mesh_obj(f"Iris_{side}", bm_ellipsoid(0.020, 0.014, 0.022, 12, 8, offset=(sgn * 0.068, -0.190, 0.143)), "Mat_InkDark", parent=head_pivot)
        make_mesh_obj(f"Glint_{side}", bm_ellipsoid(0.007, 0.006, 0.007, 8, 6, offset=(sgn * 0.068 - 0.007, -0.200, 0.149)), "Mat_White", parent=head_pivot)
        make_mesh_obj(f"Lid_{side}", bm_ellipsoid(0.036, 0.022, 0.014, 12, 8, offset=(sgn * 0.068, -0.180, 0.174)), skin_mat, parent=head_pivot)
        make_mesh_obj(f"Brow_{side}", bm_box_rounded(0.076, 0.026, 0.020, offset=(sgn * 0.073, -0.186, 0.198), bevel_amt=0.008), hair_mat, rot=(0, sgn * 0.15, 0), parent=head_pivot)

    # Warm curved smile recessed gently under mustache
    make_mesh_obj("Mouth", bm_ellipsoid(0.056, 0.022, 0.018, 12, 8, offset=(0, -0.186, 0.042)), "Mat_InkDark", parent=head_pivot)

    if glasses_type in ("rimless", "round"):
        frame_mat = "Mat_GoldTrim" if glasses_type == "rimless" else "Mat_InkDark"
        for side, sgn in [("L", 1), ("R", -1)]:
            make_mesh_obj(f"GlassFrame_{side}", bm_box_rounded(0.084, 0.016, 0.064, offset=(sgn * 0.072, -0.214, 0.146), bevel_amt=0.010), frame_mat, parent=head_pivot)
            make_mesh_obj(f"GlassLens_{side}", bm_box_rounded(0.068, 0.018, 0.048, offset=(sgn * 0.072, -0.220, 0.146), bevel_amt=0.007), "Mat_GlassLens", parent=head_pivot)
        make_mesh_obj("GlassBridge", bm_box_rounded(0.046, 0.014, 0.014, offset=(0, -0.218, 0.154), bevel_amt=0.004), frame_mat, parent=head_pivot)

    if beard_type == "full_white":
        make_mesh_obj("Beard", bm_ellipsoid(0.182, 0.165, 0.142, 18, 12, offset=(0, -0.058, 0.026), taper_z=-0.20), hair_mat, parent=head_pivot, uv_scale=2.6)
        make_mesh_obj("Mustache", bm_ellipsoid(0.095, 0.036, 0.028, 14, 8, offset=(0, -0.194, 0.068)), hair_mat, parent=head_pivot)
    elif beard_type == "handlebar":
        for side, sgn in [("L", 1), ("R", -1)]:
            make_mesh_obj(f"Handlebar_{side}", bm_ellipsoid(0.070, 0.028, 0.024, 14, 8, offset=(sgn * 0.048, -0.200, 0.072)), hair_mat, rot=(0, -sgn * 0.24, sgn * 0.18), parent=head_pivot)
    elif beard_type == "neat_stache":
        make_mesh_obj("Mustache", bm_ellipsoid(0.074, 0.030, 0.022, 14, 8, offset=(0, -0.198, 0.068)), hair_mat, parent=head_pivot)

    if hat_type == "crest_white":
        make_mesh_obj("HairCrest", bm_ellipsoid(0.204, 0.208, 0.115, 20, 12, offset=(0, 0.022, 0.258)), hair_mat, parent=head_pivot, uv_scale=2.6)
    elif hat_type == "tuft_dark":
        make_mesh_obj("HairCap", bm_ellipsoid(0.202, 0.208, 0.112, 20, 12, offset=(0, 0.018, 0.248)), hair_mat, parent=head_pivot, uv_scale=2.6)
        make_mesh_obj("HairTuft", bm_ellipsoid(0.076, 0.098, 0.068, 14, 10, offset=(0.026, -0.092, 0.332)), hair_mat, rot=(-0.28, 0.18, 0), parent=head_pivot)
    elif hat_type == "fringe_seth":
        make_mesh_obj("HairFringe", bm_ellipsoid(0.206, 0.188, 0.062, 18, 10, offset=(0, 0.050, 0.182)), hair_mat, parent=head_pivot, uv_scale=2.6)
    elif hat_type == "headband":
        make_mesh_obj("HairBase", bm_ellipsoid(0.202, 0.208, 0.106, 20, 12, offset=(0, 0.018, 0.248)), hair_mat, parent=head_pivot, uv_scale=2.6)
        make_mesh_obj("Headband", bm_torus_ring(0.198, 0.204, 0.032, 26, offset=(0, 0.008, 0.222)), extra_color, parent=head_pivot, uv_scale=3.0)
        make_mesh_obj("BandKnot", bm_ellipsoid(0.044, 0.040, 0.036, 10, 8, offset=(-0.10, 0.208, 0.214)), extra_color, parent=head_pivot, uv_scale=3.0)
    elif hat_type == "rpf_cap":
        make_mesh_obj("CapCrown", bm_ellipsoid(0.218, 0.226, 0.095, 20, 12, offset=(0, 0.014, 0.264)), "Mat_MaroonCap", parent=head_pivot, uv_scale=2.6)
        make_mesh_obj("CapBand", bm_torus_ring(0.202, 0.208, 0.022, 24, offset=(0, 0.008, 0.222)), "Mat_InkDark", parent=head_pivot)
        make_mesh_obj("CapVisor", bm_box_rounded(0.22, 0.13, 0.022, offset=(0, -0.208, 0.216), bevel_amt=0.008), "Mat_InkDark", rot=(0.14, 0, 0), parent=head_pivot)
        make_mesh_obj("CapBadge", bm_box_rounded(0.048, 0.022, 0.048, offset=(0, -0.220, 0.264), bevel_amt=0.005), "Mat_GoldTrim", parent=head_pivot)


def build_humanoid_character(cfg):
    clear_scene()
    root = make_empty("Root", (0, 0, 0))
    pelvis = make_empty("Pelvis", (0, 0, 0.42), root)
    torso = make_empty("Torso", (0, 0, 0.04), pelvis)

    rx = cfg.get("torso_rx", 0.30)
    ry = cfg.get("torso_ry", 0.28)
    bulge = cfg.get("belly_bulge", 0.22)
    b = 1.0 + bulge * 0.42

    # Continuous contoured kurta/torso rising cleanly from rounded hip hem (-0.08) up into shoulder yoke (0.50)
    torso_rings = [
        (-0.10, rx * 1.04, ry * 1.02, 0.0, -0.01, 0.018, 8),               # Soft flared kurta hem covering pelvis/hips seamlessly
        (0.02, rx * 1.06 * b, ry * 1.06 * b, 0.0, -0.025, 0.012, 6),       # Waist gather + slight cloth drape
        (0.16, rx * 1.08 * b, ry * 1.10 * b, 0.0, -0.032, 0.010, 6),       # Caricature chubby belly peak
        (0.32, rx * 0.99, ry * 0.98, 0.0, -0.016, 0.008, 6),               # Ribcage
        (0.45, rx * 0.96, ry * 0.90, 0.0, -0.008, 0.0, 6),                 # Broad shoulder socket bridge
        (0.53, rx * 0.52, ry * 0.54, 0.0, -0.004, 0.0, 6),                 # Shoulder slope into collar base
    ]
    shirt_mat = cfg["shirt_mat"]
    vest_mat = cfg.get("vest_mat")
    apron_style = cfg.get("apron_style", False)

    make_mesh_obj("TorsoMesh", bm_loft(torso_rings, segs=24), shirt_mat, parent=torso, uv_scale=3.0)

    if vest_mat:
        pad = 0.020
        if apron_style:
            # Chai Bhaiya tailored tea-vendor apron/waistcoat over kurta with generous +2cm layer clearance (zero z-fight!)
            vest_rings = [
                (-0.04, rx * 1.04 + pad, ry * 1.02 + pad, 0.0, -0.015, 0.010, 8),
                (0.05, rx * 1.06 * b + pad, ry * 1.06 * b + pad, 0.0, -0.025, 0.008, 6),
                (0.16, rx * 1.08 * b + pad, ry * 1.10 * b + pad, 0.0, -0.032, 0.008, 6),
                (0.32, rx * 0.99 + pad, ry * 0.98 + pad, 0.0, -0.016, 0.006, 6),
                (0.44, rx * 0.94 + pad, ry * 0.89 + pad, 0.0, -0.008, 0.0, 6),
                (0.49, rx * 0.72 + pad * 0.7, ry * 0.72 + pad * 0.7, 0.0, -0.006, 0.0, 6),
            ]
            make_mesh_obj("VestMesh", bm_loft(vest_rings, segs=24), vest_mat, parent=torso, uv_scale=3.2)
            # Clean front placket & apron chest pocket well clear of vest outer surface
            make_mesh_obj("ShirtFrontPanel", bm_box_rounded(0.095, 0.045, 0.13, offset=(0, -ry * 0.95 - pad - 0.026, 0.44), bevel_amt=0.012), shirt_mat, rot=(-0.22, 0, 0), parent=torso, uv_scale=3.0)
            make_mesh_obj("ApronPocket", bm_box_rounded(0.17, 0.04, 0.125, offset=(0.08, -ry * b * 1.15 - pad - 0.042, 0.17), bevel_amt=0.012), "Mat_CobaltBlue", parent=torso, uv_scale=3.2)
            make_mesh_obj("ApronTrim", bm_box_rounded(0.18, 0.045, 0.026, offset=(0.08, -ry * b * 1.16 - pad - 0.044, 0.23), bevel_amt=0.008), "Mat_SaffronJacket", parent=torso, uv_scale=3.2)
            make_mesh_obj("ShoulderTowel", bm_box_rounded(0.095, 0.18, 0.036, offset=(-rx * 0.76, -0.02, 0.495), bevel_amt=0.012), "Mat_KurtaCream", rot=(0.08, -0.25, 0), parent=torso, uv_scale=3.2)
        else:
            vest_rings = [
                (0.02, rx * 1.06 * b + pad, ry * 1.06 * b + pad, 0.0, -0.025, 0.010, 6),
                (0.16, rx * 1.08 * b + pad, ry * 1.10 * b + pad, 0.0, -0.032, 0.008, 6),
                (0.32, rx * 0.99 + pad, ry * 0.98 + pad, 0.0, -0.016, 0.006, 6),
                (0.45, rx * 0.94 + pad, ry * 0.89 + pad, 0.0, -0.008, 0.0, 6),
                (0.50, rx * 0.68 + pad * 0.6, ry * 0.68 + pad * 0.6, 0.0, -0.005, 0.0, 6),
            ]
            make_mesh_obj("VestMesh", bm_loft(vest_rings, segs=24), vest_mat, parent=torso, uv_scale=3.2)
            make_mesh_obj("ShirtFrontPanel", bm_box_rounded(0.088, 0.045, 0.18, offset=(0, -ry * b * 1.05 - pad - 0.036, 0.39), bevel_amt=0.012), shirt_mat, rot=(-0.16, 0, 0), parent=torso, uv_scale=3.0)
            make_mesh_obj("VestPocket", bm_box_rounded(0.095, 0.036, 0.085, offset=(-0.12, -ry * 1.02 - pad - 0.036, 0.35), bevel_amt=0.008), "Mat_GoldTrim", rot=(-0.10, 0, 0), parent=torso, uv_scale=3.2)
            make_mesh_obj("Collar", bm_torus_ring(0.138, 0.138, 0.032, 22, offset=(0, -0.01, 0.535)), vest_mat, parent=torso, uv_scale=3.2)
    else:
        make_mesh_obj("Collar", bm_torus_ring(0.136, 0.136, 0.028, 22, offset=(0, -0.01, 0.535)), shirt_mat, parent=torso, uv_scale=3.2)

    # Smooth skin neck joining torso collar cleanly into Head
    make_mesh_obj("Neck", bm_cyl(0.112, 0.098, 0.14, 16, offset=(0, -0.008, 0.57)), cfg["skin_mat"], parent=torso, uv_scale=2.4)
    make_empty("Belly", (0, -0.10, 0.18), torso)

    if cfg.get("belt_mat"):
        belt_rx = rx * (1.05 + bulge * 0.38)
        belt_ry = ry * (1.08 + bulge * 0.42)
        make_mesh_obj("Belt", bm_torus_ring(belt_rx, belt_ry, 0.034, 24, offset=(0, -0.025, 0.12)), cfg["belt_mat"], parent=torso, uv_scale=3.2)
        make_mesh_obj("BeltBuckle", bm_box_rounded(0.105, 0.044, 0.078, offset=(0, -belt_ry - 0.032, 0.12), bevel_amt=0.01), "Mat_GoldTrim", parent=torso)

    head = make_empty("Head", (0, -0.01, 0.57), torso)
    make_mesh_obj("HeadMesh", bm_ellipsoid(0.190, 0.196, 0.208, 22, 16, offset=(0, 0, 0.135), belly_bulge=0.06), cfg["skin_mat"], parent=head, uv_scale=2.4)
    add_facial_features(
        head, cfg["skin_mat"], cfg["hair_mat"],
        glasses_type=cfg.get("glasses", "none"), beard_type=cfg.get("beard", "none"),
        hat_type=cfg.get("hat", "none"), extra_color=cfg.get("extra_mat", "Mat_GoldTrim"),
    )

    # Connected seamless shoulder + upper sleeve -> elbow fold -> cuff -> forearm/hand!
    # Notice sh_x is INSIDE torso ribcage edge (0.85 * rx) so deltoid cap never separates with a dark gap!
    sh_x = rx * 0.85
    sleeve_mat = cfg.get("sleeve_mat", shirt_mat)
    forearm_mat = cfg["skin_mat"] if cfg.get("rolled_sleeves", False) else sleeve_mat
    for side, sgn in [("L", 1), ("R", -1)]:
        arm_piv = make_empty(f"Arm_{side}", (sgn * sh_x, 0.0, 0.44), torso)
        if cfg.get("rolled_sleeves", False):
            # Half-sleeve rolled at elbow + seamless skin forearm into sculpted hand (no cream overlap!)
            sleeve_rings = [
                (-0.145, 0.072, 0.072, sgn * 0.042, 0.003, 0.018, 6),   # rolled half-sleeve termination at elbow
                (-0.045, 0.084, 0.084, sgn * 0.022, 0.0, 0.010, 6),
                (0.030, 0.098, 0.096, -sgn * 0.012, 0.0, 0.0, 6),
                (0.075, 0.074, 0.074, -sgn * 0.035, 0.0, 0.0, 6),
            ]
            make_mesh_obj(f"Sleeve_{side}", bm_loft(sleeve_rings, segs=18), sleeve_mat, parent=arm_piv, uv_scale=3.0)
            make_mesh_obj(f"CuffRoll_{side}", bm_torus_ring(0.068, 0.068, 0.018, 18, offset=(sgn * 0.043, 0.002, -0.142)), sleeve_mat, rot=(0, -sgn * 0.18, 0), parent=arm_piv, uv_scale=3.0)
            make_mesh_obj(f"ForearmSkin_{side}", bm_cyl(0.052, 0.062, 0.20, 14, offset=(sgn * 0.060, -0.006, -0.228)), cfg["skin_mat"], rot=(0, -sgn * 0.18, 0), parent=arm_piv, uv_scale=2.4)
        else:
            sleeve_rings = [
                (-0.31, 0.056, 0.056, sgn * 0.075, -0.012, 0.02, 6),    # wrist cuff overlapping hand base
                (-0.22, 0.070, 0.070, sgn * 0.058, -0.008, 0.015, 6),   # forearm swell
                (-0.14, 0.064, 0.064, sgn * 0.042, 0.004, 0.025, 6),    # subtle elbow cloth fold
                (-0.04, 0.082, 0.082, sgn * 0.022, 0.0, 0.01, 6),       # upper bicep
                (0.03, 0.098, 0.096, -sgn * 0.012, 0.0, 0.0, 6),        # deltoid overlapping torso shoulder cleanly
                (0.075, 0.074, 0.074, -sgn * 0.035, 0.0, 0.0, 6),       # anchored inside chest socket
            ]
            make_mesh_obj(f"Sleeve_{side}", bm_loft(sleeve_rings, segs=18), sleeve_mat, parent=arm_piv, uv_scale=3.0)
        make_mesh_obj(f"Hand_{side}", bm_sculpted_hand(sgn), cfg["skin_mat"], loc=(sgn * 0.078, -0.014, -0.320), rot=(0.08, -sgn * 0.15, 0), parent=arm_piv, uv_scale=2.4)

    # Continuous trouser leg starting tucked inside kurta/pelvis up at +0.08 down into shoe ankle collar
    hip_x = rx * 0.42
    for side, sgn in [("L", 1), ("R", -1)]:
        leg_piv = make_empty(f"Leg_{side}", (sgn * hip_x, 0.0, 0.04), pelvis)
        pant_rings = [
            (-0.37, 0.076, 0.078, 0.0, 0.0, 0.018, 6),      # ankle cuff hugging shoe collar cleanly
            (-0.24, 0.086, 0.088, 0.0, 0.0, 0.012, 6),      # calf
            (-0.14, 0.094, 0.098, 0.0, -0.008, 0.025, 6),   # knee cloth crease
            (0.00, 0.114, 0.116, 0.0, 0.0, 0.01, 6),        # thigh
            (0.10, 0.128, 0.124, -sgn * 0.02, 0.0, 0.0, 6), # anchored cleanly inside pelvis & kurta hem
        ]
        make_mesh_obj(f"Pant_{side}", bm_loft(pant_rings, segs=18), cfg["pant_mat"], parent=leg_piv, uv_scale=3.0)
        make_mesh_obj(f"Shoe_{side}", bm_sculpted_shoe(sgn), cfg["shoe_mat"], loc=(0, 0, -0.388), parent=leg_piv, uv_scale=3.0)
        make_mesh_obj(f"ShoeSole_{side}", bm_sculpted_sole(sgn), "Mat_InkDark", loc=(0, 0, -0.388), parent=leg_piv, uv_scale=3.0)

    prop = cfg.get("prop")
    if prop == "backpack":
        bp = make_empty("Backpack", (0, 0.25, 0.24), torso)
        make_mesh_obj("BackpackMesh", bm_box_rounded(0.35, 0.18, 0.36, offset=(0, 0.04, 0), bevel_amt=0.045), "Mat_CobaltBlue", parent=bp, uv_scale=2.8)
        make_mesh_obj("Bedroll", bm_ellipsoid(0.185, 0.065, 0.065, 14, 8, offset=(0, 0.05, 0.21)), "Mat_SaffronJacket", parent=bp, uv_scale=2.8)
    elif prop == "briefcase":
        arm_r = bpy.data.objects.get("Arm_R")
        case_piv = make_empty("Briefcase", (-0.09, -0.02, -0.38), arm_r)
        make_mesh_obj("BriefcaseMesh", bm_box_rounded(0.09, 0.26, 0.20, offset=(0, 0, -0.08), bevel_amt=0.018), "Mat_GoldTrim", parent=case_piv, uv_scale=2.4)
        make_mesh_obj("CaseHandle", bm_box_rounded(0.03, 0.10, 0.045, offset=(0, 0, 0.035), bevel_amt=0.008), "Mat_WoodLathi", parent=case_piv)
    elif prop == "muffler":
        make_mesh_obj("MufflerCollar", bm_torus_ring(0.168, 0.168, 0.052, 22, offset=(0, -0.01, 0.535)), "Mat_RedStripe", parent=torso, uv_scale=3.0)
        prev_piv = torso
        for i in range(3):
            px = 0.11 if i == 0 else 0.0
            py = (ry * 0.90) if i == 0 else 0.045
            pz = 0.49 if i == 0 else -0.14
            seg_piv = make_empty(f"Muffler_{i}", (px, py, pz), prev_piv)
            m_mat = "Mat_YellowBright" if i % 2 == 1 else "Mat_RedStripe"
            make_mesh_obj(f"MufflerSeg_{i}", bm_box_rounded(0.13, 0.048, 0.16, offset=(0, 0.025, -0.07), bevel_amt=0.014), m_mat, rot=(-0.18 if i == 0 else -0.06, 0, 0), parent=seg_piv, uv_scale=3.0)
            prev_piv = seg_piv
    elif prop == "chaitray":
        # Recognizable aluminum railway cutting-chai wire carrier basket + brass/steel kettle + 4 glasses + top grip handle + steam!
        arm_r = bpy.data.objects.get("Arm_R")
        tray_piv = make_empty("ChaiTray", (-0.088, -0.035, -0.345), arm_r)
        # Carrier bottom base ring & flat tray
        make_mesh_obj("CarrierTray", bm_cyl(0.17, 0.18, 0.022, 20, offset=(0, 0, -0.17)), "Mat_SteelGrey", parent=tray_piv, uv_scale=3.0)
        make_mesh_obj("CarrierRimMid", bm_torus_ring(0.175, 0.175, 0.014, 22, offset=(0, 0, -0.09)), "Mat_SteelGrey", parent=tray_piv, uv_scale=3.0)
        # 4 upright wire struts & looped bail handle up into Hand_R grip
        for wx, wy in [(-0.14, -0.09), (0.14, -0.09), (-0.14, 0.09), (0.14, 0.09)]:
            make_mesh_obj(f"Strut_{wx}_{wy}", bm_cyl(0.011, 0.011, 0.18, 8, offset=(wx, wy, -0.085)), "Mat_SteelGrey", parent=tray_piv)
        # Curved top wire handle bar right at z=0.015 inside Hand_R
        make_mesh_obj("HandleArcL", bm_cyl(0.011, 0.011, 0.16, 8, offset=(-0.09, 0.0, -0.025)), "Mat_SteelGrey", rot=(0, -0.58, 0), parent=tray_piv)
        make_mesh_obj("HandleArcR", bm_cyl(0.011, 0.011, 0.16, 8, offset=(0.09, 0.0, -0.025)), "Mat_SteelGrey", rot=(0, 0.58, 0), parent=tray_piv)
        make_mesh_obj("HandleGrip", bm_box_rounded(0.12, 0.028, 0.026, offset=(0, 0.0, 0.022), bevel_amt=0.008), "Mat_WoodLathi", parent=tray_piv)
        # Classic railway kettle sitting in carrier + 3 glass/terracotta cutting-chai cups with tea liquid + steam wisps!
        make_mesh_obj("KettlePot", bm_cyl(0.072, 0.062, 0.115, 16, offset=(-0.045, 0.02, -0.105)), "Mat_SteelGrey", parent=tray_piv, uv_scale=3.0)
        make_mesh_obj("KettleLid", bm_ellipsoid(0.058, 0.058, 0.024, 14, 8, offset=(-0.045, 0.02, -0.044)), "Mat_GoldTrim", parent=tray_piv)
        make_mesh_obj("KettleSpout", bm_cyl(0.016, 0.010, 0.085, 10, offset=(-0.105, -0.02, -0.075)), "Mat_SteelGrey", rot=(0.45, 0.65, 0), parent=tray_piv)
        for k, (kx, ky) in enumerate([(0.065, -0.045), (0.065, 0.055), (-0.015, -0.075)]):
            make_mesh_obj(f"ChaiGlass_{k}", bm_cyl(0.026, 0.036, 0.076, 12, offset=(kx, ky, -0.122)), "Mat_GlassLens", parent=tray_piv)
            make_mesh_obj(f"ChaiFill_{k}", bm_cyl(0.023, 0.030, 0.054, 12, offset=(kx, ky, -0.130)), "Mat_Terracotta", parent=tray_piv)
        make_mesh_obj("SteamWisp_0", bm_ellipsoid(0.024, 0.024, 0.036, 10, 8, offset=(0.045, -0.02, -0.030)), "Mat_White", parent=tray_piv)
        make_mesh_obj("SteamWisp_1", bm_ellipsoid(0.018, 0.018, 0.028, 10, 8, offset=(0.030, 0.01, 0.005)), "Mat_White", parent=tray_piv)
    elif prop == "lathi":
        arm_r = bpy.data.objects.get("Arm_R")
        lathi_piv = make_empty("Lathi", (-0.08, -0.02, -0.34), arm_r)
        make_mesh_obj("LathiMesh", bm_capsule(0.024, 0.020, 0.72, 10, 8, offset=(0, 0.0, 0.0)), "Mat_WoodLathi", rot=(1.35, 0, 0), parent=lathi_piv, uv_scale=2.5)
        make_mesh_obj("Whistle", bm_box_rounded(0.045, 0.065, 0.045, offset=(0, -ry * 0.90, 0.40), bevel_amt=0.01), "Mat_GoldTrim", parent=torso)

    return cfg["filename"]


def build_gaiyya_cow():
    clear_scene()
    root = make_empty("Root", (0, 0, 0))
    body = make_empty("Body", (0, 0, 0.67), root)
    make_mesh_obj("CowBody", bm_ellipsoid(0.38, 0.56, 0.36, 20, 14, offset=(0, 0, 0), belly_bulge=0.12), "Mat_CowCream", parent=body, uv_scale=2.4)

    for idx, pos in enumerate([(0.245, -0.08, 0.145), (-0.255, 0.16, 0.105), (0.08, 0.285, 0.235)]):
        make_mesh_obj(f"Spot_{idx}", bm_ellipsoid(0.14, 0.17, 0.12, 12, 8, offset=pos), "Mat_CowSpot", parent=body, uv_scale=2.4)

    head = make_empty("Head", (0, -0.52, 0.22), body)
    make_mesh_obj("CowHead", bm_ellipsoid(0.20, 0.22, 0.19, 16, 12, offset=(0, -0.08, 0)), "Mat_CowCream", parent=head, uv_scale=2.4)
    make_mesh_obj("CowSnout", bm_box_rounded(0.24, 0.15, 0.14, offset=(0, -0.255, -0.06), bevel_amt=0.045), "Mat_CowPink", parent=head, uv_scale=2.4)
    for side, sgn in [("L", 1), ("R", -1)]:
        make_mesh_obj(f"CowEye_{side}", bm_ellipsoid(0.032, 0.022, 0.036, 10, 8, offset=(sgn * 0.14, -0.210, 0.05)), "Mat_InkDark", parent=head)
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
    {"filename": "Char_MitraRunner", "skin_mat": "Mat_SkinWarm", "hair_mat": "Mat_WhiteHair", "shirt_mat": "Mat_KurtaCream", "vest_mat": "Mat_SaffronJacket", "sleeve_mat": "Mat_KurtaCream", "pant_mat": "Mat_KurtaCream", "shoe_mat": "Mat_GoldTrim", "glasses": "rimless", "beard": "full_white", "hat": "crest_white", "torso_rx": 0.32, "torso_ry": 0.29, "belly_bulge": 0.24},
    {"filename": "Char_PadyatraPal", "skin_mat": "Mat_SkinFair", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_KurtaCream", "pant_mat": "Mat_NavySuit", "shoe_mat": "Mat_CoralAccent", "glasses": "none", "beard": "none", "hat": "tuft_dark", "prop": "backpack", "torso_rx": 0.28, "torso_ry": 0.26, "belly_bulge": 0.14},
    {"filename": "Char_MegaSeth", "skin_mat": "Mat_SkinWarm", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_GoldTrim", "vest_mat": "Mat_NavySuit", "sleeve_mat": "Mat_NavySuit", "pant_mat": "Mat_NavySuit", "shoe_mat": "Mat_InkDark", "glasses": "round", "beard": "neat_stache", "hat": "fringe_seth", "prop": "briefcase", "torso_rx": 0.36, "torso_ry": 0.34, "belly_bulge": 0.30},
    {"filename": "Char_MufflerUncle", "skin_mat": "Mat_SkinFair", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_TealSweater", "pant_mat": "Mat_Khaki", "shoe_mat": "Mat_WoodLathi", "glasses": "round", "beard": "neat_stache", "hat": "tuft_dark", "prop": "muffler", "torso_rx": 0.31, "torso_ry": 0.29, "belly_bulge": 0.20},
    {"filename": "Char_ChaiBhaiya", "skin_mat": "Mat_SkinDeep", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_KurtaCream", "vest_mat": "Mat_Terracotta", "apron_style": True, "rolled_sleeves": True, "sleeve_mat": "Mat_KurtaCream", "pant_mat": "Mat_CobaltBlue", "shoe_mat": "Mat_WoodLathi", "glasses": "none", "beard": "handlebar", "hat": "headband", "extra_mat": "Mat_SaffronJacket", "prop": "chaitray", "torso_rx": 0.28, "torso_ry": 0.26, "belly_bulge": 0.14},
    {"filename": "Char_GuardWhistle", "skin_mat": "Mat_SkinWarm", "hair_mat": "Mat_DarkHair", "shirt_mat": "Mat_Khaki", "belt_mat": "Mat_WoodLathi", "pant_mat": "Mat_Khaki", "shoe_mat": "Mat_InkDark", "glasses": "none", "beard": "handlebar", "hat": "rpf_cap", "prop": "lathi", "torso_rx": 0.34, "torso_ry": 0.32, "belly_bulge": 0.26},
]

if __name__ == "__main__":
    for cfg in CHARACTERS:
        export_fbx(build_humanoid_character(cfg))
    export_fbx(build_gaiyya_cow())
    print("ALL CHARACTERS UV-UNWRAPPED & EXPORTED.")
