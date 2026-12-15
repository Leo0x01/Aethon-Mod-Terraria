# INFORME DE CONTINUACIÓN — v6.227

Proyecto: **Aethon, el Grimorio Eterno** (tModLoader) · Fecha: 2026-12-15 · Repositorio: https://github.com/Leo0x01/Aethon-Mod-Terraria
Problema abierto: el cubo 3D del **Metrónomo Tardío** (`RenderizadorDelCuboTardio`) se ve como «una bolita de luz» en el equipo del jugador (Intel UHD 630, D3D11, tML 2026.10.3.1); el `client.log` de la v6.226 tenía 0 FALLO y 0 avisos.

## 1. Estado

| Qué | Resultado |
| --- | --- |
| Compilación (`tools/build_v6189.sh`, tML 2026.09.3.1) | 0 errores · 0 avisos |
| `.tmod` final | 39188541 B · md5 `d722776a4c61d582dc55479ccc158ddf` |
| Auditoría de texturas (`tools/audita_texturas_v6209.py`) | FALLOS: 0 (515 pedidos) |
| Paridad de localización es-ES / en-US | OK (884/884) |
| Banco metronomo224 | 57 comprobaciones · BIEN 57 · MAL 0 · VERDE |
| Banco armas225 | 9 comprobaciones · BIEN 9 · MAL 0 · VERDE |
| Banco sonda227 (nuevo) | 6 comprobaciones · BIEN 6 · MAL 0 · NO MEDIBLE 4 |

Los dos bancos de la casa se pasaron con el build **final** (no con el primero). El banco nuevo solo puede medir lo que no exige GPU; el lanzador lo marca ROJO por las 8 líneas `Exception` esperadas del dispositivo sin OpenGL (abajo, sección 7).

## 2. Qué trae la v6.227 (pasos A y B del plan)

- **Paso A — telemetría** (`RenderizadorDelCuboTardio.DibujarMalla` → `RegistroSistema.Telemetria`): una línea por sesión en `client.log`: `[AethonMod] telemetria: CuboTardio/telemetria — ordenes=… texturas=…/…/… viewport=WxH buffer=WxH uso=… targets=… zoom=… centro=x,y cara0=(x,y,w=)×4 caja=min..max tarjeta=…`. Va con nivel de error para que el jugador la encuentre; no es un fallo. Si la propia telemetría falla escribe `NO CONCLUYENTE: … · en <llamada>` y no fuerza la vía 2D.
- **Sonda** (`SondaDelCuboTardio`, en `PostUpdateEverything`, cuando el búffer solo tiene el fotograma ya presentado): dibuja en un lienzo 384×384 un control de sprites (4096 px) y las caras del cubo con las dos variantes de dibujo; veredictos MALLA SANA / CARAS INDEXADAS / MALLA CIEGA / NO CONCLUYENTE (con la llamada que falló). Si el cubo no puede pintarse, la malla cae sola al plano 2D. Nunca deja el dispositivo cambiado (lienzos 0→0, viewport intacto, 0 FALLO).
- **Paso B — forzador**: `CuboTardioForzarVia2D` en la configuración y la tecla **F9** a secas (Mayús+F9 es el cambio de iluminación del juego: `Main.DoUpdate_F9_ToggleLighting` exige Mayús).
- Localización es-ES y en-US; `build.txt` = 6.227; arnés reconstruido desde el repositorio (`tools/arnes_v6227.sh` + `tools/restaura_arnes_v6227.sh`).

## 3. Verificado en el servidor

- La geometría de la sonda es sana: la cara 0 cae dentro del lienzo (esquinas (139.1,131.6)..(248.6,169.6) px, w=215.7, caja del cubo 129.2×131.5 px).
- La sonda, cuando no puede crear el lote, falla con elegancia: `NO CONCLUYENTE: NullReferenceException … · en Microsoft.Xna.Framework.Graphics.Effect.INTERNAL_parseEffectStruct`, restaura el dispositivo y no aplica ningún veredicto.

## 4. Lo que NO está verificado (y por qué)

