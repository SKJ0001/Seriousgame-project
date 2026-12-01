"""「무지개 수면 아래」 장면 소품 + 하늘 돔 (Blender 5.3) — 하늘은 image 복사본 2 느낌(보랏빛 하늘 + 분홍 구름, 무지개 없음), 기름 자국은 유막 색 띠 그림을 따름
만드는 것: 하늘 돔 / 잠긴 건물 3종 / 뗏목 / 병 / 부표 / 상자 / 가로등
- 색은 모두 그림(64px 이하, 하늘만 512x256)에 구워 넣음 → 어떤 엔진이든 Unlit/Lit 재질에 그림만 붙이면 됨
- 물에 닿았던 부분에는 유막 바다와 같은 ref2 색 띠로 기름 자국
- 각 소품을 FBX / glb 로 따로 내보냄 + 미리보기
실행: Blender -b -P build_scene_props.py -- <출력 폴더> <유막 색 띠 png>
"""
import sys, os, math
import numpy as np
import bpy, bmesh

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT, RAMP_PNG = ARGS[0], ARGS[1]
TEX = os.path.join(OUT, "tex"); os.makedirs(TEX, exist_ok=True)
rng = np.random.default_rng(5)

# ------------------------------------------------------------ ref2 팔레트
SKY_HORIZON = np.array([0.80, 0.56, 0.92]); SKY_TOP = np.array([0.38, 0.40, 0.92])   # 12-01 쨍하게: 지평선 채도↑   # 지평선 연보라·분홍 → 위 코발트 보라 (image 복사본 2)
CLOUD_DARK = np.array([0.80, 0.42, 0.66]); CLOUD = np.array([0.94, 0.53, 0.70]); CLOUD_LIT = np.array([0.99, 0.76, 0.72])
CONCRETE = [np.array([0.66, 0.66, 0.69]), np.array([0.72, 0.67, 0.67]), np.array([0.60, 0.64, 0.67])]  # image 3 바랜 콘크리트
WINDOW = np.array([0.20, 0.24, 0.29]); WOOD = np.array([0.56, 0.51, 0.47]); ROPE = np.array([0.66, 0.60, 0.54])
PLASTIC = np.array([0.82, 0.87, 0.89]); LABEL = np.array([0.92, 0.66, 0.74])
BUOY = np.array([0.86, 0.58, 0.64]); CRATE = np.array([0.71, 0.67, 0.60]); METAL = np.array([0.52, 0.55, 0.60])
RUST = np.array([0.58, 0.45, 0.40])
# 12-01 왼쪽(마을)·오른쪽(일터) 면
TIN = np.array([0.64, 0.64, 0.69]); TARP_B = np.array([0.46, 0.60, 0.86]); TARP_P = np.array([0.88, 0.56, 0.68])
CLOTHS = [np.array(c) for c in [(0.96, 0.86, 0.62), (0.62, 0.84, 0.86), (0.94, 0.66, 0.74), (0.80, 0.74, 0.94), (0.98, 0.96, 0.92)]]
LAMP = np.array([1.0, 0.86, 0.55]); HULL = np.array([0.62, 0.38, 0.40]); DRUM = np.array([0.32, 0.56, 0.72])
BOOM = np.array([0.98, 0.56, 0.24]); TANKER = np.array([0.30, 0.27, 0.34]); TANKER_LOW = np.array([0.60, 0.30, 0.32])

ramp_img = bpy.data.images.load(RAMP_PNG)
_rw, _rh = ramp_img.size
RAMP = np.array(ramp_img.pixels[:]).reshape(_rh, _rw, 4)[_rh // 2, :, :3]   # 가운데 줄

def ramp(t):
    idx = (np.floor((t % 1.0) * _rw)).astype(int) % _rw
    return RAMP[idx]

def noise(h, w, cells, seed):
    """이음매 없는 부드러운 얼룩 (0~1)"""
    g = np.random.default_rng(seed).random((cells, cells))
    y, x = np.mgrid[0:h, 0:w]; fx = x / w * cells; fy = y / h * cells
    x0 = np.floor(fx).astype(int); y0 = np.floor(fy).astype(int); tx = fx - x0; ty = fy - y0
    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty)
    x1 = (x0 + 1) % cells; y1 = (y0 + 1) % cells; x0 %= cells; y0 %= cells
    a = g[y0, x0] * (1 - tx) + g[y0, x1] * tx; b = g[y1, x0] * (1 - tx) + g[y1, x1] * tx
    return a * (1 - ty) + b * ty

