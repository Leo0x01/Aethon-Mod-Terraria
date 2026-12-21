# v6.239 — LOS CAMBIOS

La carta trajo dos peticiones: «hagamos algo para saber que siempre tengo el ultimo commit descargado» y «dale al jugador el item para llamar al grimorio por primera vez y hacer el evento de la llegada». Las dos están implementadas, compiladas con 0 errores y 0 avisos, y medidas por el arnés sobre el binario que se entrega.

## 1. El sello de la versión: /aethon contra GitHub

### Qué estaba mal

La versión del mod solo vivía en dos sitios: el `client.log` (el sello `Logger.Info` de la v6.50.13) y el `build.txt` del repo. En el juego no había manera de saber qué edición corrías — y menos aún si era la última publicada.

### Lo que hay ahora

- **`/aethon`** (comando de chat): canta el título — «Aethon, el Grimorio Eterno — cargas la v6.239 (tModLoader 2026.9.3.1)» — y le pregunta a la API de GitHub cuál es la última Release del repo (`releases/latest`). El veredicto es una de tres: **TIENES LA ÚLTIMA PUBLICADA: v…** · **HAY UNA MÁS NUEVA: v… — actualiza en …** · **No se pudo comprobar (¿sin conexión?) — cargas la v…**.
- **La versión es la verdad del `.tmod`**: `Mod.Version`, el `build.txt` empaquetado (la regla v6.50.13), nunca una constante del código. La comparación es numérica (`System.Version`), no de texto: `v6.240` gana a `v6.239` y una etiqueta ilegible cae en «sin conexión».
- **La red no congela el juego**: la consulta vive en un hilo propio (`Task.Run` + `HttpClient` con 6 s de margen), protegida por un candado; el hilo escribe SOLO datos planos (estado + etiqueta) y el hilo del juego arma los textos localizados y los canta. El veredicto se recuerda **10 minutos** y un `/aethon` en pleno vuelo no lanza otra consulta. `User-Agent` propio (GitHub lo exige) y sin bibliotecas ajenas: la etiqueta se saca del JSON a mano.
- **El tooltip del Grimorio del Eterno lleva el sello siempre**: su última línea dice «Sello de la edición: v6.239 — escribe /aethon para comprobar si es la última publicada» (clave `Sello.LineaTooltip`), en las cuatro ventanas del libro.

### Los textos (los tres idiomas de siempre)

`Sello.Descripcion` (el /help) · `Sello.Titulo` · `Sello.Consultando` · `Sello.AlDia` · `Sello.Nueva` · `Sello.Error` · `Sello.LineaTooltip` — en `es-ES` (el que se edita) y `en-US` (espejo con traducción real), simétricos, como exige la paridad.

## 2. La tinta del primer día: el ítem para llamar al grimorio

### Qué estaba mal

LA LLEGADA ya existía (v6.51.0: el mar de bruma, el altar, el libro dormido, la toma) y la **Tinta del Cometa** ya la llamaba a cualquier hora (v6.50.126) — pero la tinta solo se conseguía en la Bolsa de la Cría: un jugador nuevo podía esperar a la primera noche sin saber que el cielo ya le debía un libro, y quien probaba con el kit (que trae el grimorio de serie) jamás veía la llegada (la regla v6.185: el evento es de quien no tiene el Eterno).

### Lo que hay ahora

- **La tinta llega sola**: al entrar a un mundo, quien **no carga el Grimorio del Eterno y no tiene su tinta** recibe una **Tinta del Cometa** en el primer hueco libre (o al suelo, si no hay), con su aviso violeta: «LA TINTA DEL COMETA llega a tu mano: rómpela cuando quieras y el cielo recordará — LA LLEGADA DEL GRIMORIO, a tu llamada».
- **Una por mundo y por jugador**: la marca (`_tintaEntregada`) viaja en el guardado del mundo, como la de La Llegada. Jamás se duplica (ni por re-entrada ni por doble entrega) y jamás llega a quien ya carga el Eterno — la regla v6.185 vive donde siempre: en la toma y en el cielo.
- **La llegada completa a la llamada del jugador**: `ForzarCaida` rompe horarios y silenciadores pero jamás duplica — si un libro ya duerme para ti o una bruma vuela hacia ti, el cielo te lo dice (códigos 1 y 2), y con el Eterno encima te lo explica (código 3). La primera noche (v6.50.119) y el primer vecino (v6.50.126) siguen siendo los caminos automáticos; la tinta es el camino de la mano.
- **La página en blanco también borra la marca**: `RegaloDeEntradaSistema.OlvidarTinta(nombre)`, como `OlvidarCaidaDelMundo` — para re-estrenar la entrega en el mismo mundo.

## 3. Las dos curas que el banco destapó

El preludio del banco corrió la llegada completa en el servidor del arnés y destapó dos fallos viejos que en partida sola no se ven:

- **EL DESTINO CERO (los servidores dedicados)**: los `ai` que `DispararLlegada` pasa a la bruma al nacer **no viajan en un servidor dedicado** — el arnés los leyó `[0, 0, 0]` con la escena nacida en su punto real, y el pico engendraba al Grimorio Dormido en la **esquina del mundo** (el altar intentaba anclar en x = −1: fuera del mapa; la pendiente quedaba en (0, 0)). En partida sola los `ai` sí llegan y por eso jamás se vio. LA CURA: la bruma lee su destino de **su propia posición** — la escena jamás se mueve (velocidad cero, sin colisión), nació exactamente 60 px sobre el destino. Idéntico en partida sola; correcto en red.
- **LA VENTANA DEL BOBBING (la pendiente que no moría)**: `QuitarPendiente` leía la pendiente con ±64 px, pero el libro flota a **−81 px** del punto (y a **−130** con su altar puesto) — la pendiente **sobrevivía a su propia toma** y el reconciliador le devolvía un libro fantasma al destinatario que ya cargaba el Eterno. LA CURA: la ventana es la del radar de la v6.51.1 (±96/±140), todo el rango del bobbing. La toma cierra su cuento de verdad.

## 4. El banco del arnés: definitivo239

El banco del ataque definitivo pasa a ser **definitivo239**: TODO lo del banco de la v6.238 (las 75 comprobaciones del contorno, el giro a la mitad, el techo de daño y el reloj de la bruma) corre **intacto**, precedido por **EL PRELUDIO**: sin jefe primero, la llegada de punta a punta — la tinta entregada y no duplicada, el sello (la versión que corre, la comparación de etiquetas más nueva/propia/vieja, la línea del tooltip, el comando vivo), la llamada (ForzarCaida = 0, el mar de bruma nacido), el pico (el Grimorio Dormido dentro de la bruma, la pendiente escrita, el altar de la consagración bajo el libro), y la toma (el Eterno en la mano, la pendiente apagada, la marca del pacto, el libro despedido). Al cerrar el preludio **nace el dios** y la pelea de la v6.238 corre sola. Dieciocho comprobaciones nuevas; el tope del banco pasa de 200 a 230 s (el preludio + la pelea entera).
