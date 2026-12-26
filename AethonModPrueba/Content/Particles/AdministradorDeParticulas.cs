using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Effects;

namespace AethonModPrueba.Content.SistemaDeParticulas
{
    /// <summary>
    /// AdministradorDeParticulas — orquestador central del sistema de partículas.
    /// Mantiene un buffer pre-asignado, actualiza todas las partículas cada frame,
    /// y las renderiza con batching por blend mode y frustum culling.
    ///
    /// Secciones 14 (orquestador), 16 (culling), 19.1 (ModSystem) y 12 (components).
    ///
    /// Los componentes se ejecutan inline con chequeos de bitmask en lugar del
    /// patrón IParticleComponent + diccionario: es más rápido
    /// y evita las trampas de structs-copia (sección 11.2).
    ///
    /// Componentes implementados:
    ///   Gravity    — UserData0 = gravedad (default 0.2)
    ///   FadeOut    — alpha decae en la segunda mitad de la vida (base PackedStartColor)
    ///   FadeIn     — alpha sube durante los primeros UserData0 ticks (default 10)
    ///   ScaleDown  — escala decae linealmente hacia 0 (base UserData1/UserData2)
    ///   ScaleUp    — escala crece linealmente desde 0 hasta UserData1/UserData2
    ///   ColorShift — interpola PackedStartColor → PackedEndColor durante la vida
    ///   PullTo     — v5.90 — aceleración hacia un PUNTO fijo (materia absorbida):
    ///                UserData0/1 = centro XY, UserData3 = fuerza (default 0.08);
    ///                la partícula MUERE al llegar al centro (absorbida)
    ///   Homing     — persigue un NPC: UserData0 = whoAmI (≤0 = NPC más cercano),
    ///                UserData3 = fuerza (default 0.1)
    ///   Orbit      — orbita un centro: UserData0/1 = centro XY, UserData2 = velocidad
    ///                angular (rad/tick, default 0.05), UserData3 = radio (0 = deriva
    ///                de la posición de spawn). La rotación avanza con RotationSpeed
    ///                para mantener estelas alineadas tangencialmente.
    ///   EmitLight  — emite luz del color de la partícula; la intensidad deriva de
    ///                la escala (no usa UserData → combinable con cualquier componente)
    /// </summary>
    public class AdministradorDeParticulas : ModSystem
    {
        private const int DEFAULT_CAPACITY = 4000;

        private static BuferDeParticulas _buffer;

        /// <summary>
        /// v5.88 — Texturas como Asset&lt;Texture2D&gt; (resolución DIFERIDA):
        /// antes se llamaba .Value al registrarlas durante la carga del mod y
        /// tML avisaba "AethonModPrueba spent 61ms blocking on asset loading" (los
        /// .Value bloquean la fase async de carga). Ahora solo se guarda el
        /// Asset y la textura se resuelve al dibujar, ya en juego (para
        /// entonces la carga de fondo terminó y .Value es instantáneo).
        /// </summary>
        private static Asset<Texture2D>[] _textures;
        private static int _textureCount;

        public static int ActiveCount => _buffer?.ActiveCount ?? 0;
        public static int Capacity => _buffer?.Capacity ?? 0;

        /// <summary>
        /// v5.91 — multiplicador GLOBAL de la fuerza PullTo. Lo impulsa el
        /// agujero negro durante su secuencia de muerte (crecimiento →
        /// evaporación): la materia absorbida ACELERA hacia el centro justo
        /// antes de la explosión final (hasta ×6 en el instante de explotar).
        /// 1f = sin boost (comportamiento v5.90). El agujero lo resetea a 1f
        /// en su OnKill — la librería nunca queda acelerada "colgada".
        /// </summary>
        public static float PullToGlobalBoost { get; set; } = 1f;