def grime(h, w, seed, amt=0.10):
    n = 0.6 * noise(h, w, 4, seed) + 0.4 * noise(h, w, 8, seed + 1)
    return 1 - amt + 2 * amt * n

def oil_coat(img, line, seed, strength=0.85):
    """그림 아래쪽(v < line)에 ref2 색 띠 기름 자국. 행 0 = 그림 위쪽."""
    h, w, _ = img.shape
    v = 1 - (np.arange(h)[:, None] + 0.5) / h * np.ones((1, w))      # 위=1, 아래=0
    edge = line + (noise(h, w, 6, seed) - 0.5) * 0.12
    m = (v < edge).astype(float)
    t = noise(h, w, 5, seed + 7) * 1.4 + v * 0.8
    col = ramp(t)
    img = img * (1 - m[..., None] * strength) + col * m[..., None] * strength
    # 기름 경계 바로 위 얇은 어두운 띠(물때)
    band = ((v >= edge) & (v < edge + 0.03)).astype(float)
    return img * (1 - 0.25 * band[..., None])

def save(arr, name):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=True)
    rgba = np.ones((h, w, 4), dtype=np.float32); rgba[..., :3] = np.clip(arr, 0, 1)
    img.pixels.foreach_set(rgba[::-1].ravel())
    path = os.path.join(TEX, name + ".png"); img.filepath_raw = path; img.file_format = "PNG"; img.save()
    return path

def fill(h, w, c): return np.ones((h, w, 3)) * c

# ------------------------------------------------------------ 그림 만들기
T = {}
# 하늘 (가로=방위, 세로=높이 -90~+90도). 무지개 없음 / 분홍 뭉게구름(아래는 진한 자홍, 윗면은 살구빛)
H_, W_ = 256, 512
el = (0.5 - (np.arange(H_) + 0.5) / H_) * math.pi            # 행0=위(+90)
az = (np.arange(W_) + 0.5) / W_ * 2 * math.pi
EL, AZ = np.meshgrid(el, az, indexing="ij")
k = np.clip(np.sin(EL), 0, 1) ** 0.45
k = np.floor(k * 12) / 12                                       # 하늘도 12단계로 끊어서 PS1 느낌
sky = SKY_HORIZON * (1 - k[..., None]) + SKY_TOP * k[..., None]
c = noise(H_, W_, 24, 31) * 0.55 + noise(H_, W_, 48, 32) * 0.3 + noise(H_, W_, 96, 33) * 0.15   # 작은 뭉게구름 여러 개
belt = np.clip(np.sin(EL) * 8, 0, 1) * np.clip((0.75 - np.sin(EL)) * 3, 0, 1) * (EL > 0)   # 지평선 바로 위~45도쯤
c = np.clip((c - 0.50) * 4, 0, 1) * belt
lit = np.clip((noise(H_, W_, 48, 34) - 0.45) * 3, 0, 1) * c       # 윗면 밝은 곳
c3 = np.floor(c * 3) / 3; l3 = np.floor(lit * 2) / 2
cloud = CLOUD_DARK * (1 - c3[..., None]) + CLOUD * c3[..., None]
cloud = cloud * (1 - l3[..., None]) + CLOUD_LIT * l3[..., None]
a = (c3 > 0).astype(float) * 0.92
sky = sky * (1 - a[..., None]) + cloud * a[..., None]
sky[EL < 0] = SKY_HORIZON
T["sky"] = save(sky, "sky_512x256")

