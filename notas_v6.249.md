# Aethon, el Grimorio Eterno — notas de la versión 6.249

- Compilado con tModLoader 2026.09.3.1; código en la rama `wip/v6.240`, publicado en `main` con la etiqueta `v6.249`.
- Archivo `AethonMod.tmod`: 40.327.751 bytes, md5 `979254b0afccd58bcf2d41871b57b46d`.
- Auditorías automáticas: localización completa en inglés y español (430 claves literales en cada idioma, 0 fallos).
- Bancos de pruebas: 655 comprobaciones en 16 bancos, todas en verde.

## Qué cambia en la versión 6.249

La versión 6.249 cambia cuatro cosas de la pelea con Aethon Sellado y da una salida al mundo interior en
multijugador: en un servidor, la puerta del mundo interior desata la llegada de Aethon Sellado al mundo
de Terraria —con todo su aparato: el tiempo corre hasta el día nuevo, el sol se pone en el centro de la
pantalla, el ambiente de las oleadas de hambre viste el mundo y el dios nace entre nubes de bruma—.

### La pelea con Aethon Sellado

- **Aethon Recuerdo en la cinemática de las geometrías.** Al usar Aethon Recuerdo durante el ataque de
  las geometrías, el recuerdo se emplea dentro de esa cinemática y se dibuja con sus versiones de luz
  hechas solo con código (sin texturas). Ya no aparece como jefe aparte al empezar la fase 2. Cuando
  la cinemática de las geometrías termina, Aethon Recuerdo desaparece metiéndose dentro del jefe.
- **El destello de cada cambio de fase.** Ya no usa las texturas rectangulares alargadas: son ondas
  dibujadas por código desde el grito de fase, conforme a la regla de la casa de no usar sprites
  cuadrados cuando se puede dibujar.
- **El temblor.** La pelea ya no tiembla. Solo tiembla el cambio de fase, y es un temblor rápido y
  corto, filtrado por un nombre propio del aviso de fase.
- **La estela de la Ira.** El shader de universo cubre todo el cono del ataque: el ataque ya no
  lleva color propio, deja su contorno, y el espacio que queda dentro del contorno se rellena con el
  shader de universo con la forma del ataque.

### El mundo interior en multijugador: la llegada de Aethon Sellado

En partida de un jugador el mundo interior sigue siendo el de siempre: se entra y el mundo entero cambia.
En un servidor el jugador no entra al mundo interior (queda desactivado): la puerta despierta a Aethon
Sellado en el mundo de Terraria, con toda la escena de su llegada.

## Cómo funciona la puerta en un servidor

- **Lo que pide.** Las mismas 1000 esencias del Eterno consagradas en el altar (o la puerta hecha con
  ellas, llevada en el inventario) y, además, el despertar 119 o superior en el grimorio activo. Sin
  eso no abre, y el juego dice en el chat qué falta.
- **Cómo se abre.** Igual que siempre, y hay dos maneras de pedirla: usar la puerta del mundo interior
  (el objeto) o pulsar con el botón derecho el icono del estado «Mundo Interior», entre los beneficios
  del personaje. En las dos el grimorio te devora y, terminado el trago, empieza la llegada.
- **La llegada.** El reloj del mundo corre hacia adelante sin importar la hora: si es de noche, se hace
  de día; si es de día, transcurre una noche completa y llega el nuevo día (la luna madura con la noche
  que pasa). Todas las pantallas ven el tiempo correr de verdad. En la mañana nueva, el sol se pone en
  el centro de la pantalla —el sol eclipse del juego, teñido de morado y tapado por la bruma del
  grimorio—, aparece el ambiente de las oleadas de hambre (la luz, la niebla y los astros del festín,
  sin tocar ningún evento real), y al tercer segundo de bruma Aethon Sellado nace dentro de la nube,
  300 píxeles sobre quien abrió el libro. El servidor avisa en el chat quién abrió el libro.
- **Un solo dios por servidor.** Si ya hay un Aethon Sellado despierto o una llegada en marcha, la
  puerta lo dice y no crea otro.
- **A quién persigue.** Al jugador vivo más cercano, que puede ser cualquiera del servidor. Si quien
  abrió el libro muere antes de que la bruma dé a luz, la llamada se apaga con su aviso. Si caen todos
  los jugadores, el dios se disuelve sin dar botín.
- **El botín.** Cada jugador activo recibe su propia copia de las geometrías, del recuerdo pequeño y de
  la montura, como ya decía la regla de la versión 6.245.
