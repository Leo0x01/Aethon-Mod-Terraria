using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Players
{
    /// <summary>
    /// JugadorPresoDelDefinitivo — v6.234 — EL JUGADOR DENTRO DEL ATAQUE
    /// DEFINITIVO DE AETHON SELLADO. Dos cosas que la carta pide y que el
    /// dios NO puede hacer desde su IA:
    ///
    ///  · «el jefe grita y … es esta onda de bruma densa la que creara los
    ///    limites circulares»: mientras vive el aro, el jugador no sale del
    ///    círculo del ataque definitivo;
    ///  · «lo aprisiona con sus tentáculos (sombras de la página)»: en la
    ///    ventana del aprisionamiento el jugador queda casi frenado;
    ///  · v6.235 — «sus sombras de la página para atraer al jugador justo
    ///    debajo de él»: en la atracción que abre el definitivo, las
    ///    sombras ARRASTRAN al jugador hasta debajo del dios.
    ///
    /// v6.237 — EL LÍMITE ES UN CÍRCULO. La carta: «los muros son bastante
    /// pequeños, mejor usar el mismo sistema que usa El Muro de Carne en [el
    /// mod estudiado], pero con el shader de universo». Hasta la v6.236 la
    /// ley sujetaba al jugador dentro de un rectángulo de cuatro muros; ahora
    /// lo sujeta dentro del ARO de 2000 px de radio (AethonSellado.RADIO_DEL_ARO)
    /// que nace del grito. La ley es la misma de la casa, vuelta radial (la
    /// técnica se reescribió desde cero; el estudio, con su enlace, vive en
    /// ATAQUE-DEFINITIVO-v6.237.md):
    ///
    ///  1. EL ARO TIENE ALCANCE. Solo vive preso quien está a menos de
    ///     <see cref="AlcanceDelAro"/> del ancla: quien murió dentro y
    ///     reapareció en su cama no es agarrado.
    ///  2. QUIEN QUEDÓ FUERA ENTRA ARRASTRADO, NO TELETRANSPORTADO: una
    ///     fuerza hacia el centro, más fuerte cuanto más lejos (la frontera
    ///     blanda y el tirón de arranque de las arenas conocidas), en unos
    ///     diecisiete ticks desde 700 px.
    ///  3. EL ARO ES DE VERDAD. Pegado a él el jugador no avanza, la velocidad
    ///     que lo llevaba contra el aro muere ahí y un empujoncito lo separa;
    ///     el primer roce suelta chispas doradas y un temblor pequeño (en la
    ///     máquina del propio jugador).
    ///  4. EL ARO SABE SI ALGUIEN ANDA FUERA (<see cref="AlguienFueraDelAro"/>):
    ///     sus bordes dorados arden mientras alguien esté fuera.
    ///
    /// Mover a un jugador es cosa de SU máquina (el precedente de la casa es
    /// JugadorDeTraccionDelRecuerdo): por eso vive aquí y no en el NPC, y
    /// corre en PreUpdateMovement, antes del movimiento del tick.
    /// </summary>
    public class JugadorPresoDelDefinitivo : ModPlayer
    {
        /// <summary>El jugador queda POR DENTRO del aro (píxeles): su centro
        /// se clava a 72 px del eje de la banda. La banda mide ±64 px y solo
        /// arde en sus ±26 px interiores: el jugador pegado tiene el borde
        /// del cuerpo en el pie fundido del aro — lo tiene delante, no lo
        /// atraviesa. El aro no hiere: solo detiene.</summary>
        internal const float RespiroDelAro = 72f;

        /// <summary>El alcance de la ley: solo los jugadores a menos de esta
        /// distancia (px) del ancla viven presos del aro.</summary>
        internal const float AlcanceDelAro = 2600f;

        /// <summary>El tirón hacia dentro: la fracción de la distancia que
        /// recorta cada tick (y su suelo y su techo, en px por tick). Medido
        /// con la regla sola: quien quedó a 200 px del aro entra en 10
        /// ticks, a 400 px en 13 y a 700 px en 17.</summary>
        internal const float TirónDelAro = 0.20f, SueloDelTirón = 8f, TechoDelTirón = 64f;

        /// <summary>El empujoncito que separa al jugador del aro cada tick
        /// que lo tiene encima, y el enfriamiento de las chispas del roce.</summary>
        internal const float EmpujonDelAro = 2f;
        internal const int FrioDeLasChispas = 24;

        /// <summary>El tick del juego hasta el que los bordes del aro deben
        /// arder: mientras alguien esté fuera.</summary>
        private static ulong _arderHasta;

        /// <summary>Si en este tick (o en el anterior) algún jugador quedó
        /// fuera del aro. Lo lee el aro para encender sus bordes.</summary>
        internal static bool AlguienFueraDelAro => Main.GameUpdateCount < _arderHasta;

        /// <summary>Los ticks que faltan para el próximo roce con chispas.</summary>
        private int _frioDeLasChispas;

        public override void PreUpdateMovement()
        {
            if (Main.gameMenu || Player.dead || !Player.active) return;
            if (_frioDeLasChispas > 0) _frioDeLasChispas--;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.ModNPC is not AethonSellado dios) continue;

                if (AethonSellado.AroDelDefinitivo(n, out Vector2 ancla, out float radio, out _)
                    && Vector2.DistanceSquared(ancla, Player.Center) <= AlcanceDelAro * AlcanceDelAro)
                {
                    SujetarEnElAro(ancla, radio);
                }

                if (dios.DefinitivoAtrae)
                {
                    // v6.235 — LAS SOMBRAS LO ARRASTRAN (la carta: «justo antes
                    // de iniciar el ataque cinematográfico el jefe debe usar
                    // sus sombras de la página para atraer al jugador justo
                    // debajo de él»): tiran de la posición hacia debajo del
                    // dios y le roban la velocidad de fuga. El arrastre es más
                    // fuerte cuanto más lejos está, y al llegar lo sujetan.
                    Vector2 hacia = dios.MetaDeLaAtraccion - Player.Center;
                    float lejos = hacia.Length();
                    if (lejos > 4f)
                    {
                        float paso = MathHelper.Min(lejos * 0.09f + 4f, 24f);
                        Player.position += hacia / lejos * paso;
                        Player.velocity *= 0.4f;
                    }
                    else
                    {
                        Player.velocity *= 0.10f;
                    }
                }

                if (dios.DefinitivoAprisiona)
                {
                    // LAS SOMBRAS LO SUJETAN: el jugador se mueve apenas
                    Player.velocity *= 0.08f;
                    if (Player.velocity.Length() > 2.5f) Player.velocity = Player.velocity.SafeNormalize(Vector2.Zero) * 2.5f;
                }
            }
        }

        /// <summary>LA LEY DEL ARO para este jugador: su centro no pasa del
        /// radio del aro menos el respiro. Todo se cuenta desde el ancla.</summary>
        private void SujetarEnElAro(Vector2 ancla, float radio)
        {
            Vector2 centro = Player.Center;
            Vector2 desde = centro - ancla;
            float lejos = desde.Length();
            float clavo = radio - RespiroDelAro;
            if (lejos <= clavo) return;

            // HACIA EL CENTRO: la dirección de la ley
            Vector2 haciaDentro = lejos > 0.001f ? -desde / lejos : -Vector2.UnitY;

            // ¿ESTÁ FUERA DEL ARO o solo PEGADO A ÉL? Fuera: su centro pasó el
            // eje de la banda. Pegado: está dentro, pero en el respiro.
            if (lejos > radio)
            {
                // EL TIRÓN HACIA DENTRO: más fuerte cuanto más lejos, con
                // suelo y techo; la velocidad de fuga se entrega a medias.
                _arderHasta = Main.GameUpdateCount + 2UL;
                float paso = MathHelper.Clamp((lejos - radio) * TirónDelAro + SueloDelTirón, SueloDelTirón, TechoDelTirón);
                Player.position += haciaDentro * paso;
                Player.velocity *= 0.5f;
                return;
            }

            // EL ARO: el centro se clava en el respiro, la velocidad que lo
            // llevaba hacia fuera muere ahí y un empujoncito lo separa.
            Player.position += haciaDentro * (lejos - clavo);
            float haciaFuera = -Vector2.Dot(Player.velocity, haciaDentro);
            if (haciaFuera > 0f)
            {
                Player.velocity += haciaDentro * haciaFuera;
                Player.position += haciaDentro * EmpujonDelAro;
            }
            if (_frioDeLasChispas <= 0) ChispasDelRoce(centro + haciaDentro * 12f);
        }

        /// <summary>EL ROCE: chispas doradas donde el jugador tocó el aro y
        /// un temblor pequeño — solo en la máquina de ese jugador.</summary>
        private void ChispasDelRoce(Vector2 contacto)
        {
            _frioDeLasChispas = FrioDeLasChispas;
            if (Main.dedServ || Main.netMode == 2 || Player.whoAmI != Main.myPlayer) return;
            Pantalla.Sacudir(3f, 0.4f, "Aro-del-universo");
            for (int i = 0; i < 5; i++)
            {
                Dust d = Dust.NewDustPerfect(contacto + new Vector2(Main.rand.Next(-12, 13), Main.rand.Next(-16, 17)),
                    DustID.Enchanted_Gold, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-3f, 3f)));
                d.noGravity = true;
                d.scale = 0.7f;
            }
        }
    }
}
