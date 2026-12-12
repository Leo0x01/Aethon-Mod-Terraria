using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using AethonMod.Content.VFX;
using AethonMod.Content.NPCs;

namespace AethonMod.Content.Projectiles.Jefes
{
    // =====================================================================
    //  v6.191 (N10) — EL RAYO CONCENTRADO DEL DIOS.
    // =====================================================================
    //  LA LETRA: «Aethon sellado sigue haciendo un ataque donde usa a un
    //  ojo en vez de un minion y e intenta lanzar un rayo pero solo lanza
    //  una linea, en esa animacion de ataque lo que debe lanzar es el rayo
    //  concentrado 2».
    //
    //  EL DIAGNÓSTICO: el ojo (IraSelladoProjectile / MiradaSelladaProjectile)
    //  dibujaba UNA LÍNEA fina (la tira de 26 px de la Mirada) y dañaba por
    //  distancia punto-segmento — un «rayo» de mentira. LO QUE LA LETRA
    //  PIDE es EL RAYO CONCENTRADO 2 DE VERDAD: el mismo plasma del shader
    //  (CarnePlasma + las venas rojas + la rampa + las chispas), la misma
    //  corona rúnica que encoge con la carga, los mismos soles rúnicos del
    //  accesorio que se implosionan en la carga y revientan al disparar, el
    //  mismo cono de colisión de Efectos.Recursos y el mismo temblor del
    //  mundo — pero HOSTIL: el dueño de la boca NO es un jugador sino EL
    //  OJO DEL DIOS (el minion NPC OjoSelladoMinion o el mismo Ira), y la
    //  mira NO es el ratón del portador sino LA PRESA.
    //
    //  POR QUÉ UN CLON Y NO EL PROYECTIL DEL JUGADOR: el RC2 de la
    //  v6.56.x es un proyectil FRIENDLY (dueño jugador en ai[2], boca en
    //  su hombro, mira en SU ratón, retroceso en SU cuerpo, alas
    //  infinitas para ÉL) — reciclarlo tal cual haría que el juego lo
    //  tratara como ataque DEL JUGADOR y la lógica del portador
    //  (itemLocation, velocity, wingTime) PISARÍA al ojo. La carta de la
    //  v6.184 ya lo enseñó: «son logicas separadas, si no separas sus
    //  logicas entonces sus ataques lo golpean a el mismo». ESTE proyectil
    //  es la lógica del RC2 (carga → láser → apagado, mismo shader, mismo
    //  cono) con SU dueño NPC y SU reloj AL PULSO de la banda
    //  (PartituraSellado): la carga dura un número ENTERO de pulsos (36 t)
    //  y el LÁSER ENCIENDE EN UN GOLPE de la percusión (ProximoGolpe) —
    //  el dios dispara CON la música.
    // =====================================================================
    public class RayoConcentradoDelDiosProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        // LOS TIEMPOS — al pulso: la carga 5 pulsos (180 t ≈ 3 s, más
        // veloz que los 300 del arma: un dios no espera) y el láser 10
        // pulsos (360 t = 6 s de sentencia). El ENCENDIDO se cuantiza al
        // golpe de percusión más cercano (±18 t) en Spawn.
        private const int CargaTicks = 180;
        private const int LaserTicks = 360;

        // v6.221 — LA LETRA: «el ataque de rayo concentrado que hace debe
        // llegar mas lejos a la distancia, actualmente es muy corto, necesita
        // ser mas largo». El conducto media 2600 px, pero el plasma del shader
        // se APAGA antes de la punta (caída del eje completa en el 34 % y
        // nula en el 76 % del conducto): se veía un rayo de unos 1976 px que
        // además HERÍA hasta 2600 px — donde el jugador no veía nada. Ahora
        // el conducto mide 6000 px (2,3 veces): el plasma llega a 4560 px en
        // el eje (2,3 veces lo que se veía) y la COLISIÓN se corta donde el
        // plasma se apaga (ALCANCE VISIBLE), nunca más allá. El shader NO se
        // toca: sus texturas viajan estiradas por el conducto.
        public const float LargoCono = 6000f;
        /// <summary>Hasta dónde HIERE el rayo: donde el plasma del eje se apaga (76 % del conducto).</summary>
        public const float AlcanceVisible = LargoCono * 0.76f;

