# Dossier técnico: efectos visuales para un jefe de tModLoader 2026.09.3.1

**Proyecto:** AethonMod (build.txt: version = 6.209) · **Fecha:** 2026-12-06 · **Alcance:** investigación de técnica, solo lectura. No se ha modificado ningún archivo del mod salvo este documento.

---

## 0. Cómo se verificó y cómo leer este dossier

Todas las firmas se comprobaron contra la instalación que usa el proyecto: `/tmp/tml/tModLoader.dll` (2026.09.3.1), su documentación `/tmp/tml/tModLoader.xml`, `Libraries/FNA/1.0.0/FNA.dll` y `Libraries/ReLogic/1.0.0/ReLogic.dll`. Se usaron tres fuentes, y cada firma lleva una etiqueta:

| Etiqueta | Significado |
|---|---|
| **[XML]** | El miembro tiene entrada propia en `tModLoader.xml` (4981 entradas `<member>`). |
| **[META]** | Firma exacta leída de los metadatos del ensamblado (tabla `MethodDef`/`Field` de la DLL). Es la firma real, aunque el miembro no lleve documentación XML. |
| **[DEC]** | Comportamiento leído en el código descompilado de esa misma DLL (ilspycmd 9.1). Se cita archivo y línea. |
| **[MOD]** | Firma leída del código fuente del propio mod. |
| **[EJ]** | Leído en una página oficial abierta durante la investigación (sección 7). |

**Aviso sobre la regla «si un miembro no aparece en el XML, no lo cites».** El XML solo contiene los miembros que llevan comentario de documentación. Casi todo `Terraria.*` vanilla (`NPC.oldPos`, `Lighting.AddLight`, `Main.GameViewMatrix`, `Dust.NewDust`, `Utils.DrawLine`…) **no tiene entrada propia** en el XML: aparece solo como referencia `cref`. Esos miembros se citan igualmente porque su firma se extrajo de los metadatos de la propia `tModLoader.dll` instalada, y van marcados **[META]**. El Apéndice A indica, firma por firma, cuáles tienen XML y cuáles solo metadatos, para que quien aplique la regla al pie de la letra sepa cuáles descartar.

Cuando una firma no se pudo confirmar por ninguna de esas vías se dice expresamente en el sitio correspondiente.

### Qué NO existe en esta versión (resumen; detalle en la sección 4)

`Main.screenShake`, `Main.cameraShake`, `Main.zoom`, `Main.shaderTimeCount`/`Main.shaderFrame`, `ModParticle`, `ModCameraInfo`/`ModifyCameraInfo`, `Lighting.AddLight(Entity, Color)`, `Lighting.TECHNIQUE`, `TrailRenderer`/`PrimitiveRenderer`, el `effectCompiler` de tML, `NPC.glowMask`, `SoundEngine.StopActiveSound`, `SoundSlot`, `Main.AddCombatText`, `Dust.NewDustNoGravity`/`NewDustNoLight`, `ParticleOrchestrator.SpawnParticle`.

---

## 1. Resumen ejecutivo

1. **La sacudida de pantalla se hace con modificadores de cámara**, no con un campo: `Main.instance.CameraModifiers.Add(new PunchCameraModifier(...))` o un `ICameraModifier` propio. El mod ya tiene `Pantalla.Sacudir` (modelo de trauma) y `SacudidaTrauma : ICameraModifier`.
2. **El zoom no es `Main.zoom`**: es `Main.GameViewMatrix.Zoom` (Vector2) con objetivo en `Main.GameZoomTarget`. Para el paneo, el gancho correcto es `ModSystem.ModifyScreenPosition()`, que tML llama justo después de aplicar los modificadores de cámara (`Terraria/Main.cs` líneas 81808-81810).
3. **Los filtros de pantalla son caros y tienen un límite de 16 activos.** El mod ya decidió encadenar los suyos por un único gancho `EndCapture` (regla del códice «ley del filtro de cadena»); un filtro nuevo debe entrar por ahí, no abrir otro gancho ni otro render target.
4. **tML no dibuja estelas por sí solo** (literal en el XML de `NPCID.Sets.TrailingMode`). `TrailingMode`/`TrailCacheLength` solo hacen que tML *guarde* posiciones en `NPC.oldPos`/`oldRot`; el dibujo es tuyo en `PreDraw`.
5. **Los `_Glow` automáticos solo existen para proyectiles** (`ModProjectile.GlowTexture`), y tML los dibuja en el mismo lote `AlphaBlend`, no en aditivo. Para un `ModNPC` no hay nada automático: `NPC.glowMask` no existe en esta versión.
6. **`Lighting.AddLight` no tiene sobrecarga `(Entity, Color)`**; las que hay toman `Vector2` o coordenadas de baldosa `(i, j)`. La luz se reaplica cada fotograma, así que se llama desde la lógica de actualización, no desde el dibujo.
7. **`FxcReader` solo está registrado para la extensión `.fxc`**: `ModContent.Request<Effect>("Ruta/Nombre")` carga `Nombre.fxc`. En esta versión no hay compilador de efectos dentro de tML; el `.fx` se compila fuera (el mod ya lo hace con su propia cadena de herramientas).
8. **No hay `ModParticle`.** Para partículas propias: `ModDust`, el sistema de partículas propio del mod (`Content/Particles/ParticleManager`), o `ParticleOrchestrator` vanilla que solo sabe lanzar los 33 tipos de partícula vanilla.
9. **El sonido en loop se hace con `SoundStyle.IsLooped = true` más `SoundEngine.PlaySound(style, position, updateCallback)` devolviendo `SlotId`**; el callback usa `ProjectileAudioTracker` para cortar el sonido cuando el proyectil muere. `StopActiveSound` no existe: se usa `SoundEngine.TryGetActiveSound(slot, out ActiveSound)` y `ActiveSound.Stop()`.
10. **Para la telegrafía gruesa aditiva no hace falta `Utils.DrawLine`** (que dibuja un píxel de ancho salvo en su tercera sobrecarga): el mod ya tiene `LumenLib.Telegraph`, `OndaLib.Telegrafo` y `CoreoGuion` con fase «telegrafo» separada.

---

## 2. Índice de lo que el mod YA tiene y cómo se llama

Rutas relativas a `AethonMod/Content/`. Firmas abreviadas (los parámetros opcionales aparecen con su valor por defecto cuando se leyó completo).

### 2.1 Núcleo de dibujo (`VFX/VFXCore.cs`, 1577 líneas)

| Método / miembro | Firma leída | Para qué sirve |
|---|---|---|
| `VFXCore.Begin()` | `static void Begin()` | Abre el lote propio (coordinado con `LoteAbierto`). |
| `VFXCore.AbrirAdditive()` / `AbrirAlpha()` | `static void AbrirAdditive()`, `static void AbrirAlpha()` | Cierran el lote de tML y abren uno aditivo / alfa. |
| `VFXCore.Quad` | `static void Quad(Vector2 position, Color color, float scale)` · `Quad(Vector2 position, Color color, Vector2 scale, float rotation = 0f)` · `Quad(Vector2 position, Color color, Vector2 scale, Texture2D texture)` · `Quad(..., float rotation, Texture2D texture)` | Quads suaves en coordenadas de mundo, con `SoftGlow` por defecto. |
| `VFXCore.QuadSrc` | `static void QuadSrc(Vector2 position, Color color, Vector2 scale, float rotation, Texture2D texture, Rectangle source)` | Quad con textura y rectángulo de origen propios. |
| `VFXCore.Line` | `static void Line(Vector2 a, Vector2 b, Color color, float grosor)` | Línea gruesa (sirve de telegrafía). |
| `VFXCore.Ribbon` / `RibbonTinted` | `static void Ribbon(Vector2[] spine, float[] widths, Color color, Texture2D texture, float uvFlow = 0f, float edgeInset = 0f, …)` · `RibbonTinted(Vector2[] spine, float[] widths, Color[] tints, Texture2D texture, float uvFlow = 0f, …)` | Cintas (estelas) por espina + anchos. |
| `VFXCore.Capsule` / `RingQuad` | `static void Capsule(Vector2 mid, float len, float width, float rot, Color tint)` · `static void RingQuad(Vector2 pos, float visibleRadius, float rot, Color tint)` | Cápsulas y anillos. |
| `VFXCore.FlushAdditive` / `FlushAlpha` | `static void FlushAdditive(Texture2D texture = null, bool endActiveBatch = true)` · `FlushAlpha(...)` | Vuelcan el lote propio. |
| `VFXCore.ReabrirLoteVanilla()` / `RestaurarLoteVanilla()` / `CerrarLoteSiAbierto()` | `static void ReabrirLoteVanilla()`, `static void RestaurarLoteVanilla()`, `static bool CerrarLoteSiAbierto()` | Contrato obligatorio: todo `PreDraw`/`PostDraw` debe devolver el lote de tML abierto. |
| `VFXCore.Hash01` / `Breathe` / `Sway` | `static float Hash01(int seed, int a, int b)`, `static float Breathe(float time, float speed = 2.2f, float phase = 0f, float amplitude = 0.06f)`, `static float Sway(float time, float speed = 0.9f, float phase = 0f)` | Aleatorio determinista y «respiración» sin `Main.rand` en el dibujo. |
| `VFXCore.Tint` / `TintAlfa` | `static Color Tint(Color c, float f)`, `static Color TintAlfa(Color c, float f)` | Color premultiplicado (`Color * f`). |
| `VFXCore.Presupuesto` / `QuadsDelFrame` / `CalidadPermitida` | `static bool Presupuesto(int quadsQueQuieroEmitir)`, `static int QuadsDelFrame`, `static bool CalidadPermitida(CalidadFX f)` | Presupuesto de 24 000 quads por fotograma y calidad. |
| Texturas | `SoftGlow`, `GlowOrb`, `Ring`, `Destello4Puntas`, `NovaBurst`, `DestelloFinal`, `Arcoiris`, `Carne`, `Colmillo`, `Ventosa`, `OjoRasgado`, `Pixel` | Atlas procedural en memoria. |

### 2.2 Bibliotecas por tema

