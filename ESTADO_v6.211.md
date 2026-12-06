# ESTADO DE LA v6.211 — EL ERROR DEL LOG + LA MONTURA ANDAR ESTELAR + LOS DOS JEFES

Fecha: 2026-12-06 · Repositorio: `Leo0x01/Aethon-Mod-Terraria` (rama `main`)

## LO QUE PIDIÓ LA CARTA Y QUÉ SE HIZO

| # | Lo que pidió la carta | Estado |
|---|---|---|
| 1 | «hay un error en el log» (client.log adjunto) | **HECHO** — curado |
| 2 | La montura con dash: estrellita cardinal de 9 puntas, luminosa, rastro de estrellitas de 4 puntas, dash con partículas blancas que se deslizan atrás | **HECHO** |
| 3 | SHIFT corto = dash normal; SHIFT sostenido 2 s = dash mantenido volando a esa velocidad | **HECHO** |
| 4 | El vuelo de dash consume 5 de maná por segundo | **HECHO** |
| 5 | El grimorio con nueva animación en modo montura (rodeando al jugador o cerca a su lado); ataques como en modo caza | **HECHO** |
| 6 | Buff «Andar Estelar»: +10 % al grimorio del eterno y minions; texto «en este punto solo eres energía» | **HECHO** |
| 7 | En modo montura solo se puede atacar con el Grimorio del Eterno (y armas con «Zenith» en el nombre) | **HECHO** |
| 8 | Buff «Presencia Estelar» a jugadores amigos y NPC no hostiles: +10 % de daño; texto «te encuentras en frente de algo no humano» | **HECHO** |
| 9 | El mismo icono para los dos buffs, hecho con la SForja y el taller | **HECHO** |
| 10 | El lore del ítem y el nombre «Andar Estelar» | **HECHO** (textual) |
| 11 | Recuerdos: localizar y eliminar las texturas de rectángulos planos de sus ataques | **HECHO** |
| 12 | Recuerdos: el rayo que lanza (la mirada del eterno) está mal — debe lanzar el rayo concentrado | **HECHO** |
| 13 | Recuerdos: mejorar coreografía/ataques con patrones geométricos | **HECHO** (3 patrones nuevos) |
| 14 | Sellado: que SI o SI lance el rayo concentrado en cada cambio de fase, con la misma animación del grimorio | **HECHO** |
| 15 | El arma nueva majestuosa e impresionante con «esta animación» (enlace de Facebook) | **HECHO** con advertencia |

## 1. EL ERROR DEL client.log

```
System.InvalidOperationException: Draw was called, but Begin has not yet been called.
   at ...SpriteBatch.Draw(...)
   at AethonMod.Content.VFX.LumenLib.Quad(...)
   at AethonMod.Content.VFX.LumenLib.Bloom(...)
   at ...AtaqueJefeProjectile.PreDraw(...) in AtaqueJefeDibujo.cs:line 475
```

**La causa**: el «corazón de luz» del estallido (añadido en la v6.210 al curar los rectángulos)
llamaba a `LumenLib.Bloom` — que dibuja con `spriteBatch.Draw` DIRECTO — desde la FASE 1 del
PreDraw, donde el lote de sprites de vanilla está ABIERTO (el contrato de la casa: en la FASE 1
solo se encolan quads; el vuelco abre su propio lote).

**La cura**: el corazón son ahora CUATRO CAPAS ENCOLADAS en `VFXCore.Quad` (las mismas
escalas/alfas internas de la librería: 1,00/0,70/0,46/0,28 y 0,10/0,17/0,28/0,50, con el
corazón interno virando a blanco) — el mismo look, cero riesgo de lote. Se revisó que los
DEMÁS `Bloom` del archivo viven en la FASE 2 (lote aditivo abierto: correctos).

## 2. LA MONTURA «ANDAR ESTELAR»

