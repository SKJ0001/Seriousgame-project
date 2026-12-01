"""「무지개 수면 아래」 유막 바다 타일 에셋 (Blender 5.3)
- 유막 그림을 구움: 정지 1장 + 반복 연속 그림 16장(4x4 시트). 가로·세로 이음매 없음, 마지막 장 -> 첫 장도 이어짐
- 48m x 48m 로우폴리 바다 타일 모델(가장자리가 서로 맞물림) + 재질
- FBX / glb / .blend 저장, 미리보기 렌더
실행: Blender -b -P build_oil_sea_asset.py -- <출력 폴더> [팔레트 이름] [preview]
  팔레트: now(기본) / faded / sickly / sicklyB / ref(레퍼런스 사진 색) / ref2(ref 조정, 11월 확정) / vivid(기름띠만 선명) / vividB(밝은 물, 12-01 확정·현재) / vividC(기름 가득) / swirl(밝은 물 + 가는 소용돌이, 어지러워 보류) / abyss / bleached
  preview를 붙이면 에셋은 안 만들고 <출력 폴더>/palette/<이름>.png 미리보기만 저장
"""
import sys, os, math
import numpy as np
import bpy

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT = ARGS[0]
PAL = ARGS[1] if len(ARGS) > 1 else "now"
PREVIEW = "preview" in ARGS
TEX = os.path.join(OUT, "palette", "_tmp_" + PAL) if PREVIEW else os.path.join(OUT, "tex")
os.makedirs(TEX, exist_ok=True)

# ------------------------------------------------------------ 설정 (유막테스트 v5와 같은 색)
N = 512            # 그림 한 장 크기(px) = 바다 48m
TILE_M = 48.0
FRAMES, COLS = 16, 4
BANDS = 16
RAMP = [(0.00, (0.55, 0.88, 1.00)), (0.17, (0.72, 0.66, 1.00)), (0.33, (1.00, 0.56, 0.80)),
        (0.50, (1.00, 0.73, 0.55)), (0.67, (1.00, 0.95, 0.55)), (0.83, (0.66, 1.00, 0.72)),
        (1.00, (0.55, 0.88, 1.00))]
WATER = np.array([0.42, 0.85, 0.93])
RIM = (1, 0.98, 0.95); SKY = (1.0, 0.76, 0.58)

# 기묘한 분위기용 팔레트 후보 (색 띠는 처음=끝 색이어야 반복이 이어짐)
def ring(cols):
    n = len(cols); return [(i / n, c) for i, c in enumerate(cols)] + [(1.0, cols[0])]
