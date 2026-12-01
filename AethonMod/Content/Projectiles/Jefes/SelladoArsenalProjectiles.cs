using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using AethonMod.Content.Effects.Bruma;
using AethonMod.Content.Particles;

namespace AethonMod.Content.Projectiles.Jefes
{
    // ======================================================================
    //  SELLADOARSENALPROJECTILES — v6.189 — EL ARSENAL DEL GRIMORIO EN
    //  MANOS DEL DIOS SELLADO (la letra del dueño: «regenera la coreografia
    //  para el jefe de Aethon Sellado usando ahora todo el arcenal que
    //  tiene el grimorio asi como nuevos ataques que puedas crear usando
    //  nuestras librerias y herramientas, y ataques usando las armas que
    //  existen en el mod que no seran activadas para el jugador»).
    //
    //  LA REGLA DE ORO (la letra v6.184: «son logicas separadas, si no
    //  separas sus logicas entonces sus ataques lo golpean a el mismo»):
    //  JAMÁS se lanza un proyectil del JUGADOR — son `friendly` y sus
    //  golpes volverían contra el dios. Cada arma prestada tiene aquí SU
    //  VERSION HOSTIL (`hostile = true; friendly = false;`) con la MISMA
    //  mecánica y el MISMO VFX de la casa.
    //
    //  EL REPARTO (qué inspira a quién):
    //   · EL ARSENAL: GiganteEsclava ← BrumaNovaGiganteProjectile (la
    //     Gigante Roja esclava) · EstrellaHija ← los soles rúnicos del
    //     escuadrón (RuneSunRenderer + SigiloLib) · TormentaSolar ← la
    //     Tormenta Nebular de las varitas V20 · DimensionNegra ← las
    //     varitas *BlackHole* de Content/Weapons/Cosmic/ · CometaEclipse ←
    //     las varitas Eclipse*/LivingComet*/CometaErrante*.
    //   · ARMAS QUE NO SE ACTIVAN PARA EL JUGADOR (sin bolsa de categoría
    //     ni receta, o sólo en la bolsa del probador): AnilloPruebas ←
    //     TestMagicRing/TestMagicRingV2 (Content/Weapons/TestAdvanced.cs) ·
    //     MiradaSellada ← ElOjoQueMira (Content/Weapons/Ojos/) ·
    //     LluviaDeChispas ← TestSparkle (TestAdvanced.cs).
    //   · ATAQUES NUEVOS con las librerías: OchoSellado («Los Ochos
    //     Sellados») · SelloInvertido («El Sello Invertido») ·
    //     PaginaArrancada («La Página Arrancada» — el dibujo es la receta
    //     de SombraPaginaProjectile: columna viva + masa lisa + bruma).
    //
    //  LAS REGLAS DE LA CASA QUE MANDAN AQUÍ: R1 (rayos por LumenLib/
    //  RayoStrip, cero sprites de rayo) · R2 (destellos con degradado:
    //  SoftGlow, nunca círculos planos) · R3 (bruma por BrumaFX) · R5/R22
    //  (Hash01 en el dibujo, cero Main.rand en PreDraw) · R19 (todo catch
    //  registra) · R21/R49 (cada tramo abre y cierra SU lote; se sale con
    //  RestaurarLoteVanilla) · R23 (vida contada) · R39 (los ai[] se
    //  escriben A MANO tras parir: nacen llenos también en el servidor).
    // ======================================================================

    /// <summary>Los cubiertos del arsenal: la paridura común (R39 + R23),
    /// la presa, el golpe de zona, la línea de un rayo y el sonido propio.</summary>
    internal static class SelladoArsenalComun
    {
        internal static readonly Color Oro = new(255, 206, 96);
        internal static readonly Color Violeta = new(186, 108, 255);
        internal static readonly Color RojoSello = new(255, 96, 74);
        internal static readonly Color PuntaRoja = new(255, 200, 160);
        internal static readonly Color Blanco = new(255, 250, 226);

        /// <summary>PARIR UN PROYECTIL HOSTIL: dueño por defecto (Main.myPlayer
        /// — el dueño de TODO proyectil enemigo, así el contacto de vanilla
        /// golpea a cualquiera) y los ai[] ESCRITOS A MANO (R39: los ai del
        /// parámetro sólo viajan si el dueño es myPlayer — en el servidor
        /// nacen vacíos; escritos tras NewProjectile + netUpdate nacen
        /// llenos). Vida explícita (R23).</summary>
        internal static int Parir(IEntitySource fuente, Vector2 pos, Vector2 vel, int tipo,
            int daño, float empuje, int presa, float a0, float a1, float a2, int vida)
        {
            int idx = Projectile.NewProjectile(fuente, pos, vel, tipo, daño, empuje, -1, 0f, 0f, 0f);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                Projectile p = Main.projectile[idx];
                p.ai[0] = a0; p.ai[1] = a1; p.ai[2] = a2;
                p.timeLeft = vida;
                p.netUpdate = true;
            }
            return idx;
        }

        /// <summary>La presa del proyectil: ai[0] = presa.whoAmI + 1 (0 = sin presa).</summary>
        internal static Player PresaDe(Projectile p)
        {
            int i = (int)p.ai[0] - 1;
            if (i < 0 || i >= Main.maxPlayers) return null;
            Player j = Main.player[i];
            return j != null && j.active && !j.dead ? j : null;
        }

