# Investigación de la tercera referencia (Meowzers Boss Fight) — v6.201

**Fecha**: 4 de diciembre de 2026 · **Método**: el usuario subió el mod instalado (`upload/MeowzersBoss.z01/.z02/.zip`).
El zip trae el mod **compilado** (`MeowzersBoss.dll` + `.pdb`, el `extract.log` dice «El modder ha decidido no
incluir su código fuente»): se fusionaron los volúmenes (`zip -s 0`), se descomprimió en
`refs/meowzers_v6201/contenido/` (tratado como datos: nunca se ejecuta) y se descompiló con ilspycmd 9.1 a
`refs/meowzers_v6201/decompilado/` (61 archivos, 12 316 líneas). **Nada de ese material se copia al mod**: esta
nota vive en `tools/` porque las fuentes de referencia solo se consultan aquí.

## Hechos públicos confirmados

- Mod de encargo de Zenovia, jefe único pos-Señor de la Luna + arma multimodo (Quasar Spear), música de DM Dokuro,
  Workshop id 3823322489, publicado el 19-oct-2026 (esto ya estaba en la nota v1).
- Vídeo de Gameraiders101101: seguía sin poder verse (muro de inicio de sesión); ahora es irrelevante: **el propio
  mod es la fuente primaria**.

## Lo que dice el código descompilado (Meowzers.cs, 1664 líneas)

### El esqueleto de la IA (patrón de máquina de estados con sub-estados de preparación)

- Estados: `Idle` → `X_Start` → `X` → `AttackEnd` → `Idle` … por cada ataque. **Todo ataque tiene su sub-estado
  `_Start`** (30–160 t) donde el jefe solo se coloca con easings (`InOutSine`, `InOutExpo`) y telegrafía (la lanza
  crece girando 4π hacia el jugador, el «squish» 1.1×0.9 anticipa el impulso). El daño SIEMPRE llega después de la
  telegrafía.
- `Idle` dura 25 t exactos: flota con seno, se endereza, suelta polvo de estrellas cada 8 t, y al acabar
  `ChooseAttack()` + `IncreasePatternAndLoopBack()`.
- **Ciclo FIJO por índice, no aleatorio**: `Pattern` (ai[2]) suma 1 y hace módulo — fase 1: 3 ataques en bucle
  (HellstarRain → QuasarSpear → PunisherBlow); fase 2: 6 en bucle (GodPunisher, HellstarRain, PunisherBlow,
  Collapse, QuasarSpear, Supernova). Con dos EXCEPCIONES puntuales: PunisherBlow encadena al azar 50/50 hacia
  QuasarSpear o HellstarRain, y el `AttackToTest` permite forzar un ataque (herramienta de depuración del autor).
- **Dos fases al 50 % de vida** (`IsInPhase2`), con cambio de música. No hay tercera fase.
- **Anti-cheese de 5 minutos** (`_instadeathTimer >= 18000`): fuerza `BlueStar_Start` (estrella azul de daño 9000,
  instadeath anunciado). El jugador tiene reloj: o matas o te mata.
- **El jefe NO muere por daño**: `HitEffect` clava `life = 1` si llega a 0. Al quedar a 1 entra `Desperation` y
  muere POR SÍ MISMO tras 1400 t (con `NPCLoot()` manual). La victoria es un guion, no un golpe.
- **Sin daño de contacto** (`CanHitPlayer` devuelve `_contactDamage`, apagado por defecto): el jefe nunca «muerde»
  al pasar; solo sus proyectiles pegan.
- `Despawn` suave: 120 t elevándose con `SmoothStep`, encogiendo al final, sin matar a nadie.
- Red: `SendExtraAI` sincroniza 4 datos (2 vectores + 2 floats); `SwitchState` solo en host con `netUpdate`.

### Los ataques (daños de las propiedades: 30–60; contacto 150)

1. **HellstarRain** (480 t): lluvia de estrellas desde 800 px arriba del jugador, ±800 px de margen, cada 7 t
   (cada 15 si el jefe está encima del jugador — piedad cuando hay solape), 1/16 de probabilidad de una estrella
   extra justo en la X del jugador. Velocidad 5–7 hacia abajo con 25° de inclinación.
2. **QuasarSpear** (160 t de carga + 65 de embestida): la lanza TELEGRafia la línea 160 t (línea de flor que
   apunta al jugador con lerp 0.3), embiste a velocidad decreciente 65→0 midiendo `_traveledDistance` contra la
   distancia al jugador, y al pasar suena «QuasarBoomReady» + círculo de encogimiento. **Después** suelta
   `QuasarSpear_Stars`: 64 estrellas radiales (giro completo + jitter aleatorio de ±π, rapidez ×0.4–2) + 16 de
   corto alcance circular — la explosión SIEMPRE después de la embestida, nunca antes.
3. **PunisherBlow**: 12 estrellas en círculo de 384 px ALREDEDOR DEL JUGADOR (nacidas con ai[1]=whoAmI del
   jugador) que lo orbitan 230 t cerrándose despacio (rotación 0.05→0) y estallan al final (escala ×1.1/t). El
   círculo castiga el quietismo: hay que atravesarlo.