PALETTES = {
    "faded": dict(  # 바랜 파스텔: 오래된 사진처럼 채도를 뺌
        RAMP=ring([(0.70,0.80,0.82),(0.76,0.72,0.82),(0.86,0.70,0.74),(0.88,0.80,0.68),(0.86,0.84,0.66),(0.72,0.82,0.72)]),
        WATER=(0.58,0.70,0.72), RIM=(0.95,0.93,0.88), SKY=(0.92,0.86,0.80)),
    "sickly": dict(  # 병든 무지개: 예쁜 색 사이에 멍든 보라·겨자·올리브·석유 청록
        RAMP=ring([(0.20,0.55,0.55),(0.62,0.45,0.62),(0.88,0.55,0.62),(0.85,0.72,0.35),(0.70,0.82,0.30),(0.45,0.55,0.30)]),
        WATER=(0.38,0.55,0.55), RIM=(0.90,0.92,0.75), SKY=(0.92,0.85,0.62)),
    "sicklyB": dict(  # B 수정판: 경계 부드럽게 + 바다 질감
        RAMP=ring([(0.20,0.55,0.55),(0.62,0.45,0.62),(0.88,0.55,0.62),(0.85,0.72,0.35),(0.70,0.82,0.30),(0.45,0.55,0.30)]),
        WATER=(0.38,0.55,0.55), WATER_DARK=(0.22,0.38,0.40), WATER_LIGHT=(0.46,0.62,0.58),
        RIM=(0.90,0.92,0.75), SKY=(0.92,0.85,0.62), SOFT=True, SHEEN=0.12),
    "ref": dict(  # 유막 사진 5장(image 2·9·10·3·5)에서 그대로 뽑은 색 (scripts/extract_ref_palette.py)
        # 무지개 띠: 사진 속 채도 높은 픽셀의 색상별 평균, image 9의 순서(청록→파랑→보라→자홍→분홍→주황→노랑→연두)
        RAMP=ring([(0.254,0.690,0.785),(0.307,0.520,0.772),(0.524,0.224,0.770),(0.666,0.175,0.629),
                   (0.863,0.481,0.548),(0.877,0.734,0.510),(0.760,0.725,0.420),(0.495,0.700,0.437)]),
        # 바다: 사진 속 검푸른 물(짙은 남색~석유 청록)
        WATER=(0.131,0.217,0.287), WATER_DARK=(0.065,0.137,0.194), WATER_LIGHT=(0.172,0.333,0.452),
        # 테두리 광택: 얼음빛 / 하늘: image 3에 비친 흐린 회청색
        RIM=(0.876,0.919,0.948), SKY=(0.680,0.781,0.857), SKY_TOP=(0.673,0.669,0.706), SOFT=True, SHEEN=0.10),
    "ref2": dict(  # ref를 바탕으로 조정: 밝은 핑크 추가, 튀는 보라 -> 라벤더, 자홍 -> 장밋빛, 사이사이 중간색으로 부드럽게
        RAMP=ring([(0.254,0.690,0.785),   # 청록 (ref)
                   (0.300,0.600,0.790),   #  ㄴ 중간
                   (0.360,0.540,0.790),   # 코발트 (ref보다 살짝 밝게)
                   (0.520,0.520,0.800),   # 라벤더 (ref 보라를 파랑·핑크 쪽으로 낮춤)
                   (0.720,0.500,0.760),   # 장밋빛 자홍 (ref 자홍을 부드럽게)
                   (0.900,0.580,0.760),   # 밝은 핑크 (추가)
                   (0.960,0.700,0.740),   # 연분홍 (추가)
                   (0.940,0.770,0.620),   # 살구 (ref)
                   (0.870,0.800,0.540),   # 겨자 노랑 (ref, 살짝 밝게)
                   (0.640,0.780,0.540),   # 연두 (ref)
                   (0.400,0.740,0.700)]), # 청록으로 돌아가는 중간
        WATER=(0.15,0.27,0.34), WATER_DARK=(0.09,0.18,0.24), WATER_LIGHT=(0.22,0.40,0.50),
        RIM=(0.92,0.93,0.96), SKY=(0.72,0.79,0.86), SOFT=True, SHEEN=0.14, BANDS=24),
    "vivid": dict(  # 2026-12-01: 기름띠만 레퍼런스 image 복사본 2의 선명한 색(색상별 평균), 바다는 ref2 그대로
        RAMP=ring([(0.375,0.712,0.890),   # 하늘빛 청록
                   (0.282,0.387,0.864),   # 코발트
                   (0.504,0.379,0.900),   # 보라
                   (0.724,0.369,0.869),   # 자주
                   (0.866,0.402,0.757),   # 자홍
                   (0.937,0.525,0.652),   # 분홍
                   (0.949,0.676,0.573),   # 살구
                   (0.874,0.772,0.506),   # 노랑
                   (0.722,0.805,0.445),   # 연두
                   (0.466,0.776,0.715)]), # 민트
        WATER=(0.15,0.27,0.34), WATER_DARK=(0.09,0.18,0.24), WATER_LIGHT=(0.22,0.40,0.50),
        RIM=(0.96,0.92,0.98), SKY=(0.63,0.50,0.91), SOFT=True, SHEEN=0.10, BANDS=24),
    "vividB": dict(  # 2026-12-01 쨍하게 ①: vivid + 물을 밝은 코발트로(레퍼런스 바다 바탕색), 기름 조금 더, 섞인 뒤 채도 올림. 얼룩·물결 줄은 그대로
        RAMP=None, WATER=(0.26,0.38,0.80), WATER_DARK=(0.18,0.26,0.64), WATER_LIGHT=(0.34,0.50,0.90),
        RIM=(0.98,0.94,1.00), SKY=(0.63,0.50,0.91), SOFT=True, SHEEN=0.16, BANDS=24, COVERAGE=0.82, SAT=1.18),
    "vividC": dict(  # 2026-12-01 쨍하게 ②: 바다 거의 전부 기름(레퍼런스처럼), 틈에만 밝은 코발트 물
        RAMP=None, WATER=(0.26,0.38,0.80), WATER_DARK=(0.20,0.30,0.70), WATER_LIGHT=(0.34,0.50,0.90),
        RIM=(0.98,0.94,1.00), SKY=(0.63,0.50,0.91), SOFT=True, SHEEN=0.30, BANDS=24, COVERAGE=0.97, SAT=1.22),
    "swirl": dict(  # 2026-12-01 보류(어지러움): ②(밝은 물) + 가는 소용돌이 띠 — 색이 여러 번 돌고(CYCLES), 좌표를 더 세게·잘게 비틂
        RAMP=None, WATER=(0.26,0.38,0.80), WATER_DARK=(0.18,0.26,0.64), WATER_LIGHT=(0.34,0.50,0.90),
        RIM=(0.98,0.94,1.00), SKY=(0.63,0.50,0.91), SOFT=True, SHEEN=0.16, BANDS=24, COVERAGE=0.82, SAT=1.18,
        CYCLES=4.0, WARP=0.30, WARP2=0.05, ANIM=0.5),
    "abyss": dict(  # 검은 물 위 무지개: 기름띠는 밝은데 그 틈은 깊고 검은 물
        RAMP=ring([(0.55,0.85,0.95),(0.70,0.64,0.95),(0.95,0.55,0.78),(0.97,0.72,0.55),(0.95,0.92,0.55),(0.64,0.95,0.70)]),
        WATER=(0.05,0.09,0.13), RIM=(0.85,0.85,0.92), SKY=(1.0,0.76,0.58)),
    "bleached": dict(  # 하얗게 바랜 꿈: 거의 흰빛에 독한 분홍 한 줄
        RAMP=ring([(0.95,0.95,0.93),(0.90,0.93,0.98),(0.98,0.90,0.95),(1.00,0.35,0.65),(0.97,0.96,0.90),(0.90,0.97,0.94)]),
        WATER=(0.80,0.86,0.86), RIM=(1,1,1), SKY=(1.0,0.97,0.93)),
}
SOFT, SHEEN = False, 0.0
if PAL in PALETTES:
    _p = PALETTES[PAL]; RAMP = _p["RAMP"] or PALETTES["vivid"]["RAMP"]; WATER = np.array(_p["WATER"]); RIM = _p["RIM"]; SKY = _p["SKY"]
    SOFT = _p.get("SOFT", False); SHEEN = _p.get("SHEEN", 0.0); BANDS = _p.get("BANDS", BANDS)
