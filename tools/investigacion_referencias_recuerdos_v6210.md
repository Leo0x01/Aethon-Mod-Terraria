# DOSSIER — COREOGRAFÍA DE COMBATE DE TRES JEFES DE REFERENCIA (v6.210)

**Fecha**: 2026-12-06 · **Versión de referencia**: Terraria 1.4.4 · **Idioma**: español
**Alcance**: investigación de fuentes. No se tocó código del mod; solo se leyeron sus archivos de vocabulario
para la última sección.

> **Nota honesta sobre el código fuente.** Las cifras marcadas [CÓD] salen de un espejo público descompilado
> de **v1.4.4.5** (repositorio de terceros, no oficial): `codingwatching/terraria-1.4.4.5-source-code`
> (commit `69b5a80eab473dca8a08f491bf7a090d9e7f22dc`, 2022-10-15; su README dice «Use this at your own risk…
> so it can used as a reference»). Se descartaron otros espejos por versión: 1.4.0.5 (AliceSavard), 1.4.5.6
> (aoki-lizlov, wwr-12), 1.4.5.8 (TheEyelander), 1.4.6.1 (ZeroRin) y la rama 1.4.4 de tModLoader (solo parches).
> **NO VERIFICADO**: que los parches 1.4.4.6–1.4.4.9 no hayan tocado la IA de estos dos jefes (no abrí sus
> listas de cambios).
> Convenciones: 60 ticks = 1 segundo; «px/t» = píxeles por tick; «t» = ticks; «presa» = jugador objetivo.

## 0. AVISO PREVIO — corrección del encargo

El encargo sitúa a «Mutant (The Mutant)» en el mod Calamity. **Es falso**: Mutant es el jefe final de
**Fargo's Souls Mod**. Comprobado hoy:

- `calamitymod.wiki.gg/wiki/The_Mutant` → **HTTP 404**: la página no existe [S9].
- La búsqueda interna de esa wiki por «Mutant» da 11 resultados y ninguno es un jefe «Mutant»; la palabra
  solo aparece al pasar, sobre todo por «Fargo's Mutant Mod» (un mod aparte) [S10].
- La página real es `fargosmods.wiki.gg/wiki/Mutant_(boss)` [S11], la misma que ya usó la nota interna
  `tools/investigacion_referencias_v6200.md` (2026-12-03).

En este dossier sí se nombran los jefes y mods externos (es material de investigación). **Ninguno de estos
nombres debe llegar al código ni a los textos del mod** (política de `ANALISIS-REFERENCIAS-EXTERNAS.md`).

## 1. FUENTES ABIERTAS (las que abrí yo)

| ID | Fuente | URL | Para qué sirve |
| --- | --- | --- | --- |
| S1 | Espejo descompilado vanilla v1.4.4.5 (NPC.cs, Projectile.cs, Main.cs, Terraria.ID) | https://github.com/codingwatching/terraria-1.4.4.5-source-code | IA de la Emperatriz (`AI_120_HallowBoss`, NPC.cs ≈ 38960–40120), IA del Ojo (`aiStyle 4`, NPC.cs ≈ 13740–14617), IA de sus proyectiles (Projectile.cs), `SetDefaults` |
| S2 | tModLoader, rama 1.4.4 (`patches/tModLoader/Terraria/ID/NPCAIStyleID.cs`) | https://github.com/tModLoader/tModLoader | Confirma `aiStyle 4` = Ojo de Cthulhu y `aiStyle 120` = `HallowBoss` (Emperatriz) |
| S3 | Wiki oficial Terraria — Emperatriz de la Luz (página renderizada) | https://terraria.wiki.gg/wiki/Empress_of_Light | Orden de ataques, enfurecimiento, estadísticas por dificultad, invocación y botín |
| S4 | Wiki oficial Terraria — wikitext de la Emperatriz (API) | https://terraria.wiki.gg/api.php?action=parse&page=Empress_of_Light&prop=wikitext&format=json&formatversion=2 | Texto exacto de ataques, esperas, reglas de día y noche |
| S5 | Wiki oficial Terraria — búsqueda API de páginas de proyectiles | https://terraria.wiki.gg/api.php (`action=query&list=search`) | Confirma que «Prismatic Bolt» y «Ethereal Lance» no tienen página propia |
| S6 | Wiki oficial Terraria — API `Prismatic_Bolt` | https://terraria.wiki.gg/api.php?action=parse&page=Prismatic_Bolt&prop=wikitext&format=json&formatversion=2 | `missingtitle` (no existe) |
| S7 | Wiki oficial Terraria — API `Ethereal_Lance` | https://terraria.wiki.gg/api.php?action=parse&page=Ethereal_Lance&prop=wikitext&format=json&formatversion=2 | `missingtitle` (no existe) |
| S8 | Wiki oficial Terraria — Ojo de Cthulhu (página renderizada) | https://terraria.wiki.gg/wiki/Eye_of_Cthulhu | Comportamiento, transformación, diferencias Experto/Maestro, estadísticas |
| S9 | Calamity wiki — `The_Mutant` | https://calamitymod.wiki.gg/wiki/The_Mutant | HTTP 404: el jefe no es de Calamity |
| S10 | Calamity wiki — búsqueda «Mutant» | https://calamitymod.wiki.gg/index.php?search=Mutant&title=Special%3ASearch&fulltext=1 | 11 resultados, ningún jefe Mutant |
| S11 | Wiki de Fargo's Souls — `Mutant (boss)`, wikitext crudo | https://fargosmods.wiki.gg/index.php?title=Mutant_(boss)&action=raw | Fases, ciclo de fase 1, pool de fase 2, desesperación, modos, vida |
| S12 | Nota interna v6.200 (ya existente, leída hoy) | `tools/investigacion_referencias_v6200.md` | Contraste de lo que la wiki de Fargo's decía el 2026-12-03 |
| S13 | Vocabulario propio del mod (solo lectura) | `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs`, `AethonSellado.cs` | Nombres de la casa para la tabla «cómo trasladarlo» |

