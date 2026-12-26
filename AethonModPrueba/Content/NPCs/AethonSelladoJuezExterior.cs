using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.Projectiles.Libreria;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  AethonSelladoJuezExterior — v6.251 — EL JUEZ DEL EXTERIOR (la carta:
    //  «si cualquier criatura que no sea un jugador se acerca a Aethon
    //  Sellado a pelear, Aethon la ajusticia»).
    //
    //  LAS REGLAS DEL JUEZ:
    //   · LA VISTA (JUEZ_ALCANCE 1100 px): dentro de ese radio busca a
    //     quién juzgar. La presa VIVA se persigue hasta 1485 px (la vista y
    //     un tercio de margen).
    //   · LA PRESA: todo NPC hostil que pelee sin ser jugador — incluso el
    //     inmortal. NO son presa: los amistosos, los aldeanos, los
    //     críticos (conejo y compañía), el muñeco de entrenamiento y TODA
    //     la familia del dios (Aethon Sellado, los recuerdos, los ojos del
    //     sello, el muñeco negro).
    //   · LA IRA (cada JUEZ_IRA_CADA 40 t): un haz del juez
    //     (ConductaJuicioExterior) sobre la criatura.
    //   · EL COBRO (cada tick): JUEZ_POR_CADA_TICK — el 11 % de su vida
    //     MÁXIMA por golpe, cobrado por StrikeNPC en la autoridad (en red
    //     se difunde con SendStrikeNPC).
    //   · LA PACIENCIA (JUEZ_PACIENCIA 90 t): si el impío SIGUE VIVO tras
    //     noventa ticks de cobros (el inmortal, por ejemplo), las sombras
    //     de la página se lo COMEN: DevoracionExteriorProyectil lo traga
    //     entero en JUEZ_DEVORA_TRAGA 90 t y desaparece sin dejar botín.
    // ======================================================================
    public partial class AethonSellado
    {
        internal const float JUEZ_ALCANCE = 1100f;        // la vista del juez
        internal const float JUEZ_POR_CADA_TICK = 0.11f;  // el 11 % de la vida máxima por cobro
        internal const int JUEZ_PACIENCIA = 90;           // los ticks que espera antes de devorar
        internal const int JUEZ_IRA_CADA = 40;            // un haz de ira cada 40 t
        internal const int JUEZ_DEVORA_TRAGA = 90;       // los ticks que tarda el trago

        private int _juezPresa = -1;        // a quién juzga ahora (whoAmI)
        private int _juezCobrando;           // cuántos ticks lleva cobrándole
        private int _juezIraReloj;           // el reloj entre haz e haz
        private int _juezDevora = -1;        // a quién se está tragando
        private int _juezDevoraReloj;        // los ticks del trago

        /// <summary>¿El juez está ocupado? (con presa o con el trago en marcha)</summary>
        internal bool JuezActivo => _juezPresa >= 0 || _juezDevora >= 0;

        /// <summary>EL PASO DEL JUEZ (cada tick de pelea que no está en su
        /// cinematográfica): busca impíos, les cobra el 11 % por tick y,
        /// si no mueren, se los traga.</summary>
        private void PasoDelJuezExterior()
        {
            try
            {
                if (_juezDevora >= 0) { PasoDeLaDevoracion(); return; }

                NPC presa = _juezPresa >= 0 && _juezPresa < Main.maxNPCs ? Main.npc[_juezPresa] : null;
                if (presa == null || !presa.active || presa.life <= 0 || !EsPresaDelJuez(presa)
                    || Vector2.Distance(presa.Center, NPC.Center) > JUEZ_ALCANCE * 1.35f)
                {
                    if (_juezPresa >= 0)
                    {
                        _juezPresa = -1; _juezCobrando = 0; _juezIraReloj = 0;
                        NPC.netUpdate = true;
                    }
                    presa = BuscarLaPresaDelJuez();
                    if (presa == null) return;
                    _juezPresa = presa.whoAmI; _juezCobrando = 0; _juezIraReloj = 0;
                    NPC.netUpdate = true;
                }

                if (_juezIraReloj <= 0)
                {
                    _juezIraReloj = JUEZ_IRA_CADA;
                    LanzarLaIraDelJuez(presa);
                }
                _juezIraReloj--;
                CobrarleAlImpio(presa);

                // LA PACIENCIA: noventa cobros y sigue vivo → las sombras se lo comen
                if (++_juezCobrando >= JUEZ_PACIENCIA && presa.active && presa.life > 0)
                    EmpezarLaDevoracion(presa);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("AethonSellado.Juez", exRegistro); }
        }

        /// <summary>¿Es presa del juez? Todo lo hostil que pelee sin ser
        /// jugador (aunque sea inmortal); críticos, amistosos, aldeanos, el
        /// muñeco de entrenamiento y la familia del dios quedan FUERA.</summary>
        internal static bool EsPresaDelJuez(NPC n)
        {
            if (n == null || !n.active || n.life <= 0 || n.friendly || n.townNPC || n.dontCountMe)
                return false;
            if (NPCID.Sets.CountsAsCritter[n.type]) return false;
            if (n.type == ModContent.NPCType<AethonSellado>()) return false;
            if (n.type == ModContent.NPCType<RecuerdoDelDios>()) return false;
            if (n.type == ModContent.NPCType<SirvienteDeOjoDelSello>()) return false;
            if (n.type == ModContent.NPCType<SirvienteDeOjoSellado>()) return false;
            if (n.type == ModContent.NPCType<MunecoNegroNPC>()) return false;
            return true;
        }

        /// <summary>El impío más cercano dentro de la vista del juez.</summary>
        private NPC BuscarLaPresaDelJuez()
        {
            NPC elegido = null;
            float mejor = JUEZ_ALCANCE;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || !EsPresaDelJuez(n)) continue;
                float distancia = Vector2.Distance(n.Center, NPC.Center);
                if (distancia <= mejor) { mejor = distancia; elegido = n; }
            }
            return elegido;
        }

        /// <summary>LA IRA: el haz del juez sobre la criatura (visual de la
        /// sentencia; el daño lo cobra el Cobro).</summary>
        private void LanzarLaIraDelJuez(NPC criatura)
        {
            try
            {
                Vector2 boca = NPC.Center;
                float rumbo = boca.AngleTo(criatura.Center);
                HazDeLaLibreria.Nacer<HazDeEfectosProyectil>(
                    NPC.GetSource_FromAI(), boca, rumbo, 0, 0f, Main.myPlayer,
                    new ConductaJuicioExterior(), criatura.whoAmI);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("AethonSellado.Juez.Ira", exRegistro); }
        }

        /// <summary>EL COBRO: el 11 % de su vida MÁXIMA por golpe, cobrado
        /// en la autoridad y difundido en red.</summary>
        private void CobrarleAlImpio(NPC criatura)
        {
            try
            {
                int golpe = Math.Max(1, (int)(criatura.lifeMax * JUEZ_POR_CADA_TICK));
                NPC.HitInfo cobro = new NPC.HitInfo
                {
                    SourceDamage = golpe,
                    Damage = golpe,
                    HitDirection = 0,
                    Knockback = 0f,
                    Crit = false
                };
                criatura.StrikeNPC(cobro, false, true);
                criatura.netUpdate = true;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendStrikeNPC(criatura, in cobro, -1);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("AethonSellado.Juez.Cobro", exRegistro); }
        }

        /// <summary>LA RESERVA: las sombras de la página envuelven a la
        /// criatura y se la llevan (DevoracionExteriorProyectil).</summary>
        private void EmpezarLaDevoracion(NPC criatura)
        {
            _juezDevora = criatura.whoAmI;
            _juezDevoraReloj = 0;
            _juezPresa = -1; _juezCobrando = 0; _juezIraReloj = 0;
            NPC.netUpdate = true;
            try
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    criatura.Center.X, criatura.Center.Y, 0f, 0f,
                    ModContent.ProjectileType<Projectiles.Jefes.DevoracionExteriorProyectil>(),
                    0, 0f, Main.myPlayer, criatura.whoAmI, NPC.whoAmI, 0f);
                if (idx >= 0 && idx < Main.maxProjectiles)
                    Main.projectile[idx].netUpdate = true;
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("AethonSellado.Juez.Devoracion", exRegistro); }
        }

        /// <summary>EL TRAGO: a los JUEZ_DEVORA_TRAGA ticks la criatura
        /// desaparece (sin botín: no es una muerte de juego, es una
        /// devoración) y se cuenta en red.</summary>
        private void PasoDeLaDevoracion()
        {
            NPC criatura = _juezDevora >= 0 && _juezDevora < Main.maxNPCs ? Main.npc[_juezDevora] : null;
            if (criatura == null || !criatura.active)
            {
                _juezDevora = -1; _juezDevoraReloj = 0;
                return;
            }
            _juezDevoraReloj++;
            if (_juezDevoraReloj >= JUEZ_DEVORA_TRAGA)
            {
                criatura.active = false;
                criatura.life = 0;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(23, -1, -1, null, criatura.whoAmI, 0f, 0f, 0f, 0, 0, 0);   // la desaparición, contada
                _juezDevora = -1; _juezDevoraReloj = 0;
                NPC.netUpdate = true;
            }
        }
    }
}
