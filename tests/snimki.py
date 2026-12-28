# Подрежда снимките от NUMPAD_PROBA=snimki в еднакви картини 1440x900 (16:10, както ги показва сайтът) и прави файловете с надписите.
# python tests/snimki.py <папка с 01-*.png ... 12-*.png> <изходна папка>
import glob, json, os, sys
from PIL import Image, ImageDraw, ImageFilter
src, out = sys.argv[1], sys.argv[2]
W, H = 1440, 900
CODES = 'bg en de fr es it pt pt-BR nl pl cs hu ro ru el tr sv ja ko zh-CN id'.split()
caps = {}
cur = None
for l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'snimki.txt'), encoding='utf-8'):
    l = l.rstrip('\n')
    if l.startswith('['): cur = l[1:-1]; caps[cur] = {}
    elif '=' in l: k, v = l.split('=', 1); caps[cur][k] = v
os.makedirs(out, exist_ok=True)
files = sorted(glob.glob(os.path.join(src, '??-*.png')))
assert len(files) == 12, len(files)
shots, tr = [], {c: {} for c in CODES}
for f in files:
    name = os.path.basename(f)[3:-4]; c = caps[name]
    assert set(c) == set(CODES), (name, set(CODES) ^ set(c))
    im = Image.open(f).convert('RGB')
    k = min(1300 / im.width, 780 / im.height, 1.0)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    bg = Image.linear_gradient('L').resize((W, H))
    bg = Image.composite(Image.new('RGB', (W, H), '#8fa6bf'), Image.new('RGB', (W, H), '#c9d6e3'), bg)
    x, y = (W - im.width) // 2, (H - im.height) // 2
    m = Image.new('L', im.size, 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, im.width - 1, im.height - 1), 12, fill=255)
    sh = Image.new('L', (W, H), 0); sh.paste(m.point(lambda v: v * 110 // 255), (x, y + 10))
    bg.paste(Image.new('RGB', (W, H), '#0b1520'), (0, 0), sh.filter(ImageFilter.GaussianBlur(18)))
    bg.paste(im, (x, y), m)
    fn = 'numpad-%s-en.webp' % name
    bg.save(os.path.join(out, fn), quality=90, method=6)
    shots.append(dict({'src': '/images/numpad/' + fn, 'w': W, 'h': H}, **{q: c[q] for q in CODES}))
    for q in CODES: tr[q][c['en']] = c[q]
json.dump(shots, open(os.path.join(out, 'shots.json'), 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=2)
json.dump(tr, open(os.path.join(out, 'nadpisi-po-ezik.json'), 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=2)
print(len(shots), 'pictures')
