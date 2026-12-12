using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;

namespace AethonMod.Content.VFX
{
    /// <summary>
    /// ConductaDeArma — v6.222 — LA BASE DE LAS CONDUCTAS DE LAS ARMAS DE HAZ
    /// DE LA LIBRERÍA.
    ///
    /// Una conducta es lo que el haz HACE; el perfil es cómo LUCE. Todas las
    /// armas de haz creadas con la librería combinada cuelgan de aquí, que
    /// les aporta lo que comparten:
    ///
    ///   · EL PROGRAMA DE RÁFAGAS (<see cref="ProgramarRafagas"/>): disparar
    ///     «n» ticks y descansar «m», tantas veces como diga el arma. El
    ///     programa es una función del reloj del haz, así que la máquina del
    ///     dueño (que simula) y las demás (que solo dibujan) llegan al mismo
    ///     resultado sin mandar nada por la red.
    ///   · LA MANO Y EL CURSOR: la boca en la mano del dueño, el rumbo hacia
    ///     el ratón (solo en la máquina del dueño) y la postura del arma.
    ///   · LOS PUNTOS DEL HAZ: cualquier punto del conducto, su ancho ahí y
    ///     dónde termina (el muro, si el perfil se detiene en los bloques).
    ///   · EL POLVO Y LOS ADORNOS: chispas de la librería y un bloque de
    ///     dibujo aditivo que respeta el contrato de lotes de la casa.
    /// </summary>
    public abstract class ConductaDeArma : ConductaDeHaz
    {
        private readonly Efectos.Trazo _trazo = new Efectos.Trazo();
        private bool _acabo;

        /// <summary>Si el haz está disparando en este tick.</summary>
        protected bool Disparando => Tiempo >= Carga && Tiempo < Carga + Laser;

        /// <summary>El avance del disparo actual (0 al encender, 1 al apagarse).</summary>
        protected float FaseDeDisparo
            => Laser > 0f ? MathHelper.Clamp((Tiempo - Carga) / Laser, 0f, 1f) : 0f;

        /// <summary>Si esta máquina es la del dueño del haz (la única que lee
        /// SU cursor y la que simula el haz, junto con el servidor).</summary>
        protected bool MandaElCursor => Main.netMode != NetmodeID.Server && Main.myPlayer == Proyectil.owner;

        /// <summary>El polvo que suelta el haz (el id de un polvo de la
        /// librería; 0 = ninguno). Lo fijan las armas.</summary>
        protected virtual int PolvoDelArma => 0;

        public override bool SigueVivo => !_acabo;

        public override void AlNacer()
        {
            int polvo = PolvoDelArma;
            if (polvo > 0) Perfil.Polvo = polvo;
        }

        public override void CadaTick() => AlCadaTick();

        /// <summary>Lo que el haz hace cada tick, en la máquina del dueño y en
        /// el servidor.</summary>
        protected virtual void AlCadaTick() { }

        /// <summary>
        /// EL PROGRAMA DE RÁFAGAS: dispara <paramref name="rafaga"/> ticks,
        /// descansa <paramref name="respiro"/> y repite hasta completar
        /// <paramref name="cantidad"/> ráfagas. Depende únicamente del reloj
        /// del haz: la llaman la simulación y el dibujo de las demás máquinas.
        /// </summary>
        protected void ProgramarRafagas(float rafaga, float respiro, int cantidad)
        {
            float periodo = rafaga + respiro;
            int ronda = (int)(Tiempo / periodo);
            if (ronda >= cantidad)
            {
                _acabo = true;
                Laser = 0f;
                return;
            }
            Carga = ronda * periodo;
            Laser = rafaga;
        }

        /// <summary>El rumbo hacia el cursor, girando una fracción por tick
        /// (solo en la máquina del dueño).</summary>
        protected void MirarAlCursor(float giro)
        {
            if (!MandaElCursor) return;
            Vector2 alCursor = Main.MouseWorld - Boca;
            if (alCursor.LengthSquared() < 100f) return;
            float objetivo = alCursor.ToRotation();
            Rumbo = Rumbo.AngleLerp(objetivo, giro);
        }

        /// <summary>El dueño mira hacia el haz y sostiene el arma en el pecho.</summary>
        protected void Sostener(Player dueno)
        {
            Vector2 dir = Rumbo.ToRotationVector2();
            dueno.direction = dir.X >= 0f ? 1 : -1;
            dueno.itemLocation = dueno.MountedCenter;
        }

