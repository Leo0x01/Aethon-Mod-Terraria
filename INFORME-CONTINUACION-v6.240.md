# INFORME DE CONTINUACIÓN — v6.240

## Estado

- Repo `/home/z/my-project/Aethon-Mod-Terraria`, rama `wip/v6.240`. Commit `3ee67000` = revert de la v6.239 (árbol idéntico a la v6.238). Los cambios de la v6.240 están encima.
- Binario compilado: v6.240, 0 errores / 0 avisos, md5 `d1435db2a8dc997169356c303cad3962`, instalado en `$HOME/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod` y copiado a `download/AethonMod_v6.240.tmod`.
- **La release v6.240 NO está publicada en GitHub.** El banco `llegada240` terminó en ROJO (4 fallos de 107) y el banco `densidad` no había terminado al cerrar la sesión. La etiqueta y la release v6.239 siguen vivas en GitHub.

## Lo que queda por hacer, en orden

1. **El banco `llegada240`, sus 4 fallos:**
   - La Tinta al entrar no se puede medir en el servidor del arnés porque `RegaloDeEntradaSistema.Entregar` exige `Main.dedServ == false`. Opción: fingir `Main.dedServ` por reflexión en `Empezar240` (el banco ya finge `Main.myPlayer` y `Main.netMode`), o dar la comprobación por ejecutada solo en lectura y quitarla del recuento.
   - «El altar es el ACTIVO del mundo»: la comprobación (`V6240.cs`, bloque `if (altares > 0 && AltarUnicoSistema.HayActivo)`) solo es válida para el primer altar del mundo; la ley del altar único conserva el primero. Limitarla al primer caso con altar.
   - Terrenos naturales 4 y 6 sin altar: volcar en `DescribeTerreno240` las filas −4..+4 de las columnas −3..+3 (no solo la fila del suelo) y repetir el banco para ver qué impide el anclaje.
2. **Bancos de regresión:** `bash tools/repite_bancos_v6240.sh`. Al cerrar la sesión, 7 de 9 en VERDE; `densidad` (240 s) sin resultado.
3. **Publicar:** `bash tools/publica_github.sh 6.240 notas_v6.240.md` (con los documentos en la raíz del repo). Después retirar la v6.239: copiar antes `download/AethonMod_v6.239.tmod` a `/home/z/my-project/.work/retirada_v6.239/`, borrar la release y la etiqueta remota `v6.239`.
4. **La auditoría** (`download/AUDITORIA-v6.238.md`): los hallazgos marcados [revisor] no los he vuelto a comprobar yo. Prioridad: los dos «sin confirmar» de gravedad alta (ofrenda del altar en multijugador y migración del legado) y los dos de la sección 5 que dependen de internals del juego.

## Lo que no está verificado

- La Tinta al entrar al mundo: por lectura de código, no por ejecución.
- El aspecto del evento: este entorno no tiene gráficos.
- Que el `ai` de la bruma llegue a cero en el juego real: solo se observó en el servidor del arnés.

## Prompt para la próxima sesión

> Continúa la v6.240 del mod Aethon, the Eternal Grimoire (repo `/home/z/my-project/Aethon-Mod-Terraria`, rama `wip/v6.240`). Lee `/home/z/my-project/download/INFORME-CONTINUACION-v6.240.md` y `/home/z/my-project/download/AUDITORIA-v6.238.md`. Corrige los 4 fallos del banco `llegada240` que quedan (tres son del propio banco: la entrega exige `Main.dedServ` a falso, la comprobación del altar activo solo vale para el primero, y dos terrenos naturales sin altar cuya causa hay que medir), compila con `bash tools/build_v6189.sh` (0 errores / 0 avisos), pasa `python3 tools/audita_texturas_v6209.py` y `python3 tools/paridad_localizacion_v6227.py`, corre los nueve bancos con `bash tools/repite_bancos_v6240.sh` hasta que todos estén en VERDE, publica con `bash tools/publica_github.sh 6.240 notas_v6.240.md` y retira la release y la etiqueta v6.239. No corrijas nada de la auditoría sin que el usuario lo pida.
