# ESTADO DE LA v6.210 — LA CARTA DE LOS DOS JEFES Y LA SFORJA

Fecha: 2026-12-06 · Repositorio: `Leo0x01/Aethon-Mod-Terraria` (rama `main`)

## LO QUE PIDE LA CARTA Y QUÉ SE HIZO

| # | Lo que pidió la carta | Estado |
|---|---|---|
| 1 | Volver a la SForja del commit v6.188 y borrar TODO lo de la nueva (las 13 armas y la bolsa incluidos) | **HECHO** |
| 2 | Aethon Sellado: el rayo concentrado del Grimorio del Eterno, aleatorio desde la fase 2, el jefe quieto mientras lo lanza | **HECHO** |
| 3 | Aethon Sellado: quitar las sombras de la página de la vista; convertirlas en la trampa espiral inevitable (2 % de vida máxima por tentáculo, 5 s, el jefe se aleja) | **HECHO** |
| 4 | Aethon Sellado: el ataque que avanza un poco hacia el jugador → quieto + proyectil que lo persigue 3 s (Sellado_Rayo) | **HECHO** |
| 5 | Aethon Sellado: coreografía más agresiva, runas más brillantes, más efectos visuales | **HECHO** |
| 6 | Recuerdos de un pasado lejano: coreografía y ataques NUEVOS combinando las tres referencias | **HECHO** |
| 7 | Recuerdos: quitar las texturas raras de rectángulos de las explosiones (las explosiones se quedan) | **HECHO** |
| 8 | Recuerdos: banda sonora nueva, épica, con varios instrumentos, en bucle, de al menos 3 minutos | **HECHO** |
| 9 | Recuerdos: nuevos efectos de luz y nuevos efectos de sonido | **HECHO** |
| 10 | Investigar efectos especiales y mejoras visuales para Aethon Sellado | **HECHO** (dossier) |

## 1. LA SFORJA VUELVE A LA v6.188 (y las armas y la bolsa MUEREN)

La carta: «la sforja nueva no sirve, mejor regresa a la sforja del commit v6.188 y borra todo lo
de la sforja nueva, no dejes nada que sea de la nueva sforja» + (mensaje posterior) «borrar las
armas y bolsa de la Sforja v6.209».

- `tools/sforja.py` y `tools/superforja_v6124.py` volvieron EXACTOS al commit v6.188
  (verificado por comparación byte a byte).
- **411 archivos fuera**: las 13 armas y sus 78 sprites de efectos, la bolsa
  `BolsaArmasSForja` con su categoría y sus 13 bloques de localización × 3 idiomas, el portador
  (`PortadorDeLaSForja.cs`), la galería PixelFX (304 archivos), y las herramientas
  `armas_sforja_v6205.py`, `jajanken_sforja_v6206.py`, `bolsa_sforja_v6207.py`,
  `items_sforja_v6208.py`, `assets_v6209.py`, `sforja_hojas_v6209.json`, `build_v6209.sh`,
  entre otros.
- El depurador de residuos de la purga (`scripts/purga_sforja_v6210.py`) da **0 residuos** y es
  idempotente (se corrió dos veces).
- `tools/build_v6210.sh` es el sucesor del build con freno: auditoría de texturas → compilación
  → auditoría del `.tmod` (el freno de ASSETS de la v6.209 viajaba con las armas y murió con
  ellas).

## 2. AETHON SELLADO — LA CARTA PUNTO POR PUNTO

### 2.1 LA SENTENCIA RC2 — el ataque devastador (ataque 20, nuevo)

«dale a Aethon sellado el rayo concentrado que usa el grimorio del eterno, que a partir de la
fase 2 lanze de forma aleatorio un rayo concentrado el jefe se quedaria detenido lanzando el
rayo y eso le daria oportunidad al jugador de esquivar».

- El dios dispara **EL RAYO CONCENTRADO DE VERDAD** (`RayoConcentradoDelDiosProjectile`): el
  mismo shader de plasma del Grimorio del Eterno, la misma corona rúnica que encoge con la
  carga, los mismos soles rúnicos que se implosionan y revientan — disparado por el propio
  cuerpo del dios (antes solo lo disparaba el ojo colosal de la Ira).
- **Aleatorio desde la fase 2**: entra al pool aleatorio de las fases 2 y 3 (nunca en la fase 1:
  la lección se aprende antes de la sentencia).
