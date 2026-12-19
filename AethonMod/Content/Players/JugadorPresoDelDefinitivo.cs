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
    ///  · «en los bordes de la pantalla sale un haz que impide que el
    ///    jugador escape»: mientras vive el cerco, el jugador no sale del
    ///    rectángulo de los cuatro muros;
    ///  · «lo aprisiona con sus tentáculos (sombras de la página)»: en la
    ///    ventana del aprisionamiento el jugador queda casi frenado;
    ///  · v6.235 — «sus sombras de la página para atraer al jugador justo
    ///    debajo de él»: en la atracción que abre el definitivo, las
    ///    sombras ARRASTRAN al jugador hasta debajo del dios.
    ///
    /// v6.236 — LA SALA TIENE LEY (lo que enseñó leer cómo encierran al
    /// jugador los mods conocidos — el estudio, con sus enlaces, está en
    /// ATAQUE-DEFINITIVO-v6.236.md; las técnicas se reescribieron desde cero
    /// al estilo de la casa, sin copiar código ni nombres):
    ///
    ///  1. LA SALA TIENE ALCANCE. Antes el muro alcanzaba a TODOS los
    ///     jugadores del mundo, estuvieran donde estuvieran: quien moría
    ///     dentro y reaparecía en su cama era agarrado y clavado al borde de
    ///     la sala. Aquí solo vive preso quien está a menos de
    ///     <see cref="AlcanceDelCerco"/> del ancla.
    ///  2. QUIEN ESTÁ FUERA ENTRA ARRASTRADO, NO TELETRANSPORTADO. Al
    ///     cerrarse la sala, el que quedó fuera entra a tirones (una fuerza
    ///     hacia dentro, más fuerte cuanto más lejos: la frontera blanda y
    ///     el tirón de arranque de las arenas conocidas), en unos diecisiete
    ///     ticks desde 700 px.
    ///  3. EL MURO ES DE VERDAD. Pegado a la pared el jugador no avanza, la
    ///     velocidad que lo llevaba contra el muro muere ahí y un empujoncito
    ///     lo separa; el primer roce suelta chispas doradas y un temblor
    ///     pequeño (en la máquina del propio jugador).
    ///  4. EL MURO SABE SI ALGUIEN ANDA FUERA (<see cref="AlguienFueraDelCerco"/>):
    ///     los muros encienden su vena mientras alguien esté fuera.
    ///
    /// Mover a un jugador es cosa de SU máquina (el precedente de la casa es
    /// JugadorDeTraccionDelRecuerdo): por eso vive aquí y no en el NPC, y
    /// corre en PreUpdateMovement, antes del movimiento del tick.
    /// </summary>
    public class JugadorPresoDelDefinitivo : ModPlayer
    {
        /// <summary>El muro queda POR DENTRO del haz del borde (píxeles): el
        /// jugador ve el muro fuera de su alcance y no lo atraviesa. El cuerpo
        /// del muro llega a unos 42 px de su eje y RESPIRA: cerca de las
        /// esquinas sube hasta 45 px. La silueta que hiere es ese ancho más el
        /// radio del jugador (21): 66 px como máximo. Con 72 de respiro el
        /// centro del jugador pegado queda a 74 px del eje: el muro nunca lo
        /// alcanza dentro de la sala.</summary>
        internal const float RespiroDelCerco = 72f;

        /// <summary>El alcance de la sala: solo los jugadores a menos de esta
        /// distancia (px) del ancla viven presos del cerco.</summary>
        internal const float AlcanceDelCerco = 2600f;

        /// <summary>El tirón hacia dentro: la fracción de la distancia que
        /// recorta cada tick (y su suelo y su techo, en px por tick). Medido
        /// con la regla sola: quien quedó a 200 px del muro entra en 10
        /// ticks, a 400 px en 13 y a 700 px en 17.</summary>
        internal const float TirónDelCerco = 0.20f, SueloDelTirón = 8f, TechoDelTirón = 64f;

        /// <summary>El empujoncito que separa al jugador del muro cada tick
        /// que lo tiene encima, y el enfriamiento de las chispas del roce.</summary>
        internal const float EmpujonDelMuro = 2f;
        internal const int FrioDeLasChispas = 24;

        /// <summary>El tick del juego hasta el que los muros deben arder:
        /// mientras alguien esté fuera de la sala.</summary>
        private static ulong _arderHasta;

        /// <summary>Si en este tick (o en el anterior) algún jugador quedó
        /// fuera del cerco. Lo leen los muros para encender su vena.</summary>
        internal static bool AlguienFueraDelCerco => Main.GameUpdateCount < _arderHasta;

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

                if (AethonSellado.CercoDelDefinitivo(n, out Vector2 ancla, out Vector2 mitad)
                    && Vector2.DistanceSquared(ancla, Player.Center) <= AlcanceDelCerco * AlcanceDelCerco)
                {
                    SujetarEnLaSala(ancla, mitad);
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

        /// <summary>LA LEY DE LA SALA para este jugador: el rectángulo del
        /// cerco con el respiro por dentro es donde puede estar su centro.</summary>
        private void SujetarEnLaSala(Vector2 ancla, Vector2 mitad)
        {
            Vector2 min = ancla - mitad + new Vector2(RespiroDelCerco);
            Vector2 max = ancla + mitad - new Vector2(RespiroDelCerco);
            Vector2 centro = Player.Center;
            float fueraX = centro.X < min.X ? min.X - centro.X : (centro.X > max.X ? centro.X - max.X : 0f);
            float fueraY = centro.Y < min.Y ? min.Y - centro.Y : (centro.Y > max.Y ? centro.Y - max.Y : 0f);
            if (fueraX <= 0f && fueraY <= 0f) return;

            // ¿ESTÁ FUERA DE LA SALA o solo PEGADO AL MURO? Fuera: su centro
            // pasó el eje del muro (el borde del rectángulo). Pegado: está
            // dentro, pero en el respiro.
            float allendeX = MathF.Max(0f, fueraX - RespiroDelCerco);
            float allendeY = MathF.Max(0f, fueraY - RespiroDelCerco);
            if (allendeX > 0f || allendeY > 0f)
            {
                // EL TIRÓN HACIA DENTRO: más fuerte cuanto más lejos, con
                // suelo y techo; la velocidad de fuga se entrega a medias.
                _arderHasta = Main.GameUpdateCount + 2UL;
                float lejos = MathF.Max(allendeX, allendeY);
                float paso = MathHelper.Clamp(lejos * TirónDelCerco + SueloDelTirón, SueloDelTirón, TechoDelTirón);
                Vector2 haciaDentro = new Vector2(
                    centro.X < min.X ? 1f : (centro.X > max.X ? -1f : 0f),
                    centro.Y < min.Y ? 1f : (centro.Y > max.Y ? -1f : 0f));
                if (haciaDentro.X != 0f && haciaDentro.Y != 0f) haciaDentro.Normalize();
                Player.position += haciaDentro * paso;
                Player.velocity *= 0.5f;
                return;
            }

            // EL MURO: el centro se clava en el respiro, la velocidad que lo
            // llevaba contra el muro muere ahí y un empujoncito lo separa.
            Vector2 clavado = new Vector2(
                MathHelper.Clamp(centro.X, min.X, max.X),
                MathHelper.Clamp(centro.Y, min.Y, max.Y));
            Player.position += clavado - centro;
            if (centro.X < min.X) { Player.velocity.X = MathF.Max(Player.velocity.X, 0f); Player.position.X += EmpujonDelMuro; }
            if (centro.X > max.X) { Player.velocity.X = MathF.Min(Player.velocity.X, 0f); Player.position.X -= EmpujonDelMuro; }
            if (centro.Y < min.Y) { Player.velocity.Y = MathF.Max(Player.velocity.Y, 0f); Player.position.Y += EmpujonDelMuro; }
            if (centro.Y > max.Y) { Player.velocity.Y = MathF.Min(Player.velocity.Y, 0f); Player.position.Y -= EmpujonDelMuro; }
            if (_frioDeLasChispas <= 0) ChispasDelRoce(clavado);
        }

        /// <summary>EL ROCE: chispas doradas donde el jugador tocó el muro y
        /// un temblor pequeño — solo en la máquina de ese jugador.</summary>
        private void ChispasDelRoce(Vector2 contacto)
        {
            _frioDeLasChispas = FrioDeLasChispas;
            if (Main.dedServ || Main.netMode == 2 || Player.whoAmI != Main.myPlayer) return;
            Pantalla.Sacudir(3f, 0.4f, "Cerco-del-universo");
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