WATER_DARK = np.array(_p["WATER_DARK"]) if PAL in PALETTES and "WATER_DARK" in _p else WATER * 0.7
WATER_LIGHT = np.array(_p["WATER_LIGHT"]) if PAL in PALETTES and "WATER_LIGHT" in _p else WATER
COVERAGE, OIL_STRENGTH, RIM_STRENGTH, WARP = 0.72, 0.9, 0.5, 0.18
SAT = 1.0   # 섞은 뒤 채도 배율(1 = 그대로)
CYCLES, WARP2, ANIM = 1.3, 0.0, 1.0   # 색 띠가 몇 번 도는지(클수록 가는 띠) / 잔 비틀기 세기 / 움직임 크기(띠가 가늘면 줄여야 안 깜빡임)
if PAL in PALETTES:
    COVERAGE = _p.get("COVERAGE", COVERAGE); SAT = _p.get("SAT", SAT)
    CYCLES = _p.get("CYCLES", CYCLES); WARP = _p.get("WARP", WARP); WARP2 = _p.get("WARP2", WARP2); ANIM = _p.get("ANIM", ANIM)

# ------------------------------------------------------------ 이음매 없는 얼룩 (주기 1)
def lattice(cx, cy, seed):
    return np.random.default_rng(seed).random((cy, cx))

def sample(grid, u, v):
    cy, cx = grid.shape
    x = (u % 1.0) * cx; y = (v % 1.0) * cy
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int)
    fx = x - x0; fy = y - y0
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    x0 %= cx; y0 %= cy; x1 = (x0 + 1) % cx; y1 = (y0 + 1) % cy
    a = grid[y0, x0] * (1 - fx) + grid[y0, x1] * fx
    b = grid[y1, x0] * (1 - fx) + grid[y1, x1] * fx
    return a * (1 - fy) + b * fy

