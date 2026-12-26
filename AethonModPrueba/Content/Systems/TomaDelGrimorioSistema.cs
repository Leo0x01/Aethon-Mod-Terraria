using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Globals;
using AethonModPrueba.Content.NPCs;
using AethonModPrueba.Content.Projectiles;
using AethonModPrueba.Content.Projectiles.Libreria;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  TomaDelGrimorioSistema — v6.251 — LA TOMA DEL GRIMORIO (la carta:
    //  «de vez en cuando, cuando un jugador con el grimorio del Eterno
    //  activo pelea cerca de otro jefe, el grimorio se lo toma: lo devora
    //  él, y la muerte es del portador — con botín»).
    //
    //  LAS REGLAS DE LA TOMA:
    //   · LA OPORTUNIDAD (Probabilidad 0.01): una tirada por encuentro
    //     (jugador × jefe): un 1 % de las veces que un portador con el
    //     grimorio ACTIVO está a menos de Alcance (4000 px) de un jefe que
    //     no sea de la familia de Aethon.
    //   · EL HAZ (ConductaTomaDelGrimorio): nace del libro del portador
    //     (o de su espalda si el libro no está desplegado) y lo apunta.
    //   · EL COBRO: a partir de T_ENCIENDE (72 t) el haz quema al jefe
    //     marcándolo como del portador (playerInteraction: el botín es
    //     SUYO); a T_OMEGA (240 t) el remate lo mata de un golpe.
    //   · EL COMENTARIO: cuando el jefe cae, el libro suelta uno de sus
    //     DIEZ comentarios al portador (Comentario1..10 del hjson).
    //   · LA RENUNCIA (T_RENUNCIA 600 t): si el jefe no cae en diez
    //     segundos, la toma se rinde y se olvida.
    //  Todo corre en la AUTORIDAD (PostUpdateWorld del servidor); la red
    //  ve los golpes por StrikeNPC y el aviso por EcoRed.
    // ======================================================================
    public class TomaDelGrimorioSistema : ModSystem
    {
        public const double Probabilidad = 0.01;   // un 1 % por encuentro
        public const float Alcance = 4000f;       // la mirada del libro
        public const int Comentarios = 10;        // los diez comentarios del hjson

        internal const int T_OMEGA = 240;         // el remate (el trago final)
        internal const int T_ENCIENDE = 72;       // el haz empieza a cobrar
        internal const int T_RENUNCIA = 600;      // la toma se rinde

        // los encuentros ya tirados (jugador << 16 | jefe): una tirada por pareja
        private static readonly HashSet<long> _tirados = new HashSet<long>();

        private static int _tomaJugador = -1;
        private static int _tomaJefe = -1;
        private static int _tomaReloj;
        private static bool _tomaComentario;

        /// <summary>¿Hay una toma en marcha? (para el banco y la casa)</summary>
        public static bool Tomando => _tomaJugador >= 0 && _tomaJefe >= 0;

        public override void OnWorldUnload()
        {
            _tirados.Clear();
            _tomaJugador = -1;
            _tomaJefe = -1;
            _tomaReloj = 0;
            _tomaComentario = false;
        }

        public override void PostUpdateWorld()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            try
            {
                PasoDeLaToma();
                VigilarLosJefes();
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("TomaDelGrimorio", exRegistro); }
        }

        /// <summary>LA OPORTUNIDAD: cada portador con el grimorio ACTIVO
        /// cerca de un jefe ajeno tira su dado (una vez por pareja).</summary>
        private static void VigilarLosJefes()
        {
            _tirados.RemoveWhere(EstaMuertoElJefe);
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player portador = Main.player[i];
                if (portador == null || !portador.active || portador.dead) continue;
                if (AlmaEternoGlobalItem.Activo(portador) == null) continue;

                for (int j = 0; j < Main.maxNPCs; j++)
                {
                    NPC jefe = Main.npc[j];
                    if (jefe == null || !jefe.active || !FaucesGlobalNPC.EsJefe(jefe)) continue;
                    if (EsFamiliaDeAethon(jefe)) continue;
                    if (Vector2.Distance(portador.Center, jefe.Center) > Alcance) continue;

                    long encuentro = ((long)i << 16) | (uint)j;
                    if (_tirados.Contains(encuentro)) continue;
                    _tirados.Add(encuentro);
                    if (Main.rand.NextDouble() < Probabilidad)
                        IniciarLaToma(portador, jefe);
                }
            }
        }

        /// <summary>¿El jefe de un encuentro ya se murió? (para volver a tirar con el que venga)</summary>
        private static bool EstaMuertoElJefe(long clave)
        {
            int jefe = (int)(clave & 0xFFFF);
            NPC n = jefe >= 0 && jefe < Main.maxNPCs ? Main.npc[jefe] : null;
            return n == null || !n.active;
        }

        /// <summary>LA FAMILIA DE AETHON: el dios y sus recuerdos (los de
        /// ahora y los de antes) nunca son tomados por el grimorio.</summary>
        internal static bool EsFamiliaDeAethon(NPC n)
        {
            if (n == null) return true;
            if (n.type == ModContent.NPCType<AethonSellado>()) return true;
            if (n.type == ModContent.NPCType<RecuerdoDelDios>()) return true;
            if (n.type == ModContent.NPCType<AethonRecuerdo>()) return true;
            if (n.type == ModContent.NPCType<AethonRecuerdoOscuro>()) return true;
            if (n.type == ModContent.NPCType<AethonRecuerdoCompleto>()) return true;
            return false;
        }

        /// <summary>LA TOMA ARRANCA: el aviso al portador y el haz que nace del libro.</summary>
        private static void IniciarLaToma(Player p, NPC jefe)
        {
            _tomaJugador = p.whoAmI;
            _tomaJefe = jefe.whoAmI;
            _tomaReloj = 0;
            _tomaComentario = false;
            EcoRed.AnunciarAlPortador(p, "Mods.AethonModPrueba.TomaDelGrimorio.Aviso", new Color(170, 110, 235));
            try
            {
                Vector2 boca = SirvienteDeOjoEterno.PosicionDelLibro(p)
                    ?? (p.MountedCenter + new Vector2(0f, -100f));
                float rumbo = boca.AngleTo(jefe.Center);
                int daño = (int)Math.Min(500000000L, (long)jefe.lifeMax * 2L + 1000);
                HazDeLaLibreria.Nacer<HazDeEfectosProyectil>(
                    p.GetSource_FromThis(), boca, rumbo, daño, 0f, p.whoAmI,
                    new ConductaTomaDelGrimorio(), jefe.whoAmI);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("TomaDelGrimorio.Haz", exRegistro); }
        }

        /// <summary>EL PASO DE LA TOMA: el haz cobra, remata y comenta.</summary>
        private static void PasoDeLaToma()
        {
            if (_tomaJugador < 0 || _tomaJefe < 0) return;

            Player portador = _tomaJugador < Main.maxPlayers ? Main.player[_tomaJugador] : null;
            NPC jefe = _tomaJefe < Main.maxNPCs ? Main.npc[_tomaJefe] : null;
            _tomaReloj++;
            bool cayo = jefe == null || !jefe.active || jefe.life <= 0;

            // EL COBRO: el jefe es del portador (playerInteraction) y el haz lo quema
            if (!cayo && jefe != null && _tomaReloj >= T_ENCIENDE && _tomaReloj < T_OMEGA
                && portador != null && portador.active)
            {
                try
                {
                    jefe.playerInteraction[portador.whoAmI] = true;
                    int quemadura = (int)Math.Min(500000000L, (long)jefe.lifeMax * 2L + 1000);
                    NPC.HitInfo golpe = new NPC.HitInfo
                    {
                        SourceDamage = quemadura,
                        Damage = quemadura,
                        HitDirection = 0,
                        Knockback = 0f
                    };
                    jefe.StrikeNPC(golpe, false, false);
                    jefe.netUpdate = true;
                    cayo = jefe.life <= 0 || !jefe.active;
                }
                catch (Exception exRegistro) { RegistroSistema.Fallo("TomaDelGrimorio.HazQuemando", exRegistro); }
            }

            // EL REMATE (T_OMEGA): de un golpe, lo que quede de vida
            if (!cayo && _tomaReloj == T_OMEGA)
            {
                try
                {
                    NPC.HitInfo remate = new NPC.HitInfo
                    {
                        SourceDamage = Math.Max(1, jefe.life),
                        Damage = Math.Max(1, jefe.life),
                        InstantKill = true,
                        HitDirection = 0,
                        Knockback = 0f
                    };
                    jefe.StrikeNPC(remate, false, false);
                    jefe.netUpdate = true;
                }
                catch (Exception exRegistro) { RegistroSistema.Fallo("TomaDelGrimorio.Remate", exRegistro); }
                cayo = jefe.life <= 0 || !jefe.active;
            }

            if (cayo)
            {
                if (!_tomaComentario && portador != null && portador.active)
                {
                    _tomaComentario = true;
                    EcoRed.AnunciarAlPortador(portador,
                        "Mods.AethonModPrueba.TomaDelGrimorio.Comentario" + Main.rand.Next(1, Comentarios + 1),
                        new Color(196, 150, 255));
                }
                _tomaJugador = -1; _tomaJefe = -1; _tomaReloj = 0;
            }
            else if (_tomaReloj >= T_RENUNCIA || portador == null || !portador.active || portador.dead)
            {
                _tomaJugador = -1; _tomaJefe = -1; _tomaReloj = 0;
            }
        }
    }
}
