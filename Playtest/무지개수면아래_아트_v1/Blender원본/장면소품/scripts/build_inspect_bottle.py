"""「무지개 수면 아래」 살펴보기(인스펙트)용 페트병 — 세상에 떠 있는 병보다 자세한 모델 (Blender 5.3)
- 500ml 페트병 실제 크기(높이 약 21.5cm): 꽃잎 모양 바닥, 잡는 홈 2줄, 라벨, 어깨, 목 고리, 톱니 뚜껑, 찌그러진 자국 하나
- 그림은 128px(뚜껑 64px)로 PS1 느낌 유지: 바랜 플라스틱, 찢긴 분홍 라벨, 아래쪽 무지개 기름 얼룩과 흘러내린 자국, 긁힘
- FBX / glb / .blend + 미리보기
실행: Blender -b -P build_inspect_bottle.py -- <출력 폴더(장면에셋)> <유막 색 띠 png>
"""
import sys, os, math
import numpy as np
import bpy, bmesh

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT, RAMP_PNG = ARGS[0], ARGS[1]
TEX = os.path.join(OUT, "tex"); os.makedirs(TEX, exist_ok=True)

ramp_img = bpy.data.images.load(RAMP_PNG)
_rw, _rh = ramp_img.size
RAMP = np.array(ramp_img.pixels[:]).reshape(_rh, _rw, 4)[_rh // 2, :, :3]
def ramp(t): return RAMP[(np.floor((t % 1.0) * _rw)).astype(int) % _rw]

def noise(h, w, cells, seed, cy=None):
    cy = cy or cells
    g = np.random.default_rng(seed).random((cy, cells))
    y, x = np.mgrid[0:h, 0:w]; fx = x / w * cells; fy = y / h * cy
    x0 = np.floor(fx).astype(int); y0 = np.floor(fy).astype(int); tx = fx - x0; ty = fy - y0
    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty)
    x1 = (x0 + 1) % cells; y1 = (y0 + 1) % cy; x0 %= cells; y0 %= cy
    a = g[y0, x0] * (1 - tx) + g[y0, x1] * tx; b = g[y1, x0] * (1 - tx) + g[y1, x1] * tx
    return a * (1 - ty) + b * ty

def save(arr, name):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=True)
    rgba = np.ones((h, w, 4), dtype=np.float32); rgba[..., :3] = np.clip(arr, 0, 1)
    img.pixels.foreach_set(rgba[::-1].ravel())
    path = os.path.join(TEX, name + ".png"); img.filepath_raw = path; img.file_format = "PNG"; img.save()
    return path

# ------------------------------------------------------------ 모양 (반지름 m, 높이 m)
H = 0.198   # 몸통 끝(목) 높이. 뚜껑은 따로
PROFILE = [(0.0, 0.0), (0.016, 0.0), (0.025, 0.004), (0.031, 0.012), (0.033, 0.022),    # 꽃잎 바닥
           (0.033, 0.048), (0.0305, 0.053), (0.033, 0.058),                                 # 잡는 홈 1
           (0.033, 0.072), (0.0305, 0.077), (0.033, 0.082),                                 # 잡는 홈 2
           (0.033, 0.090), (0.033, 0.115), (0.033, 0.142),                                  # 라벨 구간
           (0.0315, 0.152), (0.027, 0.166), (0.020, 0.178), (0.0140, 0.187),                # 어깨
           (0.0140, 0.189), (0.0175, 0.190), (0.0175, 0.193), (0.0140, 0.194), (0.0135, H)] # 목 고리
SEG = 20
LABEL_Z = (0.090, 0.142)

def radius(r, z, th):
    if z < 0.016: r *= 1 + 0.10 * math.cos(5 * th) * (1 - z / 0.016)               # 꽃잎 바닥 다섯 갈래
    d = ((th - 1.1 + math.pi) % (2 * math.pi) - math.pi)                               # 찌그러진 자국(라벨 아래쪽 옆구리)
    r *= 1 - 0.22 * math.exp(-(d * d / 0.10 + (z - 0.100) ** 2 / 0.00025))
    return r

bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(name, path):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(path); t.interpolation = "Closest"
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.6; return m

# ------------------------------------------------------------ 그림: 몸통 (가로 = 둘레, 세로 = 높이 / H, 행0 = 위)
N = 128
v = 1 - (np.arange(N)[:, None] + 0.5) / N * np.ones((1, N))      # 위=1 아래=0
u = (np.arange(N)[None, :] + 0.5) / N * np.ones((N, 1))
z = v * H
PLASTIC = np.array([0.80, 0.90, 0.93])
body = PLASTIC * (0.92 + 0.08 * noise(N, N, 8, 3))[..., None]
body *= (0.86 + 0.14 * np.cos(2 * math.pi * (u - 0.12)) ** 2)[..., None]               # 둘레 따라 투명한 플라스틱 밝기 차
body[np.abs(u - 0.12) < 0.025] = np.array([0.97, 0.99, 1.0])                            # 세로 하이라이트 한 줄
for rz in (0.053, 0.077, 0.152, 0.166):                                                 # 홈·어깨 선
    body[np.abs(z - rz) < 0.0016] *= 0.80
# 라벨: 바랜 분홍 + 흰 띠 + 글자 흉내(짧은 막대) + 찢긴 오른쪽 끝
lab = (z > LABEL_Z[0]) & (z < LABEL_Z[1])
tear = 0.80 + 0.06 * noise(N, N, 1, 7, 16)
lab &= u < tear
LABEL = np.array([0.92, 0.62, 0.72])
body[lab] = (LABEL * (0.90 + 0.10 * noise(N, N, 6, 8))[..., None])[lab]
band = lab & (np.abs(z - 0.118) < 0.006); body[band] = np.array([0.98, 0.95, 0.93])
rng = np.random.default_rng(11)
for k in range(9):                                                                     # 글자 흉내
    u0 = 0.08 + k * 0.075; w = 0.02 + 0.03 * rng.random()
    m = lab & (u > u0) & (u < u0 + w) & (np.abs(z - 0.131) < 0.0035)
    body[m] = np.array([0.42, 0.24, 0.36])
for k in range(6):
    u0 = 0.10 + k * 0.10; m = lab & (u > u0) & (u < u0 + 0.06) & (np.abs(z - 0.100) < 0.0018)
    body[m] = np.array([0.55, 0.36, 0.46])
edge = lab & ~((z > LABEL_Z[0] + 0.0015) & (z < LABEL_Z[1] - 0.0015)); body[edge] *= 0.82
# 기름 얼룩: 아래쪽 무지개 띠 + 위로 흘러 올라온 자국(줄무늬), 경계는 들쭉날쭉
line = 0.055 + 0.020 * noise(N, N, 6, 21, 2) + 0.05 * (noise(N, N, 24, 22, 2) > 0.78)
oil = z < line
t = noise(N, N, 5, 23) * 1.6 + z * 18
body[oil] = (ramp(t) * 0.85 + body * 0.15)[oil]
body[(z >= line) & (z < line + 0.003)] *= 0.7                                           # 물때 한 줄
# 긁힘·먼지
for k in range(14):
    uu0, zz0, ln = rng.random(), 0.03 + 0.15 * rng.random(), 0.02 + 0.05 * rng.random()
    m = (np.abs(u - uu0 - (z - zz0) * 0.6) < 0.004) & (np.abs(z - zz0) < ln)
    body[m] *= 1.08
body *= (0.94 + 0.06 * noise(N, N, 16, 31))[..., None]
P_BODY = save(body, "inspect_bottle_128")

# 뚜껑: 바랜 하늘색 + 세로 톱니 줄 + 아래쪽 띠
C = 64
cap = np.ones((C, C, 3)) * np.array([0.52, 0.70, 0.88])
cap[:, ::4] *= 0.72
cap[int(C * 0.78):, :] = np.array([0.46, 0.62, 0.80]); cap[int(C * 0.78):, ::8] *= 0.8
cap *= (0.92 + 0.08 * noise(C, C, 6, 41))[..., None]
P_CAP = save(cap, "inspect_cap_64")

