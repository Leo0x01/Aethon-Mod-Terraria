# INFORME DE CONTINUACIÓN — «solo veo una bolita de luz, no veo nada del cubo 3D»

Estado al cierre de la v6.226 (2026-12-14). Lo continúa otra sesión de chat
trabajando dentro de este repositorio (github.com/Leo0x01/Aethon-Mod-Terraria).

---

## 1. EL CUENTO COMPLETO (qué se ha hecho ya y por qué)

El jugador reportó: «metronomo tardio no se ve 3d, solo veo una bolita».
Se arregló UN bug real y publicado en la v6.226, pero el jugador SIGUE
viendo la bolita → queda una segunda causa, aún sin cerrar.

### Primera carta (v6.225) — arreglado y verificado
La captura (248×160, núcleo claro de 16 px + halo ámbar, **cero píxeles de
las caras**) y el `client.log` limpio apuntaban a la **vía 2D de repuesto**
del cubo (`RenderizadorDelCuboTardio.DibujarPlano`/`DibujarCelda`).

- **Bug:** el paralaje usa UV absoluta `posiciónEnMundo/384` (en un mundo
  4200×1200 eso da UV ≈ 43). `DibujarCelda` convertía esa UV en un
  `sourceRectangle` en píxeles de textura: `x = 43×256 = 11328` sobre una
  textura de 256 px → rect fuera de rango → **la celda no se pintaba**.
  Las 24 celdas de las 6 caras morían igual y solo quedaban el disco del
  sol y el marco tenue: la bolita.
- **Cura (v6.226):** la UV se **pliega a 0..1** (`mod 1`) antes del rect
  (el mismo envoltorio `LinearWrap` de la malla), + clamps del rect a los
  bordes, + un `RegistroSistema.Aviso` (una línea por sesión) cuando el
  cubo viaja por la vía 2D.
- **Verificación por software** (el sandbox no tiene GPU):
  `scripts/prueba_plano2d_v6226.py` — con deriva 43 la cara pasa de 0.0 %
  (fórmula vieja) a 100 % (la cara completa 70×70). Bancos: `metronomo224`
  VERDE 57/57, `armas225` VERDE 9/9, build 0/0, md5 `00da0c5f…`.

### Segunda carta (este informe) — el bug RESTANTE
El jugador instaló la v6.226 (el log dice `Selected AethonMod 6.226`) y
**sigue viendo solo la bolita**. El `client.log` nuevo trae la evidencia
clave:

- **0 FALLO de la malla** → `DibujarMalla()` ejecuta sus
  `DrawUserPrimitives` SIN excepción en su **Intel UHD 630 con D3D11**.
- **0 aviso de vía 2D** → la vía 2D corregida NUNCA se usó: siempre se fue
  por la malla.
- La bolita visible son las órdenes que SÍ llegan a pantalla: **la esfera
  del sol y sus 3 halos (carteles aditivos)**. Las caras (espacio +
  estrellas + marco, `BlendState.NonPremultiplied`) no se ven.

## 2. LO QUE YA SE DESCARTÓ (no lo repitas)

- **Excepción de la malla:** cero FALLO en el log. La malla corre.
- **Vía 2D rota:** curada y además ni se usó (cero avisos).
- **Alfa de las caras:** `ColorDeVentana` devuelve colores opacos (A=255);
  el brillo (fase) solo cambia el tinte, no el alfa.
- **Clipping por near/far de la ventana ortográfica:** se analizó el álgebra
  de la cadena `perspectiva·pantalla·juego·ventana`: z'/w = 0.5 constante
  por diseño (M33=−0.5, M34=−1, M44=0); el espejo offline y el banco
  rasterizan el cubo entero con ESA MISMA matriz. El descarte teórico del
  clip no procede a priori.

## 3. HIPÓTESIS VIVAS (en orden de apuesta)

