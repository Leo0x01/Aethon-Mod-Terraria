# PROMPT PARA LA PRÓXIMA SESIÓN — Aethon, el Grimorio Eterno

Copia este texto tal cual. Antes de empezar, lee `INFORME-CONTINUACION-v6.228.md` y `CHANGES_v6.228.md` del repositorio (https://github.com/Leo0x01/Aethon-Mod-Terraria, etiqueta `v6.228`).

## Reglas de la casa (no cambian)

- **GitHub primero.** El sandbox se recicla sin aviso y solo lo que está en GitHub sobrevive: clonar el repositorio al empezar, subir la rama después de **cada** avance y no esperar al final de la sesión para publicar. Si el contexto se comprime, lo primero del siguiente turno es comprobar con `git status` y `git log origin/<rama>` qué quedó sin subir.
- **El token de GitHub** entra solo como variable de entorno en la propia orden (`GITHUB_TOKEN='<token>' bash tools/publica_github.sh 6.229 nota.md`); nunca se escribe en un archivo, ni en `.git/config`, ni en la respuesta. Si el usuario lo vuelve a pegar, usarlo en esa misma sesión.
- Compilar siempre con 0 errores y 0 avisos (`bash tools/build_v6189.sh`); auditoría de texturas con 0 fallos (`python3 tools/audita_texturas_v6209.py`, que desde la v6.228 rechaza las peticiones en diferido leídas con `.Value`); paridad de localización (`python3 tools/paridad_localizacion_v6227.py`, necesita `pip install --target /home/z/my-project/.work/pylibs hjson`).
- Bancos del arnés en VERDE antes de publicar: `bash tools/arnes_v6227.sh metronomo224 metronomo224 60` (57/57), `bash tools/arnes_v6227.sh armas225 armas225 30` (9/9) y `bash tools/arnes_v6227.sh sonda227 sonda227 30` (6 BIEN · 0 MAL · 4 NO MEDIBLE). Un cambio pequeño por compilación. Al cambiar de versión hay que actualizar la comprobación de versión de `tools/arnes_v6224/V6224b.cs`, y los informes nuevos se copian a mano de `/home/z/my-project/arnes/salida/` a `tools/arnes_v6224/`.
- Publicar con `tools/publica_github.sh`: sube la rama, avanza `main` (solo avance rápido), mueve la etiqueta, crea o actualiza la Release con el `.tmod` y comprueba el md5 bajando el archivo de GitHub otra vez; deja una copia en `/home/z/my-project/download/`. Informe y prompt actualizados en el mismo commit.
- El sandbox no tiene GPU y el cliente de tModLoader no arranca sin Steam: nunca afirmar cómo pinta la tarjeta del jugador.
- Entorno tras un reciclado: `bash tools/restaura_entorno_v6227.sh` (SDK y tModLoader en `/tmp`); el arnés se recrea solo en cada corrida. Para descompilar: `DOTNET_ROOT=/tmp/sdk DOTNET_ROLL_FORWARD=Major /home/z/my-project/.work/tools/ilspycmd -t <tipo> <dll>`.

## Dónde quedamos (v6.228)

La causa de la «bolita de luz» del Metrónomo Tardío estaba en nuestro código: las cuatro texturas del cubo se pedían con `AssetRequestMode.AsyncLoad` y `.Value` entregaba el marcador transparente de 1×1 de ReLogic. La v6.228 las pide en `ImmediateLoad`, registra el fallo si falta un archivo y la auditoría impide que vuelva. Publicada: `.tmod` de 39189219 B, md5 `fa6fe25f193117e36ef3d234a1a1d70d`. La investigación pedida está cerrada: la esfera de Wrath of the Gods es un sprite con shader de píxeles (no una malla) y Terraria3DKit es una librería alfa abandonada que usa el mismo método que el cubo (informe, sección 6).

## Lo que falta

1. **El `client.log` del jugador con la v6.228.** Buscar la línea `telemetria: CuboTardio/telemetria`: debe decir `texturas=256x256/256x256/64x64/256x128/64x64`. Si dice `1x1`, la causa es otra: mirar si aparece `FALLO en MetronomoTardioProyectil` y qué excepción lo acompaña. Mirar también `telemetria: CuboTardio/sonda` (con las texturas cargadas sus recuentos de píxeles dejan de ser 0).
2. **Si el cubo ya se ve:** preguntar al jugador si quiere la esfera solar con más volumen. Camino posible: el truco de Wrath of the Gods (sprite más shader que recoge las coordenadas hacia el centro, `SunShader.fx`), en una versión aparte y de a un cambio por compilación.
3. **Si el cubo sigue sin verse con las texturas bien medidas:** atender el veredicto de la sonda (MALLA SANA, CARAS INDEXADAS, MALLA CIEGA o NO CONCLUYENTE) y corregir en `RenderizadorDelCuboTardio.cs` la variante de dibujo que falle.
4. **El Effect en el servidor** (para que el arnés mida píxeles algún día): con una ventana SDL preparada hay GL 4.5 por software (llvmpipe) pero `new BasicEffect` lanza NullReferenceException dentro de `Effect..ctor`; el siguiente paso es comprobar si `BasicEffect.fxb` se carga desde `FNA.dll` y leer el error real con `MOJOSHADER_compileEffect`.
5. Actualizar informe y prompt, publicar la siguiente versión y resumir en español.

## Contexto del equipo del jugador

Intel UHD 630, D3D11, tModLoader 2026.10.3.1, Windows, pantalla de 1920×1080. Con la v6.227 la telemetría del cubo medía `texturas=1x1/1x1/1x1/1x1/64x64` y la sonda pintaba 0 píxeles salvo los halos.