- **Los sprites** (SForja: `tools/gen_montura_andar_estelar_v6211.py`): ítem 30×30, icono de
  buff 22×22 (EL MISMO para los dos buffs — la carta), cuerpo 100×100 y frame de vuelo
  (la misma estrella rotada 20°: al alternar PARECE girar al avanzar). Verificación por
  código (`tools/qa_montura_v6211.py`): 9 puntas iguales cada 40° con valles hondos —
  se necesitaron 4 iteraciones (la anisotropía del dash rompía la cardinalidad; la lección
  quedó documentada en el generador).
- **El dash de dos tiempos**: SHIFT corto → dash normal (26 px/t que decae en ~0,37 s);
  SHIFT **sostenido 2 s** → EL VUELO DE DASH: velocidad constante de 21 px/t en el rumbo,
  **5 de maná por segundo** (repartido por tick, deuda acumulada; sin maná el vuelo muere
  con el aviso de maná). Nota: en servidor dedicado las teclas del jugador real no existen —
  la lógica corre del lado del cliente del jinete, como toda montura.
- **El rastro**: estrellitas de 4 puntas doradas (DustID.Enchanted_Gold con fadeIn: crecen al
  morir) siempre que se mueve, y en dash/vuelo 3 partículas blancas por tick que se deslizan
  hacia atrás MUY RÁPIDO (la carta) + la luz cálida permanente de la estrella.
- **El lore**, textual: «cuando se llega a este nivel dejas de ser lo que eras antes y te
  conviertes en algo mas, perdiendo lo que te hacia humano, ¿Que eres?».

## 3. LOS BUFFS Y EL MODO MONTURA

- **Andar Estelar** (el jinete): +10 % a TODO ataque (`FinalDamage *= 1,10` en los ganchos
  de golpe con ítem y con proyectil — cubre el grimorio, los minions y cualquier arma).
  Texto: «en este punto solo eres energía» (la carta pidió NO explicar el daño en el texto).
- **Presencia Estelar** (los demás): el jinete la aplica cada medio segundo a los jugadores
  amigos y los NPC no hostiles (pueblo, crítters, aliados) a 1250 px. Jugadores: +10 % en
  sus golpes; NPC no hostiles: +10 % por su GlobalNPC. Texto: «te encuentras en frente de
  algo no humano». **El mismo icono** que Andar Estelar (la carta).
- **La cerradura**: `CanUseItem` devuelve false para TODO salvo el Grimorio del Eterno y las
  armas con «Zenith» en el nombre (búsqueda por el nombre localizado, sin distinguir
  mayúsculas) — «no pasara nada» con cualquier otra arma.
- **El libro del grimorio** en modo montura: ora orbita (elipse 56 px) ora se queda cerca al
  lado (42 px, flotando), cambiando de ánimo cada 4 s, con hojas de luz dorada. Los ataques
  siguen siendo los del grimorio (el modo caza del arma no se toca: la carta dice «los
  ataques funcionarán igual que en el modo caza»).

## 4. AETHON SELLADO — EL RC2 SIEMPRE EN CADA CAMBIO DE FASE

- Al abrir la fase 2 (al terminar el cine del umbral, `PasoReposo`) y al terminar el rugido
  de la fase 3, `FirmarLaSentenciaDelUmbral` dispara EL RAYO CONCENTRADO GARANTIZADO:
  `RayoConcentradoDelDiosProjectile.Spawn` — **la MISMA animación del grimorio del eterno**
  (mismo shader de plasma, corona rúnica, soles y encuadre a la percusión), con el dios
  DETENIDO (estado de la sentencia) y daño creciente (1,35 en fase 2; 1,96 en fase 3).
- La orden viaja por la red (`_mSentenciaPendiente` en SendExtraAI) y el estado no duplica
  su propio disparo cuando la sentencia viene del umbral (`_mSentenciaYaFirmada`).
- El RC2 ALEATORIO de la v6.210 sigue además en los pools de fase 2/3 (la carta anterior).

## 5. RECUERDOS — LOS RECTÁNGULOS, EL RAYO Y LOS PATRONES

