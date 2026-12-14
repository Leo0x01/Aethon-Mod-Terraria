# PROMPT PARA LA PRÓXIMA SESIÓN — cubo 3D del Metrónomo Tardío («solo una bolita»)

Cópialo TAL CUAL como primer mensaje de la nueva sesión.

---

Estoy haciendo un mod de Terraria (tModLoader) llamado **Aethon, el
Grimorio Eterno**, repo GitHub `Leo0x01/Aethon-Mod-Terraria`. Clona el repo
y lee PRIMERO el archivo **`INFORME-CONTINUACION-v6.226.md`** de la raíz:
contiene el diagnóstico completo, las hipótesis descartadas, el plan y el
mapa de archivos. No repitas lo que ya está hecho.

**El problema abierto:** el arma «Metrónomo Tardío» invoca un cubo 3D
(`RenderizadorDelCuboTardio`): el jugador con **Intel UHD 630 / D3D11**
ve **solo una bolita de luz** (la esfera solar y sus halos), nunca las 6
caras del cubo. En su `client.log` con la v6.226: **0 FALLO y 0 aviso** →
la malla 3D ejecuta sin excepción y la vía 2D corregida (v6.226) nunca se
usó. Ya descartado: paralaje de la vía 2D (curado en v6.226 y probado por
software), alfa de las caras, clipping near/far (álgebra verificada:
z'/w=0.5 constante; el espejo rasteriza el cubo entero con esa misma
matriz). No hay GPU en el sandbox: **no asumas nada del driver, verifícalo
por software o pídelo por telemetría al log**.

**Haz el plan A y B del informe, en orden:**

1. **Telemetría (Paso A):** en `DibujarMalla` registra UNA vez por sesión,
   con `RegistroSistema.Aviso("CuboTardio/telemetria", …)`: nº de órdenes,
   `Esfera`, vértices, tamaño real de cada textura, `gd.Viewport`, y las 4
   esquinas de la cara [0] proyectadas a pantalla (`Vector4.Transform` con
   `Vista·Proyeccion`, dividir por w). Esa línea del client.log decidirá
   la hipótesis.
2. **Forzador (Paso B):** añade `CuboTardioForzarVia2D` (ModConfig o tecla
   F8) que salte directo a `DibujarPlano` (la vía 2D ya corregida). El
   jugador podrá VER el cubo hoy, y si con la vía forzada lo ve, la culpa
   es de la malla; si no lo ve, la culpa es de la escena compartida
   (`Armar`/`Ordenar`).
3. Si la telemetría/forzador señalan a la malla, aplica el **Paso D** del
   informe (convertir las caras a indexadas como la esfera, restituir el
   estado del dispositivo a piro tras cada lote de Terraria, o cambiar el
   BasicEffect por la técnica del SpriteBatch). Si señalan a la escena,
   **Paso C**: compara `Armar` con el espejo de
   `scripts/dotnet_espejo_v6189/Program.cs` (el sandbox lo tiene en el
   workspace del agente) — cualquier diferencia de 1 píxel cuenta.

**Reglas de la casa (imprescindibles):** build SIEMPRE 0 errores 0
avisos (`tools/build_v6189.sh`), auditoría de texturas 0 fallos
(`tools/audita_texturas_v6209.py`), bancos `metronomo224` VERDE 57/57 y
`armas225` VERDE 9/9 (recuerda actualizar la versión esperada en
`V6224b.cs` si subes a v6.227+). Publica como siempre: commit a main +
tag `vX.Y` + release GitHub con el `.tmod`, md5 verificado descargándolo
del CDN, y el `.tmod` también en `download/`. Al final, actualiza la
bitácora del `INFORME-CONTINUACION-v6.226.md` (sección 7) con el estado
nuevo y dime exactamente qué pedirme para el próximo `client.log` (te
enviaré el log de la versión con telemetría para cerrar el diagnóstico).

Mis datos de contexto: el jugador corre tML 2026.10.3.1, Intel UHD 630
(D3D11, FNA3D 23.10.0), mundo 4200×1200, y el mod va por la v6.226
(md5 `00da0c5f…`, release 482332850). Trabaja en una rama y sube a main
solo con todo VERDE.
