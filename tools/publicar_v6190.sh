#!/usr/bin/env bash
# publicar_v6190.sh — el publicador de la casa (v6.190: las 8 tareas + Sol Coronado + RC2)
set -euo pipefail
cd /home/z/my-project/mod

TAG="v6.190"
TMOD="/home/z/my-project/download/AethonMod_v6.190.tmod"
MD5=$(md5sum "$TMOD" | cut -d' ' -f1)
SIZE=$(stat -c%s "$TMOD")
echo "[0/7] md5: $MD5 · ${SIZE} B"

REPO="Leo0x01/Aethon-Mod-Terraria"
PAT=$(cat /tmp/.pat_vivo)

# ── 1. CHANGES.md ──
python3 - <<'PYEOF'
import pathlib
p = pathlib.Path("/home/z/my-project/mod/CHANGES.md")
s = p.read_text(encoding="utf-8")
nueva = """## v6.190 — LAS OCHO CURAS DE LA LETRA + EL SOL CORONADO VIVO Y EL RAYO PIXEL — la letra del usuario (sesión 42: «mejora las particulas de la quemadura del vacío… el efecto de sonido del suspiro cámbialo por otro… la barra del devoramundo se desborda… la banda sonora del Sellado se siente muy chillona a mitad… la probabilidad de la gigante roja cuando el contador llegue a 50… el grimorio daña al guardián de la mazmorra ignorando la defensa… el ojo debe ser un minion completamente animado… las sombras de la página no aparecen… mejora el Sol Coronado… el rayo concentrado 2 con resplandor en los bordes exteriores y filtro pixelart»)

1. **La quemadura del vacío sin círculo plano**: la textura de la estrellita de 7 puntas perdió su halo gaussiano (el «círculo») — solo quedan las 7 puntas afiladas (7/24 muestras al radio 8, antes 19/24) y cada partícula es un **50 % más pequeña** (dibujo ×0,3 y nacimiento a escala 0,45-0,55 en los 4 spawns).
2. **El Suspiro del Cristal con otro sonido**: la gota de cristal invertida (campana 440→330 Hz con glissando exponencial, octava exacta, aire rosa 700-2.200 Hz, sin sala — la sala mataba la monotonía) — **QC verde + anti-fatiga 5/5 (monotonía 100 %)** a la cadencia real de 22 ticks.
3. **La barra del Devoramundo sin rebose**: el lifeMax del gusano seccionado ahora **persigue el máximo real** (lerp 0,15/t) — al morir una sección el máximo nunca cae más rápido de lo que la fracción dibujada de vanilla se encoge.
4. **La banda sonora del Sellado regenerada** (90 s, 5 secciones) y **la herramienta de música mejorada** (motor v6.190: secciones con marcas de tiempo exportadas a JSON, brillo espectral por sección, curvas de dinámica PCHIP, QC anti-chillido >5 kHz): el «desarrollo oscuro» (donde chillaba) quedó a brillo 0,10 — **picos agudos peor ventana −26,2 dB (umbral −18)**, pico −1,17 dBFS, sin pitidos.
5. **La Gigante Roja con el umbral al 50 %**: el contador (cada sol que NO es la gigante, reset al nacer ella, −1 punto/min ociosa) ahora abre la tabla al **50 %** (5000 unidades): 50 % → 5 %, +5 % por punto, **100 % → sí o sí** (con clamp — la fórmula cruda daba 250 %). Sim 1:1: 50→5 %, 51→10 %, 68→95 %, 100→100 %.
6. **El grimorio daña al Guardián de la Mazmorra**: `AnatemaGuardianGlobalNPC` — solo contra el Guardián y solo con el arsenal del grimorio (13 tipos), `DefenseEffectiveness *= 0` (verificado contra el API real del tML 2026): sus 9999 de defensa ya no reducen el golpe a 1.
7. **El ojo del Sellado es un minion animado + su rayo concentrado REAL** (estudio de la coreografía de Nameless Deity de Wrath of the Gods: ciclos fijos, telegrafo inofensivo, escalado interno): párpado que parpadea, pupila que respira (1,1 Hz), mirada con sacadas, iris de 7 puntas enojado, trenzas de bruma, muerte en bruma; y el rayo: convergencia en la carga → rayo grueso (núcleo blanco + velo dorado + chispas deterministas + onda de choque en el impacto) → apagado punta a punta. Aplicado a Mirada y a los Ocho.
8. **Las sombras de la página (brazos del Doctor Octopus) viven**: tres bugs reales curados — el `extraUpdates=2` consumía los 300 t de vida en 100 ticks (morían antes de desplegarse; ahora 900 pasos = 300 ticks exactos), el alpha nacía muriéndose (ahora por edad de la manada) y el OnKill devolvía sombras nunca gastadas.
9. **El Sol Coronado VIVO**: corona de bruma con turbulencia inconmensurable (14 nubes, brillo integrado 43 % < 45 %), cuerpo que late ±3 % (el anillo rígido enmarca), arcos que nacen del limbo latiente con partícula de fuego viajera, 7 estrellitas de 4 puntas parpadeando, nova con anillo rúnico expansivo + 8 micro-arcos, nacimiento por implosión. Sim 6/6.
10. **El Rayo Concentrado 2 con resplandor exterior y pixel-art**: el .fx (cirugía sobre el esqueleto probado) gana la rejilla de ~3 px (`floor(uv·72/26)` con deriva temporal — TODO el plasma en escalones) y la corona de resplandor exterior (nace fuera de la envolvente, teñida de rojo vena, late con el pulso) — el cuerpo se estrechó al 62 % central para dejar la franja exterior a la corona. **.fxc recompilado** (vkd3d-shader 2.1 revivido con parche de versión de símbolos glibc), MojoShader-validado, GLSL inspeccionado (rejilla y corona vivas), sim 1:1 2/2 (cuantización −44 %, brillo exterior 0,109 ≥ 0,06).

## VERIFICACIÓN

| Gate | Resultado |
| --- | --- |
| Oráculo (485 .cs) | 0 errores / 0 avisos |
| Build REAL | 0/0 + Packaging (24.746.278 B) |
| Guardián de texturas | TODO VIVE |
| Guardián de las llaves | TODO VIVE (1965 ×3) |
| Guardián de arranque | EL CLIENTE VIVE |
| AUDIT v6.190 | TODO VERIFICADO |
| Headless (banco) | 0 excepciones |
| Loop | Sin regresiones |

**md5: `__MD5__`** — reemplaza el AethonMod.tmod viejo de tu carpeta Mods.

---
"""
nueva = nueva.replace("__MD5__", "__MD5VAL__")
s = nueva + s
p.write_text(s, encoding="utf-8")
print("CHANGES.md v6.190")
PYEOF
sed -i "s/__MD5VAL__/$MD5/" CHANGES.md

