// ============================================================================
//  SombraDeLaPaginaJefeProyectil — v6.203 — LA SOMBRA DE LA PÁGINA DEL JEFE.
//
//  LA CARTA (textual, v6.202): «los tentaculos del jefe Aethon sellado deben
//  ser los proyectiles del arma sombra de la pagina, pero para que no hayan
//  interferencias, debes crear un nuevo proyectil de jefe que se llamara
//  sombra de la pagina jefe».
//
//  LA CARTA (textual, v6.203): «los tentaculos sombra de la pagina de Aethon
//  estan muy juntos a el, debes estirarlos mas que no esten tan pegados,
//  ademas el debe usarlos para atacar, por ejemplo que en un ataque los
//  extire hasta cubrir la pantalla y los haga girar lentemante mientras
//  dispara un muchos proyectiles con formas de runas».
//
//  LA COPIA FIEL: este proyectil es el dibujo del arma
//  (SombraPaginaEterno, la página del Grimorio del Eterno) COPIADO — la
//  MISMA piel de la casa: ColumnaViva (la física verlet del látigo) + la
//  MASA LISA Y NEGRA (sin ojos, sin colmillos — la página original) + la
//  BRUMA que exhala + la CabezaDeBruma de la punta. Lo que cambió para el
//  JEFE (y solo eso):
//    · LA RAÍZ: nace del CENTRO DEL DIOS y lo sigue (el arma la ancla al
//      libro flotante del jugador; aquí jamás se toca Main.player[owner]
//      como raíz — CERO interferencias con el arma).
//    · LA PRESA: el JUGADOR que mira el jefe (jefe.target — jamás un NPC).
//    · EL DAÑO: hostil del jefe (DañoDivino), no la fórmula del grimorio.
//    · EL PAGO: sin grimorio, sin SombrasGastadas, sin absorción.
//
//  LOS CUATRO MODOS DE LA CORONA (viajan en ModoSombra):
//    0 ORBITAR    la corona ESTIRADA (v6.203: el radio pasa de 150 ± 55 a
//                 330 ± 110 px — la carta: «estirarlos más, que no estén
//                 tan pegados»).
//    1 LATIGAZO   todas a la vez se lanzan sobre la presa en hélice.
//    2 EXTENDIDA  LA PÁGINA GIGANTE (v6.203): la corona se estira hasta el
//                 radio que pide el dios (600 px: cubre la pantalla) y gira
//                 DESPACIO (0,022 rad/t — una vuelta cada 4,8 s) mientras
//                 las puntas escupen runas (lo dispara el motor).
//    3 RECOGERSE  LA MUERTE (v6.203): las sombras se pliegan en el dios y
//                 se apagan con él (40 t).
//
//  v6.210 — LA CARTA: «sobre los tentaculos o sombras de la pagina del
//  aethon sellado, quitalas no necesitan mostrarse, pero si convertirlas
//  en un ataque atrapa al jugador y le quita siempre el 2% de vida maxima
//  por tentaculo durante 5 segundos, es un ataque que no se puede
//  esquivar y el ataque de tentaculos es en espiral, mientras los
//  tentaculos estan absorbiendo la vida del jugador Aethon sellado se
//  aleja un poco». LA CORONA YA NO SE MUESTRA: nace PLEGADA (modo 4,
//  escondida en el cuerpo del dios) y SOLO existe el ataque de LA TRAMPA:
//    4 PLEGADA    escondida en el dios: ni se ve ni muerde (la carta manda).
//    5 ASOMAR     LA ESPIRAL: desciende del dios hacia la presa girando en
//                 espiral (el telegrafo de 60 t — se las VE venir).
//    6 ENREDAR    LA TRAMPA CERRÓ: la sombra ABRAZA a la presa (inevitable)
//                 y DRENA su vida los 5 s (la mordida la firma el dios:
//                 MorderLaTrampa en el motor).
//    (v6.241 — la cabecera decía «se la puede MATAR a golpes»: no se puede.
//    La sombra es un proyectil hostil, no amistoso, y nada del mod deja al
//    jugador destruir uno; el abrazo dura los 5 s de la carta.)
//    7 PLEGARSE   la trampa acabó: la sombra se recoge en el dios y vuelve
//                 al modo 4 (plegada).
// ============================================================================

