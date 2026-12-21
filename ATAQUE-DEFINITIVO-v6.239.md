# ATAQUE-DEFINITIVO-v6.239 — LA LLEGADA Y EL SELLO: LA CUENTA TÉCNICA

La v6.239 no toca el ataque del dios: esta versión trae **LA TINTA DEL PRIMER DÍA** (el ítem para llamar al grimorio por primera vez) y **EL SELLO DE LA VERSIÓN** (/aethon contra GitHub). El banco del ataque (definitivo239) corre TODO lo de la v6.238 intacto, precedido por el preludio de la llegada. Este documento cuenta la técnica de lo nuevo y la lista de lo que hay que ver en el juego.

## 1. El sello: SelloDeVersionSistema + SelloDeVersionComando

`AethonMod/Content/Systems/SelloDeVersion.cs` — dos clases:

- **SelloDeVersionSistema : ModSystem** — la memoria y la voz. Guarda el estado del cielo (`-2` nunca consultado · `-1` sin conexión · `0` al día · `1` hay una más nueva), la etiqueta remota y el momento de la consulta. `Comprobar(Player)` canta el título al instante y lanza el vuelo si no hay veredicto fresco. `PostUpdateTime()` consume el resultado pendiente (escrito por el hilo de la red) y canta el veredicto en el hilo del juego — la localización se arma SIEMPRE en el hilo del juego.
- **SelloDeVersionComando : ModCommand** — `/aethon`, `CommandType.Chat`, descripción localizada (`Sello.Descripcion`).

**El vuelo (hilo propio):** `HttpClient` único, `Timeout` de 6 s, `User-Agent: AethonMod-SelloDeVersion` (GitHub lo exige), `Accept: application/vnd.github+json`, `GET https://api.github.com/repos/Leo0x01/Aethon-Mod-Terraria/releases/latest`. La etiqueta (`tag_name`) se saca del JSON **a mano** (IndexOf de las comillas — sin Newtonsoft ni bibliotecas ajenas). El hilo escribe SOLO `estado` + `tag` bajo candado; ni Terraria ni `Language` viven en él.

**La comparación:** `CompararConLaRemota("v6.240")` → `System.Version.TryParse` de la etiqueta sin la `v`, `CompareTo` contra `Mod.Version`. `1` = más nueva · `0` = al día (o por delante) · `-1` = etiqueta ilegible. Sin token: el repo es público y el límite de la API sin autenticar (60/h por IP) sobra para un comando manual con 10 minutos de memoria (`MemoriaDelCielo`).

**El tooltip:** `GrimorioEterno.ModifyTooltips` añade al final (después del conmutador de ventanas) la línea `SelloVersion` — `Sello.LineaTooltip` con `Mod.Version` — visible en las cuatro ventanas del libro.

## 2. La tinta del primer día: RegaloDeEntradaSistema

`EntregarTinta(Player)` (público, para el arnés): si el nombre no está en `_tintaEntregada` (persistida en el mundo como `tintaDeEntrada`), no lleva ya una tinta (`LlevaLaTinta`) y no carga el Eterno (`LaCaidaSistema.TieneGrimorio` — la regla v6.185) → `Dar(TintaDelCometa)` + el aviso `Entrada.Tinta`. Lo llama `Entregar` (al entrar al mundo, junto al tomo y al bastón). `OlvidarTinta(nombre)` borra la marca (la página en blanco / el arnés).

La llegada misma no cambia: `ForzarCaida` (la tinta) → `DispararLlegada` (el mar de bruma a 32–64 tiles del jugador) → el pico (`RegistrarLlegada`: pendiente + altar de la consagración + Grimorio Dormido) → `TomarElLibro` (el Eterno, la marca del alma, la pendiente apagada, el libro despedido, el mandato del altar a los ~4 s).

## 3. La localización nueva

`Sello: { Descripcion · Titulo · Consultando · AlDia · Nueva · Error · LineaTooltip }` + `Entrada.Tinta` — en `es-ES` (el que se edita) y `en-US` (traducción real), simétricos. La paridad quedó en 0 fallos con **410** claves pedidas por su nombre literal presentes en los dos idiomas.

## 4. El banco del arnés: el preludio

`tools/arnes_v6224/V6239.cs` — generado desde el V6238 con el guion de la casa (`scripts/crea_banco_v6239.py`): renombre exacto con aserciones, cabecera nueva y el preluido inyectado. **El preludio corre SIN JEFE**: `Preparar` despacha `definitivo239` por `PrepararSinJefeV6217()` (con `InstalarContadorRC2`), y el banco corre primero `PasoPreludio239()`; al cerrar, `NacerElDios239(p)` engendra al dios como lo hacía `Preparar` y la máquina de la pelea de la v6.238 corre intacta desde su primer compás. El tope pasa de 200 a 230 s (el preludio + la pelea entera).