# ------------------------------------------------------------ 몸통 모델 (부드러운 면)
bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap"); rings = []
for r, zz in PROFILE:
    rings.append([bm.verts.new((radius(r, zz, 2 * math.pi * i / SEG) * math.cos(2 * math.pi * i / SEG),
                                radius(r, zz, 2 * math.pi * i / SEG) * math.sin(2 * math.pi * i / SEG), zz)) for i in range(SEG)])
for a in range(len(rings) - 1):
    va, vb = PROFILE[a][1] / H, PROFILE[a + 1][1] / H
    for i in range(SEG):
        j = (i + 1) % SEG
        f = bm.faces.new((rings[a][i], rings[a][j], rings[a + 1][j], rings[a + 1][i]))
        for loop, uv in zip(f.loops, [(i / SEG, va), ((i + 1) / SEG, va), ((i + 1) / SEG, vb), (i / SEG, vb)]): loop[uvl].uv = uv
f = bm.faces.new(list(reversed(rings[0])))
for loop in f.loops: loop[uvl].uv = (0.5, 0.01)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-7)
# ------------------------------------------------------------ 뚜껑 (톱니 = 반지름 번갈아)
CS = 32; CZ0, CZ1 = 0.194, 0.216; cr = []
for zz, rr in ((CZ0, 0.0158), (CZ1 - 0.0015, 0.0158), (CZ1, 0.0148)):
    cr.append([bm.verts.new(((rr - (0.0007 if i % 2 else 0)) * math.cos(2 * math.pi * i / CS),
                             (rr - (0.0007 if i % 2 else 0)) * math.sin(2 * math.pi * i / CS), zz)) for i in range(CS)])
for a in range(2):
    for i in range(CS):
        j = (i + 1) % CS
        f = bm.faces.new((cr[a][i], cr[a][j], cr[a + 1][j], cr[a + 1][i])); f.material_index = 1
        for loop, uv in zip(f.loops, [(i / CS, 1 - a * 0.85), ((i + 1) / CS, 1 - a * 0.85), ((i + 1) / CS, 1 - (a + 1) * 0.5), (i / CS, 1 - (a + 1) * 0.5)]): loop[uvl].uv = uv
f = bm.faces.new(cr[2]); f.material_index = 1
for loop in f.loops: loop[uvl].uv = (0.5, 0.05)
f = bm.faces.new(list(reversed(cr[0]))); f.material_index = 1
for loop in f.loops: loop[uvl].uv = (0.5, 0.9)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("BottleInspect"); bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = p.material_index == 0          # 몸통은 부드럽게, 뚜껑 톱니는 각지게
me.materials.append(mat("M_InspBottle", P_BODY)); me.materials.append(mat("M_InspCap", P_CAP))
o = bpy.data.objects.new("BottleInspect", me); bpy.context.collection.objects.link(o)
print("[Inspect] tris", sum(len(p.vertices) - 2 for p in me.polygons))

os.makedirs(os.path.join(OUT, "fbx"), exist_ok=True); os.makedirs(os.path.join(OUT, "glb"), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "fbx", "BottleInspect.fbx"), use_selection=True, bake_space_transform=True,
                         axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE",
                         path_mode="COPY", embed_textures=False)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, "glb", "BottleInspect.glb"), export_format="GLB", use_selection=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "inspect_bottle.blend"))

# 미리보기: 세 방향
sc = bpy.context.scene
for k, a in enumerate((0, 120, 240)):
    c = o.copy(); c.data = o.data; c.location = (k * 0.09 - 0.09, 0, 0); c.rotation_euler = (0, 0, math.radians(a)); sc.collection.objects.link(c)
o.hide_render = True
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam)
cam.location = (0, -0.55, 0.12); cam.rotation_euler = (math.radians(88), 0, 0); cam.data.lens = 50; sc.camera = cam
sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"
sc.render.resolution_x, sc.render.resolution_y = 900, 600; sc.view_settings.view_transform = "Standard"
sc.render.filepath = os.path.join(OUT, "preview_inspect_bottle.png"); bpy.ops.render.render(write_still=True)
print("[Inspect] done")