1. **`DrawUserPrimitives` no indexado + `BasicEffect` de FNA en D3D11/Intel**
   no pinta (o pinta degenerado) en ese driver, mientras que la esfera
   (`DrawUserIndexedPrimitives`) sí. Los halos también son no-indexados,
   pero son Additive y z=0 (carteles); si la diferencia fuera el driver,
   los halos tampoco se verían → la apuesta es que el problema es más
   sutil (estado del pipeline tras el lote de Terraria, o el sampler/UV>1
   con `LinearWrap` en ese driver).
2. **El estado del dispositivo entre el SpriteBatch de Terraria y la malla**
   (Scissor/Rasterizer/Sampler) deja algo sucio en Intel que NVIDIA/AMD
   tolera: la malla "corre" pero sus caras caen fuera o se descartan.
3. **Tamaño en pantalla:** la captura es un recorte 248×160 de una ventana
   chica; a escala completa el cubo (~130 px lógicos) puede ser pequeño +
   oscuro (juego de noche) y leerse como "bolita + halo". No explicaría por
   qué NO se ven paneles ámbar/verdes (cero píxeles verdes en la captura),
   pero puede agravar.

## 4. EL PLAN PARA LA PRÓXIMA SESIÓN (concrete, en orden)

**Paso A — TELEMETRÍA (lo primero, es barato y decide todo).**
En `DibujarMalla`, detrás de cada orden de pintado, contar y registrar UNA
vez por sesión (primer fotograma en que haya cubo en pantalla):
- nº de órdenes, `o.Esfera`, `o.Vertices`, textura y sus
  `Width×Height` reales, `BlendState` elegido, `gd.Viewport` (ancho/alto),
  y las 4 esquinas proyectadas a pantalla de la cara [0] (hacer
  `Vector4.Transform` con `Vista·Proyeccion` y dividir por w).
- Un `RegistroSistema.Aviso("CuboTardio/telemetria", …)` con TODO eso en
  una línea compacta. Pide al jugador ese client.log: la línea dirá si las
  caras caen dentro de la pantalla y con qué tamaño.

**Paso B — EL FORZADOR (la red de seguridad que el jugador YA puede usar).**
Añadir al mod un ajuste de `ModConfig` (o una tecla F8 del ya existente):
`CuboTardioForzarVia2D` (bool, por defecto `false`). Con él en `true`,
`Dibujar` salta directo a `DibujarPlano` (la vía 2D CORREGIDA y probada
por software en la v6.226: caras 100 % pintadas, el mismo paralaje
envuelto que la malla). Con eso el jugador ve el cubo HOY, y la malla 3D
queda como mejora a diagnosticar con la telemetría del paso A.
→ Si con la vía forzada el jugador VE el cubo: hipótesis 1/2 confirmadas
  (la malla es la culpable) y se cierra con el paso D.
→ Si con la vía forzada SIGUE sin verse: la causa es la escena/geometría
  compartida (Armar/Ordenar) y se busca allí (paso C).

**Paso C — si la telemetría muestra caras fuera de pantalla o degeneradas:**
revisar `Armar` (GeometriaDelCuboTardio.cs:402) con los números del log
(centro, viewport, zoom del jugador: `Main.GameViewMatrix`) y compararlos
con el espejo (`scripts/dotnet_espejo_v6189/Program.cs`), que rasteriza
BIEN el cubo con la misma matemática: cualquier diferencia de 1 píxel
cuenta. El error de la v6.224 era de este estilo (un M12/M22).

**Paso D — si la telemetría muestra caras dentro y grandes y aún no se ven:**
es el driver/estado del pipeline (hipótesis 1/2). Arreglos probados en ese
caso, de menor a mayor intrusión:
1. Pintar TODAS las órdenes por la vía indexada (construir índices 0..n-1
   para las caras y usar `DrawUserIndexedPrimitives` también en ellas: la
   esfera indexada SÍ se ve en su Intel).
2. Antes del bucle de órdenes, `gd.ScissorRectangle = gd.Viewport.Bounds`
   y restituir `BlendState`/`SamplerStates`/`RasterizerState` A PIRO tras
   cada `sb.End()` de Terraria (no confiar en que el lote de Terraria lo
   deja limpio).