**Las dieciocho comprobaciones del preludio:** la tinta entregada · la tinta no duplicada · el mod dice ser la v6.239 · el sello canta la versión que corre · etiqueta más nueva → 1 · etiqueta propia → 0 · etiqueta vieja → 0 · la línea del tooltip contiene la versión · el comando /aethon vive · ForzarCaida = 0 · el mar de bruma nace · el Grimorio Dormido llega dentro de la bruma · la pendiente queda escrita · el altar llega puesto bajo el libro · la toma entrega el Eterno · la pendiente se apaga · la marca del pacto queda escrita · el libro se marcha. (Las dos primeras y las del sello son inmediatas; la bruma tiene 480 ticks de margen para su pico de 180.)

## 5. Las dos curas del arnés: el destino cero y la ventana del bobbing

- **EL DESTINO CERO**: en un servidor dedicado los `ai` del nacimiento de la bruma NO viajan — el arnés los leyó `[0, 0, 0]` con la escena nacida en su punto real (centro (32860, 4772)). El pico leía `destino = (ai[1]×1000, ai[2]×1000) = (0, 0)` y engendraba al dormido en la esquina del mundo: el altar anclaba en x = −1 (fuera del mapa) y la pendiente quedaba en (0, 0). LA CURA (`BrumaDeLlegadaProyectil.AI`): el destino se lee de **la propia posición de la bruma** — la escena jamás se mueve, nació exactamente **60 px sobre el destino** (`destino = (Center.X, Center.Y + 60)`); el `ai` queda de respaldo.
- **LA VENTANA DEL BOBBING**: `QuitarPendiente` leía la pendiente con ±64/±64, pero el libro flota a **−81 px** del punto (posición del nacimiento: `destino.Y − 60 − media altura`) y a **−130 px** con su altar puesto — la pendiente sobrevivía a la toma y el reconciliador (que sí lee con el radar ancho de la v6.51.1) le devolvía un libro fantasma. LA CURA: `QuitarPendiente` usa ahora **±96/±140**, la ventana del radar.
- **La instrumentación del banco**: el preludio aplanó el terreno del ancla (dos tiles de suelo firme y siete filas de aire encima: el altar de la v6.137 exige una superficie pareja) y la toma recoge por el muñeco el Eterno que `QuickSpawnItem` posa en el suelo (la pantalla real lo recoge al pasar) — el banco mide el altar y la entrega DE VERDAD.

## 6. La red del arnés y la del sello

El arnés corre en un servidor sin gráficos y SIN red confiable: el banco NO consulta GitHub (la comparación se prueba con etiquetas fijas: `v6.999`, la propia, `v6.100`). La consulta de verdad solo puede verse en el juego, con internet.

## 7. Lo que no cambió

El ataque del dios (el contorno del universo en el filo, el giro a la mitad, el techo de daño del aro, la bruma congelada), las figuras, el Arsenal, el mundo interior — todo exactamente como en la v6.238; el banco lo re-probó entero.

## 8. Las constantes de la casa (si algo no gusta)

- La memoria del veredicto: `SelloDeVersionSistema.MemoriaDelCielo` (10 minutos).
- El margen del cielo: el `Timeout` del `HttpClient` (6 segundos).
- Los tintes del sello: `TinteDelSello` (178, 110, 236) y el violeta del aviso (150, 60, 220).
- El aviso de la tinta: la clave `Mods.AethonMod.Entrada.Tinta`.
- La entrega: solo sin grimorio y sin tinta — `RegaloDeEntradaSistema.EntregarTinta`.

## 9. Lo que hay que ver en el juego (este sandbox no tiene gráficos ni red confiable)

1. **`/aethon` con internet**: el título al instante y, ~1 s después, el veredicto — «TIENES LA ÚLTIMA PUBLICADA: v6.239» (o «HAY UNA MÁS NUEVA» si ha salido otra). Sin internet: el aviso claro de «no se pudo comprobar». Repearlo antes de 10 minutos: el veredicto sale al instante (memoria), sin nueva consulta.
2. **El sello en el libro**: la última línea del tooltip del Grimorio del Eterno, en las cuatro ventanas del conmutador.
3. **La tinta del primer día**: con un personaje NUEVO (sin grimorio) entrar a un mundo — el aviso violeta y la tinta en la mano. Salir y volver a entrar: nada se repite.
4. **La llegada a la llamada**: romper la tinta de día — el mar de bruma a un paso del jugador, el altar puesto, el libro flotando dentro; tomarlo (la ventana de diálogo): el Eterno en la mano, «Por fin.» y el mandato del altar a los ~4 s; el lugar queda limpio, sin bruma.
5. **Las negativas**: con el Eterno encima, la tinta explica por qué el cielo no insiste; con un libro ya dormido esperándote, también.
6. **En red**: cada cliente corre su propio `/aethon` (es de chat, no de consola).
