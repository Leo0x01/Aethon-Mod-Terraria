# v6.234 — LA ESTRELLA, LOS BORDES DEL HAZ Y EL ATAQUE DEFINITIVO

**La estrella básica del grimorio sigue al cursor** cuando la inteligencia del libro se pone en «Seguir al cursor» (antes seguía cazando a la presa).

**El daño de la Ira de un Ser Exterior llega a los bordes del haz del grimorio**: cubre el cuerpo entero del haz que se dibuja, hiere a lo que lo toca y no sale de él. El rayo que lanza el dios se dejó como estaba a propósito: dibuja un conducto enorme y hiere con un cono estrecho para que se pueda esquivar.

**La Ira de un Ser Exterior de Aethon Sellado es un ATAQUE DEFINITIVO** con las tres geometrías:
- Aethon se coloca en el centro con la cámara fija en él, y cuatro haces en los bordes de la pantalla encierran al jugador;
- los once ojos miran hacia abajo, disparan sus rayos y ensamblan el cubo desde seis caras sueltas;
- el cubo, el dodecaedro y el icosaedro rotan en el centro mientras Aethon se oculta detrás y llueven runas en órbita horaria; cada figura hace su propio barrido con un **haz nuevo cuyo fondo es el universo de las caras del cubo** (con paralaje): el cubo hace la vuelta larga y la corta al revés, el dodecaedro solo la corta y el icosaedro la larga, y cada una implosiona;
- la implosión del icosaedro lanza cuatro haces especiales que giran en sentidos opuestos; al estallar salen dos frentes de onda expansiva y desaparece todo;
- la cámara vuelve, el grimorio persigue al jugador, lo aprisiona con las sombras de la página y le lanza una Ira que lo deja en 1 de vida;
- Aethon queda aturdido 2 segundos y luego sigue su coreografía normal.

El ataque completo dura 28 segundos. **No se lanza tan seguido**: sale al cruzar el 66 % y el 33 % de vida, como máximo dos por pelea y con 25 segundos de enfriamiento entre el final de uno y el nacimiento del otro.

## ESTADO — 17 de diciembre de 2026

**Compilación:** `Compilation finished with 0 errors and 0 warnings` (versión 6.234).

**El binario:** md5 `8d24e7a96645bf6866d9d53ac234380e`, 40 274 205 bytes.

**El arnés:** el banco de esta versión (`definitivo234`, en `tools/arnes_v6224/V6234.cs`) pasó sus 50 comprobaciones sobre este binario, con 0 excepciones. Mide las diez fases y sus duraciones exactas, el cerco y su muro, la lluvia horaria, los barridos de cada figura, los cuatro haces del estallido, la Ira final sin daño, el jugador a 1 de vida sin morir, los 120 t de aturdido, el hierro del dios, el enfriamiento de 1500 t y el máximo de dos. Los bancos de las versiones anteriores `figuras233`, `recuerdo222`, `guardado`, `red`, `vacio` y `vidadios` también quedaron en verde sobre este binario; `densidad` quedó en verde (19 de 19) sobre la compilación inmediatamente anterior, que solo se diferencia en los dos nombres nuevos de proyectil.

**Auditorías:** texturas 0 fallos · paridad de localización 0 fallos.

**Lo que el arnés no puede ver:** este sandbox no tiene gráficos ni audio. El haz nuevo con el universo de fondo, la cámara fija, el ensamblaje del cubo, las figuras dentro del definitivo, la onda expansiva y el vaivén del aturdido solo se comprueban por su código; hay que verlos en el juego. El documento `ATAQUE-DEFINITIVO-v6.234.md` trae la lista de qué mirar.
