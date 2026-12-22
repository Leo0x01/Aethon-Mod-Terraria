# v6.243 — LO PENDIENTE DE LA AUDITORÍA CAMINA

Versión cerrada el 22 de diciembre de 2026. Compilada con tModLoader
2026.09.3.1: 0 errores, 0 warnings. Archivo `AethonMod_v6.243.tmod` ·
40.295.366 bytes · md5 `83384ba7cefd4c42fcf131daed6c02cd`.

Esta versión cierra los hallazgos pendientes de la auditoría que eran
accionables, y verifica que otros ya estaban curados.

## 1. El altar activo viaja por red (hallazgo D4)

Las coordenadas del altar activo (`AltarUnicoSistema.ActivoX/ActivoY`)
solo vivían en el guardado del servidor: cada máquina tenía las suyas y,
en un cliente, TODAS las copias del altar aparecían como «(ACTIVO)» en el
mapa. Ahora:

- Al `Registrar` (o promover) un altar, la autoridad lo cuenta a TODAS
  las pantallas: mensaje nuevo de EcoRed `MsgAltarActivo` (19; el 18 ya
  era el Tomo de Entrada).
- El cliente que entra al mundo lo PIDE (`EcoRed.PedirAltarActivo()` desde
  `OnEnterWorld`, junto al pedido de sus libros); la autoridad le contesta
  a él solo.
- `RecibirAltarActivo` fija las coordenadas en el cliente. La promoción
  tardía de la v6.242 (cuando el activo muere sin pico) también dispara
  el aviso, porque pasa por `Registrar`.

## 2. La presentación del libro llega al servidor (hallazgo D11)

La marca «ya me presenté» del Grimorio Dormido (`ai[3]`) se ponía a 1
solo en la máquina del cliente que abría el diálogo: el servidor no se
enteraba y su siguiente `SyncNPC` la borraba — el libro se presentaba
otra vez. Ahora el cliente se lo dice a la autoridad (mensaje nuevo
`MsgMarcarPresentacion`, 20): el servidor fija `ai[3]` y su propio
`SyncNPC` lo reparte a todo el mundo.

## 3. Los hallazgos A que quedaban

- **A9 — el plazo del drenaje.** El bocado de la trampa del Motor Divino
  usaba el plazo de inmunidad general (40 ticks) y se peleaba con
  cualquier golpe del jefe. Ahora usa el plazo de los jefes
  (`ImmunityCooldownID.Bosses`): la trampa muerde a su reloj.
- **A12 — los estáticos de diagnóstico.** Los contadores del cine de las
  brumas (`Nacidas/Llegadas/Disueltas/PeorErrorDeLlegada`), de la familia
  del sello (`LotesDelUltimoPase`, `PasesDeLaFamilia`… y el líder del
  pintado) y del haz (`UltimoGolpe` por jugador) cruzaban de un mundo a
  otro. El sistema nuevo `LimpiezaDeDiagnosticoSistema` los devuelve a
  cero al salir del mundo.
- **A14 — el ojo soldado pasa por la muerte.** `MorirEnTinta()` apagaba
  el NPC sin llamar a `NPC.checkDead()` — se perdía el ciclo de muerte
  del motor. Es luz del dios, no carne: sin botín ni gore, pero con el
  ciclo completo.

## 3½. La excepción que quedaba en cada corrida

El banco de La Llegada contaba «1 excepción ajena a la sonda» corrida
tras corrida: el arnés simula un jugador local DENTRO del servidor
dedicado para probar el uso de los ítems (pone `netMode` 0 y `dedServ`
false), y en esa ventana el aviso por chat de `AnunciarAlPortador`
llamaba a `Main.NewText` con el chat del dedicado — sin contenedores —
y reventaba. El arnés protege su propia cámara con un chat mudo, pero
no esta ventana. Ahora los dos avisos por chat de EcoRed se intentan y,
si el proceso no tiene chat de verdad, no pasa nada: sin chat no hay
aviso, y eso no es un fallo del juego. El banco quedó en 0 excepciones
ajenas.

## 4. Lo que resultó ya corregido (verificado en esta pasada)

- **A7** (`Main.player[NPC.target]` sin acotar): ya tiene la guarda de la
  sombra en los cuatro puntos (v6.241).
- **D14** (comentarios y números que mentían): el «slot 58 es la
  papelera», el ancla del `PlaceInWorld`, los «veintinueve bolsas», los
  «catorce alas», los «once bastones rúnicos», los «ocho desgarros», el
  tooltip de la Cría (con la Tinta) y el de la Tinta (con la entrega de
  entrada) — todo ya dice la verdad (v6.239–v6.241).

## 5. Lo que queda y por qué

- **A5** (la victoria del Sellado no registra progresión y el único
  botín es la montura) y las decisiones **B2** y **A11**: son decisiones
  de diseño del dueño del mod (qué debe soltar el jefe del nivel 120; si
  la gota que anula los momentos también anula el hambre guardada). No
  son mías.
- **A13** (texturas pedidas dentro del dibujo del definitivo): el código
  ya tiene la guarda de tres intentos con caché; mover la carga a
  `SetStaticDefaults` sin una pantalla para verificar el resultado es
  más arriesgado que el tirón de un solo fotograma del jefe. Se deja con
  su mitigación.
- La ofrenda física de un cliente remoto que se pierde al reconectar y
  los relojes de la máquina del grimorio compartidos por tipo de libro:
  abiertos, documentados.

## 6. Cómo se comprobó

- Compilación: 0 errores, 0 warnings.
- Auditoría de texturas: FALLOS 0. Paridad de localización: FALLOS 0.
- Bancos del arnés sobre el binario entregado: ver
  `INFORME-CONTINUACION-v6.243.md`.

Límite de esta verificación: no hay pantalla en este entorno. Todo se
midió con el arnés sobre un servidor dedicado; el aspecto del mapa del
cliente con el «(ACTIVO)» correcto y la doble presentación del libro se
verificaron por lógica de red, no con los ojos.