3. Cambiar el `BasicEffect` por `AlphaBlendEffect`-casero o vertex shader
   propio con `SpriteEffect` de FNA (misma técnica que el SpriteBatch que
   SÍ pinta en su máquina).

## 5. QUÉ HAY QUE LEER/USAR DE ESTE REPO (mapa para la próxima sesión)

- `AethonMod/Content/Projectiles/Libreria/RenderizadorDelCuboTardio.cs` —
  las DOS vías: `DibujarMalla` (la 3D) y `DibujarPlano`/`DibujarCelda`
  (la 2D corregida en v6.226). Aquí van la telemetría y el forzador.
- `AethonMod/Content/Projectiles/Libreria/GeometriaDelCuboTardio.cs` —
  `Postura` (línea ~227), `Armar` (línea 402), `Ordenar` (línea 645),
  `ColorDeVentana` (~564), `UvDeVentana` (~517).
- `AethonMod/Content/Projectiles/Libreria/MetronomoTardioProyectil.cs` —
  el proyectil: fases (ai[0] 0/1/2/3), dónde llama `Dibujar`.
- `AethonMod/Content/Systems/RegistroSistema.cs` — `Fallo` (~66) y
  `Aviso` (~105): ambos escriben SIEMPRE al client.log (PublicLogger.Error).
- Espejo offline (rasteriza el cubo por CPU y SÍ lo ve): el proyecto C#
  en `scripts/dotnet_espejo_v6189/` (en el workspace del agente, no en el
  repo) y la prueba de software de la vía 2D:
  `scripts/prueba_plano2d_v6226.py` (reproduce el bug viejo: 0.0 %, y la
  cura: cara completa).
- Verificación obligada de cada cambio: `tools/build_v6189.sh` (build
  0/0), `tools/audita_texturas_v6209.py` (0 fallos), banco
  `scripts/arnes_v6210.sh metronomo224 metronomo224 240` (VERDE 57/57) y
  `armas225` (VERDE 9/9). El arnés vive en `tools/arnes_v6224/` del
  workspace del agente (V6224b.cs: comprobar que la versión esperada
  coincide con la que se publica).
- Publicación: commit a main + tag `vX.Y` + release con el `.tmod`
  (script modelo: `scripts/sube_y_publica_v6226.sh` del workspace). El
  `.tmod` también va a `download/` del workspace para el jugador.

## 6. EL RITUAL DE CADA SESIÓN (lo que ha funcionado)

1. Leer este informe + la carta del jugador + el `client.log` nuevo
   (buscar `FALLO`, `aviso`, `AethonMod 6.22X`, y la telemetría nueva
   `CuboTardio/telemetria` si ya existe).
2. Reproducir/verificar por software lo que se pueda (no hay GPU en el
   sandbox: NUNCA afirmar cómo pinta el driver).
3. Un cambio pequeño por build, con su verificación completa (build 0/0 +
   auditoría + banco VERDE), y publicarlo con tag+release.
4. Dejar el informe actualizado (o este mismo archivo, sección «7») con el
   estado nuevo para la sesión siguiente.

## 7. BITÁCORA DE ESTADOS

- **v6.224 (d7deae14… antes):** cubo 3D del Metrónomo rework visual
  (referencia: cubo de 70 px de cara, sol blanco-amarillo de 68 px).
- **v6.225 (d7deae14):** rework visual + borrado de las 10 armas de
  estela. PRIMERA carta del jugador: «solo una bolita».
- **v6.226 (61ee72ab):** cura de la vía 2D (paralaje UV plegada) + aviso
  de vía 2D. SEGUNDA carta: «sigo viendo solo la bolita» → la malla corre
  sin excepción en su Intel UHD y la vía 2D ni se usó: la causa restante
  vive en la MALLA (o en la escena compartida). Pendiente: pasos A–D.