using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    public class SombraDeLaPaginaJefeProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        // ── EL ESTADO (todo viaja por la red — el patrón del tentáculo del jefe) ──
        /// <summary>El índice de ESTA sombra en la corona (para el ángulo).</summary>
        public int Indice;
        /// <summary>¿Cuántas sombras tiene la corona? (1: es una sombra del REBAÑO suelto).</summary>
        public int Total;
        /// <summary>El whoAmI del jefe dueño (la raíz lo sigue).</summary>
        public int DueñoJefe;
        /// <summary>La semilla de la corona (determinista en la red).</summary>
        public int Semilla;
        /// <summary>El modo: 0 ORBITAR · 1 LATIGAZO · 2 EXTENDIDA (la página gigante) · 3 RECOGERSE (la muerte).</summary>
        public byte ModoSombra;
        /// <summary>El reloj del latigazo y de la recogida (crece en los modos 1 y 3).</summary>
        public int RelojLatigo;
        /// <summary>El radio de la página gigante (solo lo lee el lado que lleva la lógica).</summary>
        public float RadioPagina = 600f;

        private const byte MODO_ORBITAR = 0;
        private const byte MODO_LATIGAZO = 1;
        private const byte MODO_EXTENDIDA = 2;
        private const byte MODO_RECOGERSE = 3;
        /// <summary>v6.210 — LA CORONA PLEGADA: escondida en el dios (la carta: no se muestra).</summary>
        public const byte MODO_PLEGADA = 4;
        private const byte MODO_ASOMAR = 5;
        private const byte MODO_ENREDAR = 6;
        private const byte MODO_PLEGARSE = 7;

        /// <summary>v6.203 — EL RADIO DE LA CORONA ESTIRADA (antes 150 ± 55: pegadas al dios).</summary>
        private const float RADIO_CORONA = 330f;
        private const float RESPIRO_CORONA = 110f;
        /// <summary>v6.203 — EL SUELO de la corona: ninguna punta se acerca al dios
        /// más que esto (la respiración baja hasta 220; el suelo la levanta).</summary>
        private const float SUELO_CORONA = 240f;
        /// <summary>v6.203 — el giro LENTO de la página gigante (rad por tick: una vuelta cada 4,8 s).</summary>
        private const float GIRO_PAGINA = 0.022f;
        /// <summary>v6.203 — los ticks que tarda una sombra en plegarse en el dios.</summary>
        private const float T_RECOGIDA = 40f;

        /// <summary>El ángulo compartido de la página gigante (solo el lado de la lógica: el cliente recibe la posición).</summary>
        private float _giroPagina;
        /// <summary>El radio donde estaba la sombra cuando el dios la RECOGIÓ.</summary>
        private float _radioAlRecoger = RADIO_CORONA;
        /// <summary>El centro del dios tal como lo vio esta sombra en su tick anterior (LA CORONA VIAJA CON EL DIOS).</summary>
        private Vector2 _centroDelDiosVisto;
        private bool _centroDelDiosVistoOk;

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hostile = true;       // EL JEFE MANDA: daña al jugador
            Projectile.friendly = false;     // JAMÁS daña a un NPC (jamás al dios)
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 60 * 60 * 30;   // vive con la pelea (el jefe la retira)
            Projectile.netImportant = true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA IA — la corona estirada, el latigazo, la página gigante y
        //  la recogida (SIN tocar al arma del jugador)
        // ════════════════════════════════════════════════════════════
        public override void AI()
        {
            NPC jefe = Main.npc[DueñoJefe];
            // EL JEFE MURIÓ: la sombra se disuelve
            if (jefe == null || !jefe.active || jefe.life <= 0)
            {
                Projectile.Kill();
                return;
            }

            // sin presa válida no hay a quién morder (guarda de jefe.target)
            if (jefe.target < 0 || jefe.target >= Main.maxPlayers) { Projectile.Kill(); return; }
            Player presa = Main.player[jefe.target];
            if (presa == null || !presa.active || presa.dead) return;

            float tiempo = Main.GlobalTimeWrappedHourly;
            int N = Math.Max(1, Total);
            int i = Math.Clamp(Indice, 0, N - 1);
            float agresivo = jefe.life * 3 < jefe.lifeMax ? 1.35f : 1f;   // fase 3: errática

            // LA CORONA VIAJA CON EL DIOS (v6.203): la sombra se desplaza lo que
            // se desplazó el dios en este tick y SOBRE ESO converge a su sitio.
            // Sin esto, una embestida de 34 px/t «tragaba» las puntas que iba
            // alcanzando (el Lerp del 14 % iba 240 px por detrás: puntas a 0 px
            // del dios durante la embestida) y cada teleport dejaba la corona
            // colgada del sitio viejo.
            if (_centroDelDiosVistoOk) Projectile.Center += jefe.Center - _centroDelDiosVisto;
            _centroDelDiosVisto = jefe.Center;
            _centroDelDiosVistoOk = true;
            // LA FASE de cada sombra: en la corona, su asiento; en el rebaño
            // suelto, el ángulo áureo de su índice (antes las del rebaño
            // caían TODAS en el mismo punto: se apilaban en una sola sombra)
            float fase = N > 1 ? i * 6.2831853f / N : (Indice * 2.3999632f) % 6.2831853f;

            if (ModoSombra == MODO_ORBITAR)
            {
                // LA CORONA ESTIRADA (v6.203): cada sombra en SU ángulo, a
                // 330 ± 110 px del dios — la punta orbita y RESPIRA hacia la presa
                float ang = fase + tiempo * 0.9f * agresivo;
                float radio = (RADIO_CORONA + RESPIRO_CORONA * MathF.Sin(tiempo * 0.7f + i * 1.3f)) * agresivo;
                Vector2 respecto = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Vector2 punta = jefe.Center + respecto;
                // la presa TIRA de la punta POR LA CUERDA (el lado que le da se
                // combe hacia ella) — JAMÁS por el radio: el tirón viejo (el 14 %
                // del vector entero a la presa) acortaba TODAS las puntas un 14 %
                // y las del lado opuesto hasta 158 px cuando el jugador se
                // acercaba al dios (lo midió el arnés)
                Vector2 radial = respecto / radio;
                Vector2 hacia = presa.Center - punta;
                punta += (hacia - radial * Vector2.Dot(hacia, radial)) * 0.14f;
                // EL SUELO de la corona: ninguna punta se acerca al dios
                Vector2 respectoFinal = punta - jefe.Center;
                float suelo = SUELO_CORONA * agresivo;
                if (respectoFinal.LengthSquared() < suelo * suelo)
                    punta = jefe.Center + respectoFinal.SafeNormalize(radial) * suelo;
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.14f);
            }
            else if (ModoSombra == MODO_LATIGAZO)
            {
                // EL LATIGAZO: se LANZA sobre la presa en HÉLICE
                const float duracion = 70f;
                RelojLatigo++;
                float avance = Math.Clamp(RelojLatigo / duracion, 0f, 1f);
                float ang = fase + tiempo * 2.2f;
                // la hélice SE CIERRA conforme avanza: arranca ancha y cae sobre la presa
                float radio = (220f + 60f * agresivo) * (1f - avance * 0.92f);
                Vector2 nucleo = Vector2.Lerp(jefe.Center, presa.Center, avance);
                Vector2 punta = nucleo + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.30f);
                // al terminar el latigazo: vuelve a la corona
                if (RelojLatigo >= duracion)
                {
                    ModoSombra = MODO_ORBITAR;
                    RelojLatigo = 0;
                    Projectile.netUpdate = true;
                }
            }
            else if (ModoSombra == MODO_EXTENDIDA)
            {
                // LA PÁGINA GIGANTE (v6.203): estiradas hasta cubrir la
                // pantalla, girando DESPACIO — el giro es COMPARTIDO (todas
                // avanzan lo mismo: la rueda entera gira como una sola página)
                _giroPagina += GIRO_PAGINA;
                float ang = fase + _giroPagina + tiempo * 0.10f;
                float radio = RadioPagina * (0.86f + 0.14f * MathF.Sin(tiempo * 0.5f + fase));
                Vector2 punta = jefe.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.16f);
            }
            else if (ModoSombra == MODO_RECOGERSE)
            {
                // LA RECOGIDA (v6.203, la muerte del dios): la sombra se
                // pliega en espiral hacia el centro y se apaga con él
                RelojLatigo++;
                float avance = Math.Clamp(RelojLatigo / T_RECOGIDA, 0f, 1f);
                float suave = avance * avance * (3f - 2f * avance);
                float ang = fase + tiempo * (1.2f + suave * 3.5f);
                float radio = _radioAlRecoger * (1f - suave);
                Vector2 punta = jefe.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.24f);
                if (RelojLatigo >= T_RECOGIDA)
                {
                    Projectile.Kill();
                    return;
                }
            }

            // ══ v6.210 — LA TRAMPA ESPIRAL (la carta) ══
            if (ModoSombra == MODO_PLEGADA)
            {
                // ESCONDIDA EN EL DIOS: ni se ve ni muerde (solo existe para
                // la próxima trampa) — lo único que hace es seguirlo.
                Projectile.Center = jefe.Center;
                Projectile.velocity = Vector2.Zero;
            }
            else if (ModoSombra == MODO_ASOMAR)
            {
                // LA ESPIRAL QUE BAJA: del dios a la presa girando en
                // hélice cada vez más cerrada (el telegrafo honesto: 60 t
                // de verlas venir).
                // v6.241 — el comentario llamaba a esta bajada «la ÚNICA
                // ventana para alejarse»: no lo es. Al cerrar, la orden
                // OrdenarEnredar abraza a la presa DONDE ESTÉ (el abrazo la
                // sigue tick a tick), así que alejarse durante la espiral no
                // libera del drenaje.
                RelojLatigo++;
                float avance = Math.Clamp(RelojLatigo / 60f, 0f, 1f);
                float ang = fase + avance * 7.5f;   // ~1,2 vueltas al bajar
                float radio = 300f * (1f - avance);
                Vector2 nucleo = Vector2.Lerp(jefe.Center, presa.Center, avance);
                Vector2 punta = nucleo + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Projectile.Center = punta;
            }
            else if (ModoSombra == MODO_ENREDAR)
            {
                // LA TRAMPA CERRÓ: la sombra ABRAZA a la presa — el abrazo
                // ESPIRALA alrededor de ella (la carta: «el ataque de
                // tentaculos es en espiral») mientras el dios drena su vida
                // (MorderLaTrampa, en el motor). NO HAY ESCAPE: la punta
                // sigue a la presa.
                // v6.241 — el comentario seguía con «solo MATARLA la suelta»:
                // no se puede matar a golpes (proyectil hostil, no amistoso);
                // la sombra solo se suelta cuando acaba el drenaje (5 s) o
                // cuando el dios se apaga.
                RelojLatigo++;
                float ang = fase + tiempo * 2.6f;
                float radio = 46f + 14f * MathF.Sin(tiempo * 3.1f + fase);
                Projectile.Center = presa.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                // LA RESPIRA DEL DRENAJE: chispas de tinta que suben del abrazo
                if (!Main.dedServ && Main.rand.NextBool(4))
                {
                    var d = Dust.NewDustPerfect(Projectile.Center, DustID.CorruptTorch,
                        new Vector2(0f, -1.6f), 120, new Color(150, 60, 200), 0.8f);
                    d.noGravity = true;
                }
            }
            else if (ModoSombra == MODO_PLEGARSE)
            {
                // LA TRAMPA ACABÓ: la sombra se recoge en el dios (40 t) y
                // vuelve a su bolsillo (PLEGADA — nunca a la vista).
                RelojLatigo++;
                float avance = Math.Clamp(RelojLatigo / T_RECOGIDA, 0f, 1f);
                float suave = avance * avance * (3f - 2f * avance);
                float ang = fase + suave * 5.5f;
                float radio = _radioAlRecoger * (1f - suave);
                Vector2 punta = jefe.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.24f);
                if (RelojLatigo >= T_RECOGIDA)
                {
                    ModoSombra = MODO_PLEGADA;
                    RelojLatigo = 0;
                    Projectile.netUpdate = true;
                }
            }

            // LA ROTACIÓN de la cabeza (hacia la presa siempre)
            Projectile.rotation = (presa.Center - Projectile.Center).ToRotation();

            // v6.210 — EL DAÑO DE LA TRAMPA ES SOLO EL DRENAJE (la carta): en
            // la vida de la trampa (plegada · asomar · enredar · plegarse) la
            // sombra NO hace daño de contacto — la mordida la firma el dios
            // (MorderLaTrampa: el 2 % de la vida máxima por tentáculo). Los
            // modos viejos de la corona (ya en desuso) conservan su mordida.
            Projectile.damage = (ModoSombra == MODO_ORBITAR || ModoSombra == MODO_LATIGAZO
                || ModoSombra == MODO_EXTENDIDA) ? Projectile.originalDamage : 0;
        }

        /// <summary>EL LATIGAZO DE LA CORONA: el dios ordena y TODAS las sombras
        /// se lanzan a la vez (lo llama el motor del jefe).</summary>
        public void LanzarLatigazo()
        {
            if (ModoSombra == MODO_ORBITAR)
            {
                ModoSombra = MODO_LATIGAZO;
                RelojLatigo = 0;
                Projectile.netUpdate = true;
            }
        }

        /// <summary>v6.203 — LA PÁGINA GIGANTE: el dios ordena y la corona se
        /// ESTIRA hasta `radio` y gira despacio (lo llama el motor).</summary>
        public void Extender(float radio)
        {
            if (ModoSombra == MODO_RECOGERSE) return;
            RadioPagina = System.Math.Max(120f, radio);
            NPC jefe = Main.npc[DueñoJefe];
            if (jefe != null && jefe.active)
                _giroPagina = (float)(Main.GlobalTimeWrappedHourly * 0.9f * (jefe.life * 3 < jefe.lifeMax ? 1.35 : 1.0));
            ModoSombra = MODO_EXTENDIDA;
            RelojLatigo = 0;
            Projectile.netUpdate = true;
        }

        /// <summary>v6.203 — la página se recoge: las sombras vuelven a su corona.</summary>
        public void VolverALaCorona()
        {
            if (ModoSombra != MODO_EXTENDIDA) return;
            ModoSombra = MODO_ORBITAR;
            RelojLatigo = 0;
            Projectile.netUpdate = true;
        }

        /// <summary>v6.203 — LA MUERTE DEL DIOS: la sombra se pliega en él y se apaga.</summary>
        public void Recogerse()
        {
            if (ModoSombra == MODO_RECOGERSE) return;
            NPC jefe = Main.npc[DueñoJefe];
            if (jefe != null && jefe.active)
                _radioAlRecoger = System.Math.Max(40f, Vector2.Distance(Projectile.Center, jefe.Center));
            ModoSombra = MODO_RECOGERSE;
            RelojLatigo = 0;
            Projectile.netUpdate = true;
        }

        /// <summary>v6.210 — ¿Está esta sombra ENREDANDO a la presa? (lo
        /// pregunta la mordida del dios: solo muerden las que abrazan).</summary>
        public bool EstaEnredando() => ModoSombra == MODO_ENREDAR;

        // ═══ v6.210 — LAS ÓRDENES DE LA TRAMPA ESPIRAL (la carta): las da
        // el MOTOR del dios a toda su corona de una vez ═══
        /// <summary>LA CORONA ASOMA: las sombras escondidas bajan EN ESPIRAL
        /// hacia la presa (el telegrafo de la trampa — 60 t de aviso).</summary>
        public static void OrdenarAsomar(NPC dios, Player presa)
        {
            if (dios == null || !dios.active) return;
            int tipo = ModContent.ProjectileType<SombraDeLaPaginaJefeProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if (p.ModProjectile is SombraDeLaPaginaJefeProyectil s && s.DueñoJefe == dios.whoAmI
                    && s.ModoSombra == MODO_PLEGADA)
                {
                    s.ModoSombra = MODO_ASOMAR;
                    s.RelojLatigo = 0;
                    p.netUpdate = true;
                }
            }
        }

        /// <summary>LA TRAMPA CIERRA: las sombras que asomaban ABRAZAN a la
        /// presa (inevitable — la carta). El drenaje lo firma el dios.</summary>
        public static void OrdenarEnredar(NPC dios, Player presa)
        {
            if (dios == null || !dios.active) return;
            int tipo = ModContent.ProjectileType<SombraDeLaPaginaJefeProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if (p.ModProjectile is SombraDeLaPaginaJefeProyectil s && s.DueñoJefe == dios.whoAmI
                    && s.ModoSombra == MODO_ASOMAR)
                {
                    s._radioAlRecoger = System.Math.Max(40f,
                        Vector2.Distance(p.Center, dios.Center));
                    s.ModoSombra = MODO_ENREDAR;
                    s.RelojLatigo = 0;
                    p.netUpdate = true;
                }
            }
        }

        /// <summary>LA TRAMPA ACABÓ: toda la corona se PLEGA de vuelta en el
        /// dios (y queda PLEGADA: no se muestra — la carta).</summary>
        public static void OrdenarPlegarse(NPC dios)
        {
            if (dios == null || !dios.active) return;
            int tipo = ModContent.ProjectileType<SombraDeLaPaginaJefeProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if (p.ModProjectile is SombraDeLaPaginaJefeProyectil s && s.DueñoJefe == dios.whoAmI
                    && s.ModoSombra == MODO_ENREDAR)
                {
                    s.ModoSombra = MODO_PLEGARSE;
                    s.RelojLatigo = 0;
                    p.netUpdate = true;
                }
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LA PIEL — LA COPIA DEL ARMA (SombraPaginaEterno.DrawTodo,
        //  palabra por palabra: la página original — MASA LISA, sin
        //  ojos, sin colmillos — solo cambia la RAÍZ: el dios, no el libro)
        // ════════════════════════════════════════════════════════════
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;

            NPC jefe = Main.npc[DueñoJefe];
            if (jefe == null || !jefe.active) return false;

            VFXCore.CerrarLoteSiAbierto();
            try { DrawTodo(); }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPaginaJefe.Dibujo", exRegistro); }
            finally { VFXCore.ReabrirLoteVanilla(); }

            return false;   // TODO lo dibuja esta rutina
        }

        private void DrawTodo()
        {
            // v6.210 — LA CARTA: «quitalas no necesitan mostrarse». LA
            // CORONA PLEGADA (modo 4) ES INVISIBLE: no se dibuja, no muerde
            // — solo existe para el ataque de LA TRAMPA. Los modos viejos de
            // la corona (orbitar/latigazo/extendida) ya no se usan: si una
            // sombra vieja llega con uno de ellos, se pliega primero.
            if (ModoSombra == MODO_PLEGADA) return;
            if (ModoSombra == MODO_ORBITAR || ModoSombra == MODO_LATIGAZO || ModoSombra == MODO_EXTENDIDA)
            {
                ModoSombra = MODO_PLEGARSE;
                RelojLatigo = 0;
                Projectile.netUpdate = true;
            }

            float tiempo = Main.GlobalTimeWrappedHourly;
            int semilla = Semilla + Indice * 23 + 9;

            // LA APAGADA (v6.203): en la recogida la sombra se funde con el dios
            float alfa = 1f;
            if (ModoSombra == MODO_RECOGERSE || ModoSombra == MODO_PLEGARSE)
            {
                alfa = 1f - Math.Clamp(RelojLatigo / T_RECOGIDA, 0f, 1f);
                if (alfa <= 0.01f) return;
            }

            // LA RAÍZ DEL DIOS (el único cambio del arma: el libro flotante
            // del jugador es del ARMA — aquí la página nace del CENTRO del dios)
            Vector2 raiz = Main.npc[DueñoJefe].Center;

            // === LA COLUMNA VIVA (el hilillo del festín — como la del arma,
            //     delgada: esta página es un hilo de hambre) con la HOLGURA
            //     del jefe (0.25 — la espina más larga de la casa ondea) ===
            Vector2[] col = LibreriaDeSombras.ColumnaViva(raiz, Projectile.Center, tiempo, semilla, 16, 0.22f,
                gancho: 0.5f, holgura: 0.25f);

            // === LA MASA LISA Y NEGRA (la original v6.152 del arma: SIN ojos,
            //     SIN colmillos, SIN líneas rojas — tinta negra que fluye):
            //     la corona ESTIRADA pide un trazo algo más grueso para
            //     leerse a 330–600 px ===
            float grueso = 1f + 0.30f * Math.Clamp((Projectile.Center - raiz).Length() / 600f, 0f, 1f);
            LibreriaDeSombras.Masa(col, 6f * grueso, 10f * grueso, 1f * alfa, semilla, tiempo, grosorCentro: 30f * grueso, lisa: true);

            // === LA BRUMA NEGRA (el halo de la página — el hilo se LEE, el vaho acompaña) ===
            LibreriaDeSombras.BrumaColumna(col, 26f, 0.35f * alfa, tiempo, semilla, 9);
            LibreriaDeSombras.BrumaColumna(col, 17f, 0.26f * alfa, tiempo, semilla + 71, 6);

            // === LA PUNTA: la cabeza de bruma hacia la presa ===
            Vector2 punta = col[col.Length - 1];
            Vector2 rumbo = (col[col.Length - 1] - col[Math.Max(col.Length - 4, 0)])
                .SafeNormalize(Projectile.rotation.ToRotationVector2());
            float vigor = 0.85f + 0.15f * MathF.Sin(tiempo * 8f);
            LibreriaDeSombras.CabezaDeBruma(punta, rumbo, vigor, alfa, tiempo, semilla + 13);
            LibreriaDeSombras.Bruma(punta, 32f, 0.5f * alfa, tiempo, semilla + 31,
                new Vector2(MathF.Sin(tiempo * 0.9f) * 10f, -14f));

            // === v6.210 — EL ABRAZO QUE DRENA: en la trampa la punta
            //     ESCONDE un corazón violáceo (la vida que sube por el hilo
            //     hacia el dios).
            //     v6.241 — el rótulo decía «LA SEÑAL de que hay que MATARLA»:
            //     la sombra no se puede matar a golpes; el corazón solo
            //     señala qué sombra está drenando ===
            if (ModoSombra == MODO_ENREDAR && !Main.dedServ)
            {
                VFXCore.Begin();
                try
                {
                    float late = 0.6f + 0.4f * MathF.Sin(tiempo * 9f + Indice);
                    VFXCore.Quad(punta, new Color(178, 80, 230) * (0.55f * late * alfa),
                        new Vector2(30f, 30f) * (0.8f + 0.25f * late));
                    VFXCore.FlushAdditive();
                }
                catch { VFXCore.CerrarLoteSiAbierto(); }
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LA RED — el estado de la sombra viaja entero
        // ════════════════════════════════════════════════════════════
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(Indice);
            writer.Write(Total);
            writer.Write(DueñoJefe);
            writer.Write(Semilla);
            writer.Write(ModoSombra);
            writer.Write(RelojLatigo);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            Indice = reader.ReadInt32();
            Total = reader.ReadInt32();
            DueñoJefe = reader.ReadInt32();
            Semilla = reader.ReadInt32();
            ModoSombra = reader.ReadByte();
            RelojLatigo = reader.ReadInt32();
        }
    }
}
