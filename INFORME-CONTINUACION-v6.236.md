# INFORME DE CONTINUACIÓN — v6.236

## Estado
- Ramas `wip/v6.236` y `main` a la par con todo el código de la versión. Los tres puntos de la carta están implementados, medidos y documentados; ver `CHANGES_v6.236.md` y `ATAQUE-DEFINITIVO-v6.236.md`.
- Compila con 0 errores y 0 advertencias (versión 6.236 en `AethonMod/build.txt`).
- El binario entregado es el de md5 `d62b8534beada9935a3c92b9a8d7b4da`. Sobre él, el banco del definitivo pasó sus 49 comprobaciones y los siete bancos de las versiones anteriores quedaron en verde, sin excepciones ajenas a la sonda.
- **Release**: se publica con `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.236 notas_v6.236.md`; el guion vuelve a bajar el `.tmod` de GitHub y compara su md5.

## Lo que se hizo
1. **El estudio** (solo lectura; nada ajeno entra en el mod): se leyeron las fuentes públicas de cuatro mods conocidos para aprender cómo encierran al jugador — la frontera blanda con tirón hacia dentro, el borde animado, los muros de escenario con baldosa sólida y el alcance limitado a los jugadores cercanos. Las técnicas se reescribieron desde cero al estilo de la casa; los enlaces quedan en los documentos (`ATAQUE-DEFINITIVO-v6.236.md`, sección 6.2).
2. **La sala del universo** (`AethonSelladoDefinitivo.cs`, `PerfilDeHaz.cs`, `ConductasDelUniverso.cs`): la sala mide el 84 % de la mitad visible de la pantalla (820×460 a 1000×560 px); los cuatro muros nacen en las esquinas y corren enteros hasta la opuesta (antes nacían 1200 px antes y se cruzaban), con un perfil propio, delgado (42 px de semiancho), sin puntas, sin plasma, con la ventana del universo y su corona en la esquina; el largo se rehace cada tick con los semilados del dios, que viajan por red.
3. **El velo** (`Systems/SalaDelUniverso.cs`, nuevo): fuera del rectángulo el mundo se cubre con un degradado de la tinta oscura de la casa, bajo el contrato de lote de la casa (se sale siempre cerrado).
4. **La ley de la sala** (`Players/JugadorPresoDelDefinitivo.cs`, reescrito): alcance de 2600 px; quien quedó fuera entra arrastrado (20 % por tick, entre 8 y 64 px); el muro es de verdad (clavado en el respiro de 72 px, la velocidad contra él muere, empujoncito, chispas y temblor pequeños); la vena de los muros arde mientras alguien anda fuera. Revisando los números del documento apareció un caso borde: el muro respira (hasta 45 px) y su silueta de golpe alcanzaba los 66 px, rozando al jugador pegado con el respiro anterior de 64 px; subió a 72 y el banco estrenó su comprobación.
5. **La estela** (`PerfilDeHaz.Universo()`): hereda todas las capas de la Ira de un Ser Exterior (bruma, dos resplandores, cuerpo de plasma con el shader, alma, núcleo, perlin, soles de carga, temblores) y le manda al shader un color de vértice ámbar; el fondo del universo se conserva. El shader `HazConcentrado` no se tocó.
6. **Las sombras del telón** (`Effects/CieloInteriorEterno.cs`): la población se acota a 11 y se reparte por capas (lejos·medio·cerca, hasta 6·3·2); se quitó la repetición por períodos del ancho de la pantalla.
7. **El banco `definitivo234`** pasó de 37 a 49 comprobaciones (las de la sala, la ley, el muro, la vena, el alcance, la estela y las sombras). El guion `/home/z/my-project/scripts/repite_bancos_v6236.sh` corre los ocho bancos seguidos y deja el resumen en `arnes/salida/bancos_finales_v6236.txt`.

## Lo que NO se pudo hacer
- **Verificación visual y de sonido**: este sandbox no tiene ventana gráfica ni audio. El aspecto de los muros, el velo, el plasma ámbar de la estela, el temblor y las chispas del roce, y las once sombras del fondo del mundo interior no se vieron; solo se comprobó su lógica en servidor. La lista para mirar en el juego está en `ATAQUE-DEFINITIVO-v6.236.md`, sección 12.
- **Las cifras de las sombras antiguas** (unas 50 desde la sexta sombra de población, unas 84 con veinte y unas 126 con el despertar completo, en 1920 px) son estimaciones calculadas con los bucles de la v6.235, no medidas en pantalla.
- **El shader de la casa no se recompiló**: su herramienta de compilación no está en este entorno; el color de la estela se obtiene con el color de vértice que el shader ya usaba.

## Pendiente, en orden
1. **Ver en el juego** lo de la sección 12 del documento técnico: la sala y sus muros, el velo, el roce con el muro, el tirón de quien queda fuera, la estela ámbar y las sombras del telón.
2. **Si algo no gusta a la vista**, todo son constantes (en `PROMPT-PROXIMA-SESION.md` está la lista).
3. No queda nada más de la v6.236.

## Para restaurar el entorno en una sesión nueva
- Clonar con el ayudante de credenciales de la casa y restaurar con `bash tools/restaura_entorno_v6227.sh` (el sandbox se recicla: esta sesión empezó clonando de nuevo).
- La paridad de localización necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta.
- El banco del definitivo: `bash tools/arnes_v6227.sh definitivo234 definitivo234 100`. El guion `/home/z/my-project/scripts/repite_bancos_v6236.sh` corre los ocho bancos seguidos y deja el resumen en `arnes/salida/bancos_finales_v6236.txt`.
