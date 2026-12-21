using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using AethonMod.Content.Effects.Bruma;

namespace AethonMod.Content.Projectiles
{
    // ======================================================================
    //  LA LLEGADA (v6.51.0) — EL NUEVO NACIMIENTO DEL GRIMORIO (la letra:
    //  «creo que lo mejor es que el grimorio simplemente caiga sin dañar
    //  el mapa, o sea no hay cráteres ni caída, será algo como un
    //  aparecimiento, en vez de la caída será la llegada, y consiste en
    //  mucha bruma hasta el punto de que no se pueda ver como el grimorio
    //  aparece y luego la bruma se disipa dejando al grimorio dormido
    //  flotando a la espera del jugador, el jugador toma al grimorio y el
    //  lugar donde estaba queda limpio sin bruma sin rastro de cómo
    //  llegó»).
    //
    //  EL COMETA Y EL CRÁTER MURIERON: este proyectil es la ESCENA —
    //  nace sobre el punto elegido (32–64 tiles a un lado del
    //  destinatario, la superficie de esa columna), hace CRECER un MAR
    //  DE BRUMA violeta-negra (3 s: nadie ve cómo el libro llega), al
    //  pico ENGENDRA al Grimorio Dormido DENTRO de la niebla (la
    //  autoridad lo registra: la pendiente + su libro) y luego la bruma
    //  SE DISIPA sola (~2,3 s) dejando al dormido flotando con sus Zzz.
    //  NI UNA TILE del mundo se toca — el mapa queda INTACTO (la cura
    //  del cráter de la .117-.130).
    //
    //  El destino viaja en ai[1]/ai[2] (X/1000, Y/1000 — la convención
    //  del cometa) y el destinatario es el owner.
    // ======================================================================
    public class BrumaDeLlegadaProyectil : ModProjectile
    {
        /// <summary>La BRUMA CRECE durante 3 segundos (nadie ve nada).</summary>
        private const int T_CRECE = 180;

        /// <summary>La bruma se disipa durante ~2,3 s (el dormido asoma).</summary>
        private const int T_DISIPA = 140;

        /// <summary>El pico de la nube (px de radio).</summary>
        private const float RADIO = 170f;

        public override string Texture => "AethonMod/Content/Effects/Procedural/ResplandorSuave";

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 160;
            Projectile.height = 160;
            Projectile.friendly = true;
            Projectile.damage = 0;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;      // la bruma lo atraviesa TODO
            Projectile.ignoreWater = true;
            Projectile.timeLeft = T_CRECE + T_DISIPA + 10;
            Projectile.netImportant = true;      // la escena es de todos los cables
        }

        public override void AI()
        {
            // EL RELOJ DE LA ESCENA (localAI no viaja: cada pantalla la
            // vive a su tiempo — la NATIVIDAD del dormido la decide la
            // AUTORIDAD con su propio reloj, idéntico por construcción).
            Projectile.localAI[0] += 1f;
            float t = Projectile.localAI[0];

            // LA ESCENA NO SE MUEVE: flota sobre su punto (el destino en
            // ai[1]/ai[2] — nació ahí y ahí se queda).
            Projectile.velocity = Vector2.Zero;

            // LA LUZ DE LA BRUMA (violeta tenue: algo está naciendo).
            float pulso = 0.5f + 0.5f * MathF.Sin((float)Main.time * 0.06f);
            float intensidad = t < T_CRECE ? t / T_CRECE : 1f - (t - T_CRECE) / T_DISIPA;
            intensidad = MathHelper.Clamp(intensidad, 0f, 1f);
            Lighting.AddLight(Projectile.Center,
                0.20f * intensidad * (0.8f + 0.2f * pulso),
                0.12f * intensidad,
                0.34f * intensidad);

            // === EL PICO: EL DORMIDO NACE DENTRO DE LA NIEBLA (solo la
            //     AUTORIDAD lo engendra — la escena en cada pantalla es
            //     teatro; el NPC viaja por su propio cable netAlways). ===
            if (t >= T_CRECE && Projectile.ai[0] < 1f)
            {
                Projectile.ai[0] = 1f;   // una sola vez (viaja: todas las
                                          // pantallas saben que ya nació)
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // v6.239 — LA CURA DEL DESTINO CERO (el arnés lo
                    // destapó): en un servidor dedicado los ai del
                    // nacimiento NO viajan (la escena nació en su punto y
                    // sus ai llegaron [0, 0, 0] — el dormido nacía en la
                    // esquina del mundo y el altar moría fuera del mapa).
                    // La bruma JAMÁS SE MUEVE (velocidad cero, sin colisión,
                    // sin gravedad): SU PROPIO CENTRO es el destino — nació
                    // exactamente 60 px sobre él. El ai queda de respaldo
                    // para el día en que alguien mueva la escena.
                    Vector2 destino = new Vector2(
                        Projectile.ai[1] * 1000f, Projectile.ai[2] * 1000f);
                    if (destino == Vector2.Zero)
                        destino = new Vector2(Projectile.Center.X, Projectile.Center.Y + 60f);
                    Systems.LaCaidaSistema.RegistrarLlegada(destino, Projectile.owner);

                    // EL ALIENTO DEL NACIMIENTO (el sonido del mundo
                    // cambiando de página).
                    if (!Main.dedServ)
                        Terraria.Audio.SoundEngine.PlaySound(
                            SoundID.Item123.WithPitchOffset(-0.4f), destino);
                }
            }

