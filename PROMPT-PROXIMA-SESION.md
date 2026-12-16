# PROMPT DE LA PRÓXIMA SESIÓN — v6.233

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.233`, con la misma casa de siempre: clonar, rama `wip/vX`, compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` y los bancos del arnés.

## Pendiente de la v6.233
1. **La v6.233 NO está publicada**: faltan los bancos del arnés. El código de los puntos 1 al 9 de la carta ya está hecho (ver `CHANGES_v6.233.md`). **El token de GitHub vive guardado en `/home/z/my-project/.github_token`** (petición del usuario: «este token debes guardarlo siempre si o si»). Para publicar, solo con el arnés en verde: `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.233 notas_v6233.md`. Nunca copiarlo dentro de `Aethon-Mod-Terraria` ni imprimirlo en una respuesta.
2. **Escribir y correr el banco `tools/arnes_v6224/V6233.cs`** (modo `figuras233`), con sus dos líneas de despacho en `Sistema.cs`; después correr `cubosolar224`, `dodecaedro230` e `icosaedro231` y actualizar lo que la carta cambió en `V6224b.cs`, `V6231.cs` y `V6230.cs`. El diseño completo de las comprobaciones está en `INFORME-CONTINUACION-v6.233.md`.
3. **El punto 10 de la carta, sin empezar**: «analiza los mods más populares y dime qué los hace divertidos, dame ideas para mejorar nuestro proyecto». Entregarlo como documento en `download/`, con fuentes reales y citadas.
4. Probar en el juego: el lazo `RayoConcentradoLoop.ogg` al disparar la Ira, el daño dentro del haz, los anillos en profundidad de las figuras y de los soles hijos, las estelas nuevas, el estallido, los proyectiles del grimorio contra el muñeco negro y la opción de inteligencia del libro (despertar 120).

## ESTADO FINAL — 16 de diciembre de 2026, 12:20

**Compilación definitiva:** `Compilation finished with 0 errors and 0 warnings` · 40.264.352 B · md5 `aead71599e1c206cafb551179185f03e`.
**Auditorías:** texturas `FALLOS: 0` · paridad de localización `FALLOS: 0` (403 claves en los dos idiomas).

**El arnés (servidor sin gráficos) sobre esta compilación:**

| Banco | Resultado |
| --- | --- |
| `figuras233` (el nuevo: las figuras, el Arsenal, el linaje y la Ira) | 44 comprobaciones · 44 bien · 0 mal · VERDE |
| `cubosolar224` | 60 · 60 · 0 · VERDE |
| `dodecaedro230` | 23 · 23 · 0 · VERDE |
| `icosaedro231` | 20 · 20 · 0 · VERDE |
| `runas222` | 7 · 7 · 0 · VERDE |
| `estelar224` | 12 · 12 · 0 · VERDE |
| `armas225` | 9 de 11 al correrlo; sus dos expectativas viejas ya se actualizaron en el banco (17 estelas registradas y resueltas; el consejo nuevo de la carta) y falta volver a correrlo |
| `estelas` | 94 de 98: sus cuatro rojas esperan las 27 clases de la v6.220 y desde la v6.225 el registro tiene 17 (las diez armas retiradas); el banco no se actualizó en esta versión |

Excepciones ajenas a la sonda: 0 en todos los bancos verdes.

**Lo que el arnés NO puede ver:** este sandbox no tiene gráficos ni audio. Los anillos a media profundidad, las estelas en cinco capas, el brillo por cara, el estallido y el lazo `RayoConcentradoLoop.ogg` solo se comprueban por sus números y su código; hay que verlos y oírlos en el juego.

**Lo que pasó con el sandbox:** el clon se recicló a mitad del trabajo y se perdió todo lo que no estaba publicado. La versión se reconstruyó desde los scripts guardados en `/home/z/my-project/scripts/` (`renombra_arsenal_v6233.py`, `ola_de_caras_v6233.py`, `sin_polvo_figuras_v6233.py`, `ira_v6233.py`, `arsenal_v6233.py`, `repara_tooltips_v6233.py`, `anillos_a_mitad_v6233.py`, `estelas_figuras_v6233.py`, `lineaje_v6233.py`, `arnes_v6233.py`, `arnes_v6233_viejos.py` y las copias de `scripts/nuevos_v6233/`), que es la forma de volver a levantarla si vuelve a pasar: sobre la v6.232 limpia, en la rama `wip/v6.233`, con `build.txt` en 6.233.

**Regla para la próxima sesión:** después de cada tramo, `bash /home/z/my-project/scripts/copia_seguridad_v6233.sh <etiqueta>` (guarda las fuentes fuera del clon, en `/home/z/my-project/.work/copia_v6233/`), y publicar en cuanto el arnés esté en verde.

**Pendiente de esta versión:** el informe del punto 10 (qué hace divertidos a los mods populares e ideas para Aethon) no se terminó; las notas de las fuentes abiertas quedaron en `/home/z/my-project/download/notas_mods_populares_v6233.md` para escribirlo.
