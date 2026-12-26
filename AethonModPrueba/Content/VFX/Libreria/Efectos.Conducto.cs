using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects.Bruma;
using ReLogic.Content;
using Figuras = AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.VFX
{
    public static partial class Efectos
    {
        /// <summary>
        /// Efectos.Conducto — v6.222 — EL MOTOR ÚNICO DE LOS HACES.
        ///
        /// LA LETRA: «combínalas, modifícalas o edítalas para hacerlas mejor y
        /// convertirla en una única librería la cual será usada para crear
        /// todas las estelas y haces del mod, incluyendo el ataque Ira de un
        /// Ser Exterior».
        ///
        /// Antes de esta versión el haz de la Ira vivía dentro del proyectil
        /// de un arma de prueba que ya se retiró, el haz del jefe era otro
        /// proyectil distinto y cada uno traía
        /// SU pila de capas. AHORA hay UN solo motor: este. Cualquier haz del
        /// mod es un <see cref="Trazo"/> (dónde nace, hacia dónde mira, su
        /// polilínea y su reloj) vestido con un <see cref="PerfilDeHaz"/> (la
        /// luz y los efectos). El grimorio del eterno, el jefe Aethon Sellado y
        /// todas las armas de haz dibujan POR AQUÍ.
        ///
        /// LA PILA DE CAPAS (la de la Ira, intacta): la MISMA polilínea de
        /// 1500 puntos se dibuja siete veces, de atrás hacia adelante —
        /// bruma, resplandor, segundo resplandor, cuerpo (el shader de plasma
        /// o su respaldo), alma, núcleo y velo de perlin. Las capas de luz van
        /// con el shader de sprites de siempre (presente en cualquier
        /// tarjeta): los bordes se funden en curva, sin esquinas.
        ///
        /// LOS EFECTOS NUEVOS (v6.222): relámpagos que trepan por el conducto
        /// (Efectos.Cintas), anillos de onda que viajan por el haz, soles de
        /// cuatro puntas que corren por sus márgenes y polvo que suelta el
        /// plasma. Se encienden y se apagan desde el perfil: un haz con
        /// relámpagos y un haz sin ellos usan el mismo motor.
        ///
        /// EL CONTRATO DEL LOTE: <see cref="Dibujar"/> entra y sale con el lote
        /// de vanilla ABIERTO (lo llama el sistema «el haz sobre el mundo»,
        /// después de todo el mundo y antes de la interfaz). El motor guarda
        /// el estado del frame en campos estáticos que leen los delegados de
        /// cada capa: no es reentrante (no se dibuja un haz dentro de otro).
        /// </summary>
        public static partial class Conducto
        {
            /// <summary>Los puntos de la polilínea que alimenta todas las capas.</summary>
            public const int Puntos = 1500;

            /// <summary>Los tramos en que se mide la colisión (1500 / 200).</summary>
            private const int Divisiones = 200;

            private static readonly Vector2[] _puntos = new Vector2[Puntos];
            private static readonly float[] _rotas = new float[Puntos];
            private static readonly VertexStrip _strip = new VertexStrip();
            private static readonly Vector2[] _arco = new Vector2[28];
            private static float[] _acumulado = new float[128];
            private static Texture2D _perlin;
            private static Effect _shader;
            private static bool _shaderFallo;

            // ── EL CATÁLOGO DE CONDUCTAS ─────────────────────────────────────
            // Una conducta es lo que el haz HACE (dónde vive su boca, a quién
            // mira); un perfil es cómo LUCE. Las conductas se registran una
            // vez al cargar el mod y viajan en ai[1] como un número.
            private static readonly List<ConductaDeHaz> _modelos = new List<ConductaDeHaz>();
            private static readonly Dictionary<Type, int> _ids = new Dictionary<Type, int>();

            // ── EL ESTADO DEL FRAME (lo leen los delegados de las capas) ────
            private static PerfilDeHaz _perfil;
            private static float _tiempo;
            private static float _reloj;
            private static float _tamaño;
            private static float _activo;
            private static float _fin;
            private static float _fraccionReal;

            /// <summary>Qué fracción del conducto llega viva hasta el final en el
            /// último trazo preparado (1 = llega entero; menos si un muro lo
            /// cortó). La leen las conductas para sembrar su impacto en el muro.</summary>
            public static float FraccionReal => _fraccionReal;

            private static float _kCapa;
            private static bool _preparado;

            /// <summary>Registra una conducta y devuelve su número. Registrar
            /// dos veces la misma clase no la duplica.</summary>
            public static int Registrar(ConductaDeHaz modelo)
            {
                if (modelo == null) return -1;
                Type tipo = modelo.GetType();
                if (_ids.TryGetValue(tipo, out int ya)) return ya;
                _ids[tipo] = _modelos.Count;
                _modelos.Add(modelo);
                return _modelos.Count - 1;
            }

            /// <summary>El número de una conducta registrada (−1 si no lo está).</summary>
            public static int NumeroDe(Type tipo)
                => tipo != null && _ids.TryGetValue(tipo, out int id) ? id : -1;

            /// <summary>El número de una conducta registrada (−1 si no lo está).</summary>
            public static int NumeroDe<T>() where T : ConductaDeHaz => NumeroDe(typeof(T));

            /// <summary>La conducta de un número, recién creada para un haz.</summary>
            public static ConductaDeHaz Crear(int numero)
            {
                if (numero < 0 || numero >= _modelos.Count) return null;
                return (ConductaDeHaz)Activator.CreateInstance(_modelos[numero].GetType());
            }

            /// <summary>La plantilla de una conducta (solo lectura: su perfil
            /// y sus tiempos).</summary>
            public static ConductaDeHaz Plantilla(int numero)
                => numero >= 0 && numero < _modelos.Count ? _modelos[numero] : null;

            /// <summary>Cuántas conductas hay registradas.</summary>
            public static int Registradas => _modelos.Count;

            /// <summary>Vacía el catálogo (al descargar el mod).</summary>
            public static void Vaciar()
            {
                _modelos.Clear();
                _ids.Clear();
                DescargarElUniverso();   // v6.234: el fondo del universo suelta su shader y sus texturas
            }

            // ── EL RUIDO PERLIN DEL VELO ─────────────────────────────────────
            /// <summary>EL VELO DE PERLIN (256², gris, horneado una sola vez):
            /// el Perlin de gradiente de la casa × el perfil vertical de la
            /// rampa, para que nazca y muera en negro en los mismos límites del
            /// cuerpo.</summary>
            public static Texture2D VeloDePerlin
            {
                get
                {
                    if (_perlin != null && !_perlin.IsDisposed) return _perlin;
                    if (Main.dedServ) return null;
                    const int Lado = 256;
                    var datos = new Color[Lado * Lado];
                    for (int y = 0; y < Lado; y++)
                    {
                        float v = y / (float)(Lado - 1);
                        float dv = v - 0.5f;
                        float perfil = MathF.Exp(-(dv * dv) / (2f * 0.122f * 0.122f));
                        for (int x = 0; x < Lado; x++)
                        {
                            float n = RuidoDeBruma.WarpedFbm(x * 0.045f, y * 0.045f, 1701, 3f, 5);
                            byte g = (byte)(MathHelper.Clamp((0.30f + n * 0.40f) * perfil, 0f, 1f) * 255f);
                            datos[y * Lado + x] = new Color(g, g, g, 255);
                        }
                    }
                    _perlin = new Texture2D(Main.graphics.GraphicsDevice, Lado, Lado);
                    _perlin.SetData(datos);
                    return _perlin;
                }
            }

            private static Effect ShaderDelCuerpo()
            {
                if (_shaderFallo) return null;
                if (_shader != null && !_shader.IsDisposed) return _shader;
                try
                {
                    _shader = ModContent.Request<Effect>(
                        "AethonModPrueba/Content/Effects/Shaders/HazConcentradoShader",
                        ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
                    return _shader;
                }
                catch
                {
                    _shaderFallo = true;
                    return null;
                }
            }

            // ── LA GEOMETRÍA ─────────────────────────────────────────────────
            /// <summary>El ancho del conducto en un punto: arranque · tope ·
            /// aguja · cierre · tamaño · 3500 · respiración. Es LA MISMA
            /// función que dibuja las capas y la que mide la colisión: si lo
            /// ves, te pega.</summary>
            /// <param name="fin">El tick en que el conductor termina de disparar
            /// (carga + láser): a partir de ahí se estrangula antes de apagarse.</param>
            public static float AnchoDe(PerfilDeHaz perfil, float progreso, float tiempo,
                float tamaño, float fin)
            {
                float arranque = MathF.Pow(MathF.Max(0f, progreso), 0.8f);
                float tope = MathF.Cbrt(Utils.GetLerpValue(1.01f, 0.7f, progreso, true));
                float aguja = MathHelper.Lerp(1f, perfil.Aguja,
                    MathF.Pow(Utils.GetLerpValue(0.84f, 1f, progreso, true), 1.35f));
                // LA ESTRANGULACIÓN FINAL: el conducto colapsa a una aguja
                // antes de apagarse — el haz se cierra como una boca y muere.
                float cierre01 = Utils.GetLerpValue(fin, fin + 45f, tiempo, true);
                float cierre = MathHelper.Lerp(1f, 0.07f, cierre01 * cierre01);
                return arranque * tope * aguja * cierre * MathF.Max(0f, tamaño) * 3500f * perfil.Ancho
                    * (1.1f + MathF.Cos(tiempo) * (0.08f - progreso * 0.06f));
            }

            /// <summary>LA COLA QUE SE DISUELVE: el último 22 % del conducto
            /// se funde hasta perderse (pleno hasta el 78 %, nada en la punta).</summary>
            public static float ColaSuave(float progreso)
            {
                if (progreso <= 0.78f) return 1f;
                float t = Utils.GetLerpValue(0.78f, 1f, progreso, true);
                return 1f - (float)Math.Pow(t, 1.7f);
            }

            /// <summary>La actividad del conducto: 0 mientras carga, 1 mientras
            /// dispara y un fundido suave durante el minuto de ticks siguiente.</summary>
        public static float Actividad(float tiempo, float carga, float laser)
            => Actividad(60f, tiempo, carga, laser);

        /// <summary>Lo mismo, con LA APERTURA del perfil: un haz que se abre
        /// en 10 ticks llega a su largo completo en 10 ticks (no en 70), y un
        /// conjuro que se abre en 60 sigue creciendo durante un segundo.</summary>
        public static float Actividad(PerfilDeHaz perfil, float tiempo, float carga, float laser)
            => Actividad(MathF.Max(4f, perfil.Apertura), tiempo, carga, laser);

        private static float Actividad(float apertura, float tiempo, float carga, float laser)
        {
            float preludio = MathF.Max(2f, apertura / 3f);
            return Utils.GetLerpValue(carga - preludio, carga + apertura, tiempo, true)
                * Utils.GetLerpValue(carga + laser + apertura, carga + laser, tiempo, true);
        }

        /// <summary>Llena la polilínea del frame: recta desde la boca o el
        /// camino propio del haz, remuestreado por longitud.</summary>
            private static void Preparar(Trazo trazo)
            {
                // v6.238 — EL FRAME COMPLETO CON EL TRAZO QUE SE PREPARA: el
                // perfil, el tiempo, el reloj, el tamaño y el fin viajan con la
                // polilínea (son los mismos valores que fija Dibujar). Así el
                // contorno de universo se puede MEDIR tras PuntoEn o Toca, sin
                // pasar por el dibujo.
                _perfil = trazo.Perfil;
                _tiempo = trazo.Tiempo;
                _reloj = trazo.Reloj;
                _tamaño = trazo.TamañoReal;
                _fin = trazo.Carga + trazo.Laser;
                _activo = Actividad(trazo.Perfil, trazo.Tiempo, trazo.Carga, trazo.Laser);
                _fraccionReal = 1f;
                if (trazo.Camino == null || trazo.Camino.Length < 2)
                {
                    float largo = trazo.Perfil.Largo * (0.5f + _activo * 0.5f);
                    if (trazo.Perfil.SeDetieneEnTiles)
                    {
                        // EL MURO: si el perfil lo pide, el conducto muere en el
                        // primer bloque sólido. La misma línea que se dibuja es la
                        // que hiere: el jugador nunca recibe un golpe tras un muro.
                        Vector2 paso = new Vector2(largo / Puntos, 0f).RotatedBy(trazo.Rumbo);
                        for (int i = 8; i < Puntos; i += 8)
                        {
                            if (!Collision.SolidCollision(trazo.Boca + paso * i, 2, 2)) continue;
                            _fraccionReal = Math.Max(8, i - 8) / (float)Puntos;
                            largo *= _fraccionReal;
                            break;
                        }
                    }
                    for (int i = 0; i < Puntos; i++)
                    {
                        _puntos[i] = trazo.Boca + new Vector2(largo * (i / (float)Puntos), 0f)
                            .RotatedBy(trazo.Rumbo);
                        _rotas[i] = trazo.Rumbo;
                    }
                }
                else
                {
                    Remuestrear(trazo.Camino);
                }
                _preparado = true;
            }

            private static void Remuestrear(Vector2[] camino)
            {
                if (_acumulado.Length < camino.Length) _acumulado = new float[camino.Length];
                _acumulado[0] = 0f;
                for (int i = 1; i < camino.Length; i++)
                    _acumulado[i] = _acumulado[i - 1] + Vector2.Distance(camino[i - 1], camino[i]);
                float total = _acumulado[camino.Length - 1];
                if (total < 1f)
                {
                    Vector2 fin = camino[camino.Length - 1];
                    for (int i = 0; i < Puntos; i++) { _puntos[i] = fin; _rotas[i] = 0f; }
                    return;
                }
                int k = 1;
                for (int i = 0; i < Puntos; i++)
                {
                    float objetivo = total * i / (Puntos - 1);
                    while (k < camino.Length - 1 && _acumulado[k] < objetivo) k++;
                    float tramo = _acumulado[k] - _acumulado[k - 1];
                    float f = tramo > 0.001f
                        ? MathHelper.Clamp((objetivo - _acumulado[k - 1]) / tramo, 0f, 1f) : 0f;
                    _puntos[i] = Vector2.Lerp(camino[k - 1], camino[k], f);
                    if (i > 0) _rotas[i] = (_puntos[i] - _puntos[i - 1]).ToRotation();
                }
                _rotas[0] = _rotas[1];
            }

            /// <summary>LA COLISIÓN POR SILUETA: el objetivo toca el haz si
            /// algún tramo del conducto pasa a menos de su ancho real (más el
            /// radio del objetivo). Mide contra la MISMA polilínea que se
            /// dibuja: no hay caja central que golpee donde el ojo no ve luz.</summary>
            public static bool Toca(Trazo trazo, Vector2 centro, float radio, float crece)
            {
                Preparar(trazo);
                // EL CONO ESTRECHO DE LOS JEFES (v6.222): cuando el perfil
                // declara semiángulo, el haz hiere con el cono de la casa —
                // el del Rayo Concentrado de siempre: la carga se lee y se
                // esquiva EN PERPENDICULAR — y no con la silueta entera del
                // conducto, que en un haz de 6000 px es enorme (el banco
                // densidad midió 1965 px de semiancho a media distancia).
                if (trazo.Perfil.SemianguloDeColision > 0f)
                {
                    float largo = trazo.Perfil.Largo * (0.5f + 0.5f * MathF.Max(0f, MathF.Min(1f, crece)))
                        * MathHelper.Clamp(trazo.Perfil.AlcanceDeColision, 0.02f, 1f) * _fraccionReal;
                    return Recursos.Cono(new Rectangle((int)(centro.X - radio), (int)(centro.Y - radio),
                        (int)(radio * 2f), (int)(radio * 2f)), trazo.Boca, largo, trazo.Rumbo,
                        trazo.Perfil.SemianguloDeColision * MathF.Max(crece, 0.02f));
                }
                int paso = Puntos / Divisiones;
                float alcance = MathHelper.Clamp(trazo.Perfil.AlcanceDeColision, 0.02f, 1f) * _fraccionReal;
                int tope = (int)(Puntos * alcance);
                for (int i = 0; i + paso < tope; i += paso)
                {
                    Vector2 a = _puntos[i];
                    Vector2 tramo = _puntos[i + paso] - a;
                    float largo2 = tramo.LengthSquared();
                    float u = largo2 > 0.0001f
                        ? MathHelper.Clamp(Vector2.Dot(centro - a, tramo) / largo2, 0f, 1f) : 0f;
                    float distancia = Vector2.Distance(centro, a + tramo * u);
                    float semi = AnchoDe(trazo.Perfil, (i + u * paso) / (float)Puntos,
                        trazo.Tiempo, trazo.TamañoReal, trazo.Carga + trazo.Laser)
                        * MathF.Max(trazo.Perfil.GrosorDeColision, 0.05f)
                        * MathF.Max(crece, 0.02f);
                    if (distancia <= semi + radio) return true;
                }
                return false;
            }

            /// <summary>Un punto del conducto en la fracción «u» (0 = boca,
            /// 1 = punta), en coordenadas de mundo.</summary>
            public static Vector2 PuntoEn(Trazo trazo, float u)
            {
                Preparar(trazo);
                return _puntos[(int)(MathHelper.Clamp(u, 0f, 1f) * (Puntos - 1))];
            }

            /// <summary>EL POLVO DEL CONDUCTO: siembra brasas a lo largo del
            /// haz, dentro de su ancho real, con el color que viaja por la
            /// paleta en ese punto. Lo llama la IA del proyectil (nunca el
            /// dibujo: el polvo nace en el turno de actualización).</summary>
            public static void SembrarPolvo(Trazo trazo, int tipo, int cantidad, float empuje)
            {
                if (Main.dedServ || tipo <= 0 || cantidad <= 0) return;
                Preparar(trazo);
                PerfilDeHaz perfil = trazo.Perfil;
                float fin = trazo.Carga + trazo.Laser;
                for (int i = 0; i < cantidad; i++)
                {
                    float u = Main.rand.NextFloat() * 0.82f;
                    int idx = (int)(u * (Puntos - 1));
                    Vector2 eje = _rotas[idx].ToRotationVector2();
                    Vector2 perp = eje.RotatedBy(MathHelper.PiOver2);
                    float semi = MathF.Min(AnchoDe(perfil, u, trazo.Tiempo, trazo.TamañoReal, fin), 220f);
                    Vector2 pos = _puntos[idx] + perp * (semi * Main.rand.NextFloat(-0.9f, 0.9f));
                    Vector2 velocidad = perp * Main.rand.NextFloat(-1f, 1f) * empuje - eje * 0.3f;
                    Dust.NewDustPerfect(pos, tipo, velocidad, 0,
                        perfil.ColorEn(trazo.Reloj - u * perfil.Ciclo), Main.rand.NextFloat(0.5f, 1.1f));
                }
            }

            /// <summary>v6.224 — LAS RUNAS DEL HAZ: suelta UNA runa diminuta
            /// del abecedario de la casa dentro del conducto, tiñida con el
            /// color del PERFIL en el tramo donde nace (la carta: «pequeñas
            /// partículas de polvo en su haz, pero que este polvo sean
            /// diferentes runas muy pequeñas […] con el color correspondiente
            /// del ataque»). La lámina (0-11) la elige el azar del tick: cada
            /// runa que se ve es un glifo distinto.</summary>
            public static void SembrarRuna(Trazo trazo)
            {
                if (Main.dedServ) return;
                Preparar(trazo);
                PerfilDeHaz perfil = trazo.Perfil;
                float fin = trazo.Carga + trazo.Laser;
                float u = Main.rand.NextFloat() * 0.78f;
                int idx = (int)(u * (Puntos - 1));
                Vector2 eje = _rotas[idx].ToRotationVector2();
                Vector2 perp = eje.RotatedBy(MathHelper.PiOver2);
                // la runa nace dentro del CUERPO del conducto (no del
                // resplandor): el polvo de la Ira está EN el haz.
                float semi = MathF.Min(AnchoDe(perfil, u, trazo.Tiempo, trazo.TamañoReal, fin) * 0.55f, 120f);
                Vector2 pos = _puntos[idx] + perp * (semi * Main.rand.NextFloat(-0.85f, 0.85f));
                Vector2 velocidad = -eje * 0.22f + perp * Main.rand.NextFloat(-0.15f, 0.15f);
                global::AethonModPrueba.Content.Dusts.PolvoDeLaLibreria.SoltarRuna(pos, velocidad,
                    perfil.ColorEn(trazo.Reloj - u * perfil.Ciclo),
                    Main.rand.NextFloat(0.55f, 0.85f), Main.rand.Next(12));
            }

            // ── EL DIBUJO ────────────────────────────────────────────────────
            /// <summary>EL DIBUJO COMPLETO DE UN HAZ: la boca (soles de carga,
            /// bruma, corona y aros) y la pila de capas del conducto, con los
            /// efectos del perfil. Entra y sale con el lote de vanilla abierto.</summary>
            public static void Dibujar(Trazo trazo)
            {
                if (Main.dedServ || trazo == null || trazo.Perfil == null) return;
                PerfilDeHaz perfil = trazo.Perfil;
                Texture2D rampa = Recursos.TexRampa;
                Texture2D anillo = VFXCore.Ring;
                if (rampa == null || anillo == null) return;

                float carga = trazo.Carga, laser = trazo.Laser, tiempo = trazo.Tiempo;
                _perfil = perfil;
                _tiempo = tiempo;
                _reloj = trazo.Reloj;
                _tamaño = trazo.TamañoReal;
                _fin = carga + laser;
                _preparado = false;
                if (tiempo >= carga - 20f) Preparar(trazo);

                float encendido = carga <= 1f
                    ? Utils.GetLerpValue(carga + laser + 50f, carga + laser + 20f, tiempo, true)
                    : Utils.GetLerpValue(MathF.Min(50f, carga), carga, tiempo, true)
                      * Utils.GetLerpValue(carga + laser + 50f, carga + laser + 20f, tiempo, true);
                Vector2 boca = trazo.Boca - Main.screenPosition;
                bool disparando = tiempo >= carga && tiempo < carga + laser;

                // (1) LA BRUMA QUE CAE A LA BOCA (la Ira): nace en el círculo
                //     del escuadrón y se entrega al punto de nacimiento.
                if (perfil.BrumaDeBoca && trazo.BrumaDeBoca && disparando)
                    DibujarBrumaDeBoca(trazo, boca);

                // (2) LA BOCA: soles de carga, soles que corren por el haz y
                //     la esfera del nacimiento (el lote aditivo de la casa).
                VFXCore.CerrarLoteSiAbierto();
                VFXCore.Begin();
                try
                {
                    if (perfil.SolesDeCarga && tiempo < carga)
                        Soles.SolesRunicosCarga(trazo.Boca,
                            Utils.GetLerpValue(MathF.Min(20f, carga * 0.1f), carga, tiempo, true),
                            Main.GlobalTimeWrappedHourly,
                            radioLejos: perfil.RadioDeCarga, radioVar: perfil.RadioDeCarga * 0.625f,
                            corazon: 0.5f, colorCorazon: perfil.Corazon);
                    if (perfil.SolesConducto && disparando && _preparado) SolesDelConducto(perfil);
                    if (perfil.EsferaDeNacimiento && disparando) EsferaDelNacimiento(trazo.Boca, carga, laser, tiempo);
                }
                catch (Exception ex)
                {
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto", ex);
                    VFXCore.CerrarLoteSiAbierto();
                }
                VFXCore.FlushAdditive();
                VFXCore.ReabrirLoteVanilla();

                // (3) LA CORONA RÚNICA Y LOS AROS
                {
                    // v6.231 — EL CÍRCULO PERMANECE (la carta: «en el momento
                    // de cargar el ataque los círculos runicos de agujeros se
                    // van cerrando, pero al atacar esto se abre y eso está
                    // mal […] deben permanecer como estaban al cerrarse»): el
                    // radio de la corona mide SOLO el cierre de la carga —
                    // quien nace ya disparando nace CERRADO (su carga fue la
                    // ceremonia) y quien cargó no se reabre ni al morir (la
                    // despedida apaga la alfa, no reabre el círculo).
                    float cierreDeCorona = carga <= 1f ? 1f
                        : Utils.GetLerpValue(MathF.Min(50f, carga), carga, tiempo, true);
                    float numP = MathF.Pow(MathHelper.Clamp(cierreDeCorona, 0f, 1f), 0.8f);
                    float respira = 1f + 0.04f * MathF.Sin(Main.GlobalTimeWrappedHourly * 5.1f);
                    float rCorona = MathHelper.Lerp(70f, 26f, numP) * respira;
                    if (perfil.Corona)
                    {
                        try
                        {
                            LibreriaDeOrbitas.AbrirAdditive();
                            LibreriaDeOrbitas.CoronaConjuro(boca, rCorona, Main.GlobalTimeWrappedHourly,
                                alphaMul: 0.55f + 0.45f * encendido, glyphMul: 1.8f,
                                blanco: Color.Lerp(perfil.ColorEn(trazo.Reloj + 6f), new Color(255, 246, 255), 0.58f),
                                dorado: perfil.ColorEn(trazo.Reloj + 18f),
                                violeta: perfil.ColorEn(trazo.Reloj + 30f));
                            LibreriaDeOrbitas.CerrarBatch();
                        }
                        catch (Exception ex)
                        {
                            global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto", ex);
                            VFXCore.CerrarLoteSiAbierto();
                        }
                        VFXCore.ReabrirLoteVanilla();
                    }
                    if (perfil.Anillos)
                    {
                        Vector2 tamAnillo = VFXCore.RingQuadSize(rCorona);
                        Main.EntitySpriteDraw(anillo, boca, null,
                            Recursos.Alfa(perfil.ColorEn(trazo.Reloj + 6f), 0.80f * encendido),
                            Main.GlobalTimeWrappedHourly * 0.7f, anillo.Size() * 0.5f, tamAnillo,
                            SpriteEffects.None, 0f);
                        Vector2 tamAnillo2 = VFXCore.RingQuadSize(rCorona * 1.38f);
                        Main.EntitySpriteDraw(anillo, boca, null,
                            Recursos.Alfa(perfil.ColorEn(trazo.Reloj + 18f), 0.50f * encendido),
                            -Main.GlobalTimeWrappedHourly * 0.5f + 2.1f, anillo.Size() * 0.5f, tamAnillo2,
                            SpriteEffects.None, 0f);
                    }
                }

                // (4) LA PILA DE CAPAS DEL CONDUCTO
                if (_preparado)
                {
                    GraphicsDevice gd = Main.graphics.GraphicsDevice;
                    Texture2D carne = Recursos.TexRuido;
                    Texture2D bits = Recursos.TexBits;
                    Texture2D segunda = Recursos.TexRemolino;
                    bool conShader = perfil.CuerpoConShader && carne != null && bits != null && segunda != null;
                    Effect shader = conShader ? ShaderDelCuerpo() : null;
                    VFXCore.CerrarLoteSiAbierto();
                    gd.BlendState = BlendState.Additive;
                    try
                    {
                        // v6.249 — LA IRA DE UNIVERSO, SIN COLOR (la carta: «el
                        //     shader de universo debe cubrir todo el cono del
                        //     ataque, y el ataque debe usar ese shader como
                        //     textura; quita el color del ataque y deja su
                        //     contorno: en el espacio que queda va el shader»).
                        //     El perfil sigue trayendo TODAS las capas de la Ira
                        //     —son su respaldo si las texturas del universo no
                        //     cargan—, pero con el universo disponible solo se
                        //     pintan la ventana (todo el cono) y el contorno.
                        bool sinColor = perfil.UniversoDeFondo && CargarElUniverso();
                        if (!sinColor)
                        {
                            CapaRampa(gd, rampa, perfil.GrosorBruma, perfil.AlfaBruma, ColorBruma);
                            CapaRampa(gd, rampa, perfil.GrosorResplandor, perfil.AlfaResplandor, ColorResplandor);
                            CapaRampa(gd, rampa, perfil.GrosorResplandor2, perfil.AlfaResplandor2, ColorResplandor2);
                            if (shader != null)
                            {
                                // EL CUERPO — el plasma que hierve (el shader, intacto).
                                shader.Parameters["uTransformMatrix"].SetValue(TransformacionAlPantalla);
                                shader.Parameters["uTexturaCarne"].SetValue(carne);
                                shader.Parameters["uTexturaSegunda"].SetValue(segunda);
                                shader.Parameters["uTexturaRampa"].SetValue(rampa);
                                shader.Parameters["uTexturaBits"].SetValue(bits);
                                shader.Parameters["uTime"].SetValue(-trazo.Reloj * 0.025f);
                                shader.Parameters["uEscalaV"].SetValue(MathHelper.Clamp(_tamaño, 0.18f, 1f));
                                shader.CurrentTechnique.Passes[0].Apply();
                                _strip.PrepareStripWithProceduralPadding(_puntos, _rotas, ColorDelCuerpo, AnchoDelCuerpo,
                                    -Main.screenPosition, true);
                                _strip.DrawTrail();
                                Main.pixelShader.CurrentTechnique.Passes[0].Apply();
                            }
                            else
                            {
                                // EL CUERPO DE RESPALDO: la carne de plasma por el
                                // shader de siempre (la pila se ve igual sin .fx).
                                CapaRampa(gd, carne ?? rampa, 1f, 1f, ColorDelRespaldo);
                            }
                            CapaRampa(gd, rampa, perfil.GrosorAlma, perfil.AlfaAlma, ColorAlma);
                            CapaRampa(gd, rampa, perfil.GrosorNucleo, perfil.AlfaNucleo, ColorNucleo);
                            if (perfil.GrosorPerlin > 0f && perfil.AlfaPerlin > 0f)
                                CapaRampa(gd, VeloDePerlin, perfil.GrosorPerlin, perfil.AlfaPerlin, ColorPerlin);
                        }
                        // EL UNIVERSO: toda la ventana del cono, DEBAJO de su contorno
                        if (perfil.UniversoDeFondo) CapaUniverso(gd, trazo);
                        // v6.249 — EL CONTORNO DE LA IRA: sus dos filos, con SU rampa,
                        //     SU velo de perlin y SU paleta
                        if (sinColor) CapaDelContorno(gd, rampa, perfil);
                    }
                    catch (Exception ex)
                    {
                        global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto", ex);
                    }
                    finally
                    {
                        gd.BlendState = BlendState.AlphaBlend;
                        VFXCore.RestaurarLoteVanilla();
                    }

                    // (5) LOS EFECTOS DEL PERFIL: relámpagos y anillos de onda.
                    try
                    {
                        if (perfil.Relampagos > 0 && _activo > 0.1f) RelampagosDelConducto(perfil);
                        if (perfil.Ondas > 0f && _activo > 0.05f) OndasDelConducto(trazo, perfil, anillo);
                    }
                    catch (Exception ex)
                    {
                        global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto", ex);
                        VFXCore.RestaurarLoteVanilla();
                    }
                }

                VFXCore.RestaurarLoteVanilla();
            }

            /// <summary>LA BRUMA DE LA IRA: la cuna que viste los círculos, el
            /// velo del lanzamiento, la cinta continua que cae a la boca y la
            /// fuente que exhala el nacimiento.</summary>
            private static void DibujarBrumaDeBoca(Trazo trazo, Vector2 boca)
            {
                PerfilDeHaz perfil = trazo.Perfil;
                float carga = trazo.Carga, laser = trazo.Laser, tiempo = trazo.Tiempo;
                float rCorona = 26f * (1f + 0.04f * MathF.Sin(Main.GlobalTimeWrappedHourly * 5.1f));
                // El techo lo pone el anillo íntimo de la corona; si el
                // escuadrón aprieta más, su círculo manda (nada asoma).
                float techo = 0.94f * 2.02f * rCorona;
                if (trazo.RadioDelCirculo > 0f)
                    techo = MathF.Min(techo, MathF.Max(40f, trazo.RadioDelCirculo) * 0.94f);
                float anillo = techo;
                Vector2 centro = trazo.RadioDelCirculo > 0f
                    ? trazo.CentroDelCirculo - Main.screenPosition : boca;
                float aliento = Utils.GetLerpValue(carga, carga + 20f, tiempo, true)
                    * Utils.GetLerpValue(carga + laser, carga + laser - 90f, tiempo, true);
                float tCol = Utils.GetLerpValue(carga, carga + 48f, tiempo, true);
                bool naciendo = tiempo < carga + 48f;
                float tVelo = Utils.GetLerpValue(carga, carga + 55f, tiempo, true);
                float reloj = Main.GlobalTimeWrappedHourly;
                try
                {
                    VFXCore.CerrarLoteSiAbierto();
                    EfectoDeBruma.BeginMass();
                    EfectoDeBruma.Cloud(boca, anillo * 0.92f, perfil.BrumaClara, 77, reloj * 0.8f,
                        puffs: 7, alpha: 0.30f * aliento);
                    EfectoDeBruma.Cloud(boca, anillo * 0.55f, perfil.BrumaBlanca, 83, reloj * 1.1f,
                        puffs: 4, alpha: 0.24f * aliento);
                    if (tVelo < 1f)
                    {
                        float retirada = 1f - tVelo;
                        EfectoDeBruma.Cloud(boca, MathHelper.Lerp(anillo * 0.75f, anillo * 0.55f, tVelo),
                            perfil.BrumaClara, 91, reloj * 1.4f, puffs: 9,
                            alpha: 0.50f * retirada * (1f - 0.35f * tVelo) * aliento);
                        EfectoDeBruma.Cloud(boca, MathHelper.Lerp(anillo * 0.40f, anillo * 0.28f, tVelo),
                            perfil.BrumaBlanca, 97, reloj * 1.7f, puffs: 5,
                            alpha: 0.55f * retirada * retirada * aliento);
                    }
                    // LA CINTA CONTINUA: diez bocanadas nacen en el anillo y
                    // caen a la boca; el alfa se entrega en la llegada.
                    const int ciclo = 72;
                    for (int i = 0; i < 10; i++)
                    {
                        int h = i * 37 + 11;
                        float desfase = VFXCore.Hash01(h, 5, 3) * ciclo;
                        float t = ((Main.GameUpdateCount % (ulong)ciclo) + desfase) % ciclo / (float)ciclo;
                        float ang = VFXCore.Hash01(h, 7, 11) * MathHelper.TwoPi;
                        float r0 = anillo * (0.55f + 0.30f * VFXCore.Hash01(h, 13, 17));
                        Vector2 naceEn = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r0;
                        Vector2 pos = Vector2.Lerp(naceEn, boca, t * t);
                        float radio = (13f + 9f * VFXCore.Hash01(h, 19, 23)) * (1f - 0.62f * t);
                        float nace = Utils.GetLerpValue(0f, 0.12f, t, true);
                        EfectoDeBruma.Cloud(pos, Math.Max(5f, radio),
                            i % 2 == 0 ? perfil.BrumaClara : perfil.BrumaVioleta,
                            h, reloj, puffs: 2, alpha: 0.42f * nace * (1f - t * t * t) * aliento);
                    }
                    if (naciendo)
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            int h = i * 41 + 211;
                            float ang = VFXCore.Hash01(h, 5, 3) * MathHelper.TwoPi;
                            float r0 = anillo * (0.55f + 0.35f * VFXCore.Hash01(h, 7, 11));
                            Vector2 naceEn = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r0;
                            Vector2 pos = Vector2.Lerp(naceEn, boca, tCol * tCol);
                            float radio = (18f + 12f * VFXCore.Hash01(h, 13, 17)) * (1f - 0.68f * tCol);
                            EfectoDeBruma.Cloud(pos, Math.Max(6f, radio),
                                i % 2 == 0 ? perfil.BrumaClara : perfil.BrumaVioleta,
                                h, reloj, puffs: 2 + (i & 1), alpha: 0.50f * (1f - tCol * tCol * tCol));
                        }
                        for (int i = 0; i < 7; i++)
                        {
                            int h = 900 + i * 43 + 29;
                            float ang = VFXCore.Hash01(h, 5, 3) * MathHelper.TwoPi;
                            float r0 = anillo * (0.50f + 0.30f * VFXCore.Hash01(h, 7, 11));
                            Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r0
                                * (1f - 0.18f * tCol);
                            float radio = (16f + 11f * VFXCore.Hash01(h, 13, 17)) * (1f + 0.35f * tCol);
                            EfectoDeBruma.Cloud(pos, radio,
                                i % 2 == 0 ? perfil.BrumaBlanca : perfil.BrumaVioleta,
                                h, reloj * 0.9f, puffs: 2, alpha: 0.34f * (1f - tCol) * (1f - tCol));
                        }
                    }
                    // LA FUENTE DEL LANZAMIENTO: la boca exhala y la bruma cae
                    // de vuelta al punto donde nace el haz.
                    float tFt = Utils.GetLerpValue(carga, carga + 70f, tiempo, true);
                    if (tFt > 0f && tFt < 1f)
                    {
                        for (int i = 0; i < 9; i++)
                        {
                            int h = 1700 + i * 53;
                            float arranca = VFXCore.Hash01(h, 5, 3) * 0.55f;
                            float t = MathHelper.Clamp((tFt - arranca) / (1f - arranca), 0f, 1f);
                            if (t <= 0f) continue;
                            float ang = -MathHelper.PiOver2 + (VFXCore.Hash01(h, 7, 11) - 0.5f) * 1.5f;
                            float alto = 70f + 25f * VFXCore.Hash01(h, 13, 17);
                            float arco = MathF.Sin(t * MathHelper.Pi);
                            Vector2 pos = boca + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (alto * arco);
                            float radio = (9f + 6f * VFXCore.Hash01(h, 19, 23)) * (0.6f + 0.4f * arco);
                            EfectoDeBruma.Cloud(pos, radio,
                                i % 2 == 0 ? perfil.BrumaBlanca : perfil.BrumaVioleta,
                                h, reloj, puffs: 2,
                                alpha: (0.22f + 0.28f * arco + 0.25f * t * t * t) * aliento);
                        }
                    }
                }
                catch (Exception ex)
                {
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto", ex);
                }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (Exception ex) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto", ex); }
                    VFXCore.CerrarLoteSiAbierto();
                }
            }

            /// <summary>LOS SOLES DEL CONDUCTO: destellos de cuatro puntas que
            /// nacen en la boca y corren por los márgenes del haz hacia la
            /// punta, apagándose al llegar.</summary>
            private static void SolesDelConducto(PerfilDeHaz perfil)
            {
                const int cuenta = 7;
                for (int i = 0; i < cuenta; i++)
                {
                    int h = 2400 + i * 61;
                    float fase = Recursos.Frac(_reloj / 52f + VFXCore.Hash01(h, 3, 5));
                    float u = 0.05f + 0.86f * fase;
                    int idx = (int)(u * (Puntos - 1));
                    Vector2 perp = _rotas[idx].ToRotationVector2().RotatedBy(MathHelper.PiOver2);
                    float semi = MathF.Min(AnchoDe(perfil, u, _tiempo, _tamaño, _fin) * 0.16f, 34f);
                    float lado = (i & 1) == 0 ? 1f : -1f;
                    float arde = _activo * MathF.Sin(fase * MathHelper.Pi);
                    Soles.SolRunico4Puntas(_puntos[idx] + perp * (semi * lado),
                        8f + 7f * VFXCore.Hash01(h, 7, 11), arde, 0f, 0.5f, perfil.Corazon);
                }
            }

            /// <summary>LA ESFERA DEL NACIMIENTO: el corazón luminoso de la
            /// boca mientras dispara (núcleo blanco, manto cálido, halo y el
            /// punto de luz con su destello en cruz).</summary>
            private static void EsferaDelNacimiento(Vector2 boca, float carga, float laser, float tiempo)
            {
                float late = 0.74f + 0.26f * MathF.Sin(Main.GlobalTimeWrappedHourly * 6.2f);
                float aliento = Utils.GetLerpValue(carga, carga + 12f, tiempo, true)
                    * Utils.GetLerpValue(carga + laser, carga + laser - 60f, tiempo, true);
                const float radio = 13f;
                VFXCore.Quad(boca, new Color(216, 198, 255) * (0.30f * late * aliento), new Vector2(radio * 3.1f));
                VFXCore.Quad(boca, new Color(246, 238, 255) * (0.55f * late * aliento), new Vector2(radio * 1.8f));
                VFXCore.Quad(boca, new Color(255, 252, 255) * (0.85f * late * aliento), new Vector2(radio));
                float lateP = 0.78f + 0.22f * MathF.Sin(Main.GlobalTimeWrappedHourly * 8.6f);
                const float punto = 2.2f;
                VFXCore.Quad(boca, new Color(236, 228, 255) * (0.60f * lateP * aliento), new Vector2(punto * 8.0f, punto * 1.15f));
                VFXCore.Quad(boca, new Color(236, 228, 255) * (0.60f * lateP * aliento), new Vector2(punto * 1.15f, punto * 8.0f));
                VFXCore.Quad(boca, new Color(255, 253, 255) * (0.95f * lateP * aliento), new Vector2(punto));
            }

            /// <summary>LOS RELÁMPAGOS DEL CONDUCTO: arcos cortos que trepan a
            /// lo largo del haz, dentro de su ancho real, re-germinando cada
            /// tres ticks.</summary>
            private static void RelampagosDelConducto(PerfilDeHaz perfil)
            {
                for (int k = 0; k < perfil.Relampagos; k++)
                {
                    int semilla = (int)(_reloj / 3f) * 131 + k * 977 + 13;
                    float u0 = VFXCore.Hash01(semilla, 3, 5) * 0.72f;
                    float largo = 0.10f + 0.16f * VFXCore.Hash01(semilla, 7, 11);
                    int n = _arco.Length;
                    for (int i = 0; i < n; i++)
                    {
                        float u = MathHelper.Clamp(u0 + largo * i / (n - 1f), 0f, 1f);
                        int idx = (int)(u * (Puntos - 1));
                        Vector2 perp = _rotas[idx].ToRotationVector2().RotatedBy(MathHelper.PiOver2);
                        float semi = MathF.Min(AnchoDe(perfil, u, _tiempo, _tamaño, _fin) * 0.20f, 44f);
                        float borde = (i == 0 || i == n - 1) ? 0.15f : 1f;
                        float j = (VFXCore.Hash01(semilla + i * 7, 13, 17) - 0.5f) * 2f * semi * borde;
                        _arco[i] = _puntos[idx] + perp * j;
                    }
                    Color halo = perfil.ColorEn(_reloj - k * 9f);
                    Cintas.Filamento(_arco, 5f, Recursos.Alfa(halo, 0.55f), Color.White, 0.8f,
                        AfiladoDeTormenta.Center, semilla, flick: 2);
                }
            }

            /// <summary>LOS ANILLOS DE ONDA: aros que nacen en la boca y
            /// viajan por el conducto hasta la punta, del ancho del haz en
            /// cada punto.</summary>
            private static void OndasDelConducto(Trazo trazo, PerfilDeHaz perfil, Texture2D anillo)
            {
                float separacion = 260f / MathF.Max(0.05f, perfil.Ondas);
                float largoVisible = perfil.Largo * (0.5f + _activo * 0.5f);
                float avance = Recursos.Frac(_reloj * 9f / separacion) * separacion;
                for (float d = avance; d < largoVisible * 0.88f; d += separacion)
                {
                    float u = d / MathF.Max(1f, largoVisible);
                    int idx = Math.Min(Puntos - 1, (int)(u * (Puntos - 1)));
                    float semi = MathF.Min(AnchoDe(perfil, u, _tiempo, _tamaño, _fin) * 0.9f, 900f);
                    float alfa = 0.55f * _activo * ColaSuave(u);
                    if (alfa <= 0.01f) continue;
                    Vector2 pos = _puntos[idx] - Main.screenPosition;
                    Main.EntitySpriteDraw(anillo, pos, null,
                        Recursos.Alfa(perfil.ColorEn(_reloj - u * perfil.Ciclo), alfa),
                        _rotas[idx], anillo.Size() * 0.5f, VFXCore.RingQuadSize(semi),
                        SpriteEffects.None, 0f);
                }
            }

            // ══════════════════════════════════════════════════════════════
            //  v6.234 — EL FONDO DEL UNIVERSO (el ataque definitivo)
            //
            //  «un nuevo tipo de estela o haz cuyo fondo es igual a las caras
            //  del cubo (universo de fondo y paralaje)»: el cuerpo de este
            //  conducto no es plasma sino UNA VENTANA al espacio de las caras
            //  de las figuras — EspacioDeLasFiguras y EstrellasDeLasFiguras
            //  con SU paralaje (Figuras.GeometriaDelCuboSolar.UvDeVentana: la ventana
            //  queda quieta en el mundo y el haz pasa por delante).
            //
            //  Se pinta con triángulos propios (BasicEffect, como los pintores
            //  de las figuras y las alas del vacío). Tres pasadas: la noche
            //  (multiplicativa), el espacio (la ventana) y las estrellas
            //  (aditivas, con más paralaje: igual que en las caras).
            //
            //  v6.249 — EL UNIVERSO ENTRA EN EL CONO (la carta: «el shader de
            //  universo debe cubrir todo el cono del ataque, y el ataque debe
            //  usar ese shader como textura; quita el color del ataque y deja
            //  su contorno; en el espacio que queda es donde debe estar el
            //  shader, que usa el contorno del ataque de ira, sus texturas y
            //  su forma»). Hasta la v6.238 la ventana vivía SOLO en dos bandas
            //  al borde del plasma (la carta de entonces). Ahora:
            //
            //  · EL COLOR SE QUITA: con el universo disponible no se pinta
            //    ninguna de las capas de luz de la Ira (bruma, resplandores,
            //    plasma, alma, núcleo y perlin). El perfil las conserva: son
            //    el respaldo si las texturas del universo no cargan.
            //  · LA VENTANA CUBRE EL CONO ENTERO: cuatro estaciones por
            //    sección — el borde exterior de cada lado (fuerza 0, donde
            //    muere la falda) y EL FILO de cada lado (fuerza 1), el mismo
            //    filo donde se apagaba la textura del plasma.
            //  · EL CONTORNO SE QUEDA: los dos filos se pintan encima con la
            //    MISMA rampa gaussiana, el mismo velo de perlin y la misma
            //    paleta viajera de la Ira (CapaDelContorno) — sus texturas y
            //    su forma, sin un solo rectángulo.
            // ══════════════════════════════════════════════════════════════
            private static BasicEffect _efectoDelUniverso;
            private static VertexPositionColorTexture[] _verticesDelUniverso;
            private static Vector2[] _posicionesDelUniverso;
            private static byte[] _alfasDelUniverso;
            private static short[] _indicesDelUniverso;
            private static Texture2D _espacioDelUniverso;
            private static Texture2D _estrellasDelUniverso;
            private static int _intentosDelUniverso;

            /// <summary>Una sección de la ventana cada 6 puntos de la polilínea
            /// (251 secciones: 1004 vértices y 1500 triángulos por pasada).</summary>
            private const int SaltoDelUniverso = 6;
            private const int SeccionesDelUniverso = Puntos / SaltoDelUniverso + 1;

            // ────────────────────────────────────────────────────────────────
            //  v6.238 — LA VENTANA, MEDIDA SOBRE EL CUERPO (vigente en la
            //  v6.249 para el filo)
            //
            //  La carta de entonces: «el shader de universo está demasiado
            //  abierto y no está justamente en los bordes de la textura del
            //  ataque de ira […]; por lo tanto debes remodelar el ataque de
            //  ira por completo». Dos cuentas, ambas sobre el MISMO cuerpo:
            //
            //  · DÓNDE ESTÁ EL BORDE DE LA TEXTURA. El plasma NO llega al borde
            //    de su tira: el shader de la casa lo comprime K = 1,8 veces
            //    hacia el eje, y el cuerpo visible se apaga a 1/K — el 55,6 %
            //    — del semiancho, lo mismo arriba que abajo. Allí está EL FILO,
            //    y allí nace hoy el contorno de la Ira.
            //  · CÓMO SE ABRE CADA VÉRTICE. Con la misma cuenta que abre la
            //    tira del cuerpo — el punto de la polilínea, más su rotación
            //    menos un cuarto de vuelta por el ancho real — y llegando a
            //    pantalla por la MISMA matriz (<see cref="TransformacionAlPantalla"/>).
            //    No hay dos dibujos que hacer casar: hay uno, medido dos veces.
            // ────────────────────────────────────────────────────────────────

            /// <summary>v6.238 — LA MATRIZ CON LA QUE EL PLASMA LLEGA A PANTALLA
            /// (la matriz normalizada de la cámara: la tira entra en píxeles de
            /// pantalla y sale en coordenadas de recorte). El contorno de
            /// universo usa ESTA y solo esta: lo que se pinta con ella cae
            /// sobre el cuerpo píxel a píxel.</summary>
            internal static Matrix TransformacionAlPantalla => Main.GameViewMatrix.NormalizedTransformationmatrix;

            /// <summary>LA CONSTANTE DEL PLASMA: cuántas veces comprime el
            /// shader de la casa la textura hacia el eje. Es la misma K del
            /// shader compilado (el arnés la releé del binario).</summary>
            internal const float KDelPlasma = 1.8f;

            /// <summary>EL FILO DEL CUERPO: la fracción del semiancho donde
            /// la textura de la Ira se apaga — su borde visible. Allí, y solo
            /// allí, el contorno pone su fuerza máxima.</summary>
            internal const float FiloDelCuerpo = 1f / KDelPlasma;   // 0,5556

            /// <summary>DÓNDE MUERE LA VENTANA, en fracción del semiancho: la
            /// falda exterior (75 %), donde el plasma de la Ira ya no era más
            /// que una reverberación. Entre el filo (55,6 %) y aquí la ventana
            /// se funde a cero — por fuera del contorno no hay universo.</summary>
            internal const float MuereLaBanda = 0.75f;

            /// <summary>v6.249 — CUATRO ESTACIONES POR SECCIÓN: el borde
            /// exterior de un lado · EL FILO de ese lado · EL FILO del otro ·
            /// el borde exterior del otro. Entre los dos filos (las tres
            /// franjas, SIN huecos) la ventana cubre el cono entero.</summary>
            internal const int EstacionesDelUniverso = 4;

            /// <summary>v6.249 — La fracción del semiancho en que vive la
            /// estación <paramref name="estacion"/> (de la 0 a la 3): −0,75 ·
            /// −filo · +filo · +0,75.</summary>
            internal static float EstacionDelUniverso(int estacion)
            {
                switch (estacion)
                {
                    case 0: return -MuereLaBanda;
                    case 1: return -FiloDelCuerpo;
                    case 2: return FiloDelCuerpo;
                    default: return MuereLaBanda;
                }
            }

            /// <summary>v6.249 — La fuerza (0 a 1) de la estación: plena en
            /// los dos filos (todo el cono por dentro queda cubierto) y nula
            /// en los dos bordes exteriores.</summary>
            internal static float FuerzaDelUniverso(int estacion)
                => estacion == 1 || estacion == 2 ? 1f : 0f;

            /// <summary>LA NOCHE de la ventana (v6.249: más oscura, porque ya
            /// no tiene el plasma dorado debajo): a cuánto baja lo que tiene
            /// debajo en su eje (mezcla multiplicativa — violeta casi negro:
            /// el mundo se transparenta apenas y las estrellas se leen).</summary>
            private static readonly Color NocheDelUniverso = new Color(0.14f, 0.11f, 0.22f, 1f);

            /// <summary>LA MEZCLA MULTIPLICATIVA: lo dibujado multiplica lo que
            /// ya estaba (blanco no cambia nada; un tinte oscuro lo apaga).</summary>
            private static readonly BlendState MultiplicarElUniverso = new BlendState
            {
                ColorSourceBlend = Blend.DestinationColor,
                ColorDestinationBlend = Blend.Zero,
                AlphaSourceBlend = Blend.Zero,
                AlphaDestinationBlend = Blend.One,
            };

            private static bool CargarElUniverso()
            {
                if (_espacioDelUniverso != null && _estrellasDelUniverso != null
                    && !_espacioDelUniverso.IsDisposed && !_estrellasDelUniverso.IsDisposed) return true;
                if (_intentosDelUniverso >= 3) return false;
                _intentosDelUniverso++;
                try
                {
                    _espacioDelUniverso = ModContent.Request<Texture2D>(
                        "AethonModPrueba/Content/Projectiles/Libreria/EspacioDeLasFiguras", AssetRequestMode.ImmediateLoad).Value;
                    _estrellasDelUniverso = ModContent.Request<Texture2D>(
                        "AethonModPrueba/Content/Projectiles/Libreria/EstrellasDeLasFiguras", AssetRequestMode.ImmediateLoad).Value;
                }
                catch (Exception ex)
                {
                    _espacioDelUniverso = null;
                    _estrellasDelUniverso = null;
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto.Universo.Texturas", ex);
                }
                return _espacioDelUniverso != null && _estrellasDelUniverso != null;
            }

            /// <summary>Suelta los recursos del fondo del universo (al descargar
            /// el mod: un BasicEffect guarda un shader compilado de la tarjeta,
            /// y las texturas dejan de valer).</summary>
            private static void DescargarElUniverso()
            {
                try { _efectoDelUniverso?.Dispose(); }
                catch (Exception ex)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto.Universo.Descargar", ex); }
                _efectoDelUniverso = null;
                _verticesDelUniverso = null;
                _posicionesDelUniverso = null;
                _alfasDelUniverso = null;
                _indicesDelUniverso = null;
                _espacioDelUniverso = null;
                _estrellasDelUniverso = null;
                _intentosDelUniverso = 0;
            }

            /// <summary>v6.249 — LA VENTANA DEL UNIVERSO CUBRE EL CONO ENTERO
            /// (la carta: «el shader de universo debe cubrir todo el cono del
            /// ataque, y el ataque debe usar ese shader como textura»): una
            /// sola ventana por sección, del borde exterior de un lado al del
            /// otro, abierta con el mismo vector que abre la tira del plasma;
            /// plena entre los dos filos (<see cref="FiloDelCuerpo"/>) y
            /// fundida a cero sobre la falda. Se dibuja DEBAJO del contorno de
            /// la Ira, que la ciñe. Hasta la v6.238 eran dos bandas al borde
            /// del plasma: el centro del haz seguía siendo de color.</summary>
            private static void CapaUniverso(GraphicsDevice gd, Trazo trazo)
            {
                if (!CargarElUniverso() || _puntos == null) return;
                try
                {
                    if (_verticesDelUniverso == null)
                    {
                        // TRES franjas por tramo (borde-filo, filo-filo y
                        // filo-borde) y NINGÚN hueco: el cono queda entero
                        const int franjas = EstacionesDelUniverso - 1;
                        int vertices = SeccionesDelUniverso * EstacionesDelUniverso;
                        _verticesDelUniverso = new VertexPositionColorTexture[vertices];
                        _posicionesDelUniverso = new Vector2[vertices];
                        _alfasDelUniverso = new byte[vertices];
                        _indicesDelUniverso = new short[(SeccionesDelUniverso - 1) * franjas * 6];
                        int o = 0;
                        for (int s = 0; s < SeccionesDelUniverso - 1; s++)
                        {
                            int v = s * EstacionesDelUniverso, w = v + EstacionesDelUniverso;
                            for (int k = 0; k < franjas; k++)
                            {
                                // la franja k une las estaciones k y k + 1
                                _indicesDelUniverso[o++] = (short)(v + k);
                                _indicesDelUniverso[o++] = (short)(v + k + 1);
                                _indicesDelUniverso[o++] = (short)(w + k);
                                _indicesDelUniverso[o++] = (short)(v + k + 1);
                                _indicesDelUniverso[o++] = (short)(w + k + 1);
                                _indicesDelUniverso[o++] = (short)(w + k);
                            }
                        }
                    }
                    if (_efectoDelUniverso == null || _efectoDelUniverso.IsDisposed)
                        _efectoDelUniverso = new BasicEffect(gd)
                        {
                            LightingEnabled = false,
                            VertexColorEnabled = true,
                            TextureEnabled = true,
                        };
                    // LA MISMA TRANSFORMACIÓN DEL CUERPO: la matriz que recibe el
                    // shader del plasma, y ninguna otra (hasta la v6.237 el contorno
                    // viajaba por la matriz de los sprites y una proyección propia)
                    _efectoDelUniverso.World = TransformacionAlPantalla;
                    _efectoDelUniverso.View = Matrix.Identity;
                    _efectoDelUniverso.Projection = Matrix.Identity;

                    // LA GEOMETRÍA DEL FRAME: la ventana de cada sección
                    for (int s = 0; s < SeccionesDelUniverso; s++)
                        PosicionesDeLaSeccion(s, _posicionesDelUniverso, _alfasDelUniverso,
                            s * EstacionesDelUniverso);

                    gd.DepthStencilState = DepthStencilState.None;
                    gd.RasterizerState = RasterizerState.CullNone;
                    gd.SamplerStates[0] = SamplerState.LinearWrap;
                    // LA VENTANA: quieta en el mundo, con la boca del haz por referencia
                    // (la misma cuenta de las caras de las figuras: deriva = mundo / 384)
                    Vector2 centro = trazo.Boca - Main.screenPosition;
                    Vector2 deriva = trazo.Boca / Figuras.GeometriaDelCuboSolar.RecorridoDeLaDeriva;
                    // 1. LA NOCHE del cono entero; 2. la luz del espacio; 3. las
                    //    estrellas (con más paralaje y frenadas: su textura es clara)
                    PintarElUniverso(gd, null, centro, deriva, 1f, MultiplicarElUniverso, NocheDelUniverso, 1f);
                    PintarElUniverso(gd, _espacioDelUniverso, centro, deriva,
                        Figuras.GeometriaDelCuboSolar.LadoDelEspacio, BlendState.Additive, Color.White, 0.9f);
                    PintarElUniverso(gd, _estrellasDelUniverso, centro, deriva * 1.8f,
                        Figuras.GeometriaDelCuboSolar.LadoDeLasEstrellas, BlendState.Additive, Color.White, 0.55f);
                }
                catch (Exception ex)
                {
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Conducto.Universo", ex);
                }
                finally
                {
                    // el conducto de la casa nunca deja cambiados los estados de la tarjeta:
                    // el muestreo de siempre y la mezcla aditiva con la que siguió la pila
                    gd.SamplerStates[0] = SamplerState.LinearClamp;
                    gd.BlendState = BlendState.Additive;
                }
            }

            /// <summary>LOS VÉRTICES DE UNA SECCIÓN DE LA VENTANA: el punto de
            /// la polilínea menos la cámara, más EL MISMO VECTOR QUE ABRE LA
            /// TIRA DEL CUERPO (la rotación del tramo menos un cuarto de
            /// vuelta, por el ancho real del conducto en ese punto) multiplicado
            /// por la fracción de cada estación. La fuerza de cada vértice es la
            /// de su estación por la actividad del haz en ese punto.</summary>
            private static void PosicionesDeLaSeccion(int seccion, Vector2[] posiciones, byte[] alfas, int primera)
            {
                int idx = Math.Min(seccion * SaltoDelUniverso, Puntos - 1);
                float u = idx / (float)(Puntos - 1);
                float ancho = AnchoDe(_perfil, u, _tiempo, _tamaño, _fin);
                float actividad = MathHelper.Clamp(_activo * ColaSuave(u), 0f, 1f);
                Vector2 filo = MathHelper.WrapAngle(_rotas[idx] - MathHelper.PiOver2).ToRotationVector2() * ancho;
                Vector2 p = _puntos[idx] - Main.screenPosition;
                for (int k = 0; k < EstacionesDelUniverso; k++)
                {
                    posiciones[primera + k] = p + filo * EstacionDelUniverso(k);
                    alfas[primera + k] = (byte)(255f * actividad * FuerzaDelUniverso(k));
                }
            }

            /// <summary>v6.249 — LA MEDIDA DE LA VENTANA (para el arnés): las
            /// posiciones de pantalla de sus vértices y su fuerza (0 a 255) tal
            /// y como los pintará <see cref="CapaUniverso"/> con el frame ya
            /// preparado (tras <see cref="PuntoEn"/> o <see cref="Toca"/>).
            /// Devuelve cuántos vértices llenó; 0 si no hay frame que medir.
            /// No toca la tarjeta: solo la cuenta.</summary>
            internal static int MedirElUniverso(Vector2[] posiciones, byte[] alfas)
            {
                if (_puntos == null || _perfil == null || posiciones == null || alfas == null) return 0;
                int secciones = Math.Min(posiciones.Length, alfas.Length) / EstacionesDelUniverso;
                secciones = Math.Min(secciones, SeccionesDelUniverso);
                for (int s = 0; s < secciones; s++)
                    PosicionesDeLaSeccion(s, posiciones, alfas, s * EstacionesDelUniverso);
                return secciones * EstacionesDelUniverso;
            }

            // ────────────────────────────────────────────────────────────────
            //  v6.249 — EL CONTORNO DE LA IRA (la carta: «deja su contorno; el
            //  shader usa el contorno del ataque de ira, sus texturas y su
            //  forma»).
            //
            //  Dos filos, uno a cada lado, en EL MISMO sitio donde se apagaba
            //  la textura del plasma (<see cref="FiloDelCuerpo"/>). Cada filo
            //  es la polilínea del conducto desplazada hasta su borde y vestida
            //  con lo que siempre vistió a la Ira: la rampa gaussiana de la
            //  casa con la paleta que viaja, y encima el velo de perlin. No hay
            //  textura nueva ni rectángulo alguno: la misma tira de siempre,
            //  dos veces, en su sitio.
            // ────────────────────────────────────────────────────────────────

            /// <summary>El semiancho de cada filo, en veces el semiancho del
            /// conducto (la rampa es una campana: su cola se apaga antes de
            /// llegar al eje y de salir de la falda).</summary>
            internal const float GrosorDelFilo = 0.36f;

            /// <summary>La tira de un filo (se reutiliza: nada de reservar memoria
            /// en cada frame).</summary>
            private static readonly Vector2[] _puntosDelFilo = new Vector2[Puntos];

            /// <summary>v6.249 — Dónde está el filo de un lado en el punto i de
            /// la polilínea (coordenadas de mundo): el punto más el vector que
            /// abre la tira del cuerpo por <see cref="FiloDelCuerpo"/>, con su
            /// signo. La leen también los pintores que ciñen algo al contorno.</summary>
            internal static Vector2 PuntoDelFilo(int i, int lado)
            {
                float u = i / (float)(Puntos - 1);
                float ancho = AnchoDe(_perfil, u, _tiempo, _tamaño, _fin);
                return _puntos[i] + MathHelper.WrapAngle(_rotas[i] - MathHelper.PiOver2).ToRotationVector2()
                    * (ancho * FiloDelCuerpo * lado);
            }

            /// <summary>v6.249 — EL COLOR DEL FILO: la paleta de la Ira que
            /// viaja por el conducto, lavada hacia el blanco del alma (el filo
            /// es lo más brillante del ataque: ciñe una ventana oscura).</summary>
            private static Color ColorDelFilo(float progreso)
                => Color.Lerp(_perfil.ColorEn(_reloj - progreso * _perfil.Ciclo), _perfil.Blanco, 0.45f)
                    * (0.95f * _activo) * ColaSuave(progreso);

            /// <summary>v6.249 — LOS DOS FILOS DEL CONTORNO: por cada lado, la
            /// rampa de la casa (la luz del filo) y encima el velo de perlin
            /// (su textura). Se dibujan con el lote aditivo abierto, después de
            /// la ventana del universo.</summary>
            private static void CapaDelContorno(GraphicsDevice gd, Texture2D rampa, PerfilDeHaz perfil)
            {
                Texture2D velo = VeloDePerlin;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    for (int i = 0; i < Puntos; i++) _puntosDelFilo[i] = PuntoDelFilo(i, lado);
                    CapaDelFilo(gd, rampa, GrosorDelFilo, ColorDelFilo);
                    if (velo != null && perfil.AlfaPerlin > 0f)
                        CapaDelFilo(gd, velo, GrosorDelFilo * 1.25f, ColorPerlin);
                }
            }

            /// <summary>Una tira de luz sobre los puntos del filo (la misma
            /// cuenta de <see cref="CapaRampa"/>, sobre la polilínea
            /// desplazada).</summary>
            private static void CapaDelFilo(GraphicsDevice gd, Texture2D rampa, float grosor,
                VertexStrip.StripColorFunction color)
            {
                if (rampa == null || grosor <= 0f) return;
                _kCapa = grosor;
                gd.Textures[0] = rampa;
                Main.pixelShader.CurrentTechnique.Passes[0].Apply();
                _strip.PrepareStripWithProceduralPadding(_puntosDelFilo, _rotas, color, AnchoDeLaCapa,
                    -Main.screenPosition, true);
                _strip.DrawTrail();
            }

            /// <summary>Una pasada del contorno: la misma geometría, la textura
            /// dada (null = solo el color) y SUS UV de ventana (las estrellas
            /// llevan más paralaje). El fundido va por el BRILLO del color de
            /// cada vértice — nunca por su alfa: el efecto básico de esta
            /// biblioteca gráfica no lo entrega a fiable.</summary>
            private static void PintarElUniverso(GraphicsDevice gd, Texture2D textura, Vector2 centro, Vector2 deriva,
                float lado, BlendState mezcla, Color tinte, float escala)
            {
                bool multiplica = mezcla == MultiplicarElUniverso;
                for (int i = 0; i < _verticesDelUniverso.Length; i++)
                {
                    float fuerza = _alfasDelUniverso[i] / 255f * escala;
                    byte r, g, b;
                    if (multiplica)
                    {
                        // de blanco (no cambia nada) al tinte de la noche
                        r = (byte)(255f * MathHelper.Lerp(1f, tinte.R / 255f, fuerza));
                        g = (byte)(255f * MathHelper.Lerp(1f, tinte.G / 255f, fuerza));
                        b = (byte)(255f * MathHelper.Lerp(1f, tinte.B / 255f, fuerza));
                    }
                    else
                    {
                        r = (byte)(tinte.R * fuerza);
                        g = (byte)(tinte.G * fuerza);
                        b = (byte)(tinte.B * fuerza);
                    }
                    _verticesDelUniverso[i] = new VertexPositionColorTexture(
                        new Vector3(_posicionesDelUniverso[i], 0f), new Color(r, g, b, 255),
                        textura == null ? Vector2.Zero
                            : Figuras.GeometriaDelCuboSolar.UvDeVentana(_posicionesDelUniverso[i], centro, deriva, lado));
                }
                _efectoDelUniverso.TextureEnabled = textura != null;
                _efectoDelUniverso.Texture = textura;
                gd.BlendState = mezcla;
                foreach (EffectPass pase in _efectoDelUniverso.CurrentTechnique.Passes)
                {
                    pase.Apply();
                    gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _verticesDelUniverso, 0,
                        _verticesDelUniverso.Length, _indicesDelUniverso, 0, _indicesDelUniverso.Length / 3);
                }
            }

            /// <summary>UNA CAPA DE LUZ: el shader de sprites de siempre con la
            /// rampa gaussiana (0 en el borde, pico al centro) — el borde se
            /// funde en curva por píxel.</summary>
            private static void CapaRampa(GraphicsDevice gd, Texture2D rampa, float grosor, float alfa,
                VertexStrip.StripColorFunction color)
            {
                if (rampa == null || grosor <= 0f || alfa <= 0f) return;
                _kCapa = grosor;
                gd.Textures[0] = rampa;
                Main.pixelShader.CurrentTechnique.Passes[0].Apply();
                _strip.PrepareStripWithProceduralPadding(_puntos, _rotas, color, AnchoDeLaCapa,
                    -Main.screenPosition, true);
                _strip.DrawTrail();
            }

            // ── LOS COLORES DE CADA CAPA (rgb premultiplicado por el alfa) ──
            private static float AnchoDeLaCapa(float progreso)
                => AnchoDe(_perfil, progreso, _tiempo, _tamaño, _fin) * _kCapa;

            /// <summary>El ancho del cuerpo de plasma: el conducto a su ancho
            /// de siempre (el shader lleva su propio realce en los bordes).</summary>
            private static float AnchoDelCuerpo(float progreso)
                => AnchoDe(_perfil, progreso, _tiempo, _tamaño, _fin);

            private static Color ColorBruma(float progreso)
            {
                Color c = _perfil.ColorEn(_reloj - progreso * _perfil.Ciclo);
                // OSCURECIDA — el «negro» del conjuro: la bruma es la sombra luminosa.
                Color sombra = new Color((byte)(c.R * 0.42f), (byte)(c.G * 0.34f), (byte)(c.B * 0.52f));
                return sombra * (_perfil.AlfaBruma * _activo) * ColaSuave(progreso);
            }

            private static Color ColorResplandor(float progreso)
                => _perfil.ColorEn(_reloj - progreso * _perfil.Ciclo)
                    * (_perfil.AlfaResplandor * _activo) * ColaSuave(progreso);

            private static Color ColorResplandor2(float progreso)
                => Color.Lerp(_perfil.ColorEn(_reloj - progreso * _perfil.Ciclo), new Color(255, 246, 255), 0.28f)
                    * (_perfil.AlfaResplandor2 * _activo) * ColaSuave(progreso);

            /// <summary>El color del cuerpo cuando el shader no está (la
            /// paleta viajando al 62 %).</summary>
            private static Color ColorDelRespaldo(float progreso)
                => _perfil.ColorEn(_reloj - progreso * _perfil.Ciclo) * (0.62f * _activo) * ColaSuave(progreso);

            /// <summary>El color del cuerpo del shader: la paleta que viaja a
            /// lo largo, con la cola entregándose al final. v6.236 — si el
            /// perfil trae SU color de plasma (el universo dorado), viaja él.</summary>
            private static Color ColorDelCuerpo(float progreso)
            {
                Color color = _perfil.Plasma ?? _perfil.ColorEn(_reloj - progreso * _perfil.Ciclo);
                color.A = 0;
                return color * _tamaño * ColaSuave(progreso);
            }

            private static Color ColorAlma(float progreso)
                => Color.Lerp(_perfil.Blanco, _perfil.Violeta, 0.42f)
                    * (_perfil.AlfaAlma * _activo) * ColaSuave(progreso);

            private static Color ColorNucleo(float progreso)
                => Color.Lerp(_perfil.NucleoClaro, _perfil.NucleoVioleta, 0.35f)
                    * (_perfil.AlfaNucleo * _activo) * ColaSuave(progreso);

            /// <summary>El color del velo de perlin: la paleta lavada a
            /// blanco-violeta (el ruido se lee como luz que corre).</summary>
            private static Color ColorPerlin(float progreso)
                => Color.Lerp(_perfil.ColorEn(_reloj - progreso * _perfil.Ciclo), new Color(235, 228, 255), 0.55f)
                    * (_perfil.AlfaPerlin * _activo) * ColaSuave(progreso);
        }

        /// <summary>
        /// Trazo — v6.222 — EL ESTADO DE UN HAZ EN UN FRAME: lo que
        /// <see cref="Conducto"/> necesita para dibujar y medir un haz. Lo
        /// rellena el proyectil del haz cada tick con los datos de su conducta.
        /// </summary>
        public sealed class Trazo
        {
            /// <summary>La luz y los efectos del haz.</summary>
            public PerfilDeHaz Perfil = new PerfilDeHaz();

            /// <summary>El punto donde nace el conducto (coordenadas de mundo).</summary>
            public Vector2 Boca;

            /// <summary>Hacia dónde mira el conducto (radianes).</summary>
            public float Rumbo;

            /// <summary>Los ticks de vida del haz.</summary>
            public float Tiempo;

            /// <summary>El reloj del color (avanza un tick por tick).</summary>
            public float Reloj;

            /// <summary>La envolvente de tamaño (0 al nacer, 1 en pleno disparo).</summary>
            public float TamañoReal = 1f;

            /// <summary>Los ticks de carga.</summary>
            public float Carga;

            /// <summary>Los ticks de láser.</summary>
            public float Laser;

            /// <summary>El camino propio del haz (null = conducto recto).</summary>
            public Vector2[] Camino;

            /// <summary>Si la bruma de la boca conoce el círculo del escuadrón.</summary>
            public bool BrumaDeBoca;

            /// <summary>El centro del círculo donde nace la bruma (mundo).</summary>
            public Vector2 CentroDelCirculo;

            /// <summary>El radio del círculo donde nace la bruma (0 = no hay).</summary>
            public float RadioDelCirculo;
        }
    }
}