def make_fbm(cx, cy, octaves, seed):
    grids = [lattice(cx * 2**o, cy * 2**o, seed + o) for o in range(octaves)]
    def f(u, v):
        acc = 0; amp = 1; tot = 0
        for g in grids:
            acc = acc + sample(g, u, v) * amp; tot += amp; amp *= 0.5
        return acc / tot
    return f

# 가로로 긴 결(세로 칸 수를 더 많게) — 셰이더의 Stretch 0.45와 비슷
thick_f = make_fbm(3, 7, 4, 7)
warp_f = make_fbm(2, 4, 3, 21)
mask_f = make_fbm(2, 3, 3, 99)
fringe_f = make_fbm(8, 12, 3, 140)   # 경계 들쭉날쭉
tone_f = make_fbm(2, 3, 3, 211)      # 넓은 물빛 얼룩
rip_f = make_fbm(3, 2, 2, 307)       # 물결 줄 휘게
warp2_f = make_fbm(6, 10, 2, 433)    # 잔 소용돌이

uu, vv = np.meshgrid(np.arange(N) / N, np.arange(N) / N)

def ramp_color(t):
    t = (np.floor((t % 1.0) * BANDS) + 0.5) / BANDS
    out = np.zeros(t.shape + (3,))
    for (a, ca), (b, cb) in zip(RAMP, RAMP[1:]):
        m = (t >= a) & (t <= b)
        k = ((t - a) / (b - a)); k = k * k * (3 - 2 * k)
        for c in range(3):
            out[..., c] = np.where(m, ca[c] * (1 - k) + cb[c] * k, out[..., c])
    return out

def norm(x, lo, hi):
    return np.clip((x - lo) / (hi - lo), 0, 1)

# 정규화 범위는 0번 장 기준으로 고정(모든 장 밝기 일치)
_t0 = 0.6 * thick_f(uu, vv) + 0.4 * thick_f(uu * 2, vv * 2)
T_LO, T_HI = np.percentile(_t0, 1), np.percentile(_t0, 99)
_m0 = mask_f(uu, vv); M_LO, M_HI = np.percentile(_m0, 1), np.percentile(_m0, 99)
_n0 = tone_f(uu, vv); TN_LO, TN_HI = np.percentile(_n0, 2), np.percentile(_n0, 98)

