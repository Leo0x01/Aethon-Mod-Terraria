#!/usr/bin/env python3
"""iconos_buff_32_v6217.py — EL TAMAÑO DE LOS ICONOS DE BUFF (la carta v6.217:
«'Andar Estelar' no tiene el tamaño correcto → corregir; revisar también el
buff de jugadores amigos y NPC no hostiles (Presencia Estelar); los demás
buffs deben tener el tamaño correcto»).

EL MOTIVO (el decompile REAL del tML 2026.09.3.1, Main.DrawBuffIcon —
/tmp/dec/Terraria_Main.cs:57726): el icono del buff se pinta con
    spriteBatch.Draw(value, val2, new Rectangle(0, 0, value.Width, value.Height), ..., 1f, ...)
— escala 1: UN PÍXEL DE LA TEXTURA = UN PÍXEL DE PANTALLA. El estándar de
Terraria es 32x32: el icono de la montura nació a 22x22 (el 69 % — se veía
chico junto a los demás buffs), el del Juicio del Alba a 24x24 y el del
Vástago del Eterno a 30x30.

QUÉ HACE:
  1. AndarEstelarBuff.png (lo comparten Andar Estelar y Presencia Estelar):
     la MISMA receta de la v6.216 (scripts/icono_buff_v6216.py — el velo
     violeta, el núcleo blanco/violeta, la estrella cardinal de 9 puntas, el
     marco dorado de 2 px en los bordes) re-renderizada a 32x32.
  2. JuicioDelAlba.png (24x24) y VastagoDelEternoBuff.png (30x30): son
     sprites sin generador procedural — se re-muestrean ENTEROS a 32x32 con
     VECINO MÁS CERCANO. La medición (scripts/compara_reescalado_v6217.py)
     decidió el filtro: el vecino conserva la paleta EXACTA (53 y 254
     colores), no deja niebla y su vuelta al tamaño original es exacta
     (error 0,01/255); los filtros interpoladores (bilineal, bicúbico,
     Lanczos) inventan 400-800 colores, ablandan 200-300 píxeles del borde y
     Lanczos deja halos de ringing (14 y 44 píxeles de niebla fuera de la
     figura).
  3. Verifica: tamaño, marco, visibilidad y la fidelidad contra el original.

Uso: python3 -I scripts/iconos_buff_32_v6217.py
"""
import math
import pathlib

from PIL import Image, ImageDraw, ImageFilter

RAIZ = pathlib.Path("/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod/Content")
MONTURA = RAIZ / "Mounts/AndarEstelarBuff.png"
RE_MUESTREAR = [RAIZ / "Buffs/JuicioDelAlba.png", RAIZ / "Buffs/VastagoDelEternoBuff.png"]
W = 32          # el estándar de Terraria
W_VIEJO = 22    # el tamaño natal de la receta de la v6.216
K = W / W_VIEJO  # la proporción de la receta
FRAMES_ORO = 2  # los 2 px de dorado del marco (más el canto: 3 px — el peso de la v6.216)

# LA PALETA DE LA CASA (el destello) — la de la v6.216, intacta
NUCLEO = (196, 130, 255)        # el violeta del cuerpo
NUCLEO_CLARO = (255, 252, 244)  # el blanco del corazón
VELO = (110, 60, 180)           # la profundidad
MARCO = (255, 215, 120)         # el dorado del marco (el borde de vanilla)
MARCO_SOMBRA = (150, 100, 40)   # el canto del marco


def estrella(d, cx, cy, r_ext, r_int, puntas, rot, color):
    """La estrella de N puntas como polígono (la de la v6.216)."""
    pts = []
    for i in range(puntas * 2):
        r = r_ext if i % 2 == 0 else r_int
        a = rot + i * math.pi / puntas
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    d.polygon(pts, fill=color, outline=None)


def icono_de_la_montura():
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = (W - 1) / 2.0

    # ══ EL FONDO: el velo violeta (radial suave — un glow pequeño) ══
    velo = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    dv = ImageDraw.Draw(velo)
    for r, alfa in ((10, 90), (8, 120), (6, 160)):
        rr = r * K
        dv.ellipse((c - rr, c - rr, c + rr, c + rr), fill=VELO + (alfa,))
    velo = velo.filter(ImageFilter.GaussianBlur(2.2 * K))
    im.alpha_composite(velo)

    # ══ EL NÚCLEO: el destello (blanco al centro, violeta afuera) ══
    nucleo = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    dn = ImageDraw.Draw(nucleo)
    for r, col, alfa in ((7, NUCLEO, 235), (4, NUCLEO_CLARO, 255)):
        rr = r * K
        dn.ellipse((c - rr, c - rr, c + rr, c + rr), fill=col + (alfa,))
    nucleo = nucleo.filter(ImageFilter.GaussianBlur(0.8 * K))
    im.alpha_composite(nucleo)

    # ══ LA ESTRELLA CARDINAL DE 9 PUNTAS (la marca de la casa) ══
    estrella(d, c, c, 8.2 * K, 3.4 * K, 9, -math.pi / 2, NUCLEO_CLARO + (255,))

    # ══ EL MARCO DORADO EN LOS BORDES — EL PESO DEL DE LA v6.216 ══
    # A 22 px el marco era de 2 px (un onceavo del icono); a 32 px el mismo
    # peso son 2,9 → 3 px: 1 px de canto sombrío + 2 px de dorado.
    d.rectangle((0, 0, W - 1, W - 1), outline=MARCO_SOMBRA + (255,), width=1)
    d.rectangle((1, 1, W - 2, W - 2), outline=MARCO + (255,), width=FRAMES_ORO)
    return im


