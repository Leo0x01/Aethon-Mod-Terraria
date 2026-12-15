# INFORME DE CONTINUACIÓN — v6.227

Proyecto: **Aethon, el Grimorio Eterno** (tModLoader) · Fecha: 2026-12-15 · Repositorio: https://github.com/Leo0x01/Aethon-Mod-Terraria
Problema abierto: el cubo 3D del **Metrónomo Tardío** (`RenderizadorDelCuboTardio`) se ve como «una bolita de luz» en el equipo del jugador (Intel UHD 630, D3D11, tML 2026.10.3.1); el `client.log` de la v6.226 tenía 0 FALLO y 0 avisos.

## 1. Estado

| Qué | Resultado |
| --- | --- |
| Compilación (`tools/build_v6189.sh`, tML 2026.09.3.1) | 0 errores · 0 avisos |
| `.tmod` publicado (compilado desde el fuente de la etiqueta `v6.227`) | 39188206 B · md5 `03b4b829c24f71b9bc495201fc537726` |
| Auditoría de texturas (`tools/audita_texturas_v6209.py`) | FALLOS: 0 (515 pedidos) |
| Paridad de localización (`tools/paridad_localizacion_v6227.py`) | FALLOS: 0 · es-ES 2179 claves · en-US 2190 · 407 claves del código presentes en los dos idiomas |
| Banco metronomo224 | 57 comprobaciones · BIEN 57 · MAL 0 · VERDE |
| Banco armas225 | 9 comprobaciones · BIEN 9 · MAL 0 · VERDE |
| Banco sonda227 | 6 comprobaciones · BIEN 6 · MAL 0 · NO MEDIBLE 4 · «VERDE EN LO MEDIBLE» |

Todo lo de la tabla se midió en este sandbox contra el `.tmod` publicado. El banco sonda227 solo puede medir lo que no exige GPU; sus 8 líneas `Exception` esperadas llevan todas `SONDA227` y el lanzador las distingue de cualquier otra (que sería roja).

## 2. Qué trae la v6.227 (pasos A y B del plan)

- **Paso A — telemetría** (`RenderizadorDelCuboTardio.DibujarMalla` → `RegistroSistema.Telemetria`): una línea por sesión en `client.log`: `[AethonMod] telemetria: CuboTardio/telemetria — ordenes=… texturas=…/…/… viewport=WxH buffer=WxH uso=… targets=… zoom=… centro=x,y cara0=(x,y,w=)×4 caja=min..max tarjeta=…`. Va con nivel de error para que el jugador la encuentre; no es un fallo. Si la propia telemetría falla escribe `NO CONCLUYENTE: …` y no fuerza la vía 2D.
- **Sonda** (`SondaDelCuboTardio`, en `PostUpdateEverything`, cuando el búffer solo tiene el fotograma ya presentado): dibuja en un lienzo 384×384 un control de sprites y las caras del cubo con las dos variantes de dibujo; veredictos MALLA SANA / CARAS INDEXADAS / MALLA CIEGA / NO CONCLUYENTE (con la llamada que falló). Si el cubo no puede pintarse, la malla cae sola al plano 2D. Nunca deja el dispositivo cambiado (lienzos 0→0, viewport intacto, 0 FALLO).
- **Paso B — forzador**: `CuboTardioForzarVia2D` en la configuración y la tecla **F9** a secas (Mayús+F9 es el cambio de iluminación del juego: `Main.DoUpdate_F9_ToggleLighting` exige Mayús).
- Localización es-ES y en-US; `build.txt` = 6.227; arnés en el repositorio (`tools/arnes_v6224/`) y lanzador `tools/arnes_v6227.sh`.

## 3. Verificado en el servidor

- La geometría de la sonda es sana: la cara 0 cae dentro del lienzo (esquinas (139.1,131.6)..(248.6,169.6) px, w=215.7), según `tools/arnes_v6224/sonda227_informe.txt`.
- La sonda, cuando no puede crear el lote, falla sin romper nada: `NO CONCLUYENTE: NullReferenceException … · en Microsoft.Xna.Framework.Graphics.Effect.INTERNAL_parseEffectStruct`, restaura el dispositivo y no aplica ningún veredicto.
- **El fuente del repositorio es el del `.tmod` original.** El DLL original (extraído del `.tmod` de antes del reciclado) y el DLL compilado desde el fuente reconstruido se compararon de dos maneras: el C# descompilado de los 837 tipos es idéntico, y el IL comparado método a método (`tools/compara_il_v6227.py`) da 8318 métodos en los dos, **0 con código distinto**.