Intentos fallidos (no cuentan como abiertos): `Guide:Empress_of_Light_strategies` (2 tiempos agotados) y la
página del Mutant en sus dos primeras formas (API y página renderizada; abrió al tercer intento con
`action=raw`). Además usé 8 páginas de búsqueda de repositorios en GitHub, solo para localizar el espejo de
código de la versión correcta.

**Total: 11 fuentes de contenido abiertas (2 de código, 8 páginas wiki/API y 1 página de otra wiki), más la
nota interna y el vocabulario del mod.**

## 2. JEFE 1 — EMPERATRIZ DE LA LUZ (vanilla, Hallow, modo difícil)

### 2.1 Identificación y estadísticas

| Dato | Valor | Fuente |
| --- | --- | --- |
| ID interno | NPC 636, `HallowBoss`, `aiStyle 120` | [CÓD S1/S2] |
| Vida | 70 000 / 98 000 / 124 950 (Clásico / Experto / Maestro) | [WIKI S3] |
| Defensa | 50 en fase 1 → 60 en fase 2 (×1,2 en la transición) | [CÓD + WIKI] |
| Daño de contacto | 80 / 110 / 248 | [WIKI S3] |
| Daño de embestida | 120 / 165 / 372 | [WIKI S3] |
| Daño de proyectiles | Fase 1: perno 90/120/180, Danza del Sol 100/140/210, Arcoíris 90/120/180, Lanza 1 100/120/180. Fase 2: perno 100/140/210, Danza 120/160/240, Arcoíris 100/140/210, Lanza 1/3 120/140/210, Lanza 2 130/120/180 | [WIKI S3] |
| Otros | Resistencia al empuje 100 %; inmune a Confusión; 100×100 px; atraviesa bloques | [WIKI S3 + CÓD] |
| Invocación | Matar una Prismatic Lacewing (superficie del Hallow, 19:30–24:00, tras Plantera) | [WIKI S3] |
| Botín | Uno de Nightglow / Starlight / Kaleidoscope / Eventide, 25 % cada uno | [WIKI S3] |

Los daños base del código (antes de la escala por dificultad, paso que **NO rastreé por completo — NO
VERIFICADO**) son: pernos 50→60, Danza del Sol 70→65, Lanza 2 45→50, Arcoíris 45→50, Lanza 1/3 50→60
(fase 1 → fase 2); en Experto 30/65/30/30/35 → 35/30/35/35/40. [CÓD]

### 2.2 Esqueleto general (máquina de estados) [CÓD]

- **Estado 0 — entrada**: fundido de 180 t (3 s), invulnerable mientras tanto.
- **Estado 1 — planeo entre ataques**: 45 t en fase 1 / 20 t en fase 2 (÷2 en mundo «Para los dignos»/Zenith:
  23 t). En los primeros 10 t vuela hacia `presa + (0, −300)` y luego frena ×0,92. Al acabar elige el ataque
  con `ai[2] % N` (índice del ciclo).
- **Estados 2–12**: un estado por ataque (ver 2.4). El contador `ai[1]` avanza hasta `duración + espera`.
- **Estado 13 — retirada**: si el objetivo no es válido, está a más de 6 400 px o, estando enfurecida, cae la
  noche o el reloj llega a 53 400.
- **Umbrales**: fase 1 hasta 50 % de vida; por debajo, estado 10 (transición) y el ciclo de fase 2.
- **Flags de modo** (`ai[3]`): 0 = fase 1, 1 = fase 2, 2 = fase 1 enfurecida, 3 = fase 2 enfurecida.
- **Esperas**: cada ataque tiene una espera base que se reduce 15 t en fase 2 y 5 t en Experto. [CÓD + WIKI]

### 2.3 Orden de ataques

**Fase 1 — ciclo fijo de 10, se repite:** pernos 1 → embestida → Danza del Sol → embestida → Arcoíris
Perpetuo → pernos 1 → embestida → Lanza Etérea 1 → embestida → Arcoíris Perpetuo.
(Índices internos: 2, 8, 6, 8, 5, 2, 8, 4, 8, 5.) [CÓD + WIKI]