- **El dios queda DETENIDO** los ~9 s de la sentencia (carga de 180 t encuadrada al golpe de la
  percusión + láser de 360 t que se pasea ±1,8 rad): la única forma de no morir es moverse.
- El aviso honesto: `Sellado_Presagio` (1,8 s, tres pulsos graves) + viñeta + sacudida suave.

### 2.2 LA TRAMPA ESPIRAL — las sombras de la página (ataque 8, reescrito)

«sobre los tentaculos o sombras de la pagina del aethon sellado, quitalas no necesitan
mostrarse, pero si convertirlas en un ataque atrapa al jugador y le quita siempre el 2% de vida
maxima por tentaculo durante 5 segundos, es un ataque que no se puede esquivar y el ataque de
tentaculos es en espiral, mientras los tentaculos estan absorbiendo la vida del jugador Aethon
sellado se aleja un poco».

- **LA CORONA YA NO SE MUESTRA**: nace PLEGADA (invisible, escondida en el cuerpo del dios) y
  solo existe para este ataque. Murió la página giratoria (ataque 15) y el látigo
  coreografiado; también el rebaño de sombras sueltas de `AethonSellado.cs` nace plegado.
- **LOS TIEMPOS**: 0–59 t las sombras ASOMAN y descienden en espiral hacia la presa (el
  telegrafo: se las ve venir); a los 60 t LA TRAMPA CIERRA (`Sellado_TentaculoAtrapa`) y las
  sombras ENREDAN a la presa girando en espiral a 46–60 px de ella; 300 t (5 s exactos) de
  drenaje; luego se sueltan y se pliegan de vuelta.
- **EL DRENAJE**: una mordida cada 30 t (10 bocados) firmada con `Hurt` directo —
  2 % de la VIDA MÁXIMA por tentáculo repartido en las 10 mordidas. Sin defensa, sin esquiva.
  La decisión interpretada (la carta no lo aclara): el 2 % es el TOTAL por tentáculo en los
  5 s (0,2 % por mordida), no 2 % por mordida — así la trampa jamás mata sola a un jugador
  sano y el jefe sigue siendo el que remata.
- **Mientras drenan, el dios SE ALEJA** a 620 px (la carta) — y escupe runas carmín de lejos.
- **La única defensa**: MATAR las sombras a golpes (780 de vida cada una); cada sombra muerta
  es un 2 % de vida que se salva. La señal visual: el corazón violáceo latiendo en la punta de
  cada sombra enredada.
- La mordida viaja por la red (`_mTrampaT` en `SendExtraAI`): en multijugador muerden todos
  los lados.

### 2.3 EL FILO QUE PERSIGUE (ataque 19, nuevo)

«hay un ataque donde parece que se mueve un poquito hacia el jugador, de eso quita el
movimiento y solo hacer que en ese momento lance algun proyectil al jugador que persiga al
jugador por 3 segundos, creo que en ese ataque usa Sellado_Rayo.wav».

- El dios queda **CLAVADO** (frenado al 14 % por tick: ni un paso hacia la presa) y lanza LA
  RUNA FILO: una runa azul grande (escala 1,9) con giro de caza `-0.050` — la cacería tardía
  de la familia: vuela 3 s persiguiendo con el giro acotado, se esquiva CRUZANDO, no
  corriendo.
- Canta `Sellado_Rayo` al nacer (el arma que la carta recordaba) y `Sellado_RayoGuia`
  (3,0 s exactos de crepitar) la guía mientras vuela. Dos filos en fase 3.

### 2.4 MÁS AGRESIVO Y MÁS VISUAL (la carta: «demasiado fácil y poco agresivo»)

- **El reposo muere**: 48/32 t → **30/20 t** (fase 1/3), y el ciclo fijo de la fase 1 YA NO
  respira entre platos (el REPOSO solo abre la pelea; la ronda es ininterrumpida).
- **El ciclo fijo reescrito**: mirada → **embestida** → juicio → sol → rayo → **embestida** →
  jaula → **filo que persigue** (la embestida abre y cierra la lección — la estructura de la
  dama prismática).
- **Los pools por fase**: fase 2 con 17/18 platos (trampa y sentencia incluidas), fase 3 solo
  lo letal (11/13 platos).
- **LAS RUNAS BRILLAN MÁS QUE EL ENTORNO** (la carta): el filo de la lámina del abecedario sube
  de 0,55 a 0,72, el cuerpo de 0,45 a 0,60, y se añade el CUERPO FANTASMA (la misma celda
  repintada 1,55× al 26 %: volumen luminoso sin quemar el glifo); el camino viejo de cápsulas
  sube igual (halo 0,16 · cuerpo 0,38 · filo 0,74) y **cada runa ALUMBRa** con
  `Lighting.AddLight` del color de su tinte.