# 콘크리트 건물 (64x64 = 가로 16m, 세로 16m): 창문 격자 + 얼룩 + 아래쪽 기름 자국
for i, base in enumerate(CONCRETE):
    img = fill(64, 64, base) * grime(64, 64, 40 + i, 0.12)[..., None]
    for fy in range(0, 64, 8):                # 2m마다 한 층
        for fx in range(2, 64, 8):
            img[fy + 2:fy + 6, fx:fx + 4] = WINDOW * (0.9 + 0.2 * rng.random())
        img[fy + 7, :] *= 0.85               # 층 사이 선
    T[f"concrete{i}"] = save(oil_coat(img, 0.10, 50 + i, 0.6), f"concrete_{i}_64")
roof = fill(32, 32, CONCRETE[0] * 0.92) * grime(32, 32, 60, 0.15)[..., None]
T["roof"] = save(roof, "roof_32")
# 나무·밧줄·금속
wood = fill(64, 64, WOOD) * (0.85 + 0.15 * np.sin(np.arange(64)[None, :] * 0.0 + np.arange(64)[:, None] * 0.9 + noise(64, 64, 4, 70) * 6)[..., None]) * grime(64, 64, 71, 0.08)[..., None]
wood[:, ::16] *= 0.7
T["wood"] = save(wood, "wood_64")
rope = fill(32, 32, ROPE) * np.where(((np.arange(32)[:, None] + np.arange(32)[None, :]) % 6) < 3, 1.0, 0.78)[..., None]
T["rope"] = save(rope, "rope_32")
metal = fill(32, 32, METAL) * grime(32, 32, 80, 0.12)[..., None]
rmask = noise(32, 32, 4, 81) > 0.62
metal[rmask] = RUST
T["metal"] = save(oil_coat(metal, 0.12, 82), "metal_32")
# 병: 바랜 플라스틱 + 분홍 라벨 + 아래 기름
bot = fill(64, 64, PLASTIC) * grime(64, 64, 90, 0.05)[..., None]
bot[26:40, :] = LABEL * grime(14, 64, 91, 0.08)[..., None]
bot[30:32, 8:56] = np.array([0.98, 0.95, 0.95])
T["bottle"] = save(oil_coat(bot, 0.42, 92), "bottle_64")
# 부표: 바랜 장밋빛 + 흰 띠 + 아래 기름
buoy = fill(64, 64, BUOY) * grime(64, 64, 100, 0.08)[..., None]
buoy[22:30, :] = np.array([0.93, 0.92, 0.90])
T["buoy"] = save(oil_coat(buoy, 0.45, 101), "buoy_64")
# 상자: 바랜 나무 판자 + 아래 기름
crate = fill(64, 64, CRATE) * grime(64, 64, 110, 0.10)[..., None]
crate[::16, :] *= 0.72; crate[:, ::21] *= 0.8
T["crate"] = save(oil_coat(crate, 0.40, 111), "crate_64")
# 함석: 골진 줄 + 녹
tin = fill(32, 32, TIN) * np.where((np.arange(32)[None, :] % 4) < 2, 1.0, 0.82)[..., None] * grime(32, 32, 120, 0.10)[..., None]
tin[noise(32, 32, 4, 121) > 0.64] = RUST
T["tin"] = save(oil_coat(tin, 0.10, 122, 0.5), "tin_32")
# 방수포 두 색 (주름 그림자)
for k, c in (("tarpB", TARP_B), ("tarpP", TARP_P)):
    t = fill(32, 32, c) * (0.9 + 0.1 * noise(32, 32, 3, 130 + len(k)))[..., None]
    t[:, ::8] *= 0.85
    T[k] = save(t, k + "_32")
