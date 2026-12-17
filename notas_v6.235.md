# v6.235 — LOS ERRORES DEL REGISTRO, LA ESTELA CON LA ANIMACIÓN DE LA IRA Y EL CINEMATOGRÁFICO EN FASE 3

**Arreglados los dos errores del registro de tu sesión**:
- el rayo del nacimiento del cubo fallaba 77 veces por partida («Draw was called, but Begin has not yet been called»): dibujaba en un lote cerrado. Ahora dibuja con una línea de la casa y la fase de los ojos se ve entera;
- cuatro armas (Tres Casas, La Última Palabra, Corona de Plumas y Derrame de Tinta) pedían seis texturas con nombres ajenos que nunca existieron: ahora usan las de la casa, con sus medidas.

**La estela del definitivo se lanza con la animación del ataque Ira de un Ser Exterior**: nace antes, y mientras la figura brilla carga 60 ticks con su línea de radar, el temblor de pantalla creciendo, la campanilla cada 36 ticks y la puntería siguiéndote; solo entonces enciende y barrea — en el mismo momento de siempre.

**Todo el cinematográfico es con Aethon Sellado en fase 3**: al cruzar el 66 % ya no pasa nada especial (sus tentáculos, como siempre), y el ataque definitivo completo sale una sola vez por pelea, al cruzar el 33 %.

**Justo antes del cinematográfico, el dios usa sus sombras de la página para atraerte hasta justo debajo de él**: las sombras bajan en espiral, te abrazan y te arrastran al punto donde luego convergen los rayos de los ojos y nace el cubo. El ataque completo dura ahora 30,5 segundos en once fases.

## ESTADO — 17 de diciembre de 2026

**Compilación:** `Compilation finished with 0 errors and 0 warnings` (versión 6.235).

**El binario:** md5 `186f47458b79fe01570906618f38b9de`.

**El arnés:** el banco del definitivo (reescrito para esta versión) pasó sus 37 comprobaciones sobre este binario: el 66 % deja 900 ticks sin nacer nada, el 33 % arranca el ataque solo 181 ticks después de bajar la vida, las once fases duran exacto, la atracción deja al muñeco a 0 px del punto bajo el dios con 7 sombras vivas, pasado el enfriamiento no nace un segundo y la coreografía sigue. Los siete bancos de las versiones anteriores (`figuras233`, `recuerdo222`, `densidad`, `guardado`, `red`, `vacio` y `vidadios`) también quedaron en verde sobre este binario.

**Auditorías:** texturas 0 fallos · paridad de localización 0 fallos.

**Lo que el arnés no puede ver:** este sandbox no tiene gráficos ni audio. La carga de la estela (temblor, campanilla y radar), la atracción de las sombras, el rayo del nacimiento ya dibujado, las texturas nuevas de las armas y el vaivén del aturdido hay que verlos en el juego; la lista está en `ATAQUE-DEFINITIVO-v6.235.md`.
