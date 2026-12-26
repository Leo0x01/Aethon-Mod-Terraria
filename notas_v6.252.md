# Notas de la versión 6.252

- tModLoader 2026.10.3.1 · rama `main` · versión 6.252
- Archivo entregado: `AethonMod.tmod`, 40349581 bytes, md5 `3587b85f0c146f755055dc28120cd533`
- Compilación oficial: Compilation finished with 0 errors and 0 warnings
- Bancos de la casa: los 20 del release corrieron en verde contra esta compilación (altar249, burla248, cima244, definitivo238, densidad, eventos247, fases246, figuras233, final250, grito247, guardado, hambre245, llegada240, llegada251, menu250, pelea251, recuerdo222, red, vacio y vidadios), más el banco nuevo de esta carta: carta252, 15/15.
- Versión de prueba: `AethonModPrueba` 0.6.254 (hereda esta versión), publicada aparte como pre-release
- Publicación en GitHub: etiqueta `v6.252` en la rama `main`, con el `.tmod` y su md5 en el release

## Qué cambia en la versión 6.252

La carta de esta versión pide el menú, las sombras de página y la pelea del sello. Lo que sigue es lo que
cada punto dejó.

### El fondo del menú cumple el ciclo día y noche

- **El sol y la luna ya no están fijos a la vez.** Hasta aquí el menú pintaba un disco negro de eclipse en
  el cenit y, al lado, una luna clavada en su sitio: los dos astros en el cielo al mismo tiempo. Ahora el
  menú tiene su propio cielo de Terraria con su reloj (15 minutos de día y 9 de noche, 24 minutos por
  vuelta, como el juego) y sus dos astros recorren el arco de siempre: el sol nace fuera por la izquierda,
  sube al cenit al mediodía y muere fuera por la derecha; la luna hace su propio arco en su mitad de la
  noche. Nunca se ven los dos.
- **Las capas del fondo, en el orden de la carta:** primero el cielo con el sol y la luna en su ciclo;
  después las sombras de la página; luego un paisaje de superficie de Terraria elegido al azar entre el
  bosque, la nieve, el desierto, la jungla y el sagrado (uno por sesión, con su luz siguiendo el ciclo);
  y al final toda la bruma del mundo interior con el filtro de color de la casa.
- **El mundo interior no cambió:** su cuerpo del dios, su eclipse en el cenit y sus brumas siguen
  exactamente donde estaban. Sólo el menú estrenó cielo.

### Las sombras de página, todas la misma

- **La textura del telón estaba al revés.** La copia a mano que vestía las sombras del fondo rotaba cada
  tramo noventa grados y estiraba el eje largo de la textura a lo ancho del cuerpo: las vetas corrían en
  vertical. Ahora el telón dibuja la cinta del modelo (la de Aethon Sellado y la de la caza del Eterno):
  la textura fluye a lo largo del cuerpo, en horizontal, con sus tres pasadas —la carne, el velo y el
  borde de energía que viaja— que la copia ni tenía.
- **Las sombras del portador son las de la caza.** Las del arma y las del despertar (las que salen del
  jugador) visten ahora el mismo cuerpo que usa el grimorio del Eterno cuando sale a cazar: la masa lisa
  (raíz 7, panza 34, punta 11) con sus tres columnas de bruma. La tira de papel rasgado con sus garras y
  su filo que vestía al brazo del despertar murió: las sombras de página no llevan texturas extra, son
  lisas.
- **Las de Aethon Sellado no se tocaron** — sólo se usaron de modelo, como pedía la carta.

### El velo de la pantalla de carga del mundo interior

- **Ya no queda corrido hacia arriba a la izquierda.** La inundación de bruma que cubre la pantalla al
  viajar al mundo interior se pintaba con el tamaño lógico de la vista del mundo; en la pantalla de carga
  de un submundo, tModLoader cambia el zoom de la carga y ese tamaño no coincide con la ventana real:
  el velo cubría sólo el pedacito superior izquierdo. Ahora pinta con los píxeles reales del objetivo y
  cubre la ventana entera, en el juego y en la pantalla de carga.