        public override void OnModLoad()
        {
            if (Terraria.ID.NetmodeID.Server == Main.netMode) return;
            _buffer = new BuferDeParticulas(DEFAULT_CAPACITY);
            _textures = new Asset<Texture2D>[64];
            _textureCount = 0;

            // Registrar texturas built-in (IDs = constantes de TexturaDeParticula)
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/ResplandorSuave");     // ID 0
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/Estela");         // ID 1
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/Estrella");          // ID 2
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/Tajo");         // ID 3
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/Vortice");        // ID 4
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/Anillo");          // ID 5
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/Creciente");      // ID 6
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/Ruido");         // ID 7
            RegisterTexture("AethonModPrueba/Content/Effects/OrbeDeResplandor");                  // ID 8
            RegisterTexture("AethonModPrueba/Content/Effects/DestelloDeEstrella");              // ID 9
            RegisterTexture("AethonModPrueba/Content/Effects/EstelaDeResplandor");                // ID 10
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/EstallidoDeNova");    // ID 11 — v6.50.17: el destello de gradiente suave
            RegisterTexture("AethonModPrueba/Content/Effects/Procedural/DestelloFinal"); // ID 12 — v6.50.27: el destello de rayos estelares (la cruz de 8 brazos)
        }

        public override void Unload()
        {
            _buffer = null;
            _textures = null;
            _textureCount = 0;
            // v6.50.2 — FIX: el boost global también se suelta — un agujero
            // muerto SIN Kill (descarga del mod con el mundo abierto)
            // dejaba PullToGlobalBoost clavado en 6× para el próximo mundo.
            PullToGlobalBoost = 1f;
        }

        /// <summary>
        /// v6.50.2 — FIX (cambio de mundo): las partículas del mundo viejo
        /// sobrevivían ~1,25 s (75 ticks a 60 fps de vida media) tras la
        /// puerta, orbitando coordenadas que ya no existen. El buffer muere
        /// con su mundo — y el boost del PullTo muere con el agujero que lo
        /// disparó (un mundo NUEVO no puede heredar una succión ×6).
        /// </summary>
        public override void OnWorldUnload()
        {
            Clear();
            // v6.50.2 — FIX: mismo reset que Unload — el OnKill del agujero
            // no corre en la salida de mundo.
            PullToGlobalBoost = 1f;
        }

        /// <summary>
        /// Registra una textura y devuelve su ID. v5.88: guarda el Asset SIN
        /// resolver .Value (la carga async continúa en background; ver comentario
        /// del campo _textures).
        /// </summary>
        public static ushort RegisterTexture(string path)
        {
            if (_textures == null || _textureCount >= _textures.Length) return 0;
            try
            {
                _textures[_textureCount] = ModContent.Request<Texture2D>(path);
                return (ushort)(_textureCount++);
            }
            catch
            {
                // v5.78: si la textura no existe, no crashear el mod
                return 0;
            }
        }

        /// <summary>Helper para empaquetar Color a uint.</summary>
        public static uint PackColor(Color c) =>
            (uint)c.R | ((uint)c.G << 8) | ((uint)c.B << 16) | ((uint)c.A << 24);

        /// <summary>Helper para desempaquetar uint a Color.</summary>
        public static Color UnpackColor(uint packed) => new Color(
            (byte)(packed & 0xFF),
            (byte)((packed >> 8) & 0xFF),
            (byte)((packed >> 16) & 0xFF),
            (byte)((packed >> 24) & 0xFF));

        /// <summary>
        /// Spawnea una partícula en el mundo. Rellena automáticamente los valores
        /// base de los componentes si el caller no los configuró:
        ///   - FadeOut/FadeIn/ColorShift → PackedStartColor = PackedColor
        ///   - ScaleDown/ScaleUp → UserData1/UserData2 = escala actual
        /// </summary>
        public static void Spawn(DatosDeParticula data)
        {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) return;
            if (_buffer == null) return;

            // Base de color para los fades y el color shift
            if ((data.HasComponent(MarcaDeComponente.FadeOut) ||
                 data.HasComponent(MarcaDeComponente.FadeIn) ||
                 data.HasComponent(MarcaDeComponente.ColorShift)) &&
                data.PackedStartColor == 0)
            {
                data.PackedStartColor = data.PackedColor;
            }

