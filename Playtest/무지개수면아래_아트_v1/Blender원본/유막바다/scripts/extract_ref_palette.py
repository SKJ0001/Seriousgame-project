"""레퍼런스 사진에서 주요 색 뽑기 (k-평균). 사용: python3 extract_ref_palette.py <레퍼런스 폴더> <출력 폴더>"""
import sys, os, json, colorsys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

REF, OUT = sys.argv[1], sys.argv[2]
NAMES = ["image 2", "image 9", "image 10", "image 3", "image 5"]
px = []
for n in NAMES:
    im = Image.open(os.path.join(REF, n + ".png")).convert("RGB")
    im.thumbnail((220, 220))
    a = np.asarray(im).reshape(-1, 3) / 255.0
    px.append(a)
X = np.concatenate(px)

def kmeans(X, k, it=40, seed=1):
    rng = np.random.default_rng(seed)
    C = X[rng.choice(len(X), k, replace=False)]
    for _ in range(it):
        d = ((X[:, None, :] - C[None]) ** 2).sum(-1); lab = d.argmin(1)
        C = np.array([X[lab == j].mean(0) if (lab == j).any() else C[j] for j in range(k)])
    return C, np.bincount(lab, minlength=k) / len(X)

# 1) 전체(물·하늘 등 바탕색)  2) 채도 높은 픽셀만(기름 무지개 띠 색)
C, share = kmeans(X, 18)
import colorsys as _cs
hls = np.array([_cs.rgb_to_hls(*c) for c in X[::3]])
sel = X[::3][(hls[:, 2] > 0.35) & (hls[:, 1] > 0.18) & (hls[:, 1] < 0.85)]
C2, share2 = kmeans(sel, 10, seed=3)
oil = []
for c, s_ in zip(C2, share2):
    h, l, sat = _cs.rgb_to_hls(*c)
    oil.append(dict(rgb=[round(float(v), 3) for v in c], share=round(float(s_), 4), hue=round(h * 360), light=round(float(l), 3), sat=round(float(sat), 3)))
oil.sort(key=lambda r: r["hue"])
json.dump(oil, open(os.path.join(OUT, "ref_oil_colors.json"), "w"), indent=1)
print("OIL (saturated only):")
for r in oil: print(r)
print("ALL:")
rows = []
for c, s in zip(C, share):
    h, l, sat = colorsys.rgb_to_hls(*c)
    rows.append(dict(rgb=[round(float(v), 3) for v in c], share=round(float(s), 4), hue=round(h * 360), light=round(float(l), 3), sat=round(float(sat), 3)))
rows.sort(key=lambda r: (r["sat"] < 0.22, r["hue"]))
json.dump(rows, open(os.path.join(OUT, "ref_colors.json"), "w"), indent=1)

# 색 견본 그림
font = ImageFont.truetype("/System/Library/Fonts/AppleSDGothicNeo.ttc", 15)
W = 90; img = Image.new("RGB", (W * len(rows), 150), "white"); d = ImageDraw.Draw(img)
for i, r in enumerate(rows):
    col = tuple(int(v * 255) for v in r["rgb"])
    d.rectangle([i * W, 0, i * W + W - 4, 100], fill=col)
    d.text((i * W + 2, 104), f'{r["share"]*100:.1f}%', fill="black", font=font)
    d.text((i * W + 2, 124), f'H{r["hue"]} S{r["sat"]:.2f}', fill="black", font=font)
img.save(os.path.join(OUT, "ref_colors.png"))
img2 = Image.new("RGB", (W * len(oil), 150), "white"); d2 = ImageDraw.Draw(img2)
for i, r in enumerate(oil):
    d2.rectangle([i * W, 0, i * W + W - 4, 100], fill=tuple(int(v * 255) for v in r["rgb"]))
    d2.text((i * W + 2, 104), f'{r["share"]*100:.1f}%', fill="black", font=font)
    d2.text((i * W + 2, 124), f'H{r["hue"]} S{r["sat"]:.2f}', fill="black", font=font)
img2.save(os.path.join(OUT, "ref_oil_colors.png"))
for r in rows: print(r)