## 4. Lo que NO está verificado (y por qué)

- **El píxel del cubo en una GPU real, y en concreto Intel D3D11.** En este sandbox no hay GPU y el servidor dedicado no tiene contexto OpenGL de verdad (sección 5). Ninguna afirmación sobre cómo pinta el driver.
- La malla del cubo, su telemetría y el forzador ejecutados de verdad: solo se pueden medir en el equipo del jugador, con el `client.log` de la v6.227.
- Los bancos se pasaron contra el `.tmod` reconstruido, no contra el binario de antes del reciclado (que es el que vio la primera sesión). Son el mismo código (sección 8), pero son dos archivos distintos.

## 5. Hallazgos de la primera sesión (código descompilado de tModLoader y FNA)

1. **El «dispositivo» del arnés es un fantasma.** `new GraphicsDevice(null, HiDef, pp)` sin ventana hace que FNA3D responda `Call FNA3D_PrepareWindowAttributes first!` y devuelva un dispositivo sin contexto: acepta texturas y lienzos sin error (todo es un no-op) pero ningún Effect compila. Esta es la causa real del límite de la casa «el Effect de FNA muere en servidor».
2. **El sandbox sí tiene OpenGL de verdad**: con una ventana SDL preparada (`0x608 | FNA3D_PrepareWindowAttributes()` y `DeviceWindowHandle`, la receta de `SDL2_FNAPlatform.CreateWindow`) FNA3D informa `OpenGL Renderer: llvmpipe (LLVM 19.1.7, 256 bits) · OpenGL Driver: 4.5 (Compatibility Profile) Mesa 25.0.7 · MojoShader Profile: glsl120`, también con `FNA_PLATFORM_BACKEND=NONE`. Pero `new BasicEffect` sigue lanzando NullReferenceException dentro de `Effect..ctor`; no se llegó al fondo. Los scripts de esos experimentos (`tools/prueba_efecto_fna.sh`, `tools/prueba_gl_sdl.py`, `tools/prueba_cliente_tml.sh`) se perdieron en el reciclado y **no están en el repositorio**.
3. **El cliente real no arranca en el sandbox**: `InstallVerifier.DetectPlatform` da por hecho Steam si no encuentra `Terraria.exe` o `Terraria_v1.4.5.8.exe` al lado, y la vía GOG exige el ejecutable original con md5 válido. Steam no está → FATAL «Please ensure Steam is logged in and running.». No se intentó saltarse la comprobación.
4. `SDL_INIT_VIDEO` es `0x20` (20 decimal inicializa TIMER|AUDIO): un error propio que hizo parecer que la SDL no tenía GL.

## 6. Dónde vive todo

- **GitHub** (lo único que sobrevive a un reciclado): rama `wip/v6.227` y `main` en el mismo commit, etiqueta `v6.227`, Release https://github.com/Leo0x01/Aethon-Mod-Terraria/releases/tag/v6.227 con `AethonMod_v6.227.tmod`.
- Repositorio local: `/home/z/my-project/Aethon-Mod-Terraria`.
- Fuera del repositorio (se pierden con el reciclado): SDK .NET 8.0.404 en `/tmp/sdk` y tModLoader 2026.09.3.1 en `/tmp/tml` (se recrean con `bash tools/restaura_entorno_v6227.sh`); el arnés de trabajo en `/home/z/my-project/arnes/AethonArnes` (lo recrea `tools/arnes_v6227.sh` en cada corrida) y sus informes en `/home/z/my-project/arnes/salida`; el mod se instala en `~/.local/share/Terraria/tModLoader/Mods`.
- El analizador HJSON de la paridad vive en `/home/z/my-project/.work/pylibs` (se pierde: `pip install --target /home/z/my-project/.work/pylibs hjson` lo devuelve).

## 7. Bitácora de la primera sesión (antes del reciclado)

