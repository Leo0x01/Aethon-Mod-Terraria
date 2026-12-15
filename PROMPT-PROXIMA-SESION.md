# PROMPT PARA LA PRÓXIMA SESIÓN — Aethon, el Grimorio Eterno

Copia este texto tal cual. Antes de empezar, lee `INFORME-CONTINUACION-v6.227.md` y `CHANGES_v6.227.md` del repositorio (https://github.com/Leo0x01/Aethon-Mod-Terraria).

## Reglas de la casa (no cambian)

- Compilar siempre con 0 errores y 0 avisos (`bash tools/build_v6189.sh`); auditoría de texturas con 0 fallos (`python3 tools/audita_texturas_v6209.py`); paridad de localización (`python3 scripts/paridad_localizacion_v6227.py`).
- Bancos del arnés en VERDE antes de publicar: `bash tools/arnes_v6227.sh metronomo224 metronomo224 70` (57/57) y `bash tools/arnes_v6227.sh armas225 armas225 70` (9/9). Un cambio pequeño por compilación.
- Publicar: rama → main solo con todo verde, tag `vX.Y`, Release de GitHub con el `.tmod` (md5 comprobado al volver a bajarlo), copia del `.tmod` en `/home/z/my-project/download/`, informe y prompt actualizados.
- El token de GitHub entra solo por la variable de entorno `GITHUB_TOKEN` en el comando; nunca se escribe en archivos ni se repite en la respuesta.
- El sandbox no tiene GPU: nunca afirmar cómo pinta el driver del jugador.

## Dónde quedamos (v6.227)

La v6.227 es la versión de diagnóstico del cubo del Metrónomo Tardío: telemetría una vez por sesión (`[AethonMod] telemetria: CuboTardio/telemetria — …`), sonda del cubo al entrar al mundo (`[AethonMod] telemetria: CuboTardio/sonda — …`), caída automática al plano 2D y forzador F9 / `CuboTardioForzarVia2D`. Build final md5 `d722776a4c61d582dc55479ccc158ddf` (0/0), auditoría 0 fallos, metronomo224 57/57, armas225 9/9, banco sonda227 6 BIEN · 0 MAL · 4 NO MEDIBLE (sin GPU en el servidor).

## Lo primero: publicar (si no se hizo ya)

Si el repositorio remoto no tiene el tag `v6.227`, ejecutar con un token válido:

```
GITHUB_TOKEN='<token temporal>' bash tools/publica_github.sh v6.227
```

## Lo que falta

1. **El `client.log` del jugador con la v6.227**: instalar `AethonMod_v6.227.tmod`, entrar a un mundo con el Metrónomo Tardío, usar el arma 10 segundos, probar F9 y mandar el `client.log`. Buscar las líneas `telemetria: CuboTardio/telemetria` y `telemetria: CuboTardio/sonda` y cualquier `aviso: RenderizadorDelCuboTardio`.
2. **Paso C según esa evidencia**: si la sonda dice MALLA CIEGA o CARAS INDEXADAS, corregir la variante de dibujo que falla en `RenderizadorDelCuboTardio`; si dice NO CONCLUYENTE, atender la llamada que indica el `en …`; si la telemetría muestra caja vacía u órdenes 0, mirar `viewport`, `targets` y `zoom`.
3. **El Effect en el servidor** (para que el arnés mida píxeles algún día): el dispositivo del arnés es un fantasma (`Call FNA3D_PrepareWindowAttributes first!`); con la receta de ventana de `tools/prueba_efecto_fna.sh` hay GL 4.5 real (llvmpipe) pero `new BasicEffect` aún lanza NullReferenceException dentro de `Effect..ctor`. Siguiente paso: comprobar si `Microsoft.Xna.Framework.Graphics.Effect.Resources.BasicEffect.fxb` se carga desde `FNA.dll` y, si carga, llamar a `MOJOSHADER_compileEffect` (exportado por `libFNA3D.so.0`) para leer el error real. Si se logra, cambiar `Gl.Asegurar()` a la receta de ventana y el banco `sonda227` medirá de verdad.
4. Actualizar informe y prompt, publicar la siguiente versión y resumir en español.

## Contexto del equipo del jugador

Intel UHD 630, D3D11, tModLoader 2026.10.3.1, Windows. En la v6.226 el cubo se veía como «una bolita de luz» y el log no tenía errores.