**Fase 2 — ciclo fijo, se repite:** Lanza Etérea 2 → pernos 1 → embestida → **[Lanza Etérea 3, solo
Experto]** → Arcoíris Perpetuo → pernos 1 → Danza del Sol → Lanza Etérea 1 → embestida → pernos 2.
(Índices: 7, 2, 8, [11], 5, 2, 6, 4, 8, 12; en Clásico son 9 huecos.) Al entrar en fase 2 el índice se reinicia
a 0. [CÓD + WIKI]

No hay azar en la elección: es una tabla. La fase 2 mantiene cinco ataques conocidos (pernos 1, embestida,
Danza, Arcoíris, Lanza 1) y añade dos huecos nuevos en Clásico (Lanza 2, pernos 2) o tres en Experto (más
Lanza 3).

### 2.4 Tabla por ataque

| Ataque (estado) | Cuerpo | Proyectiles (tipo, cantidad, velocidad, patrón) | Duración + espera | Telegrafo |
| --- | --- | --- | --- | --- |
| **Pernos Prismáticos 1** (2) | Se coloca a `presa + (−150, −250)` | Perno (ID 873): uno cada 3 t durante 60 t → **20** (Clásico) / cada 2 t → **30** (Experto); salida `(0, −6)` girada ±90° al azar; en fase 2 Experto sale a `(0, −10)` en 360° | 60 t + 90 t | Sonido `Item164` al empezar |
| **Lanza Etérea 1** (4) | Se coloca a `presa + (0, −350)` | Lanza (ID 919): una cada 4 t durante 100 t → **25** en ambos modos; **4** puntos de origen (Clásico) / **5** (Experto), a 300 / 450 px del jugador menos su velocidad×30; apunta a `jugador + velocidad×90` (predicción a 90 t); sale a 40 px/t tras 60 t de armado | 100 t + 20 t | Sonido `Item162`; la lanza se arma 60 t antes de salir |
| **Arcoíris Perpetuo** (5) | Se coloca a `presa + (0, −350)` | Proyectil (ID 872): **una sola andanada en el tick 0**, **13** en anillo girado al azar, velocidad 8; cada uno curva hasta 0,5°/t y vive 660 t | 42 t + 30 t | Sonido `Item163`; fundido de entrada de 60 t |
| **Danza del Sol** (6) | Se coloca a `presa + (−80, −500)`, a velocidad 3,6 | Sol (ID 923): 3 tandas en los ticks 0/60/120, de **6** (Clásico) / **8** (Experto) en anillo, cada tanda girada medio paso → 18 / 24 soles; siguen a la jefe y giran 20° tras el tick 50 | 180 t + 120 t | Sonido `Item159`; escala de entrada 20 t y de salida los últimos 60 t |
| **Lanza Etérea 2** (7) | Se mantiene cerca de la presa | Lanza en líneas paralelas: **4 oleadas × 60 t** (Clásico) / **6 × 40 t** (Experto); **13** lanzas cada 150 px sobre una línea de 1 950 px (Clásico) / **18** cada 200 px sobre 975 px (Experto); direcciones Clásico: izquierda→derecha, derecha→izquierda, diagonal ↘, diagonal ↙; Experto añade de abajo arriba y de arriba abajo hacia el jugador | 240 t + 20 t (Clásico) / + 40 t (Experto) | Sonido `Item162` por oleada |
| **Embestida** (8/9) | Ticks 0–40: vuela al lado donde ya está, a ±550 px; ticks 41–90: cruza hacia `(±50, 0)` con daño ×1,5; tick 90: velocidad ×0,7 | Sin proyectiles (solo contacto) | 90 t + 20 t | Sonido `Item160` en el tick 20; invulnerable en los ticks 6–40 |
| **Transición** (10) | Invulnerable ticks 30–170; en el tick 90 se teletransporta a `presa + (0, −250)`; reinicia el ciclo; defensa ×1,2 | Ninguno | 180 t + 20 t | Sonido `Item161`; zarcillos y color más brillante [WIKI] |
| **Lanza Etérea 3** (11, solo Experto) | Se sostiene sobre la presa (`presa + (0, −100)`) | Lanza: una cada 3 t mientras `t < 100` → **34**; origen a 100 px detrás del jugador (contra su velocidad; por encima si está quieto); apunta a `jugador + velocidad×90` | 100 t + 20 t | Sonido `Item162`; efecto mágico en los costados en los ticks 6–54 |
| **Pernos Prismáticos 2** (12) | Arranca con velocidad `(0, −12)` y frena ×0,95 | Perno (ID 873): ventana ticks 10–59; uno cada 6 t → **8** (Clásico) / cada 4 t → **12** (Experto); dirección `(0, −20)` girada `2π·(t−10)/50`: **espiral horaria, una vuelta en 50 t** | 60 t + 90 t | Sonido `Item165` |

### 2.5 Proyectiles aislados [CÓD]

- **873 (perno)**: vive 200 t; los primeros 60 t frena ×0,98 con un pequeño bamboleo y luego persigue a 30 px/t.
- **919 (lanza)**: se arma 60 t, sale a 40 px/t, se destruye a los 360 t.
- **923 (sol)**: vive 180 t; sigue a la jefe; gira 20° (π/9) tras el tick 50.
- **872 (arcoíris)**: vive 660 t; curva hasta 0,5°/t (rampa de 30 t); fundido de 60 t a cada extremo.

