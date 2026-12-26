# Üç kayıt yeri taslağı (26 Aralık 2026) -> docs/mockups/5d/kayit/*.png
# 'oyun' verilirse: Assets/Resources/MenuSlots.png (0-15 parçalar bit bit, 16 kapı açık, 17 boş) ve MenuBack.png
# Kasetin resmi dış kapıdır: alınan parçalar yuvada yanar. python -B Tools/aseprite/task_5d/esya/kayit_taslak.py
import math, sys
sys.path[:0] = ['Tools/aseprite', 'Tools/aseprite/task_5d', 'Tools/aseprite/task_5d/esya']
import types # menuler bütün eski taslakları çizer; buradan yalnız renk işleri gerekiyor
R = types.ModuleType('menuler'); R.X = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) if isinstance(h, str) else h
R.mix = lambda a, b, t: tuple(int(p + (q - p) * t) for p, q in zip(R.X(a), R.X(b))); R.HUE = dict(r='E8505A', b='4E8CF0', y='F0BC38', g='48C478'); sys.modules['menuler'] = R
import menu_kaset as M
from menu_kaset import T, mix, X, O, W, K, png, yaz, en
REN = dict(M.HUE)
TITLE = M.baslik('CHROMA RUSH'); MASA = M.masa().a; ARK, ON, _ = M.konsol()

