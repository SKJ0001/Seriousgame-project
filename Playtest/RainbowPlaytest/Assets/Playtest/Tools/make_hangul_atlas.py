"""오른눈(기계 눈) 한글 글자판.
기호(? - . ' _) + word_map.json에 나온 단어 글자(두 눈 모두) + '모르는 것'용 기호 묶음을 16x16 칸(칸당 64px)에 흰 글자로 그림.
0번 칸은 빈칸. 글자 순서는 <출력>_chars.txt 에 '단어글자|기호묶음' 으로 저장(Unity 스크립트가 읽음). 기호묶음 첫 글자는 '?'.
글꼴: D2Coding Bold (고정폭, 타자기 느낌)
사용: python3 make_hangul_atlas.py <word_map.json> <출력 png>"""
import sys, json, random, unicodedata
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
C, N = 64, 16
font = ImageFont.truetype(str(Path(__file__).resolve().parents[4] / "tools/fonts/D2Coding-Ver1.3.2-20180524.ttc"), 50, index=1)
wm = json.load(open(sys.argv[1], encoding="utf-8"))
# 두 눈(alien 기본 눈 / earth 바꿔 끼운 눈)의 단어 모두. 옛 형식(sea 문자열, word)도 읽음
def words_of(x):
    if isinstance(x, dict): return [x.get("alien", ""), x.get("earth", "")]
    return [x or ""]
words = words_of(wm.get("sea", "")) + [w for e in wm["entries"] for w in (words_of({"alien": e.get("alien", ""), "earth": e.get("earth", "")}) if ("alien" in e or "earth" in e) else [e.get("word", "")])]
words += wm.get("namingCandidates", [])
word_chars = list("-.'_")    # 기호: 윤곽 점선(- . ' _)
for w in words:
    for ch in unicodedata.normalize("NFC", w):
        if ch.strip() and ch not in word_chars: word_chars.append(ch)
# 모르는 것 = 기호가 뒤섞인 모양 (D2Coding에 다 있는 기호만)
# 첫 글자 '?'는 셰이더가 더 자주 고름. '|'는 _chars.txt 구분자라 쓰지 않음
SYMBOLS = "?¿!#%&*~※◇◆○●△▽□■☆★§¤@+=<>/^÷×∴∵∞≠≒♤♧♡◎▣◈⊙∮∫¶†‡≈"
pool = [c for c in SYMBOLS if c not in word_chars]
chars = [" "] + word_chars + pool
img = Image.new("L", (N * C, N * C), 0); d = ImageDraw.Draw(img)
for i, ch in enumerate(chars):
    if i == 0: continue
    x, y = (i % N) * C, (i // N) * C
    l, t, r, b = d.textbbox((0, 0), ch, font=font)
    d.text((x + (C - (r - l)) / 2 - l, y + (C - (b - t)) / 2 - t), ch, fill=255, font=font)
img.save(sys.argv[2])
open(sys.argv[2].rsplit(".", 1)[0] + "_chars.txt", "w", encoding="utf-8").write("".join(word_chars) + "|" + "".join(pool))
print("atlas", img.size, "word chars", "".join(word_chars), "pool", len(pool))
