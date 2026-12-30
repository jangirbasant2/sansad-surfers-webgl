import bpy
import bmesh
import math
import os

OUT_ENV_DIR = r"C:\Users\jangi\OneDrive\Desktop\Sansad surfer\Assets\Models\Environment"
OUT_PWR_DIR = r"C:\Users\jangi\OneDrive\Desktop\Sansad surfer\Assets\Models\PowerUps"
os.makedirs(OUT_ENV_DIR, exist_ok=True)
os.makedirs(OUT_PWR_DIR, exist_ok=True)

MAT_COLORS = {
    "Mat_Ballast": (0.49, 0.45, 0.40, 1.0),
    "Mat_BallastOily": (0.34, 0.31, 0.29, 1.0),
    "Mat_Sleeper": (0.71, 0.68, 0.63, 1.0),
    "Mat_SteelRail": (0.35, 0.39, 0.44, 1.0),
    "Mat_Platform": (0.84, 0.81, 0.75, 1.0),
    "Mat_PlatformSafety": (0.78, 0.61, 0.14, 1.0),
    "Mat_HazardYellow": (0.97, 0.78, 0.05, 1.0),
    "Mat_CanopyBlue": (0.11, 0.34, 0.65, 1.0),
    "Mat_Saffron": (1.0, 0.43, 0.12, 1.0),
    "Mat_Marigold": (0.98, 0.62, 0.10, 1.0),
    "Mat_RedBar": (0.77, 0.17, 0.19, 1.0),
    "Mat_Sandstone": (0.88, 0.71, 0.51, 1.0),
    "Mat_SandstoneDark": (0.70, 0.48, 0.34, 1.0),
    "Mat_InkDark": (0.13, 0.14, 0.22, 1.0),
    "Mat_Galvanized": (0.64, 0.68, 0.72, 1.0),
    "Mat_Wood": (0.48, 0.30, 0.16, 1.0),
    "Mat_GoldCoin": (1.0, 0.82, 0.18, 1.0),
    "Mat_GoldRim": (0.86, 0.58, 0.10, 1.0),
    "Mat_AutoGreen": (0.11, 0.58, 0.28, 1.0),
    "Mat_Brass": (0.89, 0.67, 0.20, 1.0),
    "Mat_Terracotta": (0.76, 0.38, 0.22, 1.0),
    "Mat_White": (0.96, 0.96, 0.94, 1.0),
    "Mat_GlowCyan": (0.20, 0.88, 0.98, 1.0),
    "Mat_HeadlightGlow": (1.0, 0.96, 0.72, 1.0),
    "Mat_StationSign": (0.97, 0.78, 0.05, 1.0),
    "Mat_ShopSign": (0.92, 0.42, 0.12, 1.0),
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


def finalize_mesh_uvs(bm, uv_scale=0.6):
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


def make_mesh(name, bm, mat_name, loc=(0, 0, 0), rot=(0, 0, 0), parent=None, uv_scale=0.6):
    finalize_mesh_uvs(bm, uv_scale=uv_scale)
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


def bm_box(sx, sy, sz, offset=(0, 0, 0), bevel=0.02):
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


def bm_sphere(rx, ry, rz, segs=12, rings=8, offset=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=1.0)
    for v in bm.verts:
        v.co.x = v.co.x * rx + offset[0]
        v.co.y = v.co.y * ry + offset[1]
        v.co.z = v.co.z * rz + offset[2]
    return bm


def build_track_segment():
    clear_scene()
    root = make_empty("Root")
    length = 12.0
    make_mesh("BallastBed", bm_box(9.6, length, 0.28, (0, 0, -0.14), 0.02), "Mat_Ballast", parent=root, uv_scale=0.35)
    for lx in (-2.6, 0.0, 2.6):
        # Subtle worn greasy center track strip between rails
        make_mesh(f"OilBed_{lx}", bm_box(1.12, length, 0.014, (lx, 0, 0.004), 0.0), "Mat_BallastOily", parent=root, uv_scale=0.35)
        for rx in (-0.68, 0.68):
            make_mesh(f"Rail_{lx}_{rx}", bm_box(0.09, length, 0.14, (lx + rx, 0, 0.10), 0.01), "Mat_SteelRail", parent=root, uv_scale=0.8)
        for si in range(12):
            sy = -length * 0.5 + 0.5 + si * 1.0
            make_mesh(f"Sleeper_{lx}_{si}", bm_box(1.92, 0.26, 0.11, (lx, sy, 0.025), 0.02), "Mat_Sleeper", parent=root, uv_scale=0.7)
        # Continuous 25kV OHE contact & catenary wires with vertical droppers high above PushpakKettle clearance (y=7.45m & 8.05m)
        make_mesh(f"OHE_ContactWire_{lx}", bm_box(0.032, length, 0.032, (lx, 0, 7.45), 0.0), "Mat_InkDark", parent=root, uv_scale=0.5)
        make_mesh(f"OHE_CatenaryWire_{lx}", bm_box(0.028, length, 0.028, (lx, 0, 8.02), 0.0), "Mat_Galvanized", parent=root, uv_scale=0.5)
        for dy in (-3.0, 3.0):
            make_mesh(f"OHE_Dropper_{lx}_{dy}", bm_box(0.020, 0.020, 0.56, (lx, dy, 7.74), 0.0), "Mat_SteelGrey", parent=root, uv_scale=0.8)
    return "Env_TrackSegment", OUT_ENV_DIR


def build_station_platform():
    clear_scene()
    root = make_empty("Root")
    length = 18.0
    make_mesh("PlatformSlab", bm_box(3.8, length, 1.05, (0, 0, 0.525), 0.03), "Mat_Platform", parent=root, uv_scale=0.35)
    # Realistic weathered painted ochre tactile safety edge + tactile paving strip blocks (no neon bright strip!)
    make_mesh("PlatformEdgeYellow", bm_box(0.28, length, 0.05, (-1.78, 0, 1.060), 0.01), "Mat_PlatformSafety", parent=root, uv_scale=0.55)
    for ti in range(9):
        ty = -8.0 + ti * 2.0
        make_mesh(f"TactileBlock_{ti}", bm_box(0.22, 1.45, 0.018, (-1.45, ty, 1.058), 0.004), "Mat_PlatformSafety", parent=root, uv_scale=0.8)

    for py in (-6.0, 0.0, 6.0):
        # Concrete plinth collar, painted hazard skirt, galvanized pillar & steel roof gusset
        make_mesh(f"PillarPlinth_{py}", bm_cyl(0.26, 0.42, 12, 'Z', (0.3, py, 1.24)), "Mat_Platform", parent=root, uv_scale=0.5)
        make_mesh(f"PillarCollar_{py}", bm_cyl(0.18, 0.35, 12, 'Z', (0.3, py, 1.56)), "Mat_PlatformSafety", parent=root, uv_scale=0.6)
        make_mesh(f"Pillar_{py}", bm_cyl(0.15, 3.35, 12, 'Z', (0.3, py, 3.00)), "Mat_Galvanized", parent=root, uv_scale=0.5)
        make_mesh(f"PillarCap_{py}", bm_box(0.46, 0.36, 0.16, (0.3, py, 4.54), 0.02), "Mat_InkDark", parent=root, uv_scale=0.6)
        make_mesh(f"Garland_{py}", bm_sphere(0.24, 0.24, 0.13, 12, 6, (0.3, py, 3.85)), "Mat_Marigold", parent=root, uv_scale=1.5)

    make_mesh("CanopyRoof", bm_box(4.2, length, 0.18, (-0.1, 0, 4.65), 0.04), "Mat_CanopyBlue", rot=(0, -0.10, 0), parent=root, uv_scale=0.35)
    make_mesh("CanopyTrim", bm_box(0.18, length, 0.24, (-2.14, 0, 4.44), 0.02), "Mat_Saffron", parent=root, uv_scale=0.5)

    # Classic Indian Railways Bench & Blue Swachh Dustbin on platform for lived-in authenticity
    make_mesh("BenchSeat", bm_box(0.62, 1.95, 0.09, (0.85, -3.1, 1.48), 0.02), "Mat_CanopyBlue", parent=root, uv_scale=0.6)
    make_mesh("BenchBack", bm_box(0.09, 1.95, 0.48, (1.12, -3.1, 1.76), 0.02), "Mat_CanopyBlue", parent=root, uv_scale=0.6)
    for bl in (-3.85, -2.35):
        make_mesh(f"BenchLeg_{bl}", bm_box(0.56, 0.10, 0.44, (0.85, bl, 1.26), 0.01), "Mat_InkDark", parent=root, uv_scale=0.8)
    make_mesh("DustbinStand", bm_cyl(0.045, 0.95, 8, 'Z', (-0.85, -6.2, 1.50)), "Mat_Galvanized", parent=root, uv_scale=0.8)
    make_mesh("DustbinDrum", bm_cyl(0.20, 0.56, 14, 'Z', (-0.85, -6.2, 1.72)), "Mat_CanopyBlue", parent=root, uv_scale=0.8)
    make_mesh("DustbinRim", bm_cyl(0.22, 0.06, 14, 'Z', (-0.85, -6.2, 2.00)), "Mat_PlatformSafety", parent=root, uv_scale=1.0)

    # Repositioned Yellow Enamel Station Board cleanly between pillars (zLocal = +2.15, lower bz = 2.30) well below top-right HUD
    bx, by, bz = -0.58, 2.15, 2.30
    make_mesh("BoardPostL", bm_cyl(0.075, 1.85, 12, 'Z', (bx - 1.02, by, bz - 0.50)), "Mat_InkDark", parent=root, uv_scale=0.8)
    make_mesh("BoardPostR", bm_cyl(0.075, 1.85, 12, 'Z', (bx + 1.02, by, bz - 0.50)), "Mat_InkDark", parent=root, uv_scale=0.8)
    make_mesh("BoardFootL", bm_cyl(0.14, 0.18, 10, 'Z', (bx - 1.02, by, 1.14)), "Mat_Platform", parent=root, uv_scale=0.8)
    make_mesh("BoardFootR", bm_cyl(0.14, 0.18, 10, 'Z', (bx + 1.02, by, 1.14)), "Mat_Platform", parent=root, uv_scale=0.8)
    make_mesh("StationBoard", bm_box(2.50, 0.16, 0.94, (bx, by, bz + 0.05), 0.03), "Mat_InkDark", parent=root, uv_scale=0.5)
    make_mesh("StationBoardFrame", bm_box(2.56, 0.18, 0.08, (bx, by, bz + 0.54), 0.01), "Mat_InkDark", parent=root, uv_scale=0.6)

    # Dedicated clean 1:1 UV front + back quads on StationBoard directly parented to root
    bm_dec = bmesh.new()
    uv_l = bm_dec.loops.layers.uv.verify()
    coords_cam_facing = [(0.992, 0.758), (0.008, 0.758), (0.008, 0.992), (0.992, 0.992)]
    coords_rear_facing = [(0.008, 0.758), (0.992, 0.758), (0.992, 0.992), (0.008, 0.992)]
    for ny, order, cset in [(0.095, (0, 1, 2, 3), coords_cam_facing), (-0.095, (1, 0, 3, 2), coords_rear_facing)]:
        pts = [
            bm_dec.verts.new((bx - 1.20, by + ny, bz - 0.39)),
            bm_dec.verts.new((bx + 1.20, by + ny, bz - 0.39)),
            bm_dec.verts.new((bx + 1.20, by + ny, bz + 0.49)),
            bm_dec.verts.new((bx - 1.20, by + ny, bz + 0.49)),
        ]
        f = bm_dec.faces.new(tuple(pts[k] for k in order))
        uv_ord = [cset[k] for k in order]
        for loop, uv in zip(f.loops, uv_ord):
            loop[uv_l].uv = uv
    bm_dec.normal_update()
    dec_mesh = bpy.data.meshes.new("StationBoardFace_Mesh")
    bm_dec.to_mesh(dec_mesh)
    bm_dec.free()
    dec_obj = bpy.data.objects.new("StationBoardFace", dec_mesh)
    bpy.context.collection.objects.link(dec_obj)
    dec_obj.data.materials.append(get_mat("Mat_StationSign"))
    dec_obj.parent = root

    return "Env_StationPlatform", OUT_ENV_DIR


def build_ohe_gantry():
    clear_scene()
    root = make_empty("Root")
    for sx in (-4.5, 4.5):
        make_mesh(f"OHE_Plinth_{sx}", bm_box(0.56, 0.56, 0.48, (sx, 0, 0.24), 0.03), "Mat_Platform", parent=root, uv_scale=0.5)
        make_mesh(f"OHE_Mast_{sx}", bm_box(0.28, 0.28, 6.2, (sx, 0, 3.1), 0.02), "Mat_Galvanized", parent=root, uv_scale=0.5)
        make_mesh(f"OHE_Brace_{sx}", bm_box(0.14, 0.14, 1.35, (0, 0, 0), 0.01), "Mat_Galvanized", loc=(sx * 0.86, 0, 5.42), rot=(0, 0.78 if sx < 0 else -0.78, 0), parent=root, uv_scale=0.5)
    make_mesh("OHE_TopBeam", bm_box(9.4, 0.26, 0.26, (0, 0, 5.95), 0.02), "Mat_Galvanized", parent=root, uv_scale=0.45)
    for lx in (-2.6, 0.0, 2.6):
        # Bracket height scaled 1.38x in Unity so ~5.80 * 1.38 = 8.0m holding catenary + 5.40 * 1.38 = 7.45m contact wire
        make_mesh(f"Insulator_{lx}", bm_cyl(0.09, 0.48, 10, 'Z', (lx, 0, 5.62)), "Mat_Terracotta", parent=root, uv_scale=1.4)
    return "Env_OHE_Gantry", OUT_ENV_DIR


def build_barrier_low():
    clear_scene()
    root = make_empty("Root")
    for sx in (-0.85, 0.85):
        make_mesh(f"Leg_{sx}", bm_box(0.14, 0.28, 1.02, (sx, 0, 0.51), 0.02), "Mat_InkDark", parent=root, uv_scale=0.9)
    make_mesh("TopPlank", bm_box(2.08, 0.16, 0.34, (0, 0, 0.88), 0.02), "Mat_HazardYellow", parent=root, uv_scale=0.8)
    for si in (-0.65, 0.0, 0.65):
        make_mesh(f"Stripe_{si}", bm_box(0.26, 0.20, 0.36, (si, 0, 0.88), 0.01), "Mat_RedBar", parent=root, uv_scale=1.0)
    return "Env_BarrierLow", OUT_ENV_DIR


def build_barrier_high():
    clear_scene()
    root = make_empty("Root")
    for sx in (-0.98, 0.98):
        make_mesh(f"Post_{sx}", bm_box(0.16, 0.22, 2.45, (sx, 0, 1.225), 0.02), "Mat_Galvanized", parent=root, uv_scale=0.7)
    make_mesh("WarnBeam", bm_box(2.16, 0.24, 0.72, (0, 0, 1.92), 0.03), "Mat_RedBar", parent=root, uv_scale=0.8)
    for si in (-0.66, 0.0, 0.66):
        make_mesh(f"WarnStripe_{si}", bm_box(0.28, 0.28, 0.74, (si, 0, 1.92), 0.01), "Mat_HazardYellow", parent=root, uv_scale=0.9)
    return "Env_BarrierHigh", OUT_ENV_DIR


def build_chai_tapri():
    clear_scene()
    root = make_empty("Root")
    # Rich multi-part Indian Chai Tapri Stall (counter, brick base, striped tin awning, kettle, cups, glowing bulb, CHAI TAPRI board)
    make_mesh("StallBase", bm_box(2.35, 2.40, 0.96, (0, 0, 0.48), 0.03), "Mat_Terracotta", parent=root, uv_scale=0.6)
    make_mesh("CounterTop", bm_box(2.55, 2.55, 0.12, (0, -0.10, 1.02), 0.02), "Mat_Wood", parent=root, uv_scale=0.7)
    make_mesh("BackWall", bm_box(2.35, 0.14, 1.55, (0, 1.12, 1.72), 0.02), "Mat_Wood", parent=root, uv_scale=0.6)
    for px in (-1.04, 1.04):
        for py in (-1.06, 1.06):
            make_mesh(f"StallPost_{px}_{py}", bm_cyl(0.065, 1.72, 10, 'Z', (px, py, 1.88)), "Mat_InkDark", parent=root, uv_scale=0.8)
    # Striped corrugated saffron/cream tin awning leaning over counter
    for si in range(5):
        sx = -1.16 + si * 0.58
        smat = "Mat_Saffron" if si % 2 == 0 else "Mat_White"
        make_mesh(f"AwningStripe_{si}", bm_box(0.56, 3.05, 0.10, (sx, -0.12, 2.74), 0.02), smat, rot=(0.14, 0, 0), parent=root, uv_scale=0.7)
    # Front painted "CHAI TAPRI" signboard directly mounted on awning fascia
    make_mesh("TapriSignBoard", bm_box(2.15, 0.10, 0.52, (0, -1.52, 2.38), 0.02), "Mat_InkDark", parent=root, uv_scale=0.6)
    bm_ts = bmesh.new()
    uv_ts = bm_ts.loops.layers.uv.verify()
    uvs_row = [(0.01, 0.01), (0.99, 0.01), (0.99, 0.99), (0.01, 0.99)]
    pts_ts = [
        bm_ts.verts.new((-1.02, -1.59, 2.16)),
        bm_ts.verts.new((1.02, -1.59, 2.16)),
        bm_ts.verts.new((1.02, -1.59, 2.60)),
        bm_ts.verts.new((-1.02, -1.59, 2.60)),
    ]
    f_ts = bm_ts.faces.new((pts_ts[1], pts_ts[0], pts_ts[3], pts_ts[2]))
    for loop, uv in zip(f_ts.loops, [uvs_row[0], uvs_row[1], uvs_row[2], uvs_row[3]]):
        loop[uv_ts].uv = uv
    bm_ts.normal_update()
    ts_mesh = bpy.data.meshes.new("TapriSignFace_Mesh")
    bm_ts.to_mesh(ts_mesh)
    bm_ts.free()
    ts_obj = bpy.data.objects.new("TapriSignFace", ts_mesh)
    bpy.context.collection.objects.link(ts_obj)
    ts_obj.data.materials.append(get_mat("Mat_ShopSign"))
    ts_obj.parent = root

    # Hanging bulb, brass chai kettle + spout, glass biscuit jar & kulhads on counter
    make_mesh("BulbCord", bm_cyl(0.015, 0.36, 8, 'Z', (0, -0.75, 2.42)), "Mat_InkDark", parent=root)
    make_mesh("TapriBulb", bm_sphere(0.095, 0.095, 0.11, 10, 8, (0, -0.75, 2.20)), "Mat_HeadlightGlow", parent=root)
    make_mesh("KettleBody", bm_sphere(0.24, 0.24, 0.24, 14, 8, (-0.42, -0.62, 1.32)), "Mat_Brass", parent=root, uv_scale=1.6)
    make_mesh("KettleSpout", bm_cyl(0.035, 0.22, 8, 'Z', (-0.64, -0.62, 1.40)), "Mat_Brass", rot=(0, -0.7, 0), parent=root, uv_scale=1.6)
    make_mesh("BiscuitJar", bm_cyl(0.14, 0.34, 12, 'Z', (-0.90, -0.58, 1.25)), "Mat_White", parent=root, uv_scale=1.8)
    for ki in range(4):
        make_mesh(f"TapriKulhad_{ki}", bm_cyl(0.065, 0.15, 10, 'Z', (0.20 + ki * 0.18, -0.68, 1.15)), "Mat_Terracotta", parent=root, uv_scale=2.0)
    return "Env_ChaiTapri", OUT_ENV_DIR


def build_foot_overbridge():
    """Indian Railways Foot-Overbridge steel truss crossing high over all 3 tracks + platforms."""
    clear_scene()
    root = make_empty("Root")
    deck_z = 8.45
    span_x = 18.2
    # Concrete support piers safely placed outside track/platform corridor (x = +/- 8.85m)
    for sx in (-8.85, 8.85):
        for dy in (-1.2, 1.2):
            make_mesh(f"FOB_Pier_{sx}_{dy}", bm_box(0.56, 0.56, deck_z, (sx, dy, deck_z * 0.5), 0.03), "Mat_Platform", parent=root, uv_scale=0.35)
        # Stepped stair landings terminating cleanly above ground at z >= 0.4m (zero clipping below ground!)
        for st in range(7):
            frac = (st + 0.5) / 7.0
            sy = -1.2 - frac * 5.2
            sz = deck_z * (1.0 - frac)
            make_mesh(f"FOB_StairStep_{sx}_{st}", bm_box(1.35, 0.88, max(0.45, sz * 0.14 + 0.35), (sx, sy, max(0.45, sz)), 0.02), "Mat_Platform", parent=root, uv_scale=0.45)
        make_mesh(f"FOB_StairStringer_{sx}", bm_box(1.42, 0.22, 0.32, (sx, -3.8, deck_z * 0.5), 0.02), "Mat_CanopyBlue", parent=root, uv_scale=0.5)
    # Main walkway deck + side safety lattice truss girders + blue corrugated overhead roof + saffron banner
    make_mesh("FOB_Deck", bm_box(span_x, 2.55, 0.32, (0, 0, deck_z), 0.03), "Mat_Platform", parent=root, uv_scale=0.35)
    for fy in (-1.22, 1.22):
        make_mesh(f"FOB_TopRail_{fy}", bm_box(span_x, 0.16, 0.16, (0, fy, deck_z + 2.15), 0.02), "Mat_Galvanized", parent=root, uv_scale=0.5)
        make_mesh(f"FOB_Fascia_{fy}", bm_box(span_x, 0.18, 0.36, (0, fy, deck_z + 0.12), 0.02), "Mat_Saffron", parent=root, uv_scale=0.5)
        for tx in range(-8, 9, 2):
            make_mesh(f"FOB_Post_{fy}_{tx}", bm_box(0.14, 0.14, 2.15, (tx, fy, deck_z + 1.08), 0.01), "Mat_Galvanized", parent=root, uv_scale=0.6)
            if tx < 8:
                make_mesh(f"FOB_Diag_{fy}_{tx}", bm_box(0.10, 0.10, 2.65, (tx + 1.0, fy, deck_z + 1.10), 0.01), "Mat_InkDark", rot=(0, 0.72 if (tx // 2) % 2 == 0 else -0.72, 0), parent=root, uv_scale=0.6)
    make_mesh("FOB_Roof", bm_box(span_x + 0.6, 2.95, 0.18, (0, 0, deck_z + 2.34), 0.03), "Mat_CanopyBlue", parent=root, uv_scale=0.35)
    return "Env_FootOverbridge", OUT_ENV_DIR


def build_km_post():
    """Authentic Indian Railways chamfered concrete track marker / gradient post with painted bands."""
    clear_scene()
    root = make_empty("Root")
    make_mesh("KmPlinth", bm_box(0.56, 0.44, 0.18, (0, 0, 0.09), 0.02), "Mat_Platform", parent=root, uv_scale=0.6)
    make_mesh("KmShaft", bm_box(0.32, 0.22, 0.96, (0, 0, 0.62), 0.03), "Mat_Platform", parent=root, uv_scale=0.6)
    make_mesh("KmCap", bm_box(0.34, 0.24, 0.26, (0, 0, 1.12), 0.04), "Mat_PlatformSafety", parent=root, uv_scale=0.8)
    make_mesh("KmStripe", bm_box(0.34, 0.24, 0.16, (0, 0, 0.86), 0.02), "Mat_CanopyBlue", parent=root, uv_scale=0.8)
    return "Env_KmPost", OUT_ENV_DIR


def build_sansad_dome():
    clear_scene()
    root = make_empty("Root")
    make_mesh("BasePlinth", bm_cyl(14.0, 2.2, 24, 'Z', (0, 0, 1.1)), "Mat_SandstoneDark", parent=root, uv_scale=0.14)
    make_mesh("Drum", bm_cyl(12.2, 6.2, 24, 'Z', (0, 0, 5.2)), "Mat_Sandstone", parent=root, uv_scale=0.14)
    for i in range(18):
        ang = (i / 18.0) * math.pi * 2.0
        px = math.cos(ang) * 13.0
        py = math.sin(ang) * 13.0
        make_mesh(f"Col_{i}", bm_cyl(0.35, 6.0, 10, 'Z', (px, py, 5.2)), "Mat_Sandstone", parent=root, uv_scale=0.25)
    make_mesh("Cornice", bm_cyl(13.6, 0.9, 24, 'Z', (0, 0, 8.5)), "Mat_SandstoneDark", parent=root, uv_scale=0.14)
    make_mesh("DomeBase", bm_cyl(7.5, 2.8, 24, 'Z', (0, 0, 10.2)), "Mat_Sandstone", parent=root, uv_scale=0.16)
    make_mesh("MainDome", bm_sphere(7.2, 7.2, 5.6, 20, 12, (0, 0, 11.4)), "Mat_SandstoneDark", parent=root, uv_scale=0.15)
    make_mesh("Spire", bm_cyl(0.42, 3.2, 10, 'Z', (0, 0, 18.0)), "Mat_Brass", parent=root, uv_scale=0.4)
    return "Env_SansadDome", OUT_ENV_DIR


def build_kursi_coin():
    clear_scene()
    root = make_empty("Root")
    make_mesh("CoinDisc", bm_cyl(0.38, 0.10, 20, 'Y', (0, 0, 0)), "Mat_GoldCoin", parent=root, uv_scale=1.6)
    make_mesh("CoinRim", bm_cyl(0.40, 0.06, 20, 'Y', (0, 0, 0)), "Mat_GoldRim", parent=root, uv_scale=1.6)
    make_mesh("CoinEmblem", bm_box(0.24, 0.15, 0.24, (0, 0, 0), 0.02), "Mat_GoldRim", rot=(0, 0.785, 0), parent=root, uv_scale=2.0)
    return "Prop_KursiCoin", OUT_PWR_DIR


def build_vote_magnet():
    clear_scene()
    root = make_empty("Root")
    make_mesh("MagArch", bm_box(0.68, 0.18, 0.24, (0, 0, 0.34), 0.06), "Mat_RedBar", parent=root, uv_scale=1.5)
    for sx in (-0.28, 0.28):
        make_mesh(f"MagArm_{sx}", bm_box(0.18, 0.18, 0.44, (sx, 0, 0.08), 0.04), "Mat_RedBar", parent=root, uv_scale=1.5)
        make_mesh(f"MagTip_{sx}", bm_box(0.20, 0.20, 0.18, (sx, 0, -0.18), 0.03), "Mat_GoldCoin", parent=root, uv_scale=1.5)
    return "PowerUp_VoteMagnet", OUT_PWR_DIR


def build_pushpak_kettle():
    clear_scene()
    root = make_empty("Root")
    for sx in (-0.22, 0.22):
        make_mesh(f"KettleTank_{sx}", bm_cyl(0.16, 0.56, 14, 'Z', (sx, 0, 0)), "Mat_Brass", parent=root, uv_scale=1.8)
        make_mesh(f"KettleDome_{sx}", bm_sphere(0.16, 0.16, 0.12, 12, 8, (sx, 0, 0.28)), "Mat_Saffron", parent=root, uv_scale=2.0)
        make_mesh(f"Nozzle_{sx}", bm_cyl(0.11, 0.14, 10, 'Z', (sx, 0, -0.32)), "Mat_InkDark", parent=root, uv_scale=2.0)
    make_mesh("KettleBridge", bm_box(0.46, 0.20, 0.22, (0, 0, 0.08), 0.03), "Mat_Saffron", parent=root, uv_scale=1.5)
    return "PowerUp_PushpakKettle", OUT_PWR_DIR


def build_jumla_springs():
    clear_scene()
    root = make_empty("Root")
    make_mesh("SpringCoil", bm_cyl(0.22, 0.34, 14, 'Z', (0, 0, -0.12)), "Mat_GlowCyan", parent=root, uv_scale=1.8)
    make_mesh("ChappalSole", bm_box(0.36, 0.62, 0.12, (0, 0, 0.10), 0.04), "Mat_Saffron", parent=root, uv_scale=1.8)
    make_mesh("ChappalStrap", bm_box(0.34, 0.24, 0.16, (0, -0.05, 0.22), 0.03), "Mat_HazardYellow", parent=root, uv_scale=1.8)
    return "PowerUp_JumlaSprings", OUT_PWR_DIR


def build_exit_poll_2x():
    clear_scene()
    root = make_empty("Root")
    make_mesh("BadgeDisc", bm_cyl(0.42, 0.12, 16, 'Y', (0, 0, 0)), "Mat_CanopyBlue", parent=root, uv_scale=1.6)
    make_mesh("BadgeRing", bm_cyl(0.46, 0.08, 16, 'Y', (0, 0, 0)), "Mat_GoldCoin", parent=root, uv_scale=1.6)
    make_mesh("Bar1", bm_box(0.42, 0.19, 0.10, (0, 0, 0), 0.02), "Mat_GoldCoin", rot=(0, 0.785, 0), parent=root, uv_scale=1.8)
    make_mesh("Bar2", bm_box(0.42, 0.19, 0.10, (0, 0, 0), 0.02), "Mat_GoldCoin", rot=(0, -0.785, 0), parent=root, uv_scale=1.8)
    return "PowerUp_ExitPoll2x", OUT_PWR_DIR


def build_flying_auto():
    clear_scene()
    root = make_empty("Root")
    make_mesh("AutoHullLower", bm_box(1.16, 1.48, 0.42, (0, 0.30, 0.24), 0.08), "Mat_AutoGreen", parent=root, uv_scale=0.8)
    make_mesh("AutoNoseYellow", bm_box(0.88, 0.68, 0.54, (0, -0.74, 0.32), 0.10), "Mat_HazardYellow", parent=root, uv_scale=0.9)
    make_mesh("AutoCanopy", bm_box(1.12, 1.55, 0.44, (0, 0.22, 0.94), 0.12), "Mat_InkDark", parent=root, uv_scale=0.8)
    for sx in (-0.48, 0.48):
        for sy in (-0.36, 0.86):
            make_mesh(f"AutoStrut_{sx}_{sy}", bm_cyl(0.032, 0.56, 8, 'Z', (sx, sy, 0.58)), "Mat_InkDark", parent=root, uv_scale=1.2)
    make_mesh("AutoWindshield", bm_box(0.82, 0.10, 0.42, (0, 0, 0), 0.03), "Mat_GlowCyan", loc=(0, -0.52, 0.66), rot=(0.22, 0, 0), parent=root, uv_scale=1.0)
    make_mesh("AutoHeadlight", bm_cyl(0.11, 0.10, 12, 'Y', (0, -1.08, 0.45)), "Mat_White", parent=root, uv_scale=1.6)
    for wx, wy in [(0.0, -0.78), (-0.54, 0.65), (0.54, 0.65)]:
        make_mesh(f"Wheel_{wx}_{wy}", bm_cyl(0.20, 0.14, 12, 'X', (wx, wy, 0.04)), "Mat_InkDark", parent=root, uv_scale=1.8)
        make_mesh(f"Thruster_{wx}_{wy}", bm_cyl(0.14, 0.06, 12, 'Z', (wx, wy, -0.06)), "Mat_GlowCyan", parent=root, uv_scale=2.0)
    return "Vehicle_FlyingAuto", OUT_PWR_DIR


def export_fbx(name, out_dir):
    out_path = os.path.join(out_dir, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=False,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        object_types={"EMPTY", "MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
    )
    print("EXPORTED:", out_path)


if __name__ == "__main__":
    builders = [
        build_track_segment, build_station_platform, build_ohe_gantry,
        build_barrier_low, build_barrier_high, build_chai_tapri, build_foot_overbridge, build_km_post, build_sansad_dome,
        build_kursi_coin, build_vote_magnet, build_pushpak_kettle,
        build_jumla_springs, build_exit_poll_2x, build_flying_auto,
    ]
    for fn in builders:
        n, odir = fn()
        export_fbx(n, odir)
    print("ALL ENV & POWERUP ASSETS UV-UNWRAPPED & EXPORTED.")