def kapi(t, parca, bitti): # koridordaki dış kapı: ortasında dört parçalık yuva
    for j in range(39): t.r(0, j, 74, 1, mix('5A4A44', '3E3434', j / 39))
    [t.r(a, 0, 1, 39, '4A3C3A') for a in range(3, 74, 7)]
    t.r(0, 34, 74, 5, '6A4630'); t.r(0, 34, 74, 1, '2A1C18')
    t.r(12, 0, 50, 36, O); t.r(13, 0, 48, 36, 'B8A890'); t.r(16, 0, 42, 36, O); t.r(17, 0, 40, 36, '4A4672')
    t.r(17, 0, 1, 36, '6A66A0'); t.r(56, 0, 1, 36, '34305A')
    cx, cy = 37, 18
    if bitti:
        for j in range(36): t.r(17, j, 40, 1, mix('FFF8DC', 'FFD884', j / 36))
        for j in range(5): t.r(15 - j, 34 + j, 44 + 2 * j, 1, 'FFE8A8')
        [t.r(17 + a, a // 3, 1, 36 - a // 3, '4A4672' if a % 4 else '34305A') for a in range(9)]
        t.disk(43, 15, 8, 'FFFFFF'); t.disk(43, 15, 6, 'FFF4C0')
        return
    t.disk(cx, cy, 16.6, O); t.disk(cx, cy, 15.6, lambda a, b: 'D8DCE8' if a + b < -6 else 'A4A8BC'); t.disk(cx, cy, 13.4, O)
    for y in range(-13, 14):
        for x in range(-13, 14):
            if math.hypot(x, y) > 12.6 or x == 0 or y == 0: continue
            q = (0 if x < 0 else 1) + (0 if y < 0 else 2); k = REN['rbyg'[q]]
            if parca[q]: t.p(cx + x, cy + y, mix(k, W, .35) if math.hypot(x, y) > 11.4 and x + y < -4 else mix(k, K, .16) if x + y > 8 else k)
            else: t.p(cx + x, cy + y, mix(k, '14121E', .84))

def kaset(no, durum): # durum: None boş, (parçalar, bitti)
    M.HUE['g'] = '8E94A8' if durum else '6C7080'
    def resim(r, i, x, y, w, h):
        if durum: kapi(r, *durum)
        else:
            t = r; t.r(0, 0, 74, 39, 'DCD2BA'); [t.r(0, j, 74, 1, 'C9BEA4') for j in range(8, 39, 8)]
        # sıra numarası: köşede küçük etiket
        r.r(2, 2, 11, 12, O); r.r(3, 3, 9, 10, 'F0E6CC'); no and yaz(lambda u, v: r.p(5 + u, 1 + v, '2C2430'), str(no), 0, 0)
    M.resim = resim
    k = M.kaset(0); M.HUE.update(REN)
    return k

def geri():
    g = T(44, 18); g.r(1, 2, 42, 15, K, .3); g.r(0, 0, 42, 15, O); g.r(1, 1, 40, 13, 'F0E6CC'); g.r(1, 13, 40, 1, 'CDBF9C')
    [g.r(5 + j, 7 - j, 1, 1 + 2 * j, '2C2430') for j in range(4)]; g.r(9, 7, 3, 1, '2C2430')
    return g.a

def sahne(ad, yerler, sec, soru=None):
    a = dict(MASA)
    def koy(px, dx, dy, isik=1):
        for (x, y), v in px.items():
            p = (x + dx, y + dy)
            if v[3] and p in a: a[p] = (*(mix(a[p][:3], tuple(int(c * isik) for c in v[:3]), v[3] / 255)), 255)
    def yazi(s, cx, y, k='2C2430', alfa=1): yaz(lambda u, v: a.__setitem__((cx - en(s) // 2 + u, y + v), (*mix(a[cx - en(s) // 2 + u, y + v][:3], k, alfa), 255)), s, 0, 0)
    koy(TITLE[1], 240 - TITLE[0] // 2, 10); koy(ARK, 0, 186)
    for i, (durum, s) in enumerate(yerler):
        n = len(yerler); x = 188 + round((i - (n - 1) / 2) * 122); y = 66 - 8 * (i == sec); k = kaset(i + 1, durum)
        soluk = s == 'Boş'
        koy({q: (0, 0, 0, 90) for q in k}, x + 5, y + 6 + 5 * (i == sec)); koy(k, x, y, .5 if soluk else 1 if i == sec else .84)
        yazi(s, x + 52, y + 66, alfa=.55 if soluk else 1)
    if yerler and len(yerler) == 3: # geri dönüş: masaya yapışık küçük kâğıt
        koy(geri(), 9, 112); yazi('Geri', 9 + 27, 112)
    koy(ON, 0, 186)
    if soru:
        for p, v in a.items(): a[p] = (*mix(v[:3], '00000C', .45), 255)
        t = T(188, 70); t.r(0, 0, 188, 70, W); t.r(1, 1, 186, 68, '262E86'); t.r(17, 45, 72, 16, W); t.r(99, 45, 72, 16, '383F92'); koy(t.a, 146, 100)
        for j, s in enumerate(soru): yazi(s, 240, 109 + j * 13, W)
        yazi('Hayır', 199, 146, '161A44'); yazi('Evet', 281, 146, W)
    png('docs/mockups/5d/kayit/' + ad + '.png', 1440, 810, {(x * 3 + i, y * 3 + j): v for (x, y), v in a.items() for i in range(3) for j in range(3)})

if 'oyun' in sys.argv:
    kareler = [([n >> i & 1 for i in range(4)], False) for n in range(16)] + [((1, 1, 1, 1), True), None]
    png('Assets/Resources/MenuSlots.png', 104 * 18, 112, {(x + i * 104, y): v for i, d in enumerate(kareler) for (x, y), v in kaset(0, d).items()})
    png('Assets/Resources/MenuBack.png', 44, 18, geri()); sys.exit()

biri = (((1, 0, 0, 0), False), '2 sa 5 dk')
sahne('1_devam_et', [biri, (None, 'Boş'), (None, 'Boş')], 0)
sahne('2_yeni_oyun', [biri, (None, 'Yeni oyun'), (None, 'Yeni oyun')], 1)
sahne('3_dolu_yere_yeni_oyun', [biri, (None, 'Yeni oyun'), (None, 'Yeni oyun')], 0, ('1. kayıt silinecek.', 'Baştan başlansın mı?'))
sahne('4_ilerleyince', [(((1, 1, 0, 0), False), '4 sa 40 dk'), (((1, 1, 1, 1), False), '7 sa 12 dk'), (((1, 1, 1, 1), True), '8 sa 3 dk')], 2)
