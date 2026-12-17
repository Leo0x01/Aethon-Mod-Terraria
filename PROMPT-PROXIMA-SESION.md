# PROMPT DE LA PRÓXIMA SESIÓN — v6.234

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.234` (a la par de `main`), con la misma casa de siempre: compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` y los bancos del arnés. Hablar en español es regla de la casa, y todo lo que se termina se sube a GitHub en el momento.

## Pendiente de la v6.234

Lo que queda, en orden (el detalle está en `INFORME-CONTINUACION-v6.234.md`):

1. **Escribir y correr el banco del definitivo**: `tools/arnes_v6224/V6234.cs` (modo `definitivo234`, convención de `V6233.cs`) y su línea de despacho en `Paso()` de `Sistema.cs`. Comprueba las diez fases y sus duraciones exactas, el cerco de cuatro haces y su muro, la lluvia horaria, los barridos largo y corto, los cuatro haces del estallido, la Ira final sin daño, el jugador a 1 de vida, los 120 t de aturdido, el hierro del dios, el enfriamiento de 1500 t y el máximo de dos. Orden: `bash tools/arnes_v6227.sh definitivo234 definitivo234 130`, hasta el VERDE.
2. **Re-correr los bancos anteriores** (`figuras233`, `recuerdo222`, `densidad`, `guardado`, `vidadios`, `red`, `vacio`) y ajustar lo que cambió: el catálogo de conductas pasó de 7 a 11 y el pool ya no tiene `A_SENTENCIA_RC2`.
3. **El punto 2b**: aplicar la regla de borde del haz a la Ira de los jefes por librería (`ConductaIraDelJefe`, cono de 0,28 rad) y re-correr `densidad`.
4. Con el arnés en verde, publicar: `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.234 notas_v6.234.md`.
5. Ver en el juego lo que el arnés no puede ver: el haz nuevo con el universo de fondo y su paralaje, la cámara fija, las figuras dentro del definitivo y el vaivén del aturdido.

Lo que YA está hecho y no hay que repetir: los tres puntos de la carta en código (la estrella sigue al cursor, el daño de la Ira del grimorio llega a los bordes, el ataque definitivo completo), la compilación 0/0 de la versión 6.234 y el `.tmod` copiado a `download/` (aún sin validar por el arnés).