- **El píxel del cubo en una GPU real, y en concreto Intel D3D11.** En este sandbox no hay GPU y el servidor dedicado no tiene contexto OpenGL de verdad (sección 7). Ninguna afirmación sobre cómo pinta el driver.
- La malla del cubo, su telemetría y el forzador ejecutados de verdad: solo se pueden medir en el equipo del jugador, con el `client.log` de la v6.227.

## 5. Hallazgos nuevos (código descompilado de tModLoader y FNA)

1. **El «dispositivo» del arnés es un fantasma.** `new GraphicsDevice(null, HiDef, pp)` sin ventana hace que FNA3D responda `Call FNA3D_PrepareWindowAttributes first!` y devuelva un dispositivo sin contexto: acepta texturas y lienzos sin error (todo es un no-op) pero ningún Effect compila. Esta es la causa real del límite de la casa «el Effect de FNA muere en servidor».
2. **El sandbox sí tiene OpenGL de verdad**: con una ventana SDL preparada (`0x608 | FNA3D_PrepareWindowAttributes()` y `DeviceWindowHandle`, la receta de `SDL2_FNAPlatform.CreateWindow`) FNA3D informa `OpenGL Renderer: llvmpipe (LLVM 19.1.7, 256 bits) · OpenGL Driver: 4.5 (Compatibility Profile) Mesa 25.0.7 · MojoShader Profile: glsl120`, también con `FNA_PLATFORM_BACKEND=NONE` (la variable que exporta tML en el servidor). Pero `new BasicEffect` sigue lanzando NullReferenceException dentro de `Effect..ctor`; no se llegó al fondo (ver el prompt).
3. **El cliente real no arranca en el sandbox**: `InstallVerifier.DetectPlatform` da por hecho Steam si no encuentra `Terraria.exe` o `Terraria_v1.4.5.8.exe` al lado, y la vía GOG exige el ejecutable original con md5 válido. Steam no está → FATAL «Please ensure Steam is logged in and running.». No se intentó saltarse la comprobación.
4. `SDL_INIT_VIDEO` es `0x20` (20 decimal inicializa TIMER|AUDIO): un error propio que hizo parecer que la SDL no tenía GL.
5. La API de GitHub sin autenticar está limitada por IP compartida; el token del usuario no se guardó (por seguridad) y ya no está disponible tras el reinicio de contexto: **nada se ha subido a GitHub en esta sesión**.

## 6. Dónde vive todo

- Repositorio local: `/home/z/my-project/Aethon-Mod-Terraria` (rama `wip/v6.227`, main avanzado en local, tag `v6.227` local).
- Herramientas fuera del repositorio (se pierden con el recycle): SDK .NET 8.0.404 en `/tmp/sdk`, tModLoader 2026.09.3.1 en `/tmp/tml`, decompilaciones en `/home/z/my-project/.work/decomp`, fuentes de FNA3D en `/home/z/my-project/.work/fna3d`.
- El arnés escribe en `/home/z/my-project/arnes/salida` y `/tmp/arnes_*.log`; el mod se instala en `~/.local/share/Terraria/tModLoader/Mods`.

## 7. Bitácora de la sesión

1. Se restauró el entorno (SDK, tML) y se construyó la v6.227 con la telemetría, la sonda, el forzador y la localización.
2. Se endureció el código nuevo: telemetría con su propio try/catch, control de la sonda sin depender de `Main.spriteBatch`, F9 sin Mayús, `Donde(ex)` en los NO CONCLUYENTE.
3. Se recreó el arnés desde el repositorio y se pasó metronomo224 (57/57) y armas225 (9/9).
4. Se escribió el banco sonda227 (`tools/arnes_v6224/V6227.cs`): ROJO al principio (6 BIEN / 4 MAL) por el Effect.
5. Se investigó: el cliente real (bloqueado por Steam/GOG), `InstallVerifier`, `TerrariaSteamClient`, la creación de ventana de FNA y `prueba_efecto_fna.sh` (tres recetas de dispositivo × dos modos). Resultado: fantasma confirmado, GL real disponible, Effect aún sin explicar.
6. El banco sonda227 pasó a decir NO MEDIBLE (sin contar MAL) en las cuatro comprobaciones que exigen GPU.
7. Verificación final con el build definitivo: 0/0, auditoría 0, paridad OK, 57/57, 9/9, sonda227 6 BIEN · 0 MAL · 4 NO MEDIBLE.