### 2.6 Enfurecimiento (de día) [CÓD + WIKI]

- Regla: `Main.dayTime` (en mundos Remix, cuando está por encima de la capa de superficie). Se fija al
  aparecer enfurecida y al terminar la animación de entrada (`ai[3] += 2`).
- Consecuencias: daño letal — contacto y embestida 9999 en el código; la wiki da para los proyectiles
  19 998 / 39 996 / 59 994 (Clásico / Experto / Maestro). En Clásico usa los patrones de Experto salvo los
  pernos 1 de fase 2. Ataques de color amarillo vivo. Ignora los periodos de invulnerabilidad del jugador y
  los efectos de esquiva.
- Retirada: si nunca fue dañada, se retira en el tick 53 400; si ya fue dañada, se calma al anochecer.
- Invocada entre el tick 53 400 y las 19:30 → se retira de inmediato. Terraprisma solo si el 100 % del daño
  se hizo de día.

### 2.7 Experto / Maestro / Para los dignos / Remix / Fiesta

- **Experto**: más pernos (cada 2 t en vez de 3), 8 soles por tanda en vez de 6, 5 puntos de origen en Lanza 1,
  6 oleadas × 18 lanzas en Lanza 2, la Lanza 3 entra en el ciclo, espera −5 t, impulso perpendicular ×20 al
  empezar cada ataque (excepto Arcoíris y pernos 2).
- **Maestro**: misma IA; solo cambian vida y daños (tabla 2.1).
- **Para los dignos / Zenith** (`getGoodWorld`): planeo ÷2 (45 → 23 t). [CÓD + WIKI]
- **Remix**: enfurecida siempre que esté por encima de la capa de superficie. [WIKI]
- **Fiesta**: sin diferencias documentadas en las fuentes abiertas — NO VERIFICADO.

### 2.8 Contradicciones wiki vs código

| Tema | Wiki oficial | Código v1.4.4.5 |
| --- | --- | --- |
| Lanza Etérea 1 | 20 lanzas (25 en Experto) en 1,67 s | 25 en ambos modos; en Experto cambian los puntos de origen (4→5) y su distancia (300→450 px) |
| Lanza Etérea 3 | 16 lanzas | 34 lanzas (una cada 3 t durante 100 t; la ventana 6–54 es solo un efecto mágico) |
| Arcoíris Perpetuo | Anillo de 13 durante 0,7 s | Andanada única en el tick 0 y luego 42 t de espera |

Además la wiki no tiene páginas separadas para «Prismatic Bolt» ni «Ethereal Lance» (`missingtitle`) [S5–S7].

## 3. JEFE 2 — OJO DE CTHULHU (vanilla, primer jefe)

### 3.1 Identificación y estadísticas

| Dato | Valor | Fuente |
| --- | --- | --- |
| ID interno | NPC 4, `aiStyle 4`; Sirviente de Cthulhu = NPC 5, `aiStyle 5` | [CÓD S1/S2] |
| Vida | 2 800 / 3 640 / 4 641 (Clásico / Experto / Maestro) | [WIKI S8] |
| Defensa | 12 en fase 1; 0 en fase 2; en Experto/Maestro −15 por debajo del 12 % de vida y −30 por debajo del 4 % | [CÓD + WIKI] |
| Daño de contacto | Fase 1: 15 / 30 / 45; fase 2: 23 / 36 / 54 (40 / 60 por debajo de 145 / 185 de vida) | [WIKI S8] |
| Otros | Resistencia al empuje 100 %; inmune a Confusión; 100×110 px; atraviesa bloques | [WIKI S8 + CÓD] |
| Sirviente | Daño 12, defensa 0, vida 8; velocidad 5 (6 en Experto), aceleración 0,03 | [CÓD] |

### 3.2 Esqueleto general [CÓD, salvo indica]

- **Regla de contexto**: de día, o con el objetivo muerto, sube (`velocity.Y −= 0,04`) y se retira. La wiki: si
  no se le vence al amanecer (4:30), se va [S8].
- **Fase 1 — flotar**: 200 px sobre el jugador, velocidad 5 / 7 (Experto), aceleración 0,04 / 0,15, durante
  **600 t** / **210 t** (Experto). Genera sirvientes cada **110 t** / **44 t** (Experto) mientras está sobre el
  jugador a menos de 500 px (en Experto, en cualquier momento dentro de 500 px), con sonido 3.
- **Fase 1 — tres embestidas**: velocidad hacia el jugador a 6 / 7 (Experto); cada embestida dura **150 t** /
  **100 t** (Experto); frena ×0,98 tras 40 t (×0,985 en Experto); giro de 0,02–0,15 rad/t (×1,5 en Experto).
  Después vuelve a flotar: el ciclo se repite.
- **Cambio de fase**: vida < 50 % (Clásico) / 65 % (Experto) — código, línea 14063. La wiki: 1 400 / 2 366 /
  3 016 de vida [S8].