- **El ambiente se va con él.** El bioma de las oleadas viste el mundo mientras el dios vive y se
  disuelve cuando muere; el día nuevo que clavó la llegada se queda.
- **La hora.** La pelea se disputa a la hora que clavó la llegada (la mañana del día nuevo); el mundo
  vuelve a su curso natural después.

### Dos arreglos de red que dejó la llegada

El banco de la llegada registró cuatro fallos en el registro de la casa: enviar un paquete dirigido a un
jugador que está activo pero no llegó por una conexión de verdad (el muñeco del banco) reventaba dentro
del propio tModLoader. Ahora los paquetes dirigidos se quedan en casa si el destinatario no tiene cable
—el mismo guardia que ya usaba el bolsillo—, en `EcoRed` y en el tomo de entrada. Y el ambiente de las
oleadas tenía un guardia que se saltaba al anfitrión de una partida alojada («sin pantalla» no es lo
mismo que «servidor»: el anfitrión es servidor con pantalla): su cielo jamás se vestía. Con la llegada
del dios en multijugador eso tenía que funcionar en todas las pantallas, y ya funciona.

### Un arreglo de la cuenta de quién está dentro

La pregunta «¿quién está dentro del mundo interior?» podía fallar si la hacía por un jugador activo
cuyo objeto no trae los datos de los mods. El caso apareció en el banco de pruebas: su segundo jugador
es un muñeco que el servidor activa sin una conexión de verdad, y el juego solo da esos datos cuando
alguien se conecta. El fallo no tiraba el servidor, pero cortaba la cuenta a medias: las muertes de ese
segundo jugador no entraban en la cuenta de la burla del grimorio. Ahora esos jugadores se saltan y la
pregunta sigue; con jugadores conectados de verdad no cambia nada.

## Por qué no hay cambio de mundo en multijugador

Un servidor de Terraria solo tiene un mundo cargado: no existe una orden de red que diga «este
jugador está ahora en otro mundo». Los mods que cambian de verdad de mundo en multijugador lo hacen con la
biblioteca **Subworld Library**, que es la que usa Wrath of the Gods para su Jardín Eterno. Esa biblioteca
no cambia el mundo del servidor: **abre otro proceso de servidor** por cada submundo ocupado. A cada
jugador que entra lo desconecta del servidor principal y lo vuelve a conectar al mismo servidor, que
desde entonces retransmite sus paquetes al servidor del submundo; los dos servidores se hablan por
tuberías con nombre. Los jugadores que están en mundos distintos no comparten mundo y no se ven. En
partida de un jugador hace otra cosa: cambia el archivo de mundo real.

Adoptar esa biblioteca habría significado una dependencia obligatoria para el servidor y para todos los
jugadores, un proceso de servidor más por cada submundo ocupado, una desconexión y reconexión en cada
entrada y salida, y un alojamiento que deje al servidor lanzar procesos. Además, la comunidad publicó
dos añadidos de multijugador para Wrath of the Gods: uno arregla el botón que invoca a Marte y, según
un comentario de su página, el error que dejaba bloqueada la partida entera en multijugador; el otro se
presenta como lo que hace que toda la campaña funcione en multijugador. Hay también una guía de Steam
que advierte de problemas graves con los submundos en multijugador. Estos indicios se conocen solo por
su título y por el fragmento que muestra el buscador, pero apuntan en la misma dirección: ni con la
biblioteca el cambio de mundo en multijugador es una cosa limpia.

El camino intentado antes, un «bolsillo» estampado en el cielo del propio mundo del servidor para cada
jugador, se retiró: no devolvía el cielo al salir (quedaba estampado tras la partida) y obligaba a
imponer la noche en el servidor entero mientras hubiera alguien dentro. Ese motor sigue en el código del
mod pero ningún camino lo enciende.

El estudio completo, con los fragmentos de código fuente y los enlaces, está en
`Investigacion-mundos-en-multijugador-v6.249.docx` (y en su copia en PDF, con el mismo nombre).

## Cómo se probó antes de publicar

Un servidor dedicado sin pantalla peleó contra el dios con un muñeco y midió cada momento, tic por tic.

