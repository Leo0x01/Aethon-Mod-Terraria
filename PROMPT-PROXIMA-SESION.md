# PROMPT PARA LA PRÓXIMA SESIÓN — Aethon, el Grimorio Eterno

Copia este texto tal cual. Antes de empezar, lee `INFORME-CONTINUACION-v6.230.md` y `CHANGES_v6.230.md` del repositorio (https://github.com/Leo0x01/Aethon-Mod-Terraria, etiqueta `v6.230`).

## Reglas de la casa (no cambian)

- **GitHub primero.** El sandbox se recicla sin aviso y solo lo que está en GitHub sobrevive: clonar el repositorio al empezar, subir la rama después de **cada** avance y no esperar al final de la sesión para publicar. Si el contexto se comprime, lo primero del siguiente turno es comprobar con `git status` y `git log origin/<rama>` qué quedó sin subir.
- **El token de GitHub** entra solo como variable de entorno en la propia orden (`GITHUB_TOKEN='<token>' bash tools/publica_github.sh 6.231 nota.md`); nunca se escribe en un archivo, ni en `.git/config`, ni en la respuesta. Si el usuario lo vuelve a pegar, usarlo en esa misma sesión.
- Compilar siempre con 0 errores y 0 avisos (`bash tools/build_v6189.sh`); auditoría de texturas con 0 fallos (`python3 tools/audita_texturas_v6209.py`, que desde la v6.228 rechaza las peticiones en diferido leídas con `.Value`); paridad de localización (`python3 tools/paridad_localizacion_v6227.py`, necesita `pip install --target /home/z/my-project/.work/pylibs hjson`).
- Bancos del arnés en VERDE antes de publicar: `bash tools/arnes_v6227.sh dodecaedro230 dodecaedro230 60` (23/23, el nuevo), `bash tools/arnes_v6227.sh metronomo224 metronomo224 60` (59/59), `bash tools/arnes_v6227.sh armas225 armas225 30` (11/11), `bash tools/arnes_v6227.sh sonda227 sonda227 30` (6 BIEN · 0 MAL · 4 NO MEDIBLE) y `bash tools/arnes_v6227.sh estelar224 estelar224 45` (12/12). Al cambiar de versión hay que actualizar la comprobación de versión de `tools/arnes_v6224/V6224b.cs`, y los informes nuevos se copian a mano de `/home/z/my-project/arnes/salida/` a `tools/arnes_v6224/`. El RESUMEN del banco debe decir «resultado: VERDE» literalmente (el lanzador lo busca palabra por palabra).
- Publicar con `tools/publica_github.sh`: sube la rama, avanza `main` (solo avance rápido), mueve la etiqueta, crea o actualiza la Release con el `.tmod` y comprueba el md5 bajando el archivo de GitHub otra vez; deja una copia en `/home/z/my-project/download/`. Informe y prompt actualizados en el mismo commit.
- El sandbox no tiene GPU: nunca afirmar cómo pinta la tarjeta del jugador.
- Entorno tras un reciclado: `bash tools/restaura_entorno_v6227.sh` (SDK y tModLoader en `/tmp`); el arnés se recrea solo en cada corrida. Para descompilar: `DOTNET_ROOT=/tmp/sdk DOTNET_ROLL_FORWARD=Major ilspycmd -t <tipo> <dll>` (el ilspycmd vive en `/home/z/my-project/.work/tools/` si sobrevivió; si no, `dotnet tool install --global ilspycmd --version 8.2.0.7535`).

## Dónde quedamos (v6.230)

EL DODECAEDRO SOLAR está hecho y publicado: la nueva versión del arma de la casa que pidió la carta («en vez de ser un cubo será un Dodecaedro y el arma se llamará Dodecaedro Solar, en la creación del Dodecaedro no deben de haber rastros o referencias del metrónomo»). Es un arma NUEVA, hermana del Metrónomo Tardío (que sigue existiendo): un sol dorado (blanco-oro-ámbar) dentro de un dodecaedro de doce ventanas pentagonales, con el sol pintado dentro (lejanas → sol → cercanas → halos), parálajes propios, aristas de 1 píxel, siete texturas y cinco sonidos de gong nuevos, brasas doradas de rastro y anillos de onda al estallar. Sus cuatro archivos (`GeometriaDelDodecaedro.cs`, `PintorDelDodecaedro.cs`, `DodecaedroSolarProyectil.cs`, `DodecaedroSolar.cs`) no mencionan ni una vez al arma anterior — el banco `dodecaedro230` lo comprueba en cada corrida, además de la geometría (pentágonos regulares, sólido que cierra en veinte esquinas compartidas de a tres, direcciones en el convenio (0, ±φ, ±1)), las órdenes (38/50), las texturas, los sonidos, la bolsa con las dos armas y el vuelo entero. Cinco bancos en verde (23/23 · 59/59 · 11/11 · 6·0·4 · 12/12). `.tmod` de 40104422 B, md5 `99eb48ff82feb2617da45fdde663f007`.

## Lo que falta

1. **La confirmación visual del jugador** (el servidor no tiene GPU): si algo se ve raro, pedir el `client.log` y mirar la línea `DodecaedroSolar/telemetria` (órdenes, texturas, zoom, caja y tarjeta). La línea del cubo es `CuboTardio/telemetria`.
2. **Ajustes finos a la vista del jugador**, uno por compilación: tamaño (`RadioPentagonal` 52, `DespegueAbierto` 88, `RadioDelSol` 50), tinte de las doce ventanas (la tabla `Tintes`), el vaivén (0,38) o la velocidad del giro del sol.
3. Si el jugador pide que el Dodecaedro **reemplace** al Metrónomo (hoy son hermanas), retirar el cubo es un turno aparte: borrar sus clases, actualizar la bolsa, el kit, los bancos `metronomo224`/`sonda227`/`estelar224` y las claves de localización (la regla de la casa: las texturas se quedan).
4. Actualizar informe y prompt, publicar la siguiente versión y resumir en español.

## Contexto del equipo del jugador

Intel UHD 630, D3D11, tModLoader 2026.10.3.1, Windows, pantalla de 1920×1080. Con la v6.228 el cubo ya se ve («ahora sí sale el cubo») y la v6.229 le dio el sol blanco-azul-morado dentro. El dodecaedro usa la MISMA tubería de malla (BasicEffect con la proyección propia de la casa), así que en ese equipo debe pintar por la vía 3D; la telemetría lo confirmará.
