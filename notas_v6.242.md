# v6.242 — EL ALTAR SIEMPRE LLEGA

Versión cerrada el 21 de diciembre de 2026. Compilada con tModLoader
2026.09.3.1: 0 errores, 0 warnings. Archivo `AethonMod_v6.242.tmod` ·
md5 `2eabf8c7611cc64a51f9fe9f3b5e9e20` · 40.294.484 bytes.

Esta versión nace de perseguir hasta el final los últimos fallos del banco
de La Llegada, que resultaron ser cuatro errores distintos escondidos detrás
de un mismo síntoma («el altar no llega»), más una excepción nula que salía
en cada corrida del arnés.

## 1. El altar de la consagración siempre llega

- **El cactus también se retira.** Un cactus en las celdas del altar dejaba
  el evento sin altar en los terrenos con cactus. Ahora se tala, igual que
  los árboles, palmeras y árboles de setas.
- **Los anclajes, por distancia de verdad.** El orden antiguo probaba toda
  la fila del suelo (hasta ±3 columnas del punto) antes de subir una fila:
  en un escalón ganaba un anclaje lejano y plano en vez del cercano y
  elevado, y el altar acababa demasiado lejos del punto. Ahora gana el
  más cercano: primero la distancia real (dx²+dy²) y, en el empate, el
  plano y la izquierda. El rango se mantiene en ±3 columnas y ±4 filas.
- **La escritura directa.** Quedaban terrenos honrados (celdas libres,
  apoyo de hierba sólida) donde TODOS los anclajes rebotaban: el ancla
  heredada del estilo de la tile pide algo que la llegada no promete, y ni
  siquiera la colocación forzada del juego los acepta. Cuando el intento
  normal no prende, la llegada valida por su cuenta (las seis celdas del
  2×3 sin tile ni líquido, suelo de verdad bajo las dos columnas de la
  base) y escribe las seis tiles directamente, con el marco correcto del
  mueble — el mismo mecanismo interno del juego, sin su validación.
- **La segunda pasada despeja.** Y quedaba lo más difícil: terrenos donde
  un bloque sólido (una piedra, un saliente de hierba) ocupaba una celda
  del único anclaje válido. Si ninguna pasada prendió, la segunda retira
  los sólidos de las celdas del anclaje elegido: el altar tiene que
  llegar. Los cofres, las plataformas y las puertas nunca se tocan (no
  son tiles sólidas).
- **El activo también muere sin pico.** El altar activo del mundo podía
  desaparecer sin que nadie lo picara (devorado por el propio grimorio,
  una bomba, una edición del mundo) y las coordenadas seguían apuntando a
  un altar fantasma: todos los altares vivos quedaban «inactivos» y a
  merced del devorador. Ahora, con el mismo latido del faro (cada 60
  ticks), se comprueban las seis tiles del activo; si ya no está, la
  autoridad promueve al primero que quede vivo.

## 2. La excepción nula de cada corrida

`EcoRed.AnunciarAlPortador` (y `AnunciarMundo`) llamaban a `Main.NewText`
en la rama de «un solo jugador». El arnés corre el juego como servidor
dedicado con `netMode` 0: esa rama se activaba y `Main.NewText` reventaba
sin chat en el proceso — una excepción de referencia nula en cada corrida
del banco. Ahora ningún aviso llama a `Main.NewText` en servidor dedicado.

## 3. La segunda pasada de auditoría, cerrada

- El espíritu flotante leía el hambre del ÚLTIMO portador que hizo tick en
  el servidor (campo compartido por tipo de libro); ahora lee el hambre de
  SU dueño, guardada por jugador.
- La devoración del doble, sin jugador vivo, apagaba una pendiente POR
  CERCANÍA: podía llevarse la de otro jugador dormido cerca. Ahora usa el
  nombre guardado en el propio libro; la cercanía queda de último recurso.
- La Tinta del Cometa devolvía «sin hueco» en silencio: el jugador no
  sabía por qué no pasaba nada. Ahora avisa (nueva clave de localización
  `Caida.TintaSinHueco`, en los dos archivos).
- El comentario del reloj del grimorio dormido decía una mentira («los
  pulsos conservan su periodo»): la vuelta de 20 944 ticks los adelanta
  hasta 44 ticks una vez por vuelta. El comportamiento se queda (son solo
  el `netUpdate` y un chequeo de cercanía; la alternativa saltaría el
  balanceo 4 px), pero el comentario ya dice la verdad.
- El archivo `en-US` de localización es, POR DISEÑO (v6.56.6, ver su
  encabezado), una copia en español del `es-ES` para que el juego nunca
  muestre claves crudas. Las claves que la v6.241 había traducido al
  inglés vuelven al español, como manda el diseño del archivo.

## 4. El chequeo del arnés

El chequeo «el libro flota centrado sobre el altar que trajo» elegía EL
ALTAR MÁS ALTO de una zona de ±14 tiles alrededor del libro. Los altares
de la llegada se acumulan por el mundo y el más alto podía ser uno VIEJO
de otro caso (los fallos «el libro a N px de su altar»). Ahora elige el
MÁS CERCANO al libro y deduce la columna izquierda del mueble mirando la
vecina de la celda elegida.

## 5. Cómo se comprobó

- Compilación: 0 errores, 0 warnings.
- Auditoría de texturas: FALLOS 0.
- Paridad de localización es-ES / en-US: FALLOS 0.
- Bancos del arnés sobre el binario entregado: ver el informe de
  continuación (`INFORME-CONTINUACION-v6.242.md`). El banco de La Llegada
  quedó en VERDE con las 118 comprobaciones — la primera vez que cierra
  perfecto desde que existe el evento.

Límite de esta verificación: no hay pantalla en este entorno. Todo se midió
con el arnés sobre un servidor dedicado; el aspecto del altar, de la bruma
y de la interfaz no se vio con los ojos. El diagnóstico que guió los
arreglos se retiró del código entregado.
