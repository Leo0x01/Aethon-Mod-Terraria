# ESTADO v6.221 — Las Armas de la Librería, la densidad del dios y el rayo largo

**Carta del usuario:** «con lo nuevo crea nuevas armas, luego ponlas en una bolsa y dásela al jugador» ·
«el jefe Aethon Sellado necesita lanzar un número mayor de proyectiles» ·
«el ataque de rayo concentrado que hace debe llegar más lejos a la distancia, actualmente es muy corto».

**Resultado de los bancos del arnés sobre esta compilación: CON BANCOS EN ROJO O SIN TERMINAR**
(8 bancos en verde de 11 terminados · md5 del .tmod 09a6a6af695854bc2fd4febc8d94c47f).

## 1. Las siete armas de la librería

Nacen de la librería de estelas de la v6.220: cada proyectil lleva una receta de estela registrada
(`EstelasPintadasSystem`) o un haz por capas (`HazPorCapas`). Todas tienen receta de 10 madera, nombre
traducido en español e inglés, y se entregan además dentro de la bolsa.

| Arma | Daño | Clase | Uso (ticks) | Maná | Efecto de la librería |
|---|---|---|---|---|---|
| Aguja del Alba | 26 | Mágica | 9 | 4 | Estela delgada de brillo (alba); atraviesa 3 enemigos |
| Dardo del Trueno | 31 | Mágica | 16 | 6 | Estela de rayo; salta a 2 enemigos más (60 % de daño) |
| Farol de Lava | 40 | Mágica | 26 | 9 | Estela de lava; explota en 96 px y quema |
| Sílaba Suelta | 21 | Mágica | 18 | 5 | Estela de tinta; persigue al enemigo (480 px) |
| Barrido de Cometa | 34 | Cuerpo a cuerpo | 20 | — | Estela barrida (la más ancha); bumerán que vuelve |
| Faro de Plasma | 24 | Mágica | 10 (por golpe) | 3 | Haz solar de 5 capas, 720 px; quema |
| Faro de Escarcha | 21 | Mágica | 10 (por golpe) | 3 | Haz de escarcha de 5 capas, 720 px; escarcha |

El mod pasa de 14 a 19 clases de proyectil con estela de la librería.

## 2. La Bolsa de las Armas de Efectos

`BolsaDeLasArmasDeEfectos` (una bolsa de categoría más de la casa): viaja dentro de la Bolsa Maestra del
Cofre del Arsenal y, además, se entrega sola al jugador al entrar al mundo (`TestingPlayer.OnEnterWorld`),
sin duplicarla si ya se tiene. Al abrirla da solo las armas que falten.

## 3. El dios lanza más proyectiles

`AethonSelladoMotorDivino.DensidadDe` fija el multiplicador por la vida del dios: ×1,5 en la fase 1,
×1,75 en la fase 2 y ×2 en la fase 3. `Densos` redondea y nunca baja de una letra más por tanda.
Si la familia del sello llega a 600 miembros vivos, las tandas vuelven a su tamaño antiguo (válvula
`TOPE_DENSIDAD`) para que la partida no se ahogue.

| Tanda (antes) | Fase 1 (×1,5) | Fase 2 (×1,75) | Fase 3 (×2) |
|---|---|---|---|
| 2 | 3 | 4 | 4 |
| 3 | 5 | 5 | 6 |
| 4 | 6 | 7 | 8 |
| 5 | 8 | 9 | 10 |
| 6 | 9 | 11 | 12 |
| 8 | 12 | 14 | 16 |
| 9 | 14 | 16 | 18 |
| 10 | 15 | 18 | 20 |
| 12 | 18 | 21 | 24 |
| 14 | 21 | 25 | 28 |
| 16 | 24 | 28 | 32 |
| 20 | 30 | 35 | 40 |

Los totales por ataque: Letras cazadoras 28 → 44 · 52 · 56; Espiral 45 → 90 · 135 · 240; Jaula 14 → 21 · 25 · 32;
puntas de la estrella 24 → 36 · 44 · 64; Anillos 54 → 81 · 95 · 120; Espiral invertida 52 → 78 · 91 · 104.

## 4. El rayo concentrado llega más lejos

El cono del rayo pasa de 2600 a 6000 px (`LargoCono`) y lo que hiere y se ve pasa a 4560 px
(`AlcanceVisible`), con luces al 33 % y al 66 % del recorrido y margen de dibujo de 7000 px.
Sigue siendo un cono estrecho (semiangulo 0,28 rad).

## 5. La familia del sello se pinta en un solo lote

En cada fotograma el líder de la familia pinta a todas las letras (antes cada letra abría y cerraba
su propio lote de primitivas).

## 6. Comprobaciones del banco «densidad»

- DENSIDAD · MAL: la tabla de la densidad (Densos) se puede leer · método no encontrado
- DENSIDAD · MAL: el rayo manual vive hasta encenderse · murió antes de encender
- DENSIDAD · MAL: el ataque 20 del dios lanza su rayo en la partida real · no apareció en 900 t
- DENSIDAD · TABLA medida: letras de la familia nacidas por ataque en fase 1 · 2 · 3: ataque 0: 5 · 10 · 0   ataque 1: 33 · 39 · 42   ataque 2: 84 · 126 · 224   ataque 4: 160 · 207 · 396   ataque 5: 60 · 65 · 98   ataque 6: 23 · 27 · 34   ataque 7: 56 · 67 · 74   ataque 9: 78 · 91 · 208   ataque 10: 81 · 95 · 120   ataque 12: 190 · 291 · 331   ataque 16: 78 · 89 · 167   ataque 17: 39 · 46 · 54   ataque 18: 80 · 110 · 150   
- DENSIDAD · MAL: los 13 ataques con densidad disparan letras de la familia en las tres fases · sin letras 1
- DENSIDAD · BIEN: los ataques con total conocido lanzan MÁS letras que antes ya en la fase 1 (1:28 · 2:45 · 6:14 · 7:24 · 9:52 · 10:54) · ataques 6/6 · por debajo 0
- DENSIDAD · MAL: cada ataque lanza más letras en la fase 3 que en la fase 1 (sin que entre la válvula de 600) · sin crecer 1
- DENSIDAD · MAL: la familia del sello se pinta en UN lote por fotograma (el líder pinta a todos) · pases con 2+ letras 0 · máximo de lotes en un pase 0 · récord de letras juntas 0 · pases con más de un lote 0
- DENSIDAD · BIEN: ningún pase de la familia dejó cerrado el lote del juego · pases rotos 0