def frame(i):
    th = 2 * math.pi * i / FRAMES          # 한 바퀴 돌면 처음으로 -> 반복이 이어짐
    o1 = ANIM * 0.035 * np.array([math.cos(th), math.sin(th)])
    o2 = ANIM * 0.05 * np.array([math.cos(-th + 1.3), math.sin(-th + 1.3)])
    ow = ANIM * 0.02 * np.array([math.cos(th + 2.1), math.sin(th + 2.1)])
    # 소용돌이: 얼룩으로 좌표 비틀기
    wu = warp_f(uu + ow[0], vv + ow[1]) - 0.5
    wv = warp_f(uu + 0.37 + ow[1], vv + 0.61 - ow[0]) - 0.5
    u2 = uu + wu * WARP; v2 = vv + wv * WARP
    if WARP2 > 0:   # 한 번 더 잘게 비틀어 소용돌이 모양
        u2 = u2 + (warp2_f(u2 - ow[1], v2 + ow[0]) - 0.5) * WARP2; v2 = v2 + (warp2_f(u2 + 0.53, v2 + 0.29 + ow[1]) - 0.5) * WARP2
    thick = 0.6 * thick_f(u2 + o1[0], v2 + o1[1]) + 0.4 * thick_f(u2 * 2 + o2[0], v2 * 2 + o2[1])
    thick = norm(thick, T_LO, T_HI)
    oil = ramp_color(thick * CYCLES + 0.15)
    m = norm(mask_f(uu + 0.4 * o1[0], vv + 0.4 * o1[1]), M_LO, M_HI)
    thr = 1 - COVERAGE
    if not SOFT:   # 예전 방식: 경계를 칼같이 자르고 단색 물
        in_oil = (m >= thr).astype(float)
        rim = in_oil - (m >= thr + 0.035).astype(float)
        water = WATER[None, None, :] * (0.94 + 0.06 * thick_f(uu * 2 + 0.5, vv * 2))[..., None]
        col = water * (1 - (in_oil * OIL_STRENGTH)[..., None]) + oil * (in_oil * OIL_STRENGTH)[..., None]
        col = col * (1 - (rim * RIM_STRENGTH)[..., None]) + np.array(RIM) * (rim * RIM_STRENGTH)[..., None]
        return np.clip(col, 0, 1)

    # --- 1) 경계: 들쭉날쭉한 가장자리 + 기름이 점점 옅어지며 번짐(4단계로 끊어서 PS1 느낌)
    m2 = m + (fringe_f(uu + o1[1], vv - o1[0]) - 0.5) * 0.10
    edge = np.clip((m2 - (thr - 0.08)) / 0.14, 0, 1); edge = edge * edge * (3 - 2 * edge)
    thin = np.clip((m2 - thr) / 0.18, 0, 1)                 # 안쪽으로 갈수록 기름이 두꺼움
    amount = np.floor(edge * (0.45 + 0.55 * thin) * 5) / 5 * OIL_STRENGTH
    rim = np.exp(-((m2 - thr) / 0.010) ** 2) * 0.14         # 아주 옅은 광택 한 줄

    # --- 2) 바다: 넓은 물빛 얼룩(5단계) + 가로 물결 줄 + 바다 전체의 옅은 기름기
    tone = np.floor(norm(tone_f(uu, vv), TN_LO, TN_HI) * 5) / 4
    tone = np.clip(tone, 0, 1)
    water = WATER_DARK[None, None, :] * (1 - tone[..., None]) + WATER_LIGHT[None, None, :] * tone[..., None]
    ripple = 0.5 + 0.5 * np.sin(2 * math.pi * (22 * vv + 2.5 * (rip_f(uu, vv) - 0.5) + i / FRAMES))
    crest = np.floor(np.clip((ripple - 0.78) / 0.22, 0, 1) * 3) / 3
    crest = crest * (fringe_f(uu + 0.3, vv * 2 + o2[0]) > 0.5)   # 물결 줄을 군데군데 끊기
    water = water + crest[..., None] * (np.array(RIM) - water) * 0.18
    sheen = ramp_color(thick * 0.7 + 0.45)
    water = water * (1 - SHEEN) + sheen * SHEEN

    col = water * (1 - amount[..., None]) + oil * amount[..., None]
    col = col * (1 - rim[..., None]) + np.array(RIM) * rim[..., None]
    if SAT != 1.0:   # 기름과 물이 섞이며 탁해진 색을 다시 선명하게
        g = col.mean(-1, keepdims=True); col = g + (col - g) * SAT
    return np.clip(col, 0, 1)

def save_png(arr, path):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    rgba = np.ones((h, w, 4), dtype=np.float32); rgba[..., :3] = arr
    img.pixels.foreach_set(rgba[::-1].ravel())     # Blender는 아래쪽 줄부터
    img.filepath_raw = path; img.file_format = "PNG"; img.save()
    return img

frames = [frame(i) for i in range(1 if PREVIEW else FRAMES)]
if PREVIEW:
    save_png(frames[0], os.path.join(TEX, "oil_sea_still_512.png"))
if not PREVIEW:
    rows = FRAMES // COLS
    sheet = np.zeros((N * rows, N * COLS, 3))
    for i, f in enumerate(frames):
        r, c = i // COLS, i % COLS                  # 왼쪽 위부터 오른쪽으로
        sheet[r * N:(r + 1) * N, c * N:(c + 1) * N] = f
    save_png(frames[0], os.path.join(TEX, "oil_sea_still_512.png"))
    save_png(sheet, os.path.join(TEX, "oil_sea_flipbook_4x4_2048.png"))
    # 색 띠도 같이 저장(다른 에셋에 재사용)
    rt = ramp_color(np.tile(np.linspace(0, 1, 256, endpoint=False), (8, 1)))
    save_png(rt, os.path.join(TEX, "oil_ramp_16bands.png"))
print("[OilAsset] textures saved")

