# LA GALERÍA PIXELFX DE LA SFORJA — v6.204

> La carta: «investiga y mejora la herramienta SForja del proyecto, usa
> https://github.com/patch-gg/pixelfx para mejorar la SForja, quiero que
> uses todos los recursos por completo, no te saltes nada y también
> investiga por fuera; pixelfx cuenta con 244 efectos los cuales deben
> todos entrar en la herramienta SForja, para mejorar aún más todo el arte
> del proyecto más adelante».

## Qué hay ahora

Los **244 efectos de pixelfx viven DENTRO de la SForja**, enteros y sin
pérdida: el core real de pixelfx (vendido íntegro en `tools/pixelfx_v6204/`,
diff contra upstream = 0 diferencias) hace el render, y la SForja lo
orquesta, lo viste con las paletas de la casa y lo exporta al formato de
tModLoader.

```
python3 tools/sforja.py efectos --buscar frost       # el catálogo (244, buscable)
python3 tools/sforja.py pixelfx --id shadow/eclipse --paleta vacio --gif
python3 tools/sforja.py pixelfx --categoria shadow    # una categoría entera
python3 tools/sforja.py pixelfx --todos               # LOS 244
python3 tools/sforja.py actuar --id melee/sword-slash # el move actuado
```

Cada efecto horneado produce:

| Archivo | Qué es |
|---|---|
| `<nombre>_tira.png` | LA TIRA VERTICAL de tModLoader (1 columna × N frames, `Main.projFrames`) |
| `<nombre>_Glow.png` | LA MÁSCARA DE GLOW (el búfer de luz de pixelfx — tML la dibuja a brillo) |
| `<nombre>_hoja.png` + `.json` | El spritesheet cuadrado + JSON estilo Aseprite (Phaser/Godot/Unity) |
| `<nombre>.gif` | La vista previa (`--gif`), fondo de la casa |
| `manifiesto_sforja.json` | frames · fps · loop · pivote · **hitbox sugerida** · **act** (el timing del muñeco: wind-up → hit-stop con freeze · shake · push → recuperación — dato puro para cinemáticas y telegraphs) |

## Las piezas

- **`tools/pixelfx_v6204/`** — pixelfx vendido ÍNTEGRO: los 244 efectos
  (`src/fx/<categoría>/<efecto>.js`), los 20 `_lib` compartidos, el core de
  15 módulos (el painter de doble búfer color/luz, el simulador de
  partículas a 120 Hz, el rig 3D del muñeco, las 27 rampas PAL), docs
  (AUTHORING.md — el contrato de autoría; CATALOG.md), la skill de Claude
  Code, las tools de node, LICENSE y NOTICE. Solo se añadió:
  `sforja_bridge.mjs` (el puente) y `catalogo_sforja.json` (el caché del
  catálogo).
- **`tools/pixelfx_v6204/sforja_bridge.mjs`** — el puente node: carga el
  efecto real, renderiza sus frames y los escribe con **ALFA RECTO**
  (Porter-Duff Over normalizado: `oa = a + da·(1-a)`, RGB dividido por el
  alfa de salida). Es el fix del **issue #4 de pixelfx** (su exportador
  escribe RGB premultiplicado y el glow sale oscuro en Aseprite/Godot/
  Unity — 78 % de los píxeles de un frame de antorcha). El búfer de luz
  se emite aparte como máscara de glow.
- **`tools/sforja_pixelfx.py`** — la galería Python: catálogo (busca por
  id/nombre/tags/descripción), hornear (uno · categoría · los 244), las
  paletas de la casa, el QA automático, el GIF, el manifiesto.
- **`tools/sforja.py`** — los comandos nuevos: `efectos` · `pixelfx` ·
  `actuar` (todo lo demás queda intacto: sol · proyectil · fondo · alma y
  el repertorio heredado de la Superforja).
- **`tools/verifica_sforja_v6204.py`** — el verificador independiente.
- **`tools/lamina_galeria_v6204.py`** — la lámina de contactos de los 244.

## Las paletas de la casa (rampas hue-shift)

`vacio` (el violeta del vacío — la firma) · `oro` (el veredicto) · `carmin`
(las runas letales) · `hielo` (el suspiro del cristal) · `sombra` (la
página del jefe) · `bruma` (la cinemática de muerte) · `fuego` ·
`grimorio`. La rampa que se pasa se re-muestrea sola a la longitud que el
efecto espera (la lección del `fit()` de pixelfx): la entrada es libre,
el efecto indexa por posición.

## El QA automático (la lección del issue #4, aplicada a nosotros)

