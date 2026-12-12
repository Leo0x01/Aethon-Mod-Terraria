using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;

namespace AethonMod.Content.VFX
{
    // ════════════════════════════════════════════════════════════════════════
    //  LAS ARMAS DE HAZ DE LA LIBRERÍA, SEGUNDA MITAD (v6.222)
    //  La base común (ConductaDeArma) y las primeras armas viven en
    //  ConductasDeLasArmas.cs.
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// VEREDICTO DEL ALBA — una lente de siete gemas aparece sobre el cursor
    /// y baja escaneando el terreno mientras dispara un haz corto hacia
    /// abajo que muere en el primer bloque sólido. Tres sentencias por uso.
    /// Cada cuarto golpe congela el mundo un instante.
    /// </summary>
    public class ConductaVeredictoDelAlba : ConductaDeArma
    {
        public const int Sentencia = 90, Respiro = 40, Cantidad = 3;

        private Vector2 _lente;
        private int _golpes;

        public ConductaVeredictoDelAlba()
        {
            Perfil = PerfilDeHaz.Alba();
            Perfil.Nombre = "Veredicto del Alba";
            Perfil.Ancho = 0.07f;
            Perfil.Largo = 300f;
            Perfil.Aguja = 0.85f;
            Perfil.Apertura = 18f;
            Perfil.SeDetieneEnTiles = true;
            Perfil.RadioDeCarga = 70f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SonidoDeEncendido = null;
            Perfil.SacudidaSostenida = 1f;
            Perfil.CadaCuantoPolvo = 2;
            CadaCuantoGolpea = 8;
            Carga = 24f;
            Laser = Sentencia;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoChispaRunica>();

        public override void AlNacer() => _lente = Boca;

        protected override void AlCadaTick()
        {
            ProgramarRafagas(Sentencia, Respiro, Cantidad);
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            if (Disparando)
            {
                // EL ESCANEO: la lente baja mientras quede aire debajo.
                if (Vector2.Distance(Boca, PuntaHastaElMuro(Perfil.Largo)) > 40f) _lente.Y += 0.9f;
            }
            else if (MandaElCursor) _lente = Main.MouseWorld;
            // LAS DEMÁS MÁQUINAS no tienen el cursor del dueño: siguen la lente
            // que les llega por la red (la posición del proyectil). Se descuenta
            // el avance de UN tick del motor: el proyectil camina 1 px por tick
            // en la dirección del rumbo y esa pasada hacía bajar la lente
            // 40 px en cada descanso.
            else _lente = Proyectil.Center - Proyectil.velocity;
            Boca = _lente;
            Rumbo = MathHelper.PiOver2;
            Sostener(dueno);
        }

        public override void AlDibujarse() => ProgramarRafagas(Sentencia, Respiro, Cantidad);

        public override void AlEncender()
        {
            if (Main.dedServ) return;
            Sonar(SoundID.Item122.WithPitchOffset(0.3f).WithVolumeScale(0.7f));
        }

        public override void AlGolpear(NPC objetivo)
        {
            _golpes++;
            if (Main.dedServ) return;
            Chispas(objetivo.Center, 2, new Color(255, 208, 96), 2.2f);
            // LA SENTENCIA: cada cuarto golpe detiene el mundo dos ticks.
            if (_golpes % 4 == 0) LibreriaDeTiempos.Congelar(2);
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            float giro = trazo.Reloj * 0.03f;
            float tamaño = MathF.Max(0.2f, trazo.TamañoReal);
            PintarEnAditivo(() =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float a = giro + i * MathHelper.TwoPi / 7f;
                    Vector2 gema = trazo.Boca + a.ToRotationVector2() * (26f * tamaño);
                    VFXCore.Quad(gema, ColorDelArcoiris(i), new Vector2(6f, 6f) * tamaño, a);
                }
                VFXCore.Quad(trazo.Boca, new Color(255, 246, 214), 20f * tamaño);
            });
        }
    }

    /// <summary>
    /// HILO QUE COSE — el conducto no va recto: cose hasta cinco enemigos,
    /// pasando por el centro de cada uno. Los nudos corren hacia su presa y
    /// el hilo se vuelve a tender cada 18 ticks. Dos pasadas por uso.
    /// </summary>
    public class ConductaHiloQueCose : ConductaDeArma
    {
        public const int Nudos = 5, PuntosPorNudo = 16, Pasada = 200, Respiro = 24, Cantidad = 2;

        private readonly Vector2[] _nudo = new Vector2[Nudos + 1];
        private readonly int[] _presa = new int[Nudos];
        private float _proximaBusqueda;

        public ConductaHiloQueCose()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.Nombre = "Hilo que Cose";
            Perfil.Paleta = new[]
            {
                new Color(255, 70, 80), new Color(200, 30, 50), new Color(255, 208, 120), new Color(255, 246, 214),
            };
            Perfil.Ciclo = 36f;
            Perfil.Ancho = 0.010f;
            Perfil.Largo = 600f;
            Perfil.Aguja = 0.5f;
            Perfil.Apertura = 8f;
            Perfil.SolesDeCarga = false;
            Perfil.Corona = false;
            Perfil.Anillos = false;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 0f;
            Perfil.SonidoDeCarga = null;
            Perfil.SonidoDelLazo = null;
            Perfil.SonidoDeEncendido = null;
            Perfil.CadaCuantoPolvo = 1;
            CadaCuantoGolpea = 8;
            Carga = 0f;
            Laser = Pasada;
            Camino = new Vector2[Nudos * PuntosPorNudo + 1];
        }

        protected override int PolvoDelArma => PolvoDe<PolvoFragmentoDeEstela>();

        public override void AlNacer()
        {
            base.AlNacer();
            for (int i = 0; i <= Nudos; i++) _nudo[i] = Boca;
        }

        protected override void AlCadaTick()
        {
            ProgramarRafagas(Pasada, Respiro, Cantidad);
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            if (Tiempo >= _proximaBusqueda || _presa[0] < 0)
            {
                BuscarPresas();
                _proximaBusqueda = Tiempo + 18f;
            }
            TenderElHilo(0.2f);
            Sostener(dueno);
        }

        /// <summary>En las demás máquinas el hilo se tiende sobre los enemigos
        /// que ya están en su mundo (sus posiciones llegan por la red).</summary>
        public override void AlDibujarse()
        {
            ProgramarRafagas(Pasada, Respiro, Cantidad);
            if (_presa[0] < 0 || (_presa[0] < Main.maxNPCs && !Main.npc[_presa[0]].active)) BuscarPresas();
            TenderElHilo(0.35f);
        }

        /// <summary>Los cinco enemigos vivos más cercanos a la boca, de cerca a lejos.</summary>
        private void BuscarPresas()
        {
            for (int i = 0; i < Nudos; i++) _presa[i] = -1;
            float radio = 620f;
            for (int nudo = 0; nudo < Nudos; nudo++)
            {
                int mejor = -1;
                float mejorDistancia = radio;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !VFXCore.EsObjetivo(n) || YaEstaEnElHilo(i)) continue;
                    float distancia = Vector2.Distance(n.Center, Boca);
                    if (distancia < mejorDistancia)
                    {
                        mejorDistancia = distancia;
                        mejor = i;
                    }
                }
                if (mejor < 0) break;
                _presa[nudo] = mejor;
            }
        }

        private bool YaEstaEnElHilo(int indice)
        {
            for (int i = 0; i < Nudos; i++)
                if (_presa[i] == indice) return true;
            return false;
        }

        private void TenderElHilo(float giro)
        {
            _nudo[0] = Boca;
            Vector2 eje = Rumbo.ToRotationVector2();
            for (int i = 1; i <= Nudos; i++)
            {
                NPC presa = _presa[i - 1] >= 0 && _presa[i - 1] < Main.maxNPCs ? Main.npc[_presa[i - 1]] : null;
                bool viva = presa != null && presa.active;
                Vector2 destino = viva ? presa.Center : Boca + eje * (140f * i);
                if (_nudo[i] == Vector2.Zero) _nudo[i] = Boca;
                _nudo[i] = Vector2.Lerp(_nudo[i], destino, viva ? giro : 0.35f);
            }
            for (int i = 0; i < Camino.Length; i++)
            {
                int nudo = i / PuntosPorNudo;
                float f = (i % PuntosPorNudo) / (float)PuntosPorNudo;
                if (nudo >= Nudos)
                {
                    Camino[i] = _nudo[Nudos];
                    continue;
                }
                Camino[i] = Vector2.Lerp(_nudo[nudo], _nudo[nudo + 1], f);
            }
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            LibreriaDeImpactos.Golpe(objetivo.Center, 0.2f, new Color(255, 208, 120), suave: true, destello: false);
            for (int i = 0; i < 2; i++)
                PolvoDeLaLibreria.Soltar<PolvoFragmentoDeEstela>(objetivo.Center,
                    Main.rand.NextVector2CircularEdge(3f, 3f), new Color(255, 70, 80), Main.rand.NextFloat(0.5f, 0.9f));
        }
    }

    /// <summary>
    /// TRUENO DEL ECO — seis ráfagas cortas (8 ticks) separadas por silencios
    /// (12 ticks); cada ráfaga es más ancha y trae más relámpagos que la
    /// anterior, y el eco sube de tono. Al final, un trueno largo de 50 ticks
    /// con el conducto a todo su ancho.
    /// </summary>
    public class ConductaTruenoDelEco : ConductaDeArma
    {
        public const int Eco = 8, Silencio = 12, Ecos = 6, TruenoFinal = 50;

        public ConductaTruenoDelEco()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.Nombre = "Trueno del Eco";
            Perfil.Paleta = new[]
            {
                new Color(150, 210, 255), new Color(70, 110, 220), new Color(210, 240, 255), new Color(100, 70, 210),
            };
            Perfil.Ciclo = 30f;
            Perfil.Largo = 900f;
            Perfil.Aguja = 0.4f;
            Perfil.Apertura = 6f;
            Perfil.SolesDeCarga = false;
            Perfil.Corona = false;
            Perfil.RadioDeCarga = 90f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 0f;
            Perfil.SonidoDeCarga = null;
            Perfil.SonidoDelLazo = null;
            Perfil.SonidoDeEncendido = null;
            Perfil.CadaCuantoPolvo = 1;
            CadaCuantoGolpea = 5;
            SincroniaCada = 4;
            AplicarPrograma(0f);
        }

        protected override int PolvoDelArma => PolvoDe<PolvoChispaRunica>();

        /// <summary>El número de ráfaga en que está el haz (0…Ecos − 1; Ecos
        /// o más = el trueno final).</summary>
        public static int EcoActual(float tiempo) => (int)(tiempo / (Eco + Silencio));

        /// <summary>El programa del haz según el tiempo que lleva vivo. El
        /// tiempo entra como dato y no se lee de <see cref="Tiempo"/> porque
        /// en el constructor la conducta todavía no tiene proyectil.</summary>
        private void AplicarPrograma(float tiempo)
        {
            int eco = EcoActual(tiempo);
            if (eco < Ecos)
            {
                Carga = eco * (Eco + Silencio);
                Laser = Eco;
                Perfil.Ancho = 0.03f * MathF.Pow(1.45f, eco);
                Perfil.Relampagos = eco + 1;
            }
            else
            {
                Carga = Ecos * (Eco + Silencio);
                Laser = TruenoFinal;
                Perfil.Ancho = 0.26f;
                Perfil.Relampagos = 6;
            }
        }

        protected override void AlCadaTick()
        {
            AplicarPrograma(Tiempo);
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            MirarAlCursor(0.35f);
            Sostener(dueno);
        }

        public override void AlDibujarse() => AplicarPrograma(Tiempo);

        public override void AlEncender()
        {
            int eco = EcoActual(Tiempo);
            Player dueno = DueñoVivo;
            if (dueno != null) dueno.velocity += Rumbo.ToRotationVector2() * -(2f + eco * 1.5f);
            if (Main.dedServ) return;
            if (eco >= Ecos)
            {
                Sonar(SoundID.Thunder.WithPitchOffset(-0.1f).WithVolumeScale(0.9f));
                Pantalla.Sacudir(7f, 0.5f, "TruenoDelEco");
                LibreriaDeOndas.Flash(new Color(150, 210, 255), 0.12f, 8, Boca);
                return;
            }
            Sonar(SoundID.Item122.WithPitchOffset(0.5f - eco * 0.15f).WithVolumeScale(0.7f));
            LibreriaDeOndas.Kick(2f + eco, 6);
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            Chispas(objetivo.Center, 2, new Color(150, 210, 255), 2.6f);
        }
    }

    /// <summary>
    /// PÉNDULO EMPAPADO — el haz cuelga del rumbo del cursor y oscila a uno
    /// y otro lado como un péndulo que se moja: la oscilación se va
    /// apagando sola y cada golpe lo vuelve a empujar.
    /// </summary>
    public class ConductaPenduloEmpapado : ConductaDeArma
    {
        private float _fase;
        private float _amplitud = 0.35f;
        private float _base;

        public ConductaPenduloEmpapado()
        {
            Perfil = PerfilDeHaz.Marea();
            Perfil.Nombre = "Péndulo Empapado";
            Perfil.Ancho = 0.08f;
            Perfil.Largo = 560f;
            Perfil.Aguja = 0.5f;
            Perfil.Apertura = 30f;
            Perfil.Ondas = 1f;
            Perfil.RadioDeCarga = 110f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.CadaCuantoPolvo = 2;
            CadaCuantoGolpea = 8;
            SincroniaCada = 2;
            Carga = 30f;
            Laser = 420f;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoBrasaDeHaz>();

        public override void AlNacer() => _base = Rumbo;

        protected override void AlCadaTick()
        {
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            if (MandaElCursor)
            {
                Vector2 alCursor = Main.MouseWorld - Boca;
                if (alCursor.LengthSquared() > 100f) _base = _base.AngleLerp(alCursor.ToRotation(), 0.1f);
            }
            _fase += 0.11f;
            _amplitud = MathF.Max(0.25f, _amplitud * 0.988f);
            Rumbo = _base + MathF.Sin(_fase) * _amplitud;
            Sostener(dueno);
        }

        public override void AlGolpear(NPC objetivo)
        {
            // EL EMPUJÓN: cada golpe vuelve a llenar el péndulo.
            _amplitud = MathF.Min(1.5f, _amplitud + 0.22f);
            if (Main.dedServ) return;
            for (int i = 0; i < 2; i++)
                PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(objetivo.Center + Main.rand.NextVector2Circular(10f, 10f),
                    Vector2.Zero, new Color(96, 232, 236), Main.rand.NextFloat(0.5f, 0.9f));
        }
    }

    /// <summary>
    /// BRÚJULA QUE FIJA — mientras carga, el haz gira como una brújula
    /// buscando norte; al encender se clava en el enemigo más cercano y lo
    /// sigue hasta que el haz se apaga. Si su presa muere, busca otra.
    /// </summary>
    public class ConductaBrujulaQueFija : ConductaDeArma
    {
        private int _presa = -1;
        private bool _fijada;
        private float _giro = 0.45f;

        public ConductaBrujulaQueFija()
        {
            Perfil = PerfilDeHaz.Alba();
            Perfil.Nombre = "Brújula que Fija";
            Perfil.Paleta = new[]
            {
                new Color(255, 196, 84), new Color(255, 70, 70), new Color(255, 240, 190), new Color(255, 140, 44),
            };
            Perfil.Ciclo = 52f;
            Perfil.Ancho = 0.06f;
            Perfil.Largo = 1000f;
            Perfil.Aguja = 0.1f;
            Perfil.Apertura = 14f;
            Perfil.RadioDeCarga = 110f;
            Perfil.GolpeDeCine = false;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaDeEncendido = 3f;
            Perfil.SonidoDeEncendido = null;
            Perfil.CadaCuantoPolvo = 2;
            CadaCuantoGolpea = 5;
            SincroniaCada = 4;
            Carga = 60f;
            Laser = 240f;
        }

        protected override int PolvoDelArma => PolvoDe<PolvoChispaRunica>();

        protected override void AlCadaTick()
        {
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            if (Tiempo < Carga)
            {
                Rumbo += _giro;
                _giro *= 0.985f;
            }
            else
            {
                NPC presa = _presa >= 0 && _presa < Main.maxNPCs ? Main.npc[_presa] : null;
                if (presa == null || !presa.active || !_fijada) _presa = IndiceDePresa(Boca, 1000f);
                if (_presa >= 0) Rumbo = Boca.AngleTo(Main.npc[_presa].Center);
                else MirarAlCursor(0.4f);
                _fijada = true;
            }
            Sostener(dueno);
        }

        public override void AlEncender()
        {
            _fijada = false;
            if (Main.dedServ) return;
            Sonar(SoundID.Item122.WithPitchOffset(-0.3f).WithVolumeScale(0.8f));
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            Chispas(objetivo.Center, 2, new Color(255, 196, 84), 2.4f);
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            float tamaño = MathF.Max(0.2f, trazo.TamañoReal);
            Vector2 eje = trazo.Rumbo.ToRotationVector2();
            PintarEnAditivo(() =>
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathHelper.TwoPi / 8f;
                    VFXCore.Quad(trazo.Boca + a.ToRotationVector2() * (22f * tamaño),
                        new Color(255, 196, 84), new Vector2(3f, 3f) * tamaño);
                }
                // LA AGUJA: roja hacia donde apunta el haz.
                VFXCore.Quad(trazo.Boca + eje * (13f * tamaño), new Color(255, 70, 70),
                    new Vector2(18f, 3f) * tamaño, trazo.Rumbo);
            });
        }
    }

    /// <summary>
    /// EL RELOJ DE LAS DOS LUNAS — el haz se enciende seis veces (120 ticks
    /// cada una) y entre luna y luna se voltea (26 ticks de reposo): las
    /// lunas pares son VIOLETAS y las impares DORADAS. La luna violeta
    /// siembra humo de tinta; la dorada, brasas y estrellas.
    /// </summary>
    public class ConductaRelojDeLasDosLunas : ConductaDeArma
    {
        public const int Luna = 120, Giro = 26, Lunas = 6;

        private readonly PerfilDeHaz _violeta = PerfilDeHaz.Ira();
        private readonly PerfilDeHaz _dorada = PerfilDeHaz.Alba();

        public ConductaRelojDeLasDosLunas()
        {
            Vestir(_violeta);
            Vestir(_dorada);
            CadaCuantoGolpea = 6;
            SincroniaCada = 4;
            AplicarPrograma(0f);
        }

        /// <summary>Lo que comparten las dos lunas (lo que cambia es la luz).</summary>
        private static void Vestir(PerfilDeHaz perfil)
        {
            perfil.Nombre = "El Reloj de las Dos Lunas";
            perfil.Polvo = 0;
            perfil.GolpeDeCine = false;
            perfil.BajaLaMusica = false;
            perfil.SolesDeCarga = false;
            perfil.Corona = false;
            perfil.Ancho = 0.5f;
            perfil.Largo = 1200f;
            perfil.Aguja = 0.5f;
            perfil.Apertura = 24f;
            perfil.CadaCuantoPolvo = 2;
        }

        protected override int PolvoDelArma => 0;

        /// <summary>El número de luna en que está el haz (0…Lunas − 1).</summary>
        public static int LunaActual(float tiempo) => (int)(tiempo / (Luna + Giro));

        /// <summary>Si la luna de ese número es la violeta.</summary>
        public static bool EsVioleta(int luna) => luna % 2 == 0;

        /// <summary>El programa del haz según el tiempo que lleva vivo (el
        /// constructor aún no tiene proyectil: ahí se le pasa 0).</summary>
        private void AplicarPrograma(float tiempo)
        {
            int luna = LunaActual(tiempo);
            Perfil = EsVioleta(luna) ? _violeta : _dorada;
            if (luna >= Lunas)
            {
                Laser = 0f;
                return;
            }
            Carga = luna * (Luna + Giro) + Giro;
            Laser = Luna;
        }

        protected override void AlCadaTick()
        {
            AplicarPrograma(Tiempo);
            Player dueno = DueñoVivo;
            if (dueno == null) return;
            NacerEnLaMano(dueno);
            MirarAlCursor(0.4f);
            Sostener(dueno);
        }

        public override bool SigueVivo => Tiempo < Lunas * (Luna + Giro);

        public override void AlDibujarse() => AplicarPrograma(Tiempo);

        public override void AlEncender()
        {
            bool violeta = EsVioleta(LunaActual(Tiempo));
            Perfil.Polvo = violeta ? PolvoDe<PolvoHumoDeTinta>() : PolvoDe<PolvoBrasaDeHaz>();
            if (Main.dedServ) return;
            Sonar(SoundID.Item122.WithPitchOffset(violeta ? -0.4f : 0.4f).WithVolumeScale(0.8f));
            LibreriaDeOndas.Kick(violeta ? 3f : 2f, 8);
        }

        public override void AlGolpear(NPC objetivo)
        {
            if (Main.dedServ) return;
            Color color = EsVioleta(LunaActual(Tiempo)) ? new Color(190, 130, 255) : new Color(255, 208, 96);
            Chispas(objetivo.Center, 2, color, 2.4f);
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            // LAS DOS LUNAS sobre la boca: la que manda abajo, la que viene arriba.
            float tamaño = MathF.Max(0.2f, trazo.TamañoReal);
            bool violeta = EsVioleta(LunaActual(trazo.Tiempo));
            Color abajo = violeta ? new Color(190, 130, 255) : new Color(255, 208, 96);
            Color arriba = violeta ? new Color(255, 208, 96) : new Color(190, 130, 255);
            float vuelta = Utils.GetLerpValue(0f, Giro, trazo.Tiempo - LunaActual(trazo.Tiempo) * (Luna + Giro), true);
            float separa = 14f + 10f * MathF.Sin(vuelta * MathHelper.Pi);
            PintarEnAditivo(() =>
            {
                VFXCore.Quad(trazo.Boca + new Vector2(0f, -separa * tamaño), arriba, 8f * tamaño);
                VFXCore.Quad(trazo.Boca + new Vector2(0f, separa * tamaño), abajo, 8f * tamaño);
            });
        }
    }
}