### La pelea de Aethon Sellado

- **La cinemática de ataque se hace una sola vez.** Hasta aquí el ataque definitivo (la cinemática de
  las geometrías) salía cada 60 segundos durante toda la fase 2 y otra vez al cruzar el 33 %: se hacía
  dos veces seguidas y la pelea se volvía eterna. Ahora no hay ninguno en la fase 2; al llegar a la
  fase 3 arranca un reloj y a los 10 segundos exactos nace EL definitivo — el único de toda la pelea.
- **Cada ira deja su bruma en su lugar de nacimiento.** Los barridos, el estallido del definitivo y la
  ira del juez nacen ahora con su nube violeta y negra respirando en el punto exacto de donde salieron,
  que se deshace en dos segundos.
- **Los dos Aethon Recuerdo —el de luz y el oscuro— ahora cazan de verdad.** Hasta aquí el de luz
  deambulaba por el aro y el oscuro orbitaba al dios: ninguno perseguía a nadie. Los dos deambulan ahora
  alrededor del jugador (el de luz con un rodeo ancho y vivo, el oscuro más ceñido y perezoso), sin
  salirse del límite de la pelea, y los dos le siguen lanzando sus pernos que lo buscan mientras lo
  acosan.
- **El 1 % trae al dios en persona.** La toma del grimorio seguía siendo un haz que nacía del libro. La
  carta la convierte en la visita del juez: cuando un portador con el grimorio activo pelea cerca de un
  jefe, hay un 1 % por encuentro de que Aethon Sellado se aparezca ENFRENTE del jefe — una aparición
  sin cinemática, que ni hiere al jugador ni se puede herir, flota frente al jefe mientras su juez hace
  el trabajo de siempre: la ira con shader de universo sobre el impío y el cobro del 11 % de su vida
  máxima por tick (y si no cae, sus sombras se lo comen). Cuando el jefe cae, el botín es del portador,
  el dios suelta uno de sus diez comentarios y la aparición se disuelve en bruma.

### Los mensajes del sello van a la mente

- **Nada de chat para el grimorio sellado.** El aviso de que el sello ya está despierto, las palabras de
  cada cambio de fase, el aviso de la llamada y los diez comentarios de la visita llegan ahora por la
  voz del grimorio del Eterno, a la mente del jugador (EcoRed): el que los oye es quien los tiene que
  oír. En multijugador el servidor se los entrega al portador correcto y a nadie más.
- **La voz con nombre propio.** El aviso de la llamada nombra a quien abrió el libro; para eso la voz
  aprendió a viajar con el texto ya resuelto (antes las líneas con argumentos sólo sabían ir por el
  chat).
- Lo que sigue en el chat: el encuentro de dos grimorios del Eterno en multijugador, que se cuentan cómo
  van, como siempre.

## Cómo se probó

Contra el `.tmod` compilado de esta versión (0 errores y 0 avisos), en el servidor dedicado del arnés de
la casa: la serie de bancos del release corrió en verde, incluido el banco nuevo de esta carta
(`carta252`: el ciclo del menú y sus astros, el paisaje al azar, el velo del viewport, las sombras de la
caza, los mensajes a la mente, la bruma del nacimiento de la ira, la visita del juez y la
cinematográfica única), el banco del definitivo rehecho para la nueva ley (la fase 2 sin ninguno, la
única a los 600 ticks exactos de cruzar el 33 %, y ninguna segunda) y el banco de la pelea con la
visita del 1 % en vivo (el dios nace delante del jefe, lo ajusticia con la ira de universo al 11 % por
tick, el botín cae para el portador y la aparición se disuelve).

La versión de prueba 0.6.254 hereda todo esto y se publica aparte, como pre-release.
