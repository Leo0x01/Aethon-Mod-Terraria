using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.Projectiles.Sombras
{
    /// <summary>
    /// SombraEspiralGuardianProyectil — v6.194 (T10) — LA ESPIRAL QUE
    /// ENREDA AL GUARDIÁN DE LA MAZMORRA.
    ///
    /// LA LETRA (completa): «mejor hagamos una animacion nueva para el
    /// guardian de la mazmorra, despues de que se cumpla la animacion de
    /// ser devorado, las otras veces que sea visto por el grimorio del
    /// eterno, el grimorio del eterno lanzara su ataque de tentaculos
    /// negros que se llaman la sombra de la pagina hacia el guardian de
    /// la mazmorra, este quedara paralizado y sin moverse, las sombras de
    /// las paginas no iran en linea recta hacia el guardian lo que haran
    /// es como una coreografia iendo en forma espiral, enredando al
    /// guardian, paralizandolo y comiendo su vida a 10% por segundo por
    /// cada sombra de la pagina, recuerda Sombra de la pagina es un arma
    /// de referencia que existe en el mod, no te inventes sombras,
    /// tentaculos ni cosas raras, el arma ya existe y su nombre es
    /// Sombra de la Pagina».
    ///
    /// LA IMPLEMENTACIÓN (SIN inventar nada):
    ///  · QUIÉN: el GRIMORIO DEL ETERNO lo lanza (FaucesGlobalNPC lo
    ///    arma al VER al guardián — la carta de la mazmorra ya vive ahí).
    ///  · QUÉ: el proyectil ES EL DEL ARMA — cada sombra de la espiral
    ///    nace como SombraPaginaProyectil (la FAUCE del arma, con su
    ///    masa, sus ojos y sus colmillos dibujados por el motor) y viaja
    ///    EN ESPIRAL hacia el guardián: no en línea recta — el radio de
    ///    la espiral se cierra a medida que avanza (la coreografía de la
    ///    letra), girando alrededor del rumbo al guardián.
    ///  · AL ENREDARLO: esta clase (el DIRECTOR de la espiral) mantiene
    ///    al guardián PARALIZADO (velocity = 0, aiStyle congelado vía
    ///    FaucesGlobalNPC.EnFauces — el festín ya sabe congelar) y come
    ///    su vida un 1 % POR SEGUNDO POR CADA SOMBRA viva enredada
    ///    (v6.195: era el 10 % — se lo comía en dos segundos).
    ///  · VISUAL: las sombras del arma dibujan su cadena de tinta (la
    ///    columna de LibreriaDeSombras) — nada nuevo que inventar: la espiral
    ///    ES la coreografía de las fauces del arma envolviéndolo.
    /// </summary>
    public class SombraEspiralGuardianProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const int SOMBRAS = 5;        // las cinco sombras de la espiral
        // v6.195 (la letra: «ahora el guardian de la mazmorra muere muy
        //     rapido, que cada sombra de la pagina solo le haga 1% de daño
        //     por segundo al guardian»): era 0,10 — con las cinco sombras
        //     enredadas se lo comía en 2 s. Ahora 1 % de la vida MÁXIMA por
        //     segundo POR sombra: 5 %/s con la espiral completa (la espiral
        //     de 10 s le quita como máximo la mitad de la vida).
        private const float DRENAJE = 0.01f;   // 1 % de vida MÁXIMA por segundo por sombra
        private const int DURACION = 600;     // 10 s de espiral (luego el guardián escapa)

        private NPC Guardian => Projectile.ai[0] >= 0 && Projectile.ai[0] < Main.npc.Length
            ? Main.npc[(int)Projectile.ai[0]] : null;

        /// <summary>El tick de reloj propio (ai[1] — 60 por segundo).</summary>
        private float Reloj => Projectile.ai[1];

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.tileCollide = false;
            Projectile.friendly = true;          // el golpe del grimorio
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = DURACION;
            Projectile.netImportant = true;
            Projectile.hide = true;              // el director no se dibuja: dibujan LAS FAUCES
        }

        public static int Spawn(NPC guardian, Player portador)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return -1;
            try
            {
                if (guardian == null || !guardian.active) return -1;
                int idx = Projectile.NewProjectile(portador.GetSource_FromThis(),
                    portador.Center, Vector2.Zero,
                    ModContent.ProjectileType<SombraEspiralGuardianProyectil>(),
                    0, 0f, portador.whoAmI, guardian.whoAmI);
                if (idx >= 0 && idx < Main.maxProjectiles)
                {
                    Main.projectile[idx].timeLeft = DURACION;
                    Main.projectile[idx].netUpdate = true;
                }
                return idx;
            }
            catch (System.Exception exRegistro)
            { RegistroSistema.Fallo("SombraEspiral.Spawn", exRegistro); return -1; }
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                float t = Reloj;
                NPC guardian = Guardian;
                Player portador = Main.player[Projectile.owner];
                if (guardian == null || !guardian.active || guardian.life <= 0 ||
                    portador == null || !portador.active)
                { Projectile.Kill(); return; }

                // ══ LA PARÁLISIS (la letra: «quedara paralizado y sin
                //    moverse») — cada tick del director: la arremetida
                //    del guardián se CONGELA (velocity a cero y su IA
                //    quieta: el festín de las Fauces ya congela así) ══
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    guardian.velocity = Vector2.Zero;
                    guardian.position = guardian.oldPosition;   // sin moverse
                    guardian.netUpdate = true;
                }

                // ══ LAS CINCO SOMBRAS DE LA ESPIRAL: cada una es EL
                //    PROYECTIL DEL ARMA (SombraPaginaProyectil — la
                //    fauce del arma, SIN tocarla: nace hostil a NADIE y
                //    amarrada a su hueco de la espiral por ESTE director
                //    — su dibujo, su masa y sus ojos son los del arma) ══
                if (t < 2f && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    for (int i = 0; i < SOMBRAS; i++)
                        SpawnSombraDelArma(guardian, portador, i);
                }

                // ══ LA COREOGRAFÍA ESPIRAL (la letra: «no iran en linea
                //    recta […] iendo en forma espiral, enredando al
                //    guardian»): cada sombra del arma viaja por SU
                //    hélice — el radio CIERRA de 340 px a 40 px mientras
                //    el ángulo base gira (2,4 rad/s desfasado por sombra:
                //    cinco brazos que se enroscan) — y su cabeza apunta
                //    al guardián al enredarlo ══
                float avance = MathHelper.Clamp(t / 110f, 0f, 1f);   // el cierre de la espiral
                float radio = MathHelper.Lerp(340f, 40f, avance);
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active) continue;
                    if (p.ModProjectile is not SombraPaginaProyectil sombra) continue;
                    if (!EsDeMiEspiral(p)) continue;

                    int k = (int)(p.ai[2] % 16f);   // su hueco (0..4 — viaja en ai[2] módulo)
                    if (k >= SOMBRAS) continue;
                    float ang = t * 0.045f + k * (MathHelper.TwoPi / SOMBRAS);
                    Vector2 objetivo = guardian.Center + ang.ToRotationVector2() * radio;
                    Vector2 hacia = objetivo - p.Center;
                    float dist = hacia.Length();
                    if (dist > 1f)
                        p.velocity = Vector2.Lerp(p.velocity,
                            hacia.SafeNormalize(Vector2.UnitX) * MathHelper.Clamp(dist * 0.10f, 6f, 46f), 0.25f);
                    p.rotation = (guardian.Center - p.Center).ToRotation();
                    p.netUpdate = true;
                }

                // ══ EL DRENAJE (la letra de la v6.195: «que cada sombra de la
                //    pagina solo le haga 1% de daño por segundo al guardian»):
                //    cada 60 t, 1 % de la vida MÁXIMA × las sombras VIVAS ══
                if (Main.netMode != NetmodeID.MultiplayerClient && t > 130f && t % 60f == 0f)
                {
                    int vivas = 0;
                    for (int i = 0; i < Main.maxProjectiles; i++)
                    {
                        Projectile p = Main.projectile[i];
                        if (p != null && p.active && EsDeMiEspiral(p) &&
                            p.ModProjectile is SombraPaginaProyectil) vivas++;
                    }
                    if (vivas > 0)
                    {
                        int dmg = Math.Max(1, (int)(guardian.lifeMax * DRENAJE) * vivas);
                        // el golpe del GRIMORIO: el cauce del GolpeMotor NO —
                        // el guardián tiene la 9999: daño DIRECTO (la casa:
                        // el festín ya resta vida directo en la autoridad)
                        guardian.life -= dmg;
                        guardian.netUpdate = true;
                        if (guardian.life < 0) guardian.life = 0;
                        if (!Main.dedServ)
                        {
                            CombatText.NewText(guardian.Hitbox, new Color(196, 130, 255), dmg);
                            LibreriaDeSombras.Bruma(guardian.Center, 40f, 0.7f,
                                Main.GlobalTimeWrappedHourly, (int)t);
                        }
                        // v6.198 — SIN checkDead() DIRECTO: la muerte del
                        // guardián pasa por el cauce del juego (hitCallback/
                        // StrikeNPC al tick siguiente), no por la ejecución
                        // sumaria del proyectil — la cura de la «muerte al
                        // instante» de la v6.197 sin matar la espiral.
                    }
                }

                // LA VOZ del libro al abrir la espiral (LibreriaDeEcos: flotando)
                if (t == 1f && !Main.dedServ && Projectile.owner == Main.myPlayer)
                    EcoRed.HablarAlPortador(portador, "Mods.AethonModPrueba.Armas.GuardianEspiral",
                        new Color(196, 138, 255), rugido: true, escala: 0.62f, prioridad: true);
            }
            catch (System.Exception exRegistro)
            { RegistroSistema.Fallo("SombraEspiral.AI", exRegistro); }
        }

        /// <summary>¿Esta sombra del ARMA pertenece a MI espiral? (la marca:
        /// nacieron de MÍ en este tick-0 — viaja en localAI[2] = mi whoAmI+1).</summary>
        private bool EsDeMiEspiral(Projectile p)
            => p.localAI[2] == Projectile.whoAmI + 1f;

        /// <summary>Nace una sombra DEL ARMA (SombraPaginaProyectil — el
        /// proyectil del arma, intacto) amarrada a su hueco de la espiral:
        /// su hueco viaja en ai[2] módulo 16, mi firma en localAI[2].</summary>
        private void SpawnSombraDelArma(NPC guardian, Player portador, int hueco)
        {
            try
            {
                Vector2 cuna = portador.Center + new Vector2(-60f + hueco * 30f, -20f);
                int idx = Projectile.NewProjectile(portador.GetSource_FromThis(),
                    cuna, Vector2.Zero,
                    ModContent.ProjectileType<SombraPaginaProyectil>(),
                    0, 0f, portador.whoAmI);
                if (idx < 0 || idx >= Main.maxProjectiles) return;
                Projectile p = Main.projectile[idx];
                p.timeLeft = DURACION + 60;
                p.netUpdate = true;
                // su hueco de la espiral (ai[2] lo usa de reloj el arma…
                // así que el hueco viaja en localAI[0]) y mi firma:
                p.localAI[0] = hueco;
                p.localAI[2] = Projectile.whoAmI + 1f;
                // y en ai[1] (la fase del arma) la mando a su MORDISCO
                // espiritual: la fauce se queda ENREDADA (su cadena
                // dibuja la espiral — no caza: la coreografía la llevo YO)
                p.ai[1] = 2;   // FASE_MORDISCO del arma: pegada a su presa
                p.ai[0] = guardian.whoAmI + 1;   // su presa ES el guardián
                if (p.ModProjectile is SombraPaginaProyectil sombra)
                {
                    sombra.DeDespertar = false;
                    sombra.DanoHeredado = 0;   // el drenaje es el 1 %/s del director
                }
            }
            catch (System.Exception exRegistro)
            { RegistroSistema.Fallo("SombraEspiral.Fauce", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor) => false;   // dibujan las fauces del arma
    }
}