            // ColorShift sin color final: no hay shift
            if (data.HasComponent(MarcaDeComponente.ColorShift) && data.PackedEndColor == 0)
                data.PackedEndColor = data.PackedColor;

            // Base de escala para las animaciones de tamaño
            if (data.HasComponent(MarcaDeComponente.ScaleDown))
            {
                if (data.UserData1 == 0) data.UserData1 = data.Scale.X;
                if (data.UserData2 == 0) data.UserData2 = data.Scale.Y;
            }
            if (data.HasComponent(MarcaDeComponente.ScaleUp))
            {
                // UserData1/2 = escala FINAL; la partícula crece desde 0 hasta ella
                if (data.UserData1 == 0) data.UserData1 = data.Scale.X;
                if (data.UserData2 == 0) data.UserData2 = data.Scale.Y;
            }

            // Orbit sin velocidad angular: default 0.05 rad/tick
            if (data.HasComponent(MarcaDeComponente.Orbit) && data.UserData2 == 0)
                data.UserData2 = 0.05f;

            _buffer.TrySpawn(data);
        }

        /// <summary>
        /// API genérica de spawn por forma: spawnea `count`
        /// copias del template posicionadas aleatoriamente según la shape, centradas
        /// en `center`.
        /// </summary>
        public static void SpawnShape(Vector2 center, DescriptorDeForma shape, int count, DatosDeParticula template)
        {
            for (int i = 0; i < count; i++)
            {
                DatosDeParticula p = template;
                p.Position = center + shape.GenerateRandomPoint();
                Spawn(p);
            }
        }

        /// <summary>Limpiador para tests / debug: desactiva todas las partículas.</summary>
        public static void Clear() => _buffer?.Clear();

        // ------------------------------------------------------------------
        //  UPDATE — iteración sobre el buffer con componentes inline
        // ------------------------------------------------------------------