        /// <summary>EL GOLPE DE ZONA (la línea bajo la pupila del Ira — el
        /// patrón de la casa). Sólo en SP/servidor; con cadencia propia del
        /// llamador (nunca cada tick: nada de one-shots).</summary>
        internal static void Golpear(Player presa, Projectile p, int daño)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || presa == null || daño <= 0) return;
            presa.Hurt(PlayerDeathReason.ByProjectile(presa.whoAmI, p.whoAmI), daño, 0, false, false, -1, false);
        }

        /// <summary>¿El punto está sobre la línea (origen, dir, largo) a menos de `ancho` px?</summary>
        internal static bool EnLaLinea(Vector2 punto, Vector2 origen, Vector2 dir, float largo, float ancho)
        {
            Vector2 rel = punto - origen;
            float pro = Vector2.Dot(rel, dir);
            if (pro <= 0f || pro > largo) return false;
            Vector2 sobre = origen + dir * pro;
            return punto.DistanceSQ(sobre) < ancho * ancho;
        }

        /// <summary>LA VOZ PROPIA DEL DIOS (la letra: «crear nuevos efectos
        /// de sonido solo para él»): AethonMod/Content/Sounds/Sellado_&lt;Nombre&gt;.
        /// Guardia de la casa: el servidor dedicado no suena.</summary>
        internal static void Sonido(string nombre, Vector2 pos, float volumen = 0.8f)
        {
            if (Main.dedServ) return;
            Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle(
                "AethonMod/Content/Sounds/Sellado_" + nombre) { Volume = volumen, MaxInstances = 2 }, pos);
        }

        /// <summary>El techo del suelo bajo un punto (px de mundo) — la
        /// tormenta telegrafía SUS columnas sobre el suelo de verdad.</summary>
        internal static int SueloBajo(Vector2 centro, int maxTiles = 60)
        {
            int x = (int)(centro.X / 16f);
            int y0 = (int)(centro.Y / 16f);
            for (int y = y0; y < y0 + maxTiles && y < Main.maxTilesY - 2; y++)
                if (WorldGen.SolidTile(x, y)) return y * 16;
            return (int)(centro.Y + 160f);
        }

        /// <summary>Coordenadas de PANTALLA para lo que va directo al lote (OndaLib · LumenLib · BrumaFX).</summary>
        internal static Vector2 EnPantalla(Vector2 mundo) => mundo - Main.screenPosition;

        /// <summary>Lo que va a la COLA de VFXCore pide coordenadas de MUNDO.</summary>
        internal static Vector2 EnMundo(Vector2 pantalla) => pantalla + Main.screenPosition;
    }

    // ======================================================================
    //  TELEGRAFOSELLADOPROJECTILE — EL AVISO OBLIGATORIO (≥ 0,5 s). No daña:
    /// es la marca legible de dónde va a nacer el peligro — anillo rúnico
    //  (SigiloLib), onda (OndaLib) o bruma (BrumaFX), todo determinista.
    //  ai[0] = tipo · ai[1] = edad · ai[2] = duración (ticks).
    // ======================================================================
    public class TelegrafoSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        public const byte ANILLO = 0, ONDA = 1, BRUMA = 2, GIGANTE = 3;

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 10; Projectile.height = 10;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = false;       // el aviso NO daña
            Projectile.penetrate = -1;
            Projectile.timeLeft = 120;         // R23
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                if (Projectile.ai[1] >= Projectile.ai[2]) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TelegrafoSellado", exRegistro); }
        }

        private static float RadioDe(int tipo) => tipo == GIGANTE ? 300f : tipo == ONDA ? 170f : tipo == BRUMA ? 100f : 86f;

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                int tipo = (int)Projectile.ai[0];
                float edad = Projectile.ai[1], dur = MathF.Max(1f, Projectile.ai[2]);
                float prog = MathHelper.Clamp(edad / dur, 0f, 1f);
                float alfa = 1f - prog * 0.30f;
                int seed = Projectile.whoAmI * 31 + 5;
                float radio = RadioDe(tipo);
                float abre = MathHelper.Lerp(0.35f, 1f, prog);        // el anillo CRECE hasta su tamaño al ejecutar
                float late = 0.75f + 0.25f * MathF.Sin(t * 9f);
                Vector2 centro = Projectile.Center;                    // mundo (la cola VFX)
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(centro);
                Color cuerpo = tipo == BRUMA ? SelladoArsenalComun.Violeta : SigiloLib.CuerpoOro;
                Color punta = tipo == BRUMA ? SelladoArsenalComun.Blanco : SigiloLib.PuntaOro;

                // LA BRUMA DEL AVISO (R3: BrumaFX) — bruma y gigante
                if (tipo == BRUMA || tipo == GIGANTE)
                {
                    BrumaFX.BeginMass();
                    try
                    {
                        int cumulos = tipo == GIGANTE ? 9 : 5;
                        for (int k = 0; k < cumulos; k++)
                        {
                            float ang = k / (float)cumulos * MathHelper.TwoPi + t * 0.8f;
                            Vector2 pos = pantalla + ang.ToRotationVector2() * radio * 0.45f * abre;
                            float r = radio * (0.30f + 0.12f * VFXCore.Hash01(seed, k, 3));
                            BrumaFX.Cloud(pos, r, new Color(52, 24, 84), seed + k * 11, t + k * 0.4f, 3,
                                alpha: 0.40f * alfa * (0.4f + 0.6f * prog));
                        }
                    }
                    catch (System.Exception exRegistro)
                    { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TelegrafoSellado.Bruma", exRegistro); }
                    finally
                    {
                        try { Main.spriteBatch.End(); }
                        catch (System.Exception exEnd) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TelegrafoSellado.End", exEnd); }
                        VFXCore.CerrarLoteSiAbierto();
                    }
                }

                // EL ANILLO RÚNICO (la cola de mundo — SigiloLib)
                if (tipo == ANILLO || tipo == GIGANTE)
                {
                    VFXCore.Begin();
                    SigiloLib.AnilloRunico(centro, radio * abre, radio * abre * 0.42f, -0.35f, t * 0.6f,
                        tipo == GIGANTE ? 14 : 8, MathF.Max(radio / 52f, 0.25f) * 1.5f, t, seed % 7,
                        cuerpo, punta, alfa);
                    if (tipo == GIGANTE)
                        SigiloLib.AnilloRunico(centro, radio * 0.66f * abre, radio * 0.66f * abre * 0.5f, 0.4f,
                            -t * 0.5f, 10, 1.6f, t, 3, SelladoArsenalComun.Violeta, SelladoArsenalComun.Blanco, alfa);
                    VFXCore.FlushAdditive();
                }

                // LA ONDA (directo al lote aditivo — R49)
                if (tipo == ONDA || tipo == GIGANTE)
                {
                    VFXCore.AbrirAdditive();
                    try
                    {
                        OndaLib.Shock(Main.spriteBatch, pantalla, prog * 0.6f, radio * 1.3f,
                            SelladoArsenalComun.RojoSello, 0.70f * alfa, seed, 10f, OndaFalloff.Quadratic, chromatic: true);
                    }
                    catch (System.Exception exRegistro)
                    { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TelegrafoSellado.Onda", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }

                // EL LATIDO DEL CENTRO (degradado SoftGlow — R2)
                VFXCore.Begin();
                VFXCore.Quad(centro, cuerpo * (0.35f * alfa * late), new Vector2(radio * 0.35f, radio * 0.35f), VFXCore.SoftGlow);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TelegrafoSellado.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  (a) GIGANTEESCLAVASELLADAPROJECTILE — LA GIGANTE ROJA ESCLAVA. Nace
    //  pequeña, crece, persigue LENTO (≈ 4 px/t) y ESTALLA en una nova de
    //  bruma (la receta exacta de BrumaNovaGiganteProjectile) con zona de
    //  daño circular durante 1 s. ai[0] = presa+1 · ai[1] = edad.
    // ======================================================================
    public class GiganteEsclavaSelladaProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        private const int T_CRECER = 70, T_CAZA = 240, T_NOVA = 60;
        private const float RADIO_NOVA = 150f, VELOCIDAD_CAZA = 4f;
        private const int CUMULOS = 14, CUMULOS_VACIO = 9, T_ONDA = 40;

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 30; Projectile.height = 30;
            Projectile.tileCollide = false;
            Projectile.friendly = false;      // HOSTIL: la lógica del JEFE
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_CRECER + T_CAZA + T_NOVA + 4;   // R23
            Projectile.netImportant = true;
            Projectile.scale = 0.25f;
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                float edad = Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }

                if (edad < T_CRECER)
                {
                    // NACE PEQUEÑA Y CRECE (el libro la escupe en bruma)
                    Projectile.scale = MathHelper.Lerp(0.25f, 1f, edad / T_CRECER);
                    Projectile.velocity *= 0.90f;
                }
                else if (edad < T_CRECER + T_CAZA)
                {
                    // PERSIGUE LENTO — se esquiva caminando, no se ignora
                    Projectile.scale = 1f;
                    Projectile.width = 44; Projectile.height = 44;
                    Vector2 hacia = presa.Center - Projectile.Center;
                    if (hacia.LengthSquared() > 16f)
                        Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                            hacia.SafeNormalize(Vector2.UnitY) * VELOCIDAD_CAZA, 0.06f);
                    else Projectile.velocity *= 0.9f;
                }
                else
                {
                    // LA NOVA: 1 s de zona de daño circular (golpe cada 20 t)
                    float nova = edad - T_CRECER - T_CAZA;
                    Projectile.velocity *= 0.80f;
                    Projectile.width = 20; Projectile.height = 20;
                    if (nova == 1f)
                    {
                        SelladoArsenalComun.Sonido("Implosion", Projectile.Center, 0.9f);
                        ParticlePresets.Implosion(Projectile.Center, RADIO_NOVA * 0.8f, 24, new Color(255, 150, 90), 30);
                    }
                    if (nova % 20f == 0f && presa.Center.Distance(Projectile.Center) < RADIO_NOVA)
                        SelladoArsenalComun.Golpear(presa, Projectile, Projectile.damage);
                    if (nova >= T_NOVA) Projectile.Kill();
                }
                Projectile.rotation += 0.03f;
                Projectile.netUpdate = edad % 20 == 0;
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteEsclavaSellada", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float edad = Projectile.ai[1];
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(Projectile.Center);
                int semilla = Projectile.whoAmI * 13 + 11;

                if (edad < T_CRECER + T_CAZA)
                {
                    // EL CUERPO DE LA GIGANTE: el sol de la casa (su propio renderer)
                    float r = 34f * Projectile.scale * (1f + 0.06f * MathF.Sin(t * 3f));
                    RuneSunRenderer.DrawSunBody(pantalla, r, Projectile.rotation, t,
                        new Color(255, 120, 60), new Color(170, 40, 20), new Color(255, 210, 140),
                        new Color(255, 90, 40), new Color(140, 20, 10), new Color(255, 240, 200));
                    VFXCore.Begin();
                    SigiloLib.AnilloRunico(Projectile.Center, r * 1.3f, r * 1.3f * 0.36f, -0.55f, t * 0.4f,
                        8, MathF.Max(r / 52f, 0.25f) * 1.3f, t, semilla % 5, SigiloLib.CuerroOscuro(), SigiloLib.PuntaOro, 0.8f);
                    VFXCore.FlushAdditive();
                    return false;
                }

                // ══ LA NOVA DE BRUMA — la receta de BrumaNovaGiganteProjectile ══
                float nova = edad - T_CRECER - T_CAZA;
                float vida = MathHelper.Clamp(1f - nova / T_NOVA, 0f, 1f);
                float apagon = 1f - vida;
                if (apagon <= 0.03f) return false;
                float abre = 1f - vida * vida * vida;                       // easeOutCubic
                float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * RADIO_NOVA;
                float esc = RADIO_NOVA / 920f;
                float fadeIn = MathHelper.Clamp(nova / 10f, 0f, 1f);
                Color masaRoja = new Color(112, 38, 20), masaClara = new Color(168, 84, 30), masaVioleta = new Color(52, 24, 84);

                BrumaFX.BeginMass();
                try
                {
                    for (int k = 0; k < CUMULOS; k++)
                    {
                        float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                        Vector2 pos = pantalla + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                        float tamano = (150f + 130f * vida) * esc;
                        BrumaFX.Cloud(pos, tamano, masaRoja, semilla + 17 + k * 31, t + k * 0.53f, 3, alpha: 0.58f * apagon * fadeIn);
                        BrumaFX.Cloud(pos, tamano * 0.55f, masaClara, semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2, alpha: 0.34f * apagon * fadeIn);
                    }
                    for (int k = 0; k < CUMULOS_VACIO; k++)
                    {
                        float ang = k / (float)CUMULOS_VACIO * MathHelper.TwoPi + semilla * 0.31f - vida * 0.6f;
                        Vector2 pos = pantalla + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                        BrumaFX.Cloud(pos, (110f + 80f * vida) * esc, masaVioleta, semilla + 101 + k * 37, t + k * 0.61f, 3, alpha: 0.46f * apagon * fadeIn);
                    }
                }
                catch (System.Exception exRegistro)
                { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteEsclava.Nova", exRegistro); }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exEnd) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteEsclava.End", exEnd); }
                    VFXCore.CerrarLoteSiAbierto();
                }

                // EL ALIENTO (bruma oscura = aliento aditivo para leerse de noche)
                VFXCore.Begin();
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos, new Color(255, 190, 110) * (0.13f * apagon * fadeIn * late), new Vector2(150f * esc, 150f * esc));
                }
                if (nova < 12f)
                {
                    float fogonazo = 1f - nova / 12f;
                    VFXCore.Quad(Projectile.Center, SelladoArsenalComun.Blanco * (0.65f * fogonazo * fogonazo),
                        new Vector2(420f * fogonazo * esc + 40f, 420f * fogonazo * esc + 40f));
                }
                VFXCore.FlushAdditive();

                // LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA
                float frente = nova / (T_ONDA + 6f);
                if (frente < 1f)
                {
                    VFXCore.AbrirAdditive();
                    try
                    {
                        OndaLib.Shock(Main.spriteBatch, pantalla, frente, RADIO_NOVA, new Color(255, 200, 150),
                            0.75f * (1f - frente), semilla, 14f, OndaFalloff.Quadratic, chromatic: true);
                    }
                    catch (System.Exception exRegistro)
                    { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteEsclava.Onda", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("GiganteEsclava.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  CHISPASELLADAPROJECTILE — la chispa común: la que escupe la Estrella
    //  Hija (modo 0, recta) y la que llueve del ataque de TestSparkle (modo
    //  1, cae con vaivén determinista). ai[0] = presa+1 · ai[1] = edad ·
    //  ai[2] = modo.
    // ======================================================================
    public class ChispaSelladaProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 14; Projectile.height = 14;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 150;         // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                bool lluvia = Projectile.ai[2] >= 1f;
                Projectile.tileCollide = lluvia;                       // la lluvia muere en el suelo
                if (lluvia)
                {
                    Projectile.velocity.Y = MathHelper.Lerp(Projectile.velocity.Y, 4.2f, 0.08f);
                    Projectile.velocity.X = MathF.Sin(Projectile.ai[1] * 0.15f + Projectile.whoAmI) * 1.5f;
                }
                Projectile.rotation += 0.30f;
                if (Projectile.Center.X < 60f || Projectile.Center.X > (Main.maxTilesX - 4) * 16f ||
                    Projectile.Center.Y < 60f || Projectile.Center.Y > (Main.maxTilesY - 4) * 16f)
                    Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ChispaSellada", exRegistro); }
        }
        public override void OnKill(int timeLeft)
        {
            try { ParticlePresets.NovaFlash(Projectile.Center, 40f, SelladoArsenalComun.Blanco, SelladoArsenalComun.Oro, 10); }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ChispaSellada.Kill", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float late = 0.7f + 0.3f * MathF.Sin(t * 12f + Projectile.whoAmI);
                // LA ESTRELLA DE CUATRO PUNTAS (dos quads cruzados con degradado — R2)
                VFXCore.Begin();
                VFXCore.Quad(Projectile.Center, SelladoArsenalComun.Oro * (0.85f * late), new Vector2(22f, 6f), Projectile.rotation, VFXCore.SoftGlow);
                VFXCore.Quad(Projectile.Center, SelladoArsenalComun.Violeta * (0.70f * late), new Vector2(6f, 22f), Projectile.rotation, VFXCore.SoftGlow);
                VFXCore.Quad(Projectile.Center, SelladoArsenalComun.Blanco * 0.9f, new Vector2(8f, 8f), VFXCore.SoftGlow);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ChispaSellada.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  (b) ESTRELLAHIJASELLADAPROJECTILE — LA ESTRELLA HIJA CON ANILLO
    //  RÚNICO: un sol (RuneSunRenderer.DrawSunBody) con SU anillo
    //  (SigiloLib.AnilloRunico) que orbita al jugador y dispara 3 chispas.
    //  ai[0] = presa+1 · ai[1] = edad · rotation = el ángulo de la órbita.
    // ======================================================================
    public class EstrellaHijaSelladaProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        private const int T_VIDA = 150;
        private static readonly int[] TIROS = { 40, 80, 120 };

        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 30; Projectile.height = 30;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_VIDA + 2;    // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                float edad = Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }
                // LA ÓRBITA: gira alrededor de la presa y se CIERRA (130 → 70 px)
                Projectile.rotation += 0.045f;
                float radio = MathHelper.Lerp(130f, 70f, MathHelper.Clamp(edad / T_VIDA, 0f, 1f));
                Vector2 meta = presa.Center + Projectile.rotation.ToRotationVector2() * radio;
                Vector2 antes = Projectile.Center;
                Projectile.Center = Vector2.Lerp(Projectile.Center, meta, 0.20f);
                Projectile.velocity = Projectile.Center - antes;
                // LAS TRES CHISPAS (una por tiro — a la presa de verdad)
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    foreach (int tiro in TIROS)
                        if (edad == tiro)
                        {
                            Vector2 rumbo = (presa.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 7.5f;
                            SelladoArsenalComun.Parir(Projectile.GetSource_FromAI(), Projectile.Center, rumbo,
                                ModContent.ProjectileType<ChispaSelladaProjectile>(),
                                (int)(Projectile.damage * 0.85f), 2f, presa.whoAmI, presa.whoAmI + 1, 0f, 0f, 150);
                        }
                if (edad >= T_VIDA) Projectile.Kill();
                Projectile.netUpdate = edad % 15 == 0;
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("EstrellaHijaSellada", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float edad = Projectile.ai[1];
                float nacer = MathHelper.Clamp(edad / 12f, 0f, 1f);
                float morir = MathHelper.Clamp((T_VIDA - edad) / 16f, 0f, 1f);
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(Projectile.Center);
                // EL SOL (el cuerpo de la casa) — el renderer abre y cierra SU lote
                RuneSunRenderer.DrawSunBody(pantalla, 26f * nacer, Projectile.rotation * 2f, t,
                    new Color(255, 200, 90), new Color(200, 110, 20), new Color(255, 240, 190),
                    new Color(255, 170, 60), new Color(150, 60, 10), new Color(255, 255, 240), 0.9f, morir);
                // SU ANILLO RÚNICO (la cola de mundo)
                VFXCore.Begin();
                SigiloLib.AnilloRunico(Projectile.Center, 36f * nacer, 36f * nacer * 0.38f, -0.55f, t * 0.3f,
                    8, 1.0f, t, Projectile.whoAmI % 7, SigiloLib.CuerpoOro, SigiloLib.PuntaOro, nacer * morir);
                SigiloLib.AnilloRunico(Projectile.Center, 42f * nacer, 42f * nacer * 0.5f, 0.35f, -t * 0.4f,
                    6, 0.8f, t, 2, SigiloLib.CuerpoAzul, SigiloLib.PuntaAzul, 0.8f * nacer * morir);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("EstrellaHijaSellada.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  (c) TORMENTA SOLAR — la Tormenta Nebular en manos del dios: lluvia de
    //  soles desde arriba en columnas telegrafiadas por ANILLOS EN EL SUELO.
    //  ColumnaNebularSellado = la marca de la columna (no daña) ·
    //  SolNebularSellado = el sol que cae (hostil, muere en el suelo) ·
    //  TormentaSolarSellado = el director (la banda de bruma arriba).
    // ======================================================================
    public class ColumnaNebularSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 10; Projectile.height = 10;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = false;   // la marca no daña: el sol sí
            Projectile.penetrate = -1;
            Projectile.timeLeft = 200;         // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                if (Projectile.ai[1] >= Projectile.ai[2]) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ColumnaNebularSellado", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float prog = MathHelper.Clamp(Projectile.ai[1] / MathF.Max(1f, Projectile.ai[2]), 0f, 1f);
                float late = 0.7f + 0.3f * MathF.Sin(t * 10f);
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(Projectile.Center);
                // EL ANILLO EN EL SUELO (elipse tumbada — la marca de la columna)
                VFXCore.Begin();
                SigiloLib.AnilloRunico(Projectile.Center, 44f * MathHelper.Lerp(0.5f, 1f, prog), 14f * MathHelper.Lerp(0.5f, 1f, prog),
                    0f, t * 0.7f, 8, 0.9f, t, Projectile.whoAmI % 5, SigiloLib.CuerpoAzul, SelladoArsenalComun.PuntaRoja, late);
                VFXCore.FlushAdditive();
                // LA LÍNEA DE CAÍDA (OndaLib.Telegrafo — directo al lote aditivo)
                VFXCore.AbrirAdditive();
                try
                {
                    OndaLib.Telegrafo(Main.spriteBatch, pantalla + new Vector2(0f, -560f), pantalla, prog,
                        new Color(200, 120, 255), 3f);
                }
                catch (System.Exception exRegistro)
                { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ColumnaNebular.Telegrafo", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ColumnaNebularSellado.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    public class SolNebularSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 26; Projectile.height = 26;
            Projectile.tileCollide = true;     // muere en el suelo — como la lluvia vanilla
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 110;         // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                Projectile.rotation += 0.12f;
                if (Projectile.Center.Y > (Main.maxTilesY - 4) * 16f) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("SolNebularSellado", exRegistro); }
        }
        public override void OnKill(int timeLeft)
        {
            try
            {
                ParticlePresets.NovaFlash(Projectile.Center, 70f, SelladoArsenalComun.Blanco, SelladoArsenalComun.Violeta, 12);
                if (!Main.dedServ && Main.rand.NextBool(2))
                {
                    var d = Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame, new Vector2(0f, -1.5f), 130, SelladoArsenalComun.Violeta, 0.9f);
                    d.noGravity = true;
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("SolNebularSellado.Kill", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(Projectile.Center);
                // EL SOL NEBULAR (violeta — el de la tormenta) con SU lote propio
                RuneSunRenderer.DrawSunBody(pantalla, 22f, Projectile.rotation, t,
                    new Color(190, 110, 255), new Color(90, 30, 160), new Color(240, 220, 255),
                    new Color(160, 70, 255), new Color(60, 10, 110), new Color(255, 250, 255));
                // LA COLA DE FILAMENTO (R1: cero sprites de rayo — RayoStrip)
                Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitY);
                Vector2 cola = pantalla - dir * 70f;
                Vector2[] pts = { cola, (cola + pantalla) * 0.5f + new Vector2(3f * MathF.Sin(t * 14f + Projectile.whoAmI), 0f), pantalla };
                RayoStrip.Filamento(pts, 5f, SelladoArsenalComun.Violeta, SelladoArsenalComun.Blanco, 0.8f,
                    StormTaper.Center, Projectile.whoAmI * 31, (int)(t * 60f) >> 1, suavizar: false, crackle: true);
                VFXCore.CerrarLoteSiAbierto();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("SolNebularSellado.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    public class TormentaSolarSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        private const int T_MARCA = 45, T_VIDA = 130;
        public const int COLUMNAS = 7;
        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 10; Projectile.height = 10;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = false;   // el director no daña: los soles sí
            Projectile.netImportant = true;
            Projectile.timeLeft = T_VIDA;     // R23
            Projectile.penetrate = -1;
        }
        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                float edad = Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }
                if (edad == 1f && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // LAS COLUMNAS alrededor de la presa (la marca en el SUELO de verdad)
                    for (int k = 0; k < COLUMNAS; k++)
                    {
                        float dx = (k - (COLUMNAS - 1) * 0.5f) * 110f + Main.rand.NextFloat(-18f, 18f);
                        Vector2 x = new Vector2(presa.Center.X + dx, 0f);
                        int suelo = SelladoArsenalComun.SueloBajo(x with { Y = presa.Center.Y });
                        Vector2 marca = new Vector2(x.X, suelo);
                        SelladoArsenalComun.Parir(Projectile.GetSource_FromAI(), marca, Vector2.Zero,
                            ModContent.ProjectileType<ColumnaNebularSelladoProjectile>(), 0, 0f, presa.whoAmI,
                            0f, 0f, T_MARCA + 90f, T_MARCA + 92);
                    }
                }
                    // LA LLUVIA: al cumplirse la marca cae UN sol por columna (desde 620 px arriba)
                if (edad == T_MARCA && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SelladoArsenalComun.Sonido("Latigazo", Projectile.Center, 0.6f);
                    int tipoSol = ModContent.ProjectileType<SolNebularSelladoProjectile>();
                    for (int i = 0; i < Main.maxProjectiles; i++)
                    {
                        Projectile m = Main.projectile[i];
                        if (m == null || !m.active || m.type != ModContent.ProjectileType<ColumnaNebularSelladoProjectile>()) continue;
                        SelladoArsenalComun.Parir(Projectile.GetSource_FromAI(), new Vector2(m.Center.X, m.Center.Y - 620f),
                            new Vector2(0f, 13f), tipoSol, Projectile.damage, 2f, presa.whoAmI, 0f, 0f, 0f, 110);
                    }
                }
                if (edad >= T_VIDA) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TormentaSolarSellado", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float prog = MathHelper.Clamp(Projectile.ai[1] / T_MARCA, 0f, 1f);
                // LA BANDA DE BRUMA ARRIBA (R3: BrumaFX; R24: bruma pequeña y barata)
                BrumaFX.BeginMass();
                try
                {
                    for (int k = 0; k < COLUMNAS; k++)
                    {
                        float dx = (k - (COLUMNAS - 1) * 0.5f) * 110f;
                        float h = VFXCore.Hash01(Projectile.whoAmI, k, 5);
                        Vector2 pos = SelladoArsenalComun.EnPantalla(Projectile.Center) + new Vector2(dx, -560f + 10f * h);
                        BrumaFX.Cloud(pos, 70f + 20f * h, new Color(52, 24, 84), Projectile.whoAmI * 7 + k, t + k * 0.5f, 3,
                            alpha: 0.35f * prog);
                    }
                }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exEnd) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TormentaSolar.End", exEnd); }
                    VFXCore.CerrarLoteSiAbierto();
                }
                VFXCore.Begin();
                VFXCore.Quad(Projectile.Center, SelladoArsenalComun.Violeta * (0.12f * prog), new Vector2(220f, 90f), VFXCore.SoftGlow);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("TormentaSolarSellado.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  (d) DIMENSIONNEGRASELLADAPROJECTILE — EL AGUJERO NEGRO DEL GRIMORIO
    //  (las varitas *BlackHole* de Cosmic): un punto de bruma que ATRAE a
    //  la presa (fuerza SUAVE: 0,28 px/t² en el centro, nula a 420 px —
    //  jamás infinita) durante 2 s, retícula de 0,4 s y UN rayo LumenLib.Ray.
    //  ai[0] = presa+1 · ai[1] = edad · ai[2] = tramo (0 atracción · 1
    //  retícula · 2 rayo · 3 fin) · rotation = el ángulo del rayo.
    // ======================================================================
    public class DimensionNegraSelladaProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        private const int T_ATRAER = 120, T_RETICULA = 24, T_RAYO = 12, T_FIN = 20;
        private const float LARGO_RAYO = 900f, ANCHO_LINEA = 18f, FUERZA = 0.28f, ALCANCE = 420f;

        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 36; Projectile.height = 36;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_ATRAER + T_RETICULA + T_RAYO + T_FIN + 2;   // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                float edad = ++Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }
                float tramo = Projectile.ai[2];
                if (tramo == 0f)
                {
                    // LA ATRACCIÓN SUAVE (SP/servidor): nunca tira más de 0,28 px/t² y
                    // nada si la presa ya va rápida — se resiste caminando
                    Vector2 hacia = Projectile.Center - presa.Center;
                    float d = hacia.Length();
                    if (Main.netMode != NetmodeID.MultiplayerClient && d > 12f && d < ALCANCE && presa.velocity.Length() < 9f)
                        presa.velocity += hacia.SafeNormalize(Vector2.Zero) * (FUERZA * (1f - d / ALCANCE));
                    // el punto deriva hacia la presa para no quedarse atrás
                    Vector2 acecho = presa.Center - Projectile.Center;
                    if (acecho.LengthSquared() > 150f * 150f)
                        Projectile.velocity = Vector2.Lerp(Projectile.velocity, acecho.SafeNormalize(Vector2.UnitX) * 1.6f, 0.05f);
                    else Projectile.velocity *= 0.92f;
                    if (edad >= T_ATRAER) Projectile.ai[2] = 1f;
                }
                else if (tramo == 1f)
                {
                    Projectile.velocity *= 0.90f;
                    if (edad == T_ATRAER + 1f) Projectile.rotation = (presa.Center - Projectile.Center).ToRotation();  // el rayo se FIJA aquí
                    if (edad >= T_ATRAER + T_RETICULA) Projectile.ai[2] = 2f;
                }
                else if (tramo == 2f)
                {
                    Vector2 dir = Projectile.rotation.ToRotationVector2();
                    if (edad == T_ATRAER + T_RETICULA + 1f)
                    {
                        SelladoArsenalComun.Sonido("Rayo", Projectile.Center);
                        Projectile.localAI[1] = 0f;
                    }
                    if (Projectile.localAI[1] == 0f && SelladoArsenalComun.EnLaLinea(presa.Center, Projectile.Center, dir, LARGO_RAYO, ANCHO_LINEA))
                    {
                        Projectile.localAI[1] = 1f;
                        SelladoArsenalComun.Golpear(presa, Projectile, Projectile.damage);
                    }
                    if (edad >= T_ATRAER + T_RETICULA + T_RAYO) Projectile.ai[2] = 3f;
                }
                else if (edad >= T_ATRAER + T_RETICULA + T_RAYO + T_FIN) Projectile.Kill();
                Projectile.netUpdate = edad % 10 == 0;
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("DimensionNegraSellada", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float edad = Projectile.ai[1];
                float tramo = Projectile.ai[2];
                float nacer = MathHelper.Clamp(edad / 16f, 0f, 1f);
                float morir = tramo >= 3f ? MathHelper.Clamp(1f - (edad - T_ATRAER - T_RETICULA - T_RAYO) / T_FIN, 0f, 1f) : 1f;
                float alfa = nacer * morir;
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(Projectile.Center);
                int seed = Projectile.whoAmI * 17 + 3;

                // EL PUNTO DE BRUMA (R3): siete masas oscuras en espiral + el núcleo negro
                BrumaFX.BeginMass();
                try
                {
                    for (int k = 0; k < 7; k++)
                    {
                        float ang = t * 1.5f + k * (MathHelper.TwoPi / 7f);
                        float r = 26f + 14f * VFXCore.Hash01(seed, k, 2);
                        Vector2 pos = pantalla + ang.ToRotationVector2() * (18f + 10f * VFXCore.Hash01(seed, k, 9));
                        BrumaFX.Puff(pos, r, new Color(52, 24, 84), seed + k * 13, t, 0.55f * alfa);
                    }
                    BrumaFX.Puff(pantalla, 20f, new Color(8, 4, 16), seed + 99, t, 0.95f * alfa, 0.4f);
                }
                catch (System.Exception exRegistro)
                { global::AethonMod.Content.Systems.RegistroSistema.Fallo("DimensionNegra.Bruma", exRegistro); }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exEnd) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("DimensionNegra.End", exEnd); }
                    VFXCore.CerrarLoteSiAbierto();
                }

                // LA RETÍCULA Y EL RAYO (directo al lote aditivo — R49 · R1)
                if (tramo >= 1f && tramo < 3f)
                {
                    VFXCore.AbrirAdditive();
                    try
                    {
                        Vector2 dir = Projectile.rotation.ToRotationVector2();
                        if (tramo == 1f)
                            LumenLib.Telegraph(Main.spriteBatch, pantalla, dir, LARGO_RAYO, SelladoArsenalComun.RojoSello,
                                MathHelper.Clamp((edad - T_ATRAER) / T_RETICULA, 0f, 1f));
                        else
                            LumenLib.Ray(Main.spriteBatch, pantalla, dir, LARGO_RAYO, 30f, SelladoArsenalComun.Violeta, 0.95f, 0.9f);
                    }
                    catch (System.Exception exRegistro)
                    { global::AethonMod.Content.Systems.RegistroSistema.Fallo("DimensionNegra.Rayo", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }

                // EL CÍRCULO DE AGUJERO NEGRO (el sello del escuadrón — la cola de mundo)
                VFXCore.Begin();
                SigiloLib.AnilloRunico(Projectile.Center, 48f * nacer, 48f * nacer * 0.5f, 0.4f, -t * 0.6f, 8, 1.0f, t, 3,
                    SigiloLib.CuerpoAzul, SigiloLib.PuntaAzul, alfa);
                VFXCore.Quad(Projectile.Center, SelladoArsenalComun.Violeta * (0.25f * alfa), new Vector2(90f, 90f), VFXCore.SoftGlow);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("DimensionNegra.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  (e) COMETAECLIPSESELLADOPROJECTILE — EL COMETA DEL ECLIPSE (varitas
    //  Eclipse*/LivingComet*/CometaErrante*): cruza en diagonal con una
    //  COLA DE QUADS (degradado SoftGlow — R2) DOS veces: al pasar de largo
    //  renace en la otra esquina y vuelve a cruzar. ai[0] = presa+1 ·
    //  ai[1] = edad · ai[2] = pasadas hechas.
    // ======================================================================
    public class CometaEclipseSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        private const int RASTRO = 14;
        private const float VELOCIDAD = 14f;
        private readonly Vector2[] _rastro = new Vector2[RASTRO];

        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 34; Projectile.height = 34;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 420;        // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                float edad = ++Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }
                for (int i = RASTRO - 1; i > 0; i--) _rastro[i] = edad <= 1f ? Projectile.Center : _rastro[i - 1];
                _rastro[0] = Projectile.Center;
                float dist = Vector2.Distance(presa.Center, Projectile.Center);
                if (dist < 420f) Projectile.localAI[0] = 1f;                 // ya pasó cerca
                if (Projectile.localAI[0] == 1f && dist > 560f)
                {
                    if (Projectile.ai[2] < 1f)
                    {
                        // LA SEGUNDA CRUZADA: renace en la otra esquina de la diagonal
                        Projectile.ai[2] = 1f;
                        Projectile.localAI[0] = 0f;
                        Vector2 cuna = presa.Center + new Vector2(720f, -520f);
                        Projectile.Center = cuna;
                        Projectile.velocity = (presa.Center - cuna).SafeNormalize(Vector2.UnitX) * VELOCIDAD;
                        for (int i = 0; i < RASTRO; i++) _rastro[i] = cuna;
                        SelladoArsenalComun.Sonido("Latigazo", cuna, 0.7f);
                    }
                    else Projectile.Kill();
                }
                Projectile.rotation = Projectile.velocity.ToRotation();
                Projectile.netUpdate = edad % 6 == 0;
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("CometaEclipseSellado", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                // LA COLA DE QUADS: catorce luces que se apagan desde la cabeza
                VFXCore.Begin();
                for (int i = RASTRO - 1; i >= 0; i--)
                {
                    float f = 1f - i / (float)RASTRO;
                    float s = (8f + 26f * f) * (0.9f + 0.1f * VFXCore.Hash01(Projectile.whoAmI, i, 4));
                    Color c = i < 3 ? SelladoArsenalComun.Blanco : SelladoArsenalComun.Violeta;
                    VFXCore.Quad(_rastro[i], c * (0.55f * f), new Vector2(s, s), VFXCore.SoftGlow);
                }
                VFXCore.FlushAdditive();

                // LA CABEZA (directo al lote aditivo — LumenLib)
                VFXCore.AbrirAdditive();
                try { LumenLib.Bloom(Main.spriteBatch, SelladoArsenalComun.EnPantalla(Projectile.Center), 46f, SelladoArsenalComun.Blanco, 0.9f); }
                catch (System.Exception exRegistro)
                { global::AethonMod.Content.Systems.RegistroSistema.Fallo("CometaEclipse.Bloom", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("CometaEclipseSellado.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  ANILLOPRUEBASSELLADOPROJECTILE — «EL ANILLO DE PRUEBAS». ARMA QUE NO
    //  SE ACTIVA PARA EL JUGADOR: TestMagicRing / TestMagicRingV2
    //  (Content/Weapons/TestAdvanced.cs — las «armas de prueba» de la casa,
    //  sólo viven en la bolsa del probador). Su idea — el ANILLO mágico —
    //  se vuelve hostil: dieciséis estrellas de quads que CIERRAN sobre el
    //  punto donde estaba la presa. ai[0] = presa+1 · ai[1] = edad.
    // ======================================================================
    public class AnilloPruebasSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        private const int T_CIERRE = 90, T_SOSTEN = 30, ESTRELLAS = 16;
        private const float R_INICIO = 230f, R_FIN = 36f;

        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 12; Projectile.height = 12;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_CIERRE + T_SOSTEN + 2;   // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                float edad = ++Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }
                Projectile.rotation += 0.07f;
                float radio = MathHelper.Lerp(R_INICIO, R_FIN, MathHelper.Clamp(edad / T_CIERRE, 0f, 1f));
                // EL DAÑO: la presa que se queda en el camino del aro (golpe cada 15 t)
                if (edad % 15f == 0f && MathF.Abs(presa.Center.Distance(Projectile.Center) - radio) < 16f)
                    SelladoArsenalComun.Golpear(presa, Projectile, Projectile.damage);
                if (edad >= T_CIERRE + T_SOSTEN) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AnilloPruebasSellado", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float edad = Projectile.ai[1];
                float radio = MathHelper.Lerp(R_INICIO, R_FIN, MathHelper.Clamp(edad / T_CIERRE, 0f, 1f));
                float alfa = MathHelper.Clamp((T_CIERRE + T_SOSTEN - edad) / 16f, 0f, 1f);
                float late = 0.75f + 0.25f * MathF.Sin(t * 11f);
                VFXCore.Begin();
                SigiloLib.AnilloRunico(Projectile.Center, radio, radio, 0f, Projectile.rotation, ESTRELLAS,
                    MathF.Max(radio / 52f, 0.25f) * 1.3f, t, Projectile.whoAmI % 7, SelladoArsenalComun.Oro, SelladoArsenalComun.PuntaRoja, alfa);
                for (int k = 0; k < ESTRELLAS; k++)
                {
                    float ang = Projectile.rotation + k * (MathHelper.TwoPi / ESTRELLAS);
                    float h = VFXCore.Hash01(Projectile.whoAmI, k, 8);
                    Vector2 pos = Projectile.Center + ang.ToRotationVector2() * (radio + 4f * h);
                    Color c = k % 2 == 0 ? SelladoArsenalComun.Oro : SelladoArsenalComun.Violeta;   // la pareja de colores del arma de prueba
                    VFXCore.Quad(pos, c * (0.85f * alfa * late), new Vector2(22f, 22f), ang, VFXCore.SoftGlow);
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AnilloPruebasSellado.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  MIRADASELLADAPROJECTILE — «LA MIRADA SELLADA». ARMA QUE NO SE ACTIVA
    //  PARA EL JUGADOR: ElOjoQueMira (Content/Weapons/Ojos/ — sin bolsa de
    //  categoría ni receta): «EL OJO APARECE CERCA DEL ENEMIGO» y dispara
    //  LaMiradaRayo desde su pupila. Aquí: el ojo nace a 160 px de la presa,
    //  la MIRA 0,6 s (la pupila la sigue — el último 0,2 s queda clavada) y
    //  suelta EL TAJO DE RAYO (LumenLib.Ray, la carga del PrimerTrazo).
    //  ai[0] = presa+1 · ai[1] = edad · rotation = el ángulo del rayo.
    // ======================================================================
    public class MiradaSelladaProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        private const int T_MIRADA = 36, T_CLAVO = 24, T_RAYO = 10, T_FIN = 14;
        private const float LARGO_RAYO = 760f, ANCHO_LINEA = 16f;

        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 30; Projectile.height = 30;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_MIRADA + T_RAYO + T_FIN + 2;   // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                float edad = ++Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }
                if (edad <= T_MIRADA)
                {
                    Projectile.velocity *= 0.85f;
                    if (edad <= T_CLAVO) Projectile.rotation = (presa.Center - Projectile.Center).ToRotation();  // sigue… y se clava
                }
                else if (edad <= T_MIRADA + T_RAYO)
                {
                    if (edad == T_MIRADA + 1f)
                    {
                        SelladoArsenalComun.Sonido("Rayo", Projectile.Center);
                        Projectile.localAI[1] = 0f;
                    }
                    Vector2 dir = Projectile.rotation.ToRotationVector2();
                    if (Projectile.localAI[1] == 0f && SelladoArsenalComun.EnLaLinea(presa.Center, Projectile.Center, dir, LARGO_RAYO, ANCHO_LINEA))
                    {
                        Projectile.localAI[1] = 1f;
                        SelladoArsenalComun.Golpear(p3resa, Projectile, Projectile.damage);
                    }
                }
                else if (edad >= T_MIRADA + T_RAYO + T_FIN) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("MiradaSellada", exRegistro); }
        }

        /// <summary>EL OJO (el sprite del escuadrón + el iris del arma — la
        /// receta del dios y del minion): se dibuja en el lote vanilla.</summary>
        internal static void DibujarElOjo(SpriteBatch sb, Vector2 pantalla, Vector2 miraA, float esc, float alfa, float t, int seed)
        {
            VFXCore.ReabrirLoteVanilla();
            Texture2D ojoA = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/OjoEterno_Abierto").Value;
            Texture2D ojoM = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/OjoEterno_Medio").Value;
            Texture2D iris = ModContent.Request<Texture2D>("AethonMod/Content/Weapons/GrimorioHambriento_Iris").Value;
            int fase = ((int)(t * 60f) + seed * 37) % 170;
            Texture2D texOjo = fase > 156 ? ojoM : ojoA;
            sb.Draw(texOjo, pantalla, null, Color.White * alfa, 0f, texOjo.Size() * 0.5f, esc, SpriteEffects.None, 0f);
            float ang = (miraA - pantalla).ToRotation();
            Vector2 desliza = new Vector2(MathF.Cos(ang) * 7.5f, MathF.Sin(ang) * 2.5f) * esc;
            sb.Draw(iris, pantalla + new Vector2(0.7f, 2.3f) * esc + desliza, null, Color.White * (0.95f * alfa), 0f,
                iris.Size() * 0.5f, 0.41f * esc, SpriteEffects.None, 0f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float edad = Projectile.ai[1];
                float nacer = MathHelper.Clamp(edad / 10f, 0f, 1f);
                float morir = edad > T_MIRADA + T_RAYO ? MathHelper.Clamp(1f - (edad - T_MIRADA - T_RAYO) / T_FIN, 0f, 1f) : 1f;
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(Projectile.Center);
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                Vector2 miraA = presa != null ? SelladoArsenalComun.EnPantalla(presa.Center) : pantalla + Projectile.rotation.ToRotationVector2() * 100f;

                // LA BRUMA QUE LO ENVUELVE (R3)
                BrumaFX.BeginMass();
                try { BrumaFX.Cloud(pantalla, 34f, new Color(52, 24, 84), Projectile.whoAmI * 7 + 1, t, 4, alpha: 0.45f * nacer * morir); }
                catch (System.Exception exRegistro)
                { global::AethonMod.Content.Systems.RegistroSistema.Fallo("MiradaSellada.Bruma", exRegistro); }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exEnd) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("MiradaSellada.End", exEnd); }
                    VFXCore.CerrarLoteSiAbierto();
                }

                // LA RETÍCULA Y EL TAJO (directo al lote aditivo)
                if (edad <= T_MIRADA + T_RAYO)
                {
                    VFXCore.AbrirAdditive();
                    try
                    {
                        Vector2 dir = Projectile.rotation.ToRotationVector2();
                        if (edad <= T_MIRADA)
                            LumenLib.Telegraph(Main.spriteBatch, pantalla, dir, LARGO_RAYO, SelladoArsenalComun.RojoSello,
                                MathHelper.Clamp(edad / T_MIRADA, 0f, 1f));
                        else
                            LumenLib.Ray(Main.spriteBatch, pantalla, dir, LARGO_RAYO, 26f, SelladoArsenalComun.Blanco, 1f, 1f);
                    }
                    catch (System.Exception exRegistro)
                    { global::AethonMod.Content.Systems.RegistroSistema.Fallo("MiradaSellada.Rayo", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }
                DibujarElOjo(Main.spriteBatch, pantalla, miraA, 1.6f * nacer, morir, t, Projectile.whoAmI);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("MiradaSellada.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  OCHOSELLADOPROJECTILE — «LOS OCHOS SELLADOS» (ATAQUE NUEVO). Ocho ojos
    //  de bruma se abren alrededor de la presa, la miran con RETÍCULA de
    //  0,6 s (los primeros 0,4 s siguen, los últimos 0,2 s quedan clavados)
    //  y disparan sus rayos. ai[0] = presa+1 · ai[1] = edad · ai[2] = índice.
    // ======================================================================
    public class OchoSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";
        public const int OCHOS = 8;
        private const int T_RETICULA = 36, T_CLAVO = 24, T_RAYO = 10, T_FIN = 14;
        private const float LARGO_RAYO = 700f, ANCHO_LINEA = 15f;

        public override void SetStaticDefaults() { }
        public override void SetDefaults()
        {
            Projectile.width = 24; Projectile.height = 24;
            Projectile.tileCollide = false;
            Projectile.friendly = false; Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_RETICULA + T_RAYO + T_FIN + 2;   // R23
            Projectile.netImportant = true;
        }
        public override void AI()
        {
            try
            {
                float edad = ++Projectile.ai[1];
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                if (presa == null) { Projectile.Kill(); return; }
                if (edad <= T_RETICULA)
                {
                    if (edad <= T_CLAVO) Projectile.rotation = (presa.Center - Projectile.Center).ToRotation();  // sigue… y se clava
                }
                else if (edad <= T_RETICULA + T_RAYO)
                {
                    if (edad == T_RETICULA + 1f)
                    {
                        if (Projectile.ai[2] < 0.5f) SelladoArsenalComun.Sonido("Rayo", Projectile.Center);
                        Projectile.localAI[1] = 0f;
    (int)(Projectile.damage * 0.40f)
                    }
                    Vector2 dir = Projectile.rotation.ToRotationVector2();
                    if (Projectile.localAI[1] == 0f && SelladoArsenalComun.EnLaLinea(presa.Center, Projectile.Center, dir, LARGO_RAYO, ANCHO_LINEA))
                    {
                        Projectile.localAI[1] = 1f;
                        SelladoArsenalComun.Golpear(presa, Projectile, Projectile.damage);
                    }
                }
                else if (edad >= T_RETICULA + T_RAYO + T_FIN) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("OchoSellado", exRegistro); }
        }
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                float edad = Projectile.ai[1];
                float abrir = MathHelper.Clamp(edad / 14f, 0f, 1f);
                float morir = edad > T_RETICULA + T_RAYO ? MathHelper.Clamp(1f - (edad - T_RETICULA - T_RAYO) / T_FIN, 0f, 1f) : 1f;
                Vector2 pantalla = SelladoArsenalComun.EnPantalla(Projectile.Center);
                Player presa = SelladoArsenalComun.PresaDe(Projectile);
                Vector2 miraA = presa != null ? SelladoArsenalComun.EnPantalla(presa.Center) : pantalla + Projectile.rotation.ToRotationVector2() * 100f;

                // LA BRUMA QUE LO ABRE (R3)
                BrumaFX.BeginMass();
                try { BrumaFX.Cloud(pantalla, 26f, new Color(52, 24, 84), Projectile.whoAmI * 5 + 2, t, 3, alpha: 0.40f * abrir * morir); }
                catch (System.Exception exRegistro)
                { global::AethonMod.Content.Systems.RegistroSistema.Fallo("OchoSellado.Bruma", exRegistro); }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exEnd) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("OchoSellado.End", exEnd); }
                    VFXCore.CerrarLoteSiAbierto();
                }

                // LA RETÍCULA Y EL RAYO
                if (edad <= T_RETICULA + T_RAYO)
                {
                    VFXCore.AbrirAdditive();
                    try
                    {
                        Vector2 dir = Projectile.rotation.ToRotationVector2();
                        if (edad <= T_RETICULA)
                            LumenLib.Telegraph(Main.spriteBatch, pantalla, dir, LARGO_RAYO, SelladoArsenalComun.RojoSello,
                                MathHelper.Clamp(edad / T_RETICULA, 0f, 1f));
                        else
                            LumenLib.Ray(Main.spriteBatch,_palette skipifE }            }
                    catch (System.Exception exRegistro)
                    { global::AethonMod.Content.Systems.RegistroSistema.Fallo("OchoSellado.Rayo", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }
                MiradaSelladaProjectile.DibujarElOjo(Main.spriteBatch, pantalla, miraA, 1.1f * abrir, morir, t, Projectile.whoAmI);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("OchoSellado.Draw", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  SELLOINVERTIDOSELLADOPROJECTILE — «EL SELLO INVERTIDO» (ATAQUE
    //  NUEVO). Un anillo rúnico GIGANTE que gira al revés y lanza runas en
    //  espiral en tres andanadas: 5 − 3 − 2. ai[0] = presa+1 · ai[1] = edad.
    // ======================================================================
    //  RUNASPIRALSELLADAPROJECTILE — la runa: sale del aro y se curva
    //  (espiral: 0,035 rad/t). ai[0] = presa+1 · ai[1] = edad · ai[2] = sentido.
    // ======================================================================
    public class SelloInvertidoSelladoProjectile : ModProjectile
    { } placeholder

    // ======================================================================
    //  PAGINAARRANCADASELLADAPROJECTILE — «LA PÁGINA ARRANCADA» (ATAQUE
    //  NUEVO). La sombra de una página arrancada del libro: el dibujo es la
    //  receta de SombraPaginaProjectile (columna viva + masa lisa + bruma de
    //  columna), la raíz es el propio dios; persigue en CADENAS DE 3 (apunta
    //  0,33 s, embiste 0,67 s). ai[0] = dios+1 · ai[1] = edad · ai[2] = cadena.
    // ======================================================================
    public class PaginaArrancadaSelladaProjectile : ModProjectile
    { } placeholder

    // ======================================================================
    //  (FIN DEL ARSENAL)
    // ======================================================================
}