            // === LOS POLVOS DE LA BRUMA (la nube respira motas). ===
            if (!Main.dedServ && Main.rand.NextBool(3))
            {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                Dust d = Dust.NewDustPerfect(Projectile.Center +
                    new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.7f) *
                    Main.rand.NextFloat(20f, RADIO * 0.9f),
                    DustID.Shadowflame,
                    new Vector2(Main.rand.NextFloat(-0.5f, 0.5f),
                        Main.rand.NextFloat(-1.1f, -0.3f)),
                    140, new Color(110, 55, 170), 0.8f);
                d.noGravity = true;
            }

            // LA DESPEDIDA: la bruma murió y NO QUEDA RASTRO (la letra).
            if (t >= T_CRECE + T_DISIPA)
                Projectile.Kill();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            try
            {
                float t = Projectile.localAI[0];

                // LA INTENSIDAD DE LA ESCENA: crece hasta el pico (nadie
                // ve NADA de lo que pasa dentro) y luego se disipa (el
                // dormido asoma entre jirones).
                float vida = t < T_CRECE
                    ? MathHelper.Clamp(t / T_CRECE, 0f, 1f)
                    : MathHelper.Clamp(1f - (t - T_CRECE) / T_DISIPA, 0f, 1f);
                // LA CURVA DEL CRECIMIENTO: primero LENTA (la sospecha),
                // luego VORAZ (el mundo se cierra de golpe).
                float crecimiento = t < T_CRECE
                    ? vida * vida * (3f - 2f * vida)
                    : 1f;
                if (vida <= 0.02f) return false;

                // ============================================================
                //  v6.51.1 — LA BRUMA DE VERDAD (la letra: «la bruma se ve
                //  mal, en vez de bruma parecen óvalos casi planos»): la
                //  cura es LA LIBRERÍA DE LA CASA — LibreriaDeSombras.Bruma, los
                //  puffs de humo fBm que se DESGARRAN de verdad (los que
                //  visten al Grimorio Dormido y a las fauces). Los óvalos
                //  eran SoftGlow estirados (discos lisos); ahora cada
                //  mechón es una NUBE VIVA con su rampa de enfriamiento y
                //  su aliento violeta — un MAR de niebla de verdad.
                // ============================================================
                VFXCore.CerrarLoteSiAbierto();
                try
                {
                    float tiempo = Main.GlobalTimeWrappedHourly;
                    int semilla = Projectile.identity % 97 + 3;
                    Vector2 centro = Projectile.Center;
                    float alfa = 0.35f + 0.65f * crecimiento;

                    // EL CORAZÓN: la nube madre (gruesa, respirando).
                    LibreriaDeSombras.Bruma(centro, RADIO * (0.55f + 0.65f * crecimiento),
                        alfa, tiempo, semilla);

                    // LOS BRAZOS: cinco nubes satélite en corro alrededor
                    // (cada una SU tamaño y SU deriva — el mar no es un
                    // círculo: es una MULTITUD).
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = i / 5f * MathHelper.TwoPi + tiempo * 0.11f
                            + semilla * 0.13f;
                        float lejos = (0.55f + 0.35f * ((i * 37 + semilla * 11) % 10) / 10f)
                            * RADIO * crecimiento;
                        Vector2 pos = centro + new Vector2(
                            MathF.Cos(ang) * lejos,
                            MathF.Sin(ang) * lejos * 0.66f);
                        LibreriaDeSombras.Bruma(pos,
                            RADIO * (0.38f + 0.30f * ((i * 53) % 7) / 7f) * crecimiento,
                            alfa * 0.85f, tiempo * 0.9f, semilla + i * 7 + 11);
                    }

                    // LA CÚPULA: dos nubes ALTAS (el techo del evento — la
                    // bruma que SUBE, porque lo que llega no viene del
                    // suelo).
                    for (int i = 0; i < 2; i++)
                    {
                        LibreriaDeSombras.Bruma(
                            centro + new Vector2((i == 0 ? -1f : 1f) * RADIO * 0.45f * crecimiento,
                                -RADIO * 0.40f * crecimiento),
                            RADIO * 0.5f * crecimiento, alfa * 0.7f,
                            tiempo * 1.1f, semilla + 31 + i * 13);
                    }

                    // === v6.51.4 — EL CORAZÓN DE BRUMA (la letra: «te-
                    //     niamos ya una buena libreria de brumas completa-
                    //     mente funcional que no ponen esos circulos pla-
                    //     nos… esos circulos planos estan mal, solo se de-
                    //     be cubrir con bruma, nada geometria plana»): LA
                    //     CEBOLLA MUERE — el "vacío central" de la .51.3
                    //     eran TRES SoftGlow concéntricos (discos lisos).
                    //     Lo que no deja ver adentro es ahora MÁS BRUMA DE
                    //     LA CASA: una nube madre GORDA (EfectoDeBruma.Cloud con
                    //     el doble de puffs y alfa alta) anidada en el
                    //     corazón — la oscuridad la pone el HUMO, no la
                    //     geometría. ===
                    try
                    {
                        // v6.198 — LA CURA DEL «Begin YA abierto»: las
                        // LibreriaDeSombras.Bruma de arriba DEVUELVEN el lote de
                        // vanilla ABIERTO (su finally lo reabre) — el
                        // BeginMass de aquí arrancaba SOBRE ese lote vivo
                        // y reventaba. Se cierra antes: el par de la casa
                        // (igual que LoteDeBruma).
                        VFXCore.CerrarLoteSiAbierto();
                        EfectoDeBruma.BeginMass();
                        EfectoDeBruma.Cloud(centro - Main.screenPosition,
                            RADIO * (0.62f + 0.5f * crecimiento),
                            LibreriaDeSombras.HumoNegro, semilla + 57, tiempo,
                            8, alpha: 0.80f * alfa);
                        EfectoDeBruma.Cloud(centro - Main.screenPosition +
                            new Vector2(0f, -RADIO * 0.1f * crecimiento),
                            RADIO * (0.40f + 0.3f * crecimiento),
                            LibreriaDeSombras.HumoVioleta, semilla + 79, tiempo * 1.15f,
                            5, alpha: 0.55f * alfa);
                    }
                    catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("BrumaDeLlegadaProyectil", exRegistro); }
                    finally
                    {
                        // v6.198 — EL CIERRE IDEMPOTENTE: el End ciego reventaba
        // si el BeginMass no llegó a abrir (la ruta de excepción).
        // CerrarLoteSiAbierto hace lo mismo sin poder fallar.
        VFXCore.CerrarLoteSiAbierto();
                        VFXCore.CerrarLoteSiAbierto();
                    }
                }
                catch { VFXCore.CerrarLoteSiAbierto(); }
                VFXCore.ReabrirLoteVanilla();

                return false;
            }
            catch { return false; }
            finally
            {
                // v6.198 — EL CONTRATO DEL LOTE (R21/R49): TODA
                // salida del PreDraw deja el lote de vanilla ABIERTO y
                // válido (el diagnóstico del barrido marcaba esta salida
                // con el lote CERRADO: el siguiente dibujo de vanilla
                // reventaba sin Begin).
                VFXCore.ReabrirLoteVanilla();
            }
        }
    }
}
