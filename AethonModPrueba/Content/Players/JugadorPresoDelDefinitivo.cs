using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.NPCs;
using AethonModPrueba.Content.VFX;
using Libreria = AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.Players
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
    /// v6.238 — EL TECHO DE DAÑO DEL ARO (la quinta ley, <see cref="ModifyHurt"/>).
    /// La carta: «en toda esa tanda de ataques y mientras el jugador esté
    /// encerrado en el aro del universo, todo el daño que recibe se reduce
    /// a un 7 % de su vida total en ese momento, aunque cualquier ataque lo
    /// matará si tiene menos de 10 puntos de vida, el daño del ataque de
    /// ira con shader se debe mantener igual sin cambios». Tres reglas:
    ///
    ///  5. EL TECHO. Dentro del aro ningún golpe le quita más que el 7 % de
    ///     su vida MÁXIMA de ese momento (redondeado abajo, nunca menos de
    ///     1). Es un máximo, no un daño fijo: un golpe que ya quitaba menos
    ///     sigue quitando lo mismo.
    ///  6. EL SUELO. Con menos de 10 puntos de vida cualquier golpe que lo
    ///     alcance dentro del aro le quita lo que le queda.
    ///  7. LA IRA NO CAMBIA. La Ira con shader de universo (la vuelta larga,
    ///     el barrido corto y los cuatro haces del estallido) hiere con su
    ///     daño de siempre, sin techo.
    ///
    /// v6.250 — EL FINAL DEL ATAQUE. El aro ya no se apaga en el estallido de
    /// la figura: vive hasta la implosión, y en ella se contrae hasta el
    /// centro (la ley de arriba no cambia: el radio que recibe es el del
    /// reloj del dios, así que el jugador es arrastrado con él). El agujero
    /// rúnico tira del jugador mientras absorbe, y cada una de las diez ondas
    /// del estallido final lo empuja una vez hacia fuera.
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

        /// <summary>v6.238 — LA PORCIÓN DEL TECHO: «todo el daño que recibe
        /// se reduce a un 7 % de su vida total en ese momento». Ningún golpe
        /// que alcance al jugador dentro del aro le quita más de esta fracción
        /// de su vida MÁXIMA en el instante del golpe (con sus mejoras de vida
        /// puestas: <c>statLifeMax2</c>).</summary>
        internal const float PorcionDeVidaDelTecho = 0.07f;

        /// <summary>v6.238 — EL UMBRAL DE LA MUERTE SEGURA: «aunque cualquier
        /// ataque lo matará si tiene menos de 10 puntos de vida». Por debajo de
        /// esta vida, cualquier golpe que lo alcance dentro del aro le quita
        /// lo que le queda.</summary>
        internal const int VidaBajoLaCualTodoMata = 10;

        /// <summary>v6.238 — «el daño del ataque de ira con shader se debe
        /// mantener igual sin cambios»: mientras valga true, la Ira con shader
        /// de universo hiere con su daño de siempre, sin techo ni umbral de
        /// muerte. (Si algún día el techo debiera alcanzarla también, basta
        /// con ponerla en false: nada más cambia.)</summary>
        internal const bool LaIraDelUniversoHiereComoSiempre = true;

        /// <summary>EL TECHO de un golpe dentro del aro para este jugador: el
        /// 7 % de su vida máxima, redondeado abajo y nunca por debajo de
        /// 1. Es la MISMA cuenta en todas las máquinas (solo depende de la
        /// vida máxima, que viaja sincronizada).</summary>
        internal static int TechoDeDaño(Player jugador)
            => Math.Max(1, (int)(jugador.statLifeMax2 * PorcionDeVidaDelTecho));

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

                // v6.250 — EL AGUJERO TIRA DE ÉL (la carta: «este agujero
                // intentará absorber al jugador»): mientras absorbe y mientras
                // implota, una fuerza hacia el ancla, fuerte junto al núcleo.
                float tiron = dios.TirónDelAgujeroDelFinal(Player.Center);
                if (tiron > 0f)
                {
                    Vector2 haciaElAgujero = dios.DefinitivoAncla - Player.Center;
                    float d = haciaElAgujero.Length();
                    if (d > 1f) Player.velocity += haciaElAgujero / d * tiron;
                }

                // v6.250 — LAS ONDAS DEL ESTALLIDO LO EMPUJAN hacia fuera, una
                // vez cada una, cuando su frente lo alcanza.
                dios.EmpujarConElEstallido(Player, ref _ondasFinalesDios, ref _ondasFinalesPuestas);
            }
        }

        /// <summary>v6.250 — De qué dios son las ondas que ya empujaron a
        /// este jugador (una por bit) y cuántas lo hicieron.</summary>
        private int _ondasFinalesDios = -1, _ondasFinalesPuestas;

        /// <summary>¿El jugador vive DENTRO del aro? (la quinta ley): hay un
        /// dios con el aro vivo y el jugador está dentro de su alcance.</summary>
        internal bool EncerradoEnElAro()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (AethonSellado.AroDelDefinitivo(n, out Vector2 ancla, out float _, out float _)
                    && Vector2.DistanceSquared(ancla, Player.Center) <= AlcanceDelAro * AlcanceDelAro)
                    return true;
            }
            return false;
        }

        /// <summary>¿El golpe nace de LA IRA CON SHADER DE UNIVERSO? El daño de
        /// los proyectiles llega con el índice local del proyectil que hirió
        /// (es quien llama a Hurt); se busca ese proyectil y se mira si es un
        /// haz de la librería cuyo perfil lleva el universo de fondo.</summary>
        internal static bool EsLaIraDelUniverso(PlayerDeathReason fuente)
        {
            int indice = fuente.SourceProjectileLocalIndex;
            if (indice < 0 || indice >= Main.maxProjectiles) return false;
            Projectile proyectil = Main.projectile[indice];
            if (proyectil == null || !proyectil.active) return false;
            if (proyectil.ModProjectile is not Libreria.HazDeLaLibreria haz) return false;
            return haz.Conducta != null && haz.Conducta.Perfil != null
                && haz.Conducta.Perfil.UniversoDeFondo;
        }

        /// <summary>v6.238 — LA QUINTA LEY: EL TECHO DE DAÑO DEL ARO. Corre
        /// ANTES de que el daño se cuente (es el gancho que tModLoader ofrece
        /// para cada golpe). Dentro del aro: el daño final no pasa del 7 % de
        /// la vida máxima (<see cref="TechoDeDaño"/>), con menos de 10 de vida
        /// el golpe mata, y la Ira con shader de universo no se toca.</summary>
        public override void ModifyHurt(ref Player.HurtModifiers modifiers)
        {
            if (LaIraDelUniversoHiereComoSiempre && EsLaIraDelUniverso(modifiers.DamageSource)) return;
            if (Main.gameMenu || Player.dead || !Player.active) return;
            if (!EncerradoEnElAro()) return;

            int restante = Player.statLife;
            if (restante > 0 && restante < VidaBajoLaCualTodoMata)
            {
                // EL SUELO: con menos de 10 de vida el golpe le quita lo que le
                // queda (si ya quitaba más, se deja como está).
                int letal = restante;
                modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
                {
                    if (info.Damage > 0 && info.Damage < letal) info.Damage = letal;
                };
            }

            // EL TECHO: el límite más estricto gana, venga de quien venga.
            modifiers.SetMaxDamage(TechoDeDaño(Player));
        }

        /// <summary>LA LEY DEL ARO para este jugador: su centro no pasa del
        /// radio del aro menos el respiro. Todo se cuenta desde el ancla.</summary>
        private void SujetarEnElAro(Vector2 ancla, float radio)
        {
            Vector2 centro = Player.Center;
            Vector2 desde = centro - ancla;
            float lejos = desde.Length();
            float clavo = Math.Max(0f, radio - RespiroDelAro);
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