### 2.5 Los sonidos nuevos de Sellado (5)

`Sellado_TentaculoNace` (la espiral que baja) · `Sellado_TentaculoAtrapa` (la trampa cierra) ·
`Sellado_Drena` (cada mordida) · `Sellado_Presagio` (la carga del RC2) ·
`Sellado_RayoGuia` (el filo que vuela) — los 5 en la puerta de la forja
(`tools/sonidos_sellado_v6210.py`, QC 18/18).

## 3. RECUERDOS DE UN PASADO LEJANO — LA COREOGRAFÍA NUEVA

La carta: «debes cambiar toda su coreografia y ataques por completo … mejora la coreografia
combinando la coreografia de la emperatriz de la luz, el ojo de cuthulu y mutant de
calamity».

**Aclaración importante**: «Mutant» NO es de Calamity — es el jefe final de otro mod (Fargo's
Souls). Su estructura se usó igual (la investigación con fuentes vive en
`tools/investigacion_referencias_recuerdos_v6210.md`).

### 3.1 LA GRAMÁTICA COMBINADA (ElegirAtaque reescrita)

Lo que MUERE: los cinco motores de azar de la v6.113 (la bolsa ponderada por comportamiento,
el compás del estallido, el compás de los haces, el compás de la coreografía y la ley de los
dos anteriores). Lo que NACE:

- **Fase 1 — EL CICLO FIJO** (la dama prismática + el camaleón): la lección determinista de 8
  tiempos — mirada → **carga** → juicio → sol → rayo → **carga** → danza → estallido → …
  La EMBESTIDA es el plato de puntuación (3 de 8): la firma de la Emperatriz.
- **Fase 2 (80 %) — EL POOL SE ABRE**: tabla nueva de 12 platos.
- **Fase 3 (60 %)**: pool denso de 16 platos + la DANZA-CADENA cada ~6-8 platos.
- **Fase 4 (40 %)**: la desesperación — 21 platos + **LA RACHA DEL OJO**: el destello viene en
  rachas de 2-4 encadenadas con puntería predictiva (la firma del Ojo de Cthulhu en su recta
  final).
- **Fase 5 (20 % — LA FURIA)**: la danza-cadena baja a cada ~4-5 platos (el final es TODO
  cadena — la secuencia fija del camaleón) y las firmas (sol, RC2, vórtice) pesan doble.
- La lectura del duelista (corredor/quieto/volador/pegado) ya no ELIGE el plato: solo da PESO
  dentro del pool de la fase. La memoria doble (ni el último ni el de atrás) queda intacta.

### 3.2 LOS RECTÁNGULOS DE LAS EXPLOSIONES MUEREN (las explosiones se quedan)

La causa: la CRUZ ANAMÓRFICA del estallido eran 4 quads de SoftGlow estirados hasta
1150×7 px — a esa escala el degradado radial se aplana y el borde del quad corta en duro:
eso es el «rectángulo raro». La cura:

- La cruz ahora son **CUATRO HACES de HazLib** (núcleo blanco + halo caliente + filo de borde
  rgb=0 hirviendo — el mismo tratamiento de los 44 rayos) más 4 puntas-estrella en las
  diagonales.
- El centro gana **EL CORAZÓN DE LUZ**: un `LumenLib.Bloom` de 4 capas que respira (240→370 px
  en el auge).
- Los 44 rayos, el anillo segmentado de 14 emisores y las chispas SE QUEDAN (la carta pedía
  conservar las explosiones).

### 3.3 LA BANDA NUEVA (la carta: «épica, varios instrumentos, loop, ≥ 3 minutos»)

- `Music/AethonRecuerdo.ogg` — **201,6 s (3,36 min)**, 20 instrumentos (cuerdas, metales,
  coro, arpa, campana tubular, gong, taiko, bombo, caja, timbal, yunque, contrabajo, riser…),
  en bucle, 100 BPM, 7 secciones (intro → tema → oscuro → lírico → **clímax** → recap →
  outro). Compuesta a 1955 notas y 913 golpes de percusión.
