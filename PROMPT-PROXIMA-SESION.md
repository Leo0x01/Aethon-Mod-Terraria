# PROMPT PARA LA PRÓXIMA SESIÓN — Aethon, el Grimorio Eterno

Copia este texto tal cual. Antes de empezar, lee `INFORME-CONTINUACION-v6.227.md` y `CHANGES_v6.227.md` del repositorio (https://github.com/Leo0x01/Aethon-Mod-Terraria, etiqueta `v6.227`).

## Reglas de la casa (no cambian)

- **GitHub primero.** El sandbox se recicla sin aviso y solo lo que está en GitHub sobrevive: clonar el repositorio al empezar, subir la rama después de **cada** avance y no esperar al final de la sesión para publicar. Si el contexto se comprime, lo primero del siguiente turno es comprobar con `git status` y `git log origin/<rama>` qué quedó sin subir.
- **El token de GitHub** entra solo como variable de entorno en la propia orden (`GITHUB_TOKEN='<token>' bash tools/publica_github.sh 6.228 nota.md`); nunca se escribe en un archivo, ni en `.git/config`, ni en la respuesta. Si el usuario lo vuelve a pegar, usarlo en esa misma sesión.
- Compilar siempre con 0 errores y 0 avisos (`bash tools/build_v6189.sh`); auditoría de texturas con 0 fallos (`python3 tools/audita_texturas_v6209.py`); paridad de localización (`python3 tools/paridad_localizacion_v6227.py`, necesita `pip install --target /home/z/my-project/.work/pylibs hjson`).
- Bancos del arnés en VERDE antes de publicar: `bash tools/arnes_v6227.sh metronomo224 metronomo224 60` (57/57), `bash tools/arnes_v6227.sh armas225 armas225 30` (9/9) y `bash tools/arnes_v6227.sh sonda227 sonda227 30` (6 BIEN · 0 MAL · 4 NO MEDIBLE). Un cambio pequeño por compilación. Los informes quedan en `tools/arnes_v6224/*_informe.txt`.
- Publicar con `tools/publica_github.sh`: sube la rama, avanza `main` (solo avance rápido), mueve la etiqueta, crea o actualiza la Release con el `.tmod` y comprueba el md5 bajando el archivo de GitHub otra vez; deja una copia en `/home/z/my-project/download/`. Informe y prompt actualizados en el mismo commit.
- El sandbox no tiene GPU: nunca afirmar cómo pinta el driver del jugador.
- Entorno tras un reciclado: `bash tools/restaura_entorno_v6227.sh` (SDK y tModLoader en `/tmp`); el arnés se recrea solo en cada corrida.

## Dónde quedamos (v6.227)

La v6.227 es la versión de diagnóstico del cubo del Metrónomo Tardío: telemetría una vez por sesión (`[AethonMod] telemetria: CuboTardio/telemetria — …`), sonda del cubo al entrar al mundo (`[AethonMod] telemetria: CuboTardio/sonda — …`), caída automática al plano 2D y forzador F9 / `CuboTardioForzarVia2D`. Está publicada: `.tmod` de 39188206 B, md5 `03b4b829c24f71b9bc495201fc537726`, compilado desde el fuente de la etiqueta. Su fuente se reconstruyó desde el `.tmod` tras un reciclado y se comprobó contra el DLL original en IL, método a método (0 métodos con código distinto; el informe explica las diferencias de numeración de las clausuras del compilador). Pendiente de recibir: el `client.log` del jugador.

## Lo que falta

1. **El `client.log` del jugador con la v6.227**: instalar `AethonMod_v6.227.tmod`, entrar a un mundo con el Metrónomo Tardío, usar el arma 10 segundos, probar F9 a secas y mandar el `client.log`. Buscar las líneas `telemetria: CuboTardio/telemetria`, `telemetria: CuboTardio/sonda` y `telemetria: CuboTardio/F9`, y cualquier `aviso: RenderizadorDelCuboTardio`.
2. **Paso C según esa evidencia**: si la sonda dice MALLA CIEGA o CARAS INDEXADAS, corregir la variante de dibujo que falla en `RenderizadorDelCuboTardio`; si dice NO CONCLUYENTE, atender la llamada que indica el `en …`; si la telemetría muestra caja vacía u órdenes 0, mirar `viewport`, `targets` y `zoom`.
3. **El Effect en el servidor** (para que el arnés mida píxeles algún día): el dispositivo del arnés es un fantasma (`Call FNA3D_PrepareWindowAttributes first!`); con una ventana SDL preparada (`0x608 | FNA3D_PrepareWindowAttributes()` y `DeviceWindowHandle`, la receta de `SDL2_FNAPlatform.CreateWindow`) hay GL 4.5 real (llvmpipe) pero `new BasicEffect` lanza NullReferenceException dentro de `Effect..ctor`. Siguiente paso: comprobar si `Microsoft.Xna.Framework.Graphics.Effect.Resources.BasicEffect.fxb` se carga desde `FNA.dll` y, si carga, llamar a `MOJOSHADER_compileEffect` (exportado por `libFNA3D.so.0`) para leer el error real. Los scripts de esos experimentos se perdieron en el reciclado: hay que rehacerlos.
4. Actualizar informe y prompt, publicar la siguiente versión y resumir en español.

## Contexto del equipo del jugador

Intel UHD 630, D3D11, tModLoader 2026.10.3.1, Windows. En la v6.226 el cubo se veía como «una bolita de luz» y el log no tenía errores.
