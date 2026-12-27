# Bitiş ekranının çizimleri, hazır .aseprite dosyalarından toplanır -> Assets/Resources
#  EndPilot.png: 4 kare 126x100, televizyondaki Bulut: bakar, göz kırpar, el sallar (2)
#  EndArcade.png: 2 kare, salondaki makine: zincirli ve ekranı sönük, açık
# Kullanım (proje kökünden): python -B Tools/aseprite/task_5d/esya/bitis_oyun.py [liste]
import struct, sys, zlib
def png(path, w, h, px):
    raw = b''.join(b'\0' + b''.join(bytes(px.get((x, y), (0, 0, 0, 0))) for x in range(w)) for y in range(h))
    ch = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw)) + ch(b'IEND', b''))
def oku(ad): # {katman: [kare: {(x, y): rgba}]}
    b = open(f'Assets/Art/Aseprite/{ad}.aseprite', 'rb').read(); n = struct.unpack('<H', b[6:8])[0]; o = 128; names = []; R = {}
    for f in range(n):
        size, _, old, _, _, new = struct.unpack('<IHHHHI', b[o:o + 16]); p = o + 16
        for _ in range(new or old):
            cs, ct = struct.unpack('<IH', b[p:p + 6])
            if ct == 0x2004: l = struct.unpack('<H', b[p + 22:p + 24])[0]; names.append(b[p + 24:p + 24 + l].decode()); R[names[-1]] = [{} for _ in range(n)]
            if ct == 0x2005:
                i, x0, y0, _, tip = struct.unpack('<HhhBH', b[p + 6:p + 15])
                if tip == 1: R[names[i]][f] = R[names[i]][struct.unpack('<H', b[p + 22:p + 24])[0]]
                else:
                    w, h = struct.unpack('<HH', b[p + 22:p + 26]); d = b[p + 26:p + cs]; d = zlib.decompress(d) if tip == 2 else d
                    R[names[i]][f] = {(x0 + q % w, y0 + q // w): tuple(d[q * 4:q * 4 + 4]) for q in range(w * h) if d[q * 4 + 3]}
            p += cs
        o += size
    return R
def ust(*ks): # katmanları üst üste
    r = {}
    for k in ks:
        for q, (a, b, c, t) in k.items():
            z = r.get(q, (0, 0, 0, 0)); s = t / 255; r[q] = tuple(int(u * s + v * (1 - s)) for u, v in zip((a, b, c), z)) + (max(t, z[3]),)
    return r
def serit(ad, w, h, ks): png(f'Assets/Resources/{ad}.png', w * len(ks), h, {(x + i * w, y): v for i, k in enumerate(ks) for (x, y), v in k.items() if 0 <= x < w and 0 <= y < h})
if __name__ == '__main__':
    if len(sys.argv) > 1:
        for ad in sys.argv[2:]:
            for k, f in oku(ad).items():
                if f[0]: xs, ys = zip(*f[0]); print(ad, k, min(xs), min(ys), max(xs), max(ys))
        sys.exit()
    ekran = oku('SonEkran'); serit('EndPilot', 126, 100, [ust(ekran['View'][i], ekran['Glass'][0]) for i in (3, 5, 6, 7)])
    ev, z = oku('EvSalon'), oku('EvSalonZincir'); makine = ev['Arcade'][0]
    xs, ys = zip(*makine, *z['Chain'][0]); x0, y0, w, h = min(xs), min(ys), max(xs) - min(xs) + 1, max(ys) - min(ys) + 1
    kes = lambda d: {(x - x0, y - y0): v for (x, y), v in d.items()}
    acik = ust(makine, *[f[0] for k, f in ev.items() if k in ('ArcadeGlow', 'ArcadeScreenGlow')])
    serit('EndArcade', w, h, [kes(ust(acik, z['Dark'][0], z['Chain'][0])), kes(acik)]); print('makine', w, h)
