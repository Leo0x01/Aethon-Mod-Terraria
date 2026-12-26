using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  AethonSelladoVisitaDelJuez — v6.252 — LA VISITA DEL JUEZ (la carta:
    //  «recuerda que existe una probabilidad de 1% de que Aethon Sellado
    //  aparezca enfrente de un jefe y lo elimine con su ataque de ira con
    //  shader de universo haciendo 11% de daño por cada tick y luego dejar
    //  un comentario sobre el tema, estos comentarios deben ir a la mente
    //  del jugador con la libreria que usa el grimorio del eterno para
    //  hablar, nada de usar el chat»).
    //
    //  LA TOMA DE LA v6.251 disparaba la ira DESDE EL LIBRO del portador
    //  (el grimorio tomado). La carta de hoy la cambia: quien aparece es
    //  EL DIOS EN PERSONA — una APARICIÓN del sello que nace ENFRENTE del
    //  jefe (entre él y el portador), SIN cinemática de nacimiento, SIN
    //  pelea con el jugador (no se le puede golpear y no hiere a nadie),
    //  y su JUEZ DEL EXTERIOR hace el trabajo de siempre: LA IRA DE
    //  UNIVERSO sobre el impío (ConductaJuicioExterior — y su bruma de
    //  nacimiento), EL COBRO del 11 % de su vida máxima por tick y, si no
    //  cae, sus sombras de la página se lo comen.
    //
    //  QUIÉN MANDA: la visita la orquesta TomaDelGrimorioSistema (la tirada
    //  del 1 % por encuentro, el botín del portador, el comentario de los
    //  diez y la renuncia). Este archivo es el CUERPO de la aparición: cómo
    //  nace, cómo flota ENFRENTE del jefe y cómo se disuelve en bruma.
    //
    //  El marcador viaja en ai[3] (VISITA_DEL_JUEZ) y el jefe, en ai[2].
    // ======================================================================
    public partial class AethonSellado
    {
        /// <summary>El marcador de la visita en ai[3]: este dios es una
        /// APARICIÓN del juez, no la pelea del pilar.</summary>
        internal const float VISITA_DEL_JUEZ = 1f;

        /// <summary>A cuántos píxeles flota la aparición, ENFRENTE del jefe
        /// (entre él y el portador que la trajeron).</summary>
        internal const float VISITA_DELANTE = 420f;

        /// <summary>¿Es este dios una APARICIÓN del juez (la visita del 1 %)?</summary>
        internal bool EnVisitaDelJuez => NPC.ai[3] == VISITA_DEL_JUEZ;

        /// <summary>El jefe por el que vino la visita (ai[2]; null si ya no está).</summary>
        internal NPC JefeDeLaVisita
        {
            get
            {
                int quien = (int)NPC.ai[2];
                NPC n = quien >= 0 && quien < Main.maxNPCs ? Main.npc[quien] : null;
                return n != null && n.active && n.life > 0 ? n : null;
            }
        }

        /// <summary>LA APARICIÓN NACE: el dios se materializa ENFRENTE del
        /// jefe (entre él y el portador), ya en batalla — sin el cine de
        /// nacimiento del pilar: la visita ES su propio cúmulo. Sólo la
        /// AUTORIDAD (la llama TomaDelGrimorioSistema).</summary>
        internal static void AparecerAnteElJefe(Player portador, NPC jefe)
        {
            try
            {
                if (portador == null || !portador.active || jefe == null || !jefe.active) return;
                Vector2 haciaElPortador = (portador.Center - jefe.Center).SafeNormalize(-Vector2.UnitY);
                Vector2 cuna = jefe.Center + haciaElPortador * VISITA_DELANTE;
                int idx = NPC.NewNPC(jefe.GetSource_FromAI(),
                    (int)cuna.X, (int)cuna.Y, ModContent.NPCType<AethonSellado>(),
                    0, EST_PELEA, 0f, jefe.whoAmI, VISITA_DEL_JUEZ, portador.whoAmI);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    Main.npc[idx].netUpdate = true;
                    // LA BRUMA DEL NACIMIENTO (la misma regla de la ira):
                    // donde aparece el dios, bruma. Polvo de sombra en la
                    // máquina que lo crea (el dibujo del propio dios hace
                    // el resto en todas las pantallas).
                    if (!Main.dedServ)
                    {
                        for (int d = 0; d < 26; d++)
                        {
                            Dust polvo = Dust.NewDustPerfect(cuna + Main.rand.NextVector2Circular(70f, 70f),
                                DustID.Shadowflame, Main.rand.NextVector2Circular(1.6f, 1.6f), 128,
                                new Color(96, 62, 158), 1.1f);
                            polvo.noGravity = true;
                        }
                    }
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("AethonSellado.Visita.Nacer", exRegistro); }
        }

        /// <summary>EL PASO DE LA VISITA: flota ENFRENTE del jefe (mirándolo,
        /// con su vaivén de grimorio) mientras su juez lo elimina. No pelea
        /// con el jugador: la aparición ni hiere ni se deja herir — el dios
        /// está de paso, ajusticiando.</summary>
        internal void PasoDeLaVisita(Player presa)
        {
            try
            {
                // UNA APARICIÓN NO SE PELEA: invulnerable y sin daño de
                // contacto (el juez cobra con SU golpe verdadero).
                NPC.dontTakeDamage = true;
                NPC.damage = 0;
                NPC.netUpdate = true;

                NPC jefe = JefeDeLaVisita;
                if (jefe != null)
                {
                    // EL PUESTO: ENFRENTE del jefe, entre él y el portador,
                    // con el vaivén suave del grimorio de siempre.
                    Vector2 rumbo = (presa.Center - jefe.Center).SafeNormalize(-Vector2.UnitY);
                    Vector2 puesto = jefe.Center + rumbo * VISITA_DELANTE
                        + new Vector2(0f, -70f + MathF.Sin(NPC.ai[1] * 0.031f) * 26f);
                    FlotarHacia(puesto, 0.08f, 0.25f);
                    NPC.spriteDirection = NPC.direction = NPC.Center.X < jefe.Center.X ? 1 : -1;
                    // EL JUEZ MIRA AL JEFE DE LA VISITA (nadie más): la ira de
                    // universo y el cobro del 11 % por tick van a él.
                    _juezPresa = jefe.whoAmI;
                    PasoDelJuezExterior();
                }
                else
                {
                    // EL JEFE YA NO ESTÁ: la aparición se queda quieta un
                    // instante (la toma la disuelve en cuanto cae el
                    // comentario).
                    NPC.velocity *= 0.90f;
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("AethonSellado.Visita.Paso", exRegistro); }
        }

        /// <summary>LA DESPEDIDA: la aparición se disuelve (sin cine de
        /// muerte, sin botín, sin crédito: ya hizo lo suyo). La llama la
        /// toma cuando el jefe cayó — con su comentario dicho — o cuando se
        /// rinde.</summary>
        internal static void DesvanecerLaVisita()
        {
            try
            {
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || n.type != ModContent.NPCType<AethonSellado>()) continue;
                    if (n.ModNPC is AethonSellado dios && dios.EnVisitaDelJuez)
                    {
                        if (!Main.dedServ)
                        {
                            for (int d = 0; d < 22; d++)
                            {
                                Dust polvo = Dust.NewDustPerfect(n.Center + Main.rand.NextVector2Circular(60f, 60f),
                                    DustID.Shadowflame, Main.rand.NextVector2Circular(1.4f, 1.4f), 128,
                                    new Color(96, 62, 158), 1.0f);
                                polvo.noGravity = true;
                            }
                        }
                        n.active = false;
                        // LA DESPEDIDA SIN FANTASMA (la cura de la casa):
                        // tras apagar al NPC su netUpdate ya no sirve.
                        if (Main.netMode == NetmodeID.Server)
                            NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, i);
                    }
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("AethonSellado.Visita.Desvanecer", exRegistro); }
        }
    }
}
