using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Effects.Bruma;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Cosmic
{
    /// <summary>
    /// SolCoronadoProjectile — v6.190 — EL SOL RÚNICO CON CORONA SOLAR VIVA.
    ///
    /// LA LETRA: «crea una nueva arma, sera un sol runico pero intenta ponerle
    /// una corona solar, arcos solares como un sol real, o sea eso seria una
    /// bruma detras del sol con una turbulencia suave y muy concentrada» y
    /// (v6.190) «mejora la animacion y los efectos visuales del El Sol
    /// Coronado».
    ///
    /// TRES CAPAS, en este orden de dibujo (PreDraw devuelve false: el sol no
    /// tiene sprite — lo pinta todo el código):
    ///  · (a) LA CORONA DE BRUMA, DETRÁS del cuerpo: <see cref="NubesCorona"/>
    ///    nubes pequeñas de BrumaFX (humo de verdad — R3) en PANTALLA, pegadas
    ///    al limbo, que giran lentamente, aparecen y se disuelven. Luminosas
    ///    (BeginGlow): la corona es plasma que brilla; una masa (BeginMass)
    ///    ocluiría el cielo y apagaría el sol. Su brillo integrado queda por
    ///    debajo del cuerpo (el sim tools/sim_solcoronado_v6190.py lo mide).
    ///    v6.190 — LA TURBULENCIA REAL: cada nube lata con DOS senos de
    ///    frecuencias irracionales INCONMENSURABLES (distancia y radio), y
    ///    <see cref="NubesExtra"/> nubes diminutas llenan los huecos entre
    ///    puestos — la corona deja de ser un anillo giratorio y se lee plasma
    ///    hirviendo.
    ///  · (b) EL CUERPO con RuneSunRenderer.DrawSunBody (el plasma de la casa)
    ///    y su anillo rúnico (SigiloLib.AnilloRunico, en coords de MUNDO —
    ///    igual que las estrellas hijas). v6.190 — EL CUERPO LATE: el radio
    ///    respira ±3 % a 0,8 Hz (un latido lento de estrella); el anillo
    ///    rúnico NO late con él — lo rígido contra lo vivo.
    ///  · (c) LOS ARCOS SOLARES (protuberancias): <see cref="Arcos"/> lazos que
    ///    nacen de dos puntos del limbo separados 40–70°, suben en semicírculo y
    ///    vuelven a caer; cada uno vive 2–4 s y nace desfasado. v6.190 — los
    ///    pies siguen al radio QUE LATE y una PARTÍCULA DE FUEGO recorre cada
    ///    lazo de pie a apogeo a pie, una por ciclo (el plasma fluye).
    ///
    /// TODO el dibujo es determinista: la semilla (ai[0]) y el reloj propio
    /// (localAI[0], en segundos) deciden cada píxel — cero Main.rand en Draw
    /// (R5/R22). El contacto lo resuelve GolpeMotor con SU cooldown por
    /// enemigo; al morir estalla en una nova de bruma dorada.
    /// </summary>
    public class SolCoronadoProjectile : ModProjectile
    {
        // ══════════════════════════════════════════════════════════════════════
        //  LAS CONSTANTES DE LA CORONA — PÚBLICAS: el sim lee ESTE archivo
        //  (tools/sim_solcoronado_v6190.py) y comprueba la geometría antes
        //  de que el sol llegue al juego.
        // ══════════════════════════════════════════════════════════════════════
        public const float Radio = 34f;
        public const int Vida = 300;
        public const int NubesCorona = 10;
        public const float NubeRadioMin = 0.35f;
        // v6.189 — EL AJUSTE DEL SIM (tools/sim_solcoronado_v6189.py): con radio
        // 0,60 y alfa 0,18–0,35 la corona OPACABA al sol (brillo integrado 96 %
        // del cuerpo de máx, 62 % de media; la letra pide que la bruma quede
        // DETRÁS como fondo). Con estas tres cotas el sim mide 35,6 % de máx y
        // 25,7 % de media (2000 instantes × 50 semillas): la bruma se lee, el sol manda.
        public const float NubeRadioMax = 0.46f;
        public const float NubeDistMin = 1.05f;
        public const float NubeDistMax = 1.45f;
        public const float NubeAlfaMin = 0.11f;
        public const float NubeAlfaMax = 0.20f;
        public const float NubePeriodoMin = 1.5f;
        public const float NubePeriodoMax = 3f;
        public const float NubeGiroMin = 0.08f;
        public const float NubeGiroMax = 0.14f;
        public const int Arcos = 6;
        public const float ArcoAlturaMin = 1.5f;
        public const float ArcoAlturaMax = 1.9f;
        public const float ArcoVidaMin = 2f;
        public const float ArcoVidaMax = 4f;

        // ══════════════════════════════════════════════════════════════════
        //  v6.190 — LA LETRA: «mejora la animacion y los efectos visuales del
        //  El Sol Coronado». Las constantes de la VIDA nueva (el sim lee las
        //  nuevas también): la corona que hierve, el cuerpo que late, las
        //  estrellitas de la firma y el nacimiento por implosión.
        // ══════════════════════════════════════════════════════════════════
        /// <summary>Las nubes INTERMEDIAS de la corona: 4 más, pequeñas y
        /// tenues, entre los puestos de las 10 grandes — densidad sin
        /// opacar (radio ≤ 0,3 R, alfa ≤ 0,12).</summary>
        public const int NubesExtra = 4;
        public const float NubeExtraRadioMax = 0.30f;
        public const float NubeExtraAlfaMax = 0.12f;
        /// <summary>La amplitud de la TURBULENCIA real por nube: distancia y
        /// radio laten con DOS senos inconmensurables (±0,09 R y ±14 %).</summary>
        public const float TurbDist = 0.09f;
        public const float TurbRadio = 0.14f;
        /// <summary>EL CUERPO LATE: ±3 % de radio a 0,8 Hz (un latido lento
        /// de estrella). El anillo rúnico NO late con él — lo rígido contra
        /// lo vivo.</summary>
        public const float LatidoAmplitud = 0.03f;
        public const float LatidoHz = 0.8f;
        /// <summary>La partícula de fuego que recorre cada arco (un destello
        /// por ciclo, pie→apogeo→pie) y su tamaño en px.</summary>
        public const float ArcoFuegoPx = 7f;
        /// <summary>LAS ESTRELLITAS DE LA CORONA: 7 destellos diminutos de 4
        /// puntas (la firma de la casa) parpadeando en el limbo a radios
        /// 1,1–1,3 R, cada uno con SU tempo Hash01.</summary>
        public const int Estrellitas = 7;
        public const float EstrellitaPxMin = 3f;
        public const float EstrellitaPxMax = 5f;
        /// <summary>EL NACIMIENTO POR IMPLOSIÓN: en los primeros 20 ticks, 6
        /// trazos cortos caen hacia el centro desde fuera (ease-in vida² —
        /// la receta de la casa en HazConcentradoLib.SolesRunicosCarga).</summary>
        public const int NacimientoTicks = 20;
        public const int NacimientoTrazos = 6;
        public const float NacimientoDesde = 2.6f;   // en radios: dónde nacen los trazos
        /// <summary>LA NOVA v6.190: 8 micro-arcos (30–60 px) saltan del
        /// centro hacia fuera en los primeros 12 ticks — el estallido
        /// CHISPEA. El anillo rúnico expansivo crece con la onda.</summary>
        public const int NovaMicroArcos = 8;

        /// <summary>Ticks entre golpes al MISMO enemigo (≥ 12: el contacto no
        /// golpea cada tick; 24 = 0,4 s).</summary>
        public const int GolpeCooldown = 24;

        private const float RotacionPropia = 0.02f;      // rad/tick — el plasma gira sobre sí mismo
        private const int PuntosArco = 28;               // los 24–32 puntos del arco elíptico
        private const int BrumaPuffs = 3;                // cúmulos por nube: pequeña y concentrada

        /// <summary>v6.190 — LA FRECUENCIA IRRACIONAL por nube (i → 1+√2·i,
        /// truncado): la clave de la turbulencia inconmensurable. Dos senos
        /// cuyas frecuencias NO comparten período jamás repiten fase — el
        /// batido entre ellos no se sincroniza nunca y la corona hierve sin
        /// bucle visible. El Hash01 de cada nube rota la fase para que dos
        /// nubes vecinas no laten al unísono.</summary>
        private static float FrecuenciaIrreducible(int i, float salto)
        {
            // √2 es EL irracional canónico: 1,41421… jamás cae en una fracción
            // exacta de π, así que sin(ω1·t)·sin(ω2·t) con ω2/ω1 = 1+√2·i no
            // repite. Inline (sin alocaciones): la sucesión de Silverster no
            // hace falta, basta el múltiplo.
            return 1f + 1.4142136f * i + salto;
        }

        /// <summary>v6.190 — EL RADIO QUE LATE del cuerpo: ±3 % a 0,8 Hz.
        /// Un solo punto de verdad: el cuerpo, los pies de los arcos y las
        /// estrellitas del limbo leen ESTE latido (el anillo rúnico NO —
        /// lo rígido contra lo vivo).</summary>
        private float RadioLatente => Radio * (1f + LatidoAmplitud * MathF.Sin(Reloj * MathHelper.TwoPi * LatidoHz));

        /// <summary>El sol no tiene sprite: toma la textura del ítem (asset que
        /// YA vive en el .tmod — R38); PreDraw devuelve false y la pinta el código.</summary>
        public override string Texture => "AethonMod/Content/Weapons/Cosmic/SolCoronado";

        /// <summary>El cooldown de golpe por enemigo (whoAmI → tick en que vuelve a poder golpearse).</summary>
        private readonly Dictionary<int, uint> _proximoGolpe = new Dictionary<int, uint>();

        /// <summary>La semilla de ESTE sol: la echa el disparo (ai[0]); si el
        /// cable la trajo vacía, nace del identity — nunca del azar del dibujo.</summary>
        private int Semilla => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : Projectile.identity % 9973 + 1;

        /// <summary>EL RELOJ PROPIO: segundos de vida contados en localAI[0].</summary>
        private float Reloj => Projectile.localAI[0] / 60f;

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = (int)(Radio * 2f);
            Projectile.height = (int)(Radio * 2f);
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Vida;                 // R23: nace sabiendo morir (5 s)
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;              // muere al chocar con los tiles → nova
            Projectile.light = 1.2f;
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = Vida;
        }

        /// <summary>El pase de vanilla queda EN SILENCIO (el patrón de SakugaDelCielo):
        /// el contacto lo resuelve GolpeMotor con su cooldown por enemigo. Mientras
        /// dura el golpe del motor la puerta se abre SOLO para el blanco exacto —
        /// el motor llama a p.Damage() y necesita la colisión.</summary>
        public override bool? CanHitNPC(NPC target)
            => GolpeMotor.EnCurso(Projectile.whoAmI) && GolpeMotor.EsObjetivo(target.whoAmI);

        public override void AI()
        {
            // EL RELOJ: cada sol cuenta sus ticks desde que nace — la corona, los
            // lazos y el giro leen ESTE reloj (nada de azar en el dibujo: R5/R22).
            Projectile.localAI[0] += 1f;
            Projectile.rotation += RotacionPropia;
            if (Main.netMode != NetmodeID.Server)
                Lighting.AddLight(Projectile.Center, 1.0f, 0.78f, 0.38f);

            // EL CONTACTO: por el cauce del motor, con cooldown propio por enemigo.
            uint ahora = Main.GameUpdateCount;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                int id = npc.whoAmI;
                if (_proximoGolpe.TryGetValue(id, out uint hasta) && ahora < hasta) continue;
                if (!Projectile.Hitbox.Intersects(npc.Hitbox)) continue;
                GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 4f, true);
                _proximoGolpe[id] = ahora + (uint)GolpeCooldown;
            }
            // la higiene del diccionario: sin enemigos que limpiar, no crece
            if (_proximoGolpe.Count > 64) _proximoGolpe.Clear();
        }

        public override void OnKill(int timeLeft)
        {
            Vector2 centro = Projectile.Center;
            // === LA NOVA: el daño del estallido en UNA pasada por el motor (como
            //     la familia: RuneSunProjectile.OnKill) — el radio entero de la bruma.
            try
            {
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    if ((npc.Center - centro).Length() < SolCoronadoNovaProjectile.Radio)
                    {
                        GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 5f, true);
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                            npc.AddBuff(BuffID.OnFire, 180);
                    }
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Nova", exRegistro); }

            if (Main.netMode == NetmodeID.Server) return;

            // === EL NACIMIENTO DE LA NOVA: SOLO EL DUEÑO (R44 — el patrón de la
            //     casa `owner == Main.myPlayer`): si el sol muere por tiempo en
            //     un cliente, la nova la pare UNO y el alambre la lleva al resto.
            //     La onda de choque vive dentro de la nova (OndaLib.Shock). ===
            try
            {
                if (Projectile.owner == Main.myPlayer)
                {
                    Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), centro, Vector2.Zero,
                        ModContent.ProjectileType<SolCoronadoNovaProjectile>(), 0, 0f, Projectile.owner,
                        SolCoronadoNovaProjectile.Radio, 0f, Semilla);
                }
                OndaLib.Kick(3f, 8);
                Terraria.Audio.SoundEngine.PlaySound(new SoundStyle("AethonMod/Content/Sounds/SolCoronadoNova", SoundType.Sound)
                {
                    Volume = 0.9f,
                    PitchVariance = 0.04f,
                    MaxInstances = 2,
                }, centro);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Nova.Visual", exRegistro); }
        }

        // ================================================================
        //  EL DIBUJO — corona (bruma) → cuerpo (shader + anillo) → arcos
        // ================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                DibujarCorona();
                DibujarCuerpoYAnillo();
                DibujarArcos();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("SolCoronado.Dibujo", exRegistro);
            }
            // R21/R49: TODO PreDraw sale con el lote de vanilla ABIERTO y válido
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        /// <summary>El fundido de vida: nace encendiéndose (12 ticks) y muere
        /// apagándose (los últimos 30 ticks); si lo mata un tile, estalla entero.</summary>
        private float AlphaDeAhora
        {
            get
            {
                float nace = MathHelper.Clamp(Projectile.localAI[0] / 12f, 0f, 1f);
                float muere = MathHelper.Clamp(Projectile.timeLeft / 30f, 0f, 1f);
                return MathHelper.Lerp(0.6f, 1f, nace) * MathHelper.Lerp(0.5f, 1f, muere);
            }
        }

        // ── (a) LA CORONA DE BRUMA — en PANTALLA, DETRÁS del cuerpo ─────────────
        // La secuencia de lotes de BrumaNovaGiganteProjectile: cerrar el lote
        // ajeno → abrir el lote de bruma → las nubes → End → cerrar por si acaso.
        private void DibujarCorona()
        {
            Vector2 centro = Projectile.Center - Main.screenPosition;
            float t = Reloj;
            int semilla = Semilla;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                BrumaFX.BeginGlow();
                for (int i = 0; i < NubesCorona; i++)
                {
                    float giro = MathHelper.Lerp(NubeGiroMin, NubeGiroMax, VFXCore.Hash01(semilla, i, 4));
                    float periodo = MathHelper.Lerp(NubePeriodoMin, NubePeriodoMax, VFXCore.Hash01(semilla, i, 5));
                    float fase = VFXCore.Hash01(semilla, i, 1) * MathHelper.TwoPi;
                    // v6.190 — LA TURBULENCIA REAL: DOS senos de frecuencias
                    // IRRACIONALES por nube (1+√2·i y su sucesor) — inconmensurables,
                    // el batido entre ellos JAMÁS repite. La distancia y el radio
                    // laten cada uno por su cuenta: la nube se acerca, se hincha,
                    // se aleja encogida… sin período detectable. La corona deja de
                    // ser un anillo giratorio y se lee PLASMA HIRVIENDO.
                    float w1 = FrecuenciaIrreducible(i, VFXCore.Hash01(semilla, i, 21) * 0.7f) * 1.9f;
                    float w2 = FrecuenciaIrreducible(i + 3, VFXCore.Hash01(semilla, i, 22) * 0.7f) * 1.9f;
                    float fase1 = VFXCore.Hash01(semilla, i, 23) * MathHelper.TwoPi;
                    float fase2 = VFXCore.Hash01(semilla, i, 24) * MathHelper.TwoPi;
                    float latidoDist = TurbDist * (MathF.Sin(w1 * t + fase1) + 0.6f * MathF.Sin(w2 * t + fase2));
                    float latidoRadio = 1f + TurbRadio * (MathF.Sin(w1 * 1.13f * t + fase2) + 0.6f * MathF.Sin(w2 * 0.87f * t + fase1));
                    // el ángulo: su puesto en la corona + el giro lento + la turbulencia suave (0,25 rad)
                    float ang = i / (float)NubesCorona * MathHelper.TwoPi + giro * t
                        + 0.25f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase);
                    float dist = MathHelper.Lerp(NubeDistMin, NubeDistMax, VFXCore.Hash01(semilla, i, 2)) * Radio
                        + latidoDist * Radio;
                    float radio = MathHelper.Lerp(NubeRadioMin, NubeRadioMax, VFXCore.Hash01(semilla, i, 3)) * Radio * latidoRadio;
                    // aparece y se disuelve: el alfa respira en SU período, desfasado
                    float alfa = MathHelper.Lerp(NubeAlfaMin, NubeAlfaMax,
                        0.5f + 0.5f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase));
                    Color color = Color.Lerp(new Color(255, 160, 60), new Color(255, 200, 110), VFXCore.Hash01(semilla, i, 6));
                    BrumaFX.Cloud(centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist, radio, color,
                        semilla + i * 31, t, BrumaPuffs, alpha: alfa);
                }
                // v6.190 — LAS NUBES INTERMEDIAS: 4 más, DIMINUTAS Y TENUES,
                // en los huecos entre los puestos de las 10 (ángulo intermedio
                // + SU Hash01). La corona gana densidad sin opacar: radio
                // ≤ 0,3 R y alfa ≤ 0,12 — el sim (v6190) comprueba que el
                // brillo integrado SIGUE bajo el 45 % del cuerpo.
                for (int j = 0; j < NubesExtra; j++)
                {
                    // el puesto intermedio: entre la nube j y la j+1 (reparto
                    // uniforme de los 4 huecos elegidos por SU hash)
                    int hueco = (int)(VFXCore.Hash01(semilla, 100 + j, 25) * NubesCorona) % NubesCorona;
                    float angMedio = (hueco + 0.5f) / NubesCorona * MathHelper.TwoPi;
                    float giro = MathHelper.Lerp(NubeGiroMin, NubeGiroMax, VFXCore.Hash01(semilla, 200 + j, 26));
                    float periodo = MathHelper.Lerp(NubePeriodoMin, NubePeriodoMax, VFXCore.Hash01(semilla, 200 + j, 27));
                    float fase = VFXCore.Hash01(semilla, 200 + j, 28) * MathHelper.TwoPi;
                    // la MISMA turbulencia inconmensurable (sucesión distinta — no
                    // heredan el latido de las grandes: cada una hierve a su aire)
                    float w1 = FrecuenciaIrreducible(j + 5, VFXCore.Hash01(semilla, j, 29) * 0.7f) * 1.9f;
                    float w2 = FrecuenciaIrreducible(j + 9, VFXCore.Hash01(semilla, j, 30) * 0.7f) * 1.9f;
                    float latidoDist = TurbDist * (MathF.Sin(w1 * t + fase) + 0.6f * MathF.Sin(w2 * t + fase * 1.7f));
                    float latidoRadio = 1f + TurbRadio * (MathF.Sin(w1 * 1.13f * t + fase * 1.7f) + 0.6f * MathF.Sin(w2 * 0.87f * t + fase));
                    float ang = angMedio + giro * t
                        + 0.25f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase);
                    float dist = MathHelper.Lerp(NubeDistMin, NubeDistMax, VFXCore.Hash01(semilla, 200 + j, 31)) * Radio
                        + latidoDist * Radio;
                    float radio = NubeExtraRadioMax * Radio * (0.55f + 0.45f * VFXCore.Hash01(semilla, 200 + j, 32)) * latidoRadio;
                    float alfa = NubeExtraAlfaMax * (0.55f + 0.45f * VFXCore.Hash01(semilla, 200 + j, 33));
                    Color color = Color.Lerp(new Color(255, 160, 60), new Color(255, 200, 110), VFXCore.Hash01(semilla, 200 + j, 34));
                    BrumaFX.Cloud(centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist, radio, color,
                        semilla + 977 + j * 31, t, BrumaPuffs, alpha: alfa);
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Corona", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Corona", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        // ── (b) EL CUERPO: el plasma de la casa + el anillo rúnico ─────────────
        private void DibujarCuerpoYAnillo()
        {
            float t = Reloj;
            float alphaMul = AlphaDeAhora;
            // v6.190 — EL CUERPO LATE: el radio respira ±3 % a 0,8 Hz (un
            // latido lento de estrella). La letra: «mejora la animacion y los
            // efectos visuales del El Sol Coronado» — un disco FIJO se lee
            // pegatina; un disco que late se lee ORGANISMO. El anillo rúnico
            // NO late con él (contraste: lo rígido contra lo vivo).
            float radioLatente = RadioLatente;
            // la paleta dorada: disco dorado, limbo naranja
            RuneSunRenderer.DrawSunBody(Projectile.Center - Main.screenPosition, radioLatente, Projectile.rotation, t,
                new Color(255, 200, 70), new Color(255, 120, 30), new Color(255, 90, 20),
                new Color(255, 210, 120), new Color(255, 120, 50), new Color(255, 230, 160),
                0.9f, alphaMul);

            // EL ANILLO RÚNICO — el lote aditivo de la casa (Begin/FlushAdditive),
            // centro en MUNDO como las estrellas hijas (AnillosSolaresHijos).
            // v6.190 — SIGUE RÍGIDO (Radio fijo): el sello no late — el cuerpo
            // respira DENTRO del sello, lo rígido enmarca lo vivo.
            float a = Radio * 1.18f;
            VFXCore.Begin();
            SigiloLib.AnilloRunico(Projectile.Center, a, a * 0.38f, -0.55f, t * 0.45f, 8, 0.8f, t, 0,
                SigiloLib.CuerpoOro, SigiloLib.PuntaOro, alphaMul);

            // v6.190 — LAS ESTRELLITAS DE LA CORONA: 7 destellos diminutos de
            // 4 PUNTAS (la firma de la casa — el mismo pincel del sello) que
            // parpadean en el limbo a radios 1,1–1,3 R, cada uno con SU tempo
            // Hash01. El sol CORONADO lleva su corona de estrellitas: chispas
            // fijas de firmamento alrededor del plasma. Van al MISMO lote
            // aditivo del anillo (coords de MUNDO, cero lotes extra).
            int semilla = Semilla;
            for (int e = 0; e < Estrellitas; e++)
            {
                // SU tempo: período 0,6–1,6 s y desfase propio — nunca al unísono
                float tempo = MathHelper.Lerp(0.6f, 1.6f, VFXCore.Hash01(semilla, 300 + e, 41));
                float fase = VFXCore.Hash01(semilla, 300 + e, 42) * MathHelper.TwoPi;
                float brillo = 0.35f + 0.65f * MathF.Pow(MathF.Abs(MathF.Sin(MathHelper.TwoPi * t / tempo + fase)), 3f);
                // su puesto: deriva lenta alrededor del limbo (distinta por estrella)
                float ang = VFXCore.Hash01(semilla, 300 + e, 43) * MathHelper.TwoPi
                    + (0.05f + 0.09f * VFXCore.Hash01(semilla, 300 + e, 44)) * t;
                float dist = MathHelper.Lerp(1.1f, 1.3f, VFXCore.Hash01(semilla, 300 + e, 45)) * Radio;
                float px = MathHelper.Lerp(EstrellitaPxMin, EstrellitaPxMax, VFXCore.Hash01(semilla, 300 + e, 46));
                Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
                // la cruz de 4 puntas: DOS quads finos cruzados (el pincel de
                // SolRunico4Puntas, a escala diminuta) + el corazón central
                Color blanco = new Color(255, 248, 225);
                Color dorado = new Color(255, 214, 120);
                float fino = MathF.Max(1.2f, 0.10f * px);
                VFXCore.Quad(pos, blanco * (0.85f * brillo * alphaMul), new Vector2(px * 2.2f, fino));
                VFXCore.Quad(pos, blanco * (0.85f * brillo * alphaMul), new Vector2(fino, px * 2.2f));
                VFXCore.Quad(pos, dorado * (0.45f * brillo * alphaMul), new Vector2(px, px));
            }
            VFXCore.FlushAdditive();
        }

        // ── (c) LOS ARCOS SOLARES — protuberancias que suben y vuelven a caer ──
        private void DibujarArcos()
        {
            Vector2 centro = Projectile.Center - Main.screenPosition;
            float t = Reloj;
            int semilla = Semilla;
            float fade = AlphaDeAhora;
            // v6.190 — LOS ARCOS NACEN DEL LIMBO QUE LATE: el pie medio del
            // lazo sigue al radio de AHORA (RadioLatente), no al fijo — la
            // protuberancia nace de la piel viva del sol, no de su silueta
            // de catálogo. El lazo entero respira con el cuerpo.
            float radioAhora = RadioLatente;
            // lo que va DIRECTO al lote (Capsule) se dibuja TRAS AbrirAdditive (R49)
            VFXCore.AbrirAdditive();
            try
            {
                for (int i = 0; i < Arcos; i++)
                {
                    float vida = MathHelper.Lerp(ArcoVidaMin, ArcoVidaMax, VFXCore.Hash01(semilla, i, 7));
                    float fase = VFXCore.Hash01(semilla, i, 7);
                    float altura = MathHelper.Lerp(ArcoAlturaMin, ArcoAlturaMax, VFXCore.Hash01(semilla, i, 8)) * Radio;
                    float separacion = MathHelper.Lerp(MathHelper.ToRadians(40f), MathHelper.ToRadians(70f), VFXCore.Hash01(semilla, i, 9));
                    float ancho = MathHelper.Lerp(1.5f, 2.5f, VFXCore.Hash01(semilla, i, 10));
                    // el lazo nace en SU puesto de la corona y deriva lentamente con el sol
                    float angBase = i / (float)Arcos * MathHelper.TwoPi
                        + VFXCore.Hash01(semilla, i, 11) * (MathHelper.TwoPi / Arcos) * 0.5f
                        + Projectile.rotation * 0.3f;
                    Color color = Color.Lerp(new Color(255, 150, 60), new Color(255, 220, 140), VFXCore.Hash01(semilla, i, 12));

                    // EL CICLO DEL LAZO (el reloj determinista): crece 0→1 en el primer 30 %,
                    // brilla del 30 al 60 % y se disuelve en el último 40 %.
                    float ciclo = (t / vida + fase) % 1f;
                    float e;
                    if (ciclo < 0.3f) e = Suave(ciclo / 0.3f);
                    else if (ciclo < 0.6f) e = 1f;
                    else e = 1f - Suave((ciclo - 0.6f) / 0.4f);
                    _chispaArde[i] = 0f;
                    if (e <= 0.01f) continue;

                    // LA ERUPCIÓN: el lazo SUBE desde el limbo (0,6 → 1,0 de su altura) y cae
                    float alturaAhora = altura * (0.6f + 0.4f * e);
                    Vector2 n = new Vector2(MathF.Cos(angBase), MathF.Sin(angBase));   // la radial del lazo
                    Vector2 u = new Vector2(-n.Y, n.X);                                 // la tangencial
                    // v6.190 — el pie SIGUE AL CUERPO: semicuerda y pie leen el
                    // radio latente — el arco crece y mengua con el latido
                    float piesR = radioAhora * MathF.Cos(separacion * 0.5f);
                    float semiCuerda = radioAhora * MathF.Sin(separacion * 0.5f);
                    Vector2 medio = centro + n * piesR;                                // el pie medio del lazo
                    float semiMenor = alturaAhora - piesR;                             // hasta el apogeo exacto

                    // v6.190 — EL FLUJO DE PLASMA ASCENDENTE: UNA partícula de
                    // fuego por CICLO del arco (determinista por Hash01 — su
                    // desfase de arranque). Recorre el lazo de PIE a APOGEO a
                    // PIE una sola vez por ciclo: s = frac(ciclo+arranque) hace
                    // phi = π·s (0→π: nace en un pie, apogeo al 50 %, muere en
                    // el otro). El truco de la costura: el ardor lleva sin(phi)
                    // — CERO en ambos pies — así que el salto de vuelta al primer
                    // pie ocurre con el destello APAGADO: una pasada limpia.
                    float arranque = VFXCore.Hash01(semilla, i, 47);
                    float sFuego = (ciclo + arranque) % 1f;

                    Vector2 anterior = Vector2.Zero;
                    bool hayAnterior = false;
                    for (int k = 0; k <= PuntosArco; k++)
                    {
                        float s = k / (float)PuntosArco;
                        float phi = MathF.PI * s;
                        Vector2 p = medio + u * (MathF.Cos(phi) * semiCuerda) + n * (MathF.Sin(phi) * semiMenor);
                        if (hayAnterior)
                        {
                            Vector2 seg = p - anterior;
                            float len = seg.Length();
                            if (len > 0.05f)
                            {
                                // fino en los pies, grueso en el apogeo
                                float grosor = ancho * (0.55f + 0.45f * MathF.Sin(phi));
                                // el plasma RECORRE el lazo: una onda que sube con el reloj
                                float flujo = 0.7f + 0.3f * MathF.Sin(MathHelper.TwoPi * (s * 1.5f - t * 0.6f) + fase * 6.28f);
                                float alfa = e * flujo * fade * 0.55f;
                                VFXCore.Capsule((p + anterior) * 0.5f, len, grosor, MathF.Atan2(seg.Y, seg.X),
                                    VFXCore.Tint(color, alfa));
                            }
                        }
                        anterior = p;
                        hayAnterior = true;
                    }

                    // el punto EXACTO de la partícula en el lazo (misma fórmula que
                    // los segmentos): se apila al búfer estático como OFFSET del
                    // centro y arde más al apogeo (phi = π/2), como el plasma que
                    // se acelera al subir
                    float phiFuego = MathF.PI * sFuego;
                    _chispaPos[i] = u * (MathF.Cos(phiFuego) * semiCuerda) + n * (MathF.Sin(phiFuego) * semiMenor);
                    _chispaArde[i] = e * fade * MathF.Sin(phiFuego);   // 0 en los pies, 1 en el apogeo
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Arcos", exRegistro); }
            // el lote aditivo de los lazos cierra AQUÍ (jamás un End a mano tras un Flush: R49)
            VFXCore.CerrarLoteSiAbierto();

            // v6.190 — EL VUELCO DE LAS CHISPAS Y LA IMPLOSIÓN: van al BUFFER
            // de la casa (VFXCore.Quad/Line — coords de MUNDO) con el volcado
            // aditivo canónico Begin/FlushAdditive, DESPUÉS de los lazos:
            // brillan ENCIMA de ellos.
            try
            {
                VFXCore.Begin();
                Vector2 centroMundo = Projectile.Center;
                for (int i = 0; i < Arcos; i++)
                {
                    if (_chispaArde[i] <= 0.03f) continue;
                    float arde = _chispaArde[i];
                    Color blancoCalor = new Color(255, 245, 210);
                    Color fuego = new Color(255, 170, 70);
                    Vector2 pos = centroMundo + _chispaPos[i];
                    VFXCore.Quad(pos, blancoCalor * (0.55f * arde),
                        new Vector2(ArcoFuegoPx * 1.6f, ArcoFuegoPx * 0.75f));
                    VFXCore.Quad(pos, fuego * (0.40f * arde),
                        new Vector2(ArcoFuegoPx * 2.4f, ArcoFuegoPx * 2.4f));
                }

                // v6.190 — EL NACIMIENTO POR IMPLOSIÓN: en los primeros
                // <see cref="NacimientoTicks"/> ticks, 6 trazos cortos caen
                // hacia el centro desde fuera (2,6 R) con ease-in vida² — LA
                // RECETA DE LA CASA (HazConcentradoLib.SolesRunicosCarga: la
                // contracción «lento en el borde, acelerando hacia la boca»).
                // El sol NACE contrayéndose, no apareciendo: el hechizo tira
                // del plasma hacia dentro antes de encender el disco.
                if (Projectile.localAI[0] < NacimientoTicks)
                {
                    float prog = Projectile.localAI[0] / (float)NacimientoTicks;   // 0→1
                    for (int i = 0; i < NacimientoTrazos; i++)
                    {
                        // SU ángulo fijo de nacimiento (Hash01 — determinista)
                        float ang = VFXCore.Hash01(semilla, 400 + i, 48) * MathHelper.TwoPi;
                        // LA CONTRACCIÓN: lejos → cerca con ease-in (vida²): el tirón
                        float caida = prog * prog;
                        float desde = NacimientoDesde * Radio * (0.85f + 0.3f * VFXCore.Hash01(semilla, 400 + i, 49));
                        float dist = MathHelper.Lerp(desde, Radio * 0.9f, caida);
                        // el trazo CORTO: 12–20 px apuntando AL centro (VFXCore.Line)
                        Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                        Vector2 punta = centroMundo + dir * dist;
                        Vector2 cola = punta + dir * (12f + 8f * VFXCore.Hash01(semilla, 400 + i, 50));
                        // arde con la implosión y muere al encenderse el disco
                        float arde = (1f - prog) * (0.5f + 0.5f * MathF.Sin(MathHelper.Pi * prog));
                        VFXCore.Line(cola, punta, VFXCore.Tint(new Color(255, 210, 120), 0.8f * arde * fade),
                            2.5f + 1.5f * arde);
                    }
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro) { VFXCore.CerrarLoteSiAbierto(); RegistroSistema.Fallo("SolCoronado.Chispas", exRegistro); }
        }

        private static float Suave(float x)
        {
            x = MathHelper.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        // v6.190 — EL BÚFER DE LAS CHISPAS: el offset de cada partícula de
        // fuego respecto al centro y su ardor, PREASIGNADO (la regla de la
        // casa: cero `new` por frame en Draw — el draw es single-thread, se
        // llena y se vuelca DENTRO del mismo PreDraw, sin carrera posible).
        private static readonly Vector2[] _chispaPos = new Vector2[Arcos];
        private static readonly float[] _chispaArde = new float[Arcos];
    }

    /// <summary>
    /// SolCoronadoNovaProjectile — v6.190 — LA NOVA DE BRUMA DORADA del Sol Coronado.
    /// La receta de BrumaNovaGiganteProjectile a escala pequeña: la nube MADRE
    /// (el cuerpo disolviéndose) + DIEZ cúmulos que corren al borde, crecen y
    /// derivan; encima el aliento aditivo y el fogonazo; y la onda de choque con
    /// aberración cromática (OndaLib.Shock). Radio 260 px, 40 ticks. Es
    /// cosmética: el daño lo resolvió el sol en su OnKill.
    /// v6.190 — LA LETRA: «mejora la animacion y los efectos visuales del El Sol
    /// Coronado»: (a) un ANILLO RÚNICO EXPANSIVO que crece con la onda y se
    /// desvanece con el apagón; (b) 8 MICRO-ARCOS (30–60 px) que saltan del
    /// centro hacia fuera en los primeros 12 ticks, deterministas (semilla +
    /// índice) — el estallido CHISPEA. La física del daño NO se toca (OnKill
    /// del padre ya lo resolvió).
    /// ai[0] = radio en px · ai[2] = semilla.
    /// </summary>
    public class SolCoronadoNovaProjectile : ModProjectile
    {
        public const int Radio = 260;
        public const int Vida = 40;
        private const int T_ONDA = 16;
        private const int CUMULOS = 10;

        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        private float RadioNova => MathHelper.Clamp(Projectile.ai[0], 60f, 600f);

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Vida;
            Projectile.netImportant = true;        // la pare el dueño: el alambre la lleva a todos
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = Vida;
            Projectile.velocity = Vector2.Zero;
        }

        public override void AI()
        {
            if (Main.netMode == NetmodeID.Server) return;
            float f = MathHelper.Clamp((Vida - Projectile.timeLeft) / (float)Vida, 0f, 1f);
            float arde = (1f - f) * (f < 0.15f ? f / 0.15f : 1f);
            Lighting.AddLight(Projectile.Center, 0.95f * arde, 0.70f * arde, 0.30f * arde);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            try
            {
                DibujarNova();
            }
            catch (System.Exception exRegistro)
            {
                RegistroSistema.Fallo("SolCoronadoNova", exRegistro);
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        private void DibujarNova()
        {
            float t = Main.GlobalTimeWrappedHourly;
            float edad = Vida - Projectile.timeLeft;
            float vida = MathHelper.Clamp(edad / Vida, 0f, 1f);
            float fadeIn = MathHelper.Clamp(vida * 5f, 0f, 1f);
            float apagon = 1f - vida;                            // se muere disolviéndose
            if (apagon <= 0.03f) return;

            float abre = 1f - (1f - vida) * (1f - vida) * (1f - vida);   // easeOutCubic
            float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * RadioNova;
            float esc = RadioNova / 260f;
            int semilla = (int)Projectile.ai[2] % 97 + 11;

            Vector2 centro = Projectile.Center - Main.screenPosition;
            Color masaOro = new Color(150, 85, 20);        // el humo DORADO (oscuro: la luz la pone el estallido)
            Color masaClara = new Color(210, 140, 50);     // el ámbar del interior

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                BrumaFX.BeginMass();
                // LA NUBE MADRE: el cuerpo del sol disolviéndose en humo dorado.
                if (vida < 0.35f)
                {
                    float corazon = 1f - vida / 0.35f;
                    BrumaFX.Cloud(centro, 110f * esc * (0.6f + 0.4f * corazon), masaOro,
                        semilla, t, 5, alpha: 0.55f * apagon * corazon);
                }
                // EL CÍRCULO EXTERIOR: diez cúmulos que corren al borde, crecen y derivan
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float tamano = (70f + 60f * vida) * esc;
                    BrumaFX.Cloud(pos, tamano, masaOro, semilla + 17 + k * 31, t + k * 0.53f, 3,
                        alpha: 0.58f * apagon * fadeIn);
                    BrumaFX.Cloud(pos, tamano * 0.55f, masaClara, semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2,
                        alpha: 0.34f * apagon * fadeIn);
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL ALIENTO dorado (la lectura nocturna: toda bruma oscura necesita
            // aliento aditivo) + el fogonazo inicial
            try
            {
                VFXCore.Begin();
                Color aliento = new Color(255, 200, 110);
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos, aliento * (0.13f * apagon * fadeIn * late),
                        new Vector2(70f * esc, 70f * esc));
                }
                if (edad < 10f)
                {
                    float fogonazo = 1f - edad / 10f;
                    VFXCore.Quad(Projectile.Center,
                        new Color(255, 240, 200) * (0.65f * fogonazo * fogonazo),
                        new Vector2(200f * fogonazo * esc + 40f, 200f * fogonazo * esc + 40f));
                }

                // v6.190 — (a) EL ANILLO RÚNICO EXPANSIVO: el sello del sol se
                // abre con la onda — el MISMO AnilloRunico del padre (SigiloLib,
                // coords de MUNDO, al MISMO buffer aditivo), con semiejes que
                // crecen con radioNova y se desvanecen con el apagón. El
                // estallido lleva la FIRMA del sello que lo parió.
                if (apagon > 0.05f && radioNova > 30f)
                {
                    float anchoA = radioNova * 0.92f;
                    SigiloLib.AnilloRunico(Projectile.Center, anchoA, anchoA * 0.38f, -0.55f,
                        t * 0.45f + vida * 1.2f, 8, 0.8f, t, 0,
                        SigiloLib.CuerpoOro, SigiloLib.PuntaOro, 0.85f * apagon * fadeIn);
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro) { VFXCore.CerrarLoteSiAbierto(); RegistroSistema.Fallo("SolCoronadoNova.Aliento", exRegistro); }

            // v6.190 — (b) LOS 8 MICRO-ARCOS: chispas de plasma (VFXCore.Capsule,
            // 30–60 px) que saltan del centro hacia fuera en los PRIMEROS 12
            // ticks — deterministas (semilla + índice, Hash01: SU ángulo, SU
            // longitud, SU retardo). El estallido CHISPEA antes de disolverse
            // en bruma. Van al lote aditivo directo (AbrirAdditive), como la
            // onda de choque que los sigue.
            if (edad < 12f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    for (int i = 0; i < SolCoronadoProjectile.NovaMicroArcos; i++)
                    {
                        // SU ángulo de salto, separado del de los cúmulos (la
                        // chispa no hereda el orden del humo)
                        float ang = VFXCore.Hash01(semilla, 600 + i, 51) * MathHelper.TwoPi;
                        // SU retardo 0–5 ticks: no saltan todas a la vez
                        float retardo = VFXCore.Hash01(semilla, 600 + i, 52) * 5f;
                        if (edad < retardo) continue;
                        float s = (edad - retardo) / (12f - retardo);          // 0→1 SU vida
                        // la chispa SALTA: ease-out (rápida al salir, frena al
                        // apagarse) y arde muriendo
                        float salto = 1f - (1f - s) * (1f - s);
                        float arde = (1f - s) * (1f - s);
                        float len = MathHelper.Lerp(30f, 60f, VFXCore.Hash01(semilla, 600 + i, 53)) * esc;
                        float distPie = MathHelper.Lerp(18f, 0.55f * radioNova, salto);
                        Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                        Vector2 pie = centro + dir * distPie;
                        // la chispa se ESTIRA un poco en dirección del salto
                        Vector2 punta = pie + dir * len;
                        Color chispa = Color.Lerp(new Color(255, 240, 200), new Color(255, 180, 90),
                            VFXCore.Hash01(semilla, 600 + i, 54));
                        VFXCore.Capsule((pie + punta) * 0.5f, len, 2.2f + 1.6f * arde,
                            ang, VFXCore.Tint(chispa, 0.75f * arde * fadeIn));
                    }
                }
                catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova.MicroArcos", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA (la firma de la casa)
            float frente = edad / (T_ONDA + 6f);
            if (frente < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    OndaLib.Shock(Main.spriteBatch, centro, frente, RadioNova, new Color(255, 200, 150),
                        0.6f * (1f - frente), semilla, 10f, OndaFalloff.Quadratic, chromatic: true);
                }
                catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova.Onda", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }
}