4. **GodPunisher** (400 t, solo fase 2): espiral doble — cada 7 t (t>30, t<240) dos estrellas SIMÉTRICAS
   (velocidad y su negada) girando 2π/180 t: dos brazos que barren la arena. A velocidad 2: legible.
5. **Collapse** (360 t): estrella que colapsa en agujero negro (escala seno 15 t in, 60 t out) que aspira
   suavemente al jugador más cercano (velocidad 5–25 según distancia, lerp 0.1 — se puede nadar en contra) y
   escupe escombros desde 2000 px cada 4 t hacia dentro, con sacudida de cámara de 64. El «aspirado» tira
   despacio: no es un imán que atraviesa paredes de balas.
6. **Supernova** (120 t de carga + 900 t): el jefe se planta a −232 px y dispara UNA columna vertical
   (`SupernovaBeam`) con aviso de línea blanca 120 t antes.
7. **BlueStar** (instadeath): 120 t creciendo (expo), se arma en 70–120 t, latigazo de polvo cada 15 t con
   sacudida 32, y a los 210 t estalla en `BlueStarBoom`. Daño 9000: sin rodeos, pero anunciado 3.5 s.
8. **Desperation** (la muerte, 1400 t): `NeutronStar` clavada al jefe: círculos de 12 en dos ángulos
   alternados, ráfagas cada 60→5 t (acelera con el tiempo) y el cielo oscurece (`SkyIsFalling` pegado al
   jugador). El jefe ya está muerto: esto es el aplauso final.

### Detalles de implementación de los proyectiles (lo que los hace sentir vivos)

- **TrailCacheLength 16–32 con TrailingMode 2/3**: cada estrella deja estelas por el motor de vanilla; el
  `DrawBasicAfterImage` de su `DrawUtilities` pinta 2 capas de after-image con color intermedio
  (`Lerp(Primary, Secondary, ratio)`) y escala `SmoothStep(0.2, 0)` — se desvanecen hacia atrás, no hacia
  delante.
- **GodPunisherSpiralStar: 60 t parado (velocity=0) y arranca en t=61** — «se arma, luego vuela»; y gira
  2π/360 cada tick entre t=60 y t=420 con `extraUpdates=0` a mitad de vida (frena en la segunda mitad:
  primero barrido, luego nube lenta).
- **PunisherBlowStar** orbita con `_offset` rotado `Lerp(0.05, 0, SmoothStep(Timer/240))`: el círculo gira al
  principio y se congela al final — trampa que se cierra.
- **SkyIsFalling** es un proyectil de 1 px PEGADO AL JUGADOR (`Center = LocalPlayer.Center`) que solo dibuja dos
  bandas de cielo (negra → color) con `dstRect` del ancho de la pantalla ×2: el cielo entero responde al estado
  del combate. En servidor dedicado esto sería invisible (usa `Main.LocalPlayer`): confirmación extra de que la
  referencia asume cliente.
- Paleta: `PrimaryStarColor`, `PrimaryStarColor2`, `SecondaryStarColor` con osciladores `Osc(0..1, Hz)` por
  `whoAmI` — cada estrella parpadea con fase propia, el enjambre nunca parpadea al unísono.
- **Escala 0.001 al nacer** en casi todo: nada aparece «ya hecho», todo brota.
- Sonidos por estado (carga, suelta, impacto) con `PitchVariance` 0.25–0.5: mismo sonido, nunca igual.

## Qué se aplicó a Aethon Sellado (y qué NO)

Ya estaba en v6.200/201 por diseño propio del motor: ciclo fijo fase 1 / pool aleatorio fases 2–3, telegrafía
antes del daño (avisos de zarpazo, telegraph del dash, anillo-jaula), sin geometría plana (todo son primitivas
orgánicas de la casa), negro y morado.

De este estudio, la v6.201 ya incorpora por coincidencia de diseño: nacimiento con escala 0→1 y easings en la
cinemática; predicción de la presa con tope de 22 px/t; el «paso 0» garantizado para el primer tick de cada
ataque (la referencia lo resuelve con sub-estados `_Start` explícitos — nuestro equivalente es la
normalización `_mPaso<0 → 0` + los `_Start` internos de cada ataque).

**Decidido NO copiar** (reglas de la casa): la estrella azul de daño 9000 (castigo sin aviso justo), la vida
clavada a 1 con muerte guionizada (nuestro jefe muere por daño del jugador), el cielo global pegado al jugador
(proyectil invisible en servidor). Ideas que SÍ valen para el futuro, ya anotadas en la lista de ideas del
proyecto: piedad por solape (el jefe suelta menos si está encima del jugador), aceleración de la desesperación
con el tiempo (60→5 t), y el contador de tiempo de combate visible (anti-cheese anunciado).

## Veredicto

La coreografía de la referencia es una máquina de estados limpia con sub-estados de preparación, ciclo fijo por
índice con dos encadenamientos puntuales, dos fases al 50 %, anti-cheese a los 5 minutos y muerte guionizada.
La v6.201 de Aethon ya cumple el espíritu (telegrafía, ciclo legible, familia orgánica propia) con su propio
vocabulario visual (bruma, tentáculos, colmillos) y sus propias reglas (minion para todo ojo, rayo concentrado
para todo rayo, nada de círculos planos).
