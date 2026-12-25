# Notas de la versión 6.250

- tModLoader 2026.10.3.1 · rama `main` · versión 6.250
- Archivo entregado: `AethonMod.tmod`, 40344140 bytes, md5 `78b56eca418ef3418cc18f41638f29b1`
- Compilación oficial: Compilation finished with 0 errors and 0 warnings
- Bancos de la casa: Los 18 bancos de la casa corrieron contra esta compilación y quedaron en verde: 769 comprobaciones, 769 bien, 0 mal.
- Publicación en GitHub: pendiente; este entorno no tiene credencial

## Qué cambia en la versión 6.250

### La cinemática final de Aethon Sellado

- **Aethon Recuerdo de luz persigue al jugador.** Su puesto está siempre a la espalda de la presa, en el lado
  contrario a donde mira (170 px por detrás y 46 por encima), y la alcanza porque corre más rápido que ella.
- **Aethon Recuerdo oscuro rodea a Aethon Sellado.** Da una vuelta completa alrededor del dios cada 5 segundos,
  a unos 300 px de su centro.
- **Los dos lanzan los proyectiles de la cinemática.** El de luz suelta 3 pernos cada 70 ticks y el oscuro 2 cada
  95; los pernos buscan al jugador sin virar más de 2,6 grados por tick y avanzan 10 px por tick. Con los dos
  recuerdos vivos nacen 103 pernos, 80 de ellos durante las tres figuras (lo comprueba el banco de las
  fases). Ninguno sale antes de que el dios suelte al jugador, mientras un recuerdo está naciendo ni una vez
  empezada la entrada al grimorio.
- **Aethon Sellado ya no lanza nada durante la cinemática.** El ataque de ira del jefe no se tocó.
- **Los recuerdos entran al grimorio.** En la fase ENTRADA (90 ticks) los recuerdos que siguen vivos dejan su
  puesto y se hunden en el cuerpo del dios; desde el primer tick de esa fase dejan de morder, de recibir daño y de
  disparar, y se apagan dentro; el que ya estaba muerto no aparece.
- **El grito y la bruma.** El dios grita (75 ticks) y su cuerpo se deshace en una bruma densa que se contrae
  hasta su propio centro (60 ticks).
- **El agujero rúnico supremo.** Nace en el centro exacto de la bruma y absorbe durante 5 segundos (300 ticks):
  tira del jugador hacia su núcleo (0,55 px por tick al lado del núcleo, 0,12 a 900 px) y traga partículas —dos
  cada 15 ticks, 40 en los cinco segundos— que aceleran de 4,5 a 8 px por tick y hieren al jugador si lo tocan.
- **La implosión.** El agujero implota en 60 ticks: el límite del campo (el aro con el shader de universo) se
  contrae hasta convertirse en un punto en el centro y el jugador pierde 100 puntos de vida, repartidos en esos
  60 ticks, sin que el agujero pueda matarlo. Al llegar el límite al centro, desaparece.
- **El colapso.** El agujero se contrae durante 45 ticks mientras su lente gravitacional se apaga en los primeros
  30.
- **El estallido.** Diez ondas expansivas empujan al jugador hacia fuera y le hacen 11 de daño cada una: cuatro
  rápidas (64 px por tick), tres más lentas (40 px por tick) y tres lentas (25 px por tick). Cada onda hiere una
  sola vez a cada jugador, solo si tiene 12 o más de vida, y nunca lo mata. Esta versión corrige dos fallos
  que encontraron las pruebas automáticas. El primero dejaba a una misma onda herir dos veces (el empujón
  llevaba al jugador hacia fuera y lo volvía a poner bajo el mismo frente en el tick siguiente): la máquina
  que manda recuerda qué ondas pasaron ya por cada jugador. El segundo se saltaba una onda cuando el jugador
  corría hacia el agujero y cruzaba el frente entre un tick y el siguiente: ahora se cruza el recorrido del
  frente con el del jugador. Las dos reglas se aplicaron también a las tres ondas del grito.

### El menú proyecta el mundo interior

- **El fondo del menú es el bioma del mundo interior**, con sus sombras de la página, su bruma y su sol de
  eclipse. En el mundo interior no cambia nada.
- **Las sombras del menú:** 1 por cada 10 niveles de despertar y 1 más por cada jefe devorado, con un mínimo de 1
  y un máximo de 33. En el mundo interior se siguen contando 1 por cada 20 niveles.
- **Las estadísticas se toman de todos los personajes guardados que lleven el grimorio del eterno** (en la mano
  o en la mochila): el nivel de despertar más alto y la unión de los jefes devorados. Si ningún personaje lo
  tiene, el menú muestra el paisaje base con una sombra.
