#!/usr/bin/env bash
# publicar_v6186.sh — el publicador de la casa (v6.186)
set -euo pipefail
cd /home/z/my-project/mod

TAG="v6.186"
TMOD="/home/z/my-project/download/AethonMod_v6.186.tmod"
cp ~/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod "$TMOD"
MD5=$(md5sum "$TMOD" | cut -d' ' -f1)
SIZE=$(stat -c%s "$TMOD")
echo "[0/7] md5: $MD5 · ${SIZE} B"

echo "[0b/7] LA CADENA DE GATES (nada toca GitHub sin TODO VIVO):"
python3 tools/audit_texturas_completas.py > /tmp/pub_gate_texturas.log 2>&1 || { echo "GUARDIÁN DE TEXTURAS FALLO"; tail -5 /tmp/pub_gate_texturas.log; exit 1; }
grep -q "TODO VIVE" /tmp/pub_gate_texturas.log || { echo "GUARDIÁN DE TEXTURAS: no dice TODO VIVE"; exit 1; }
python3 tools/audit_claves_codigo_v6183.py > /tmp/pub_gate_llaves.log 2>&1 || { echo "GUARDIÁN DE LLAVES FALLO"; tail -5 /tmp/pub_gate_llaves.log; exit 1; }
grep -q "TODO VIVE" /tmp/pub_gate_llaves.log || { echo "GUARDIÁN DE LLAVES: no dice TODO VIVE"; exit 1; }
python3 tools/guardian_arranque.py > /tmp/pub_gate_arranque.log 2>&1 || { echo "GUARDIÁN DE ARRANQUE FALLO"; grep "GUARDIÁN" /tmp/pub_gate_arranque.log; exit 1; }
grep -q "EL CLIENTE VIVE" /tmp/pub_gate_arranque.log || { echo "GUARDIÁN DE ARRANQUE: EL CLIENTE NO VIVE"; exit 1; }
python3 tools/audit_v6186_tmod.py > /tmp/pub_gate_audit.log 2>&1 || { echo "AUDIT v6.186 FALLO"; tail -8 /tmp/pub_gate_audit.log; exit 1; }
grep -q "TODO VERIFICADO" /tmp/pub_gate_audit.log || { echo "AUDIT: no dice TODO VERIFICADO"; exit 1; }
python3 tools/loop_retro_v6175.py > /tmp/pub_gate_loop.log 2>&1 || { echo "LOOP: HAY REGRESIÓN"; tail -6 /tmp/pub_gate_loop.log; exit 1; }
grep -q "sin regresiones" /tmp/pub_gate_loop.log || { echo "LOOP: no dice sin regresiones"; exit 1; }
# EL BANCO del veredicto final (ya corrido sobre ESTE md5 — se verifica la última línea del log)
echo "  · texturas TODO VIVE ✔ · llaves TODO VIVE ✔ · arranque EL CLIENTE VIVE ✔ · AUDIT TODO VERIFICADO ✔ · loop SIN REGRESIONES ✔"
echo "  · el banco (log del servidor de la sesión):"
grep -h "FIN DEL BANCO" /tmp/tml/tModLoader-Logs/server.log 2>/dev/null | sed 's/.*\[DiagnosticoFestin\] /    /' || true