def re_muestrear(ruta):
    viejo = Image.open(ruta).convert("RGBA")
    if viejo.size == (W, W):
        # ya está al estándar (la corrida es idempotente: re-muestrear dos
        # veces no es lo mismo que una)
        print("%-34s ya está a %dx%d" % (ruta.name, W, W))
        return viejo
    # VECINO MÁS CERCANO: cada píxel del original sigue existiendo, con SU
    # color (nada de bordes ablandados ni halos)
    nuevo = viejo.resize((W, W), Image.NEAREST)
    nuevo.save(ruta)
    # fidelidad: el nuevo, devuelto al tamaño viejo (BOX = el promedio de
    # área) contra el original, en PREMULTIPLICADO (lo que se ve)
    vuelta = nuevo.convert("RGBa").resize(viejo.size, Image.BOX)
    dif = [abs(a - b) for p, q in zip(viejo.convert("RGBa").getdata(), vuelta.getdata()) for a, b in zip(p, q)]
    viejo_b = viejo.getchannel("A").getbbox()
    nuevo_b = nuevo.getchannel("A").getbbox()
    col_v, col_n = len(set(viejo.getdata())), len(set(nuevo.getdata()))
    print("%-34s %dx%d → %dx%d · colores %d → %d · diferencia media al volver: %.2f/255 · bbox %s → %s"
          % (ruta.name, viejo.width, viejo.height, nuevo.width, nuevo.height, col_v, col_n,
             sum(dif) / len(dif), viejo_b, nuevo_b))
    return nuevo


def verificar(ruta, con_marco):
    im = Image.open(ruta).convert("RGBA")
    w, h = im.size
    px = im.load()
    visibles = sum(1 for y in range(h) for x in range(w) if px[x, y][3] > 0)
    marca = "%-34s %dx%d · visible %d/%d" % (ruta.name, w, h, visibles, w * h)
    ok = (w, h) == (W, W)
    if con_marco:
        # el marco: TODO el borde opaco, el canto sombrío por fuera y el dorado por dentro
        canto = all(px[x, 0] == MARCO_SOMBRA + (255,) and px[x, h - 1] == MARCO_SOMBRA + (255,)
                    for x in range(w)) and all(
            px[0, y] == MARCO_SOMBRA + (255,) and px[w - 1, y] == MARCO_SOMBRA + (255,)
            for y in range(h))
        dorado = all(px[x, yy] == MARCO + (255,) and px[x, h - 1 - yy] == MARCO + (255,)
                     for x in range(1, w - 1) for yy in range(1, 1 + FRAMES_ORO)) and all(
            px[yy, y] == MARCO + (255,) and px[w - 1 - yy, y] == MARCO + (255,)
            for y in range(1, h - 1) for yy in range(1, 1 + FRAMES_ORO))
        # la estrella blanca existe en el interior (píxeles del blanco del corazón)
        blancos = sum(1 for y in range(2, h - 2) for x in range(2, w - 2)
                      if px[x, y][:3] == NUCLEO_CLARO and px[x, y][3] == 255)
        # simetría del símbolo: el centro de masas del blanco cae en el centro
        xs = [x for y in range(2, h - 2) for x in range(2, w - 2) if px[x, y][:3] == NUCLEO_CLARO]
        ys = [y for y in range(2, h - 2) for x in range(2, w - 2) if px[x, y][:3] == NUCLEO_CLARO]
        # la herencia del 22×22: TODO visible (el velo cubre el interior) y un
        # núcleo opaco del 50-65 % (la v6.216: 100 % visible · 59 % opaco)
        opacos = sum(1 for y in range(h) for x in range(w) if px[x, y][3] >= 250)
        marca += " · canto %s · dorado %s · blancos %d (centro %.2f, %.2f) · opaco %.0f %%" % (
            "OK" if canto else "FALLA", "OK" if dorado else "FALLA", blancos, sum(xs) / len(xs), sum(ys) / len(ys),
            100 * opacos / (w * h))
        ok = ok and visibles == w * h and canto and dorado and blancos > 0
    print(marca + ("" if ok else "   <-- FALLA"))
    return ok


todo_ok = True
nuevo = icono_de_la_montura()
nuevo.save(MONTURA)
print("AndarEstelarBuff.png — la receta de la v6.216 re-renderizada a %dx%d" % (W, W))
todo_ok &= verificar(MONTURA, con_marco=True)
for ruta in RE_MUESTREAR:
    re_muestrear(ruta)
    todo_ok &= verificar(ruta, con_marco=False)
print("RESULTADO: " + ("los tres iconos a %dx%d" % (W, W) if todo_ok else "HAY FALLAS"))
raise SystemExit(0 if todo_ok else 1)
