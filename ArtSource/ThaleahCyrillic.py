"""Build the Russian edition of Thaleah Fat by Rick Hoppmann (CC BY 4.0).
Run with Python and fontTools. One bit is one 64-unit pixel, top row first.
"""
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen

src = Path(__file__).resolve().parent
font = TTFont(src / "ThaleahFat.ttf", recalcTimestamp=False)
cmap = font.getBestCmap().copy()
def register(ch, glyph):
    for table in font['cmap'].tables:
        if table.isUnicode():
            table.cmap[ord(ch)] = glyph

def draw(ch, pattern, top=7):
    pen = TTGlyphPen(None)
    rows = [int(i,16) for i in pattern.split()]
    width = max(rows).bit_length()
    # Contour the union so adjacent pixels share no antialiased seams.
    edges = set()
    for row,bits in enumerate(rows):
        for x in range(width):
            if bits & (1 << (width-1-x)):
                y = top-row
                path = [(x,y),(x+1,y),(x+1,y-1),(x,y-1),(x,y)]
                for a,b in zip(path,path[1:]):
                    if (b,a) in edges: edges.remove((b,a))
                    else: edges.add((a,b))
    while edges:
        start,pt = min(edges)
        edges.remove((start,pt))
        pen.moveTo(tuple(i*64 for i in start))
        prev = start
        while pt != start:
            pen.lineTo(tuple(i*64 for i in pt))
            dx,dy = pt[0]-prev[0],pt[1]-prev[1]
            for u,v in [(dy,-dx),(dx,dy),(-dy,dx)]:
                nxt=(pt[0]+u,pt[1]+v)
                if (pt,nxt) in edges: break
            edges.remove((pt,nxt))
            prev,pt=pt,nxt
        pen.closePath()
    name = 'uni%04X' % ord(ch)
    font['glyf'][name]=pen.glyph()
    font['hmtx'][name]=((width+1)*64,0)
    register(ch,name)
    return name

for a,b in zip('АВЕКМНОРСТХ','ABEKMHOPCTX'):
    for ch in [a,a.lower()]: register(ch,cmap[ord(b)])
for ch,rows in {
    'Б':'7f 60 60 7e 63 63 7e', 'Г':'3f 30 30 30 30 30 30',
    'Д':'7e 66 66 66 66 cc 1ff 183', 'Ё':'36 00 3f 30 30 3e 30 30 3f',
    'Ж':'19b 19b db 7c db 19b 19b', 'З':'7e 03 03 3e 03 03 7e',
    'И':'63 67 6f 7b 73 63 63', 'Й':'1c 00 63 67 6f 7b 73 63 63',
    'Л':'3f 33 33 33 33 33 63', 'П':'7f 63 63 63 63 63 63',
    'У':'63 63 63 3f 03 03 7e', 'Ф':'18 7e db db db 7e 18',
    'Ц':'c6 c6 c6 c6 c6 c6 ff 03', 'Ч':'63 63 63 3f 03 03 03',
    'Ш':'1b3 1b3 1b3 1b3 1b3 1b3 1ff', 'Щ':'366 366 366 366 366 366 3ff 03',
    'Ъ':'f0 30 30 3e 33 33 3e', 'Ы':'183 183 183 1f3 19b 19b 1f3',
    'Ь':'30 30 30 3e 33 33 3e', 'Э':'7e 03 03 3f 03 03 7e',
    'Ю':'19e 1b3 1b3 1f3 1b3 1b3 19e', 'Я':'3f 63 63 3f 1b 33 63',
}.items():
    register(ch.lower(),draw(ch,rows,9 if ch in 'ЁЙ' else 7))
for ch,rows in {
    '·':'0 0 0 3 3', '•':'0 0 6 f f 6','°':'6 9 9 6',
    '×':'0 33 1e c 1e 33','—':'0 0 0 ff','–':'0 0 0 3f','−':'0 0 0 3f',
    '→':'0 08 0c fe 0c 08','∞':'0 0 66 99 99 66','≈':'0 32 4c 0 32 4c',
    '«':'0 1b 36 6c 36 1b','»':'0 6c 36 1b 36 6c','‹':'0 3 6 c 6 3','›':'0 c 6 3 6 c',
    '…':'0 0 0 0 0 db db','„':'0 0 0 0 0 1b 1b 12','“':'1b 1b 12','”':'1b 1b 09',
}.items(): draw(ch,rows)
for record in font['name'].names:
    name = {1:'Thaleah Astra',2:'Regular',3:'Thaleah Astra 1.0',4:'Thaleah Astra',6:'ThaleahAstra'}.get(record.nameID)
    if name: record.string = name.encode(record.getEncoding())
font['OS/2'].ulUnicodeRange1 |= 1<<9
font['OS/2'].ulCodePageRange1 |= 1<<2
font.save(src.parent / 'Assets/_Game/Resources/ThaleahAstra.ttf')
