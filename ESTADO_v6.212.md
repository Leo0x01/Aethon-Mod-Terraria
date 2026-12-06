# ESTADO DE LA v6.212 — LAS ENTREGAS DIRECTAS + LA SEGUNDA VOZ DEL RECUERDO + LA FLOR

Fecha: 2026-12-06 · Repositorio: `Leo0x01/Aethon-Mod-Terraria` (rama `main`)

## LO QUE PIDIÓ LA CARTA Y QUÉ SE HIZO

| # | Lo que pidió la carta | Estado |
|---|---|---|
| 1 | «al parecer hay un error» (client.log) | **HECHO** — DivideByZero curado |
| 2 | Sentencia del Amanecer al jugador al entrar al mundo | **HECHO** |
| 3 | Andar Estelar al entrar al mundo | **HECHO** |
| 4 | Andar Estelar tras derrotar a Aethon Sellado | **HECHO** |
| 5 | Mejorar y cambiar TODOS los efectos de sonido de Aethon Recuerdos | **HECHO** — 13/13 nuevos |
| 6 | El rayo concentrado de Recuerdos debe PERSEGUIR al jugador (girar siempre hacia él) | **HECHO** |
| 7 | Un destello que cubra toda la base donde nace el rayo | **HECHO** |
| 8 | El destello final todavía tiene rectángulos planos — buscarlos y eliminarlos | **HECHO** |
| 9 | Sellado: el mismo rayo concentrado del grimorio (NO tocar el grimorio) + giro más lento | **HECHO** |
| 10 | El arma nueva del video de Facebook/Instagram (el mismo video) | **HECHO** con advertencia |

## 1. EL ERROR DEL client.log (v6.212)

```
System.DivideByZeroException: Attempted to divide by zero.
   at ...RecursosMirada.MuestrearRuido(...) in MiradaDelEterno.cs:line 722
   at ...MiradaRayoProj.VerticeCuerpo(...) in MiradaDelEterno.cs:line 510
   at ...HazLib.Dibujar(...) in HazLib.cs:line 380
   at ...JefeMiradaCieloProj.PreDraw(...) in JefeHacesProjectiles.cs:line 1079
```

**La causa**: LA REJILLA DEL CIELO de Recuerdos (`JefeMiradaCieloProj` — doce haces verticales
y horizontales) dibuja sus haces con las LEYES DEL ARMA La Mirada del Eterno
(`MiradaRayoProj.VerticeCuerpo` lee el ruido dendrítico en RAM). Si el jugador NUNCA usó
el arma, `RecursosMirada.AsegurarCargado()` nunca corrió: `_ruidoAncho = 0` y el `% w` del
sampler dividía por cero. (Los otros bloques del archivo ya llamaban al guard — este no.)

**La cura (doble)**:
- `JefeMiradaCieloProj.PreDraw` ahora llama `AsegurarCargado()` ANTES de abrir el lote:
  sin recursos, la rejilla no dibuja sus haces (las marcas del telégrafo ya tenían su guard).
- `MuestrearRuido` quedó blindado: si el ruido no está cargado (0×0), devuelve gris medio
  (0,5) — el mismo paracaídas del `GetData` roto. JAMÁS un `% 0`.

## 2. LAS ENTREGAS DIRECTAS (TestingPlayer.OnEnterWorld + el botín)

- **La Sentencia del Amanecer** y **el Andar Estelar** nacen en el inventario al ENTRAR AL
  MUNDO (el patrón del Faro del Eclipse y el Sol Coronado): una por jugador si no la lleva,
  con su anuncio en pantalla («La Sentencia del Amanecer firma tu entrada al mundo…» /
  «La estrella cardinal de 9 puntas desciende a tu inventario…»).
- **El botín de Sellado**: al morir el dios (el estallido de la nube en `Muerte()`), el
  Andar Estelar cae para el héroe (`NPC.target` — QuickSpawnItem con la fuente de botín).
- La localización quedó limpia: un bloque por idioma (había quedado un duplicado generado
  automáticamente por tML en en-US y uno en la sección equivocada — purgados).

## 3. LA SEGUNDA VOZ DEL RECUERDO — 13 sonidos reescritos (13/13 OK)

`tools/sonidos_recuerdos_v6212.py` — todas las recetas NUEVAS (la v6.210 era la primera
voz; esta es la segunda), con la puerta de calidad de la casa al 100 % (sin tonos puros
sostenidos, picos −14…−6 dB, techo −8 dB, actos verificados en la envolvente, hoja de
espectrogramas OK):