- **La Mirada es ahora EL RAYO CONCENTRADO** (la carta: «lo que debe lanzar es el rayo
  concentrado»): `EstadoMirada` dispara `JefeRC2Proj` (la MISMA animación del grimorio:
  carga 90 t → cono de 2600 px que barre ±1,5 rad → loop grave) en vez de `JefeMiradaProj`
  (el rayo del arma La Mirada del Eterno). El jefe queda quieto mientras sentencia; el
  anuncio actualizado en los 3 idiomas.
- **Los rectángulos planos restantes, eliminados**: los charcos de la base del Juicio
  (150×52 · 64×24), los del destello que cae (170×34 · 80×16) y su punta (90×40 · 40×18)
  → FLORES DE LUZ (`EstrellaLimpia` cruzadas: la grande al eje, la chica girando, el
  corazón blanco).
- **Los patrones geométricos** (la carta: «tienes que darles patrones geometricos»):
  - EL JUICIO: la fila con jitter → **LA COLMENA HEXAGONAL** (6 vértices del hexágono + el
    corazón; la segunda tanda: LA ESTRELLA DE DAVID, dos triángulos entrelazados).
  - EL RAYO PRIMORDIAL: el abanico plano → **LA DOBLE HÉLICE** (dos brazos que se
    intercambian cada emisión y giran con el tiroteo — la trenza dibujada en el aire, con
    la puntería predictiva intacta).
  - LA NOVA: el anillo uniforme → **LA FLOR DE CINCO PÉTALOS** (r(θ)=1+0,34·cos(5θ), con
    anillos alternando el sentido de giro).

## 6. EL ARMA NUEVA — «SENTENCIA DEL AMANECER»

**Advertencia honesta**: el enlace de Facebook de la carta NO se puede abrir sin sesión, así
que la animación del video no se pudo ver — la animación usada es LA DEL RAYO CONCENTRADO
DEL GRIMORIO (la del RC2 de la casa: carga de glows apilados con la aguja, cono de 3500 px
con barrido cosenoidal, polvos cromáticos, kick de cámara), que es la más majestuosa del
mod y la que el propio mensaje de la carta venía tratando (el rayo concentrado).

El arma (`Content/Weapons/Definitivas/SentenciaDelAmanecer.cs`): mago · 260 de daño · 60 de
maná · dispara la ceremonia del RC2 **TRES VECES EN CADENA** — cada abanico muere y nace el
siguiente girado +25° (los tres barridos del amanecer). Regla de la casa: una ceremonia a la
vez. Receta: RC2 + Andar Estelar + 99 estrellas caídas + 12 lingotes lunares en la estación
lunar.

## 7. VERIFICACIÓN

- **Compilación**: «0 errors and 0 warnings» (gate del build).
- **Auditoría de texturas**: FALLOS: 0 (las 5 texturas nuevas de la montura — ítem, buff ×1
  compartido, cuerpo ×2 — viajan en el .tmod de 28,2 MB).
- **Sprites de la montura**: verificación geométrica por código — 9 puntas iguales cada 40°.
- **Arnés en servidor dedicado**: la pelea Sellado (el RC2 garantizado en cada cambio de
  fase) y el MODO MONTURA nuevo (monta al muñeco en la estrella y mide los buffs, el maná y
  la cerradura de armas) — ver `arnes/salida/` y `logs/arnes_v6211_*.log`.
- **Lo que NO se puede verificar aquí**: cómo se VE la estrella, el rastro y el arma en el
  cliente de verdad (nadie puede ver el juego en este sandbox), el tacto del dash y la
  dificultad. Todo lo anterior son mediciones de código y de servidor dedicado.

## 8. ARCHIVOS DE LA v6.211 EN download/

- `v6.211/AethonMod_v6.211.tmod` — el mod compilado.
- `v6.211/montura/` — los 4 sprites de la estrella (para verlos sin entrar al juego).
- Este informe: `ESTADO_v6.211.md`.