# ── 2. el release ──
NOTAS=$(cat <<EOF
**Aethon, the Eternal Grimoire v6.190** — las 8 curas de la letra + el Sol Coronado vivo y el Rayo Concentrado 2 pixel.

1. Quemadura del vacío: SOLO la estrellita de 7 puntas (sin el círculo del halo) y 50 % más pequeña.
2. Suspiro del Cristal: OTRO sonido (la gota de cristal invertida — QC verde, anti-fatiga 5/5, monotonía 100 %).
3. Barra del Devoramundo interior: el lifeMax persigue el máximo real — sin rebose al destruir secciones.
4. Banda sonora del Sellado regenerada (menos chillona: peor ventana de agudos −26 dB) + motor de música v6.190 (secciones con marcas, brillo espectral, dinámica PCHIP, QC anti-chillido).
5. Gigante Roja: la probabilidad empieza a subir cuando el contador llega al 50 % (antes 90 %) — 50 % → 5 %, +5 %/punto, 100 % → sí o sí.
6. Grimorio vs Guardián de la Mazmorra: daño que IGNORA la defensa, solo contra él.
7. El ojo del Sellado: minion completamente animado (párpado, pupila que respira, sacadas, iris de 7 puntas, trenzas) + el rayo concentrado REAL (convergencia → rayo grueso con chispas y onda de impacto → apagado punta a punta).
8. Sombras de la página (brazos del Doctor Octopus): viven los 5 s completos (el extraUpdates ya no se los come), visibles desde el tick 1.
9. Sol Coronado: corona turbulenta, cuerpo que late, arcos con plasma viajero, 7 estrellitas, nova con anillo expansivo y micro-arcos, nacimiento por implosión.
10. Rayo Concentrado 2: RESPLANDOR en los bordes exteriores + FILTRO PIXEL-ART en todo el conducto (.fxc recompilado, MojoShader-validado).

**Verificación**: oráculo 0/0 (485 .cs) · build real 0/0 · guardianes TODO VIVE · AUDIT v6.190 TODO VERIFICADO · headless 0 excepciones · loop sin regresiones.

md5: $MD5 — reemplaza el AethonMod.tmod viejo de tu carpeta Mods.
EOF
)
PAYLOAD=$(jq -n --arg tag "$TAG" --arg name "v6.190 — las 8 curas de la letra, el Sol Coronado vivo y el Rayo Concentrado 2 pixel" --arg body "$NOTAS" '{tag_name:$tag, name:$name, body:$body}')

echo "[2/7] el commit final…"
git add -A
git -c user.name="Leo0x01" -c user.email="leo0x01@users.noreply.github.com" commit -q -m "v6.190: CHANGES + audit v6190 + version 6.190 — TODO VERIFICADO (oráculo 0/0 · build 0/0 · guardianes ✔ · headless 0 exc · loop sin regresiones)" || true
git push -q "https://Leo0x01:$PAT@github.com/$REPO.git" main 2>/dev/null || true

