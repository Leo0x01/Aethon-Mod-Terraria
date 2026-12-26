using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Players;
using AethonModPrueba.Content.Projectiles.Jefes;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  v6.250 — EL FINAL DEL ATAQUE DEFINITIVO: EL GRITO, LA BRUMA, EL
    //  AGUJERO RÚNICO SUPREMO, LA IMPLOSIÓN Y EL ESTALLIDO.
    //
    //  La carta (palabra por palabra): «para finalizar la cinemática Aethon
    //  Recuerdo luz y oscuro se meten dentro del grimorio y se apagan
    //  desapareciendo, claro eso si es que están vivos, luego de que Aethon
    //  Recuerdo entra al grimorio en caso de estar vivos, o en caso de no
    //  estarlo, apenas termina toda la secuencia y justo antes de terminar
    //  la cinemática, Aethon pega un grito y desaparece en bruma, pero esta
    //  bruma densa se empieza a contraer en un punto justo en el centro de
    //  la bruma y de ahí aparece un potente agujero rúnico supremo con un
    //  fuerte lente gravitacional, este agujero intentará absorber al
    //  jugador y mientras el agujero está presente se tiene que ver como
    //  absorbe muchas partículas, y algunas de estas partículas pueden
    //  dañar al jugador, durante 5 segundos ese agujero se mantendrá
    //  absorbiendo para luego implosionar haciendo que el límite del campo
    //  se contraiga también hacia su centro y dañando al jugador durante
    //  ese momento quitando 100 puntos de vida, en el momento en el que el
    //  límite del campo con el shader de universo llega al centro este
    //  desaparece y el agujero negro se contrae mientras su lente
    //  gravitacional se desaparece y en el momento en el que el lente
    //  desaparece y el agujero se contrae a su máximo explota con ondas
    //  expansivas que empujan al jugador haciendo 11 de daño cada uno, un
    //  total de 4 ondas expansivas rápidas, 3 ondas con una velocidad menor
    //  y 3 ondas un poco más lentas».
    //
    //  LAS SIETE FASES (los números van después de las viejas: viajan por
    //  red y no se mueven):
    //
    //   ENTRADA (90 t) — los recuerdos que siguen vivos dejan su puesto y
    //     se meten en el cuerpo del dios (el grimorio). Su IA lo hace sola,
    //     leyendo este reloj. Si no vive ninguno, la fase se salta.
    //   GRITO FINAL (75 t) — el rugido; desde el tick 10 el cuerpo se
    //     deshace en una bruma densa (DefinitivoCubreAlDios).
    //   BRUMA (60 t) — la bruma se contrae hasta un punto.
    //   AGUJERO (300 t) — nace el agujero (un proyectil hostil registrado
    //     en la lente: su núcleo se pinta ENCIMA de la distorsión), tira
    //     del jugador (la ley del jugador preso) y traga partículas.
    //   IMPLOSIÓN (60 t) — el aro se encoge hasta el centro (RadioDelAroEn)
    //     y el jugador pierde 100 de vida, poco a poco. Nunca lo mata.
    //   COLAPSO (45 t) — el agujero se contrae y su lente se apaga.
    //   ESTALLIDO (270 t) — diez ondas: cuatro rápidas, tres más lentas y
    //     tres todavía más lentas. Cada frente hiere UNA vez a cada jugador
    //     al pasarle por encima (11, nunca mata) y lo empuja hacia fuera.
    //
    //  TODO ES FUNCIÓN DEL RELOJ: el dibujo (las nubes, las partículas
    //  tragadas, las ondas) sale de las mismas cuentas en todas las
    //  máquinas. Solo nacen por red el agujero y las partículas que hieren.
    //  El dibujo vive en AethonSelladoDefinitivoFinalDibujo.cs.
    // ======================================================================
    public partial class AethonSellado
    {
        // ── LA ENTRADA ──
        /// <summary>El tick de la ENTRADA en que el recuerdo que vuelve ya
        /// está tragado y apagado (el dios lo oye).</summary>
        internal const int FINAL_ENTRADA_TRAGA = 60;

        // ── EL GRITO Y LA BRUMA ──
        /// <summary>El tick del grito final en que el cuerpo del dios empieza
        /// a deshacerse en bruma.</summary>
        internal const int FINAL_EL_CUERPO_SE_PARTE = 10;
        /// <summary>El radio (px) de la bruma densa cuando el dios acaba de
        /// deshacerse: la nube que luego se contrae en un punto.</summary>
        internal const float FINAL_BRUMA_RADIO = 440f;
        /// <summary>Los primeros ticks del agujero en que el último resto de
        /// bruma se apaga alrededor de él (la nube no salta: se funde).</summary>
        internal const int FINAL_BRUMA_RESIDUO = 20;

        // ── EL AGUJERO ──
        /// <summary>La escala plena del agujero rúnico supremo (su esfera
        /// mide 55 px por escala: 110 px de núcleo, más su corona de runas).</summary>
        internal const float FINAL_AGUJERO_ESCALA = 2.0f;
        /// <summary>La escala con la que nace y con la que muere (el punto).</summary>
        internal const float FINAL_AGUJERO_ESCALA_MINIMA = 0.12f;
        /// <summary>Los ticks que tarda en nacer.</summary>
        internal const int FINAL_AGUJERO_NACE_EN = 25;
        /// <summary>Cuánto se hincha el agujero durante la implosión.</summary>
        internal const float FINAL_IMPLOSION_HINCHA = 0.14f;
        /// <summary>El tick del colapso en que la lente ya no curva nada.</summary>
        internal const int FINAL_LA_LENTE_MUERE_EN = 30;
        /// <summary>El tirón del agujero (px por tick al cuadrado): fuerte
        /// junto al núcleo y débil lejos. Es un intento: quien corre puede
        /// resistirlo desde lejos.</summary>
        internal const float FINAL_TIRON_CERCA = 0.55f;
        internal const float FINAL_TIRON_LEJOS = 0.12f;
        internal const float FINAL_TIRON_ALCANCE = 900f;
        /// <summary>Las partículas que hieren: nacen de a dos cada tantos
        /// ticks, en la máquina que manda (las demás las reciben por red).</summary>
        internal const int FINAL_PARTICULAS_CADA = 15;
        internal const int FINAL_PARTICULAS_CUANTAS = 2;
        /// <summary>De dónde nacen las partículas tragadas (px del ancla) y a
        /// qué distancia del centro ya están tragadas.</summary>
        internal const float FINAL_PARTICULA_RADIO_LEJOS = 1000f;
        internal const float FINAL_PARTICULA_RADIO_CERCA = 420f;
        internal const int FINAL_LA_GARGANTA = 100;
        public const int FINAL_PARTICULA_VIDA = 220;

        // ── LA IMPLOSIÓN ──
        /// <summary>«quitando 100 puntos de vida»: lo que la implosión quita
        /// en total, repartido tick a tick por sus sesenta ticks.</summary>
        internal const int FINAL_VIDA_QUE_QUITA = 100;
        /// <summary>Cada cuántos ticks el jugador ve la cifra (60 / 15 = cuatro
        /// avisos de 25).</summary>
        internal const int FINAL_AVISA_CADA = 15;

        // ── EL ESTALLIDO ──
        internal const int FINAL_ONDAS_RAPIDAS = 4;
        internal const int FINAL_ONDAS_MEDIANAS = 3;
        internal const int FINAL_ONDAS_LENTAS = 3;
        /// <summary>«un total de 4 ondas expansivas rápidas, 3 ondas con una
        /// velocidad menor y 3 ondas un poco más lentas».</summary>
        internal const int FINAL_ONDAS = FINAL_ONDAS_RAPIDAS + FINAL_ONDAS_MEDIANAS + FINAL_ONDAS_LENTAS;   // 10
        /// <summary>Hasta dónde llega cada frente (px): lo mismo que las
        /// ondas del grito.</summary>
        internal const float FINAL_ONDA_ALCANCE = 2600f;
        internal const float FINAL_ONDA_RAPIDA = 64f;
        internal const float FINAL_ONDA_MEDIANA = 40f;
        internal const float FINAL_ONDA_LENTA = 25f;
        /// <summary>El empujón de cada onda (px por tick hacia fuera).</summary>
        internal const float FINAL_EMPUJON_DE_LA_ONDA = 6f;
        /// <summary>El tick del estallido en que el cuerpo del dios empieza a
        /// volver (con las últimas ondas todavía corriendo).</summary>
        internal const int FINAL_EL_DIOS_VUELVE = 60;
        private static readonly int[] FinalNaceLaOnda = { 4, 12, 20, 28, 52, 68, 84, 116, 136, 156 };
        /// <summary>Las ondas de este estallido que ya pasaron por cada jugador
        /// (un bit por onda; sólo lo mira la máquina que manda).</summary>
        private readonly int[] _finalOndasQuePasaron = new int[Main.maxPlayers];
        /// <summary>A qué distancia del ancla está cada jugador en este tick y
        /// en el anterior (−1: sin dato): lo que cada frente barrió se cruza
        /// con lo que cada jugador recorrió.</summary>
        private readonly float[] _finalLejos = new float[Main.maxPlayers];
        private readonly float[] _finalLejosAntes = new float[Main.maxPlayers];

        /// <summary>Lo que esta implosión ya le quitó a cada jugador desde su
        /// último aviso (solo en la máquina que manda).</summary>
        private readonly int[] _finalQuitadoDesdeElAviso = new int[Main.maxPlayers];

        // ── LAS FASES ───────────────────────────────────────────────────

        /// <summary>LA ENTRADA: el dios espera en su ancla a que sus recuerdos
        /// vivos se metan en él. Si no vive ninguno, la fase se salta en su
        /// primer tick.</summary>
        private void DefEntrada(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            int r = _mDefReloj;
            if (r == 0)
            {
                if (!ViveUnRecuerdo())
                {
                    // «en caso de no estarlo»: nada que tragar
                    DefIrA(D_GRITO_FINAL);
                    return;
                }
                SonarJefe("Sellado_SombrasNacen", 0.7f, 0.3f);
            }
            if (r == FINAL_ENTRADA_TRAGA) SonarJefe("Sellado_PaginaGira", 0.9f, -0.2f);
            if (SeAcabo(DURACION_ENTRADA)) DefIrA(D_GRITO_FINAL);
        }

        /// <summary>¿Vive algún recuerdo de este dios? (los huecos que
        /// guardó al convocarlos, mirando que sigan siendo suyos).</summary>
        private bool ViveUnRecuerdo()
        {
            return EsSuRecuerdo(_mRecuerdoWho) || EsSuRecuerdo(_mRecuerdoOscuroWho);
        }

        private bool EsSuRecuerdo(int quien)
        {
            if (quien < 0 || quien >= Main.maxNPCs) return false;
            NPC n = Main.npc[quien];
            return n != null && n.active && n.ModNPC is RecuerdoDelDios && (int)n.ai[0] == NPC.whoAmI;
        }

        /// <summary>EL GRITO FINAL: «Aethon pega un grito y desaparece en
        /// bruma». El cuerpo se deshace a partir del tick 10.</summary>
        private void DefGritoFinal(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            int r = _mDefReloj;
            if (r == 0)
            {
                SonarJefe("Sellado_Rugido", 1.0f, -0.12f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(255, 226, 150), 0.45f, 0.5f, _mDefAncla);
                    Pantalla.Vineta(0.6f, 3.5f);
                }
            }
            if (r == FINAL_EL_CUERPO_SE_PARTE) SonarJefe("Sellado_SombrasNacen", 0.8f, -0.25f);
            if (SeAcabo(DURACION_GRITO_FINAL)) DefIrA(D_BRUMA);
        }

        /// <summary>LA BRUMA SE CONTRAE: no hay lógica en el dios; la nube
        /// (que se dibuja por código) se encoge con su reloj.</summary>
        private void DefBruma(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            if (SeAcabo(DURACION_BRUMA)) DefIrA(D_AGUJERO);
        }

        /// <summary>EL AGUJERO ABSORBE (cinco segundos): nace una vez, en la
        /// máquina que manda; su proyectil sigue el reloj del dios. Las
        /// partículas que hieren nacen de a dos cada quince ticks.</summary>
        private void DefAgujero(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            int r = _mDefReloj;
            if (r == 0)
            {
                NacerElAgujeroDelFinal();
                SonarJefe("Sellado_Presagio", 1.0f, -0.3f);
                if (!Main.dedServ) Pantalla.Vineta(0.7f, 5.2f);
            }
            if (EsHost && r % FINAL_PARTICULAS_CADA == 0) NacerLasParticulasDelFinal();
            if (SeAcabo(DURACION_AGUJERO)) DefIrA(D_IMPLOSION);
        }

        private void NacerElAgujeroDelFinal()
        {
            if (!EsHost) return;
            // El daño de contacto viaja en ai[1] (el proyectil lo pone en
            // daño solo mientras absorbe: implotando ya no hiere).
            Projectile.NewProjectile(NPC.GetSource_FromAI(), _mDefAncla.X, _mDefAncla.Y, 0f, 0f,
                ModContent.ProjectileType<AgujeroRunicoDelFinalProyectil>(), 0, 0f,
                Main.myPlayer, NPC.whoAmI, (float)DañoDivino(0.9f), 0f);
        }

        private void NacerLasParticulasDelFinal()
        {
            int daño = DañoDivino(0.45f);
            // el brazo de cada tanda: determinista (el reloj del dios manda)
            float brazo = _mDefReloj * 0.618f;
            for (int k = 0; k < FINAL_PARTICULAS_CUANTAS; k++)
            {
                float ang = brazo + k * MathHelper.TwoPi / FINAL_PARTICULAS_CUANTAS;
                float lejos = MathHelper.Lerp(FINAL_PARTICULA_RADIO_CERCA, FINAL_PARTICULA_RADIO_LEJOS,
                    VFXCore.Hash01(NPC.whoAmI, _mDefReloj, k));
                Vector2 nace = _mDefAncla + ang.ToRotationVector2() * lejos;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), nace.X, nace.Y, 0f, 0f,
                    ModContent.ProjectileType<ParticulaAbsorbidaProyectil>(), daño, 0f,
                    Main.myPlayer, NPC.whoAmI, ang, lejos);
            }
        }

        /// <summary>LA IMPLOSIÓN: el aro se encoge (RadioDelAroEn) y el
        /// jugador pierde 100 de vida repartidos por los sesenta ticks.</summary>
        private void DefImplosion(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            int r = _mDefReloj;
            if (r == 0)
            {
                SonarJefe("Sellado_Rugido", 1.0f, -0.35f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(196, 150, 255), 0.5f, 0.4f, _mDefAncla);
                    Pantalla.Vineta(0.85f, 1.4f);
                }
            }
            if (r == DURACION_IMPLOSION - 1)
            {
                // «en el momento en el que el límite del campo … llega al
                // centro este desaparece»: el chasquido del aro al morir
                SonarJefe("Sellado_Rayo", 0.9f, -0.2f);
                if (!Main.dedServ) Pantalla.Flash(new Color(255, 240, 210), 0.3f, 0.6f, _mDefAncla);
            }
            if (EsHost) QuitarLaVidaDeLaImplosion();
            if (SeAcabo(DURACION_IMPLOSION)) DefIrA(D_COLAPSO);
        }

        /// <summary>Lo que la implosión ha quitado en total al acabar el tick
        /// <paramref name="reloj"/> de su fase: una cuenta pura que suma
        /// 100 enteros al llegar al tick 59.</summary>
        internal static int VidaQueQuitaLaImplosion(int reloj)
            => (int)Math.Round(FINAL_VIDA_QUE_QUITA * (reloj + 1) / (double)DURACION_IMPLOSION);

        private void QuitarLaVidaDeLaImplosion()
        {
            int ya = VidaQueQuitaLaImplosion(_mDefReloj - 1);
            int quita = Math.Max(0, VidaQueQuitaLaImplosion(_mDefReloj) - ya);
            bool avisa = (_mDefReloj + 1) % FINAL_AVISA_CADA == 0 || _mDefReloj >= DURACION_IMPLOSION - 1;
            for (int j = 0; j < Main.maxPlayers; j++)
            {
                Player jugador = Main.player[j];
                if (jugador == null || !jugador.active || jugador.dead) continue;
                if (avisa) _finalQuitadoDesdeElAviso[j] = 0;
                if (Vector2.Distance(jugador.Center, _mDefAncla) > JugadorPresoDelDefinitivo.AlcanceDelAro) continue;

                // NUNCA MATA: con menos vida que la que va a quitar, deja en 1
                int quitado = Math.Min(quita, Math.Max(0, jugador.statLife - 1));
                if (quitado > 0)
                {
                    jugador.statLife -= quitado;
                    _finalQuitadoDesdeElAviso[j] += quitado;
                    if (Main.netMode == NetmodeID.Server)
                        NetMessage.SendData(MessageID.SyncPlayer, -1, -1, null, jugador.whoAmI);
                }
                if (avisa && _finalQuitadoDesdeElAviso[j] > 0 && !Main.dedServ)
                    CombatText.NewText(jugador.Hitbox, new Color(235, 70, 55), _finalQuitadoDesdeElAviso[j]);
            }
        }

        /// <summary>EL COLAPSO: el agujero se contrae mientras su lente se
        /// apaga (todo lo hace el proyectil con el reloj del dios).</summary>
        private void DefColapso(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            if (SeAcabo(DURACION_COLAPSO)) DefIrA(D_ESTALLIDO);
        }

        /// <summary>EL ESTALLIDO: el agujero muere y salen las diez ondas.
        /// Cada frente hiere UNA vez a cada jugador al pasarle por encima
        /// (sólo en la máquina que manda, que recuerda cuáles ya pasaron);
        /// el empujón lo aplica la ley del jugador preso en la máquina de
        /// cada jugador.</summary>
        private void DefEstallido(Player presa)
        {
            NPC.Center = _mDefAncla;
            NPC.velocity = Vector2.Zero;
            int r = _mDefReloj;
            if (r == 0)
            {
                DefApagarElFinal();
                SonarJefe("Sellado_Rugido", 1.0f, 0.1f);
                SonarJefe("Sellado_Rayo", 1.0f);
                if (!Main.dedServ)
                {
                    Pantalla.Flash(new Color(255, 250, 235), 0.6f, 1f, _mDefAncla);
                    Pantalla.Vineta(0.5f, 2f);
                }
            }
            if (EsHost) GolpearConLasOndasFinales();
            if (SeAcabo(DURACION_ESTALLIDO)) DefIrA(D_ATURDIDO);
        }

        /// <summary>El tick del estallido en que nace la onda
        /// <paramref name="onda"/> (de 0 a 9).</summary>
        internal static int NaceLaOndaFinal(int onda) => FinalNaceLaOnda[onda];

        /// <summary>Lo que avanza el frente de la onda en un tick.</summary>
        internal static float VelocidadDeLaOndaFinal(int onda)
            => onda < FINAL_ONDAS_RAPIDAS ? FINAL_ONDA_RAPIDA
            : onda < FINAL_ONDAS_RAPIDAS + FINAL_ONDAS_MEDIANAS ? FINAL_ONDA_MEDIANA : FINAL_ONDA_LENTA;

        /// <summary>El radio del frente de la onda <paramref name="onda"/> en
        /// el tick <paramref name="reloj"/> del estallido (−1 si aún no ha
        /// nacido). Muere en el alcance.</summary>
        internal static float RadioDeLaOndaFinal(int reloj, int onda)
        {
            int desde = reloj - NaceLaOndaFinal(onda);
            return desde < 0 ? -1f : Math.Min(desde * VelocidadDeLaOndaFinal(onda), FINAL_ONDA_ALCANCE);
        }

        private void GolpearConLasOndasFinales()
        {
            int reloj = _mDefReloj;
            // Un estallido nuevo empieza limpio: antes de que nazca la primera
            // onda ninguna puede haber pasado por nadie, y nadie tiene todavía
            // un sitio anterior
            if (reloj < FinalNaceLaOnda[0])
            {
                Array.Clear(_finalOndasQuePasaron, 0, _finalOndasQuePasaron.Length);
                for (int j = 0; j < Main.maxPlayers; j++) _finalLejosAntes[j] = -1f;
            }
            for (int j = 0; j < Main.maxPlayers; j++)
            {
                Player jugador = Main.player[j];
                _finalLejos[j] = jugador != null && jugador.active && !jugador.dead
                    ? Vector2.Distance(jugador.Center, _mDefAncla) : -1f;
            }
            for (int onda = 0; onda < FINAL_ONDAS; onda++)
            {
                float radio = RadioDeLaOndaFinal(reloj, onda);
                if (radio < 0f || radio >= FINAL_ONDA_ALCANCE) continue;
                float radioAntes = Math.Max(0f, RadioDeLaOndaFinal(reloj - 1, onda));
                for (int j = 0; j < Main.maxPlayers; j++)
                {
                    Player jugador = Main.player[j];
                    if (jugador == null || !jugador.active || jugador.dead) continue;
                    // UNA vez por onda: el empujón de la propia onda lleva al jugador hacia
                    // fuera y, sin esta memoria, en el tick siguiente vuelve a quedar bajo el
                    // frente y recibe un segundo golpe de la misma onda
                    if ((_finalOndasQuePasaron[j] & (1 << onda)) != 0) continue;
                    float lejos = _finalLejos[j];
                    float lejosAntes = _finalLejosAntes[j] >= 0f ? _finalLejosAntes[j] : lejos;
                    if (lejos > FINAL_ONDA_ALCANCE && lejosAntes > FINAL_ONDA_ALCANCE) continue;
                    if (!ElFrentePasoPor(lejos, lejosAntes, radioAntes, radio)) continue;
                    _finalOndasQuePasaron[j] |= 1 << onda;
                    HerirConLaOnda(jugador);
                }
            }
            // lo de ahora pasa a ser lo de antes
            Array.Copy(_finalLejos, _finalLejosAntes, Main.maxPlayers);
        }

        // ── LAS CONSULTAS (la ley del jugador preso, el proyectil y el arnés) ──

        /// <summary>EL TIRÓN DEL AGUJERO sobre un punto del mundo (0 si el
        /// agujero no está absorbiendo).</summary>
        internal float TirónDelAgujeroDelFinal(Vector2 punto)
        {
            if (!DefinitivoActivo || (_mDefFase != D_AGUJERO && _mDefFase != D_IMPLOSION)) return 0f;
            return TirónDelAgujeroFinal(Vector2.Distance(punto, _mDefAncla));
        }

        /// <summary>El tirón según la distancia al centro (cuenta pura).</summary>
        internal static float TirónDelAgujeroFinal(float distancia)
            => MathHelper.Lerp(FINAL_TIRON_CERCA, FINAL_TIRON_LEJOS,
                MathHelper.Clamp(distancia / FINAL_TIRON_ALCANCE, 0f, 1f));

        /// <summary>LA ESCALA DEL AGUJERO en cada fase y tick de su vida
        /// (0 cuando no debe existir).</summary>
        internal static float EscalaDelAgujeroFinal(byte fase, int reloj)
        {
            switch (fase)
            {
                case D_AGUJERO:
                    return MathHelper.Lerp(FINAL_AGUJERO_ESCALA_MINIMA, FINAL_AGUJERO_ESCALA,
                        Suave01(MathHelper.Clamp(reloj / (float)FINAL_AGUJERO_NACE_EN, 0f, 1f)));
                case D_IMPLOSION:
                    return FINAL_AGUJERO_ESCALA * (1f + FINAL_IMPLOSION_HINCHA
                        * MathHelper.Clamp(reloj / (float)(DURACION_IMPLOSION - 1), 0f, 1f));
                case D_COLAPSO:
                    return MathHelper.Lerp(FINAL_AGUJERO_ESCALA * (1f + FINAL_IMPLOSION_HINCHA), FINAL_AGUJERO_ESCALA_MINIMA,
                        Suave01(MathHelper.Clamp(reloj / (float)(DURACION_COLAPSO - 1), 0f, 1f)));
                default:
                    return 0f;
            }
        }

        /// <summary>CUÁNTO CURVA LA LENTE del agujero (0..1): entera mientras
        /// absorbe y mientras implota; en el colapso se apaga antes que el
        /// agujero («el agujero negro se contrae mientras su lente
        /// gravitacional se desaparece»).</summary>
        internal static float LenteDelAgujeroFinal(byte fase, int reloj)
        {
            if (fase == D_COLAPSO)
                return 1f - Suave01(MathHelper.Clamp(reloj / (float)FINAL_LA_LENTE_MUERE_EN, 0f, 1f));
            return fase == D_AGUJERO || fase == D_IMPLOSION ? 1f : 0f;
        }

        /// <summary>El agujero existe en esta fase (lo lee el proyectil para
        /// vivir o morir).</summary>
        internal static bool ViveElAgujeroFinal(byte fase)
            => fase == D_AGUJERO || fase == D_IMPLOSION || fase == D_COLAPSO;

        /// <summary>LOS OJOS SE APAGAN CON EL DIOS en el final (lo que les
        /// queda de presencia): 1 siempre, salvo desde el grito final hasta
        /// el colapso; vuelven con el cuerpo en el estallido.</summary>
        internal float DefinitivoApagaLosOjos
        {
            get
            {
                if (!DefinitivoActivo) return 1f;
                if (_mDefFase == D_GRITO_FINAL)
                    return 1f - Suave01(MathHelper.Clamp(_mDefReloj / 20f, 0f, 1f));
                if (_mDefFase >= D_BRUMA && _mDefFase <= D_COLAPSO) return 0f;
                if (_mDefFase == D_ESTALLIDO)
                    return Suave01(MathHelper.Clamp((_mDefReloj - FINAL_EL_DIOS_VUELVE) / 60f, 0f, 1f));
                return 1f;
            }
        }

        /// <summary>EL EMPUJÓN DE LAS ONDAS para un jugador: cada onda lo
        /// empuja UNA vez, cuando su frente lo alcanza (por eso se recuerda
        /// cuáles ya lo hicieron). Corre en la máquina de ese jugador.</summary>
        internal void EmpujarConElEstallido(Player jugador, ref int diosDeLasOndas, ref int puestas)
        {
            if (!DefinitivoActivo || _mDefFase != D_ESTALLIDO || _mDefReloj < 0) return;
            if (diosDeLasOndas != NPC.whoAmI)
            {
                diosDeLasOndas = NPC.whoAmI;
                puestas = 0;
            }
            // Un estallido nuevo empieza limpio (antes de que nazca la primera
            // onda ninguna puede haber empujado: también sirve si el dios
            // vuelve a nacer en el mismo hueco)
            if (_mDefReloj < 4) puestas = 0;
            float lejos = Vector2.Distance(jugador.Center, _mDefAncla);
            if (lejos > FINAL_ONDA_ALCANCE) return;
            Vector2 haciaFuera = lejos > 1f ? (jugador.Center - _mDefAncla) / lejos : -Vector2.UnitY;
            for (int onda = 0; onda < FINAL_ONDAS; onda++)
            {
                if ((puestas & (1 << onda)) != 0) continue;
                float radio = RadioDeLaOndaFinal(_mDefReloj, onda);
                if (radio < 0f || lejos > radio) continue;
                puestas |= 1 << onda;
                jugador.velocity += haciaFuera * FINAL_EMPUJON_DE_LA_ONDA;
            }
        }

        /// <summary>EL FINAL DEJA EL CAMPO LIMPIO: el agujero y sus partículas
        /// mueren (solo en la máquina que manda; sus propias IA los matan
        /// también si el dios ya no está en su final).</summary>
        private void DefApagarElFinal()
        {
            if (!EsHost) return;
            AgujeroRunicoDelFinalProyectil.ApagarLosDe(NPC.whoAmI);
            ParticulaAbsorbidaProyectil.ApagarLasDe(NPC.whoAmI);
        }

        // ── EL ECO EN LOS CLIENTES (lo llama el dibujo) ─────────────────
        private int _defFinalVisto;       // la última fase del final de la que ya sonó su arranque
        private int _defFinalOndasVistas; // cuántas ondas del estallido ya sonaron

        /// <summary>En los clientes la IA del dios no corre: los rugidos, los
        /// destellos y el chasquido de cada onda se disparan aquí con el reloj
        /// que el cliente adelanta en el dibujo.</summary>
        private void EcoDelFinalEnLaRed()
        {
            byte fase = _mDefFase;
            int r = Math.Max(0, _mDefReloj);
            bool enElFinal = fase >= D_ENTRADA && fase <= D_ESTALLIDO;
            if (!enElFinal)
            {
                _defFinalVisto = -1;
                _defFinalOndasVistas = 0;
                return;
            }
            if (_defFinalVisto != fase)
            {
                _defFinalVisto = fase;
                _defFinalOndasVistas = 0;
                if (fase == D_ENTRADA && r < 12 && ViveUnRecuerdoEnLaRed()) SonarJefe("Sellado_SombrasNacen", 0.7f, 0.3f);
                if (fase == D_GRITO_FINAL && r < 12)
                {
                    SonarJefe("Sellado_Rugido", 1.0f, -0.12f);
                    Pantalla.Flash(new Color(255, 226, 150), 0.45f, 0.5f, _mDefAncla);
                    Pantalla.Vineta(0.6f, 3.5f);
                }
                if (fase == D_AGUJERO)
                {
                    SonarJefe("Sellado_Presagio", 1.0f, -0.3f);
                    Pantalla.Vineta(0.7f, 5.2f);
                }
                if (fase == D_IMPLOSION)
                {
                    SonarJefe("Sellado_Rugido", 1.0f, -0.35f);
                    Pantalla.Flash(new Color(196, 150, 255), 0.5f, 0.4f, _mDefAncla);
                    Pantalla.Vineta(0.85f, 1.4f);
                }
                if (fase == D_ESTALLIDO)
                {
                    SonarJefe("Sellado_Rugido", 1.0f, 0.1f);
                    Pantalla.Flash(new Color(255, 250, 235), 0.6f, 1f, _mDefAncla);
                    Pantalla.Vineta(0.5f, 2f);
                }
            }
            if (fase == D_GRITO_FINAL && r == FINAL_EL_CUERPO_SE_PARTE) SonarJefe("Sellado_SombrasNacen", 0.8f, -0.25f);
            if (fase == D_ENTRADA && r == FINAL_ENTRADA_TRAGA) SonarJefe("Sellado_PaginaGira", 0.9f, -0.2f);
            if (fase == D_IMPLOSION && r >= DURACION_IMPLOSION - 1)
            {
                SonarJefe("Sellado_Rayo", 0.9f, -0.2f);
                Pantalla.Flash(new Color(255, 240, 210), 0.3f, 0.6f, _mDefAncla);
            }
            while (fase == D_ESTALLIDO && _defFinalOndasVistas < FINAL_ONDAS && r >= NaceLaOndaFinal(_defFinalOndasVistas))
                SonarJefe("Sellado_Rayo", 0.7f, 0.3f - 0.06f * _defFinalOndasVistas++);
        }

        private bool ViveUnRecuerdoEnLaRed()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.ModNPC is RecuerdoDelDios && (int)n.ai[0] == NPC.whoAmI) return true;
            }
            return false;
        }
    }
}