- **La cámara del menú se desplaza despacio** (hasta 1400 px a cada lado del centro) y un viento suave mueve la
  bruma.

### El error al abrir el servidor multijugador

El registro que envió el usuario muestra `System.OutOfMemoryException` seis segundos después de entrar al mundo,
con 7,6 de 7,9 GB de memoria ocupados justo antes. No es un fallo del mod: el PC se quedó sin memoria. La
recomendación es cerrar los demás programas, ampliar la memoria RAM o dejar que Windows use un archivo de
paginación mayor. La regeneración del mod en el mundo interior pesa alrededor de 46 MB.

## Cómo funciona

- **La tabla de la cinemática** tiene dieciséis fases y dura 2910 ticks (48,5 segundos). Las siete últimas son
  las del final nuevo: ENTRADA, GRITO FINAL, BRUMA, AGUJERO, IMPLOSIÓN, COLAPSO y ESTALLIDO.
- **Cada recuerdo obedece a su dios.** Lee la fase y el reloj del dios en cada tick, y todas las máquinas de la
  partida ven el mismo puesto porque la cuenta solo depende de la fase y del reloj.
- **El agujero es un proyectil hostil** registrado en la lente de agujero negro del mod; el jugador preso dentro
  del aro recibe su tirón cada tick.
- **Las sombras del menú** se cuentan como «1 por cada 10 niveles de despertar (hasta el nivel 120) y 1 por cada
  jefe devorado», con un mínimo de 1 y un máximo de 33; en el mundo interior, 1 por cada 20 niveles.
- **La proyección es automática.** No hay un ajuste para activarla: el que tenga el grimorio del eterno en algún
  personaje guardado la verá en el menú.
- **La lectura de los personajes** se hace de uno en uno para no frenar el menú; si un personaje se borra o se
  cambia, las estadísticas se actualizan en ese mismo momento. El pintor del menú comparte el cuerpo del pintor
  del cielo interior, y si falla treinta veces seguidas el menú vuelve al fondo normal del juego.
- **Sin comprobación visual en el cliente.** En este entorno no se puede abrir el juego con gráficos, así que el
  menú y el fondo se comprobaron por compilación y por el banco `menu250` contra esta compilación, pero nadie los ha
  visto dibujados.

## Lo que midió el banco del final (`final250`)

- el banco encuentra en el mod al dios, al recuerdo, al perno que persigue y al agujero del final, y hay un muñeco activo
- la tabla de la cinemática es la de esta versión: dieciséis fases, 2910 t; el final entra tras la cámara (grito, bruma, agujero, implosión, colapso y estallido) y el estallido desemboca en el aturdido
- el agujero absorbe cinco segundos (300 t), la implosión dura un segundo (60 t), el colapso 45 t y el estallido 270 t
- la escala del agujero: nace en 0,12, llega a 2 en 25 t, se queda en 2 los cinco segundos, se hincha hasta 2,28 al implotar y vuelve a 0,12 al final del colapso
- fuera del agujero, la implosión y el colapso el agujero no existe (escala 0 y «no vive»)
- la lente curva entera mientras absorbe y mientras implota, y en el colapso se apaga en 30 t — antes que el agujero, que tarda 45
- son diez ondas: cuatro rápidas a 64 px/t, tres más lentas a 40 px/t y tres lentas a 25 px/t
- cada onda nace en su tick (4, 12, 20, 28, 52, 68, 84, 116, 136 y 156) y su frente no existe antes de nacer
- cada frente corre a su velocidad hasta los 2600 px del alcance y ahí se queda (nunca pasa)
- las diez ondas nacen dentro del estallido y la última llega al alcance antes de que acabe (tick 260 de 270)
- cada onda empuja hacia fuera con 6 px/t
- la implosión quita 100 puntos de vida en total, repartidos en los 60 t: nunca quita más de 2 de golpe, nunca devuelve vida y cada cuarto de segundo lleva 25
- el tirón del agujero según la distancia: 0,55 pegado al núcleo, 0,12 desde 900 px y proporcional por medio
- la ley de las ondas: 11 de daño con 12 o más de vida y nada por debajo (nunca mata)
- el límite del campo mide 2000 px de radio hasta el final del agujero y, en la implosión, se contrae hasta un punto en el centro (un radio que solo baja)
- el límite del campo se apaga al llegar al centro (entero hasta el tick 52 y apagado al acabar la implosión) y ya no existe en el colapso
- las partículas que caen al agujero van acelerando de 4,5 a 8 px/t y mueren en la garganta (100 px del centro); salen de a dos cada 15 t: 40 en los cinco segundos
- el perno de los recuerdos busca al jugador sin virar más de 0,045 rad por tick y sale a 10 px/t
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [primer dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [segundo dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
- [tercer dios