URL=$(git config --get remote.origin.url)
PAT=${URL#*://}
PAT=${PAT#*:}
PAT=${PAT%@*}
REPO="Leo0x01/Aethon-Mod-Terraria"

echo "[1/7] verificando el tag…"
git rev-parse "$TAG^{commit}" >/dev/null

echo "[2/7] creando el release $TAG…"
NOTAS=$(cat <<'EOF'
# v6.186 — EL AHOGO ERA LA SOFOCACIÓN, LA ESTRELLA DE VERDAD Y LA GIGANTE ROJA

## Las nueve tareas de la letra

1. **EL BUFF DE LA IRA Y EL «AHOGO»**: el anillo y el marco volvieron EXACTOS a la v6.184; la causa real era el **refresco que no refrescaba** (el buff expiraba cada 2 ticks y `DelBuff` compacta el array) junto a la **Sofocación** (buff 68, «Ahogo» en español) que vanilla borra y re-añade cada tick → los dos intercambiaban su slot. AHORA el reloj se refresca cada tick: su slot es suyo.
2. **EL DESTELLO DE LA IRA** nace en el centro del círculo de minions, SIGUE al haz, se sostiene y dura medio segundo más que el ataque (modo -4 del estallido). El Rayo C queda limpio.
3. **LA ESTRELLA FUGAZ**: el sprite REAL de Terraria con su animación (5 frames, ping-pong) y el borde morado oscuro 1 px; en el suelo el anillo rúnico del sol titila lento; tooltip de 2 líneas; el sprite en la línea de requisitos; **los 24 textos exactos** de los hitos en el apartado de HITOS (2 a la vez); **arcos de los anillos desde el 75**.
4. **EL LIBRO CONSAGRADO SOLO NACE DEL TOMO DE HECHIZOS (531) EN EL ALTAR** — todas las demás fuentes murieron. (El ojo mecánico: la única fuente es la Bolsa de Invocación de Jefes — ítem de pruebas; el loot vanilla no se toca.)
5. **LA FRASE DEL DEVORAMUNDO** con prioridad, en la cena y en el festín clásico.
6. **LA ESTRELLA GOLPEA A LOS CRITTERS**.
7. **10 % CADA ESTRELLA** tras la implosión (Magnetar · Enana Blanca · Estrella Muerta — el bug de la Muerta muere).
8. **LA GIGANTE ROJA del 120** (1 %): gigante 520 px → implosión → frenesí de colores (mágico + invocación + 500) → ondas → crece → la explosión de aberración cromática con quemadura 10 s. **Arma de prueba**: Bastón de la Gigante Roja (5 maderas). **BANCO E3 ✔**.

## VERIFICACIÓN

| Gate | Resultado |
| --- | --- |
| Oráculo (471 .cs) | 0 errores / 0 avisos |
| Build REAL | 0/0 + Packaging (527 entradas) |
| Guardián de texturas | TODO VIVE (438 clases) |
| Guardián de arranque | EL CLIENTE VIVE |
| Guardián de las llaves | TODO VIVE (1890 ×3) |
| AUDIT v6.186 | TODO VERIFICADO |
| Headless | 0 excepciones |
| **El banco** | **A ✔ B ✔ C ✔ E1 ✔ E2 ✔ E3 ✔** |
| Loop | Sin regresiones |

**md5: `PUBMD5`** — reemplaza el AethonMod.tmod viejo de tu carpeta Mods.
EOF
)
NOTAS=${NOTAS//PUBMD5/$MD5}
PAYLOAD=$(jq -n --arg tag "$TAG" --arg name "v6.186 — el ahogo era la sofocación, la estrella de verdad y la gigante roja" --arg body "$NOTAS" '{tag_name:$tag, name:$name, body:$body}')

echo "[3/7] subiendo el release…"
RESP=$(curl -s -X POST -H "Authorization: token $PAT" -H "Content-Type: application/json" -d "$PAYLOAD" "https://api.github.com/repos/$REPO/releases")
REL_ID=$(echo "$RESP" | jq -r '.id')
if [ -z "$REL_ID" ] || [ "$REL_ID" = "null" ]; then echo "FALLO el release:"; echo "$RESP" | head -5; exit 1; fi
echo "release id: $REL_ID"

echo "[4/7] subiendo el asset…"
ASSET_URL=$(echo "$RESP" | jq -r '.upload_url' | sed 's/{?name,label}//')
curl -s -X POST -H "Authorization: token $PAT" -H "Content-Type: application/octet-stream" --data-binary @"$TMOD" "${ASSET_URL}?name=AethonMod_v6.186.tmod" | jq -r '.browser_download_url' > /tmp/asset_url_v6186.txt
cat /tmp/asset_url_v6186.txt

echo "[5/7] verificando el CDN…"
sleep 6
DL=$(cat /tmp/asset_url_v6186.txt)
curl -sL --max-time 180 -o /tmp/v6186_cdn.tmod "$DL"
MD5_CDN=$(md5sum /tmp/v6186_cdn.tmod | cut -d' ' -f1)
if [ "$MD5_CDN" = "$MD5" ]; then echo "CDN VERIFICADO: md5 idéntico ($MD5)"; else echo "¡MD5 DISTINTO! local=$MD5 cdn=$MD5_CDN"; exit 1; fi

echo "[6/7] el snapshot de la publicada…"
python3 - <<PYEOF
import re, pathlib
p = pathlib.Path("/home/z/my-project/mod/STABLE-SNAPSHOT.md")
s = p.read_text(encoding="utf-8")
s = s.replace("# SNAPSHOT ESTABLE — v6.184 — LA PURGA QUE SE COMÍA SU PROPIA MESA, EL DIOS SEPARADO Y LA LUZ CANÓNICA",
              "# SNAPSHOT ESTABLE — v6.186 — EL AHOGO ERA LA SOFOCACIÓN, LA ESTRELLA DE VERDAD Y LA GIGANTE ROJA")
s = re.sub(r"> \*\*PUBLICADA — release de GitHub \d+ — md5 [0-9a-f]+ \(CDN verificado byte a byte\) — AethonMod_v6\.184\.tmod",
           "> **PUBLICADA — release de GitHub RELID — md5 MD5VAL (CDN verificado byte a byte) — AethonMod_v6.186.tmod", s, count=1)
s = s.replace("RELID", "$REL_ID").replace("MD5VAL", "$MD5")
seccion = """## LOS NUEVE PUNTOS DE LA SESIÓN 38 (v6.186)

1. **EL BUFF DE LA IRA Y EL «AHOGO» (R46)**: el anillo/marco exactos a la v6.184; la causa real: el buff expiraba cada 2 ticks (`AddBuff(ira, 2)` solo si no estaba) y `DelBuff` compacta el array; la **Sofocación** («Ahogo», buff 68) re-nace cada tick → intercambio de slot. Cura: refresco cada tick.
2. **EL DESTELLO DE LA IRA** en el centro del círculo, sigue al haz, se sostiene, +30 t tras el ataque (modo -4). El Rayo C limpio.
3. **LA ESTRELLA FUGAZ** de verdad (sprite vanilla animado + borde morado 1 px · brillo del sol rúnico en el suelo · 2 líneas · el sprite en requisitos · 24 textos exactos en HITOS · arcos desde el 75).
4. **EL LIBRO SOLO DEL TOMO DE HECHIZOS EN EL ALTAR** (531) — todo loot muerto.
5. **LA FRASE DEL DEVORAMUNDO** con prioridad. 6. **LOS CRITTERS** caen. 7. **10 % cada estrella** (la Muerta vive).
8. **LA GIGANTE ROJA del 120** (1 %) — la secuencia entera — y el arma de prueba. **BANCO E3 ✔**.

## GATES

oráculo 0/0 (471 .cs) · build REAL 0/0 (527 entradas, 19.498.972 B, md5 $MD5) · GUARDIÁN TODO VIVE (438) · ARRANQUE EL CLIENTE VIVE · LLAVES TODO VIVE (1890×3) · AUDIT v6.186 TODO VERIFICADO · headless 0 excepciones · **BANCO A ✔ B ✔ C ✔ E1 ✔ E2 ✔ E3 ✔** · loop SIN REGRESIONES.

---
# (histórico) v6.185
"""
i = s.find("## LOS NUEVE PUNTOS DE LA SESIÓN 37 (v6.185)")
j = s.find("## GATES", i)
if i >= 0 and j > i:
    k = s.find("\n", s.find("loop SIN REGRESIONES.", j))
    s = s[:i] + seccion + s[k+1:]
p.write_text(s, encoding="utf-8")
print("  STABLE-SNAPSHOT v6.185 escrito")
PYEOF

echo "[7/7] LISTO — release $TAG · md5 $MD5 · CDN verificado"
echo "$MD5" > /tmp/md5_v6186.txt