- **Transformación**: giro que acelera ±0,005/t hasta 0,5 rad/t en 100 t; luego tiras de carne (8, 7 y 6, dos
  veces cada una), 20 partículas, sonidos 3 y 15 (el rugido), y otros 100 t de giro decelerando; velocidad
  ×0,98. En Experto genera un sirviente cada 20 t (Para los dignos: cada 10 t si vida < 1/3, línea 14102). En
  Para los dignos **refleja proyectiles**.
- **Fase 2 — flotar**: 120 px sobre el jugador, velocidad 6, aceleración 0,07 (en Experto +1 / +0,05 según la
  distancia: 400 / 600 / 800 px), durante 200 t. Deja de generar sirvientes.
- **Fase 2 — tres embestidas**: velocidad 6,8 (en Experto ×1,15 en la segunda y ×1,3 en la tercera; Para los
  dignos ×1,2), sonido 36, embestida de 130 t / 90 t (Experto), frena tras 40 / 50 t. **Tres embestidas y luego
  flota.** La wiki: «embiste tres veces de forma más agresiva y luego se cuelga del aire», con un rugido más
  agudo en cada pase [S8].
- **Experto, vida < 35 %** (línea 14275): **cadena de embestidas rápidas** (`ai[1] = 3/4`). Puntería
  **predictiva**: adelanto de 5–15 t según `|vx|+|vy|/4`, con ±10 % de variación (líneas 14424–14429).
  Velocidad 20; cada pase dura 20 t (+1 t si está a menos de 200 px del jugador) más 13 t de frenado (×0,95);
  hasta 5 pases y luego flota. En el servidor, con vida < 50 %, añade de 1 a 3 pases al azar (línea 14365).
- **Experto, vida < 12 %** (línea 13743): antes de la cadena hace una **zambullida** (`ai[1] = 5`, línea
  14204): baja a 600 px bajo el jugador a velocidad 9 (aceleración 0,3) durante 70 t; luego la cadena con
  adelanto ×4, velocidad ×1,3 y de 5 a 8 pases (`ai[3] = rand(−3..0)`, línea 14608).
- **Experto, vida < 4 %** (línea 13748): embestidas rápidas **sin parar** de 10 t, variación doble y defensa −30.
- **Para los dignos**: tras 5 pases rápidos con línea de vista, sonido 15 y **otra transformación** (giro).
- **Remix**: NO VERIFICADO (no examiné rutas de mundo Remix para este jefe).
- **Fiesta**: sin diferencias documentadas en las fuentes abiertas — NO VERIFICADO.

### 3.3 Tabla resumen por ataque

| Ataque | Cuerpo | Proyectiles | Duración | Telegrafo |
| --- | --- | --- | --- | --- |
| Flotar + sirvientes (fase 1) | 200 px sobre el jugador | Ninguno (los sirvientes son NPCs; la wiki habla de tandas de 3–4, más en Experto) | 600 t / 210 t (Experto) | El propio flotar; los sirvientes nacen cada 110 t / 44 t |
| Tres embestidas (fase 1) | Hacia el jugador a 6 / 7 px/t | Ninguno | 150 t cada una / 100 t (Experto) | Flotar antes; giro lento |
| Transformación | Giro de 100 t, carne, rugido | Sirvientes cada 20 t en Experto | ≈ 200 t | Muy visible: giro, carne, rugido |
| Flotar + tres embestidas (fase 2) | 120 px sobre el jugador; 6,8 px/t | Ninguno | 200 t + 3 × 130 t / 90 t (Experto) | Se cuelga del aire antes; rugido en cada pase |
| Cadena de embestidas rápidas (Experto, < 35 %) | Hacia el punto **previsto** del jugador a 20 px/t | Ninguno | (20–21 t + 13 t) × 5 | Rugido más agudo por pase [WIKI] |
| Zambullida (Experto, < 12 %) | Baja a 600 px bajo el jugador | Ninguno | 70 t | Cambio de rumbo brusco |
| Frenesí final (Experto, < 4 %) | Pases de 10 t sin parar | Ninguno | 10 t por pase | Casi ninguno: es el castigo final |

**Rasgos definitorios**: dos cuerpos y una sola vida; siempre «tres y pausa»; el Experto no cambia el guion,
añade un final progresivo (35 % → 12 % → 4 %) que sustituye las embestidas normales; pertenece a la noche.

## 4. JEFE 3 — MUTANT (jefe final de Fargo's Souls Mod)

### 4.1 Identificación

| Dato | Valor | Fuente |
| --- | --- | --- |
| Mod | Fargo's Souls Mod (NO Calamity: ver sección 0) | [S9–S11] |
| Vida | 5 100 000 / 9 700 000 / 14 550 000 (Normal / Experto / Maestro) | [S11] |
| Vida enfurecido | 510 000 000 / 970 000 000 / 1 455 000 064 | [S11] |
| Enfurecimiento | Mensaje «Mutant has been enraged by the death of his brother!»; solo cambian estadísticas | [S11] |
| Modo Death | NO VERIFICADO (la página no lo detalla según el extracto) | — |