1. Se restauró el entorno (SDK, tML) y se construyó la v6.227 con la telemetría, la sonda, el forzador y la localización.
2. Se endureció el código nuevo: telemetría con su propio try/catch, control de la sonda sin depender de `Main.spriteBatch`, F9 sin Mayús, `Donde(ex)` en los NO CONCLUYENTE.
3. Se recreó el arnés desde el repositorio y se pasó metronomo224 (57/57) y armas225 (9/9).
4. Se escribió el banco sonda227 (`tools/arnes_v6224/V6227.cs`): ROJO al principio (6 BIEN / 4 MAL) por el Effect.
5. Se investigó el cliente real (bloqueado por Steam/GOG), `InstallVerifier`, la creación de ventana de FNA y el dispositivo fantasma.
6. El banco sonda227 pasó a decir NO MEDIBLE (sin contar MAL) en las cuatro comprobaciones que exigen GPU.
7. La sesión terminó **sin subir nada a GitHub**: el token dejó de estar disponible al comprimirse el contexto.

## 8. El reciclado del sandbox y la recuperación (segunda sesión)

**Qué se perdió.** El repositorio local entero (con los cambios sin commitear de la v6.227 y seis herramientas: `publica_github.sh`, `paridad_localizacion_v6227.py`, `parche_sonda227_honesta.py` y los tres experimentos de FNA), todo `/tmp` y la carpeta `.work` de descompilaciones. **Qué sobrevivió:** el `.tmod` final de la v6.227 (39188541 B, md5 `d722776a4c61d582dc55479ccc158ddf`) y los tres documentos, que estaban en `/home/z/my-project/download/`.

**Cómo se recuperó el fuente.** De dentro del propio `.tmod`: `tools/extrae_tmod.py` saca la localización (HJSON) y la descripción byte a byte, y el DLL se descompiló tipo a tipo con ILSpy para rehacer los cinco archivos de código que la v6.227 había tocado (`ConfiguracionDeAethon`, `RegistroSistema`, `RenderizadorDelCuboTardio`, `SondaDelCuboTardio`, `MetronomoTardioProyectil`). El resto del mod venía de GitHub (etiqueta `v6.226`).

**Cómo se comprobó.** Primero comparando el C# descompilado de los dos DLL (idéntico en 837 tipos). Eso no bastaba: el descompilador escribe igual dos fuentes que producen IL distinto. La comparación en IL, método a método, encontró seis diferencias de forma de escribir el código que el ojo no veía en C#: el campo `Linea` de la sonda declarado en otra posición (cambia el orden de los inicializadores estáticos), el orden de `_hecha = true` y la llamada a `Correr`, la asignación de `ForzarVia2D` en un paso en vez de dos, el `Dispose` condicional (`?.`) del `finally` de la sonda, la configuración leída con `var cfg` y comparación en vez de `?.` y `??`, y la telemetría de la malla guardada después de su bandera. Se corrigieron las seis y la siguiente compilación dio 0 métodos con código distinto.

**Lo que queda distinto y por qué.** 21 bloques y 486 líneas de declaración difieren solo en el número de las clausuras del compilador (`<>c__DisplayClass81_0` frente a `<>c__DisplayClass161_0`) y en dos métodos (el constructor y el inicializador estático de `AethonSellado`) las mismas instrucciones salen en otro orden. La causa está en tModLoader: `ModCompile` enumera los `.cs` con `Directory.GetFiles` **sin ordenarlos** y se los da al compilador en el orden del sistema de archivos. La clase del jefe es parcial (`AethonSellado.cs` y `AethonSelladoMotorDivino.cs`); en el sandbox anterior el archivo `…MotorDivino.cs` se leía primero y en un clon nuevo se lee `AethonSellado.cs` primero. El resultado en juego es el mismo: las instrucciones son las mismas y los inicializadores que cambian de orden son constantes independientes.

**Qué binario se publica.** El compilado en este sandbox desde el fuente de la etiqueta (md5 `03b4b829c24f71b9bc495201fc537726`), porque es el que pasó aquí la auditoría, la paridad y los tres bancos. El md5 no coincide con el de antes del reciclado por el orden de archivos explicado arriba y porque el PDB guarda rutas y líneas; el código es el mismo. El binario antiguo no se publica.

**Qué cambió en las herramientas.** `tools/publica_github.sh` vuelve a existir y ahora publica de una sola orden (rama, avance rápido de `main`, etiqueta, Release, `.tmod` y md5 comprobado al bajar el archivo de nuevo), con el token solo en la variable de entorno del comando. La paridad de localización vive en `tools/paridad_localizacion_v6227.py` con un analizador HJSON real. El lanzador del arnés compila en una carpeta llamada `AethonArnes` (tModLoader nombra el `.tmod` por la carpeta) y cuenta el veredicto como BIEN + MAL = total. Los experimentos de FNA no se recrearon.
