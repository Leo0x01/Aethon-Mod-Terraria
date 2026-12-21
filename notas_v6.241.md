# v6.241 — LA LLEGADA QUE NO SE PIERDE Y LA PRIMERA GRAN CORRECCIÓN

Versión cerrada el 21 de diciembre de 2026. Compilada con tModLoader 2026.09.3.1:
0 errores, 0 warnings. Archivo `AethonMod_v6.241.tmod` · 40.295.694 bytes ·
md5 `b6758c4fd00630bacfa2c97fc04e47b7`.

Esta versión nace de la auditoría completa de la v6.238 (cuatro anexos: el
jefe Aethon Sellado, el Grimorio del Eterno, la persistencia y los ítems) y de
una segunda pasada hecha sobre los propios cambios. Cada corrección es mínima:
solo se tocó lo que la auditoría señalaba.

## 1. La Llegada (el evento de entrada al mundo)

- **Sin bruma no hay marca.** Si el mundo no tenía una ranura libre para el
  proyectil de la bruma, el nombre del jugador quedaba marcado como «ya le
  llegó» y los caminos automáticos (la primera noche, el primer vecino) no
  volvían a intentarlo. Ahora, sin bruma no se marca a nadie.
- **El jugador bajo tierra.** El punto de la llegada era siempre la
  superficie de la columna: quien entraba en una cueva veía el libro nacer a
  cientos de tiles por encima. Ahora, si el jugador está a más de 20 tiles
  bajo el suelo, el punto baja al primer suelo con aire (cinco tiles: el
  altar y el libro) que haya a su altura en esa misma columna.
- **Los troncos no son suelo.** Un árbol en la columna del punto contaba como
  terreno firme y el altar quedaba flotando o no se colocaba.
- **Un libro por destinatario.** Antes bastaba con que hubiera UN libro
  dormido en todo el mundo para que la llegada no se disparase: el segundo
  jugador nuevo se quedaba sin el suyo. Ahora solo frena el libro que ya
  espera a ese mismo jugador.
- **Cada libro renace sobre su altar.** El reconciliador reengendraba todo
  libro pendiente sobre el altar ACTIVO del mundo, que podía ser el de otro
  jugador. Ahora busca el altar que la llegada levantó junto a esa pendiente.
- **La hierba del escalón.** En una ladera de escalones cada columna tiene su
  suelo una fila más arriba y la hierba ocupaba una celda del mueble: el
  altar no se colocaba nunca. Antes de cada intento se retiran solo las
  tiles cortables (hierba, flores, antorchas) de las seis celdas del 2×3; la
  tierra y la piedra no se tocan. Si un árbol, una palmera o un árbol de setas ocupa una celda del altar, se tala desde ahí hacia arriba: la llegada despeja su sitio.
- **El destinatario, por su nombre y con la ventana del reconciliador.** El
  libro reconocía a su destinatario por el índice de su asiento, y un asiento
  lo ocupa otro jugador cuando el primero se va. En servidor dedicado ahora
  solo vale el nombre escrito en la pendiente, buscado en la misma ventana
  que usa el reconciliador (±96 px de ancho y ±140 px de alto: el libro
  flota sobre su altar, a unos 130 px de la pendiente que lo trajo).
- **La Tinta de la Llegada** se entrega al jugador al entrar al mundo (v6.240)
  y la bruma usa su posición real cuando su destino viaja en cero (v6.240).

## 2. Aethon Sellado (el jefe)

Morir con el jefe vivo ya no se cuenta como una victoria: el dios se disuelve
de inmediato, sin la cinemática de la muerte ni la montura, y el rugido y la
onda de pantalla se apagan. No se puede invocar al jefe con el jugador muerto.
La presa queda nula si su índice sale de rango, el direccionamiento de los
tentáculos se corta en la primera sombra viva y la columna del mapa se acota
a los límites del mundo. Se corrigieron comentarios falsos (número de hijas
de la corona, sombras que no se matan). Quedan sin tocar A5, A7, A9, A11,
A12, A13 y A14 (decisión de diseño, mundo interior de un solo jugador o
archivos que esta versión no abrió). La marca de derrota no viaja por red:
solo importa en el mundo interior, que es de un jugador.

## 3. El Grimorio del Eterno

El hambre, los momentos y los ticks sin matar se guardan por jugador y
avanzan en servidor dedicado. La experiencia se sincroniza para todas las
copias del grimorio (ranuras 0 a 57) y la caza funciona en servidor
dedicado. El daño de los niveles 113 a 120 vuelve a subir un 10 % por nivel
(+228 % en el 120) y los costes suben un 20 % desde el 113. Las puertas 105,
109 y 115 las pagan el Duque Fishron y el Gólem, de momento con multiplicador
×1 (el ×4/×3/×5 del texto espera a que exista el contador de esas muertes);
valen las muertes registradas con el mod activo, no las anteriores a
instalarlo. Se retiraron la línea «parejas día/noche» del tooltip y el hito
«+1 rayo extra» (ninguno de los dos tenía efecto en el código). La
Manifestación barre un rectángulo fijo de 1920×1080 px alrededor del
portador. En la red se corrigieron los receptores del cambio de hora, la
atribución del tiro al jugador que realmente lo envió y la validación de la
petición del cometa contra la Tinta.

Dos avisos de esta parte: el mensaje del hambre cambia de formato, así que
servidor y clientes deben llevar la misma versión; y en servidores sin
personajes guardados en el servidor, el hambre del servidor arranca en cero
en cada sesión y manda sobre la del cliente.

## 4. Persistencia

La marca de «ya tomó la Tinta» se pregunta y se responde entre cliente y
servidor (mensaje 18): la máquina con la lista (individual, anfitrión o
servidor) entrega y anota el nombre, y el cliente remoto recibe la respuesta.
El renacimiento del muñeco ocurre en el primer tick, después de cargar la
lista guardada. La clave del cazador de jefes y varios estáticos (aviso de
ira, préstamo y música de la oleada) quedaron limpios al descargar el mundo.
La promoción pendiente del altar activo se limpia al cargar y al descargar el
mundo: no se resuelve contra los altares del mundo siguiente.

## 5. Ítems

Los escritores de ítems solo usan las ranuras 0 a 49. «¿Tiene?» ya no cuenta
la basura y mira también el objeto en la mano y el equipado. El kit de
pruebas también se entrega en multijugador al jugador local. La Bolsa de la
Cría solo da las mascotas, el grimorio menor y la Tinta si el jugador no los
lleva. La fila superior del altar en `PlaceInWorld` se calcula dos filas
arriba. El reloj del grimorio dormido da la vuelta cada 20 944 ticks (ya no
crece sin límite) y el diagnóstico del festín se limita a 50 ranuras. Los
textos cambiados están en las dos localizaciones (es-ES y en-US).

## 6. La segunda pasada de auditoría

Sobre los propios cambios se hizo una pasada nueva: siete hallazgos, ninguno
alto. Corregidos en esta versión: la promoción pendiente que cruzaba de
mundo y la ventana del destinatario. Los demás quedan anotados, con su
motivo, en el informe de continuación.

## 7. Cómo se comprobó

- Compilación: 0 errores, 0 warnings.
- Auditoría de texturas: FALLOS 0.
- Paridad de localización es-ES / en-US: FALLOS 0.
- Bancos del arnés sobre el binario entregado: ver el informe de continuación
  (`INFORME-CONTINUACION-v6.241.md`).

Límite de esta verificación: no hay pantalla en este entorno. Todo se midió
con el arnés sobre un servidor dedicado; el aspecto del altar, de la bruma y
de la interfaz no se vio con los ojos.