| Archivo (líneas) | Clase / métodos públicos | Cubre |
|---|---|---|
| `VFX/PantallaLib.cs` (871) | `static Pantalla`: `Sacudir(float intensidad, float duracionSeg = 0.35f, string id = null)`, `Flash(Color color, float duracionSeg = 0.25f, float intensidad = 0.6f, Vector2? centroMundo = null)`, `Vineta(float intensidad, float duracionSeg = 2f)`, `OndaExpansiva(Vector2 centroMundo, float radioMaxPx, float duracionSeg = 0.4f, Color? color = null, float grosor = 40f)`, `PresetImpacto(Vector2 centroMundo, float escala = 1f, Color? color = null)`, `Reset()`; `class SacudidaTrauma : ICameraModifier`; `class PantallaSistema : ModSystem` (`PostDrawInterface`) | Sacudida de trauma, flash de pantalla, viñeta, onda expansiva. |
| `VFX/OndaLib.cs` (374), `VFX/OndaSystem.cs` (314) | `OndaLib.Telegrafo(SpriteBatch batch, Vector2 origen, Vector2 fin, float progress, Color color, float anchoCore = 3f)`, `Shock(...)`, `Pulse(...)`, `Kick(float strengthPx, int durationTicks = 12, float directionAngle = -1f)`, `Flash(Color color, float strength = 0.18f, int durationTicks = 8, Vector2? centroMundo = null)`; `OndaSystem : ModSystem` (`ModifyScreenPosition`, `PostDrawInterface`, `PreUpdateEntities`) | Telegrafo de línea, ondas de choque, golpe de cámara. |
| `VFX/PulsoLib.cs` (196) | `PulsoLib.GolpearCamara(Vector2 dirección, float fuerzaPx, int ticks)`, `Trauma(float cantidad)`, `EmpujarPantalla(Color tinte, float fuerza, int ticks)` | Golpes de cámara y empuje de pantalla con tinte. |
| `VFX/EstelaLib.cs` (469) | `EstelaLib.Track(int ownerId, int capacity = 24)` → `EstelaTrack` (`Push(Vector2 pos)`, `Points()`, `Rotten`), `Ribbon(SpriteBatch batch, Vector2[] pts, float width, EstelaProfile profile, Color color, float intensity, int seed, float …)`, `Smooth(Vector2[] pts, int iterations = 2)`, `Resample(Vector2[] pts, float step = 14f)`, `Sanitize`, `PurgeTracks()`, `ClearTracks()` | Estelas por dueño con suavizado y remuestreo. |
| `VFX/RayoStrip.cs` (718), `VFX/RayoLib.cs` (969) | `RayoStrip.AbrirLote()`, `CerrarLote()`, `Filamento(Vector2[] pts, float width, Color halo, Color nucleo, float alpha = 1f, StormTaper taper = StormTaper.Center, int …)`, `FajaTexturadaEnLote(Vector2[] pts, float[] semiancho, Color color, Texture2D tex, float periodo, float flujo, float tiempo, …)`, `TrianguloColoresEnLote(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)`, `VolcarTriangulos()`, `int Profundidad`; `RayoLib.Generar(RayoParams p, List<RayoBolt> bolts, uint semilla, Vector2 blanco, Vector2? direccion = null)`; `RayoSistema.Lanzar(RayoParams p, uint semilla, Vector2 blanco, Vector2? direccion, Color color, Color nucleo, float ancho, int vidaTicks, …)` → `bool` | Rayos proceduralmente generados y cintas por vértices (`VertexPositionColor` + `BasicEffect` según el códice). |
| `VFX/LumenLib.cs` (462) | `Bloom(SpriteBatch batch, Vector2 pos, float size, Color color, float intensity, int layers = 3)`, `BloomPulse(...)`, `Flare(...)`, `Ray(...)`, `Lance(...)`, `LanceTrail(...)`, `Telegraph(SpriteBatch batch, Vector2 origin, Vector2 dir, float length, Color color, float progress)`, `Aurora(...)`, `LightAlong(Vector2 a, Vector2 b, Color color, float strength = 1f, float everyPx = 80f)` | Blooms, destellos y **telegrafo de haz**. |
| `VFX/SigiloLib.cs` (785) | `Runa(Vector2 pos, float rot, Vector2[][] alfabeto, int indice, float escala, float time, float fase, Color cuerpo, Color punta, …)`, `AnilloRunico(...)`, `SistemaAnillos(Vector2 center, float R, float time, int seed, int tier, float rg, float lifeT, float alpha = 1f)`, `SelloSolar(Vector2 center, float radius, float time, int seed, Color? body = null, Color? tip = null, float alpha = 1f, flo…)` (firma cortada en el índice), `ArcoGloria(Vector2 anchor, float scale, float time, float alpha = 1f)`, `PolvoRunico(...)`, tablas `RunasSolares`/`RunasCorona` | Glifos vectoriales, sellos y anillos. |
| `VFX/OrbitaLib.cs` (1039) | `AnilloEnergia(...)`, `EcosAnillo(...)`, `Fotones(Vector2 center, float rr, float time, int count = FotonesCount, Color? vivo = null, Color? caliente = null)`, `CoronaArcos(...)`, `CirculoRunico(...)`, `SigiloErosionado(...)`, `CoronaConjuro(...)`, `AbrirAdditive()`, `AbrirAlpha()`, `CerrarBatch()` | Anillos de energía, runas orbitando. |
| `VFX/AuraLib.cs` (3568) + `VFX/AuraPerfil.cs` (817) | `public static partial class AuraLib` (9 patrones `PatronAura`: Perlin, Poligono, Anillos, Bruma, Divino1-4, HaloArcoiris; métodos `Actualizar`, `DibujarNPC`, `DibujarJugador`, `DibujarJugadorAditivo` según el códice: parámetros exactos en `AuraLib.cs` línea 189); `AuraPerfil` fluido con `ConTraserra`-style: `ConTrasera(Color centro, Color medio, Color borde)`, `ConFrontal(...)`, `ConDistorsion(float)`, `ConBlur(float)`, `ConGlow(float)`, `ConParticulas(ParticulasAura)`, presets `OleadaGrimorio(int oleada)`, `FormaAscendida()`, `FormaAscendidaDos()`, `FormaAscendidaTres()`, `FormaAscendidaCuatro()`, `FormaAscendidaOcho()`, `HaloArcoiris()`, `BrasaDelEclipse()`, `HambreDelGrimorio(int intensidad)` | Auras de personaje con perfil fluido. |
| `VFX/RuneSunRenderer.cs` (1267) | `Draw(Projectile p, int tier, float lifeT, float rg, int seed)`, `EmitRingSystem(Vector2 center, float R, float time, int seed, int tier, float rg, float lifeT, float alpha = 1f)`, `DrawSunBody(Vector2 drawPos, float R, float rotation, float time, Color mainColor, Color darkerColor, Color accentColor, Co…)` (cortada), `RunesOfRing(int k)`; `const int MaxTier = 20` | Soles rúnicos por niveles 1..20. |
| `VFX/CalorLib.cs` (1089) | `Haz(Vector2 desde, Vector2 hasta, float anchoBoca, float anchoPunta, float intensidad)`, `Punto(Vector2 pos, float radioPx, float intensidad)`, `Estallido(Vector2 pos, float fuerzaPx, float radioPx)`, `Activo`, `Fuentes`, `Diagnostico()` | Distorsión por calor con shader propio (filtro de cadena «AethonCalor», `EffectPriority.VeryHigh`, campo a cuarto de resolución). |
| `VFX/HazConcentradoLib.cs` (164) | `SolRunico4Puntas(Vector2 pos, float size, float arde, float doradoExtra = 0f, float corazon = 1f, Color? colorCorazon = null)`, `SolesRunicosCarga(Vector2 centro, float progreso, float tiempo, float radioLejos = 150f, float radioVar = 90f, float corazon = 1f, Color? colorCorazon = null)`, `SolesRunicosEstallido(Vector2 centro, float angulo, float edad01, float tiempo, float corazon = 1f, Color? colorCorazon = null)` | Carga y estallido del haz concentrado. |
| `VFX/HazLib.cs` (444), `VFX/HazProyectadoLib.cs` | `HazLib.Abrir()`, `Cerrar()`, `PrepararCono(Vector2 boca, Vector2 objetivo, float semianchoBoca, float semianchoFin, float comba, int nodos)`, `Dibujar(LeyNodo tinte, LeyVertice vertice, float[] filas = null)`, `Conducto(Vector2[] pts, float[] semiancho, Color color, float intensidad)` | Haces proyectados en abanico. |
| `VFX/SombrasLib.cs` (1346) | `SombrasLib.Columna(Vector2 raiz, Vector2 cabeza, float tiempo, int semilla, int puntos = 18, float amplitud = 0.22f)`; según el códice también `Masa`, `Ojo`, `Devorador`, `BrumaColumna`, `Garra` | Tentáculos y columnas de sombra. |
| `VFX/SierpesLib.cs` (1352) | `BoaEclipse(Vector2[] segs, int n, int vueltas, Vector2 centroPresa, float radioPresa, float time, int seed, float alpha)`, `ViboraGenesiaca(...)`, `AnguilaSolar(...)`, `CienpiesRunico(...)`, `FlageloEstelar(...)`, `OuroborosAstral(...)`, `CaravanaEspectral(...)`, `FarolGuardian(...)`, `CintaAurora(...)`, `ManadaAstral(...)`, `CriaEstelar(...)` | Serpientes/tentáculos con 11 patrones de locomoción. |
| `VFX/EspectroLib.cs` (206) | `Memoria.Crear()`, `Memoria.Registrar(ref Memoria m, Vector2 posicion, float angulo)`, `Memoria.Pasado(in Memoria m, int ticks)`, `Memoria.ColaHistoria(ref Memoria m, int cada, int numero, Color tinte, Vector2 tamano, float alfaVivo, float estirarX = 1f)` | Historial de posiciones y ecos («cola de historia»). |
| `VFX/MoldeLib.cs` (665) | `Molde.CrearOjoAlado(float escalaBase = 1f, Color? colorCuerpo = null, Color? colorAlas = null, Color? colorPuntas = null, Color? colorPupila = …)`, `Molde.Proyectar(Vector2 centro, float rotacionCuerpo, float banking, float escala, float tiempo, Color tinteMult, float alfaGlobal)`, `ProyectarFantasma(...)` | Ojo alado por piezas, con **pase de fantasma** (afterimages). |
| `VFX/StormLib.cs` (1421) | `ZigPath`, `Refine`, `FractalPath`, `Chaikin(Vector2[] pts, int pasadas = 1)`, `Fbm1D(float x, int semilla, int octavas = 3)`, `FlickTick(float time, float hz = 15f)`, `IsLit`, `DeathGrow` | Caminos fractales para relámpagos. |
| `VFX/AlasAuroraLib.cs` (2229), `VFX/TelaLib.cs` (401) | `AlasAuroraLib` (alas), `TelaLib` → `Cinta.Adquirir(int dueñoId, int capacidad = 24)`, `Cinta.De(int dueñoId)`, `Empujar(Vector2 posMundo)`, `Soltar(int dueñoId)`; `CintaSpec.Dibujar(SpriteBatch batch, in CintaSpec spec)` | Alas y cintas de tela por dueño. |
| `VFX/PixelFxCore.cs` (2219), `VFX/PixelFxTresCasas.cs` (850) | `static class PixelFx` (L2196) y efectos `IPxFx` internos (`PxEmisorHaz`, `PxCorazonCorona`, `PxNovaActo`, `PxGargantaVortice`, `PxHojaEstela`, `PxCharcoZona`, `PxLuceroCaza`…); `sealed class Rng` determinista | Efectos de píxel (hex-sigilos, sombras, llamas, novas). |
| `VFX/AudioLib.cs` (270) | `AudioLib.Sonar(Familia familia, string momento, Vector2 pos, float volumen = 1f, float pitch = 0f)`; `enum Familia { Solar, Vacia, Electrica, Runico, Cosmica, Desgarro }`; `Reiniciar()`, `SilenciarZona()` | Sonido por capas con anti-spam. |
| `VFX/TiemposLib.cs` (93) | `TiemposLib.Congelar(int ticks)`, `Congelado`, `CongeladoRestante` | Hit-stop (solo un jugador). |
| `VFX/EstallidoLuzLib.cs` (161) | `Dibujar(SpriteBatch sb, Vector2 centro, float edad, float escala, int semilla)` | Estallido de luz (escala 1 = mascota). |
| `VFX/ImpactoLib.cs` (148) | `Golpe(Vector2 pos, float intensidad, Color? color = null, bool suave = false, bool destello = true)`, `GolpeDeCine(Vector2 pos, float intensidad, int ticksCongelar = 6, Color? color = null, bool suave = false, bool destello = true)` | Impactos con flash y hit-stop. |
| `VFX/MediaResLib.cs` (616) | `MediaResLib.Empezar(bool pixelado = false)`, `Terminar()`, `Quad(Vector2 posicionMundo, Color color, Vector2 escala, Texture2D tex = null)`, `Disponible` | Cámara lenta con paso a cuarto de resolución. |
| `VFX/CompasLib.cs` (544) | `Compas.Nuevo(float ciclo)`, `Compas.Con(params Movimiento[] movimientos)`, `Compas.En(float reloj)` → `Instante` (`Fase01`, `PrimerTick`, `UltimoTick`, `En(string nombre)`), `Movimiento.Nuevo(string nombre, float inicio, float duracion)` | Línea de tiempo de un ataque (telegrafo / activo / recuperación). |
| `VFX/CodigosLib.cs` (653) | `SolVivo`, `OjoAbismo`, `DanzaOrbes`, `SierpeEstelar` | Cuerpos celestes y orbes. |
| `VFX/GravLens.cs` (276), `Effects/BlackHoleLensSystem.cs` | `GravLens.Registrar`, `BlackHoleLensSystem.ComponerLenteBajoFiltros` (punto único de composición de filtros) | Lente gravitacional y **encadenado de filtros**. |
| `Coreografia/CoreoGuion.cs` | `GuionAtaque` {`ClaveNombre`, `Peso`, `ColorTelegrafo`, `ColorActivo`, `SonidoInicio`, `SonidoGolpe`, `SacudidaGolpe`, `Compas`, `IA`, `Visual`, `AlEntrar`, `AlSalir`, `Anunciar`, `SilencioDramatico`}; `CoreoGuion.Triseccion(string claveNombre, float telegrafoT, float activoT, float recuperacionT, Action<NPC, Player, Instante> ia, Action<NPC, …)` (cortada), `Tick(NPC npc, Player presa, GuionAtaque guion, float reloj)`, `Entrar(...)`, `Salir(...)`, `Termino(GuionAtaque guion, float reloj)` | Guion de ataque en tres fases. |
| `Coreografia/CamaraCine.cs` | `CamaraCine.Enfocar(Vector2 posMundo, float segundos)`, `Cancelar()`; `ModifyScreenPosition()` | Paneo de cámara hacia un punto y vuelta. |
| `Coreografia/CineDeBruma.cs` | `class CineDeBruma : ModSystem`; `const int DURACION = 300`, `T_EMERGE = 130`, `T_MIRADA = 200`, `T_VUELTA = 246`; `Envolvente(float t)`, `DiosNaciendo()`; `ModifyScreenPosition()` | Cinemática de aparición (plantilla interna). |
| `Coreografia/LuzEscenica.cs` | `LuzEscenica.Foco(int canal, Vector2 posMundo, Color color, float fuerza)`, `Golpe(int canal, Color color, float pico = 2.2f)`, `Latido(int canal, Color color, float hz = 4f)`, `Apagar()`, `Aplicar()` | Luces por canal aplicadas en `PostUpdateEverything`. |
| `Effects/PostProcessStack.cs` | `PostProcessStack.Activo`, `ModoInterior(bool dentro)`, `Aplicar(GraphicsDevice gd, RenderTarget2D fuente, RenderTarget2D destino)` → `RenderTarget2D` | Pila de postproceso. |
| `Effects/CieloInteriorEterno.cs` | `class CieloInteriorEterno : CustomSky` (`Activate`, `Deactivate`, `Reset`, `IsActive`, `Update`, `Draw`), `CieloInteriorSistema : ModSystem` | Cielo interior de tres capas. |
| `Particles/` | `ParticleManager`, `ParticlePresets` (Explosion, RingPulse), `ParticleBuffer`, `ParticleData`, `CameraBounds`, `ShapeDescriptor` | Sistema de partículas propio con búfer. |
| `Dusts/` | `PolvoEstrellaVacio`, `PolvoExpulsionJuicio`, `PolvoVacioInvertido` | `ModDust` del mod. |

### 2.3 Uso actual de las API de tML en el mod (para no repetir)

- Estelas: `Projectiles/Sombras/GrietaDeTintaProjectile.cs:402` (`Projectile.oldPos`), `Projectiles/Grimorio/TrioGuiado.cs:252`, `Projectiles/V20/QuantumSplitProjectile.cs:28-29` (`ProjectileID.Sets.TrailCacheLength[Type] = 10; TrailingMode[Type] = 0`, con desplazamiento manual de la caché en las líneas 60-62 tras un comentario que documenta el arreglo de una estela que no funcionaba), `Projectiles/Definitivas/RayoConcentradoDosProjectile.cs:153` (`TrailingMode[Type] = 2`).
- Glow: solo `Projectiles/ArmasSForja.cs` usa la convención `_Glow`.
- Luz: `NPCs/AethonBossFusionado.cs:241` (`Lighting.AddLight(NPC.Center, new Vector3(0.55f, 0.40f, 0.70f))`), `NPCs/GrimorioDormido.cs:260`.
- Sonido: `NPCs/AethonSellado.cs` usa `SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(...), NPC.Center)` en sus ataques (líneas 477-842); el patrón de loop está en `RayoConcentradoDosProjectile.SonidoEnLoop`.
- No hay ningún uso de `Filters.Scene[...]`, `CameraModifiers.Add`, `SetCameraLerp`, `ModifyLightingBrightness` ni `TrailingMode` en el **NPC** del jefe.

---

## 3. Técnicas, una por una

Cada apartado sigue el mismo orden: qué es · cuándo conviene · firmas verificadas · fragmento mínimo · coste · peligros.

### 3.1 Estelas y sombras persistentes (afterimages)

**Qué es.** tML puede recordar las últimas posiciones (y rotaciones) de un NPC o proyectil en arrays `oldPos`/`oldRot`. Tú las dibujas como ecos semitransparentes en `PreDraw`; nada se dibuja solo: la documentación XML de `NPCID.Sets.TrailingMode` dice literalmente «Vanilla will not automatically draw trails for you».

**Cuándo conviene.** Jefes rápidos que cambian de dirección (el eco cuenta el arco del movimiento), teletransportes (el eco deja ver de dónde vino), fases de «carga» (ecos que se aprietan alrededor del cuerpo).

**Firmas verificadas.**

- `public static int[] NPCID.Sets.TrailingMode` · `public static int[] NPCID.Sets.TrailCacheLength` **[XML][META]**
- `public static int[] ProjectileID.Sets.TrailingMode` · `public static int[] ProjectileID.Sets.TrailCacheLength` **[XML][META]** («Each projectile type defaults to 10»)
- `public Vector2[] NPC.oldPos` · `public float[] NPC.oldRot` **[META][DEC: `Terraria/NPC.cs` líneas 672 y 674, `new Vector2[10]`, redimensionados en `SetDefaults` a `TrailCacheLength[Type]`]**
- `public virtual bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)` · `public virtual void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)` de `ModNPC` **[META][DEC: `Terraria.ModLoader/ModNPC.cs` líneas 793 y 805]**
- `public virtual void SetStaticDefaults()` (heredado de `ModType`; `ModNPC` no lo redeclara) **[META]**

Modos de `NPCID.Sets.TrailingMode` según su XML: `-1` por defecto; `0` guarda la posición cada tres fotogramas (usa `NPC.localAI[3]`, no tocar); `1`, `5`, `6` cada fotograma; `2` posición + rotación cada fotograma sólo si `ai[0]` es 4/5/6; `3`, `7` posición + rotación cada fotograma; `4` posición cada fotograma **y además emite luz** (en `UpdateNPC_UpdateTrails` se ve `Lighting.AddLight((int)position.X / 16, (int)position.Y / 16, 0.3f, 0f, 0.2f)` dentro del bucle de desplazamiento **[DEC: `Terraria/NPC.cs` línea 108382]**).

**Fragmento mínimo** (eco aditivo de la silueta, color por edad, con las bibliotecas del mod):

```csharp
// SetStaticDefaults: pedir a tML que recuerde posición y rotación de cada fotograma
public override void SetStaticDefaults() {
    NPCID.Sets.TrailingMode[Type] = 3;        // 3 = posición + rotación cada fotograma
    NPCID.Sets.TrailCacheLength[Type] = 10;   // tamaño de NPC.oldPos / NPC.oldRot
}

// PreDraw: ecos aditivos de la silueta, del más viejo al más nuevo
public override bool PreDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor) {
    Texture2D tex = ModContent.Request<Texture2D>(Texture, AssetRequestMode.ImmediateLoad).Value;
    VFXCore.AbrirAdditive();                  // cierra el lote de tML y abre uno aditivo
    for (int i = NPC.oldPos.Length - 1; i >= 1; i--) {
        float edad = (float)i / NPC.oldPos.Length;                   // 1 = eco más antiguo
        Vector2 pos = NPC.oldPos[i] + NPC.Size * 0.5f;               // centro del eco (coordenadas de mundo)
        VFXCore.QuadSrc(pos, VFXCore.Tint(Color.Cyan, 0.35f * (1f - edad)), new Vector2(NPC.scale),
                        NPC.oldRot[i], tex, NPC.frame);             // se apaga con la edad
    }
    VFXCore.FlushAdditive();                  // vuelca el lote aditivo
    VFXCore.ReabrirLoteVanilla();             // OBLIGATORIO: devolver el lote de tML abierto
    return true;                              // true = que tML dibuje el cuerpo normal
}
```

**Coste.** Un quad por eco: con 10 ecos son 10 quads del presupuesto de 24 000. Con la textura del cuerpo en lugar de `SoftGlow` el coste es el mismo; el relleno de pantalla manda (un jefe grande que llena media pantalla deja 10 semi-pantallas de overdraw).

**Peligros.**
- Dentro de `PreDraw` el `SpriteBatch` de tML **está abierto** con `spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, DefaultSamplerState, DepthStencilState.None, Rasterizer, null, Transform)` **[DEC: `Terraria/Main.cs` línea 23437]**. No puedes llamar `Begin` sin cerrar antes, y al salir tiene que quedar abierto: usa `VFXCore.AbrirAdditive()` + `ReabrirLoteVanilla()`/`RestaurarLoteVanilla()`.
- `NPC.oldPos[i]` es la esquina superior izquierda (igual que `NPC.position`), no el centro: suma `NPC.Size * 0.5f`.
- El modo `0` usa `NPC.localAI[3]`: si tu IA ya usa ese hueco, la estela y la IA se pisan.
- En el servidor no se dibuja, pero `TrailingMode` sí se evalúa: no pongas nada visual en la lógica.
- El array nace lleno de ceros: en los primeros fotogramas los ecos «viejos» están en `(0,0)` del mundo; salta los `Vector2.Zero` o empieza a dibujar cuando el NPC lleva `TrailCacheLength` fotogramas vivo.
- No uses `Main.rand` para el tinte de cada eco: usa `VFXCore.Hash01(seed, i, 0)` (regla del códice).

### 3.2 Trails de proyectil con shaders (vertex strips + effect)

**Qué es.** Una cinta triangulada que sigue las posiciones guardadas del proyectil y se rellena con un `Effect` (HLSL compilado a `.fxc`). Es la técnica para estelas con flujo de textura, bordes desvanecidos o distorsión, donde los quads de `VFXCore` se quedan cortos.

**Cuándo conviene.** Proyectiles de runa o plasma que cruzan media pantalla; cuchillas con estela de energía; cuando la estela necesita un shader (flujo UV, ruido, aberración) y no basta con un degradado.

**Firmas verificadas.**

- *No existen* `TrailRenderer` ni `PrimitiveRenderer` en tML 2026.09.3.1 **[META: cero tipos con esos nombres]**. Tampoco hay un ejemplo oficial de proyectil con estela en la carpeta `ExampleMod/Content/Projectiles` **[EJ: listado de archivos abierto]**.
- `Terraria.Graphics.VertexStrip` **[META]**: `public void PrepareStrip(Vector2[] positions, float[] rotations, VertexStrip.StripColorFunction colorFunction, VertexStrip.StripHalfWidthFunction widthFunction, Vector2 offsetForAllPositions = default, int? expectedVertexPairsAmount = null, bool includeBacksides = false)`; `public void PrepareStripWithProceduralPadding(Vector2[] positions, float[] rotations, VertexStrip.StripColorFunction colorFunction, VertexStrip.StripHalfWidthFunction widthFunction, Vector2 offsetForAllPositions = default, bool includeBacksides = false, bool tryStoppingOddBug = true)`; `public void DrawTrail()`. Existen los delegados `StripColorFunction`, `StripHalfWidthFunction` y `struct CustomVertexInfo : IVertexType`; **[DEC: `Terraria.Graphics/VertexStrip.cs` líneas 10 y 12]** `public delegate Color StripColorFunction(float progressOnStrip);` y `public delegate float StripHalfWidthFunction(float progressOnStrip);`: un solo `float`, el progreso a lo largo de la cinta.
- Vértices FNA **[META FNA]**: `public VertexPositionColorTexture(Vector3 position, Color color, Vector2 textureCoordinate)`, `public VertexPositionColor(Vector3 position, Color color)`; `public DynamicVertexBuffer(GraphicsDevice graphicsDevice, VertexDeclaration vertexDeclaration, int vertexCount, BufferUsage bufferUsage)` y `(GraphicsDevice graphicsDevice, Type type, int vertexCount, BufferUsage bufferUsage)` (igual para `VertexBuffer`).
- Effect **[META FNA]**: `Effect.CurrentTechnique`, `Effect.Parameters`, `Effect.Techniques`, `EffectPass.Apply()`, `BasicEffect.World/View/Projection/Alpha/Texture/TextureEnabled/VertexColorEnabled/CurrentTechnique`.
- Carga **[META][DEC]**: `public static Asset<T> ModContent.Request<T>(string name, AssetRequestMode mode = AssetRequestMode.AsyncLoad)`, `public static bool ModContent.RequestIfExists<T>(string name, out Asset<T> asset, AssetRequestMode mode = AssetRequestMode.AsyncLoad)`; `enum AssetRequestMode { DoNotLoad = 0, ImmediateLoad = 1, AsyncLoad = 2 }` (ReLogic.Content); `Asset<T>.Value`, `Asset<T>.IsLoaded`.