| Sonido | La firma nueva |
|---|---|
| Nace | LA LUZ SE AHOGA (el coro entra fuerte y decae) mientras LA SOMBRA CRECE (sierra 44 Hz FM) + EL TRINO ESTELAR en 1,70 + EL RUGIDO DOBLE (garganta 52 Hz + campana quebrada 330→240) + la ceniza |
| Carga | EL CONTEO DE CRISTAL: tres pulsos de vidrio que se ACORTAN (0,16→0,11→0,07 s) + sub-grave 36 Hz + destello doble en quinta |
| Embole | EL PENDORCHO: arranque seco de presión (el pisotón) + whoosh 1600→320 + ESTELA METÁLICA que barre 2400→6000 |
| Ráfaga | LOS TRES LATIGAZOS DE TINTA: cada uno con SU chasquido (4 ms de agudos) + cola 1400→260; el tercero ARRASTRA |
| Lanza | EL VIDRIO QUE GIRA: vibrato de 6 Hz cada vez más ancho sobre 500→1800 + EL CHOQUE DE CRISTAL en octava descendente |
| Explosión | EL ESTALLIDO QUE RESPIRA: boom 58→34 + LA SEGUNDA JADEADA (t = 0,45: vuelve a hincharse) + tres dientes de sierra (esquirlas) |
| Fase | LA PÁGINA QUE SE ARRANCA: dos rasgados + EL GOLPE (sierra 38 + 19 Hz) + EL TRINO INVERTIDO (la fase nueva naciendo) + campana rota |
| Telégrafo | EL TIC DE RELOJERÍA: TIC (madera+metal 980 Hz con resonancia) y TAC (medio tono grave) |
| Muerte | EL ÚLTIMO RECUERDO: caída 1200→90 + EL INVENTARIO (cinco campanillas pasando lista — una por fase) + DOS SUSPIROS + la última nota de 29 Hz |
| Rayo | LA SENTENCIA: TRES ESCALONES de carga 300→1500 + EL DISPARO DE DOBLE HOJA (fundamental + quinta desafilada 2400→600) + EL VEREDICTO (golpe 52 + campana 104) |
| Orbe | EL CORAZÓN QUE LATE: tum-TUM (masa 64→40 con intervalo cardíaco) + ping doble en el cristal |
| Fusión | EL ENCAJE: dos senos 98 y 103 Hz que CONVERGEN A 100 (literal — el batido de fusión se oye cerrarse) + EL ESTALLIDO BLANCO (masa 26 + rosa + trino) |
| Onda | EL UUOMP DE DOS PULMONES: ida 230→112→52 y VUELTA más grave (170→88→42) + golpecito metálico 2 kHz |

## 4. EL RAYO DE RECUERDOS PERSEGUIDOR + EL DESTELLO DE LA BASE

- **Persecución** (la carta: «mientras lanza el rayo este debe girar siempre en la direccion
  del jugador»): `JefeRC2Proj` mantiene la persecución TODA la vida del láser (antes se
  soltaba al 70 %), con tope de giro 0,030 rad/t (≈1,7°/t — se esquiva CORRIENDO). El
  barrido cosmético baja de ±1,5 a ±0,55 rad: el dominante es la persecución.
- **El destello de la base** (la carta: «en el lugar donde nace el rayo debes colocar un
  destello que cubra toda la base»): la boca del cono ARDE con UNA FLOR DE LUZ — tres
  estrellas limpias apiladas (grande al eje del rayo ×2,6 del ancho de la base, mediana
  girando al compás, corazón blanco) — TODO encolado en VFXCore (nada de spriteBatch
  directo con el lote del juego).

## 5. EL DESTELLO FINAL SIN RECTÁNGULOS

**La caza**: la FASE 1.5 y el `EstiloMuerteFinal` del proyectil ya estaban limpios (todo
HazLib + estrellas desde la v6.210). El rectángulo restante estaba en la MUERTE del jefe
(`AethonBossDibujo`, el «10. LA MUERTE: EL ESTALLIDO FINAL»): **DOS `LumenLib.Bloom`
gigantes** (1000+3800·fp y 680+3000·fp px — ¡hasta 4.800!) — a esa escala el degradado
radial del glow SE PLANCHA contra el corte del quad y el borde recto queda expuesto
(exactamente el mal de las barras de la v6.210, peor).

