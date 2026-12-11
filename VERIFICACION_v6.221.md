# VERIFICACIÓN v6.221

Compilación: 0 errores y 0 avisos · md5 del .tmod instalado 09a6a6af695854bc2fd4febc8d94c47f (el esperado 09a6a6af695854bc2fd4febc8d94c47f).
Resultado de los bancos: **CON BANCOS EN ROJO O SIN TERMINAR**.

## Banco «armas» (sin jefe)

- ARMAS · BIEN: las siete armas de la librería existen en el contenido del mod · resueltas 7
- ARMAS · BIEN: cada arma dispara SU proyectil de la librería con daño y uso propios · armas 7/7
- ARMAS · BIEN: las siete armas tienen su receta de 10 madera · recetas 7/7
- ARMAS · BIEN: las siete armas tienen nombre traducido en el juego · nombres 7/7
- ARMAS · BIEN: las cinco armas con estela tienen receta propia de la librería (máscara del catálogo) · estelas 5/5
- ARMAS · BIEN: el mod apunta 19 clases de proyectil con estela (14 + 5 de la librería de armas) y ninguna queda sin resolver · registradas 19 · resueltas 19
- ARMAS · BIEN: la Bolsa de las Armas de Efectos contiene exactamente las siete armas (una de cada) · dentro 7 · propias 7
- ARMAS · BIEN: la bolsa viaja dentro de la Bolsa Maestra (el cofre de la casa) · lista sí
- ARMAS · BIEN: la Bolsa de las Armas de Efectos nace al entrar al mundo (el gancho real de la casa) · nacen 1
- ARMAS · BIEN: tras la recogida del juego la bolsa está en el inventario (una) · en inventario 1
- ARMAS · BIEN: entrar al mundo una segunda vez no duplica la bolsa · total 1
- ARMAS · BIEN: abrir la bolsa vacía entrega exactamente las siete armas (una de cada) · conteo 1 1 1 1 1 1 1
- ARMAS · BIEN: abrir la bolsa otra vez no duplica ninguna arma · conteo 1 1 1 1 1 1 1
- ARMAS · BIEN: al perder una de las armas, la bolsa devuelve solo esa · conteo 1 1 1 1 1 1 1
- ARMAS · MAL: la Aguja del Alba atraviesa a tres enemigos · heridos 000
- ARMAS · BIEN: la AgujaDelAlba deja estela de la librería con camino propio (2+ puntos) · puntos 17
- ARMAS · MAL: el Dardo del Trueno hiere al blanco y salta a otros dos (cadena de 2 saltos) · saltos 0 · heridos 000
- ARMAS · BIEN: la DardoDelTrueno deja estela de la librería con camino propio (2+ puntos) · puntos 20
- ARMAS · BIEN: el Farol de Lava explota: hiere y quema en 96 px y no alcanza a 230 px · heridos 110 · quemado el cercano sí
- ARMAS · MAL: la FarolDeLava deja estela de la librería con camino propio (2+ puntos) · puntos 0
- ARMAS · MAL: la Sílaba Suelta persigue al enemigo aunque salga en otra dirección · persigue sí · herido no
- ARMAS · MAL: la SilabaSuelta deja estela de la librería con camino propio (2+ puntos) · puntos 0
- ARMAS · MAL: el Barrido de Cometa sale, hiere, vuelve y regresa a la mano · volvió sí · en mano sí · herido no
- ARMAS · MAL: la BarridoDeCometa deja estela de la librería con camino propio (2+ puntos) · puntos 0
- ARMAS · MAL: el FaroDePlasma hiere por el haz cada 10 t a 400 px (sin proyectil de choque) · golpes 0 · vida perdida False
- ARMAS · MAL: el FaroDePlasma quema con Fuego a su blanco · buff no
- ARMAS · MAL: el haz mide 720 px con el cielo despejado · largo 0
- ARMAS · BIEN: el faro se apaga cuando el jugador suelta el botón · sigue activo tras soltar
- ARMAS · MAL: el FaroDeEscarcha hiere por el haz cada 10 t a 400 px (sin proyectil de choque) · golpes 0 · vida perdida False
- ARMAS · MAL: el FaroDeEscarcha quema con Escarcha a su blanco · buff no
- ARMAS · MAL: el haz mide 720 px con el cielo despejado · largo 0
- ARMAS · MAL: los seis proyectiles de las armas se dibujan 14 fotogramas seguidos con sus estelas sin caerse ni avisar al registro de la casa · fotogramas 14 · registro 13 (antes 0)
- ARMAS · MAL: ninguna prueba de las armas hizo saltar el registro de la casa · fallos 14 (al empezar 0)

## Banco «densidad» (con el dios)

- DENSIDAD · MAL: la tabla de la densidad (Densos) se puede leer · método no encontrado
- DENSIDAD · MAL: el rayo manual vive hasta encenderse · murió antes de encender
- DENSIDAD · MAL: el ataque 20 del dios lanza su rayo en la partida real · no apareció en 900 t
- DENSIDAD · TABLA medida: letras de la familia nacidas por ataque en fase 1 · 2 · 3: ataque 0: 5 · 10 · 0   ataque 1: 33 · 39 · 42   ataque 2: 84 · 126 · 224   ataque 4: 160 · 207 · 396   ataque 5: 60 · 65 · 98   ataque 6: 23 · 27 · 34   ataque 7: 56 · 67 · 74   ataque 9: 78 · 91 · 208   ataque 10: 81 · 95 · 120   ataque 12: 190 · 291 · 331   ataque 16: 78 · 89 · 167   ataque 17: 39 · 46 · 54   ataque 18: 80 · 110 · 150   
- DENSIDAD · MAL: los 13 ataques con densidad disparan letras de la familia en las tres fases · sin letras 1
- DENSIDAD · BIEN: los ataques con total conocido lanzan MÁS letras que antes ya en la fase 1 (1:28 · 2:45 · 6:14 · 7:24 · 9:52 · 10:54) · ataques 6/6 · por debajo 0
- DENSIDAD · MAL: cada ataque lanza más letras en la fase 3 que en la fase 1 (sin que entre la válvula de 600) · sin crecer 1
- DENSIDAD · MAL: la familia del sello se pinta en UN lote por fotograma (el líder pinta a todos) · pases con 2+ letras 0 · máximo de lotes en un pase 0 · récord de letras juntas 0 · pases con más de un lote 0
- DENSIDAD · BIEN: ningún pase de la familia dejó cerrado el lote del juego · pases rotos 0

## Todos los bancos sobre esta compilación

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

## Límites de esta verificación

- El arnés corre en servidor dedicado: mide la IA, los golpes, las estelas (puntos de camino) y el
  contrato de lotes, pero nadie vio las imágenes; los fotogramas se revisaron por código.
- Las armas no se han jugado a mano: los valores de daño y ritmo son los de la tabla.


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
