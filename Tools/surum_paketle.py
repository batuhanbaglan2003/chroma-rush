# itch.io'ya yüklenecek zip'leri Builds/ altına yazar: Windows, web, Mac, Linux.
# Windows'ta alınan Mac ve Linux sürümünde çalıştırma izni kaybolur; burada zip'in içine yazılır.
# python -B Tools/surum_paketle.py windows web mac linux
import os, sys, zipfile
KAYNAK = {'windows': ('Builds/Windows', 'Chroma Rush/'), 'web': ('Builds/Web', ''), 'mac': ('Builds/Mac', ''), 'linux': ('Builds/Linux', 'ChromaRush/')}
MACHO = (b'\xcf\xfa\xed\xfe', b'\xca\xfe\xba\xbe', b'\x7fELF')
for ad in sys.argv[1:]:
    kok, on = KAYNAK[ad]; hedef = f'Builds/ChromaRush_{ad}.zip'; say = 0
    with zipfile.ZipFile(hedef + '.yeni', 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for d, alt, dosyalar in os.walk(kok):
            alt[:] = [a for a in alt if 'DontShipIt' not in a and 'DoNotShip' not in a]
            for f in dosyalar:
                yol = os.path.join(d, f); veri = open(yol, 'rb').read()
                i = zipfile.ZipInfo(on + os.path.relpath(yol, kok).replace(os.sep, '/'), (2026, 1, 1, 0, 0, 0)); i.create_system = 3
                i.external_attr = (0o100755 if veri[:4] in MACHO else 0o100644) << 16; i.compress_type = zipfile.ZIP_DEFLATED
                z.writestr(i, veri); say += 1
    os.replace(hedef + '.yeni', hedef); print(hedef, say, 'dosya', os.path.getsize(hedef) // 1048576, 'MB')
