# PROMPT PARA LA PRÓXIMA SESIÓN — Aethon, el Grimorio Eterno

Copia este texto tal cual. Antes de empezar, lee `INFORME-CONTINUACION-v6.229.md` y `CHANGES_v6.229.md` del repositorio (https://github.com/Leo0x01/Aethon-Mod-Terraria, etiqueta `v6.229`).

## Reglas de la casa (no cambian)

- **GitHub primero.** El sandbox se recicla sin aviso y solo lo que está en GitHub sobrevive: clonar el repositorio al empezar, subir la rama después de **cada** avance y no esperar al final de la sesión para publicar. Si el contexto se comprime, lo primero del siguiente turno es comprobar con `git status` y `git log origin/<rama>` qué quedó sin subir.
- **El token de GitHub** entra solo como variable de entorno en la propia orden (`GITHUB_TOKEN='<token>' bash tools/publica_github.sh 6.230 nota.md`); nunca se escribe en un archivo, ni en `.git/config`, ni en la respuesta. Si el usuario lo vuelve a pegar, usarlo en esa misma sesión.
- Compilar siempre con 0 errores y 0 avisos (`bash tools/build_v6189.sh`); auditoría de texturas con 0 fallos (`python3 tools/audita_texturas_v6209.py`, que desde la v6.228 rechaza las peticiones en diferido leídas con `.Value`); paridad de localización (`python3 tools/paridad_localizacion_v6227.py`, necesita `pip install --target /home/z/my-project/.work/pylibs hjson`).
- Bancos del arnés en VERDE antes de publicar: `bash tools/arnes_v6227.sh metronomo224 metronomo224 60` (59/59), `bash tools/arnes_v6227.sh armas225 armas225 30` (11/11), `bash tools/arnes_v6227.sh sonda227 sonda227 30` (6 BIEN · 0 MAL · 4 NO MEDIBLE) y, desde la v6.229, `bash tools/arnes_v6227.sh estelar224 estelar224 45` (12/12). Al cambiar de versión hay que actualizar la comprobación de versión de `tools/arnes_v6224/V6224b.cs`, y los informes nuevos se copian a mano de `/home/z/my-project/arnes/salida/` a `tools/arnes_v6224/`. Los números del cubo (caras 105, sol de radio 51, cámara 360, caja 144, estallido 240) y la secuencia de órdenes (lejanas → sol → cercanas → halos al final) los mide el banco: si cambian, cambia el banco con ellos.
- Publicar con `tools/publica_github.sh`: sube la rama, avanza `main` (solo avance rápido), mueve la etiqueta, crea o actualiza la Release con el `.tmod` y comprueba el md5 bajando el archivo de GitHub otra vez; deja una copia en `/home/z/my-project/download/`. Informe y prompt actualizados en el mismo commit.
- El sandbox no tiene GPU: nunca afirmar cómo pinta la tarjeta del jugador.
- Entorno tras un reciclado: `bash tools/restaura_entorno_v6227.sh` (SDK y tModLoader en `/tmp`); el arnés se recrea solo en cada corrida. Para descompilar: `DOTNET_ROOT=/tmp/sdk DOTNET_ROLL_FORWARD=Major ilspycmd -t <tipo> <dll>` (el ilspycmd vive en `/home/z/my-project/.work/tools/` si sobrevivió; si no, `dotnet tool install --global ilspycmd --version 8.2.0.7535`).

## Dónde quedamos (v6.229)

La ronda de mejoras del cubo del Metrónomo Tardío está hecha y publicada: sol blanco-azul-morado DENTRO del cubo (caras lejanas → sol → caras cercanas → halos al final, en la malla 3D y en la vía 2D), bordes de 1 píxel (marco de un texel en una hoja de 128), todo el conjunto un 50 % más grande (caja 144, estallido 240), rastro de cuatro runas (menor, círculo, doble y chispa rúnica), cinco sonidos de la casa en `.wav` (uso, golpe, cierre, encendido y estallido), y el haz de la Ira de un Ser Exterior hiere con la silueta entera del conducto (`PerfilDeHaz.GrosorDeColision` lo afina; el jefe conserva su cono de 0,28 rad) y suelta sus doce runas del abecedario en las tres conductas (el arma las estrenó: solo las tenía el grimorio). Compilada 0/0, auditoría y paridad 0 fallos, cuatro bancos en verde — el estelar se reparó porque apuntaba a la Vela del Alba, retirada en la v6.224. `.tmod` de 39567610 B, md5 `191a50752c61f2e3da3cc87acd1cc151`.

## Lo que falta

1. **La confirmación visual del jugador** (el servidor no tiene GPU): si algo se ve raro, pedir el `client.log` y mirar la línea `telemetria: CuboTardio/telemetria` — ahora debe decir `texturas=256x256/256x256/128x128/256x128/64x64` (el marco nuevo mide 128; en la v6.228 era 64).
2. **Ajustes finos a la vista del jugador**, uno por compilación: el ancho que hiere del haz (`PerfilDeHaz.GrosorDeColision`, 1 = el cuerpo de plasma visible; 2,5 cubriría el resplandor), la densidad de runas del haz (`RunasDelConducto`/`CadaCuantoRuna`), el tamaño del sol (`RadioDelSol`) o el grosor del filete (la tabla `escalones` de `tools/gen_sol_tardio_v6229.py`).
3. Si el jugador quiere la esfera solar con más volumen, el camino estudiado es el truco de Wrath of the Gods (sprite más shader de píxeles que recoge las UV hacia el centro; informe de la v6.228, sección 6).
4. Actualizar informe y prompt, publicar la siguiente versión y resumir en español.

## Contexto del equipo del jugador

Intel UHD 630, D3D11, tModLoader 2026.10.3.1, Windows, pantalla de 1920×1080. Con la v6.228 el cubo ya se ve («ahora sí sale el cubo») y la telemetría medía las texturas reales. La v6.229 cambia cómo se ve: sol dentro del cubo, bordes finos, 50 % más grande, runas y sonidos nuevos.