        public override void PreUpdateDusts()
        {
            if (Terraria.ID.NetmodeID.Server == Main.netMode || _buffer == null) return;

            var particles = _buffer.RawData;
            for (int i = 0; i < _buffer.Capacity; i++)
            {
                ref DatosDeParticula p = ref particles[i];
                if (!p.IsActive) continue;

                // === COMPONENTES DE COMPORTAMIENTO (modifican velocidad/posición) ===

                // Component: Gravity
                if (p.HasComponent(MarcaDeComponente.Gravity))
                    p.Velocity.Y += p.UserData0 != 0 ? p.UserData0 : 0.2f;

                // Component: Homing — persigue un NPC
                if (p.HasComponent(MarcaDeComponente.Homing))
                {
                    NPC target = FindHomingTarget(ref p);
                    if (target != null)
                    {
                        float strength = p.UserData3 != 0 ? p.UserData3 : 0.1f;
                        Vector2 toTarget = target.Center - p.Position;
                        float speed = p.Velocity.Length();
                        if (speed > 0.01f && toTarget.LengthSquared() > 1f)
                        {
                            toTarget.Normalize();
                            p.Velocity = Vector2.Lerp(p.Velocity, toTarget * speed, strength);
                        }
                    }
                }

                // Component: PullTo — v5.90 — aceleración hacia un PUNTO fijo
                // (materia absorbida por el agujero negro): con velocidad
                // inicial tangencial la partícula cae en espiral cada vez más
                // rápida y MUERE al llegar al centro (devorada por el horizonte).
                // v5.91 — la fuerza se multiplica por PullToGlobalBoost: el
                // agujero la dispara durante su secuencia de muerte para que
                // la materia ABSORBIDA SE ACELERE hacia el centro en el momento
                // de explotar (petición explícita del usuario).
                if (p.HasComponent(MarcaDeComponente.PullTo) &&
                    (p.UserData0 != 0f || p.UserData1 != 0f))
                {
                    Vector2 pullCenter = new Vector2(p.UserData0, p.UserData1);
                    Vector2 toCenter = pullCenter - p.Position;
                    float dist = toCenter.Length();
                    if (dist < 10f)
                    {
                        // Absorbida: la materia cruzó el horizonte de sucesos.
                        _buffer.Kill(i);
                        continue;
                    }
                    if (dist > 0.001f)
                    {
                        float pullStrength = (p.UserData3 != 0 ? p.UserData3 : 0.08f) * PullToGlobalBoost;
                        p.Velocity += toCenter / dist * pullStrength;
                    }
                }

                // Component: Orbit — orbita un centro (stateless: el ángulo se deriva
                // de la posición actual; la rotación avanza con RotationSpeed para
                // que las estelas alineadas tangencialmente lo sigan estando)
                bool orbited = false;
                if (p.HasComponent(MarcaDeComponente.Orbit) &&
                    (p.UserData0 != 0f || p.UserData1 != 0f))
                {
                    Vector2 center = new Vector2(p.UserData0, p.UserData1);
                    float angVel = p.UserData2;
                    float radius = p.UserData3;
                    Vector2 offset = p.Position - center;
                    if (radius <= 0f)
                    {
                        radius = offset.Length();
                        p.UserData3 = radius; // fija el radio en el primer tick
                    }
                    float angle = (float)Math.Atan2(offset.Y, offset.X);
                    angle += angVel;
                    p.Position = center + new Vector2(
                        (float)Math.Cos(angle) * radius,
                        (float)Math.Sin(angle) * radius);
                    orbited = true;
                }

                // Movimiento base (si Orbit no fijó la posición directamente)
                if (!orbited)
                    p.Position += p.Velocity;

                // Rotación
                p.Rotation += p.RotationSpeed;

                // === COMPONENTES VISUALES (modifican color/escala) ===

                // Component: ColorShift — interpola StartColor → EndColor (t: 0→1 durante la vida)
                if (p.HasComponent(MarcaDeComponente.ColorShift))
                {
                    float t = 1f - p.LifeProgress;
                    Color start = UnpackColor(p.PackedStartColor);
                    Color end = UnpackColor(p.PackedEndColor);
                    p.PackedColor = PackColor(Color.Lerp(start, end, t));
                }

                // Component: FadeIn — sube el alpha durante los primeros UserData0 ticks
                if (p.HasComponent(MarcaDeComponente.FadeIn))
                {
                    float fadeInTicks = p.UserData0 != 0 ? p.UserData0 : 10f;
                    float age = p.Duration - p.TimeLeft;
                    if (age < fadeInTicks)
                    {
                        float amount = age / fadeInTicks; // 0 -> 1
                        byte startAlpha = (byte)(p.PackedStartColor >> 24);
                        byte newAlpha = (byte)(startAlpha * amount);
                        p.PackedColor = (p.PackedColor & 0x00FFFFFF) | ((uint)newAlpha << 24);
                    }
                }

                // Component: FadeOut — decae el alpha en la segunda mitad de la vida
                // v5.74: usa PackedStartColor como alpha base (no el alpha actual
                // que decae exponencialmente cada frame)
                if (p.HasComponent(MarcaDeComponente.FadeOut))
                {
                    float progress = p.LifeProgress;
                    if (progress < 0.5f)
                    {
                        float fadeAmount = progress / 0.5f; // 1 -> 0
                        byte startAlpha = (byte)(p.PackedStartColor >> 24);
                        byte newAlpha = (byte)(startAlpha * fadeAmount);
                        p.PackedColor = (p.PackedColor & 0x00FFFFFF) | ((uint)newAlpha << 24);
                    }
                }

                // Component: ScaleDown — encoge hacia 0 (base UserData1/UserData2)
                if (p.HasComponent(MarcaDeComponente.ScaleDown))
                {
                    float progress = p.LifeProgress;
                    float startX = p.UserData1 != 0 ? p.UserData1 : 1f;
                    float startY = p.UserData2 != 0 ? p.UserData2 : 1f;
                    p.Scale.X = startX * progress;
                    p.Scale.Y = startY * progress;
                }

                // Component: ScaleUp — crece desde 0 hasta UserData1/UserData2
                // (ideal para anillos de shockwave expansivos)
                if (p.HasComponent(MarcaDeComponente.ScaleUp))
                {
                    float t = 1f - p.LifeProgress; // 0 -> 1 durante la vida
                    float endX = p.UserData1 != 0 ? p.UserData1 : 1f;
                    float endY = p.UserData2 != 0 ? p.UserData2 : 1f;
                    p.Scale.X = endX * t;
                    p.Scale.Y = endY * t;
                }

                // Component: EmitLight — la partícula ilumina su entorno.
                // Intensidad derivada de la escala (sin UserData: combinable con
                // FadeIn, Orbit, Homing...). 0.6 por unidad de escala media.
                if (p.HasComponent(MarcaDeComponente.EmitLight))
                {
                    float intensity = MathHelper.Clamp((p.Scale.X + p.Scale.Y) * 0.3f, 0.05f, 2f);
                    Color c = UnpackColor(p.PackedColor);
                    Lighting.AddLight(p.Position, new Vector3(c.R / 255f, c.G / 255f, c.B / 255f) * intensity);
                }

                // Decrementar tiempo de vida
                p.TimeLeft--;
                if (p.TimeLeft <= 0)
                {
                    _buffer.Kill(i);
                }
            }
        }