# ------------------------------------------------------------ 바다 타일 모델
bpy.ops.wm.read_factory_settings(use_empty=True)
import bmesh
Q = 32                                             # 32x32칸 (1.5m 간격)
bm = bmesh.new(); uv_layer = bm.loops.layers.uv.new("UVMap")
verts = {}
def h(x, z):                                        # 가장자리에서 맞물리는 잔물결(주기 = 타일)
    a = 2 * math.pi / TILE_M
    return 0.06 * math.sin(a * 2 * x) * math.cos(a * 3 * z) + 0.04 * math.sin(a * 5 * (x + z))
for j in range(Q + 1):
    for i in range(Q + 1):
        x = -TILE_M / 2 + TILE_M * i / Q; z = -TILE_M / 2 + TILE_M * j / Q
        verts[i, j] = bm.verts.new((x, z, h(x, z)))     # Blender는 Z가 위
for j in range(Q):
    for i in range(Q):
        f = bm.faces.new((verts[i, j], verts[i + 1, j], verts[i + 1, j + 1], verts[i, j + 1]))
        for loop in f.loops:
            co = loop.vert.co
            loop[uv_layer].uv = ((co.x + TILE_M / 2) / TILE_M, (co.y + TILE_M / 2) / TILE_M)
bmesh.ops.triangulate(bm, faces=bm.faces[:])
me = bpy.data.meshes.new("OilSeaTile"); bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = False
obj = bpy.data.objects.new("OilSeaTile", me); bpy.context.collection.objects.link(obj)

mat = bpy.data.materials.new("M_OilSea"); mat.use_nodes = True
nt = mat.node_tree; bsdf = nt.nodes["Principled BSDF"]
img = bpy.data.images.load(os.path.join(TEX, "oil_sea_still_512.png"))
tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img; tn.interpolation = "Closest"
nt.links.new(tn.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 1.0
bsdf.inputs["Specular IOR Level"].default_value = 0.0
me.materials.append(mat)
tris = len(me.polygons)

# ------------------------------------------------------------ 저장/내보내기
if PREVIEW:   # 팔레트 미리보기: 낮은 1인칭 시점 + 하늘색 배경, 내보내기는 안 함
    for dx in (-1, 0, 1):
        for dz in (0, 1, 2):
            if dx or dz:
                o = obj.copy(); o.location = (dx * TILE_M, dz * TILE_M, 0); bpy.context.collection.objects.link(o)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); bpy.context.collection.objects.link(cam)
    cam.location = (0, -20, 2.2); cam.rotation_euler = (math.radians(82), 0, 0); cam.data.lens = 20
    sc = bpy.context.scene; sc.camera = cam
    sc.world = bpy.data.worlds.new("W"); sc.world.color = SKY
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "FLAT"; sc.display.shading.color_type = "TEXTURE"
    sc.render.resolution_x, sc.render.resolution_y = 960, 540
    sc.view_settings.view_transform = "Standard"
    sc.render.filepath = os.path.join(OUT, "palette", PAL + ".png")
    bpy.ops.render.render(write_still=True)
    print("[OilAsset] preview", PAL); sys.exit(0)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "oil_sea_tile.blend"))
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "oil_sea_tile.fbx"), use_selection=True,
                         bake_space_transform=True, axis_forward="-Z", axis_up="Y",
                         apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE",
                         path_mode="COPY", embed_textures=False)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, "oil_sea_tile.glb"), export_format="GLB", use_selection=True)
print(f"[OilAsset] mesh {tris} tris exported")

# ------------------------------------------------------------ 미리보기: 3x3 타일 (이음매 확인)
for dx in (-1, 0, 1):
    for dz in (-1, 0, 1):
        if dx == 0 and dz == 0: continue
        o = obj.copy(); o.location = (dx * TILE_M, dz * TILE_M, 0); bpy.context.collection.objects.link(o)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); bpy.context.collection.objects.link(cam)
cam.location = (0, -26, 20); cam.rotation_euler = (math.radians(52), 0, 0)
bpy.context.scene.camera = cam; cam.data.lens = 22
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "FLAT"; sc.display.shading.color_type = "TEXTURE"
sc.render.resolution_x, sc.render.resolution_y = 960, 540
sc.view_settings.view_transform = "Standard"
sc.render.filepath = os.path.join(OUT, "preview_3x3_tiles.png")
bpy.ops.render.render(write_still=True)
print("[OilAsset] done")
