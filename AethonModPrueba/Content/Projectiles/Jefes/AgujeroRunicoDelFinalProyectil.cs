using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects;
using AethonModPrueba.Content.NPCs;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    // ======================================================================
    //  v6.250 — EL AGUJERO RÚNICO SUPREMO DEL FINAL (la carta: «de ahí
    //  aparece un potente agujero rúnico supremo con un fuerte lente
    //  gravitacional»).
    //
    //  Es un PROYECTIL hostil del dios: nace una vez en la máquina que
    //  manda al empezar la fase AGUJERO y vive leyendo el reloj del dios
    //  (por eso todas las máquinas lo ven igual y muere solo si el dios
    //  abandona su final). Lo pinta el mismo motor del arma Agujero Negro
    //  Supremo (RenderizadorDeSupremoAgujeroNegro) y está registrado en la
    //  lente gravitacional de la casa (SistemaLenteDeAgujeroNegro): la
    //  pantalla se curva alrededor de él y su núcleo se dibuja ENCIMA de la
    //  distorsión.
    //
    //  ai[0] lleva al dios; ai[1] guarda su daño de contacto (solo hiere
    //  mientras absorbe: al implotar ya no muerde).
    // ======================================================================
    public class AgujeroRunicoDelFinalProyectil : ModProjectile
    {
        /// <summary>Lo grande que es la lente frente al núcleo.</summary>
        internal const float LensRadiusMult = 3.6f;

        // El cuerpo es TODO código: esta textura solo sirve de ancla al motor
        // (jamás se ve — el PreDraw manda).
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 110;
            Projectile.height = 110;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 60;
            Projectile.netImportant = true;
            Projectile.aiStyle = -1;
        }

        public override void AI()
        {
            int quien = (int)Projectile.ai[0];
            AethonSellado dios = null;
            if (quien >= 0 && quien < Main.npc.Length && Main.npc[quien] != null && Main.npc[quien].active)
                dios = Main.npc[quien].ModNPC as AethonSellado;

            // SIN DIOS EN SU FINAL NO HAY AGUJERO
            if (dios == null || !dios.DefinitivoActivo || !AethonSellado.ViveElAgujeroFinal(dios.DefinitivoFase))
            {
                Projectile.Kill();
                return;
            }

            byte fase = dios.DefinitivoFase;
            int reloj = dios.DefinitivoReloj;
            Projectile.Center = dios.DefinitivoAncla;
            Projectile.velocity = Vector2.Zero;
            Projectile.scale = AethonSellado.EscalaDelAgujeroFinal(fase, reloj);
            Projectile.damage = fase == AethonSellado.D_AGUJERO ? (int)Projectile.ai[1] : 0;
            Projectile.timeLeft = 60;
        }

        /// <summary>Cuánto curva la lente en este tick (en el colapso se
        /// apaga antes que el agujero). Lo lee la lente de la casa.</summary>
        internal static float FuerzaDeLaLente(Projectile p)
        {
            int quien = (int)p.ai[0];
            if (quien < 0 || quien >= Main.npc.Length || Main.npc[quien] == null || !Main.npc[quien].active) return 0f;
            if (Main.npc[quien].ModNPC is not AethonSellado dios || !dios.DefinitivoActivo) return 0f;
            return AethonSellado.LenteDelAgujeroFinal(dios.DefinitivoFase, dios.DefinitivoReloj);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;

            // La lente va DETRÁS: el SistemaLenteDeAgujeroNegro pinta el
            // núcleo ENCIMA de la distorsión llamando a DrawCoreVisuals.
            if (SistemaLenteDeAgujeroNegro.LensActive)
                return false;

            // CONTRATO DE LOTE DE LA CASA: se cierra el del juego, se pinta y
            // sale con el lote de vanilla ABIERTO otra vez.
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                DrawCoreVisuals(Projectile);
            }
            catch (Exception ex)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AgujeroRunicoDelFinal", ex); }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        /// <summary>El agujero entero: el supremo dorado de siempre. Compartido
        /// entre el pase del mundo (PreDraw) y el pase posterior a la lente.
        /// CONTRATO: el SpriteBatch llega CERRADO y queda CERRADO.</summary>
        internal static void DrawCoreVisuals(Projectile p)
        {
            Vector2 drawPos = p.Center - Main.screenPosition;
            float time = Main.GlobalTimeWrappedHourly;
            int seed = p.whoAmI * 17 + 5;

            RenderizadorDeSupremoAgujeroNegro.Draw(drawPos, p.scale, time, seed);
        }

        /// <summary>Apaga todos los agujeros del final anclados a este dios
        /// (la máquina que manda, cuando el final acaba).</summary>
        internal static void ApagarLosDe(int dios)
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.ModProjectile is AgujeroRunicoDelFinalProyectil && (int)p.ai[0] == dios)
                    p.Kill();
            }
        }
    }
}