## 7. Los bancos de la versión

- v6221_armas · armas · 75 s ·  —  fin: ARNES_FIN 6 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 14 SONDA de la v6.221 · ninguna prueba de las armas hizo saltar el registro de la casa registro de la casa: FALLOS=15 · AVISOS=0 [t=10.77s] v6.221 · ARMAS · MAL — ninguna prueba de las armas hizo saltar el registro de la casa · fallos 14 (al empezar 0) [t=10.77s] VIOLACIÓN DEL LOTE en SONDA de la v6.221 · ninguna prueba de las armas hizo saltar el registro de la casa → ARNÉS EN ROJO 22883:registro de la casa: FALLOS=15 · AVISOS=0
- v6221_densidad · densidad · 470 s ·  —  fin: ARNES_FIN 6 NaN=0 · auto-daño al jefe: 6 veces / 41708800 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 8 registro de la casa · el mod registró 1 FALLO(s) nuevos (t=331): 1 logged failures (1 distinct) — check tModLoader-Logs. registro de la casa · el mod registró 1 FALLO(s) nuevos (t=8539): 2 logged failures (2 distinct) — check tModLoader-Logs. registro de la casa: FALLOS=6 · AVISOS=0 [t=5.52s] VIOLACIÓN DEL LOTE en registro de la casa · el mod registró 1 FALLO(s) nuevos (t=331): 1 logged failures (1 distinct) — check tModLoade [t=142.32s] VIOLACIÓN DEL LOTE en registro de la casa · el mod registró 1 FALLO(s) nuevos (t=8539): 2 logged failures (2 distinct) — check tModLo → ARNÉS EN ROJO 23215:ARNES [t=5.52s] VIOLACIÓN DEL LOTE en registro de la casa · el mod registró 1 FALLO(s) nuevos (t=331): 1 logged failures (1 distinct) — check tModLoader-Logs. 23374:ARNES [t=142.32s] VIOLACIÓN DEL LOTE en registro de la casa · el mod registró 1 FALLO(s) nuevos (t=8539): 2 logged failures (2 distinct) — check tModLoader-Logs. 23455: registro de la casa · el mod registró 1 FALLO(s) nuevos (t=331): 1 logged failures (1 distinct) — check tModLoader-Logs. 23457: registro de la casa · el mod registró 1 FALLO(s) nuevos (t=8539): 2 logged failures (2 distinct) — check tModLoader-Logs. 23462:registro de la casa: FALLOS=6 · AVISOS=0 23484:[t=5.52s] VIOLACIÓN DEL LOTE en registro de la casa · el mod registró 1 FALLO(s) nuevos (t=331): 1 logged failures (1 distinct) — check tModLoader-Logs. 23643:[t=142.32s] VIOLACIÓN DEL LOTE en registro de la casa · el mod registró 1 FALLO(s) nuevos (t=8539): 2 logged failures (2 distinct) — check tModLoader-Logs.
- v6221_banco · banco · 150 s ·  —  fin: ARNES_FIN 0 → ARNÉS EN VERDE
- v6221_mbanco · mbanco · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_vacio · vacio · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_guardado · guardado · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_red · red · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_vidadios · vidadios · 25 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_estelas · estelas · 60 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 1 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN ROJO 23194:registro de la casa: FALLOS=0 · AVISOS=0
- v6221_rc2 · ai · 110 s · 8;19;20 —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_montura · montura · 110 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 2 veces / 2 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE

## Previsualizaciones

Fotogramas dibujados por el arnés y revisados por código (tamaño y proporción de píxeles pintados);
en esta sesión no se pudieron ver las imágenes:

- Armas con sus estelas: `previsualizacion_armas_v6.221.png` (no disponible).
- Densidad del dios: `previsualizacion_densidad_v6.221.png` (no disponible).


## Lo que esta versión NO tiene verificado (por eso no se publica aún)

- Los bancos nuevos «armas» y «densidad» quedaron en rojo (15 y 6 comprobaciones fallidas).
- Las armas: en el banco los muñecos no recibieron el golpe de la Aguja, del Dardo ni del Barrido
  (solo la explosión del Farol hirió), los faros no llegaron a encender y las estelas nuevas no
  juntaron puntos de camino. Falta averiguar si la causa es el objetivo de prueba del banco o las armas.
- El rayo: el banco no consiguió encender ni el rayo manual ni el del ataque 20; el alcance de 4560 px
  sale del código (constantes y cono de colisión), no de una partida medida.
- El lote único de la familia y la tabla de la fórmula: el banco no pudo leerlos (reflexión fallida).
- Densidad medida: el ataque 0 dio 0 letras en la fase 3 (fallo de la medición) y los ataques 1 y 2
  quedaron por debajo de los totales teóricos (33 · 39 · 42 frente a 44 · 52 · 56; 84 · 126 · 224
  frente a 90 · 135 · 240). Todos los ataques con total conocido superan el número anterior.
- El .tmod de esta carpeta es una versión de trabajo: no está en main ni tiene release.