Cada tira horneada se re-abre y se comprueba: el tamaño es exacto, ningún
frame está vacío (salvo el final natural de un one-shot), y **cada frame
se compara píxel a píxel contra el render oficial de pixelfx**: los
píxeles sin luz deben ser IDÉNTICOS, y los píxeles con luz solo pueden
diferir por el glow añadido. Durante la hornada este contra-chequeo cazó
(y corrigió) un bug propio del puente: leía `frame.color` (RGBA ya
compuesto) en vez de `frame.raw` (el búfer uint32 puro) — los colores
salían desplazados y el QA lo paró antes de entregar nada.

## La hornada completa (la verificación)

**LOS 244/244 HORNEADOS · 0 fallos** — `python3 -I
tools/verifica_sforja_v6204.py <raíz>`:

- 22 045 frames en total; 141 063 519 píxeles de glow.
- Las 21 categorías: arcane 12 · critters 12 · explosions 12 · fire 12 ·
  holy 10 · ice 10 · impacts 11 · lightning 11 · melee 12 · moves 12 ·
  nature 13 · pickups 11 · projectiles 13 · scifi 12 · shadow 12 ·
  spawn 10 · status 13 · transitions 10 · ui 12 · water 12 · weather 12.
- Cada tira: tamaño exacto, JSON Aseprite con sus N frames, meta.pixelfx
  con id/loop/pivote/act.
- La lámina de contactos (244 miniaturas) pasó la visión: categorías
  distinguibles, sin miniaturas rotas; las más oscuras son efectos
  oscuros por naturaleza (el QA numérico confirma que ninguna tira está
  vacía).

## La investigación (de dónde sale todo esto)

**pixelfx** (patch-gg, MIT, 11.3k ★): 244 efectos como código — cada uno
un archivo JS que dibuja en DOS búferes (color y luz aditiva), sin
imágenes. Nació el 30-oct-2026 con 299 efectos y se RECORTÓ a 244 por
calidad (reconstruyeron cada efecto al estándar de los VFX de Hugo
Duprez). Dos tipos: puros (`draw(p, t, o)` — loops sin costura, la
función del tiempo) y simulados (`create(o)` — partículas reales a
120 Hz fijos). Determinismo total: todo RNG con semilla.

**Las lecciones adoptadas**:
1. *El doble búfer color/luz* — ya vivía en la casa desde v6.121; ahora
   con la máscara de glow exportada de verdad.
2. *El fix del issue #4* — alfa recto al exportar (arriba).
3. *Las rampas con hue-shift y `fit()`* — la entrada es libre, el efecto
   indexa por posición; jamás interpolar entre pasos (la luz funde, el
   color ELIGE).
4. *Bayer 4×4 solo para alfa/fades* — los volúmenes translúcidos (humo,
   nubes) se pintan translúcidos de verdad; «jamás un checkerboard como
   humo» (su quality bar).
5. *El zoo de partículas tipadas* (spark/mote/streak/flake/vapour/dust/
   smoke/fire/brand/grit/ember/star + bits + lights + blazes) con física
   común y ramps de enfriamiento — la referencia para los VFX del mod.
6. *La coreografía en fases* — anticipación → release (frame hero 1-2
   frames) → propagación → hold → rotura → decaimiento largo.
7. *Los acts como dato puro* — wind-up/snap/hit-stop/reacción: encaja
   directo en las cinemáticas y telegraphs del Sellado (el manifiesto
   los lleva).
8. *El método de autoría* (Hugo Duprez, operacionalizado por su skill):
   borradores múltiples → contact sheets (así «ve» el agente) → juzgar
   como pixel artist cabreado → mínimo 3 rondas. Ya es la práctica de la
   casa; ahora con la lámina de los 244 de referencia.

**El ecosistema alrededor** (verificado): los ports comunitarios (Godot
en GDScript puro; Unity horneando sprites premultiplicados + shader `One
OneMinusSrcAlpha`), rectpack/MaxRects para atlas densos, Lospec (AAP-64,
Endesga-64) como canon de hue-shift, y la wiki de tModLoader para la
convención exacta de tiras verticales + `_Glow.png`.

## Lo que NO es

- No toca el contenido del mod: ningún sprite del juego cambió en esta
  versión — es la herramienta para «mejorar todo el arte más adelante»
  (la carta lo dice: «por ahora es solo mejorar SForja»).
- No borra nada: el repertorio completo de la SForja/Superforja queda
  intacto (los 27 efectos del alma, las recetas de proyectiles, soles,
  fondos, la cadena).