        public float Time => Projectile.ai[0];
        public float EnciendeEn => Projectile.ai[1];   // la carga real (en ticks del reloj LOCAL del proyectil)
        public ref float OjoNpc => ref Projectile.ai[2];   // el dueño: el whoAmI del ojo NPC

        private static bool _shaderFallo;
        private static Effect _shaderCache;

        private static Effect ObtenerShader()
        {
            if (_shaderFallo) return null;
            if (_shaderCache != null && !_shaderCache.IsDisposed) return _shaderCache;
            try
            {
                _shaderCache = ModContent.Request<Effect>(
                    "AethonMod/Content/Effects/Shaders/HazConcentradoShader", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
                return _shaderCache;
            }
            catch { _shaderFallo = true; return null; }
        }

        // EL POZO DEL STRIP (cero-GC, la ley del RC2)
        private static readonly VertexStrip _strip = new VertexStrip();
        private static readonly Vector2[] _cachePuntos = new Vector2[1500];
        private static readonly float[] _cacheRotas = new float[1500];
        private static readonly Vector2[] _cachePuntos64 = new Vector2[64];
        private static readonly float[] _cacheSemis64 = new float[64];
        private static readonly Color[] _cacheColores64 = new Color[64];
        private static readonly float[] _cacheSemisA = new float[64];
        private static readonly float[] _cacheSemisB = new float[64];
        private static readonly float[] _cacheSemisC = new float[64];

        public float targetRotation;
        public float targetSize;
        public float realSize;
        internal Definitivas.SonidoEnLoop raySound;

        public override void SetStaticDefaults()
        {
            // v6.221: el margen de dibujo cubre el conducto entero (el ojo puede quedar fuera de pantalla y la punta dentro)
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 7000;
        }

        public override void SetDefaults()
        {
            Projectile.width = 80;
            Projectile.height = 80;
            Projectile.tileCollide = false;
            Projectile.friendly = false;      // HOSTIL: es el ataque del dios
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.netImportant = true;
            Projectile.timeLeft = CargaTicks + LaserTicks + 90;
            raySound = null;
        }

        /// <summary>EL LANZAMIENTO: la boca vive sobre el OJO (npcIndex) y
        /// el encendido se cuantiza al golpe de percusión más cercano.</summary>
        public static int Spawn(NPC dios, NPC ojo, Vector2 origen, int daño,
            int relojDios, int tCarga = CargaTicks)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return -1;
            // EL ENCUADRE MUSICAL: el láser enciende EN un golpe de la
            // percusión (±medio pulso). La carga se ESTIRA o ACORTA hasta
            // el golpe: el dios dispara con la música.
            int golpe = PartituraSellado.ProximoGolpe(relojDios + tCarga);
            int cargaReal = (int)MathHelper.Clamp(golpe - relojDios, CargaTicks - 72, CargaTicks + 72);
            int idx = Projectile.NewProjectile(dios.GetSource_FromAI(), origen, Vector2.Zero,
                ModContent.ProjectileType<RayoConcentradoDelDiosProjectile>(),
                daño, 0f, dios.target, 0f, cargaReal, ojo.whoAmI);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                // v6.221 — LA CARGA SE ESCRIBE SIEMPRE. El juego solo guarda
                // ai[0..2] al nacer un proyectil cuando el dueño es el jugador
                // local (Owner == Main.myPlayer). Este rayo nace con dueño «la
                // presa del dios»: en un jugador único coinciden, pero en un
                // servidor dedicado Main.myPlayer vale 255 y el rayo nacía sin
                // carga, sin ojo y encendido desde el primer tick. Lo destapó
                // el arnés al lanzar el rayo por este mismo Spawn.
                Projectile rayo = Main.projectile[idx];
                rayo.ai[0] = 0f;
                rayo.ai[1] = cargaReal;
                rayo.ai[2] = ojo.whoAmI;
                rayo.timeLeft = cargaReal + LaserTicks + 90;
                rayo.netUpdate = true;
            }
            return idx;
        }

        private NPC Ojo => OjoNpc >= 0 && OjoNpc < Main.npc.Length ? Main.npc[(int)OjoNpc] : null;

        public override void AI()
        {
            try
            {
                Projectile.ai[0]++;

                // EL DUEÑO: el ojo del dios (si muere, la boca flota donde
                // quedó — el rayo SIGUE: la sentencia ya está firmada)
                NPC ojo = Ojo;
                if (ojo != null && ojo.active)
                    Projectile.Center = ojo.Center;
                else
                    Projectile.velocity *= 0.98f;

                // LA PRESA: la mira del dios (el target del ojo, no un ratón)
                int quien = ojo != null && ojo.active ? ojo.target : (int)Projectile.owner;
                quien = Math.Clamp(quien, 0, Main.maxPlayers - 1);
                Player presa = Main.player[quien];
                if (presa == null || !presa.active) { Apagarse(); return; }

                if (Time < EnciendeEn)
                {
                    // ══ LA CARGA: la corona encoge, los soles se implosionan ══
                    float progreso = 1f - (EnciendeEn - Time) / CargaTicks;
                    targetRotation = targetRotation.AngleLerp(
                        Projectile.AngleTo(presa.Center), 0.05f);
                    if (Time % 36 == 0 && !Main.dedServ)
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.5f), Projectile.Center);
                    if (!Main.dedServ && progreso > 0.5f)
                        Pantalla.Sacudir(1.5f + progreso, 0.3f, "RC2Dios-carga");
                }
                else if (Time < EnciendeEn + LaserTicks)
                {
                    // ══ EL LÁSER: v6.212 — EL GIRO MÁS LENTO (la carta:
                    //    «hacer que se mueva un poco mas lento para que al
                    //    jugador le de tiempo escapar, reduce su velocidad
                    //    de giro»): el barrido pasa de ±1,8 a ±1,0 rad y al
                    //    ANDAR el doble de despacio (dentro·π en vez de
                    //    dentro·2π: la onda entera tarda TODO el láser en
                    //    ir y volver — antes media onda ya cerraba el
                    //    viaje), y la persecución de la mira baja de
                    //    0,012 a 0,008 (gira hacia el jugador a paso
                    //    leíble: hay tiempo de leerlo y escapar). El
                    //    temblor sostenido de la casa sigue igual. ══
                    float dentro = (Time - EnciendeEn) / LaserTicks;
                    float totalOffRot = (float)Math.Cos(dentro * MathHelper.Pi) * 1.0f
                        * Utils.GetLerpValue(0f, 0.08f, dentro, true)
                        * Utils.GetLerpValue(1f, 0.9f, dentro, true);
                    if (Time == EnciendeEn + 1)
                    {
                        if (!Main.dedServ)
                        {
                            Terraria.Audio.SoundEngine.PlaySound(
                                new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/Sellado_Rayo")
                                { Volume = 0.95f, MaxInstances = 1 }, Projectile.Center);
                            Pantalla.Sacudir(9f, 0.8f, "RC2Dios-encendido");
                        }
                        Projectile.netUpdate = true;
                    }
                    if (!Main.dedServ)
                        Pantalla.Sacudir(6.5f, 0.4f, "RC2Dios-sostenido");
                    targetRotation = targetRotation.AngleLerp(
                        Projectile.AngleTo(presa.Center), 0.008f);
                    Projectile.rotation = targetRotation + totalOffRot;
                }
                else
                {
                    Apagarse();
                    return;
                }

                // LA ENVOLVENTE DEL TAMAÑO (la misma cúbica del RC2)
                float crece = Utils.GetLerpValue(EnciendeEn - 20, EnciendeEn + 60, Time, true)
                    * Utils.GetLerpValue(EnciendeEn + LaserTicks + 60, EnciendeEn + LaserTicks, Time, true);
                targetSize = (float)Math.Pow(crece, 3f);
                realSize = MathHelper.Lerp(realSize, targetSize, 0.1f);
                if (Time < EnciendeEn)
                    Projectile.rotation = targetRotation;
                Projectile.velocity = Projectile.rotation.ToRotationVector2();
                Projectile.localAI[0] += 1f;   // el reloj del color

                // LA LUZ del conducto (los tres puntos de la paleta)
                if (!Main.dedServ && Time > EnciendeEn - 10 && Time < EnciendeEn + LaserTicks)
                {
                    Color cLuz = Definitivas.RayoConcentradoDosProjectile.ColorConjuro(Projectile.localAI[0]);
                    Vector2 dir = Projectile.rotation.ToRotationVector2();
                    float k = realSize;
                    Lighting.AddLight(Projectile.Center, cLuz.R / 255f * 1.8f * k, cLuz.G / 255f * 1.7f * k, cLuz.B / 255f * 1.5f * k);
                    // v6.221 — las luces acompañan al plasma hasta donde se ve
                    Lighting.AddLight(Projectile.Center + dir * (AlcanceVisible * 0.33f), cLuz.R / 255f * 1.2f * k, cLuz.G / 255f * 1.1f * k, cLuz.B / 255f * 0.9f * k);
                    Lighting.AddLight(Projectile.Center + dir * (AlcanceVisible * 0.66f), cLuz.R / 255f * 0.9f * k, cLuz.G / 255f * 0.8f * k, cLuz.B / 255f * 0.7f * k);
                }

                // EL SONIDO EN LOOP (el del arma — la utilidad de la casa)
                if (!Main.dedServ && Time > EnciendeEn - 30 && raySound == null)
                {
                    raySound = new Definitivas.SonidoEnLoop(
                        new SoundStyle("AethonMod/Content/Sounds/RayoConcentradoLoop") { MaxInstances = 0 },
                        new ProjectileAudioTracker(Projectile).IsActiveAndInGame);
                }
                if (raySound != null)
                {
                    float vol = 1.1f * Utils.GetLerpValue(0f, 0.05f, realSize, true);
                    float pitch = MathHelper.Lerp(-0.15f, -0.6f, 1f - Utils.GetLerpValue(EnciendeEn + LaserTicks + 60, EnciendeEn + LaserTicks, Time, true));
                    raySound.PlaySound(() => Projectile.Center, () => vol, () => pitch);
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("RayoConcentradoDelDios", exRegistro); }
        }

        private void Apagarse()
        {
            raySound?.StopSound();
            Projectile.Kill();
        }

        // ── LA COLISIÓN: el CONO del RC2 (nada de líneas) ──
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (Time > EnciendeEn + 20 && Time < EnciendeEn + LaserTicks + 10)
            {
                float grow = (float)Math.Pow(
                    Utils.GetLerpValue(EnciendeEn - 20, EnciendeEn + 40, Time, true) *
                    Utils.GetLerpValue(EnciendeEn + LaserTicks + 60, EnciendeEn + LaserTicks, Time, true), 3f);
                // v6.221 — el cono que HIERE llega hasta donde el plasma se ve
                // (AlcanceVisible), no hasta la punta oscura del conducto
                return Efectos.Recursos.Cono(targetHitbox, Projectile.Center, AlcanceVisible * (0.5f + grow * 0.5f),
                    Projectile.rotation, 0.28f * Math.Max(grow, 0.02f));
            }
            return false;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            // la sentencia del dios: el impacto EMPUJA (la carta de la
            // coreografía: cada golpe del dios pesa)
            target.velocity += Projectile.rotation.ToRotationVector2() * 6f;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            Texture2D texture = Efectos.Recursos.TexRuido;
            Texture2D textureBits = Efectos.Recursos.TexBits;
            Texture2D textureGlow = Efectos.Recursos.TexRampa;
            Texture2D textureSecond = Efectos.Recursos.TexRemolino;
            if (texture == null || textureBits == null || textureGlow == null || textureSecond == null)
                return false;

            float laserCharge = Utils.GetLerpValue(30, EnciendeEn - 40, Time, true)
                * Utils.GetLerpValue(EnciendeEn + LaserTicks + 50, EnciendeEn + LaserTicks + 20, Time, true);

            // LOS SOLES RÚNICOS: la implosión de la carga y el estallido
            VFXCore.CerrarLoteSiAbierto();
            VFXCore.Begin();
            try
            {
                if (Time < EnciendeEn)
                    Efectos.Soles.SolesRunicosCarga(Projectile.Center,
                        Utils.GetLerpValue(20f, EnciendeEn, Time, true), Main.GlobalTimeWrappedHourly);
                else if (Time < EnciendeEn + 22)
                    Efectos.Soles.SolesRunicosEstallido(Projectile.Center, Projectile.rotation,
                        (Time - EnciendeEn) / 22f, Main.GlobalTimeWrappedHourly);
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }
            VFXCore.FlushAdditive();
            VFXCore.ReabrirLoteVanilla();

            // LA CORONA RÚNICA (el indicador de la carga: 70 → 26 px)
            try
            {
                Vector2 posPantalla = Projectile.Center - Main.screenPosition;
                float numP = MathF.Pow(laserCharge, 0.8f);
                float breathe = 1f + 0.04f * MathF.Sin(Main.GlobalTimeWrappedHourly * 5.1f);
                float rCorona = MathHelper.Lerp(70f, 26f, numP) * breathe;
                OrbitaLib.AbrirAdditive();
                OrbitaLib.CoronaConjuro(posPantalla, rCorona, Main.GlobalTimeWrappedHourly,
                    alphaMul: 0.28f + 0.62f * laserCharge, glyphMul: 1.8f,
                    blanco: new Color(255, 248, 235),
                    dorado: new Color(255, 128, 104),
                    violeta: new Color(176, 118, 255));
                OrbitaLib.CerrarBatch();
            }
            catch { VFXCore.CerrarLoteSiAbierto(); VFXCore.ReabrirLoteVanilla(); }

            // EL STRIP DEL PLASMA — el mismo shader del RC2 (la fuente de
            // la v6.188 + la falda de la v6.191), con EL ANCHO DEL DIOS
            // (×0.85: un poco más fino, más de sentencia que de arma).
            float laserActive = Utils.GetLerpValue(EnciendeEn - 30, EnciendeEn + 40, Time, true)
                * Utils.GetLerpValue(EnciendeEn + LaserTicks + 60, EnciendeEn + LaserTicks, Time, true);
            if (laserActive > 0.01f)
            {
                Vector2[] positions = _cachePuntos;
                float[] rotations = _cacheRotas;
                for (int i = 0; i < 1500; i++)
                {
                    positions[i] = Projectile.Center + new Vector2(LargoCono * (i / 1500f) * (0.5f + laserActive * 0.5f), 0f).RotatedBy(Projectile.rotation);
                    rotations[i] = Projectile.rotation;
                }
                _strip.PrepareStripWithProceduralPadding(positions, rotations, StripColor, AnchoShader, -Main.screenPosition, true);

                Effect shader = ObtenerShader();
                if (shader != null)
                {
                    VFXCore.CerrarLoteSiAbierto();
                    GraphicsDevice gd = Main.graphics.GraphicsDevice;
                    gd.BlendState = BlendState.Additive;
                    try
                    {
                        shader.Parameters["uTransformMatrix"].SetValue(Main.GameViewMatrix.NormalizedTransformationmatrix);
                        shader.Parameters["uTexturaCarne"].SetValue(texture);
                        shader.Parameters["uTexturaSegunda"].SetValue(textureSecond);
                        shader.Parameters["uTexturaRampa"].SetValue(textureGlow);
                        shader.Parameters["uTexturaBits"].SetValue(textureBits);
                        shader.Parameters["uTime"].SetValue(-Projectile.localAI[0] * 0.025f);
                        shader.Parameters["uEscalaV"].SetValue(MathHelper.Clamp(realSize, 0.18f, 1f));
                        shader.CurrentTechnique.Passes[0].Apply();
                        _strip.DrawTrail();
                        Main.pixelShader.CurrentTechnique.Passes[0].Apply();
                    }
                    finally
                    {
                        gd.BlendState = BlendState.AlphaBlend;
                        VFXCore.RestaurarLoteVanilla();
                    }
                }
                else
                {
                    // EL FALLBACK DE TIRAS (el del arma, más fino)
                    Vector2[] pts = _cachePuntos64;
                    float[] semi = _cacheSemis64;
                    Color[] colores = _cacheColores64;
                    for (int i = 0; i < 64; i++)
                    {
                        float p = i / 63f;
                        pts[i] = positions[(int)(p * 1499)] - Main.screenPosition;
                        semi[i] = MathF.Max(AnchoCuerpo(p) * 0.5f, 1f);
                        colores[i] = Efectos.Recursos.Alfa(Definitivas.RayoConcentradoDosProjectile.ColorConjuro(Projectile.localAI[0] - p * 48f), 0.55f * realSize);
                    }
                    Efectos.Cintas.AbrirLote();
                    try
                    {
                        if (texture != null)
                            Efectos.Cintas.FajaTexturadaEnLote(pts, semi,
                                Efectos.Recursos.Alfa(Definitivas.RayoConcentradoDosProjectile.ColorConjuro(Projectile.localAI[0]), 0.42f * realSize),
                                texture, 420f, 1.0f, Main.GlobalTimeWrappedHourly);
                        if (textureGlow != null)
                            Efectos.Cintas.FajaTexturadaEnLote(pts, ArraySemis(semi, 0.4f, _cacheSemisA),
                                Efectos.Recursos.Alfa(new Color(224, 60, 96), 0.42f * realSize),
                                textureGlow, 240f, 2.2f, Main.GlobalTimeWrappedHourly);
                        if (texture != null)
                            Efectos.Cintas.FajaTexturadaEnLote(pts, ArraySemis(semi, 0.28f, _cacheSemisB),
                                Efectos.Recursos.Alfa(new Color(255, 246, 255), 0.8f * realSize),
                                texture, 380f, 2.6f, Main.GlobalTimeWrappedHourly, 0.36f, 0.64f);
                    }
                    finally { Efectos.Cintas.CerrarLote(); }
                }
            }

            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        /// <summary>El color del strip — la paleta del conjuro viajando.</summary>
        public Color StripColor(float progress)
        {
            Color color = Definitivas.RayoConcentradoDosProjectile.ColorConjuro(Projectile.localAI[0] - progress * 48f);
            color.A = 0;
            return color * realSize;
        }

        /// <summary>El cuerpo del haz (la ley de la v6.188) × 0,85 del dios.</summary>
        public float AnchoCuerpo(float progress)
        {
            float start = (float)Math.Pow(progress, 0.8f);
            float cap = (float)Math.Cbrt(Utils.GetLerpValue(1.01f, 0.7f, progress, true));
            return start * cap * realSize * 3500f * 0.85f * (1.1f + (float)Math.Cos(Time) * (0.08f - progress * 0.06f));
        }

        /// <summary>El strip del shader: el cuerpo × la falda (2,4 — el mismo
        /// K del HazConcentradoShader.fx de la v6.191).</summary>
        public float AnchoShader(float progress)
        {
            return AnchoCuerpo(progress) * Definitivas.RayoConcentradoDosProjectile.ExpansionResplandor;
        }

        /// <summary>v6.194 (T5) — el cache de los PUNTOS DEL BORDE (los dos
        /// strips paralelos del glow lateral).</summary>
        private Vector2[] _cachePuntosBorde = new Vector2[64];

        private static float[] ArraySemis(float[] perfil, float k, float[] destino)
        {
            for (int i = 0; i < perfil.Length; i++) destino[i] = perfil[i] * k;
            return destino;
        }

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
            List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
            => overPlayers.Add(index);
    }
}