Las cifras de este jefe se leyeron a través de un extractor automático del wikitext (WebFetch), no línea a
línea: conviene contrastarlas antes de usarlas en diseño. El orden de fase 1, el umbral del 66,6 % y la
desesperación coinciden con la nota interna v6.200 [S12].

### 4.2 Estructura por fases [S11]

| Fase | Umbral | Selección | Contenido |
| --- | --- | --- | --- |
| 1 | 100 → 66,6 % | **Ciclo fijo** de 6 ataques (al azar en modo Masochist) | Predictive Penetrator → Okuu → True Eyes of Cthulhu → Direct Penetrator → Void Rays → Eye Spiral |
| Transición | 66,6 % | — | Crea el gran sello y aplica «Mutant Presence»: sin esquivas, defensa y reducción de daño a la mitad, regeneración recortada, sin robo de vida ni dash |
| 2 | 66,6 % → 1 HP | **Pool aleatorio** de 17 ataques (los últimos 7 solo en Eternity) | Ver 4.3 |
| Desesperación | 1 HP (Eternity y superior) | Secuencia fija de 4 | Void Rays → Okuu → Eye Spiral → Final Spark |

- **Desesperación a 1 HP**: limpia los proyectiles, cura al jugador ≈ 300 (0 en Masochist), se vuelve
  invulnerable y ejecuta la secuencia fija. Si no hay jugadores cerca se retira sin botín; si no, estalla en
  un rayo de luz, vuelve a ser el NPC del pueblo y suelta las recompensas.
- **Atajos de justicia**: morir 10 veces en fase 2 muestra «Mutant tires of this charade…» y en los intentos
  siguientes se salta la fase 1 (no en Masochist).
- **Diferencias por modo**: Experto — fase 2 al 66,6 % y «Mutant Presence». Eternity — todos los ataques
  añaden «Mutant Fang», curación completa al entrar en fase 2, repertorio ampliado y tercer estadio a 1 HP.
  Maestro — solo estadísticas. Masochist — «Presence» toda la pelea, telegrafos quitados, tope de 22 golpes
  para morir, «Phantasmal Fury» (daño ×2).

### 4.3 Los 17 ataques (una línea cada uno, del extracto) [S11]

| # | Ataque | Qué hace |
| --- | --- | --- |
| 1 | Predictive Penetrator | 2–7 lanzas predictivas que dejan esferas que persiguen |
| 2 | Okuu | Espirales de esferas hacia afuera con huecos seguros fijos |
| 3 | True Eyes of Cthulhu | 3 ojos-esbirro que reparten pernos, esferas y rayo letal |
| 4 | Direct Penetrator | Flota debajo del jugador y embiste 5 veces seguidas |
| 5 | Void Rays | Anillos de esferas quietas que destruye con un rayo letal telegrafiado |
| 6 | Eye Spiral | Espiral de 4 brazos de ojos; luego la espada de esferas que balancea y estalla |
| 7 | Direct Penetrator II | Rodea al jugador y lo obliga a girar lanzando lanzas |
| 8 | Phantasmal Sword | Golpe de espada inevitable (perjuicio «Purged») con 8 explosiones |
| 9 | Brain/Cultist | 3 clones lanzan columnas que estallan en fragmentos lunares |
| 10 | Eye of Cthulhu | Estrella de hoz lunar de 8 puntas, con el centro seguro |
| 11 | Eater/Destroyer (solo Eternity) | Gusanos que persiguen y luego lanzamientos predictivos |
| 12 | Skeletron Prime (solo Eternity) | Chorro de cabezas más abanico de rayos letales que convergen |
| 13 | Deerclops/Duke (solo Eternity) | 10 (14) manos o criaturas flanqueando que se cierran |
| 14 | Nuke Fishron (solo Eternity) | Explosiones nucleares por todo el exterior de su barrera |
| 15 | King Slime (solo Eternity) | Lluvia de slimes con retícula y un único hueco seguro que se mueve |
| 16 | Twins/Plantera (solo Eternity) | glaivas gemelas circulares y anillos de hojas cristalinas |
| 17 | Empress of Light (solo Eternity) | 5 andanadas de lanzas telegrafiadas y luego lanzas que convergen |

**Final Spark** (solo en la desesperación): anillos de esferas más un enorme rayo letal que persigue.

Matices honestos: el extractor agrupa varios ataques en una sola fila («Brain/Cultist», «Eater/Destroyer»,
«Deerclops/Duke», «Twins/Plantera»), así que los nombres exactos de cada uno son NO VERIFICADO. Si los 7
últimos son solo de Eternity, en Experto el pool tiene 10 ataques, no 17: NO VERIFICADO.

## 5. CÓMO SE COMBINAN

### 5.1 Los elementos estructurales de cada jefe

**Emperatriz de la Luz**
1. **Ciclo fijo por tabla**: fase 1 y fase 2 son listas cerradas que se repiten; no hay azar.
2. **Ataque de puntuación**: la embestida ocupa 4 de 10 huecos en fase 1 y marca el compás (cada dos
   ataques, una embestida).
3. **Cada ataque = posición relativa + ventana de disparo + espera**: la jefe va primero a un punto relativo
   a la presa — (−150, −250), (0, −350), (−80, −500) — y la espera es el telegrafo.