        /// <summary>La boca del haz en la mano del dueño (la medida de la
        /// Ira: 13 px hacia el lado en que mira y 20 por encima del centro).</summary>
        protected void NacerEnLaMano(Player dueno)
            => Boca = dueno.MountedCenter + new Vector2(13f * dueno.direction, -20f);

        /// <summary>El dueño, si está vivo (o null).</summary>
        protected Player DueñoVivo
        {
            get
            {
                Player dueno = Dueño;
                return dueno != null && dueno.active && !dueno.dead ? dueno : null;
            }
        }

        /// <summary>Un punto del conducto en la fracción «u» (0 = la boca,
        /// 1 = la punta), en coordenadas de mundo.</summary>
        protected Vector2 PuntoDelHaz(float u)
        {
            ActualizarTrazo();
            return Efectos.Conducto.PuntoEn(_trazo, u);
        }

        /// <summary>El ancho del conducto (semiancho, en px) en la fracción «u».</summary>
        protected float AnchoDelHaz(float u)
        {
            ActualizarTrazo();
            return Efectos.Conducto.AnchoDe(Perfil, u, Tiempo, TamañoReal, Carga + Laser);
        }

        /// <summary>Dónde muere el haz si viaja «largo» px en su rumbo actual:
        /// el primer bloque sólido, o el final del recorrido.</summary>
        protected Vector2 PuntaHastaElMuro(float largo)
        {
            Vector2 paso = new Vector2(largo / 60f, 0f).RotatedBy(Rumbo);
            for (int i = 1; i <= 60; i++)
            {
                if (Collision.SolidCollision(Boca + paso * i, 2, 2)) return Boca + paso * (i - 1);
            }
            return Boca + paso * 60f;
        }

        private void ActualizarTrazo()
        {
            Efectos.Trazo t = _trazo;
            t.Perfil = Perfil;
            t.Boca = Boca;
            t.Rumbo = Rumbo;
            t.Tiempo = Tiempo;
            t.Reloj = Tiempo;
            t.TamañoReal = TamañoReal;
            t.Carga = Carga;
            t.Laser = Laser;
            t.Camino = Camino;
        }

        /// <summary>El enemigo vivo más cercano a «desde» dentro de «radio» px
        /// (o null si no hay ninguno).</summary>
        protected NPC PresaCerca(Vector2 desde, float radio)
        {
            NPC mejor = null;
            float mejorDistancia = radio;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                float distancia = Vector2.Distance(n.Center, desde);
                if (distancia < mejorDistancia)
                {
                    mejorDistancia = distancia;
                    mejor = n;
                }
            }
            return mejor;
        }

        /// <summary>El índice del enemigo vivo más cercano a «desde» dentro de
        /// «radio» px (−1 si no hay ninguno).</summary>
        protected int IndiceDePresa(Vector2 desde, float radio)
        {
            NPC presa = PresaCerca(desde, radio);
            return presa != null ? presa.whoAmI : -1;
        }