**Cómo se carga un `.fx`.** `AssetInitializer.cs` línea 40 registra el lector **solo** para `.fxc`: `assetReaderCollection.RegisterReader(new FxcReader(graphicsDevice), new string[] { ".fxc" })` **[DEC]**. Por tanto `ModContent.Request<Effect>("AethonMod/Effects/Shaders/HazConcentradoShader")` carga `HazConcentradoShader.fxc`. El `.fxc` tiene que estar ya compilado y empaquetado (el `build.txt` del mod ignora `*.fx`; el comentario de `AethonMod.csproj` lo dice: «los .fx NO se compilan automáticamente: se empaquetan los .fxc precompilados»).

**El «effectCompiler de tML» no existe en esta versión.** En toda la DLL no hay rastro de `fx_2_0`, `CompileShader`, `EffectCompiler` ni del compilador de efectos **[META/DEC: búsqueda en los 1912 archivos descompilados, 0 resultados]**; `/tmp/tml/tMLMod.targets` solo declara `<AdditionalFiles Include="**/*.fx" />` (línea 41, para el analizador del IDE) y su único target es `BuildMod` → `dotnet tModLoader.dll -build …`. **Alternativa real:** compilar fuera, como ya hace el mod en `tools/compila_postprocess_v6195.sh` (`vkd3d-compiler -b d3dbc -p ps_3_0 -e <entrada> archivo.fx -o ps.bin` → `python3 tools/fx20_build.py --fx … --vs … --ps … --out …fxc` → `python3 tools/fx20_validate.py …fxc`). Con `fxc.exe /T fx_2_0` del SDK de Windows no se ha ejecutado ni comprobado aquí, así que no se cita como vía comprobada.

**Fragmento mínimo** (estela del proyectil con la cinta del mod; para el pipeline de vértices, usar `RayoStrip` que ya lo encapsula):

```csharp
// PostDraw del proyectil de runa: cinta aditiva que sigue a Projectile.oldPos
Vector2[] espina = new Vector2[Projectile.oldPos.Length];
float[] anchos = new float[espina.Length];
for (int i = 0; i < espina.Length; i++) {
    espina[i] = Projectile.oldPos[i] + Projectile.Size * 0.5f;      // centro en cada hueco
    anchos[i] = 18f * (1f - (float)i / espina.Length);               // más fina hacia atrás
}
VFXCore.AbrirAdditive();
VFXCore.Ribbon(espina, anchos, Color.Cyan * 0.8f, VFXCore.SoftGlow, Main.GlobalTimeWrappedHourly * 0.6f);
VFXCore.FlushAdditive();
VFXCore.ReabrirLoteVanilla();
```

Y para el pase de vértices propio, los pasos son: `spriteBatch.End()` → `Effect.CurrentTechnique.Passes[0].Apply()` → `DynamicVertexBuffer.SetData(vertices)` → `GraphicsDevice.SetVertexBuffer(buf)` → `DrawPrimitives(...)`. De esa lista, `SetData`, `SetVertexBuffer` y `DrawPrimitives` se localizaron en el código descompilado de FNA **[DEC: `VertexBuffer.cs` líneas 125, 130 y 135; `GraphicsDevice.cs` líneas 839, 844 y 940]**; los demás están en el Apéndice B.

**Coste.** Una cinta de N nodos son 2N vértices y 2(N-1) triángulos: despreciable en CPU; el coste real es el relleno del shader (una cinta a media pantalla con un ps de ruido cuesta más que 200 quads de `SoftGlow`).

**Peligros.** Alternar `End()`/`Begin()` dentro del pase de dibujo de tML rompe el orden si no se restaura el mismo estado (`Main.Transform`, `Main.Rasterizer`, `Main.DefaultSamplerState`). Un `Effect` se crea en el hilo de gráficos: solicítalo en `OnModLoad`/campo estático perezoso, nunca en `PreDraw`. En servidor dedicado `Main.dedServ` es `true` y no hay `GraphicsDevice`: no crees buffers ni pidas `Effect` allí. Los parámetros de un `Effect` son globales para el siguiente `Apply()`: fija todos los que use el shader o heredarás los del efecto anterior.

### 3.3 Glow masks

**Qué es.** Una segunda textura igual a la del cuerpo pero solo con las zonas que «brillan», dibujada encima sin recibir la luz de las baldosas.

**Cuándo conviene.** Ojos, runas y bordes del jefe que deben leerse en una cueva oscura. Es la técnica más barata para que un sprite parezca emisivo.

**Firmas verificadas.**

- Proyectiles: `public virtual string ModProjectile.GlowTexture => Texture + "_Glow";` **[META][DEC: `Terraria.ModLoader/ModProjectile.cs` línea 101; doc: «The file name of this projectile's glow texture file in the mod loader's file space. If it does not exist it is ignored.»]**. tML lo dibuja solo: en `Terraria/Main.cs` líneas 46162 y 46464 hay `if (modProjectile != null && ModContent.RequestIfExists<Texture2D>(modProjectile.GlowTexture, out var asset, AssetRequestMode…)) EntitySpriteDraw(asset.Value, …, new Color(250, 250, 250, proj.alpha), proj.rotation, new Vector2(originX, proj.height / 2 + offsetY), proj.scale, dir, 0f);` **[DEC]**.
- `public virtual string ModProjectile.Texture => (((object)this).GetType().Namespace + "." + Name).Replace('.', '/');` **[DEC: `ModProjectile.cs` líneas 94-99]** → la textura es `Carpeta/NombreDeClase.png` junto al `.cs`.
- NPC: **no hay nada automático**. `NPC.glowMask` **no existe** en esta versión **[META: `Terraria.NPC` no tiene ningún miembro `glow…`]**; `Item.glowMask` (`public short glowMask`) y `TextureAssets.GlowMask` (`Asset<Texture2D>[]`) existen solo para objetos y baldosas.
- `public virtual void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)` de `ModNPC` **[META]**, `public Rectangle NPC.frame` **[DEC: `Terraria/NPC.cs` línea 1213]**.

**Cómo se declara hoy.** Proyectil: guarda `NombreDeClase_Glow.png` junto al `.png` del proyectil; tML lo encuentra por la convención (o cambia la ruta sobrecargando `GlowTexture`). NPC: guarda `NombreDeClase_Glow.png` y dibújala tú en `PostDraw`.

**Fragmento mínimo** (NPC):

```csharp
// PostDraw: máscara de brillo aditiva (tML NO dibuja _Glow en los NPC)
public override void PostDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor) {
    Texture2D tex = ModContent.Request<Texture2D>(Texture + "_Glow", AssetRequestMode.ImmediateLoad).Value;
    Rectangle marco = NPC.frame;                                    // mismo fotograma que el cuerpo
    Vector2 origen = new Vector2(marco.Width, marco.Height) * 0.5f;
    float pulso = 0.55f + 0.25f * VFXCore.Breathe((float)Main.GameUpdateCount / 60f);
    VFXCore.AbrirAdditive();
    VFXCore.QuadSrc(NPC.Center, Color.White * pulso, new Vector2(NPC.scale), NPC.rotation, tex, marco);
    VFXCore.FlushAdditive();
    VFXCore.ReabrirLoteVanilla();
}
```

**Coste.** Un quad por entidad. Con el `_Glow` automático de proyectil, otro quad.

**Peligros.** El `_Glow` automático de proyectil se dibuja en el **mismo lote `AlphaBlend`** que el cuerpo, con color `(250,250,250, proj.alpha)`: no es aditivo, así que un glow oscuro *oscurece* y no «ilumina» el fondo. Si quieres brillo aditivo real, dibuja el pase aditivo en `PostDraw` (el automático queda como «capa suave»). El `_Glow` de proyectil usa el rectángulo `(0, 0, W, H)` de la textura del cuerpo en el camino general (línea 46464): con proyectiles animados por frames el glow debe llevar los mismos fotogramas. En el NPC, `Texture + "_Glow"` debe tener **exactamente** el mismo tamaño y número de fotogramas que el cuerpo.

### 3.4 Iluminación dinámica

**Qué es.** Añadir luz propia a las baldosas alrededor de una posición, para que el jefe y sus proyectiles iluminen el terreno.

**Cuándo conviene.** Siempre, salvo en cuevas ya saturadas de antorchas: es lo que hace que un jefe de grimorio «pese» en la escena. También para que un telegrafo se vea desde fuera de la pantalla.

**Firmas verificadas.**

- `public static void Lighting.AddLight(Vector2 position, Vector3 rgb)` · `AddLight(Vector2 position, float r, float g, float b)` · `AddLight(int i, int j, int torchID, float lightAmount)` · `AddLight(Vector2 position, int torchID)` · `AddLight(int i, int j, float r, float g, float b)` **[META]**. **No existe** `AddLight(Entity, Color)`.
- `public static LightMode Lighting.Mode { get; set; }` con `enum Terraria.Graphics.Light.LightMode { White = 0, Retro = 1, Trippy = 2, Color = 3 }` **[META]**; **no existe** `Lighting.TECHNIQUE`. `public static float Lighting.GlobalBrightness { get; set; }`, `public static bool Lighting.NotRetro { get; }`, `public static bool Lighting.UsingNewLighting { get; }`, `public static bool Lighting.UpdateEveryFrame { get; }`, `public static Color Lighting.GetColor(int x, int y, Color oldColor)` **[META]**.
- `public virtual void ModifyLightingBrightness(ref float scale)` · `public virtual void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)` de `ModSystem` **[META]**.
- `public virtual SceneEffectPriority SceneEffectPriority { get; set; }` de `ModNPC` **[META]**; `enum SceneEffectPriority { None = 0, BiomeLow = 1, BiomeMedium = 2, BiomeHigh = 3, Environment = 4, Event = 5, BossLow = 6, BossMedium = 7, BossHigh = 8 }` **[META]**.
- `class ModSceneEffect` **[META]**: `virtual ModWaterStyle WaterStyle { get; }`, `virtual ModSurfaceBackgroundStyle SurfaceBackgroundStyle { get; }`, `virtual ModUndergroundBackgroundStyle UndergroundBackgroundStyle { get; }`, `virtual int Music { get; }`, `virtual string MapBackground { get; }`, `virtual bool MapBackgroundFullbright { get; }`, `virtual SceneEffectPriority Priority { get; }`, `virtual CaptureBiome.TileColorStyle TileColorStyle { get; }`, `virtual float GetWeight(Player player)`, `virtual bool IsSceneEffectActive(Player player)`, `virtual void SpecialVisuals(Player player, bool isActive)`, `virtual void MapBackgroundColor(ref Color color)`.

**Acelerar el ligado de la luz.** Un `ModSceneEffect` con `Priority = SceneEffectPriority.BossHigh` y `TileColorStyle` cambia el tinte de las baldosas de todo el que esté cerca del jefe, sin tocar `Lighting.Mode` (que es un ajuste global del jugador y cambiarlo a mano desentona el resto de la escena). `ModSystem.ModifyLightingBrightness(ref float scale)` multiplica la luz ambiental; sirve para un «apagón» de 2 segundos en el cambio de fase, pero es global.

**Fogonazo global sin romper el motor de luz.** No toques `Lighting`: dibuja un rectángulo a pantalla completa **después** de las baldosas. El mod ya lo hace en `PantallaSistema.PostDrawInterface(SpriteBatch)`: `Pantalla.Flash(Color color, float duracionSeg = 0.25f, float intensidad = 0.6f, Vector2? centroMundo = null)` **[MOD]**. Al ir por la capa de interfaz no interfiere con el pase de luz, con los render targets de los filtros ni con el orden de dibujo del mundo.

**Fragmento mínimo:**

```csharp
public override void AI() {
    // La luz NO se acumula: hay que reaplicarla cada fotograma de actualización
    float pulso = 0.6f + 0.4f * VFXCore.Breathe((float)Main.GameUpdateCount / 60f, 1.2f);
    Lighting.AddLight(NPC.Center, 0.55f * pulso, 0.40f * pulso, 0.70f * pulso);   // rgb en 0..1
    if (Fase >= 2)
        Lighting.AddLight((int)NPC.Center.X / 16, (int)NPC.Center.Y / 16, 0.9f, 0.2f, 0.1f); // por baldosa
    // Fogonazo de pantalla: va por la interfaz, no por el motor de luz
    if (acabaDeDisparar && !Main.dedServ) Pantalla.Flash(Color.White, 0.25f, 0.6f, NPC.Center);
}
```

**Coste.** `AddLight` es barato (una escritura en el mapa de luz por llamada), pero cada luz aumenta el área que el motor de luz tiene que propagar: 20-30 luces grandes en pantalla empiezan a notarse. `Pantalla.Flash` es un quad a pantalla completa.

**Peligros.** Llamar `AddLight` desde `PreDraw` a veces no hace nada, porque la luz se calcula antes del dibujo: va en la lógica (`AI`, `PostAI`). El `TrailingMode 4` del NPC ya emite luz por cada eco (0.3, 0, 0.2): si lo activas, no añadas otra luz encima. `Lighting.Mode` es del jugador local: no lo cambies en multi. En el servidor no hay luz que calcular, y `AddLight` ahí es inocuo pero inútil. `ModifyLightingBrightness` a 0 deja la pantalla negra salvo lo emisivo: úsalo con envolvente y nunca por debajo de lo que el jugador pueda recuperar.


### 3.5 Blender y aditivo

**Qué es.** El estado de mezcla con el que el `SpriteBatch` combina cada píxel nuevo con el que ya hay. En FNA hay cuatro estados prefabricados y sus fórmulas exactas son **[DEC: `FNA/Microsoft.Xna.Framework.Graphics/BlendState.cs` líneas 5-11]**:

| Estado | Fuente de color | Destino de color | Resultado |
|---|---|---|---|
| `BlendState.Opaque` | `One` | `Zero` | Reemplaza. |
| `BlendState.AlphaBlend` | `One` | `InverseSourceAlpha` | **Espera color premultiplicado** (`Color * f`). Es el que usa tML para el mundo. |
| `BlendState.NonPremultiplied` | `SourceAlpha` | `InverseSourceAlpha` | Espera color recto: no multiplicar por alfa. |
| `BlendState.Additive` | `SourceAlpha` | `One` | Suma: negro = invisible, nunca oscurece. |

**Cuándo conviene.** Aditivo para todo lo que es luz (runas, haces, blooms, glow). `AlphaBlend` para cuerpos, sombras y textos. `NonPremultiplied` casi nunca: solo si la textura viene de un archivo con alfa recta y se dibuja con `Color` sin multiplicar. La regla del códice del mod es `Color * f` (premultiplicado) + `AlphaBlend`, y las bibliotecas ya lo aplican con `VFXCore.Tint`.

**Firmas verificadas (FNA)** **[DEC: `SpriteBatch.cs` líneas 214-394]**:

- `public void Begin()` · `Begin(SpriteSortMode sortMode, BlendState blendState)` · `Begin(SpriteSortMode sortMode, BlendState blendState, SamplerState samplerState, DepthStencilState depthStencilState, RasterizerState rasterizerState)` · `Begin(…, Effect effect)` · `Begin(SpriteSortMode sortMode, BlendState blendState, SamplerState samplerState, DepthStencilState depthStencilState, RasterizerState rasterizerState, Effect effect, Matrix transformMatrix)`
- `public void Draw(Texture2D texture, Vector2 position, Color color)` · `Draw(Texture2D texture, Vector2 position, Rectangle? sourceRectangle, Color color)` · `Draw(Texture2D texture, Vector2 position, Rectangle? sourceRectangle, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float layerDepth)` · `Draw(…, Vector2 scale, SpriteEffects effects, float layerDepth)`
- `public void Draw(Texture2D texture, Rectangle destinationRectangle, Color color)` · `Draw(Texture2D texture, Rectangle destinationRectangle, Rectangle? sourceRectangle, Color color)` · `Draw(Texture2D texture, Rectangle destinationRectangle, Rectangle? sourceRectangle, Color color, float rotation, Vector2 origin, SpriteEffects effects, float layerDepth)`
- `enum SpriteSortMode { Deferred = 0, Immediate = 1, Texture = 2, BackToFront = 3, FrontToBack = 4 }`, `enum SpriteEffects { None = 0, FlipHorizontally = 1, FlipVertically = 2 }`, `DepthStencilState.Default / DepthRead / None`.

**Orden de dibujo.** `Deferred` no ordena: dibuja en el orden en que llamaste a `Draw`. Todo lo aditivo es conmutativo entre sí (da igual el orden), pero **no** con lo alfa: un cuerpo alfa dibujado después tapa el brillo, y dibujado antes lo deja ver. Receta: primero todo lo alfa (cuerpo, sombras), después todo lo aditivo (glow, estela, runas), en un único `Begin(Additive)…End()` por pase para no fragmentar el lote.

**Fragmento mínimo** (pase aditivo manual con restauración del lote de tML):

```csharp
// PostDraw: pase aditivo manual y restauración del lote de tML
public override void PostDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor) {
    Texture2D tex = ModContent.Request<Texture2D>(Texture + "_Glow", AssetRequestMode.ImmediateLoad).Value;
    sb.End();   // cierra el lote de tML (estaba abierto: AlphaBlend + Main.Transform)
    sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
    sb.Draw(tex, NPC.Center - Main.screenPosition, null, Color.White * 0.8f, NPC.rotation,
            new Vector2(tex.Width, tex.Height) * 0.5f, NPC.scale, SpriteEffects.None, 0f);   // coords. de pantalla
    sb.End();
    sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
}
```