4. **La fase 2 cambia la tabla, no solo los números**: 2–3 huecos nuevos con la misma gramática; la espera
   baja 15 t y el planeo baja de 45 a 20 t.

**Ojo de Cthulhu**
1. **Dos cuerpos, una vida**: la transformación al 50 % / 65 % se ve (giro, carne, rugido) y cambia defensa
   (12 → 0), contacto (15 → 23 en Clásico) y el ritmo.
2. **Tres y pausa**: siempre tres embestidas y luego se cuelga del aire 200 t; el jugador cuenta los pases.
3. **El Experto añade un final progresivo que sustituye lo básico**: cadena rápida predictiva desde el 35 %,
   zambullida desde el 12 %, frenesí sin parar desde el 4 %. Al final solo queda el ataque aprendido, pero más
   frecuente.
4. **Regla de contexto**: de día o al amanecer se va; el jefe es de la noche.

**Mutant (según la wiki de Fargo's y la nota v6.200)**
1. **Fase 1 = catecismo**: ciclo fijo de 6 en el mismo orden.
2. **Transición cinematográfica** al 66,6 %: sello y perjuicio de presencia (en Eternity, curación completa).
3. **Fase 2 = pool aleatorio**: se estudia en fase 1 y se padece en fase 2.
4. **Desesperación a 1 HP**: invulnerable, limpia proyectiles, cura al jugador y ejecuta una secuencia fija de
   4; la victoria es un guion, no un golpe.

### 5.2 Esqueleto de 3 fases propuesto para Aethon Sellado

Los tres jefes comparten la misma gramática profunda y por eso se combinan: (a) base determinista para que
pueda estudiarse; (b) en cada umbral cambia la **tabla** (qué ataques hay y en qué orden), no solo la vida;
(c) un ataque de puntuación marca el compás; (d) en el tramo final no entra información nueva: solo sube la
frecuencia y la presión. El esqueleto respeta lo que el motor ya hace (ciclo fijo en fase 1, pool aleatorio en
fase 2, umbrales 66 % y 33 %: `AethonSelladoMotorDivino.cs`, líneas 250–251 y 306–328).

**Fase 1 (100 → 66 %) — «La lección»**
- De la Emperatriz: ciclo **fijo** por tabla e índice, con la embestida como puntuación en huecos alternos, y
  cada ataque construido como «posición relativa a la presa → ventana de disparo → espera».
- Del Ojo: número contable de pases en las embestidas, cada uno con aviso, y una pausa visible después del
  último.
- Del Mutant: fase 1 corta e idéntica siempre.
- Por qué funciona: en 2–3 intentos el jugador se construye el mapa del ciclo; la puntuación le dice siempre
  dónde está.

**Fase 2 (66 → 33 %) — «El repertorio»**
- De la Emperatriz: cambiar la tabla manteniendo anclas — 2–3 ataques de la fase 1 siguen en sus huecos y los
  nuevos entran en huecos fijos; las esperas bajan y la transición es invulnerable, con sonido propio.
- Del Mutant: pool aleatorio, pero con la puntuación como «puente» entre dos ataques nuevos para que el ritmo
  no se pierda.
- Del Ojo: dentro de la fase hay **sub-umbrales** que hacen que lo nuevo vaya sustituyendo a lo básico.
- Por qué funciona: lo nuevo entra solo aquí; cuando el jugador lo domina, la fase 3 no le pide aprender más.

**Transición** (vale para 1→2 y 2→3): invulnerable, con sonido y cámara propios, el cuerpo cambia de dibujo y
de paleta.

**Fase 3 (33 → 0 %) — «La desesperación»**
- De la Emperatriz y del Ojo: solo 4–5 ataques ya conocidos, en una tabla corta en bucle; un ataque de
  puntuación fijo en el último hueco; al bajar la vida sube la frecuencia (menos reposo, menos aviso) y en el
  último 10 % de la fase la puntuación se repite sin parar.
- Del Mutant: el final es un guion fijo, corto y en el mismo orden — pero el jefe **sigue recibiendo daño**
  (decisión de la casa de v6.201: muere por daño del jugador, no por guion).
- Por qué funciona: sin nada nuevo que aprender, la tensión viene de la velocidad y de la frecuencia.

### 5.3 Tabla «elemento de referencia → cómo trasladarlo» (vocabulario del mod)

| Elemento de referencia | Cómo trasladarlo (palabras de la casa; sin nombres ajenos) |
| --- | --- |
| Tabla de índice fija con ataque de puntuación repetido (Emperatriz: la embestida en 4 de 10 huecos, alternando) | En el **ciclo fijo** de la fase 1 del Motor Divino, reservar huecos alternos para un solo ataque de puntuación — `A_CINCO_EMBESTIDAS` o `A_TELEPORT_DASH` — y rotar los demás en los huecos libres; nunca dos ataques de lectura nueva seguidos. |
| Cada ataque = posición relativa + ventana + espera (Emperatriz: tres puntos de partida fijos respecto al jugador) | Cada ataque abre con un desplazamiento a un punto relativo a **la presa** durante `FaseAtaque.Telegrafiado` (aviso de 45/36/30 t por fase; 18 t en el combo de fase 3), dispara solo en la ejecución y cierra en recuperación (48/36/24 t) — ya documentado en `AethonSellado.cs`, líneas 68–70. |
| Cambiar la tabla, no inflar (Emperatriz: 2–3 huecos nuevos, espera −15 t, planeo de 45 a 20 t) | En `EntrarCineFase(presa, 2)` reescribir el ciclo: 2–3 ataques ancla y los nuevos en huecos fijos; acortar **el reposo** y el aviso según `_mFaseVida`. |
| Transición invulnerable con teletransporte, sonido y defensa ×1,2 (Emperatriz: 180 t) | El **cine de fase** ya existente: `CamaraCine.Enfocar(NPC.Center, 2.2f / 3.4f)`, `AnunciarFaseDivina`, el rugido `Sellado_Fase` y `Pantalla.Sacudir(7f, 0,5f, …)`. |
| «Tres y pausa» (Ojo: 3 embestidas y luego 200 t colgado del aire) | `A_CINCO_EMBESTIDAS` y `A_TELEPORT_DASH`: número fijo y contable de pases, cada uno con su aviso, y un reposo visible tras el último. |
| El cuerpo cuenta la transformación (Ojo: giro, carne, rugido, defensa 12 → 0) | El cambio de fase 1→2 cambia el dibujo del cuerpo (anillo rúnico solar por fase, `RuedaSolar`), su defensa y su paleta, no solo la vida. |
| El Experto añade un final que sustituye lo básico (Ojo: cadena predictiva desde el 35 %, zambullida desde el 12 %, frenesí desde el 4 %) | Fase 3: los ataques de lectura salen del pool y solo quedan 4–5 conocidos, cada vez más frecuentes; la puntería predictiva con tope de 22 px/t de `A_LANZA_PREDICTIVA` es el patrón que se repite. |
| Regla de contexto (Emperatriz: letal de día; Ojo: se va al amanecer) | Una sola regla legible por contexto, anunciada por el propio jefe (texto y rugido), nunca silenciosa; candidato natural: la **Ira de un ser exterior** de las fases 2 y 3. Hoy el mod no tiene regla de día/noche para este jefe: NO VERIFICADO. |

### 5.4 Qué NO copiar

- El letal sin aviso de la Emperatriz enfurecida: en el mod todo daño va después de un telegrafo.
- La muerte guionizada a 1 HP con jefe invulnerable: va contra la regla de la casa (el jefe muere por daño
  del jugador).
- Vidas de millones: son ruido de números, no diseño.
- Un pool de 17 en fase 2 sin ataque de puntuación: demasiada información nueva a la vez.

## 6. LO NO VERIFICADO (lista completa)

1. Que los parches 1.4.4.6–1.4.4.9 no cambiaran la IA de la Emperatriz ni del Ojo respecto al código v1.4.4.5.
2. `Guide:Empress_of_Light_strategies`: no se pudo abrir (2 tiempos agotados); el dossier no incluye sus
   consejos de esquiva.
3. El paso de «daño base» a «daño final» por dificultad en la Emperatriz.
4. Diferencias de Fiesta para los dos jefes de vanilla, y el comportamiento del Ojo en mundos Remix.
5. Nombre exacto de cada sonido `SoundID` citado por número (3, 15, 36).
6. En el Mutant: nombres exactos de los ataques agrupados, si en Experto el pool es de 10 o 17, valores de
   modo Death, y toda cifra leída a través del extractor automático.
7. Qué ataques del mod son solo de Experto/Maestro (no se leyó esa parte del motor).

## 7. URLS QUE ABRÍ (para reproducir)

1. https://github.com/codingwatching/terraria-1.4.4.5-source-code
2. https://github.com/tModLoader/tModLoader
3. https://terraria.wiki.gg/wiki/Empress_of_Light
4. https://terraria.wiki.gg/api.php?action=parse&page=Empress_of_Light&prop=wikitext&format=json&formatversion=2
5. https://terraria.wiki.gg/api.php (búsqueda `action=query&list=search` de páginas de proyectiles)
6. https://terraria.wiki.gg/api.php?action=parse&page=Prismatic_Bolt&prop=wikitext&format=json&formatversion=2
7. https://terraria.wiki.gg/api.php?action=parse&page=Ethereal_Lance&prop=wikitext&format=json&formatversion=2
8. https://terraria.wiki.gg/wiki/Eye_of_Cthulhu
9. https://calamitymod.wiki.gg/wiki/The_Mutant
10. https://calamitymod.wiki.gg/index.php?search=Mutant&title=Special%3ASearch&fulltext=1
11. https://fargosmods.wiki.gg/index.php?title=Mutant_(boss)&action=raw

Intentos sin éxito: `https://terraria.wiki.gg/api.php?action=parse&page=Guide:Empress_of_Light_strategies&prop=wikitext&format=json&formatversion=2`
y, en sus dos primeras formas, `https://fargosmods.wiki.gg/wiki/Mutant_(boss)`.
