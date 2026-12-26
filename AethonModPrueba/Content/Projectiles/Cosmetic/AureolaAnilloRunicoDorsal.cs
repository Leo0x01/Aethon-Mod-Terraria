using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Players;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Cosmetic
{
    /// <summary>
    /// AureolaAnilloRunicoDorsal — v6.37 — EL CÍRCULO RÚNICO EN LA ESPALDA.
    ///
    /// EL HALO COSMÉTICO del anillo dorsal: un proyectil sin daño pegado
    /// a su dueño que pinta LA CORONA DE CONJURO DEL VACÍO — la TRIPLE
    /// CORONA RÚNICA LITERAL de los agujeros negros (los círculos
    /// dorado/violeta/blanco con las runas de pie y sus perlas + el
    /// anillo de fotones) — detrás del cuerpo del portador.
    ///
    /// Por qué un proyectil y no una capa (v6.37 — el patrón probado de
    /// AnillosSingularesHalo): el renderer de la corona abre y CIERRA su
    /// propio SpriteBatch (el contrato de SelloVacio) — en el PreDraw de
    /// un proyectil el lote está BAJO NUESTRO CONTROL, mientras que las
    /// capas de jugador deben salir por la puerta oficial de DrawData.
    /// Y el orden de vanilla dibuja los proyectiles ANTES que los
    /// jugadores: la corona queda DETRÁS del cuerpo — colgada de LA
    /// ESPALDA, como pidió el usuario. (La v6.36 lo dibujaba por la capa
    /// BackAcc; la reconstrucción sobre la librería corregida pasa al
    /// camino del proyectil para invocar las primitivas 1:1 de LibreriaDeOrbitas.)
    ///
    /// El spawn y la vida los lleva JugadorCosmetico (el dueño local lo
    /// invoca; tML lo sincroniza — netImportant).
    /// </summary>
    public class AureolaAnilloRunicoDorsal : ModProjectile
    {
        // La textura FANTASMA de los proyectiles 100%-código (el patrón de
        // AureolaAuraPortador/AtaqueDelJefeProyectil): tML exige el asset default
        // de la clase aunque el PreDraw jamás lo dibuje — sin este override,
        // MissingResourceException y TODO el mod se desactiva al cargar
        // (la lección del client.log de la v6.50.3).
        public override string Texture => "AethonModPrueba/Content/Projectiles/Cosmetic/AureolaDeAnillosSingulares";

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;      // cosmético: no toca nada
            Projectile.penetrate = -1;
            Projectile.timeLeft = 6;          // JugadorCosmetico lo refresca
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            // SIN hide (la lección v6.35 de los desgarros: tML no dibuja
            // los proyectiles ocultos y PreDraw jamás corría).
        }

        public override void AI()
        {
            Player duenio = Main.player[Projectile.owner];

            // La corona vive mientras su dueño viva y lleve el anillo.
            if (duenio == null || !duenio.active || duenio.dead ||
                !duenio.GetModPlayer<JugadorCosmetico>().AnilloDorsal)
            {
                Projectile.Kill();
                return;
            }

            // Pegado a la espalda del portador.
            Projectile.Center = duenio.Center;
            Projectile.velocity = Vector2.Zero;
            Projectile.timeLeft = 6;

            // La luz de la corona (dorada cálida con el borde violeta).
            Lighting.AddLight(Projectile.Center, 0.20f, 0.14f, 0.06f);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            // v6.127 — LA PRESA TRAGADA: el portador está DENTRO del libro
            // (hideEntirePlayer lo oculta TODO) — el cosmético se apaga CON
            // él (la letra: «el grimorio debe devorar al jugador en su
            // conjunto… con todo lo que tiene es devorado» — nada flota
            // solo junto al festín). Renace cuando la puerta gira.
            if (global::AethonModPrueba.Content.Projectiles.Definitivas.DevoracionEterna.Tragado &&
                Projectile.owner == Main.myPlayer)
                return false;
            if (Main.dedServ) return false;

            Player duenio = Main.player[Projectile.owner];
            if (duenio == null || !duenio.active) return false;

            // EL PATRÓN A PRUEBA DE BALAS (v6.10): el lote del pase se
            // cierra, la corona abre y cierra el SUYO (aditivo con
            // GameViewMatrix), y el lote del pase se reabre TAL CUAL.
            // v6.50.11 — sonda: cierra el lote del juego SOLO si hay un Begin
            // vivo (el try{End}catch disparaba una first-chance que tML 2026.07
            // registra como "Excepción silenciosa" — 27 stacks únicos en el
            // client.log del usuario, todas capturadas: ruido de diagnóstico).
            VFXCore.CerrarLoteSiAbierto();

            // El ancla: el centro de la espalda (consciente de la
            // gravedad invertida — la corona viaja con el pecho).
            // v6.131 — Y CONSCIENTE DEL FESTÍN (la letra: «debes tomar
            // al jugador completo»): durante el arrastre el cuerpo GIRA
            // (fullRotation de vanilla) — la espalda del anillo gira
            // CON él: el anillo viaja pegado al pecho que GIRA, no al
            // cuerpo congelado de la postura.
            Vector2 espalda = duenio.Center -
                new Vector2(0f, duenio.height * 0.04f * duenio.gravDir);
            if (global::AethonModPrueba.Content.Projectiles.Definitivas.DevoracionEterna
                    .ArrastrandoA(Projectile.owner))
            {
                Vector2 eje = duenio.fullRotationOrigin;
                Vector2 rel = espalda - (duenio.position + eje);
                espalda = duenio.position + eje + rel.RotatedBy(duenio.fullRotation);
            }

            try
            {
                // v6.149 — LA CORONA QUE SE CONSTRUYE (la letra: «no
                // puedo ver La forma Eterna construyendose a medida que
                // avanza el despertar del grimorio del eterno»): cuando
                // el portador está construyendo LA FORMA ETERNA, la
                // corona crece PARTE POR PARTE — la parte 1 es LA
                // ESCRITURA desnuda (una marca tenue al 45 %), y con
                // las partes 2-4 los tres anillos de la triple corona
                // se encienden uno a uno hasta la corona completa:
                //   parte 1  → alpha 0.45 · runas 0.5 (la escritura)
                //   parte 2  → alpha 0.60 · runas 0.7 (el primer anillo)
                //   parte 3  → alpha 0.80 · runas 0.85 (el segundo)
                //   parte 4+ → alpha 1.00 · runas 1.0 (la corona plena)
                // Sin forma en construcción (el anillo por accesorio),
                // la corona plena de siempre.
                int partes = duenio.GetModPlayer<JugadorCosmetico>().PartesFormaEterna;
                float alphaCorona = 1f, runasCorona = 1f;
                if (partes > 0)
                {
                    alphaCorona = MathHelper.Clamp(0.45f + 0.15f * System.Math.Min(partes - 1, 3), 0f, 1f);
                    runasCorona = MathHelper.Clamp(0.50f + 0.17f * System.Math.Min(partes - 1, 3), 0f, 1f);
                }
                RenderizadorDeAnilloDorsal.Draw(espalda, duenio.height,
                    Main.GlobalTimeWrappedHourly, alphaCorona, runasCorona);
            }
            catch
            {
                VFXCore.CerrarLoteSiAbierto();
            }

            // v6.50.11 — CURACIÓN: el lote sale SIEMPRE ABIERTO y vanilla (si
            // llegó cerrado por un mod ajeno, se cura — el restore condicional
            // devolvía el veneno y tML mataba al proyectil: active=false).
            VFXCore.ReabrirLoteVanilla();
            return false;
        }
    }
}