**Coste.** Cada `Begin`/`End` es un envío de lote a la GPU: cientos de `Begin/End` por fotograma (uno por partícula, por ejemplo) cuesta más que los quads mismos. Agrupa por estado de mezcla.

**Peligros.** Dibujar con `AlphaBlend` un color no premultiplicado (`new Color(255, 255, 255, 50)`) produce bordes brillantes: multiplica (`Color.White * 0.2f`). Con `Additive`, un color muy alfa satura a blanco rápido: dos capas al 100 % ya queman. El lote de tML está **abierto** al entrar en `PreDraw`/`PostDraw`: cada `End()` necesita su `Begin()` con exactamente el mismo estado antes de volver. `layerDepth` no hace nada con `DepthStencilState.None`. La escala negativa se usa para voltear; con `Additive` el doble volteo no cambia nada.

### 3.6 Partículas

**Qué es.** Dos familias. `Dust`/`ModDust`: partículas ligeras del motor de Terraria (límite de 6000, actualización y dibujo en el pase de polvo del mundo). Sistema propio del mod (`Content/Particles/ParticleManager`): partículas con búfer propio, útiles cuando necesitas dibujarlas en tu propio lote aditivo o con formas no circulares.

**Cuándo conviene.** `ModDust` para chispas, humo, escombros y «polvo de runa» suelto. Sistema propio para enjambres que deben seguir el presupuesto de quads del mod o dibujarse junto a un haz. El códice del mod prohíbe el polvo vanilla en ataques de haz o plasma (cirios planos de luz).

**Firmas verificadas.**

- `class ModDust : ModTexturedType` **[META]**: `int UpdateType { get; set; }`, `Asset<Texture2D> Texture2D { get; private set; }`, `virtual void SetStaticDefaults()`, `virtual void OnSpawn(Dust dust)`, `virtual bool Update(Dust dust)`, `virtual bool MidUpdate(Dust dust)`, `virtual bool PreDraw(Dust dust)`, `virtual Color? GetAlpha(Dust dust, Color lightColor)`; `void Draw(Dust dust, Color alpha, float scale)` es `internal` (no se sobreescribe).
- `public static int Dust.NewDust(Vector2 Position, int Width, int Height, int Type, float SpeedX = 0f, float SpeedY = 0f, int Alpha = 0, Color newColor = default(Color), float Scale = 1f)` · `public static Dust NewDustDirect(Vector2 Position, int Width, int Height, int Type, float SpeedX = 0f, float SpeedY = 0f, int Alpha = 0, Color newColor = default(Color), float Scale = 1f)` · `public static Dust NewDustPerfect(Vector2 Position, int Type, Vector2? Velocity = null, int Alpha = 0, Color newColor = default(Color), float Scale = 1f)` **[DEC: `Terraria/Dust.cs` líneas 114, 145 y 173]**. **No existen** `NewDustNoGravity` ni `NewDustNoLight`: se pone `dust.noGravity`/`dust.noLight` después de crear el polvo (campos `public bool noGravity;` y `public bool noLight;`, `Terraria/Dust.cs` líneas 45 y 60 **[DEC]**).
- `public virtual void PreUpdateDusts()` · `PostUpdateDusts()` de `ModSystem` **[META]**, para lanzar polvo desde un `ModSystem`.
- **No existe** `ModParticle`. `Terraria.GameContent.Drawing.ParticleOrchestrator` **[DEC: `Terraria.GameContent.Drawing/ParticleOrchestrator.cs` líneas 30-101]**: `public static void RequestParticleSpawn(bool clientOnly, ParticleOrchestraType type, ParticleOrchestraSettings settings, int? overrideInvokingPlayerIndex = null)`, `public static void BroadcastParticleSpawn(ParticleOrchestraType type, ParticleOrchestraSettings settings)`, `public static void BroadcastOrRequestParticleSpawn(ParticleOrchestraType type, ParticleOrchestraSettings settings)`, `public static void SpawnParticlesDirect(ParticleOrchestraType type, ParticleOrchestraSettings settings)`. **No existe** `SpawnParticle`. `ParticleOrchestraType` es un enum cerrado de valores vanilla (33 constantes, de 0 a 32, p. ej. `AshTreeShake = 18`); `ParticleOrchestraSettings` es un `struct` con `Vector2 PositionInWorld; Vector2 MovementVector; int UniqueInfoPiece; byte IndexOfPlayerWhoInvokedThis; const int SerializationSize = 21;` más `Serialize(BinaryWriter)` y `DeserializeFrom(BinaryReader)` **[DEC: `Terraria.GameContent.Drawing/ParticleOrchestraSettings.cs` líneas 6-16]**. No sirve para definir una partícula nueva: solo para reutilizar una vanilla.

**Fragmento mínimo** (polvo propio con brillo aditivo):

```csharp
public class ChispaRunica : ModDust {
    public override void SetStaticDefaults() { UpdateType = -1; }        // -1: actualización propia, sin clonar un polvo vanilla
    public override void OnSpawn(Dust dust) { dust.noGravity = true; dust.noLight = true; }
    public override bool Update(Dust dust) {
        dust.velocity *= 0.96f;                 // frena
        dust.scale *= 0.97f;                    // se encoge
        return false;                           // false = no ejecutar la física vanilla de este polvo
    }
    public override bool PreDraw(Dust dust) {
        VFXCore.AbrirAdditive();                // un solo lote aditivo para todas las chispas de este pase
        VFXCore.Quad(dust.position, Color.Cyan * dust.scale, dust.scale);   // coordenadas de mundo
        VFXCore.FlushAdditive(); VFXCore.ReabrirLoteVanilla();
        return false;                           // false = no dibujar el sprite de polvo de Terraria
    }
}
// Desde el jefe (en AI):
//   int tipo = ModContent.DustType<PolvoEstrellaVacio>();   // [MOD: la clase real de la casa]
//   Dust.NewDust(NPC.Center - new Vector2(30f, 30f), 60, 60, tipo, 0f, -2f, 0, default, 1.2f);
```

**Coste.** Un polvo es un sprite en el pase de polvo del mundo: muy barato. El sistema de partículas vanilla (`Terraria.Graphics.Renderers.*`: `ParticlePool<T>`, `ParticleRenderer`, `IPooledParticle`…) es de uso interno vanilla **[META: tipos existen]** y no está pensado para mods.

**Peligros.** `Dust.NewDust` no devuelve `-1`: cuando no crea el polvo devuelve el centinela `6000` **[DEC: `Terraria/Dust.cs`]**; comprueba `idx < Main.maxDust` (`public const int maxDust = 6000;`, `Terraria/Main.cs` línea 1829) antes de guardar un índice de polvo. Los polvos se crean también en el servidor (son estado del mundo que se sincroniza de forma limitada): no lances polvo «visual» desde código que corre en `Main.dedServ`. En `PreDraw` de `ModDust` el lote de tML también está abierto: misma regla que en `ModNPC`. `Main.dust` se reutiliza por índice: no guardes `Dust` en campos entre fotogramas sin comprobar `dust.active`.

### 3.7 Efectos de pantalla: filtros, tiempo y sacudida

**Qué es.** Un filtro («Filter») es un `Effect` de pantalla completa que tML aplica sobre la escena ya dibujada, dentro de `FilterManager.EndCapture`. Una sacudida es un modificador de cámara. Dos mecanismos distintos.

**Firmas verificadas.**

- `public static FilterManager Filters.Scene` **[META]**; `EffectManager<Filter>`: `T this[string key] { get; set; }` (el setter equivale a `Bind`), `void Bind(string name, T effect)`, `T Activate(string name, Vector2 position = default(Vector2), params object[] args)`, `void Deactivate(string name, params object[] args)` **[DEC: `Terraria.Graphics.Effects/EffectManager.cs` líneas 17, 34, 66, 87]**.
- `public Filter(ScreenShaderData shader, EffectPriority priority = EffectPriority.VeryLow)`; `virtual void Activate(Vector2 position, object[] args)`, `virtual void Deactivate(object[] args)`, `ScreenShaderData GetShader()`, `bool IsActive()`, `bool IsInUse()`, `virtual bool IsVisible()`, campos `public bool Active`, `public bool IsHidden` **[META]**.
- `enum EffectPriority { VeryLow = 0, Low = 1, Medium = 2, High = 3, VeryHigh = 4 }`; `GameEffect.SingleOpacity`: `public float Opacity` **[META]**.
- `FilterManager`: `public event Action OnPostDraw` (accesos `add_OnPostDraw`/`remove_OnPostDraw` públicos), `void BeginCapture(RenderTarget2D screenTarget1, Color clearColor)`, `void EndCapture(RenderTarget2D finalTexture, RenderTarget2D screenTarget1, RenderTarget2D screenTarget2, Color clearColor)`, `bool HasActiveFilter()`, `bool CanCapture()`; `DeactivateAll()` es `internal` **[META]**.
- `ScreenShaderData(string passName)` (usa el shader vanilla `Main.ScreenShaderRef`), `ScreenShaderData(Asset<Effect> shader, string passName)`; el ctor con `Ref<Effect>` está marcado `[Obsolete("Removed in 1.4.5. Use Asset<Effect> version instead…", true)]` → **error de compilación**, no usar **[DEC: `Terraria.Graphics.Shaders/ScreenShaderData.cs`]**. Encadenables: `UseIntensity(float)`, `UseProgress(float)`, `UseColor(Color)` / `(Vector3)` / `(float, float, float)`, `UseOpacity(float)`, `UseGlobalOpacity(float)`, `UseSecondaryColor(...)`, `UseImage(Asset<Texture2D> image, int index = 0, SamplerState samplerState = null)` / `(Texture2D …)` / `(string path …)`, `UseImageScale(Vector2 scale, int index = 0)`, `UseTargetPosition(Vector2)`, `UseDirection(Vector2)`, `UseImageOffset(Vector2)` **[META]**.
- **Contrato de parámetros del `.fx`** (los busca por nombre; si no existen se ignoran) **[DEC: `ScreenShaderData.Apply()`]**: `uColor`, `uOpacity`, `uSecondaryColor`, `uTime` (= `Main.GlobalTimeWrappedHourly`), `uScreenResolution`, `uScreenPosition`, `uTargetPosition`, `uImageOffset`, `uIntensity`, `uProgress`, `uDirection`, `uZoom`, `uImageSize1..3`; las imágenes van a las ranuras de textura 1-3.
- Ejemplo vanilla de registro **[DEC: `Terraria.Initializers/ScreenEffectInitializer.cs`]**: `Filters.Scene["Nebula"] = new Filter(new ScreenShaderData("FilterTower").UseColor(1f, 0f, 0.9f).UseOpacity(0.35f), EffectPriority.High);`
- Captura **[DEC: `Terraria/Main.cs` línea 80698]**: `bool flag2 = !(drawToScreen || netMode == 2 || flag) && !mapFullscreen && Lighting.NotRetro && Filters.Scene.CanCapture();` → **no hay filtros** en servidor, con el mapa a pantalla completa, con iluminación «retro» ni cuando no hay captura de fondo. `FilterManager` admite **16 filtros** y funde `Opacity` a razón de ±1,0 por segundo; retira el filtro cuando `!Active && Opacity == 0` **[DEC: `FilterManager.cs`]**.
- **Tiempo:** no existen `Main.shaderTimeCount` ni `Main.shaderFrame`. Usar `public static float Main.GlobalTimeWrappedHourly` o `public static uint Main.GameUpdateCount { get; }` **[META]**.
- **Sacudida:** no existen `Main.screenShake` ni `Main.cameraShake`. El mecanismo real **[META][DEC]**: `public CameraModifierStack Main.CameraModifiers` (campo de instancia), `void Add(ICameraModifier modifier)`, `void ApplyTo(ref Vector2 cameraPosition)`; `interface ICameraModifier { string UniqueIdentity { get; } bool Finished { get; } void Update(ref CameraInfo cameraPosition); }`; `struct CameraInfo { Vector2 CameraPosition; Vector2 OriginalCameraCenter; Vector2 OriginalCameraPosition; }`; `PunchCameraModifier(Vector2 startPosition, Vector2 direction, float strength, float vibrationCyclesPerSecond, int frames, float distanceFalloff = -1f, string uniqueIdentity = null)` (su `Update` aplica `cameraPosition += direction * cos(framesLasted / 60 * ciclos * 2π) * strength * remap(framesLasted, 0, frames, 1, 0) * caída`); tML lo aplica en `Terraria/Main.cs` línea 81808 (`instance.CameraModifiers.ApplyTo(ref screenPosition)`). Un `uniqueIdentity` repetido **sustituye** al modificador anterior con la misma identidad.

**Fragmento mínimo** (filtro propio con `.fxc` y sacudida nativa):

```csharp
// ModSystem.OnModLoad: registrar UNA vez; MiFiltro.fxc ya viene compilado en el .tmod
public override void OnModLoad() {
    if (Main.dedServ) return;                                   // en servidor no hay gráficos
    var fx = ModContent.Request<Effect>("AethonMod/Effects/Shaders/MiFiltro", AssetRequestMode.ImmediateLoad);
    Filters.Scene["AethonFase"] = new Filter(new ScreenShaderData(fx, "MiFiltro"), EffectPriority.Medium);
}
// Desde la lógica del jefe (solo cliente): activar, ajustar intensidad, desactivar
Filters.Scene.Activate("AethonFase", NPC.Center);
Filters.Scene["AethonFase"].GetShader().UseIntensity(0.8f);    // uIntensity
Filters.Scene.Deactivate("AethonFase");
// Sacudida de un solo golpe, con identidad propia para que no se acumule
Main.instance.CameraModifiers.Add(new PunchCameraModifier(Main.screenPosition, NPC.DirectionTo(jugador.Center),
    6f, 18f, 12, -1f, "AethonJefe.Golpe"));                     // fuerza px, Hz, fotogramas, sin caída por distancia
```

**Coste.** Activar el **primer** filtro hace que tML redirija la escena a un render target y la componga después: es un cambio de modo, no un quad. Con filtros activos cada uno es un pase a pantalla completa. La sacudida de cámara es gratis.

**Peligros.** El mod ya decidió su política: un solo gancho `EndCapture` (`BlackHoleLensSystem.ComponerLenteBajoFiltros`) y un solo campo de calor; un filtro nuevo debe entrar en esa cadena («ley del filtro de cadena» del códice), o pisará los RT. No registres filtros con `Filters.Scene[...]` fuera de `OnModLoad`/carga tardía: la colección se rellena en el arranque. `Activate` lanza `MissingEffectException` si la clave no existe. Un filtro que nunca se desactiva (por ejemplo, al morir el jefe) se queda para siempre: desactiva en `OnKill`, al descargar el mundo y en `ModSystem.OnModUnload`. `ScreenShaderData(string passName)` solo sirve para técnicas del `Main.FxFile` vanilla; para un `.fxc` propio usa el ctor con `Asset<Effect>`.

### 3.8 Zoom, cámara y cinematografía

**Qué es.** Mover, acercar y recentrar la cámara del jugador durante un instante (aparición, cambio de fase, muerte).

**Firmas verificadas.**

- No existe `Main.zoom`. El zoom real: `public static SpriteViewMatrix Main.GameViewMatrix` con `Vector2 Zoom { get; set; }`, `Vector2 Translation { get; }`, `Matrix ZoomMatrix { get; }`, `Matrix TransformationMatrix { get; }`, `SpriteEffects Effects { get; set; }` **[META]**; `public static float Main.GameZoomTarget`, `public static float Main.ForcedMinimumZoom` **[META]**.
- Ganchos: `public virtual void ModifyScreenPosition()` (tML lo llama en `Terraria/Main.cs` línea 81810, **después** de los modificadores de cámara) y `public virtual void ModifyTransformMatrix(ref SpriteViewMatrix Transform)` (línea 80672, antes del `Begin` principal de la escena) **[META][DEC]**. **No existen** `ModCameraInfo` ni `ModifyCameraInfo`.
- `public static void Main.SetCameraLerp(float lerp, int time)` **[META][DEC: `Main.cs` línea 4452: fija `cameraLerp`, pone `cameraLerpTimer = 0`, `cameraLerpTimeToggle = time`, `cameraGamePadLerp = false`]**.
- Del mod: `CamaraCine.Enfocar(Vector2 posMundo, float segundos)`, `CamaraCine.Cancelar()`; `CineDeBruma` con `DURACION = 300`, `T_EMERGE = 130`, `T_MIRADA = 200`, `T_VUELTA = 246` **[MOD]**.
- `Terraria.Cinematics.CinematicManager { static CinematicManager Instance; void PlayFilm(Film film); void StopAll(); void Update(GameTime) }` y `Film { int Frame; int FrameCount; bool IsActive; AddSequence(int start, int duration, FrameEvent frameEvent); AppendSequence(int duration, FrameEvent frameEvent); AppendKeyFrame(FrameEvent frameEvent); bool OnUpdate(GameTime); virtual OnBegin(); virtual OnEnd() }` **[META]**; el delegado es `public delegate void FrameEvent(FrameEventData evt);` **[DEC: `Terraria.Cinematics/FrameEvent.cs` línea 3]**. Vanilla lo usa para `DD2Film` y `DSTFilm`.

**Fragmento mínimo** (paneo corto hacia el jefe y vuelta, sin tocar el zoom):

```csharp
private class PaneoJefe : ICameraModifier {
    readonly Vector2 destino; readonly int frames; int t;
    public string UniqueIdentity => "AethonJefe.Paneo";          // misma identidad = sustituye al anterior
    public bool Finished => t >= frames;
    public PaneoJefe(Vector2 destinoMundo, int frames) { destino = destinoMundo; this.frames = frames; }
    public void Update(ref CameraInfo cam) {
        float f = (float)t / frames;
        float e = MathF.Sin(MathF.PI * f);                       // sube y baja: va hacia el jefe y regresa
        cam.CameraPosition += (destino - cam.OriginalCameraCenter) * e * 0.35f;   // se acerca un 35 % como máximo
        t++;
    }
}
// Uso (solo en el cliente que dibuja):
if (!Main.dedServ) Main.instance.CameraModifiers.Add(new PaneoJefe(NPC.Center, 120));
```