        /// <summary>
        /// Busca el objetivo de Homing: NPC explícito por whoAmI (UserData0 &gt; 0)
        /// o el NPC activo más cercano en un radio de 400px.
        /// </summary>
        private static NPC FindHomingTarget(ref DatosDeParticula p)
        {
            int targetIdx = (int)p.UserData0;
            if (targetIdx > 0 && targetIdx < Main.npc.Length && Main.npc[targetIdx].active)
                return Main.npc[targetIdx];

            // Búsqueda del más cercano (UserData0 <= 0)
            NPC best = null;
            float bestDist = 400f * 400f;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                float dist = Vector2.DistanceSquared(npc.Center, p.Position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = npc;
                }
            }
            return best;
        }

        // ------------------------------------------------------------------
        //  RENDER — batching por blend mode + frustum culling (sección 16)
        // ------------------------------------------------------------------

        public override void PostDrawTiles()
        {
            if (Terraria.ID.NetmodeID.Server == Main.netMode || _buffer == null || _textures == null) return;

            var particles = _buffer.RawData;
            var sb = Main.spriteBatch;

            // v5.73: PostDrawTiles se llama cuando el spriteBatch NO está en Begin.
            // NO llamar sb.End() al inicio — solo Begin/End nuestros propios passes.

            // v5.86: si la lente gravitacional está activa, las partículas de la capa
            // AboveLens las pinta el SistemaLenteDeAgujeroNegro ENCIMA de la distorsión.
            bool lensActive = SistemaLenteDeAgujeroNegro.LensActive;

            try
            {
                // v5.74: pasar Main.GameViewMatrix.TransformationMatrix para respetar zoom
                var transform = Main.GameViewMatrix.TransformationMatrix;

                // Frustum culling (sección 16.1): margen generoso para partículas
                // grandes escaladas (hasta ~4x una textura de 128px)
                var bounds = new LimitesDeCamara(Main.screenPosition,
                    new Vector2(Main.screenWidth, Main.screenHeight));
                // v6.50.3 — FIX (pop-in de borde): 320 < radio dibujado de los
                // RingPulse mayores (~540 px sobre el Ring.png de 1024): el
                // anillo centrado a >320 fuera de pantalla se culleaba con el
                // borde AÚN VISIBLE. Margen 600 — cubre la familia entera.
                const float cullMargin = 600f;

                // === Pass 1: AlphaBlend ===
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null, transform);
                for (int i = 0; i < _buffer.Capacity; i++)
                {
                    ref DatosDeParticula p = ref particles[i];
                    if (!p.IsActive || p.BlendMode != 0) continue;
                    if (lensActive && p.LayerPriority >= PrioridadesDeCapa.AboveLens) continue;
                    if (!bounds.IsVisible(p.Position, cullMargin)) continue;
                    DrawParticle(sb, ref p);
                }
                sb.End();

                // === Pass 2: Additive ===
                sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, null, null, null, null, transform);
                for (int i = 0; i < _buffer.Capacity; i++)
                {
                    ref DatosDeParticula p = ref particles[i];
                    if (!p.IsActive || p.BlendMode != 1) continue;
                    if (lensActive && p.LayerPriority >= PrioridadesDeCapa.AboveLens) continue;
                    if (!bounds.IsVisible(p.Position, cullMargin)) continue;
                    DrawParticle(sb, ref p);
                }
                sb.End();
            }
            catch
            {
                // Si algo falla con el estado del spriteBatch, asegurarse de restaurarlo
                // v6.50.11 — por sonda (cero first-chance en el camino de error).
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>
        /// v5.86 — Renderiza SOLO la capa AboveLens (partículas de efectos del
        /// agujero negro) con los mismos pases de batching y culling. La invoca
        /// el SistemaLenteDeAgujeroNegro después de compositar la distorsión: así la
        /// lente queda DETRÁS de la animación del agujero negro y sus efectos.
        /// </summary>
        public static void RenderAboveLensLayer()
        {
            if (Terraria.ID.NetmodeID.Server == Main.netMode || _buffer == null || _textures == null) return;

            var particles = _buffer.RawData;
            var sb = Main.spriteBatch;

            try
            {
                var transform = Main.GameViewMatrix.TransformationMatrix;
                var bounds = new LimitesDeCamara(Main.screenPosition,
                    new Vector2(Main.screenWidth, Main.screenHeight));
                // v6.50.3 — FIX (pop-in de borde): 320 < radio dibujado de los
                // RingPulse mayores (~540 px sobre el Ring.png de 1024): el
                // anillo centrado a >320 fuera de pantalla se culleaba con el
                // borde AÚN VISIBLE. Margen 600 — cubre la familia entera.
                const float cullMargin = 600f;

                // === Pass 1: AlphaBlend ===
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null, transform);
                for (int i = 0; i < _buffer.Capacity; i++)
                {
                    ref DatosDeParticula p = ref particles[i];
                    if (!p.IsActive || p.BlendMode != 0) continue;
                    if (p.LayerPriority < PrioridadesDeCapa.AboveLens) continue;
                    if (!bounds.IsVisible(p.Position, cullMargin)) continue;
                    DrawParticle(sb, ref p);
                }
                sb.End();

                // === Pass 2: Additive ===
                sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, null, null, null, null, transform);
                for (int i = 0; i < _buffer.Capacity; i++)
                {
                    ref DatosDeParticula p = ref particles[i];
                    if (!p.IsActive || p.BlendMode != 1) continue;
                    if (p.LayerPriority < PrioridadesDeCapa.AboveLens) continue;
                    if (!bounds.IsVisible(p.Position, cullMargin)) continue;
                    DrawParticle(sb, ref p);
                }
                sb.End();
            }
            catch
            {
                // v6.50.11 — por sonda (cero first-chance en el camino de error).
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        private static void DrawParticle(SpriteBatch sb, ref DatosDeParticula p)
        {
            if (p.TextureId >= _textureCount) return;
            var asset = _textures[p.TextureId];
            if (asset == null) return;

            // v5.88: .Value en juego es instantáneo (la carga async terminó
            // durante la pantalla de carga del mod). Si algún Asset falló al
            // cargar, el guard lo salta sin romper el pase entero.
            Texture2D tex;
            try { tex = asset.Value; }
            catch { return; }
            if (tex == null) return;

            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height / 2f);
            Vector2 drawPos = p.Position - Main.screenPosition;
            Color color = UnpackColor(p.PackedColor);
            sb.Draw(tex, drawPos, null, color, p.Rotation, origin, p.Scale, SpriteEffects.None, 0f);
        }
    }
}