**La cura**: la GRAN EXPLOSIÓN DE LUZ ahora son TRES `LumenLib.Flare` apilados — el
destello de 4 puntas de la casa (cruz principal + diagonal blanca + punto caliente):
la estrella maestra (núcleo), la corona dorada GIRANDO al compás de la muerte y el
corazón blanco. Cero bordes rectos, más grande y más cinematográfico.

## 6. EL RC2 DE SELLADO — MÁS LENTO (y el grimorio INTACTO)

- La carta: «ademas a aethon sellado debes darle el mismo rayo concentrado que usa el
  grimorio del eterno, por cierto no toques para nada al grimorio del eterno, asi que
  arreglar el rayo concentrado que tiene aethon sellado». **El look YA es el del
  grimorio** (desde la v6.210 usa el mismo shader de plasma, `ColorConjuro`, los soles
  rúnicos y la corona de `RayoConcentradoDelDiosProjectile` — el archivo del arma NO se
  tocó en esta versión).
- **El giro más lento** (la carta: «hacer que se mueva un poco mas lento para que al
  jugador le de tiempo escapar, reduce su velocidad de giro»):
  - El BARRIDO pasa de ±1,8 a ±1,0 rad.
  - La VELOCIDAD del barrido baja a la mitad: `cos(π·dentro)` en vez de `cos(2π·dentro)`
    — el viaje de ida y vuelta ocupa TODO el láser (antes media onda ya cerraba el viaje).
  - La PERSECUCIÓN de la mira baja de 0,012 a 0,008 (gira hacia el jugador más despacio).

## 7. EL ARMA NUEVA — «LA FLOR DEL RECUERDO»

**El video**: los dos enlaces (Facebook reel 2553562695123636 e Instagram DgbfaNQOBNI)
son el mismo: **«Flower Animation 📌» de codewithayansh** (4,6 mil vistas · un short de
#programming #coding #design #uianimation — una flor animada por código, con comentarios
pidiendo el código). **Advertencia honesta**: los FOTOGRAMAS están bloqueados sin sesión
(solo se pudieron leer los metadatos: título, autor, hashtags, reacciones) — la animación
se interpretó del CONCEPTO del video (una flor que florece, hecha por código).

**El arma** (`Content/Weapons/Cosmic/FlorDelRecuerdo.cs` — mago · 90 de daño · 12 maná ·
auto-reuso): al usarse, LA FLOR FLORECE DONDE APUNTAS — la animación en cuatro actos:
1. **EL BOTÓN** (0-20 t): la perla de luz cerrada cae suave al punto.
2. **EL FLORECIMIENTO** (20-34 t): SEIS PÉTALOS se abren GIRANDO en espiral (cada pétalo
   rota 0,9 rad mientras se aleja del centro — el florecimiento del video), hojas de luz
   rosas y doradas (los colores del Recuerdo) con SU filo brillante y SU punta.
3. **LA FLOR ABIERTA** (34-70 t): la corola RESPIRA (los pétalos oscilan al compás), el
   corazón blanco late y suelta POLLEN de estrellitas doradas.
4. **EL ESTALLIDO** (70 t): los seis pétalos se vuelven CUCHILLAS (proyectiles que giran
   sobre sí mismos, persiguen suave y atraviesan 3 enemigos) + ocho esquirlas del corazón.

TODO el dibujo encolado en VFXCore (la casa: cero spriteBatch directo, cero texturas
planas). Receta: 30 esencias del eterno + 20 estrellas caídas + 12 esporas de jungla +
8 almas de luz, en la biblioteca.

## 8. VERIFICACIÓN

- **Compilación**: 0 errores / 0 avisos (gate del build v6.212).
- **Sonidos**: 13/13 OK en la puerta de calidad de la casa (tonos puros, agudos, picos,
  actos en la envolvente, clics, fundidos) + hoja de espectrogramas verificada.
- **Arnés**: la pelea Sellado en servidor dedicado (el informe en `download/v6.212/`).
- **Lo que NO se puede verificar aquí**: cómo SUENAN los 13 efectos y cómo SE VE la flor
  y el destello de la base en el cliente de verdad (nadie puede oír/ver el juego en este
  sandbox) — la verificación es espectral y de servidor.

## 9. ARCHIVOS DE LA v6.212 EN download/

- `v6.212/AethonMod_v6.212.tmod` — el mod compilado.
- `v6.212/hoja_sonidos_recuerdos_v6212.png` — los espectrogramas de los 13 sonidos nuevos.
- `v6.212/sonidos_recuerdos_v6212.json` — las fichas de QC de cada sonido.
- Los informes del arnés y el build.