**Coste.** Nulo: es una suma por fotograma. `MathF.Sin` es una llamada de biblioteca por fotograma.

**Peligros.** Los modificadores de cámara viven en `Main.instance` (cliente local): la decisión de lanzarlos debe estar en código que corre en cada cliente (por ejemplo, en `AI` con `if (!Main.dedServ)`), nunca solo en el servidor. `ModifyScreenPosition` corre **después** de `CameraModifiers.ApplyTo`: si mueves `Main.screenPosition` ahí, el paneo del modificador no se ve alterado, pero el tuyo sí pisa el de otros mods que usen el mismo gancho. Para el zoom, escribe en `GameViewMatrix.Zoom` dentro de `ModifyTransformMatrix` y devuelve siempre a `GameZoomTarget`. En multi, cada jugador ve su propia cámara: un paneo forzado a todos es válido pero molesto si alguien está lejos; el mod ya lo resuelve con `CompasLib`/`CoreoGuion`.

### 3.9 Cinemática de muerte y aparición

**Qué es.** Retener al jefe (y opcionalmente al jugador) unos instantes sin romper la partida en multi: ni se lo lleva la comprobación de actividad, ni muere de verdad antes de tiempo, ni recibe daño durante la intro.

**Firmas verificadas.**

- `public virtual bool CheckActive()` de `ModNPC`: «Whether or not to run the code for checking whether this NPC will remain active. Return false to stop this NPC from being despawned and to stop this NPC from counting towards the limit for how many NPCs can exist near a player. Returns true by default. … Called on the server and clients.» **[DEC: `Terraria.ModLoader/ModNPC.cs` líneas 447-453]**.
- `public virtual bool CheckDead()`: «Whether or not this NPC should be killed when it reaches 0 health. You may program extra effects in this hook (for example, how Golem's head lifts up for the second phase of its fight). Return false to stop this NPC from being killed. Returns true by default. … Called on the server and clients.» **[DEC: `ModNPC.cs` líneas 458-463]**.
- `public virtual bool SpecialOnKill()`, `public virtual bool PreKill()`, `public virtual void OnKill()`, `public virtual void HitEffect(NPC.HitInfo hit)`, `public virtual bool? CanBeHitByItem(Player player, Item item)`, `public virtual bool? CanBeHitByProjectile(Projectile projectile)`, `public virtual bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position)`, `public virtual void BossHeadSlot(ref int index)`, `public virtual void SendExtraAI(BinaryWriter writer)`, `public virtual void ReceiveExtraAI(BinaryReader reader)`, `public virtual void PostAI()` (es `void`) **[META][DEC]**.
- `public bool NPC.dontTakeDamage`, `public bool NPC.netUpdate`, `public bool NPC.netAlways`, `public bool NPC.boss`, `public bool ShowNameOnHover { get; set; }`, `public int NPC.realLife` **[META]**.
- Jugador **[DEC: `Terraria/Player.cs`]**: `public bool frozen;` (línea 1345), `public bool stoned;` (1347), `public bool webbed;` (1353), `public bool ghost;` (1687), `public bool dead;` (2043), `public int itemAnimation;` (3517), `public int itemTime;` (3537), `public void SetDummyItemTime(int frames)` (5475), `public bool blackout;` (2786). Ganchos `ModPlayer.PreUpdate()`, `ProcessTriggers(TriggersSet triggersSet)`, `PostUpdateMiscEffects()`, `PostUpdate()`, `UpdateDead()` **[DEC: `Terraria.ModLoader/ModPlayer.cs` líneas 182-427]**. `Main.freezeTime`: **no encontrado** (no citar).

**Patrón «invulnerable durante la intro» (válido en multi).**

1. Estado en `NPC.ai` (o `localAI` si no hay que sincronizarlo): `ai[0] = 0` intro, `1` combate, `2` muerte.
2. En `AI()`: si `ai[0] == 0`, `NPC.dontTakeDamage = true` y `NPC.velocity = Vector2.Zero`; al terminar, `NPC.dontTakeDamage = false`. Como corre en servidor y clientes, todos ven lo mismo.
3. `public override bool CheckActive() => NPC.ai[0] != 0 || fase != Muerte;` (mientras dura la cinemática, el jefe no desaparece aunque el jugador se aleje).
4. Vida baja no mata: `public override bool CheckDead() { if (muerte == 0) { muerte = 180; NPC.life = 1; return false; } return muerte == 1; }`.
5. Retener al jugador **sin romper el multi**: no congeles el mundo (nada de `Main.freezeTime`). Fija `Player.frozen = true` en el cliente de cada jugador para su propio personaje… o mejor, no lo hagas: la cinemática más robusta es la que no quita el control; la segunda más robusta es una cámara propia (`CamaraCine.Enfocar`) que no cambia la simulación.

**Fragmento mínimo** (muerte con cinemática sin romper la sincronización):

```csharp
private int muerte;                                   // 0 = viva; > 0 = ticks que quedan de cinemática
public override bool CheckDead() {
    if (muerte == 0 && NPC.life <= 0) {               // primer instante en que la vida llega a 0
        muerte = 180; NPC.life = 1; NPC.dontTakeDamage = true; NPC.netUpdate = true;
        if (!Main.dedServ) Pantalla.Sacudir(0.8f, 0.6f, "AethonJefe.Muerte");
        return false;                                 // false = el jefe NO muere todavía
    }
    return muerte == 1;                               // true sólo al último tick de la cinemática
}
public override void AI() {
    if (muerte > 0) { muerte--; NPC.velocity *= 0.9f; NPC.dontTakeDamage = true; return; }
}
```

**Coste.** Nulo en rendimiento. En tiempo de diseño: una cinemática de 3 s por muerte de jefe, vista muchas veces, cansa; dale un gatillo para saltarla.

**Coste/Peligros (multi).** `CheckDead` corre en servidor y clientes; lo visual va tras `if (!Main.dedServ)`. `NPC.netUpdate` no sincroniza campos propios: usa `SendExtraAI`/`ReceiveExtraAI` si el estado de la cinemática debe viajar (aquí viaja dentro de `NPC.ai`, que sí se sincroniza). `NPC.dontTakeDamage` lo fija tu `AI` en ambos lados. `realLife` y `netAlways`: si el jefe tiene partes, la parte principal debe mantenerse viva. `ShowNameOnHover` es cosmético. `CineDeBruma` es la plantilla interna a copiar: `ModSystem` con `ModifyScreenPosition()` y tres marcas de tiempo (`T_EMERGE`, `T_MIRADA`, `T_VUELTA`) sobre `DURACION = 300`.

### 3.9b Texto y telegrafía

**Qué es.** Avisar al jugador con antelación de dónde va a golpear: líneas gruesas, rectángulos de zona, texto de combate.

**Firmas verificadas.**

- `public static void Utils.DrawLine(SpriteBatch spriteBatch, Point start, Point end, Color color)` · `DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color)` · `DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color colorStart, Color colorEnd, float width)` **[DEC: `Terraria/Utils.cs` líneas 2987, 2999 y 3039]**. Las tres dibujan con `TextureAssets.BlackTile` y reciben **coordenadas de mundo** (le restan `Main.screenPosition` por dentro) **[DEC: `Terraria/Utils.cs`]**.
- `public static Asset<Texture2D> TextureAssets.MagicPixel` **[META]**, cargada desde `"Images\\MagicPixel"` **[DEC: `Terraria.Initializers/AssetInitializer.cs` línea 642]**; tamaño en píxeles: no comprobado aquí; no hace falta porque se dibuja estirada (se usa estirado como rectángulo).
- Texto de combate **[META]**: `public static int CombatText.NewText(Rectangle location, Color color, int amount, bool dramatic = false, bool dot = false)` y `NewText(Rectangle location, Color color, string text, bool dramatic = false, bool dot = false)`; campos `public Vector2 position`, `velocity`, `public float alpha`, `scale`, `rotation`, `public string text`, `public Color color`, `public bool active`, `crit`, `dot`, `public int lifeTime`, `alphaDir`; `public static CombatText[] Main.combatText`. **No existe** `Main.AddCombatText`. Para texto con estilo propio: `public static Vector2 Utils.DrawBorderString(SpriteBatch sb, string text, Vector2 pos, Color color, float scale = 1f, float anchorx = 0f, float anchory = 0f, int maxCharactersDisplayed = -1)` **[DEC: `Terraria/Utils.cs` línea 2613]**.

**Fragmento mínimo** (rectángulo de telegrafo con borde grueso aditivo):

```csharp
// En PostDraw (lote de tML abierto): zona de aviso antes del ataque devastador
var zona = new Rectangle((int)(NPC.Center.X - 220f - Main.screenPosition.X), (int)(NPC.Center.Y - 60f - Main.screenPosition.Y), 440, 120);
sb.End();
sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
sb.Draw(TextureAssets.MagicPixel.Value, zona, Color.Red * 0.22f);                           // relleno tenue
Utils.DrawLine(sb, new Vector2(zona.Left, zona.Top), new Vector2(zona.Right, zona.Top), Color.Red, Color.Orange, 3f);
sb.End();
sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
```

**Coste.** Un quad por rectángulo y una llamada por línea; despreciable.

**Peligros.** `Utils.DrawLine` espera el lote **abierto** y **coordenadas de mundo**: no lo llames con el lote cerrado. El rectángulo debe alinearse con el daño real: si la zona de daño es un círculo, dibuja un anillo (`VFXCore.RingQuad`) y no un rectángulo. `CombatText.NewText` con `dramatic: true` es el número de daño grande. El mod ya tiene `CoreoGuion` con `GuionAtaque.ColorTelegrafo`/`ColorActivo` y fases «telegrafo / activo / recuperación» (`CoreoGuion.Telegrafo`, `Activo`, `Recuperacion`) y `LumenLib.Telegraph(SpriteBatch batch, Vector2 origin, Vector2 dir, float length, Color color, float progress)` **[MOD]**: úsalo en lugar de dibujar líneas a mano.

### 3.10 Sonido espacial

**Qué es.** Sonidos con posición en el mundo (panorama y volumen según distancia a la cámara), con límite de instancias y variación de tono.

**Firmas verificadas.**

- `public struct SoundStyle` **[META]**: `SoundStyle(string soundPath, SoundType type = SoundType.Sound)`, `SoundStyle(string soundPath, int numVariants, SoundType type = …)`, `SoundStyle(string soundPath, int variantSuffixesStart, int numVariants, SoundType type = …)`, `SoundStyle(string soundPath, ReadOnlySpan<int> variants, SoundType type = …)`, `SoundStyle(string soundPath, ReadOnlySpan<(int, float)> weightedVariants, SoundType type = …)`; propiedades `string SoundPath`, `SoundType Type`, `int MaxInstances`, `SoundLimitBehavior SoundLimitBehavior`, `bool LimitsArePerVariant`, `bool PlayOnlyIfFocused`, `PauseBehavior PauseBehavior`, `bool IsLooped { get; set; }`, `float Volume { get; set; }`, `float Pitch { get; set; }`, `float PitchVariance { get; set; }`, `ValueTuple<float, float> PitchRange`; fluidos `WithVolume(float)`, `WithPitchVariance(float)`, `WithVolumeScale(float)`, `WithPitchOffset(float)`, `WithSelectedVariant(int? random = null)`. `IsLooped` tiene entrada XML propia **[XML línea 185]**.
- `public static SlotId SoundEngine.PlaySound(in SoundStyle style, Vector2? position = null, SoundUpdateCallback updateCallback = null)` · `PlaySound(in SoundStyle? style, Vector2? position = null, SoundUpdateCallback updateCallback = null)` **[XML líneas 82 y 88; DEC: `Terraria.Audio/SoundEngine.cs` líneas 147-173: devuelve `SlotId.Invalid` si `Main.dedServ || !IsAudioSupported`]**; doc: «position: An optional 2D position to play the sound at. When null, this sound will be heard everywhere.»
- `public static bool TryGetActiveSound(SlotId slotId, out ActiveSound result)` · `public static ActiveSound FindActiveSound(in SoundStyle style)` · `public static bool IsAudioSupported { get; }` · `public static SoundPlayer SoundPlayer` de `SoundEngine` **[META; XML para `TryGetActiveSound`]**; `SoundPlayer.StopAll(in SoundStyle style)` y `StopAll(in SoundStyle style, int)` **[XML]**.
- `class ActiveSound` **[META]**: `ActiveSound(SoundStyle style, Vector2? position = null, SoundUpdateCallback updateCallback = null)`, campos `public Vector2? Position`, `public float Volume`, `public float Pitch`, `public SoundUpdateCallback Callback`; `SoundEffectInstance Sound { get; }`, `SoundStyle Style`, `bool IsPlaying { get; }`, `bool IsPlayingOrPaused { get; }`, `Stop()`, `Pause()`, `Resume()`, `Update()`.
- `delegate bool SoundUpdateCallback(ActiveSound soundInstance)` **[XML líneas 28-36: «Returning false here will force the sound to end abruptly. Tip: Use ProjectileAudioTracker.IsActiveAndInGame to tie sounds to projectiles.»]**.
- `ProjectileAudioTracker(Projectile proj)`, `bool IsActiveAndInGame()` **[META]**.
- `enum SoundLimitBehavior { IgnoreNew = 0, ReplaceOldest = 1 }`, `enum PauseBehavior { KeepPlaying = 0, PauseWithGame = 1, StopWhenGamePaused = 2 }`, `enum SoundType { Sound = 0, Ambient = 1, Music = 2 }` **[META; XML]**.
- **No existen** `SoundEngine.StopActiveSound` ni el tipo `SoundSlot`. `PlayTrackedSound`, `PlayTrackedLoopedSound` y `GetActiveSound` son `internal` **[DEC: `SoundEngine.cs` líneas 234-263]** → no usar. Además, `PlayTrackedLoopedSound` llama `loopingCondition.Invoke()` sin comprobar nulo: interno y frágil.

**Fragmento mínimo** (sonido en loop ligado a un proyectil, igual que el ejemplo oficial):

```csharp
// La SoundStyle se crea UNA vez (es struct, pero cachea el efecto cargado)
private static readonly SoundStyle LoopRayo = new SoundStyle("AethonMod/Sounds/RayoConcentradoLoop") {
    Volume = 0.8f, Pitch = 0.9f, PitchVariance = 0.05f,
    IsLooped = true, MaxInstances = 1, SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest,
    PauseBehavior = PauseBehavior.StopWhenGamePaused
};
private SlotId slot;                                   // sonido activo de ESTE proyectil
public override void AI() {
    if (!SoundEngine.TryGetActiveSound(slot, out _)) {
        var tracker = new ProjectileAudioTracker(Projectile);     // se crea FUERA del callback
        slot = SoundEngine.PlaySound(LoopRayo, Projectile.Center, s => {
            s.Position = Projectile.Center;                       // sigue al proyectil
            return tracker.IsActiveAndInGame();                    // false = corta el sonido al morir
        });
    }
}
```

**Coste.** Una instancia de `SoundEffectInstance` por sonido; `MaxInstances` limita el descontrol. Cero en servidor (`PlaySound` devuelve `SlotId.Invalid` sin tocar el audio).

**Peligros.** No guardes `SlotId` en `Projectile.ai` (se sincroniza; el sonido es local). `MaxInstances` por defecto es 1 y `ReplaceOldest`: dos proyectiles con el mismo estilo se interrumpen; da estilos distintos o sube `MaxInstances`. Con `IsLooped` el callback es obligatorio en la práctica: si el proyectil muere sin `Kill` (descarga, corte de red), el loop seguiría sonando. `PlaySound` con `position == null` suena «en todas partes» (sin panorámica ni distancia).

### 3.11 Preparación de texturas

**Qué es.** Los PNG de efectos se hornean en disco junto al tipo que los usa, y tML los carga como `Asset<Texture2D>` por ruta.

**Firmas verificadas.**

- Ruta de la textura de un tipo: `public virtual string ModProjectile.Texture => (((object)this).GetType().Namespace + "." + Name).Replace('.', '/');` **[DEC: `ModProjectile.cs`]** → `Carpeta/Del/Namespace/NombreDeClase.png`, con `_Glow` al lado para el brillo. `ModNPC.Texture` **[META]** sigue la misma convención.
- `public static Asset<T> ModContent.Request<T>(string name, AssetRequestMode mode = AssetRequestMode.AsyncLoad)` y `RequestIfExists<T>(string name, out Asset<T> asset, AssetRequestMode mode = AssetRequestMode.AsyncLoad)` **[META]**; `AssetRequestMode { DoNotLoad = 0, ImmediateLoad = 1, AsyncLoad = 2 }`; `Asset<T>.Value`, `Asset<T>.IsLoaded` **[META]**.
- En ejecución **[DEC FNA: `Texture2D.cs` líneas 30 y 35]**: `public Texture2D(GraphicsDevice graphicsDevice, int width, int height)` y `(GraphicsDevice graphicsDevice, int width, int height, bool mipMap, SurfaceFormat format)`.
- Límite de tamaño: el códice del mod (`EFECTOS-Y-LIBRERIAS.md`) registra que tiras de más de 8192 px por lado fallan con `0x80070057`. Es un dato interno del mod: la correspondencia `0x80070057` = `E_INVALIDARG` («One or more arguments are invalid») es la de la tabla de códigos de error COM de Microsoft **[EJ: learn.microsoft.com/en-us/windows/win32/com/com-error-codes-1]**. Como regla práctica: ninguna textura por encima de 8192 px por lado; para tiras largas, trocea en hojas de 2048 y cambia de hoja en el shader o en `QuadSrc`.

**Coste y peligros.** Cada PNG único es una textura en VRAM: un atlas de 2048×2048 son 16 MB sin mipmaps; una hoja de 4096×4096, 64 MB. Cambiar de textura dentro de un lote `Deferred` rompe el lote en el momento del cambio, salvo que uses `SpriteSortMode.Texture`. En servidor dedicado no se cargan texturas. `Request` con `AsyncLoad` devuelve un `Asset` aún no cargado: comprueba `IsLoaded` antes de usar `.Value` en el dibujo, o pide `ImmediateLoad` en el primer uso.


---

## 4. Lo que NO existe en esta versión y su alternativa real

| Lo que se pidió / se suele citar | Estado en 2026.09.3.1 | Alternativa verificada |
|---|---|---|
| `Main.screenShake`, `Main.cameraShake` | No existen **[META: `Terraria.Main` no tiene ningún campo `…shake`]** | `Main.instance.CameraModifiers.Add(ICameraModifier)`; `PunchCameraModifier`; `Pantalla.Sacudir`. |
| `Main.zoom` | No existe | `Main.GameViewMatrix.Zoom` (Vector2), `Main.GameZoomTarget`, `ForcedMinimumZoom`; gancho `ModSystem.ModifyTransformMatrix(ref SpriteViewMatrix)`. |
| `Main.shaderTimeCount`, `Main.shaderFrame` | No existen | `Main.GlobalTimeWrappedHourly` (float), `Main.GameUpdateCount` (uint); `ScreenShaderData` ya pasa `uTime`. |
| `ModParticle` | No existe | `ModDust`, sistema propio (`Content/Particles/ParticleManager`), o `ParticleOrchestrator` vanilla (solo tipos vanilla). |
| `ModCameraInfo`, `ModifyCameraInfo` | No existen | `ModSystem.ModifyScreenPosition()`, `ICameraModifier`/`CameraInfo`, `Main.SetCameraLerp(float, int)`. |
| `Lighting.AddLight(Entity, Color)` | No existe | `Lighting.AddLight(Vector2 position, float r, float g, float b)`. |
| `Lighting.TECHNIQUE` | No existe | `Lighting.Mode` (tipo `Terraria.Graphics.Light.LightMode`: White/Retro/Trippy/Color). |
| `TrailRenderer`, `PrimitiveRenderer` | No existen | `Terraria.Graphics.VertexStrip` (vanilla), vértices propios (`VertexPositionColorTexture` + `BasicEffect`), o `RayoStrip`/`VFXCore.Ribbon`/`EstelaLib` del mod. |
| `effectCompiler` de tML para `.fx` | No existe: `tMLMod.targets` solo declara `**/*.fx` como `AdditionalFiles` y no tiene ningún target de shaders; `FxcReader` solo lee `.fxc` | Compilación fuera (la cadena `tools/compila_postprocess_v6195.sh` → `fx20_build.py` → `fx20_validate.py` del mod); empaquetar el `.fxc`; `build.txt` ignora `*.fx`. |
| `NPC.glowMask` | No existe (solo `Item.glowMask`, `TextureAssets.GlowMask`) | Textura `<Clase>_Glow.png` dibujada a mano en `ModNPC.PostDraw` con aditivo. |
| `Main.AddCombatText` | No existe | `CombatText.NewText(Rectangle location, Color color, string text, bool dramatic = false, bool dot = false)`. |
| `SoundEngine.StopActiveSound`, tipo `SoundSlot` | No existen | `SoundEngine.TryGetActiveSound(SlotId, out ActiveSound)` + `ActiveSound.Stop()`; `SoundEngine.SoundPlayer.StopAll(in SoundStyle)`. |
| `Dust.NewDustNoGravity`, `Dust.NewDustNoLight` | No existen | `Dust.NewDust(...)` y luego `dust.noGravity = true; dust.noLight = true;` (campos verificados: `public bool Dust.noGravity` [DEC: Terraria/Dust.cs:45] y `public bool Dust.noLight` [DEC: Terraria/Dust.cs:60]). |
| `ParticleOrchestrator.SpawnParticle` | No existe | `RequestParticleSpawn(bool clientOnly, ParticleOrchestraType type, ParticleOrchestraSettings settings, int? overrideInvokingPlayerIndex = null)`; solo tipos vanilla. |
| `Main.freezeTime` | No encontrado en el código descompilado | No congelar el mundo: `CamaraCine`, `TiemposLib.Congelar` (hit-stop), `MediaResLib`. |
| Ejemplo oficial de proyectil con estela en `ExampleMod/Content/Projectiles` | No hay ningún archivo con ese nombre en el listado **[EJ]** | Los ejemplos oficiales que sí hay: `ActiveSoundShowcaseProjectile.cs`, `ExampleJavelinProjectile_Glow.png`, `ExampleHeldProjectileWeaponProjectile_Glow.png`, `ExampleLastPrismBeam.cs`. |

---

## 5. RECETAS PARA AETHON SELLADO

Doce recetas concretas para un jefe volador tipo grimorio que lanza runas. «Ya cubierto» = existe una clase del mod que lo hace; «a escribir» = líneas nuevas aproximadas (estimación mía, no medida).

### R1. Runas más brillantes y distintas del entorno
- **Técnica:** glow aditivo (`_Glow`) + bloom + luz.
- **Ya cubierto:** `LumenLib.Bloom/BloomPulse/Flare` para el halo; `SigiloLib.Runa` y `OrbitaLib.CirculoRunico` para el glifo.
- **A escribir (~35 líneas):** textura `Runa_Glow.png` al lado del proyectil (tML la dibuja sola, pero en `AlphaBlend`); en `ModProjectile.PostDraw(Color lightColor)` un pase aditivo con `VFXCore.QuadSrc` sobre la misma textura, más `Lighting.AddLight(Projectile.Center, r, g, b)` en `AI()` cada fotograma. Paleta propia (dorado/blanco caliente) distinta del tinte del bioma.

### R2. Aura de peligro del grimorio
- **Técnica:** aura de personaje con latido.
- **Ya cubierto:** `AuraLib` con `AuraPerfil.HambreDelGrimorio(int intensidad)` y `LuzEscenica.Latido(int canal, Color color, float hz = 4f)`.
- **A escribir (~20 líneas):** instanciar el perfil en `OnSpawn`, `AuraLib.Actualizar(...)`/`DibujarNPC(...)` desde `PostDraw` (parámetros exactos en `AuraLib.cs` línea 189) y subir `intensidad` con la fase.

### R3. Estela del cuerpo del jefe
- **Técnica:** afterimages con `TrailingMode` + `oldPos`/`oldRot` (apartado 3.1).
- **Ya cubierto:** `Molde.ProyectarFantasma(...)` (fantasma por piezas), `EspectroLib.Memoria.ColaHistoria(...)`, `EstelaLib.Track/Push/Ribbon`.
- **A escribir (~50 líneas):** `NPCID.Sets.TrailingMode[Type] = 3; TrailCacheLength[Type] = 10;` en `SetStaticDefaults`, y el bucle de ecos aditivos del apartado 3.1 en `PreDraw`, con tinte por edad vía `VFXCore.Tint`.

### R4. Telegrafía del rayo concentrado devastador
- **Técnica:** guion en tres fases + telegrafo de haz + rectángulo/línea gruesa + viñeta.
- **Ya cubierto:** `CoreoGuion.Triseccion(...)` (telegrafo / activo / recuperación), `LumenLib.Telegraph(batch, origin, dir, length, color, progress)`, `OndaLib.Telegrafo(batch, origen, fin, progress, color, anchoCore)`, `Pantalla.Vineta(intensidad, duracionSeg)`.
- **A escribir (~90 líneas):** un `GuionAtaque` nuevo con `ColorTelegrafo` rojo/naranja y `Anunciar = true`; en la fase telegrafo (p. ej. 90 ticks) dibujar el haz fantasma con `progress = fase01`, un anillo de «boca» con `SigiloLib.SelloSolar`, y `Utils.DrawLine(..., width: 4f)` para el borde.

### R5. Disparo: el jefe se queda quieto y suelta el haz
- **Técnica:** haz con distorsión por calor + destello + hit-stop.
- **Ya cubierto:** `CalorLib.Haz(Vector2 desde, Vector2 hasta, float anchoBoca, float anchoPunta, float intensidad)`, `CalorLib.Punto`, `CalorLib.Estallido`, `HazConcentradoLib.SolesRunicosCarga(...)` y `SolRunico4Puntas(...)`, `RayoSistema.Lanzar(...)`, `Pantalla.Flash(...)`, `TiemposLib.Congelar(int ticks)`, `ImpactoLib.GolpeDeCine(...)`.
- **A escribir (~110 líneas):** la IA del ataque (velocidad a cero, giro hacia el jugador, `ai[0]` con los ticks), la llamada a `CalorLib` desde `PostDraw`, un `Pantalla.Sacudir(0.5f, 0.3f, "AethonJefe.Rayo")` en el disparo y un flash blanco corto.

### R6. Sonido en loop del rayo
- **Técnica:** `SoundStyle.IsLooped` + `ProjectileAudioTracker` (apartado 3.10).
- **Ya cubierto:** el patrón `RayoConcentradoDosProjectile.SonidoEnLoop` y los archivos `Content/Sounds/RayoConcentradoCarga.ogg`, `RayoConcentradoLoop.ogg`.
- **A escribir (~25 líneas):** extraer el patrón a un helper reutilizable o copiar el fragmento de 3.10 en el proyectil del haz.

### R7. Tentáculos en espiral que atrapan al jugador
- **Técnica:** serpiente procedural + columna de sombra + «atrapado».
- **Ya cubierto:** `SierpesLib.BoaEclipse(Vector2[] segs, int n, int vueltas, Vector2 centroPresa, float radioPresa, float time, int seed, float alpha)` (espiral alrededor de una presa), `SombrasLib.Columna(Vector2 raiz, Vector2 cabeza, float tiempo, int semilla, int puntos = 18, float amplitud = 0.22f)`.
- **A escribir (~150 líneas):** proyectil «tentáculo» con cadena de segmentos que converge en espiral hacia el objetivo, `Player.webbed`/control bloqueado mientras `n` segmentos rodeen al jugador (decisión de juego: decidir si en servidor también), y `PulsoLib.GolpearCamara(dirección, fuerzaPx, ticks)` al atrapar.

### R8. Cambio de fase
- **Técnica:** flash + viñeta + hit-stop largo + cámara lenta + estallido de luz + filtro por cadena.
- **Ya cubierto:** `Pantalla.Flash`, `Pantalla.Vineta`, `TiemposLib.Congelar(30)`, `MediaResLib.Empezar(bool pixelado = false)`/`Terminar()`, `EstallidoLuzLib.Dibujar(sb, centro, edad, escala, semilla)`, `AuraPerfil.FormaAscendidaDos()`, `PostProcessStack`.
- **A escribir (~120 líneas):** la secuencia temporizada (un `Compas` con tres `Movimiento`: silencio, estallido, recuperación), el intercambio de `AuraPerfil`, y el pulso de `Lighting.AddLight` con envolvente. Si se quiere un filtro de pantalla propio, entra por la cadena única de `BlackHoleLensSystem.ComponerLenteBajoFiltros` (apartado 3.7), no por un `EndCapture` nuevo.

### R9. Muerte
- **Técnica:** `CheckDead()` a falso + invulnerable + cámara + onda expansiva + estallido.
- **Ya cubierto:** `Pantalla.OndaExpansiva(Vector2 centroMundo, float radioMaxPx, float duracionSeg = 0.4f, Color? color = null, float grosor = 40f)`, `Pantalla.PresetImpacto(Vector2 centroMundo, float escala = 1f, Color? color = null)`, `LumenLib.Bloom`, `EstallidoLuzLib.Dibujar`, `CamaraCine.Enfocar(Vector2 posMundo, float segundos)`, `AudioLib.Sonar(Familia familia, string momento, Vector2 pos, float volumen = 1f, float pitch = 0f)` con `momento = "muerte"`.
- **A escribir (~140 líneas):** el fragmento de 3.9 (`muerte = 180`), la envolvente visual por ticks, la onda expansiva desde el centro del jefe, la sacudida `Pantalla.Sacudir(0.8f, 0.6f, "AethonJefe.Muerte")` y, como plantilla, `CineDeBruma` (constantes `DURACION`, `T_EMERGE`, `T_MIRADA`, `T_VUELTA`).

### R10. Aparición
- **Técnica:** `CheckActive()` a falso + invulnerable + sello solar + sonido de apertura + paneo.
- **Ya cubierto:** `SigiloLib.SistemaAnillos(Vector2 center, float R, float time, int seed, int tier, float rg, float lifeT, float alpha = 1f)`, `SigiloLib.SelloSolar(...)`, `OrbitaLib.CoronaConjuro(...)`, `AudioLib.Sonar(Familia.Runico, "apertura", NPC.Center)`, `CamaraCine.Enfocar(...)`.
- **A escribir (~80 líneas):** el estado de intro en `NPC.ai` (apartado 3.9, pasos 1-3), el «emerge» con `T_EMERGE`/`T_MIRADA` como en `CineDeBruma`, y `Main.SetCameraLerp(0.1f, 60)` al entrar para suavizar el paneo.

### R11. Sacudidas con identidad (que no se apilen)
- **Técnica:** `ICameraModifier` propio o `PunchCameraModifier` con `uniqueIdentity`.
- **Ya cubierto:** `Pantalla.Sacudir(float intensidad, float duracionSeg = 0.35f, string id = null)` (modelo de trauma; máximo 4 vivas, tope 14 px), `PulsoLib.GolpearCamara(Vector2 dirección, float fuerzaPx, int ticks)`, `OndaLib.Kick(float strengthPx, int durationTicks = 12, float directionAngle = -1f)`.
- **A escribir (~30 líneas):** un `id` distinto por ataque («AethonJefe.Rayo», «…Tentaculo», «…Muerte») y una tabla de intensidades por ataque.

### R12. Runas orbitales legibles a distancia
- **Técnica:** glifos vectoriales + anillos de energía + luz a lo largo de la órbita.
- **Ya cubierto:** `OrbitaLib.CirculoRunico(...)`, `OrbitaLib.SigiloErosionado(...)`, `OrbitaLib.AnilloEnergia(...)`, `SigiloLib.RunasSolares`, `LumenLib.LightAlong(Vector2 a, Vector2 b, Color color, float strength = 1f, float everyPx = 80f)`.
- **A escribir (~40 líneas):** computar N posiciones en la elipse (`OrbitaLib.Ellipse(Vector2 c, float r, float t)`) cada fotograma con `VFXCore.Hash01` como semilla y dibujar glifo + anillo en `PostDraw`; la luz con `LightAlong` por tramos del anillo.

**Total estimado: unas 890 líneas nuevas** (440 de lógica y sonido, 450 de dibujo), casi todas llamadas a bibliotecas que ya existen; casi todos los dibujos son llamadas a bibliotecas que ya existen.

---

## 6. Apéndice A: firmas verificadas de `tModLoader.dll`

La última columna se generó automáticamente buscando cada clave en `/tmp/tml/tModLoader.xml`: «sí (XML)» = el miembro tiene entrada propia documentada; «no (solo metadatos)» = la firma se leyó de los metadatos de la DLL y no lleva documentación XML.

### A.1 Estelas, dibujo y NPC

| Clave | Firma | XML |
|---|---|---|
| F:Terraria.ID.NPCID.Sets.TrailingMode | `public static int[] TrailingMode` | sí (XML) |
| F:Terraria.ID.NPCID.Sets.TrailCacheLength | `public static int[] TrailCacheLength` | sí (XML) |
| F:Terraria.ID.ProjectileID.Sets.TrailingMode | `public static int[] TrailingMode` | sí (XML) |
| F:Terraria.ID.ProjectileID.Sets.TrailCacheLength | `public static int[] TrailCacheLength` | sí (XML) |
| F:Terraria.NPC.oldPos | `public Vector2[] oldPos` | no (solo metadatos) |
| F:Terraria.NPC.oldRot | `public float[] oldRot` | no (solo metadatos) |
| F:Terraria.NPC.dontTakeDamage | `public bool dontTakeDamage` | sí (XML) |
| P:Terraria.NPC.ShowNameOnHover | `public bool ShowNameOnHover { get; set; }` | no (solo metadatos) |
| F:Terraria.NPC.netUpdate | `public bool netUpdate` | sí (XML) |
| F:Terraria.NPC.netAlways | `public bool netAlways` | no (solo metadatos) |
| F:Terraria.NPC.boss | `public bool boss` | sí (XML) |
| F:Terraria.NPC.realLife | `public int realLife` | sí (XML) |
| F:Terraria.NPC.frame | `public Rectangle frame` | sí (XML) |
| F:Terraria.Projectile.oldPos | `public Vector2[] oldPos` | sí (XML) |
| F:Terraria.Projectile.oldRot | `public float[] oldRot` | sí (XML) |
| F:Terraria.Projectile.ai | `public float[] ai` | sí (XML) |
| F:Terraria.Projectile.localAI | `public float[] localAI` | sí (XML) |
| F:Terraria.Projectile.alpha | `public int alpha` | sí (XML) |
| F:Terraria.Projectile.scale | `public float scale` | sí (XML) |
| F:Terraria.Projectile.timeLeft | `public int timeLeft` | sí (XML) |
| T:Terraria.ModLoader.ModNPC | `public abstract class ModNPC : ModType<NPC, ModNPC>` (base según metadatos: `ModType`) | sí (XML) |
| M:Terraria.ModLoader.ModNPC.SetStaticDefaults | heredado: `public virtual void SetStaticDefaults()` de `ModType` | no (solo metadatos) |
| M:Terraria.ModLoader.ModType.SetStaticDefaults | `public virtual void SetStaticDefaults()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.SetDefaults | `public virtual void SetDefaults()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.PreAI | `public virtual bool PreAI()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.AI | `public virtual void AI()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.PostAI | `public virtual void PostAI()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.PreDraw | `public virtual bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.PostDraw | `public virtual void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.CheckActive | `public virtual bool CheckActive()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.CheckDead | `public virtual bool CheckDead()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.SpecialOnKill | `public virtual bool SpecialOnKill()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.PreKill | `public virtual bool PreKill()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.OnKill | `public virtual void OnKill()` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.HitEffect | `public virtual void HitEffect(NPC.HitInfo hit)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.CanBeHitByItem | `public virtual bool? CanBeHitByItem(Player player, Item item)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.CanBeHitByProjectile | `public virtual bool? CanBeHitByProjectile(Projectile projectile)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.DrawHealthBar | `public virtual bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.BossHeadSlot | `public virtual void BossHeadSlot(ref int index)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.SendExtraAI | `public virtual void SendExtraAI(BinaryWriter writer)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.ReceiveExtraAI | `public virtual void ReceiveExtraAI(BinaryReader reader)` | sí (XML) |
| M:Terraria.ModLoader.ModNPC.OnSpawn | `public virtual void OnSpawn(IEntitySource source)` | sí (XML) |
| P:Terraria.ModLoader.ModNPC.Texture | `public virtual string Texture` | sí (XML) |
| P:Terraria.ModLoader.ModNPC.SceneEffectPriority | `public virtual SceneEffectPriority SceneEffectPriority { get; set; }` | sí (XML) |
| P:Terraria.ModLoader.ModNPC.Music | `public int Music { get; set; }` | sí (XML) |
| P:Terraria.ModLoader.ModNPC.BossHeadTexture | `public virtual string BossHeadTexture` | sí (XML) |
| T:Terraria.ModLoader.ModType | `public abstract class ModType` (`SetStaticDefaults`, `SetupContent`, `Register`, `IsLoadingEnabled`) | sí (XML) |
| P:Terraria.Entity.Center | `public Vector2 Center { get; set; }` | sí (XML) |
| P:Terraria.Entity.Size | `public Vector2 Size { get; set; }` | no (solo metadatos) |
| M:Terraria.Entity.DirectionTo | `public Vector2 DirectionTo(Vector2 Destination)` | no (solo metadatos) |
| M:Terraria.Entity.Distance | `public float Distance(Vector2 other)` | no (solo metadatos) |

### A.2 Proyectiles, glow y estelas con shader

| Clave | Firma | XML |
|---|---|---|
| T:Terraria.ModLoader.ModProjectile | `public abstract class ModProjectile` | sí (XML) |
| P:Terraria.ModLoader.ModProjectile.Texture | `public virtual string Texture` | sí (XML) |
| P:Terraria.ModLoader.ModProjectile.GlowTexture | `public virtual string GlowTexture` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.PreDrawExtras | `public virtual bool PreDrawExtras()` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.PreDraw | `public virtual bool PreDraw(ref Color lightColor)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.PostDraw | `public virtual void PostDraw(Color lightColor)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.GetAlpha | `public virtual Color? GetAlpha(Color lightColor)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.DrawBehind | `public virtual void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overProjTiles, List<int> blankLeft, List<int> blankTop, List<int> blankRight, List<int> blankBottom)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.OnKill | `public virtual void OnKill(int timeLeft)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.PreKill | `public virtual bool PreKill(int timeLeft)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.Kill | `public virtual void Kill(int timeLeft)` | no (solo metadatos) |
| M:Terraria.ModLoader.ModProjectile.CanDamage | `public virtual bool? CanDamage()` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.ShouldUpdatePosition | `public virtual bool ShouldUpdatePosition()` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.OnSpawn | `public virtual void OnSpawn(IEntitySource source)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.SendExtraAI | `public virtual void SendExtraAI(BinaryWriter writer)` | sí (XML) |
| M:Terraria.ModLoader.ModProjectile.ReceiveExtraAI | `public virtual void ReceiveExtraAI(BinaryReader reader)` | sí (XML) |
| T:Terraria.Graphics.VertexStrip | `public class VertexStrip` | no (solo metadatos) |
| M:Terraria.Graphics.VertexStrip.PrepareStrip | `public void PrepareStrip(Vector2[] positions, float[] rotations, VertexStrip.StripColorFunction colorFunction, VertexStrip.StripHalfWidthFunction widthFunction, Vector2 offsetForAllPositions = default, int? expectedVertexPairsAmount = null, bool includeBacksides = false)` | no (solo metadatos) |
| M:Terraria.Graphics.VertexStrip.PrepareStripWithProceduralPadding | `public void PrepareStripWithProceduralPadding(Vector2[] positions, float[] rotations, VertexStrip.StripColorFunction colorFunction, VertexStrip.StripHalfWidthFunction widthFunction, Vector2 offsetForAllPositions = default, bool includeBacksides = false, bool tryStoppingOddBug = true)` | no (solo metadatos) |
| M:Terraria.Graphics.VertexStrip.DrawTrail | `public void DrawTrail()` | no (solo metadatos) |
| T:Terraria.Graphics.VertexStrip.StripColorFunction | `public delegate Color StripColorFunction(float progressOnStrip)` [DEC: Terraria/Graphics/VertexStrip.cs:10] | no (solo metadatos) |
| T:Terraria.Graphics.VertexStrip.StripHalfWidthFunction | `public delegate float StripHalfWidthFunction(float progressOnStrip)` [DEC: Terraria/Graphics/VertexStrip.cs:12] | no (solo metadatos) |
| T:Terraria.Graphics.VertexStrip.CustomVertexInfo | `struct CustomVertexInfo : IVertexType` | no (solo metadatos) |
| T:Terraria.ModLoader.ModContent | `public static class ModContent` | sí (XML) |
| M:Terraria.ModLoader.ModContent.Request | `public static Asset<T> Request<T>(string name, AssetRequestMode mode = AssetRequestMode.AsyncLoad)` | no (solo metadatos) |
| M:Terraria.ModLoader.ModContent.RequestIfExists | `public static bool RequestIfExists<T>(string name, out Asset<T> asset, AssetRequestMode mode = AssetRequestMode.AsyncLoad)` | no (solo metadatos) |
| M:Terraria.ModLoader.ModContent.Find | `public static T Find<T>(string fullname)` | no (solo metadatos) |
| M:Terraria.ModLoader.ModContent.TryFind | `public static bool TryFind<T>(string fullname, out T value)` | no (solo metadatos) |
| T:Terraria.ModLoader.Assets.FxcReader | `public class FxcReader : IAssetReader` (registrado para `.fxc`) | no (solo metadatos) |
| T:Terraria.GameContent.TextureAssets.MagicPixel | `public static Asset<Texture2D> MagicPixel` | no (solo metadatos) |
| T:Terraria.GameContent.TextureAssets.GlowMask | `public static Asset<Texture2D>[] GlowMask` | no (solo metadatos) |
| T:Terraria.GameContent.TextureAssets.Npc | `public static Asset<Texture2D>[] Npc` | no (solo metadatos) |
| T:Terraria.GameContent.TextureAssets.Projectile | `public static Asset<Texture2D>[] Projectile` | no (solo metadatos) |
| T:Terraria.GameContent.TextureAssets.Extra | `public static Asset<Texture2D>[] Extra` | no (solo metadatos) |
| T:Terraria.ID.GlowMaskID.Count | `public static readonly short Count` | no (solo metadatos) |

### A.3 Iluminación, pantalla y cámara

| Clave | Firma | XML |
|---|---|---|
| T:Terraria.Lighting | `public static class Lighting` | sí (XML) |
| M:Terraria.Lighting.AddLight | `public static void AddLight(Vector2 position, float r, float g, float b)` (+ 4 sobrecargas) | sí (XML) |
| P:Terraria.Lighting.Mode | `public static LightMode Mode { get; set; }` | no (solo metadatos) |
| P:Terraria.Lighting.GlobalBrightness | `public static float GlobalBrightness { get; set; }` | no (solo metadatos) |
| P:Terraria.Lighting.NotRetro | `public static bool NotRetro { get; }` | no (solo metadatos) |
| P:Terraria.Lighting.UsingNewLighting | `public static bool UsingNewLighting { get; }` | no (solo metadatos) |
| M:Terraria.Lighting.GetColor | `public static Color GetColor(int x, int y, Color oldColor)` | sí (XML) |
| T:Terraria.Graphics.Light.LightMode | `enum LightMode { White = 0, Retro = 1, Trippy = 2, Color = 3 }` | no (solo metadatos) |
| T:Terraria.ModLoader.ModSceneEffect | `public abstract class ModSceneEffect : ModType` | sí (XML) |
| M:Terraria.ModLoader.ModSceneEffect.GetWeight | `public virtual float GetWeight(Player player)` | sí (XML) |
| M:Terraria.ModLoader.ModSceneEffect.IsSceneEffectActive | `public virtual bool IsSceneEffectActive(Player player)` | sí (XML) |
| M:Terraria.ModLoader.ModSceneEffect.SpecialVisuals | `public virtual void SpecialVisuals(Player player, bool isActive)` | sí (XML) |
| T:Terraria.ModLoader.SceneEffectPriority | `enum SceneEffectPriority { None, BiomeLow, BiomeMedium, BiomeHigh, Environment, Event, BossLow, BossMedium, BossHigh }` | sí (XML) |
| T:Terraria.Graphics.Effects.Filters | `public static class Filters { public static FilterManager Scene; }` | no (solo metadatos) |
| F:Terraria.Graphics.Effects.Filters.Scene | `public static FilterManager Scene` | no (solo metadatos) |
| T:Terraria.Graphics.Effects.EffectManager`1 | `public abstract class EffectManager<T>` | no (solo metadatos) |
| P:Terraria.Graphics.Effects.EffectManager`1.Item | `public T this[string key] { get; set; }` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.EffectManager`1.Bind | `public void Bind(string name, T effect)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.EffectManager`1.Activate | `public T Activate(string name, Vector2 position = default(Vector2), params object[] args)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.EffectManager`1.Deactivate | `public void Deactivate(string name, params object[] args)` | no (solo metadatos) |
| T:Terraria.Graphics.Effects.Filter | `public class Filter : GameEffect` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.Filter.#ctor | `public Filter(ScreenShaderData shader, EffectPriority priority = EffectPriority.VeryLow)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.Filter.Activate | `public virtual void Activate(Vector2 position, object[] args)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.Filter.Deactivate | `public virtual void Deactivate(object[] args)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.Filter.GetShader | `public ScreenShaderData GetShader()` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.Filter.IsActive | `public bool IsActive()` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.Filter.IsInUse | `public bool IsInUse()` | no (solo metadatos) |
| F:Terraria.Graphics.Effects.Filter.Active | `public bool Active` | no (solo metadatos) |
| F:Terraria.Graphics.Effects.GameEffect.Opacity | `public float Opacity` | no (solo metadatos) |
| T:Terraria.Graphics.Effects.EffectPriority | `enum EffectPriority { VeryLow = 0, Low = 1, Medium = 2, High = 3, VeryHigh = 4 }` | no (solo metadatos) |
| T:Terraria.Graphics.Effects.FilterManager | `public class FilterManager : EffectManager<Filter>` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.FilterManager.BeginCapture | `public void BeginCapture(RenderTarget2D screenTarget1, Color clearColor)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.FilterManager.EndCapture | `public void EndCapture(RenderTarget2D finalTexture, RenderTarget2D screenTarget1, RenderTarget2D screenTarget2, Color clearColor)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.FilterManager.CanCapture | `public bool CanCapture()` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.FilterManager.HasActiveFilter | `public bool HasActiveFilter()` | no (solo metadatos) |
| E:Terraria.Graphics.Effects.FilterManager.OnPostDraw | `public event Action OnPostDraw` | no (solo metadatos) |
| T:Terraria.Graphics.Shaders.ScreenShaderData | `public class ScreenShaderData : ShaderData` | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.#ctor | `ScreenShaderData(string passName)`; `ScreenShaderData(Asset<Effect> shader, string passName)` | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.UseIntensity | `public ScreenShaderData UseIntensity(float intensity)` | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.UseProgress | `public ScreenShaderData UseProgress(float progress)` | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.UseOpacity | `public ScreenShaderData UseOpacity(float opacity)` | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.UseColor | `public ScreenShaderData UseColor(Color color)` (+ 2 sobrecargas) | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.UseImage | `public ScreenShaderData UseImage(string path, int index = 0, SamplerState samplerState = null)` (+ 2 sobrecargas) | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.UseTargetPosition | `public ScreenShaderData UseTargetPosition(Vector2 position)` | no (solo metadatos) |
| M:Terraria.Graphics.Shaders.ScreenShaderData.Apply | `public virtual void Apply()` | no (solo metadatos) |
| T:Terraria.Graphics.Shaders.ShaderData | `public class ShaderData` | no (solo metadatos) |
| T:Terraria.Graphics.Effects.CustomSky | `public abstract class CustomSky : GameEffect` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.CustomSky.Activate | `public virtual void Activate(Vector2 position, params object[] args)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.CustomSky.Update | `public abstract void Update(GameTime gameTime)` | no (solo metadatos) |
| M:Terraria.Graphics.Effects.CustomSky.Draw | `public abstract void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth)` | no (solo metadatos) |
| T:Terraria.Graphics.Effects.SkyManager | `public class SkyManager : EffectManager<CustomSky>` (`public static SkyManager Instance`) | no (solo metadatos) |
| F:Terraria.Main.screenPosition | `public static Vector2 screenPosition` | sí (XML) |
| F:Terraria.Main.screenLastPosition | `public static Vector2 screenLastPosition` | no (solo metadatos) |
| F:Terraria.Main.GameZoomTarget | `public static float GameZoomTarget` | no (solo metadatos) |
| F:Terraria.Main.ForcedMinimumZoom | `public static float ForcedMinimumZoom` | no (solo metadatos) |
| F:Terraria.Main.GameViewMatrix | `public static SpriteViewMatrix GameViewMatrix` | no (solo metadatos) |
| F:Terraria.Main.instance | `public static Main instance` | no (solo metadatos) |
| F:Terraria.Main.CameraModifiers | `public CameraModifierStack CameraModifiers` | no (solo metadatos) |
| F:Terraria.Main.spriteBatch | `public static SpriteBatch spriteBatch` | no (solo metadatos) |
| F:Terraria.Main.Rasterizer | `public static RasterizerState Rasterizer` | no (solo metadatos) |
| P:Terraria.Main.DefaultSamplerState | `public static SamplerState DefaultSamplerState { get; }` | no (solo metadatos) |
| P:Terraria.Main.Transform | `public static Matrix Transform { get; }` | no (solo metadatos) |
| P:Terraria.Main.ScreenSize | `public static Point ScreenSize { get; }` | no (solo metadatos) |
| P:Terraria.Main.GameUpdateCount | `public static uint GameUpdateCount { get; }` | sí (XML) |
| F:Terraria.Main.GlobalTimeWrappedHourly | `public static float GlobalTimeWrappedHourly` | no (solo metadatos) |
| F:Terraria.Main.dedServ | `public static bool dedServ` | sí (XML) |
| F:Terraria.Main.netMode | `public static int netMode` | sí (XML) |
| F:Terraria.Main.combatText | `public static CombatText[] combatText` | no (solo metadatos) |
| M:Terraria.Main.SetCameraLerp | `public static void SetCameraLerp(float lerp, int time)` | no (solo metadatos) |
| T:Terraria.Graphics.SpriteViewMatrix | `public class SpriteViewMatrix` | no (solo metadatos) |
| P:Terraria.Graphics.SpriteViewMatrix.Zoom | `public Vector2 Zoom { get; set; }` | no (solo metadatos) |
| P:Terraria.Graphics.SpriteViewMatrix.TransformationMatrix | `public Matrix TransformationMatrix { get; }` | no (solo metadatos) |
| T:Terraria.Graphics.CameraModifiers.CameraModifierStack | `public class CameraModifierStack` | no (solo metadatos) |
| M:Terraria.Graphics.CameraModifiers.CameraModifierStack.Add | `public void Add(ICameraModifier modifier)` | no (solo metadatos) |
| M:Terraria.Graphics.CameraModifiers.CameraModifierStack.ApplyTo | `public void ApplyTo(ref Vector2 cameraPosition)` | no (solo metadatos) |
| T:Terraria.Graphics.CameraModifiers.ICameraModifier | `public interface ICameraModifier` | no (solo metadatos) |
| P:Terraria.Graphics.CameraModifiers.ICameraModifier.UniqueIdentity | `string UniqueIdentity { get; }` | sí (XML) |
| P:Terraria.Graphics.CameraModifiers.ICameraModifier.Finished | `bool Finished { get; }` | no (solo metadatos) |
| M:Terraria.Graphics.CameraModifiers.ICameraModifier.Update | `void Update(ref CameraInfo cameraPosition)` | no (solo metadatos) |
| T:Terraria.Graphics.CameraModifiers.CameraInfo | `public struct CameraInfo { Vector2 CameraPosition; Vector2 OriginalCameraCenter; Vector2 OriginalCameraPosition; }` | no (solo metadatos) |
| T:Terraria.Graphics.CameraModifiers.PunchCameraModifier | `public class PunchCameraModifier : ICameraModifier` | no (solo metadatos) |
| M:Terraria.Graphics.CameraModifiers.PunchCameraModifier.#ctor | `PunchCameraModifier(Vector2 startPosition, Vector2 direction, float strength, float vibrationCyclesPerSecond, int frames, float distanceFalloff = -1f, string uniqueIdentity = null)` | no (solo metadatos) |
| T:Terraria.ModLoader.ModSystem | `public abstract class ModSystem : ModType` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.ModifyScreenPosition | `public virtual void ModifyScreenPosition()` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.ModifyTransformMatrix | `public virtual void ModifyTransformMatrix(ref SpriteViewMatrix Transform)` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.ModifyLightingBrightness | `public virtual void ModifyLightingBrightness(ref float scale)` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.ModifySunLightColor | `public virtual void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.PostDrawTiles | `public virtual void PostDrawTiles()` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.PostDrawInterface | `public virtual void PostDrawInterface(SpriteBatch spriteBatch)` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.ModifyInterfaceLayers | `public virtual void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.PreUpdateEntities | `public virtual void PreUpdateEntities()` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.PostUpdateEverything | `public virtual void PostUpdateEverything()` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.OnModLoad | `public virtual void OnModLoad()` | sí (XML) |
| M:Terraria.ModLoader.ModSystem.OnModUnload | `public virtual void OnModUnload()` | sí (XML) |
| T:Terraria.Cinematics.CinematicManager | `public class CinematicManager { public static CinematicManager Instance; PlayFilm(Film); StopAll(); Update(GameTime) }` | no (solo metadatos) |
| T:Terraria.Cinematics.Film | `public class Film` (`Frame`, `FrameCount`, `IsActive`, `AddSequence`, `AppendSequence`, `OnUpdate`, `OnBegin`, `OnEnd`) | no (solo metadatos) |
| T:Terraria.Cinematics.FrameEvent | `public delegate void FrameEvent(FrameEventData evt)` [DEC: Terraria.Cinematics/FrameEvent.cs:3] | no (solo metadatos) |

### A.4 Partículas, texto, jugador y sonido

| Clave | Firma | XML |
|---|---|---|
| T:Terraria.ModLoader.ModDust | `public abstract class ModDust : ModTexturedType` | sí (XML) |
| P:Terraria.ModLoader.ModDust.UpdateType | `public int UpdateType { get; set; }` | sí (XML) |
| P:Terraria.ModLoader.ModDust.Texture2D | `public Asset<Texture2D> Texture2D { get; private set; }` | sí (XML) |
| M:Terraria.ModLoader.ModDust.SetStaticDefaults | `public virtual void SetStaticDefaults()` | sí (XML) |
| M:Terraria.ModLoader.ModDust.OnSpawn | `public virtual void OnSpawn(Dust dust)` | sí (XML) |
| M:Terraria.ModLoader.ModDust.Update | `public virtual bool Update(Dust dust)` | sí (XML) |
| M:Terraria.ModLoader.ModDust.MidUpdate | `public virtual bool MidUpdate(Dust dust)` | sí (XML) |
| M:Terraria.ModLoader.ModDust.PreDraw | `public virtual bool PreDraw(Dust dust)` | sí (XML) |
| M:Terraria.ModLoader.ModDust.GetAlpha | `public virtual Color? GetAlpha(Dust dust, Color lightColor)` | sí (XML) |
| M:Terraria.Dust.NewDust | `public static int NewDust(Vector2 Position, int Width, int Height, int Type, float SpeedX = 0f, float SpeedY = 0f, int Alpha = 0, Color newColor = default(Color), float Scale = 1f)` | sí (XML) |
| M:Terraria.Dust.NewDustDirect | `public static Dust NewDustDirect(Vector2 Position, int Width, int Height, int Type, float SpeedX = 0f, float SpeedY = 0f, int Alpha = 0, Color newColor = default(Color), float Scale = 1f)` | sí (XML) |
| M:Terraria.Dust.NewDustPerfect | `public static Dust NewDustPerfect(Vector2 Position, int Type, Vector2? Velocity = null, int Alpha = 0, Color newColor = default(Color), float Scale = 1f)` | sí (XML) |
| T:Terraria.GameContent.Drawing.ParticleOrchestrator | `public static class ParticleOrchestrator` | no (solo metadatos) |
| M:Terraria.GameContent.Drawing.ParticleOrchestrator.RequestParticleSpawn | `public static void RequestParticleSpawn(bool clientOnly, ParticleOrchestraType type, ParticleOrchestraSettings settings, int? overrideInvokingPlayerIndex = null)` | no (solo metadatos) |
| M:Terraria.GameContent.Drawing.ParticleOrchestrator.BroadcastParticleSpawn | `public static void BroadcastParticleSpawn(ParticleOrchestraType type, ParticleOrchestraSettings settings)` | no (solo metadatos) |
| M:Terraria.GameContent.Drawing.ParticleOrchestrator.SpawnParticlesDirect | `public static void SpawnParticlesDirect(ParticleOrchestraType type, ParticleOrchestraSettings settings)` | no (solo metadatos) |
| T:Terraria.GameContent.Drawing.ParticleOrchestraType | enum cerrado (34 constantes vanilla) | no (solo metadatos) |
| T:Terraria.GameContent.Drawing.ParticleOrchestraSettings | `struct` con campos `Vector2 PositionInWorld`, `Vector2 MovementVector`, `int UniqueInfoPiece`, `byte IndexOfPlayerWhoInvokedThis`; `const int SerializationSize = 21` [DEC: Terraria.GameContent.Drawing/ParticleOrchestraSettings.cs:6-16] | no (solo metadatos) |
| T:Terraria.CombatText | `public class CombatText` | sí (XML) |
| M:Terraria.CombatText.NewText | `public static int NewText(Rectangle location, Color color, string text, bool dramatic = false, bool dot = false)` (+ sobrecarga con `int amount`) | no (solo metadatos) |
| M:Terraria.CombatText.UpdateCombatText | `public static void UpdateCombatText()` | no (solo metadatos) |
| M:Terraria.Utils.DrawLine | `public static void DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color colorStart, Color colorEnd, float width)` (+ 2 sobrecargas) | no (solo metadatos) |
| M:Terraria.Utils.DrawBorderString | `public static Vector2 DrawBorderString(SpriteBatch sb, string text, Vector2 pos, Color color, float scale = 1f, float anchorx = 0f, float anchory = 0f, int maxCharactersDisplayed = -1)` | no (solo metadatos) |
| M:Terraria.Utils.Remap | `public static float Remap(float fromValue, float fromMin, float fromMax, float toMin, float toMax, bool clamped = true)` [DEC: Terraria/Utils.cs:274] | sí (XML) |
| F:Terraria.Player.frozen | `public bool frozen` | no (solo metadatos) |
| F:Terraria.Player.stoned | `public bool stoned` | no (solo metadatos) |
| F:Terraria.Player.webbed | `public bool webbed` | no (solo metadatos) |
| F:Terraria.Player.ghost | `public bool ghost` | no (solo metadatos) |
| F:Terraria.Player.dead | `public bool dead` | sí (XML) |
| F:Terraria.Player.itemAnimation | `public int itemAnimation` | sí (XML) |
| F:Terraria.Player.itemTime | `public int itemTime` | sí (XML) |
| M:Terraria.Player.SetDummyItemTime | `public void SetDummyItemTime(int frames)` | sí (XML) |
| M:Terraria.ModLoader.ModPlayer.PreUpdate | `public virtual void PreUpdate()` | sí (XML) |
| M:Terraria.ModLoader.ModPlayer.PostUpdate | `public virtual void PostUpdate()` | sí (XML) |
| M:Terraria.ModLoader.ModPlayer.PostUpdateMiscEffects | `public virtual void PostUpdateMiscEffects()` | sí (XML) |
| M:Terraria.ModLoader.ModPlayer.ProcessTriggers | `public virtual void ProcessTriggers(TriggersSet triggersSet)` | sí (XML) |
| M:Terraria.ModLoader.ModPlayer.UpdateDead | `public virtual void UpdateDead()` | sí (XML) |
| T:Terraria.Audio.SoundStyle | `public struct SoundStyle : IEquatable<SoundStyle>` | sí (XML) |
| M:Terraria.Audio.SoundStyle.#ctor | `SoundStyle(string soundPath, SoundType type = SoundType.Sound)` (+ 4 sobrecargas) | no (solo metadatos) |
| P:Terraria.Audio.SoundStyle.Volume | `public float Volume { get; set; }` | sí (XML) |
| P:Terraria.Audio.SoundStyle.Pitch | `public float Pitch { get; set; }` | sí (XML) |
| P:Terraria.Audio.SoundStyle.PitchVariance | `public float PitchVariance { get; set; }` | sí (XML) |
| P:Terraria.Audio.SoundStyle.MaxInstances | `public int MaxInstances { get; set; }` | sí (XML) |
| P:Terraria.Audio.SoundStyle.IsLooped | `public bool IsLooped { get; set; }` | sí (XML) |
| P:Terraria.Audio.SoundStyle.SoundLimitBehavior | `public SoundLimitBehavior SoundLimitBehavior { get; set; }` | sí (XML) |
| P:Terraria.Audio.SoundStyle.PauseBehavior | `public PauseBehavior PauseBehavior { get; set; }` | sí (XML) |
| M:Terraria.Audio.SoundStyle.WithPitchOffset | `public SoundStyle WithPitchOffset(float offset)` | no (solo metadatos) |
| M:Terraria.Audio.SoundStyle.WithVolumeScale | `public SoundStyle WithVolumeScale(float scale)` | no (solo metadatos) |
| M:Terraria.Audio.SoundStyle.WithPitchVariance | `public SoundStyle WithPitchVariance(float pitchVariance)` | no (solo metadatos) |
| M:Terraria.Audio.SoundEngine.PlaySound | `public static SlotId PlaySound(in SoundStyle style, Vector2? position = null, SoundUpdateCallback updateCallback = null)` | sí (XML) |
| M:Terraria.Audio.SoundEngine.TryGetActiveSound | `public static bool TryGetActiveSound(SlotId slotId, out ActiveSound result)` | sí (XML) |
| M:Terraria.Audio.SoundEngine.FindActiveSound | `public static ActiveSound FindActiveSound(in SoundStyle style)` | no (solo metadatos) |
| P:Terraria.Audio.SoundEngine.IsAudioSupported | `public static bool IsAudioSupported { get; }` | no (solo metadatos) |
| F:Terraria.Audio.SoundEngine.SoundPlayer | `public static SoundPlayer SoundPlayer` | no (solo metadatos) |
| M:Terraria.Audio.SoundPlayer.StopAll | `public void StopAll(in SoundStyle style)` (+ sobrecarga con variante) | sí (XML) |
| T:Terraria.Audio.ActiveSound | `public class ActiveSound` | no (solo metadatos) |
| M:Terraria.Audio.ActiveSound.#ctor | `ActiveSound(SoundStyle style, Vector2? position = null, SoundUpdateCallback updateCallback = null)` | no (solo metadatos) |
| F:Terraria.Audio.ActiveSound.Position | `public Vector2? Position` | no (solo metadatos) |
| F:Terraria.Audio.ActiveSound.Volume | `public float Volume` | no (solo metadatos) |
| F:Terraria.Audio.ActiveSound.Pitch | `public float Pitch` | no (solo metadatos) |
| P:Terraria.Audio.ActiveSound.IsPlaying | `public bool IsPlaying { get; }` | no (solo metadatos) |
| M:Terraria.Audio.ActiveSound.Stop | `public void Stop()` | no (solo metadatos) |
| M:Terraria.Audio.ActiveSound.Pause | `public void Pause()` | no (solo metadatos) |
| M:Terraria.Audio.ActiveSound.Resume | `public void Resume()` | no (solo metadatos) |
| T:Terraria.Audio.SoundUpdateCallback | `public delegate bool SoundUpdateCallback(ActiveSound soundInstance)` | sí (XML) |
| M:Terraria.Audio.ProjectileAudioTracker.#ctor | `ProjectileAudioTracker(Projectile proj)` | no (solo metadatos) |
| M:Terraria.Audio.ProjectileAudioTracker.IsActiveAndInGame | `public bool IsActiveAndInGame()` | no (solo metadatos) |
| T:Terraria.Audio.SoundLimitBehavior | `enum SoundLimitBehavior { IgnoreNew = 0, ReplaceOldest = 1 }` | sí (XML) |
| T:Terraria.Audio.PauseBehavior | `enum PauseBehavior { KeepPlaying = 0, PauseWithGame = 1, StopWhenGamePaused = 2 }` | sí (XML) |
| T:Terraria.Audio.SoundType | `enum SoundType { Sound = 0, Ambient = 1, Music = 2 }` | no (solo metadatos) |

### Apéndice B: firmas verificadas de `FNA.dll` (no están en `tModLoader.xml`)

Todas leídas del código descompilado de `/tmp/tml/Libraries/FNA/1.0.0/FNA.dll` **[DEC]**; no llevan documentación XML propia.

| Tipo | Firma |
|---|---|
| `SpriteBatch.Begin` | `Begin()` · `Begin(SpriteSortMode sortMode, BlendState blendState)` · `Begin(SpriteSortMode sortMode, BlendState blendState, SamplerState samplerState, DepthStencilState depthStencilState, RasterizerState rasterizerState)` · `Begin(…, Effect effect)` · `Begin(SpriteSortMode sortMode, BlendState blendState, SamplerState samplerState, DepthStencilState depthStencilState, RasterizerState rasterizerState, Effect effect, Matrix transformMatrix)` |
| `SpriteBatch.End` | `public void End()` |
| `SpriteBatch.Draw` | 7 sobrecargas (apartado 3.5) |
| `SpriteBatch.DrawString` | `DrawString(SpriteFont spriteFont, string text, Vector2 position, Color color)` (+ 5 sobrecargas) |
| `BlendState` | `static readonly BlendState Additive, AlphaBlend, NonPremultiplied, Opaque`; propiedades `ColorSourceBlend`, `ColorDestinationBlend`, `ColorBlendFunction`, `AlphaSourceBlend`, `AlphaDestinationBlend`, `AlphaBlendFunction`, `BlendFactor`, `ColorWriteChannels` |
| `SpriteSortMode` | `Deferred = 0, Immediate = 1, Texture = 2, BackToFront = 3, FrontToBack = 4` |
| `SpriteEffects` | `None = 0, FlipHorizontally = 1, FlipVertically = 2` |
| `DepthStencilState` | `static readonly Default, DepthRead, None` |
| `GraphicsDevice` | `public void SetRenderTarget(RenderTarget2D renderTarget)`; sin `MaxTextureSize` visible en el volcado |
| `Texture2D` | `Texture2D(GraphicsDevice graphicsDevice, int width, int height)` · `Texture2D(GraphicsDevice graphicsDevice, int width, int height, bool mipMap, SurfaceFormat format)` |
| `VertexPositionColor` | `VertexPositionColor(Vector3 position, Color color)` |
| `VertexPositionColorTexture` | `VertexPositionColorTexture(Vector3 position, Color color, Vector2 textureCoordinate)` |
| `VertexBuffer` / `DynamicVertexBuffer` | `(GraphicsDevice graphicsDevice, VertexDeclaration vertexDeclaration, int vertexCount, BufferUsage bufferUsage)` · `(GraphicsDevice graphicsDevice, Type type, int vertexCount, BufferUsage bufferUsage)` |
| `BasicEffect` | `Matrix World`, `Matrix View`, `Matrix Projection`, `float Alpha`, `bool TextureEnabled`, `Texture2D Texture`, `bool VertexColorEnabled`, `EffectTechnique CurrentTechnique` |
| `Effect` | `EffectTechnique CurrentTechnique`, `EffectParameterCollection Parameters`, `EffectTechniqueCollection Techniques` |
| `EffectPass` | `public void Apply()` |
| `PresentationParameters` | `BackBufferWidth`, `BackBufferHeight`, `BackBufferFormat`, `DepthStencilFormat`, `IsFullScreen`, `MultiSampleCount`, `PresentationInterval`, `DisplayOrientation`, `RenderTargetUsage`, `Rectangle Bounds` |

---

## 7. Fuentes

**Locales (solo lectura):**
- `/tmp/tml/tModLoader.xml` — documentación XML de `tModLoader.dll` 2026.09.3.1 (4981 entradas `<member>`).
- `/tmp/tml/tModLoader.dll`, `/tmp/tml/Libraries/FNA/1.0.0/FNA.dll`, `/tmp/tml/Libraries/ReLogic/1.0.0/ReLogic.dll` — metadatos leídos con dnfile 0.18 y código descompilado con ilspycmd 9.1 (volcado guardado en `/home/z/my-project/logs/decomp_v6210/`). Archivos citidos: `Terraria/Main.cs` (líneas 23437, 4452, 46162, 46464, 80672, 80698, 81808-81810), `Terraria/NPC.cs` (672, 674, 1213, 108382), `Terraria/Player.cs`, `Terraria/Dust.cs`, `Terraria/Utils.cs`, `Terraria.Audio/SoundEngine.cs`, `Terraria.Graphics.Effects/{EffectManager,FilterManager,Filter}.cs`, `Terraria.Graphics.Shaders/{ScreenShaderData,ShaderData}.cs`, `Terraria.Graphics.CameraModifiers/{PunchCameraModifier,CameraModifierStack}.cs`, `Terraria.Graphics/VertexStrip.cs`, `Terraria.GameContent.Drawing/ParticleOrchestrator.cs`, `Terraria.Initializers/{ScreenEffectInitializer,AssetInitializer}.cs`, `Terraria.ModLoader/{ModNPC,ModProjectile,ModDust,ModPlayer,ModSystem}.cs`, `Terraria.ModLoader.Assets/FxcReader.cs`.
- `/tmp/tml/tMLMod.targets` (línea 41: `AdditionalFiles Include="**/*.fx"`; línea 58-59: target `BuildMod`).
- Repositorio `/home/z/my-project/mod/Aethon-Mod-Terraria/`: `AethonMod/AethonMod.csproj`, `AethonMod/build.txt`, `COMPILACION.md`, `EFECTOS-Y-LIBRERIAS.md`, `tools/compila_postprocess_v6195.sh`, `AethonMod/Content/VFX/*`, `AethonMod/Content/Coreografia/*`, `AethonMod/Content/Effects/*`, `AethonMod/Content/NPCs/AethonSellado.cs`, `AethonMod/Content/Projectiles/*`.

**Web (páginas abiertas durante la investigación):**
- https://github.com/tModLoader/tModLoader/tree/stable/ExampleMod/Content/Projectiles — listado de archivos (comprobación de que no hay ejemplo de estela y de los `_Glow` oficiales).
- https://raw.githubusercontent.com/tModLoader/tModLoader/stable/ExampleMod/Content/Projectiles/ActiveSoundShowcaseProjectile.cs — ejemplo oficial de sonido en loop y `ProjectileAudioTracker` (citado en 3.10).
- La página `https://docs.tmodloader.net/docs/advanced/Effects-and-Particles.html` devolvió **404**: no se cita nada de ella. La página de wiki `https://github.com/tModLoader/tModLoader/wiki/Basic-Sounds` que menciona el ejemplo **no fue abierta**.
- Nota: la rama `stable` de GitHub puede llevar código que DIFIERE de la instalación 2026.09.3.1; las firmas de este dossier salen siempre de la DLL instalada, no de la web.