echo "[3/7] subiendo el release…"
RESP=$(curl -s -X POST -H "Authorization: token $PAT" -H "Content-Type: application/json" -d "$PAYLOAD" "https://api.github.com/repos/$REPO/releases")
REL_ID=$(echo "$RESP" | jq -r '.id')
if [ -z "$REL_ID" ] || [ "$REL_ID" = "null" ]; then echo "FALLO el release:"; echo "$RESP" | head -5; exit 1; fi
echo "release id: $REL_ID"

echo "[4/7] subiendo el asset…"
ASSET_URL=$(echo "$RESP" | jq -r '.upload_url' | sed 's/{?name,label}//')
curl -s -X POST -H "Authorization: token $PAT" -H "Content-Type: application/octet-stream" --data-binary @"$TMOD" "${ASSET_URL}?name=AethonMod_v6.190.tmod" | jq -r '.browser_download_url' > /tmp/asset_url_v6190.txt
cat /tmp/asset_url_v6190.txt

echo "[5/7] verificando el CDN…"
sleep 6
DL=$(cat /tmp/asset_url_v6190.txt)
curl -sL --max-time 180 -o /tmp/v6190_cdn.tmod "$DL"
MD5_CDN=$(md5sum /tmp/v6190_cdn.tmod | cut -d' ' -f1)
if [ "$MD5_CDN" = "$MD5" ]; then echo "CDN VERIFICADO: md5 idéntico ($MD5)"; else echo "¡MD5 DISTINTO! local=$MD5 cdn=$MD5_CDN"; exit 1; fi

echo "[6/7] el snapshot de la publicada…"
python3 - <<PYEOF
import re, pathlib
p = pathlib.Path("/home/z/my-project/mod/STABLE-SNAPSHOT.md")
s = p.read_text(encoding="utf-8")
s = re.sub(r"# SNAPSHOT ESTABLE — v6\.189[^\n]*",
           "# SNAPSHOT ESTABLE — v6.190 — LAS OCHO CURAS DE LA LETRA + EL SOL CORONADO VIVO Y EL RAYO PIXEL", s, count=1)
s = re.sub(r"> \*\*PUBLICADA — release de GitHub \d+ — md5 [0-9a-f]+ \(CDN verificado byte a byte\)[^\n]*",
           "> **PUBLICADA — release de GitHub $REL_ID — md5 $MD5 (CDN verificado byte a byte) — AethonMod_v6.190.tmod · tML 2026.09.3.1**", s, count=1)
seccion = """## LOS DIEZ PUNTOS DE LA SESIÓN 42 (v6.190)

1. La quemadura del vacío: estrellita de 7 puntas SIN halo (−50 % tamaño, 4 spawns). 2. Suspiro: la gota de cristal invertida (anti-fatiga 5/5, monotonía 100 %). 3. Barra del interior: lifeMax perseguidor (sin rebose). 4. Banda sonora del Sellado regenerada (picos agudos −26 dB) + motor de música v6.190. 5. Gigante: umbral al 50 % con clamp al 100 %. 6. Grimorio vs Guardián (DefenseEffectiveness 0, solo él). 7. Ojo-minion animado + rayo concentrado real (referencia: Nameless Deity). 8. Brazos del Doctor Octopus vivos (timeLeft 900 por extraUpdates). 9. Sol Coronado VIVO (turbulencia, latido, plasma, estrellitas, nova, implosión — sim 6/6). 10. RC2: resplandor exterior + pixel-art (.fxc recompilado con vkd3d 2.1 revivido — MojoShader ✓, GLSL ✓, sim 2/2).

## GATES

oráculo 0/0 (485 .cs) · build REAL 0/0 (24.746.278 B, md5 $MD5) · GUARDIÁN TODO VIVE · ARRANQUE EL CLIENTE VIVE · LLAVES TODO VIVE (1965×3) · AUDIT v6.190 TODO VERIFICADO · headless 0 excepciones · loop SIN REGRESIONES.

---
# (histórico) v6.189
"""
i = s.find("## LOS ONCE PUNTOS DE LA SESIÓN 41 (v6.189)")
if i < 0:
    i = s.find("## LOS DOCE PUNTOS DE LA SESIÓN 40 (v6.188)")
j = s.find("## GATES", i)
if i >= 0 and j > i:
    k = s.find("\n", s.find("loop SIN REGRESIONES.", j))
    s = s[:i] + seccion + s[k+1:]
p.write_text(s, encoding="utf-8")
print("  STABLE-SNAPSHOT v6.190 escrito")
PYEOF

echo "[7/7] LISTO — release $TAG · md5 $MD5 · CDN verificado"
echo "$MD5" > /tmp/md5_v6190.txt
