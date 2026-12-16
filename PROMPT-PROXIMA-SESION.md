# PROMPT DE LA PRÓXIMA SESIÓN — v6.232

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.232`, con la misma casa de siempre: clonar, rama `wip/vX`, compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` y los bancos del arnés.

## Pendiente de la v6.232
1. **La v6.232 YA ESTÁ PUBLICADA** (etiqueta y release `v6.232` con el `.tmod`, md5 verificado al volver a bajarlo de GitHub). **El token de GitHub vive guardado en `/home/z/my-project/.github_token`** (petición del usuario: «este token debes guardarlo siempre si o si»). Para publicar la siguiente versión: `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh <versión> notas_v<versión>.md`. Nunca copiarlo dentro de `Aethon-Mod-Terraria` (que es lo que se publica) ni imprimirlo en una respuesta.
2. **Bancos del arnés**: su código quedó adaptado (bolsa de 3 piezas, 15 estelas, sonda sin la Flor), pero no se ejecutaron en la v6.232 — correrlos si se vuelve a tocar el cubo, las armas o el arnés.
3. Probar en el juego: sonido de la Ira (grimorio y jefes), bruma de los tres estallidos, runas del abecedario y el atril del grimorio (despertar 40, 80 y 120).
4. Si el usuario pide una migración: los tríos guardados en partidas viejas no se convierten en ranuras del grimorio.

## Lo que cambió en esta versión
Ver `CHANGES_v6.232.md`.
