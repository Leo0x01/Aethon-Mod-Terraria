using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Globals;
using AethonModPrueba.Content.NPCs;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  TomaDelGrimorioSistema — v6.251 — LA TOMA DEL GRIMORIO (la carta:
    //  «de vez en cuando, cuando un jugador con el grimorio del Eterno
    //  activo pelea cerca de otro jefe, el grimorio se lo toma: lo devora
    //  él, y la muerte es del portador — con botín»).
    //
    //  v6.252 — LA CARTA DE HOY la convierte en LA VISITA DEL JUEZ:
    //  «recuerda que existe una probabilidad de 1% de que Aethon Sellado
    //  aparezca enfrente de un jefe y lo elimine con su ataque de ira con
    //  shader de universo haciendo 11% de daño por cada tick y luego
    //  dejar un comentario sobre el tema, estos comentarios deben ir a la
    //  mente del jugador con la libreria que usa el grimorio del eterno
    //  para hablar, nada de usar el chat». Quien aparece es EL DIOS EN
    //  PERSONA (una APARICIÓN: AethonSelladoVisitaDelJuez.cs — nace
    //  ENFRENTE del jefe, sin cine y sin pelea con el jugador), y su
    //  JUEZ DEL EXTERIOR hace el trabajo: la ira de universo (con SU
    //  bruma de nacimiento) y el cobro del 11 % de la vida máxima por
    //  tick (y si el impío no cae, sus sombras se lo comen). El haz de la
    //  v6.251 (ConductaTomaDelGrimorio: nacía del libro del portador)
    //  queda GUARDADO SIN USO.
    //
    //  LAS REGLAS DE LA TOMA:
    //   · LA OPORTUNIDAD (Probabilidad 0.01): una tirada por encuentro
    //     (jugador × jefe): un 1 % de las veces que un portador con el
    //     grimorio ACTIVO está a menos de Alcance (4000 px) de un jefe que
    //     no sea de la familia de Aethon (y sin que ya viva un dios: la
    //     aparición jamás convive con el jefe del pilar).
    //   · EL BOTÍN ES DEL PORTADOR: mientras la visita vive, el jefe
    //     queda marcado como suyo (playerInteraction).
    //   · EL COMENTARIO: cuando el jefe cae, el dios suelta uno de sus
    //     DIEZ comentarios A LA MENTE del portador (la voz del grimorio —
    //     EcoRed.HablarAlPortador; NADA de chat).
    //   · LA RENUNCIA (T_RENUNCIA 600 t): si el jefe no cae en diez
    //     segundos, la visita se disuelve en bruma y se olvida.
    //  Todo corre en la AUTORIDAD (PostUpdateWorld del servidor); la red
    //  ve los golpes por StrikeNPC, al dios por sus netUpdate y el aviso
    //  por EcoRed.
    // ======================================================================
    public class TomaDelGrimorioSistema : ModSystem
    {
        public const double Probabilidad = 0.01;   // un 1 % por encuentro
        public const float Alcance = 4000f;       // la mirada del libro
        public const int Comentarios = 10;        // los diez comentarios del hjson

        internal const int T_RENUNCIA = 600;      // la visita se disuelve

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

        /// <summary>LA VISITA ARRANCA: el aviso A LA MENTE del portador y
        /// la aparición del dios, ENFRENTE del jefe (v6.252: ya no es un haz
        /// del libro — el dios viene en persona y su juez hace el trabajo).</summary>
        private static void IniciarLaToma(Player p, NPC jefe)
        {
            // LA APARICIÓN JAMÁS CONVIVE CON EL DIOS DEL PILAR: si ya hay un
            // Aethon Sellado vivo (la pelea de verdad, o una visita que no
            // acabó de irse), la oportunidad se pierde sin gastar el aviso.
            if (NPC.AnyNPCs(ModContent.NPCType<AethonSellado>()))
            {
                _tirados.RemoveWhere(EstaMuertoElJefe);   // el dado se volverá a tirar con el próximo
                return;
            }
            _tomaJugador = p.whoAmI;
            _tomaJefe = jefe.whoAmI;
            _tomaReloj = 0;
            _tomaComentario = false;
            // v6.252 — A LA MENTE, NADA DE CHAT (la carta): el aviso de la
            // visita es la voz del grimorio en la cabeza del portador.
            EcoRed.HablarAlPortador(p, "Mods.AethonModPrueba.TomaDelGrimorio.Aviso",
                new Color(170, 110, 235), escala: 0.66f, prioridad: true);
            try { AethonSellado.AparecerAnteElJefe(p, jefe); }
            catch (Exception exRegistro) { RegistroSistema.Fallo("TomaDelGrimorio.Visita", exRegistro); }
        }

        /// <summary>EL PASO DE LA VISITA: mientras el dios juzga (su juez
        /// cobra el 11 % por tick y devora al que no caiga), el jefe queda
        /// marcado como DEL PORTADOR (el botín es suyo — la carta de la
        /// v6.251); cuando cae, el comentario A LA MENTE; si pasa el tiempo
        /// o el portador se va, la aparición se disuelve.</summary>
        private static void PasoDeLaToma()
        {
            if (_tomaJugador < 0 || _tomaJefe < 0) return;

            Player portador = _tomaJugador < Main.maxPlayers ? Main.player[_tomaJugador] : null;
            NPC jefe = _tomaJefe < Main.maxNPCs ? Main.npc[_tomaJefe] : null;
            _tomaReloj++;
            bool cayo = jefe == null || !jefe.active || jefe.life <= 0;

            // EL BOTÍN ES DEL PORTADOR (la carta: «la muerte es del
            // portador — con botín»): la visita dura poco, pero mientras
            // viva el jefe lleva su marca.
            if (!cayo && portador != null && portador.active)
                jefe.playerInteraction[portador.whoAmI] = true;

            // LA APARICIÓN SE FUE SIN AVISO (un camino raro la disolvió):
            // la toma termina sin comentario.
            if (!NPC.AnyNPCs(ModContent.NPCType<AethonSellado>()))
            {
                _tomaJugador = -1; _tomaJefe = -1; _tomaReloj = 0;
                return;
            }

            if (cayo)
            {
                if (!_tomaComentario && portador != null && portador.active)
                {
                    _tomaComentario = true;
                    // v6.252 — A LA MENTE, NADA DE CHAT (la carta: «estos
                    // comentarios deben ir a la mente del jugador con la
                    // libreria que usa el grimorio del eterno para hablar»).
                    EcoRed.HablarAlPortador(portador,
                        "Mods.AethonModPrueba.TomaDelGrimorio.Comentario" + Main.rand.Next(1, Comentarios + 1),
                        new Color(196, 150, 255), escala: 0.66f, prioridad: true);
                }
                try { AethonSellado.DesvanecerLaVisita(); }
                catch (Exception exRegistro) { RegistroSistema.Fallo("TomaDelGrimorio.Despedida", exRegistro); }
                _tomaJugador = -1; _tomaJefe = -1; _tomaReloj = 0;
            }
            else if (_tomaReloj >= T_RENUNCIA || portador == null || !portador.active || portador.dead)
            {
                try { AethonSellado.DesvanecerLaVisita(); }
                catch (Exception exRegistro) { RegistroSistema.Fallo("TomaDelGrimorio.Renuncia", exRegistro); }
                _tomaJugador = -1; _tomaJefe = -1; _tomaReloj = 0;
            }
        }
    }
}