| Banco de pruebas | Comprobaciones | Bien | Mal | Resultado |
|---|---|---|---|---|
| llegada240 | 120 | 120 | 0 | VERDE |
| definitivo238 | 75 | 75 | 0 | VERDE |
| figuras233 | 47 | 47 | 0 | VERDE |
| recuerdo222 | 23 | 23 | 0 | VERDE |
| guardado | 17 | 17 | 0 | VERDE |
| vidadios | 3 | 3 | 0 | VERDE |
| red | 11 | 11 | 0 | VERDE |
| vacio | 5 | 5 | 0 | VERDE |
| densidad | 19 | 19 | 0 | VERDE |
| cima244 | 82 | 82 | 0 | VERDE |
| hambre245 | 81 | 81 | 0 | VERDE |
| fases246 | 32 | 32 | 0 | VERDE |
| eventos247 | 81 | 81 | 0 | VERDE |
| grito247 | 10 | 10 | 0 | VERDE |
| burla248 | 21 | 21 | 0 | VERDE |
| altar249 | 28 | 28 | 0 | VERDE |

El banco `altar249` (28 comprobaciones, 28 bien) montó un servidor dedicado con dos muñecos y midió la escena entera: que la puerta no abre sin las 1000 esencias ni con el despertar por debajo de 119, que al abrir no nace ningún bolsillo ni mundo interior, que el tiempo corre hacia la mañana del día nuevo (de noche se hace de día; de día transcurre una noche completa y madura la luna), que el ambiente de las oleadas de hambre viste el mundo y la bruma cubre el punto del nacimiento, que nace un solo Aethon Sellado justo en el pico de la bruma, que otra petición de otro jugador no crea otra escena ni otro dios, que el ambiente se queda mientras el dios vive y se va cuando muere, y que el dios sigue vivo persiguiendo a un jugador. Excepciones del servidor en la lista: 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.

Dos bancos de la lista dejaron de medir bien esta versión y hubo que tocarlos. `fases246` estaba escrito
para la coreografía antigua de Aethon Recuerdo (convocado como jefe aparte tras la fase 2, frenesí en la
fase 3 y duelo al morir); ahora mide la coreografía nueva: que en la fase 2 no nace ningún recuerdo, que
nace uno solo cuando el cubo ocupa el centro de la cinemática, que lanza sus pernos sobre las tres
figuras y que, al estallar el icosaedro, se hunde en el dios y se apaga sin duelo, sin botín y sin
cobrarlo como jefe. `burla248` destapó el fallo del jugador activo sin datos de los mods que se cuenta en
«Un arreglo de la cuenta de quién está dentro»; el fallo se arregló en el mod y el banco volvió a su verde.

Sobre las texturas: el guardián antiguo de texturas del repositorio (`tools/audit_texturas_completas.py`,
que ya no forma parte de la compilación ni de la publicación) termina en rojo por dos cosas que no son
de esta versión. Marca 15 clases anteriores cuyas texturas no encuentra porque no llevan un nombre fijo
declarado en la propia clase: heredan la textura de su clase base o la arman por código (los proyectiles
y polvos del sello usan el resplandor dibujado por código). Enumera además 61 imágenes que están dentro
del `.tmod` sin una clase con el mismo nombre (la biblioteca de armas y proyectiles y las láminas del
polvo de runa, entre otras). Desde la versión 6.248 no se añadió ningún archivo de imagen, y las clases
nuevas de esta versión no piden textura nueva: el borde del bolsillo toma prestada la de la página del
Eterno, el dibujo del recuerdo es parte del jefe que ya existía y la bruma de la invocación declara el
resplandor de la casa, como su hermana la bruma de la llegada. El mod cargó en el servidor de cada
banco, que es lo que fallaría si a una clase viva le faltara su textura.

## Lo que todavía falta

- La prueba real con dos clientes de juego conectados a un mismo servidor no está hecha; la puerta y la
  llegada del dios se probaron con muñecos dentro de un servidor dedicado, no con dos personas.
- El aspecto en pantalla del destello de fase, del cono de universo de la estela, del sol del centro y
  de las nubes de bruma de la llegada se comprobó por sus números, no con ojos.
- El equilibrio de daño de las fases se probó contra un muñeco que no se mueve, no contra una persona.
- El mundo interior de verdad en multijugador (cada jugador dentro de su mundo, con cambio de mundo)
  queda sin hacer: exige adoptar Subworld Library.

## Instalación

1. Cierra el juego.
2. Copia `AethonMod.tmod` a la carpeta `Mods` de tModLoader, reemplazando el anterior.
3. Abre el juego y comprueba en la lista de mods que dice la versión 6.249.

En multijugador, el servidor y todos los jugadores deben tener esta misma versión (mismo md5).