- **Control de calidad 38/38 en verde** (`tools/qc_musica_recuerdos_v6210.py`): −14,2 LUFS ·
  pico real −1,0 dBTP · 0 muestras recortadas · correlación L/R 0,893 · sin huecos mudos ·
  costura del bucle sin silencio digital y sin clic (salto a −74,7 dBFS) · el detector de
  lengüeta y órgano de la casa en VERDE en la mezcla y en las 20 voces · el clímax sube
  +2,9 dB sobre el tema (la banda ES épica, no plana).
- La heredan los tres cuerpos (el gemelo oscuro y el fusionado no la sobreescriben).
- **Honestidad**: la partitura editable (el .py generador) se perdió con un reciclado del
  sandbox; solo sobrevive el máster. La coreografía del reloj musical está regenerada
  (`tools/musica_recuerdos_v6210.json`: 7 secciones + 927 golpes cuantizados al tick).

### 3.4 LOS SONIDOS NUEVOS DE RECUERDOS (8 de 13 conectados)

`Recuerdo_Nace` (la invocación) · `Recuerdo_Fase` (el cambio de fase) · `Recuerdo_Carga` (la
embestida que viene) · `Recuerdo_Explosion` (cada estallido) · `Recuerdo_Muerte` (la
despedida, 4,2 s) · `Recuerdo_Fusion` (el nacimiento del Recuerdo Completo) ·
`Recuerdo_Embole` (la nova cargando) · `Recuerdo_Lanza` / `Recuerdo_Rafaga` /
`Recuerdo_Rayo` / `Recuerdo_Telegrafo` (las armas). Los 13 pasan la puerta de la forja
(`tools/sonidos_recuerdos_v6210.py`).

## 4. LA INVESTIGACIÓN DE EFECTOS VISUALES

`tools/investigacion_efectos_visuales_v6210.md` (971 líneas, copia en `download/`): el mapa de
las bibliotecas VFX de la casa + 12 recetas para el jefe sellado, con **todas** las firmas
verificadas contra el XML de tML 2026.09.3.1 y el código decompilado (0 «NO VERIFICADO»),
las API que NO existen en esta versión (con su reemplazo correcto) y los peligros de lotes y
de multijugador de cada técnica.

## 5. VERIFICACIÓN

- **Compilación**: «Compilation finished with 0 errors and 0 warnings» (gate del build).
- **Auditoría de texturas**: contra el fuente y contra el `.tmod` — FALLOS: 0 (cada
  textura/sonido/música que el código pide existe y viaja; 45,2 MB de imágenes, lado máximo
  1400 px).
- **Arnés en servidor dedicado** (`scripts/arnes_v6210.sh`):
  - *Pelea normal (100 s, fases forzadas)*: **EN VERDE** — 0 excepciones · NaN 0 · 0
    violaciones de lote · ley de distancia 17,5/17,5 · los 19 ataques del dios vistos
    (0–20 menos el 15 muerto y el 12 que no llegó a salir), incluidos los tres nuevos:
    la trampa espiral (8), el filo que persigue (19) y la sentencia RC2 (20).
  - *Ataques forzados 8→5→19→20 (130 s)*: **EN VERDE** — los tres nuevos corrieron en
    orden; 0 excepciones; ley de distancia **17,5/17,5 con 0 fallos**. Nota: la primera
    corrida de forzados cazó 10 violaciones de la ley (el reposicionamiento previo a las
    embestidas corría a 24,2 px/t cuando el dios venía de lejos — el RC2 quieto y la
    retirada de la tramma lo exponen); el Lerp se acotó al tope y la segunda corrida salió
    limpia (evidencias: `arnes_v6210_ataques.log` y `arnes_v6210_ataques2.log`).
- **Música**: QC 38/38 en verde (mediciones numéricas: LUFS, dBTP, correlación, costura del
  bucle, detector de lengüeta/órgano por voz — `tools/qc_musica_recuerdos_v6210.py`).
- **Lo que NO se puede verificar aquí**: cómo se VE y cómo SUENA en el cliente de verdad, la
  dificultad subjetiva y la calidad musical — nadie puede escuchar/ver el juego en este
  sandbox. Todo lo anterior son mediciones de código y de servidor dedicado.

## 6. ARCHIVOS DE LA v6.210 EN download/

- `v6.210/AethonMod_v6.210.tmod` — el mod compilado.
- `v6.210/musica/` — el máster WAV, el OGG del juego, el QC y el espectrograma.
- `v6.210/sonidos/` — las hojas de sonidos y sus medidas JSON.
- `investigacion_efectos_visuales_v6210.md` e `investigacion_referencias_recuerdos_v6210.md`.
- Este informe: `ESTADO_v6.210.md`.
