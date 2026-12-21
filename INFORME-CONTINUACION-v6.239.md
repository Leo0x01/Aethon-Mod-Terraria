# INFORME DE CONTINUACIÓN — v6.239

21 de diciembre de 2026. Sesión nueva con dos peticiones: «hagamos algo para saber que siempre tengo el ultimo commit descargado» y «dale al jugador el item para llamar al grimorio por primera vez y hacer el evento de la llegada». Las dos están implementadas, medidas y publicadas como **v6.239 — LA TINTA DEL PRIMER DÍA Y EL SELLO DE LA VERSIÓN**.

## Lo que pasó antes de empezar (otra vez)

El sandbox se recicló entre sesiones y esta vez volvió a llevarse el clon del repositorio y el entorno (la carpeta `Aethon-Mod-Terraria` quedó vacía). Restauración, igual que en la v6.238:

```bash
cd /home/z/my-project
bash scripts/git_con_token.sh clone https://github.com/Leo0x01/Aethon-Mod-Terraria.git Aethon-Mod-Terraria
cd Aethon-Mod-Terraria
bash tools/restaura_entorno_v6227.sh    # SDK 8.0.404 + tModLoader 2026.09.3.1
```

El arnés (`tools/arnes_v6224/` viaja en el repo), los tarballs de respaldo, `scripts/` y el token sobrevivieron. La restauración fue limpia a la primera.

## Lo que se hizo

1. **EL SELLO DE LA VERSIÓN** (`AethonMod/Content/Systems/SelloDeVersion.cs`, archivo nuevo):
   - `/aethon` (ModCommand de chat): canta la versión que corre (`Mod.Version`, la verdad del build.txt) y consulta la última Release del repo contra `https://api.github.com/repos/Leo0x01/Aethon-Mod-Terraria/releases/latest` — veredicto localizado: TIENES LA ÚLTIMA / HAY UNA MÁS NUEVA / no se pudo comprobar.
   - La red en hilo propio (`Task.Run` + `HttpClient` de 6 s con su candado), veredicto recordado 10 minutos, `User-Agent` propio, la etiqueta sacada del JSON a mano (cero bibliotecas ajenas). Primera implementación: `WebRequest.CreateHttp` — obsoleto en .NET 8 (SYSLIB0014) y la casa exige 0/0; migrado a `HttpClient`. También murió `PreUpdateEntity` (no existe en ModSystem): el consumo vive en `PostUpdateTime`.
   - El tooltip del Grimorio del Eterno lleva ahora la última línea con el sello (`SelloVersion` → `Sello.LineaTooltip`).
2. **LA TINTA DEL PRIMER DÍA** (`RegaloDeEntradaSistema`): al entrar a un mundo, quien no carga el Eterno y no tiene su tinta recibe una Tinta del Cometa (una por mundo por jugador, `_tintaEntregada` persistida como `tintaDeEntrada`, jamás duplicada, `OlvidarTinta` para la página en blanco). El aviso `Entrada.Tinta`. La llegada misma no se tocó: la tinta ya la llama (`ForzarCaida`) a cualquier hora.
3. **Localización**: bloque `Sello` (7 claves) + `Entrada.Tinta`, en `es-ES` y `en-US`, simétricos.
4. **El banco**: `definitivo239` generado con `scripts/crea_banco_v6239.py` desde el V6238 (renombre con aserciones; sin números sueltos). El preludio corre la llegada completa sin jefe y al cerrar nace el dios; la pelea de la v6.238 corre intacta. Tope 230 s. `V6238.cs` retirado (sus 75 comprobaciones viven dentro del V6239). Un fallo de compilación en el primer intento (`Terraria.Utilities.Framing` no existe: es `Framing` a secas con el `using Terraria` del arnés) — corregido y el banco corrió.
5. **LA CAZA DEL PRELUDIO (cuatro corridas: 3 MAL → 2 MAL → diagnóstico → VERDE 93/93)**: el preludio destapó dos fallos viejos de la llegada y los curó:
   - **EL DESTINO CERO**: en el servidor del arnés, los `ai` del nacimiento de la bruma llegan `[0, 0, 0]` (la escena nacida en su punto real) — el pico engendraba al dormido en la esquina del mundo y el altar anclaba fuera del mapa. En partida sola los `ai` sí viajan: por eso jamás se vio. CURA: la bruma lee su destino de su propia posición (`Center + (0, 60)`: la escena jamás se mueve) — `BrumaDeLlegadaProyectil.AI`.
   - **LA VENTANA DEL BOBBING**: `QuitarPendiente` leía la pendiente con ±64 px y el libro flota a −81 (a −130 con su altar) — la pendiente sobrevivía a su propia toma y el reconciliador devolvía un libro fantasma. CURA: la ventana del radar de la v6.51.1 (±96/±140) — `LaCaidaSistema.QuitarPendiente`.
   - La instrumentación del banco que lo destapó: el terreno del ancla aplanado (el altar de la v6.137 exige superficie pareja), `QuickSpawnItem` posa el Eterno en el suelo (la pantalla real lo recoge al pasar: el muñeco no) y los diagnósticos de posiciones (la bruma, el libro y la pendiente) en los detalles de las comprobaciones.

## Las compuertas (todas sobre el binario que se entrega)

- **Compilación:** `Compilation finished with 0 errors and 0 warnings` — versión 6.239.
- **Texturas (GUARDIÁN):** 0 fallos (fuente y contra el `.tmod`).
- **Paridad de localización:** 0 fallos — 410 claves literales presentes en los dos idiomas.
- **El arnés:** los ocho bancos de la casa en verde sobre el `.tmod` final (md5 `84196f8d…`), sin excepciones ajenas a la sonda — `arnes/salida/bancos_finales_v6239.txt`. El `definitivo239`: 93 comprobaciones en verde (el preludio de 18 + las 75 de la v6.238 intactas).

## El binario entregado

`AethonMod_v6.239.tmod` · md5 `84196f8d0cb2851a150d1a8b9b40b616` · compilado con tModLoader 2026.09.3.1 (0 errores, 0 avisos).

## Lo que hay que ver en el juego

La lista completa está en `ATAQUE-DEFINITIVO-v6.239.md`, sección 9 (el `/aethon` con internet y su veredicto, el sello en el tooltip, la tinta del primer día con un personaje nuevo, la llegada completa al romperla, las negativas con el Eterno encima).