# 빨래: 줄무늬 다섯 색
cl = np.zeros((32, 32, 3))
for i, c in enumerate(CLOTHS): cl[:, i * 32 // 5:(i + 1) * 32 // 5 + 1] = c
T["cloth"] = save(cl * grime(32, 32, 140, 0.05)[..., None], "cloth_32")
T["lamp"] = save(fill(16, 16, LAMP), "lamp_16")
# 배 선체: 녹슨 붉은 철 + 아래 기름
hull = fill(64, 64, HULL) * grime(64, 64, 150, 0.14)[..., None]
hull[:, ::16] *= 0.8; hull[noise(64, 64, 6, 151) > 0.66] = RUST
T["hull"] = save(oil_coat(hull, 0.30, 152), "hull_64")
drum = fill(32, 32, DRUM) * grime(32, 32, 160, 0.10)[..., None]
drum[6:8, :] *= 0.7; drum[24:26, :] *= 0.7; drum[noise(32, 32, 4, 161) > 0.68] = RUST
T["drum"] = save(oil_coat(drum, 0.35, 162), "drum_32")
boom = fill(16, 16, BOOM); boom[6:9, :] = np.array([0.98, 0.86, 0.40])
T["boom"] = save(oil_coat(boom, 0.30, 170, 0.6), "boom_16")
# 유조선 잔해: 어두운 선체 + 물가 쪽 붉은 칠 + 녹 줄
tk = fill(64, 64, TANKER) * grime(64, 64, 180, 0.12)[..., None]
tk[40:, :] = TANKER_LOW * grime(24, 64, 181, 0.10)[..., None]
for x in range(3, 64, 7): tk[:, x] *= 0.86
T["tanker"] = save(oil_coat(tk, 0.12, 182), "tanker_64")
print("[Props] textures saved")

# ------------------------------------------------------------ 모델
bpy.ops.wm.read_factory_settings(use_empty=True)

def material(name, tex_path):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(tex_path); t.interpolation = "Closest"
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 1.0; b.inputs["Specular IOR Level"].default_value = 0.0
    return m

def new_obj(name, bm, mats):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    for m in mats: me.materials.append(m)
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o

def box(bm, uvl, cx, cy, z0, sx, sy, sz, uv_mode="unit", mat_side=0, mat_top=0):
    """상자 하나. uv_mode: unit(면마다 0~1) / meters16(가로·세로 16m = 0~1, 바닥 z0 기준)"""
    x0, x1, y0, y1, z1 = cx - sx / 2, cx + sx / 2, cy - sy / 2, cy + sy / 2, z0 + sz
    made = []
    def P(x, y, z):
        v = bm.verts.new((x, y, z)); made.append(v); return v
    faces = [  # (네 꼭짓점, 면 종류)
        ([(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], "side", sx),
        ([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], "side", sy),
        ([(x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1)], "side", sx),
        ([(x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1)], "side", sy),
        ([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], "top", sx),
        ([(x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0)], "bottom", sx)]
    for pts, kind, width in faces:
        f = bm.faces.new([P(*p) for p in pts])
        f.material_index = mat_top if kind != "side" else mat_side
        uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
        if uv_mode == "meters16" and kind == "side":
            uvs = [(0, 0), (width / 16, 0), (width / 16, sz / 16), (0, sz / 16)]
        for loop, uv in zip(f.loops, uvs): loop[uvl].uv = uv
    return made

def turn(bm, verts, deg, axis, cent):
    """방금 만든 점들을 cent 기준으로 axis('X','Y','Z')축 deg도 돌림"""
    from mathutils import Matrix
    bmesh.ops.rotate(bm, verts=verts, cent=cent, matrix=Matrix.Rotation(math.radians(deg), 3, axis))

def lathe(bm, uvl, profile, seg=8, at=(0, 0, 0), mat=0):
    """(반지름, 높이) 목록을 돌려 만든 원통형. u=둘레, v=높이 비율. at = 바닥 중심 위치"""
    hmax = profile[-1][1]; rings = []
    for r, z in profile:
        rings.append([bm.verts.new((at[0] + r * math.cos(2 * math.pi * i / seg), at[1] + r * math.sin(2 * math.pi * i / seg), at[2] + z)) for i in range(seg)])
    for a in range(len(rings) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            f = bm.faces.new((rings[a][i], rings[a][j], rings[a + 1][j], rings[a + 1][i]))
            for loop, uv in zip(f.loops, [(i / seg, profile[a][1] / hmax), ((i + 1) / seg, profile[a][1] / hmax),
                                          ((i + 1) / seg, profile[a + 1][1] / hmax), (i / seg, profile[a + 1][1] / hmax)]):
                loop[uvl].uv = uv
    for ring, v in ((rings[0], 0.0), (rings[-1], 1.0)):
        f = bm.faces.new(ring if v else list(reversed(ring)))
        for loop in f.loops: loop[uvl].uv = (0.5, v)
    allv = set(v for r in rings for v in r)
    if mat:
        for f in bm.faces:
            if all(v in allv for v in f.verts): f.material_index = mat
    return list(allv)

def fresh():
    bm = bmesh.new(); return bm, bm.loops.layers.uv.new("UVMap")

objs = {}
# 하늘 돔 (반지름 1, 안쪽을 봄, 32x16칸)
bm, uvl = fresh(); SEG, RING = 32, 16; V = {}
for r in range(RING + 1):
    e = math.pi / 2 - math.pi * r / RING
    for s in range(SEG + 1):
        a = 2 * math.pi * s / SEG
        V[r, s] = bm.verts.new((math.cos(e) * math.sin(a), math.cos(e) * math.cos(a), math.sin(e)))
for r in range(RING):
    for s in range(SEG):
        f = bm.faces.new((V[r, s], V[r + 1, s], V[r + 1, s + 1], V[r, s + 1]))   # 안쪽을 보도록 감는 방향
        for loop, (rr, ss) in zip(f.loops, [(r, s), (r + 1, s), (r + 1, s + 1), (r, s + 1)]):
            loop[uvl].uv = (ss / SEG, 1 - rr / RING)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
objs["SkyDome"] = new_obj("SkyDome", bm, [material("M_Sky", T["sky"])])

# 잠긴 건물 3종 (물 위로 나온 부분만, 바닥 z=0이 수면)
for i, (w, d, h) in enumerate([(8, 7, 6), (6, 6, 12), (10, 8, 4)]):
    bm, uvl = fresh()
    box(bm, uvl, 0, 0, -1.0, w, d, h + 1.0, "meters16", 0, 1)   # 수면 아래 1m까지
    if i == 1:   # 옥상 난간 하나
        box(bm, uvl, 0, d / 2 - 0.15, h, w, 0.3, 0.8, "meters16", 0, 1)
    objs[f"Building{i}"] = new_obj(f"Building{i}", bm, [material(f"M_Concrete{i}", T[f"concrete{i}"]), material("M_Roof", T["roof"])])

# 뗏목: 판자 6장 + 묶는 밧줄 2줄
bm, uvl = fresh()
for i in range(6):
    box(bm, uvl, -1.25 + i * 0.5, 0, 0.04, 0.44, 3.2, 0.16, "unit", 0, 0)
for y in (-1.2, 1.3):
    box(bm, uvl, 0, y, 0.2, 3.1, 0.12, 0.06, "unit", 1, 1)
objs["Raft"] = new_obj("Raft", bm, [material("M_Wood", T["wood"]), material("M_Rope", T["rope"])])

# 병 (세워진 상태로 모델링, 길이 0.42m)
bm, uvl = fresh()
lathe(bm, uvl, [(0.075, 0), (0.09, 0.03), (0.09, 0.27), (0.06, 0.32), (0.03, 0.35), (0.03, 0.40), (0.035, 0.40), (0.035, 0.43)], 8)
objs["Bottle"] = new_obj("Bottle", bm, [material("M_Bottle", T["bottle"])])

# 부표 (팽이 모양, 지름 0.7m)
bm, uvl = fresh()
lathe(bm, uvl, [(0.0, -0.3), (0.2, -0.22), (0.35, -0.02), (0.33, 0.12), (0.2, 0.25), (0.06, 0.32), (0.0, 0.34)], 8)
objs["Buoy"] = new_obj("Buoy", bm, [material("M_Buoy", T["buoy"])])

# 상자
bm, uvl = fresh(); box(bm, uvl, 0, 0, -0.3, 0.9, 0.7, 0.6, "unit", 0, 0)
objs["Crate"] = new_obj("Crate", bm, [material("M_Crate", T["crate"])])

# 가로등 (물에 반쯤 잠겨 기울어짐은 엔진에서)
bm, uvl = fresh()
lathe(bm, uvl, [(0.12, -1.0), (0.1, 4.0), (0.08, 4.0), (0.08, 4.2)], 6)
box(bm, uvl, 0.35, 0, 4.1, 0.7, 0.08, 0.08, "unit", 0, 0)
box(bm, uvl, 0.7, 0, 3.85, 0.26, 0.2, 0.25, "unit", 0, 0)
objs["LampPost"] = new_obj("LampPost", bm, [material("M_Metal", T["metal"])])

# ---- 왼쪽 면: 사람 사는 쪽 — 물 위로 나온 옥상이 섬이 되고, 그 위·옆에 판잣집과 엮은 뗏목 (한 덩어리, 가로 약 34m)
# 재질: 0 콘크리트 / 1 옥상 / 2 함석 / 3 파란 방수포 / 4 분홍 방수포 / 5 나무 / 6 밧줄 / 7 빨래 / 8 등불
bm, uvl = fresh()
def hut(cx, cy, z0, w, d, h, wall, roof, tilt=12):
    box(bm, uvl, cx, cy, z0, w, d, h, "unit", wall, wall)
    vs = box(bm, uvl, cx, cy, z0 + h, w + 0.5, d + 0.6, 0.12, "unit", roof, roof)   # 한쪽으로 기운 지붕
    turn(bm, vs, tilt, "X", (cx, cy, z0 + h))
box(bm, uvl, -6, 0, -1.0, 12, 9, 2.6, "meters16", 0, 1)          # 옥상 섬 A (수면 위 1.6m)
box(bm, uvl, -6, 4.35, 1.6, 12, 0.3, 0.7, "meters16", 0, 1)       # 난간
box(bm, uvl, 10, 2, -1.0, 8, 7, 4.0, "meters16", 0, 1)            # 옥상 섬 B (조금 높음, 3m)
hut(-9, -1, 1.6, 3.2, 3.0, 2.2, 2, 3); hut(-4.5, 1.5, 1.6, 2.6, 2.4, 2.6, 2, 4, -10); hut(-1.5, -2, 1.6, 2.2, 2.0, 1.9, 5, 3)
hut(9, 1, 3.0, 3.0, 2.6, 2.4, 2, 4); hut(11.5, 3.6, 3.0, 2.0, 2.0, 1.8, 5, 3, -14)
box(bm, uvl, -5, 0, 3.8, 0.12, 0.12, 2.2, "unit", 5, 5)            # 판잣집 위 장대 + 깃발
box(bm, uvl, -4.6, 0, 5.4, 0.8, 0.04, 0.5, "unit", 4, 4)
lathe(bm, uvl, [(0.8, 0), (0.8, 1.6), (0.5, 1.9), (0.0, 2.0)], 8, at=(12, 0, 3.0), mat=2)   # 옥상 물탱크
# 두 섬 사이·바깥쪽 엮은 뗏목 (판자 + 위에 작은 집)
for k, (rx, ry, rot) in enumerate([(2.5, -2.5, 8), (4.8, -4.0, -6), (-14, -3.5, 14), (17, -2.0, -10), (-16.5, 1.5, 4)]):
    vs = []
    for i in range(5): vs += box(bm, uvl, rx - 1.0 + i * 0.5, ry, 0.0, 0.44, 3.0, 0.16, "unit", 5, 5)
    vs += box(bm, uvl, rx, ry - 1.1, 0.16, 2.6, 0.1, 0.06, "unit", 6, 6); vs += box(bm, uvl, rx, ry + 1.1, 0.16, 2.6, 0.1, 0.06, "unit", 6, 6)
    turn(bm, vs, rot, "Z", (rx, ry, 0))
hut(-14, -3.5, 0.16, 1.8, 1.8, 1.5, 3, 4, 8)
box(bm, uvl, 3.7, -3.2, 0.15, 3.2, 0.1, 0.06, "unit", 6, 6)       # 뗏목끼리 잇는 밧줄
box(bm, uvl, 0.2, -3.0, 0.15, 3.0, 0.1, 0.06, "unit", 6, 6)
# 빨랫줄: 장대 두 개 + 줄 + 빨래
for px in (-11.5, -3.0): box(bm, uvl, px, -3.6, 1.6, 0.1, 0.1, 2.0, "unit", 5, 5)
box(bm, uvl, -7.25, -3.6, 3.5, 8.5, 0.03, 0.03, "unit", 6, 6)
for i, cx in enumerate(np.linspace(-10.8, -3.8, 7)):
    box(bm, uvl, cx, -3.6, 3.5 - 0.5 - 0.15 * (i % 3), 0.6 + 0.2 * (i % 2), 0.03, 0.5 + 0.15 * (i % 3), "unit", 7, 7)
# 두 섬을 잇는 등불 줄
for i, t in enumerate(np.linspace(0, 1, 9)):
    x = -0.5 + t * 9.5; z = 3.6 + 1.6 * t - 1.2 * math.sin(math.pi * t)
    box(bm, uvl, x, 0.5, z, 0.22, 0.22, 0.28, "unit", 8, 8)
box(bm, uvl, 4.25, 0.5, 3.4, 9.5, 0.03, 0.03, "unit", 6, 6)
objs["Village"] = new_obj("Village", bm, [material("M_Concrete0", T["concrete0"]), material("M_Roof", T["roof"]), material("M_Tin", T["tin"]),
    material("M_TarpB", T["tarpB"]), material("M_TarpP", T["tarpP"]), material("M_Wood", T["wood"]), material("M_Rope", T["rope"]),
    material("M_Cloth", T["cloth"]), material("M_Lamp", T["lamp"])])

# ---- 오른쪽 면: 일하는 쪽 — 기름 걷는 바지선 (길이 14m)
# 재질: 0 선체 / 1 금속 / 2 드럼통 / 3 파란 방수포 / 4 밧줄
bm, uvl = fresh()
box(bm, uvl, 0, 0, -0.8, 14, 5, 2.0, "unit", 0, 1)                 # 선체 (수면 위 1.2m)
box(bm, uvl, 4.5, 0, 1.2, 3.2, 3.6, 2.4, "unit", 0, 1)             # 조타실
box(bm, uvl, 4.5, 0, 3.6, 3.6, 4.0, 0.15, "unit", 3, 3)            # 조타실 지붕(방수포)
lathe(bm, uvl, [(0.35, 0), (0.35, 3.0), (0.45, 3.1), (0.45, 3.4)], 8, at=(5.4, -1.0, 3.6), mat=1)   # 굴뚝
for k in range(6): lathe(bm, uvl, [(0.3, 0), (0.3, 0.9)], 8, at=(-4.8 + (k % 3) * 0.75, -1.2 + (k // 3) * 0.75, 1.2), mat=2)   # 기름 담은 드럼통
for k in range(4): lathe(bm, uvl, [(0.3, 0), (0.3, 0.9)], 8, at=(-1.6 + (k % 2) * 0.75, 1.0 + (k // 2) * 0.75, 1.2), mat=2)
vs = box(bm, uvl, -6.2, 0, 1.2, 0.25, 0.25, 4.5, "unit", 1, 1)        # 기름 걷는 팔(기운 기둥)
turn(bm, vs, 28, "Y", (-6.2, 0, 1.2))
vs = box(bm, uvl, -9.0, 0, 0.0, 0.3, 5.0, 0.3, "unit", 1, 1)          # 팔 끝 걷개(수면에 닿음)
box(bm, uvl, -7.6, 0, 1.0, 2.8, 0.04, 0.04, "unit", 4, 4)            # 걷개 줄
objs["OilBarge"] = new_obj("OilBarge", bm, [material("M_Hull", T["hull"]), material("M_Metal", T["metal"]), material("M_Drum", T["drum"]),
    material("M_TarpB", T["tarpB"]), material("M_Rope", T["rope"])])

# ---- 오른쪽 면 수평선: 주황 오일펜스 (기름 막는 띠, 길이 약 70m, 완만한 곡선)
bm, uvl = fresh()
for i in range(56):
    t = i / 55; x = -35 + 70 * t; y = 6 * math.sin(math.pi * t)
    vs = box(bm, uvl, x, y, -0.2, 1.1, 0.8, 1.0, "unit", 0, 0)   # 멀리서도 보이게 실제보다 크게(수면 위 0.8m)
    turn(bm, vs, math.degrees(math.atan2(6 * math.pi * math.cos(math.pi * t), 70)), "Z", (x, y, 0))
objs["OilBoom"] = new_obj("OilBoom", bm, [material("M_Boom", T["boom"])])

# ---- 오른쪽 멀리: 기울어 반쯤 잠긴 유조선 잔해 (길이 90m)
bm, uvl = fresh()
vs = box(bm, uvl, 0, 0, -6, 90, 16, 13, "unit", 0, 0)
vs += box(bm, uvl, 34, 0, 7, 12, 12, 9, "unit", 0, 0)                # 선교(뒤쪽 탑)
vs += box(bm, uvl, 36, 0, 16, 3, 3, 4, "unit", 0, 0)
turn(bm, vs, 7, "Y", (0, 0, 0)); turn(bm, vs, -9, "X", (0, 0, 0))     # 뱃머리가 물에 박히고 옆으로 기움
objs["Tanker"] = new_obj("Tanker", bm, [material("M_Tanker", T["tanker"])])

tri = {}
for n, o in objs.items():
    tri[n] = sum(len(p.vertices) - 2 for p in o.data.polygons)
print("[Props] tris", tri, "total", sum(tri.values()))

# ------------------------------------------------------------ 내보내기 (소품마다 따로)
os.makedirs(os.path.join(OUT, "fbx"), exist_ok=True); os.makedirs(os.path.join(OUT, "glb"), exist_ok=True)
for n, o in objs.items():
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "fbx", n + ".fbx"), use_selection=True,
                             bake_space_transform=True, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", path_mode="COPY", embed_textures=False)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, "glb", n + ".glb"), export_format="GLB", use_selection=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "scene_props.blend"))

# ------------------------------------------------------------ 미리보기: 소품을 한 줄로 늘어놓기
layout = {"Raft": (-6, 0, 0), "Bottle": (-3.2, 0, 0), "Buoy": (-2.2, 0, 0.3), "Crate": (-0.8, 0, 0.3),
          "LampPost": (1.2, 0, 1), "Building0": (8, 6, 0), "Building1": (17, 8, 0), "Building2": (27, 6, 0)}
for n, p in layout.items(): objs[n].location = p
for n in ("Village", "OilBarge", "OilBoom", "Tanker"): objs[n].hide_render = True   # 큰 풍경 덩어리는 미리보기에서 뺌(Unity 4면 그림으로 확인)
objs["SkyDome"].scale = (80, 80, 80)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); bpy.context.collection.objects.link(cam)
cam.location = (8, -22, 6); cam.rotation_euler = (math.radians(78), 0, 0); cam.data.lens = 18
sc = bpy.context.scene; sc.camera = cam
sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "FLAT"; sc.display.shading.color_type = "TEXTURE"
sc.render.resolution_x, sc.render.resolution_y = 1280, 540; sc.view_settings.view_transform = "Standard"
sc.render.filepath = os.path.join(OUT, "preview_props.png"); bpy.ops.render.render(write_still=True)
print("[Props] done")