        /// <summary>Suelta chispas rúnicas de la librería (nunca en el servidor).</summary>
        protected void Chispas(Vector2 donde, int cantidad, Color color, float fuerza = 2.2f)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
            {
                Vector2 velocidad = Main.rand.NextVector2CircularEdge(fuerza, fuerza) * Main.rand.NextFloat(0.4f, 1f);
                PolvoDeLaLibreria.Soltar<PolvoChispaRunica>(donde + Main.rand.NextVector2Circular(6f, 6f),
                    velocidad, color, Main.rand.NextFloat(0.5f, 1f));
            }
        }

        /// <summary>Suelta anillos de onda de la librería (nunca en el servidor).</summary>
        protected void Ondas(Vector2 donde, int cantidad, Color color, float escala = 1f)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
                PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(donde, Vector2.Zero, color, escala * Main.rand.NextFloat(0.6f, 1.1f));
        }

        /// <summary>
        /// Pinta adornos en el lote ADITIVO de la casa y deja el de vanilla
        /// abierto otra vez (el contrato de todo dibujo del mod).
        /// </summary>
        protected void PintarEnAditivo(Action pintar)
        {
            if (Main.dedServ) return;
            VFXCore.CerrarLoteSiAbierto();
            VFXCore.Begin();
            try { pintar(); }
            catch (Exception ex)
            {
                global::AethonMod.Content.Systems.RegistroSistema.Fallo(GetType().Name, ex);
                VFXCore.CerrarLoteSiAbierto();
            }
            VFXCore.FlushAdditive();
            VFXCore.ReabrirLoteVanilla();
        }

        /// <summary>El séptimo color del arcoíris que le toca a una gema.</summary>
        protected static Color ColorDelArcoiris(int i) => Main.hslToRgb(i / 7f, 1f, 0.6f);

        /// <summary>El id de un polvo de la librería.</summary>
        protected static int PolvoDe<T>() where T : ModDust => ModContent.DustType<T>();
    }

    // ════════════════════════════════════════════════════════════════════════
    //  LAS TRES VERSIONES DE LA IRA DE UN SER EXTERIOR (v6.222)
    //  La letra: «con los nuevos efectos crea 3 nuevas versiones de Ira de un
    //  Ser Exterior con los nuevos efectos». Es LA MISMA conducta del arma de
    //  referencia (ConductaIraDelArma) vestida con cada perfil nuevo.
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// LA IRA DEL ALBA: oro y blanco, con soles que corren por el conducto,
    /// anillos de onda y brasas de luz cálida. Carga más rápido que la Ira
    /// (90 ticks) y golpea más menudo.
    /// </summary>
    public class ConductaIraDelAlba : ConductaIraDelArma
    {
        public ConductaIraDelAlba()
        {
            Perfil = PerfilDeHaz.Alba();
            Perfil.Nombre = "Ira de un Ser Exterior: Alba";
            Carga = 90f;
            CadaCuantoGolpea = 5;
        }

        public override void AlNacer() => Perfil.Polvo = ModContent.DustType<PolvoBrasaDeHaz>();
    }

    /// <summary>
    /// LA IRA DEL ECLIPSE: morado oscuro y rojo, con cinco relámpagos que
    /// trepan por el conducto y humo de tinta. La más lenta y la que más
    /// duele de las cuatro.
    /// </summary>
    public class ConductaIraDelEclipse : ConductaIraDelArma
    {
        public ConductaIraDelEclipse()
        {
            Perfil = PerfilDeHaz.Eclipse();
            Perfil.Nombre = "Ira de un Ser Exterior: Eclipse";
            Perfil.Relampagos = 5;
            Perfil.CadaCuantoPolvo = 2;
            Carga = 140f;
            Laser = 720f;
            CadaCuantoGolpea = 9;
        }

        public override void AlNacer() => Perfil.Polvo = ModContent.DustType<PolvoHumoDeTinta>();

        public override void AlGolpear(NPC objetivo)
        {
            // EL HUMO QUE DEJA: cada golpe suelta una bocanada de tinta.
            if (Main.dedServ) return;
            PolvoDeLaLibreria.Soltar<PolvoHumoDeTinta>(objetivo.Center + Main.rand.NextVector2Circular(12f, 12f),
                new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -0.6f), new Color(70, 30, 120), Main.rand.NextFloat(0.7f, 1.2f));
        }
    }

    /// <summary>
    /// LA IRA DE LA MAREA: azul y turquesa, con anillos de onda que viajan
    /// por el conducto y aros que se abren con cada golpe. Más ancha que las
    /// otras tres.
    /// </summary>
    public class ConductaIraDelMarea : ConductaIraDelArma
    {
        public ConductaIraDelMarea()
        {
            Perfil = PerfilDeHaz.Marea();
            Perfil.Nombre = "Ira de un Ser Exterior: Marea";
            Perfil.Ancho = 1.2f;
            Perfil.CadaCuantoPolvo = 2;
            CadaCuantoGolpea = 5;
        }

        public override void AlNacer() => Perfil.Polvo = ModContent.DustType<PolvoAnilloDeOnda>();

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < 2; i++)
                PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(objetivo.Center, Vector2.Zero,
                    new Color(96, 232, 236), Main.rand.NextFloat(0.7f, 1.3f));
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    //  LAS DOCE ARMAS DE HAZ (cada una con una conducta distinta)
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// AGUJA DEL COMETA — nueve agujas de oro, una cada 21 ticks. Cada aguja
    /// nace ya disparando, dura 12 ticks, se clava en el rumbo que tenía al
    /// encender y empuja al dueño hacia atrás. Entre aguja y aguja el haz
    /// vuelve a apuntar al cursor.
    /// </summary>
    public class ConductaAgujaDelCometa : ConductaDeArma
    {
        public const int Rafaga = 12, Respiro = 9, Cantidad = 9;

        private float _clavada;
        private bool _clavadaFijada;

        public ConductaAgujaDelCometa()
        {
            Perfil = PerfilDeHaz.Alba();
            Perfil.Nombre = "Aguja del Cometa";
            Perfil.Ancho = 0.014f;
            Perfil.Largo = 1500f;
            Perfil.Aguja = 0.35f;
            Perfil.Apertura = 8f;
            Perfil.SolesDeCarga = false;
            Perfil.Corona = false;
            Perfil.Anillos = false;
            Perfil.SolesConducto = false;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 0f;
            Perfil.SacudidaDeEncendido = 0f;
            Perfil.SonidoDeCarga = null;
            Perfil.SonidoDelLazo = null;
            Perfil.SonidoDeEncendido = null;
            Perfil.CadaCuantoPolvo = 1;
            CadaCuantoGolpea = 4;
            Laser = Rafaga;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoFragmentoDeEstela>();

        protected override void AlCadaTick()
        {
            ProgramarRafagas(Rafaga, Respiro, Cantidad);
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            // MIENTRAS DISPARA la aguja sigue clavada; en el tick en que
            // nace cada ráfaga (Tiempo == Carga) y en los descansos, el haz
            // vuelve a apuntar. La primera aguja nacía mirando al rumbo
            // «cero» (todavía no había clavada: disparaba en horizontal).
            if (Disparando && _clavadaFijada && Tiempo > Carga) Rumbo = _clavada;
            else MirarAlCursor(0.6f);
            Sostener(dueno);
        }

        public override void AlDibujarse() => ProgramarRafagas(Rafaga, Respiro, Cantidad);

        public override void AlEncender()
        {
            _clavada = Rumbo;
            _clavadaFijada = true;
            Player dueno = DueñoVivo;
            if (dueno != null) dueno.velocity += _clavada.ToRotationVector2() * -7f;
            if (Main.dedServ) return;
            Sonar(SoundID.Item122.WithPitchOffset(0.6f).WithVolumeScale(0.7f));
            Pantalla.Sacudir(2.5f, 0.15f, "AgujaDelCometa");
            LibreriaDeOndas.Kick(2f, 6);
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            LibreriaDeImpactos.Golpe(objetivo.Center, 0.3f, new Color(255, 236, 170), suave: true, destello: false);
            for (int i = 0; i < 3; i++)
                PolvoDeLaLibreria.Soltar<PolvoFragmentoDeEstela>(objetivo.Center,
                    Main.rand.NextVector2CircularEdge(4f, 4f), new Color(255, 226, 150), Main.rand.NextFloat(0.6f, 1.1f));
        }
    }

    /// <summary>
    /// PRISMA DE LOS SIETE ÁNGULOS — un prisma que gira alrededor del dueño
    /// (una vuelta cada 140 ticks) disparando hacia afuera: el haz barre
    /// todo lo que rodea al jugador. La luz recorre los siete colores.
    /// </summary>
    public class ConductaPrismaDeLosSieteAngulos : ConductaDeArma
    {
        private float _angulo;

        public ConductaPrismaDeLosSieteAngulos()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.Nombre = "Prisma de los Siete Ángulos";
            Perfil.Paleta = new[]
            {
                new Color(255, 70, 70), new Color(255, 140, 50), new Color(255, 230, 90),
                new Color(90, 240, 120), new Color(80, 220, 255), new Color(70, 110, 255),
                new Color(190, 80, 255),
            };
            Perfil.Ciclo = 70f;
            Perfil.Ancho = 0.045f;
            Perfil.Largo = 820f;
            Perfil.Aguja = 0.5f;
            Perfil.Apertura = 30f;
            Perfil.RadioDeCarga = 120f;
            Perfil.Ondas = 0.4f;
            Perfil.SacudidaSostenida = 1.2f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.CadaCuantoPolvo = 2;
            Carga = 36f;
            Laser = 300f;
            SincroniaCada = 3;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoChispaRunica>();

        public override void AlNacer() => _angulo = Rumbo;

        protected override void AlCadaTick()
        {
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            if (Tiempo < Carga) MirarAlCursor(0.3f);
            else
            {
                _angulo += 0.045f;
                Rumbo = _angulo;
            }
            Boca = dueno.MountedCenter + _angulo.ToRotationVector2() * 74f;
            Sostener(dueno);
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            int nota = (int)(Tiempo / 12f) % 7;
            Chispas(objetivo.Center, 3, ColorDelArcoiris(nota), 2.6f);
            LibreriaDeImpactos.Golpe(objetivo.Center, 0.3f, ColorDelArcoiris(nota), suave: true, destello: false);
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            float giro = trazo.Reloj * 0.02f;
            float tamaño = MathF.Max(0.2f, trazo.TamañoReal);
            PintarEnAditivo(() =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float a = giro + i * MathHelper.TwoPi / 7f;
                    Vector2 gema = trazo.Boca + a.ToRotationVector2() * (18f * tamaño);
                    VFXCore.Quad(gema, ColorDelArcoiris(i), new Vector2(7f, 7f) * tamaño, a);
                }
                VFXCore.Quad(trazo.Boca, Color.White, 16f * tamaño);
            });
        }
    }

    /// <summary>
    /// SERPIENTE DE TINTA — el conducto no va recto: ondula como una
    /// serpiente de 816 px que se enrosca y busca despacio al enemigo más
    /// cercano. Suelta humo de tinta y una cabeza de luz corona la punta.
    /// </summary>
    public class ConductaSerpienteDeTinta : ConductaDeArma
    {
        private const int Tramos = 34;
        private const float Paso = 24f;

        private float _onda;

        public ConductaSerpienteDeTinta()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.Nombre = "Serpiente de Tinta";
            Perfil.Paleta = new[]
            {
                new Color(70, 40, 150), new Color(28, 16, 70), new Color(140, 96, 230), new Color(10, 6, 30),
            };
            Perfil.Ciclo = 90f;
            Perfil.Ancho = 0.03f;
            Perfil.Largo = Tramos * Paso;
            Perfil.Aguja = 0.3f;
            Perfil.Apertura = 20f;
            Perfil.RadioDeCarga = 110f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 0.8f;
            Perfil.CadaCuantoPolvo = 2;
            Carga = 0f;
            Laser = 420f;
            CadaCuantoGolpea = 5;
            Camino = new Vector2[Tramos + 1];
        }

        protected override int PolvoDelArma => PolvoDe<PolvoHumoDeTinta>();

        protected override void AlCadaTick()
        {
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            _onda += 0.22f;
            NPC presa = PresaCerca(Boca, 700f);
            if (presa != null) Rumbo = Rumbo.AngleLerp(Boca.AngleTo(presa.Center), 0.035f);
            else MirarAlCursor(0.06f);
            TenderElCamino(_onda);
            Sostener(dueno);
        }

        /// <summary>En las demás máquinas no hay simulación: la serpiente se
        /// ondula con el reloj del haz alrededor del rumbo que llegó por red.</summary>
        public override void AlDibujarse() => TenderElCamino(Tiempo * 0.22f);

        private void TenderElCamino(float onda)
        {
            Vector2 eje = Rumbo.ToRotationVector2();
            Vector2 lado = eje.RotatedBy(MathHelper.PiOver2);
            Camino[0] = Boca;
            for (int i = 1; i <= Tramos; i++)
                Camino[i] = Boca + eje * (i * Paso)
                    + lado * (MathF.Sin(onda - i * 0.62f) * 40f * MathF.Min(1f, i / 6f));
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            LibreriaDeImpactos.Golpe(objetivo.Center, 0.25f, new Color(140, 96, 230), suave: true, destello: false);
            for (int i = 0; i < 2; i++)
                PolvoDeLaLibreria.Soltar<PolvoHumoDeTinta>(objetivo.Center + Main.rand.NextVector2Circular(14f, 14f),
                    new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -0.4f), new Color(60, 30, 120), Main.rand.NextFloat(0.6f, 1.1f));
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            if (Camino == null || Camino.Length < 2) return;
            Vector2 cabeza = Camino[Camino.Length - 1];
            float arde = MathF.Max(0.2f, trazo.TamañoReal);
            PintarEnAditivo(() =>
            {
                Efectos.Soles.SolRunico4Puntas(cabeza, 11f * arde, arde, 0f, 1f, new Color(190, 150, 255));
                VFXCore.Quad(cabeza, new Color(140, 96, 230), 30f * arde);
            });
        }
    }

    /// <summary>
    /// LÁTIGO DE COMETA — cuatro latigazos anchos (20 ticks cada uno) que
    /// barren 143° de un lado al otro, alternando el sentido, con 26 ticks
    /// de reposo entre uno y el siguiente. Cada latigazo sube el tono del
    /// chasquido y arrastra al dueño hacia delante.
    /// </summary>
    public class ConductaLatigoDeCometa : ConductaDeArma
    {
        public const int Latigazo = 20, Respiro = 26, Cantidad = 4;

        private float _centro;

        public ConductaLatigoDeCometa()
        {
            Perfil = PerfilDeHaz.Alba();
            Perfil.Nombre = "Látigo de Cometa";
            Perfil.Ancho = 0.2f;
            Perfil.Largo = 560f;
            Perfil.Aguja = 0.45f;
            Perfil.Apertura = 8f;
            Perfil.Ondas = 1.2f;
            Perfil.SolesDeCarga = false;
            Perfil.RadioDeCarga = 70f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 0f;
            Perfil.SonidoDeCarga = null;
            Perfil.SonidoDelLazo = null;
            Perfil.SonidoDeEncendido = null;
            Perfil.CadaCuantoPolvo = 2;
            CadaCuantoGolpea = 10;
            Carga = 0f;
            Laser = Latigazo;
            SincroniaCada = 2;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoBrasaDeHaz>();

        private int LatigazoActual => (int)(Tiempo / (Latigazo + Respiro));

        protected override void AlCadaTick()
        {
            ProgramarRafagas(Latigazo, Respiro, Cantidad);
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            if (Disparando)
            {
                // EL BARRIDO: sale rápido y se frena al final (como un fuetazo).
                float t = FaseDeDisparo;
                float avance = 1f - (1f - t) * (1f - t) * (1f - t);
                float sentido = LatigazoActual % 2 == 0 ? 1f : -1f;
                Rumbo = _centro + MathHelper.Lerp(-1.25f, 1.25f, avance) * sentido;
            }
            else MirarAlCursor(0.5f);
            Sostener(dueno);
        }

        public override void AlDibujarse()
        {
            ProgramarRafagas(Latigazo, Respiro, Cantidad);
        }

        public override void AlEncender()
        {
            _centro = Rumbo;
            Player dueno = DueñoVivo;
            if (dueno != null) dueno.velocity += Rumbo.ToRotationVector2() * 5f;
            if (Main.dedServ) return;
            Sonar(SoundID.Item122.WithPitchOffset(0.2f + LatigazoActual * 0.12f).WithVolumeScale(0.8f));
            LibreriaDeOndas.Kick(3f + LatigazoActual, 8);
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < 2; i++)
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(objetivo.Center + Main.rand.NextVector2Circular(10f, 10f),
                    Main.rand.NextVector2CircularEdge(3f, 3f), new Color(255, 196, 84), Main.rand.NextFloat(0.7f, 1.2f));
        }
    }

    /// <summary>
    /// OJOS DEL ESPEJO — dos ojos flotan a los lados del dueño y disparan
    /// cada uno un haz hacia el cursor: los dos conductos se cruzan sobre el
    /// enemigo. Los ojos parpadean y siguen el ratón con suavidad.
    /// </summary>
    public abstract class ConductaOjosDelEspejo : ConductaDeArma
    {
        /// <summary>−1: el ojo izquierdo; 1: el derecho.</summary>
        protected abstract int Lado { get; }

        protected ConductaOjosDelEspejo()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.Nombre = "Ojos del Espejo";
            Perfil.Ancho = 0.04f;
            Perfil.Largo = 900f;
            Perfil.Aguja = 0.6f;
            Perfil.Apertura = 24f;
            Perfil.RadioDeCarga = 90f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 1f;
            Perfil.CadaCuantoPolvo = 2;
            Carga = 40f;
            Laser = 300f;
            CadaCuantoGolpea = 5;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoChispaRunica>();

        protected override void AlCadaTick()
        {
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            float flota = MathF.Sin(Tiempo * 0.05f + Lado) * 10f;
            Boca = dueno.MountedCenter + new Vector2(Lado * 86f, -104f + flota);
            MirarAlCursor(0.25f);
            Sostener(dueno);
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            Chispas(objetivo.Center, 2, new Color(150, 62, 235), 2f);
            LibreriaDeOndas.Flash(new Color(150, 62, 235), 0.04f, 3, objetivo.Center);
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            float tamaño = MathF.Max(0.2f, trazo.TamañoReal);
            float abre = 0.55f + 0.45f * MathF.Abs(MathF.Sin(trazo.Reloj * 0.011f + Lado));
            PintarEnAditivo(() =>
            {
                VFXCore.Quad(trazo.Boca, new Color(120, 70, 200), new Vector2(34f, 18f * abre) * tamaño);
                Vector2 iris = trazo.Boca + trazo.Rumbo.ToRotationVector2() * (4f * tamaño);
                VFXCore.Quad(iris, new Color(150, 62, 235), 12f * tamaño);
                VFXCore.Quad(iris, Color.White, 5f * tamaño);
            });
        }
    }

    /// <summary>El ojo izquierdo del espejo.</summary>
    public class ConductaOjoIzquierdoDelEspejo : ConductaOjosDelEspejo
    {
        protected override int Lado => -1;
    }

    /// <summary>El ojo derecho del espejo.</summary>
    public class ConductaOjoDerechoDelEspejo : ConductaOjosDelEspejo
    {
        protected override int Lado => 1;
    }

    /// <summary>
    /// COLUMNA DEL CIELO — tres columnas verticales (14 ticks cada una) que
    /// caen desde lo alto sobre el cursor y mueren en el primer bloque sólido:
    /// no hieren a nadie tras un techo. Cada columna trae su rayo, su trueno
    /// y su aro de onda contra el suelo. Entre columna y columna se vuelve a
    /// apuntar.
    /// </summary>
    public class ConductaColumnaDelCielo : ConductaDeArma
    {
        public const int Rayo = 14, Respiro = 30, Cantidad = 3;
        public const float Altura = 900f;

        private Vector2 _columna;

        public ConductaColumnaDelCielo()
        {
            Perfil = PerfilDeHaz.Marea();
            Perfil.Nombre = "Columna del Cielo";
            Perfil.Ancho = 0.07f;
            Perfil.Largo = 1100f;
            Perfil.Aguja = 0.7f;
            Perfil.Apertura = 10f;
            Perfil.Relampagos = 2;
            Perfil.SeDetieneEnTiles = true;
            Perfil.SolesDeCarga = false;
            Perfil.Corona = false;
            Perfil.Anillos = false;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 2f;
            Perfil.SonidoDeCarga = null;
            Perfil.SonidoDelLazo = null;
            Perfil.SonidoDeEncendido = null;
            Perfil.CadaCuantoPolvo = 2;
            CadaCuantoGolpea = 4;
            Carga = 0f;
            Laser = Rayo;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoAnilloDeOnda>();

        public override void AlNacer() => _columna = Boca;

        protected override void AlCadaTick()
        {
            ProgramarRafagas(Rayo, Respiro, Cantidad);
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            if (!Disparando)
            {
                if (MandaElCursor) _columna = new Vector2(Main.MouseWorld.X, Main.MouseWorld.Y - Altura);
                // LAS DEMÁS MÁQUINAS no tienen el cursor del dueño: siguen la
                // columna que les llega por la red (la posición del proyectil).
                else _columna = Proyectil.Center;
            }
            Boca = _columna;
            Rumbo = MathHelper.PiOver2;
            Sostener(dueno);
        }

        public override void AlDibujarse() => ProgramarRafagas(Rayo, Respiro, Cantidad);

        public override void AlEncender()
        {
            if (Main.dedServ) return;
            Vector2 suelo = PuntaHastaElMuro(Perfil.Largo);
            LibreriaDeImpactos.Golpe(suelo, 0.7f, new Color(96, 232, 236));
            Sonar(SoundID.Thunder.WithPitchOffset(Main.rand.NextFloat(-0.2f, 0.2f)).WithVolumeScale(0.7f));
            LibreriaDeOndas.Kick(3f, 8);
            SistemaDeRayos.Lanzar(ParametrosDeRayo.Arco(Boca, suelo), (uint)Main.rand.Next(1, int.MaxValue),
                suelo, Boca - suelo, new Color(120, 230, 235), new Color(245, 255, 255),
                14f, 14, AnimacionDeRayo.Arco, true, Proyectil.owner);
            Ondas(suelo, 3, new Color(96, 232, 236), 1.4f);
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            Chispas(objetivo.Center, 2, new Color(96, 232, 236), 2.4f);
        }
    }
}
