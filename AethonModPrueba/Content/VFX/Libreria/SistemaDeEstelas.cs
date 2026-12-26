using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// SistemaDeEstelas — v6.220 — EL QUE PINTA LAS ESTELAS DE LOS PROYECTILES.
    ///
    /// La librería se usa así: se apunta cada clase de proyectil con la receta de
    /// su estela (<see cref="Registrar"/>) y este sistema hace el resto en cada
    /// frame del cliente:
    ///
    ///   1. recorre los proyectiles vivos que tienen receta;
    ///   2. apunta el camino de cada uno en su <see cref="EstelaPintada"/>
    ///      (la estela se reinicia sola si el proyectil se teletransporta o si
    ///      la casilla la ocupa otro proyectil);
    ///   3. pinta todas las estelas juntas, detrás de los personajes
    ///      (en <see cref="PostDrawTiles"/>), en un solo lote de primitivas.
    ///
    /// El camino y la pintura de cada estela se pueden consultar desde el
    /// exterior (<see cref="EstelaDe"/>), así que el arnés los comprueba en el
    /// servidor, donde no hay tarjeta gráfica.
    ///
    /// v6.233 — CAPAS Y RUNAS: una clase puede apuntar una estela de varias
    /// pinturas sumadas (<see cref="RegistrarCapas"/>) y pedir que su camino
    /// lleve runas escritas (<see cref="RegistrarRunas"/>). Las capas se apagan
    /// cuando el proyectil se para (<see cref="FuerzaDeLaEstela"/>). Es el
    /// efecto de las tres figuras solares, que ya no sueltan polvo.
    /// </summary>
    public class SistemaDeEstelas : ModSystem
    {
        /// <summary>Las recetas apuntadas, por nombre de clase de proyectil.</summary>
        private static readonly Dictionary<string, Func<int, PinturaDeCinta>> _recetas =
            new Dictionary<string, Func<int, PinturaDeCinta>>();

        /// <summary>Las recetas ya resueltas: tipo de proyectil → receta.</summary>
        private static readonly Dictionary<int, Func<int, PinturaDeCinta>> _porTipo =
            new Dictionary<int, Func<int, PinturaDeCinta>>();

        /// <summary>v6.233 — Las estelas en CAPAS, por nombre de clase: la receta devuelve sus pinturas, de la más ancha a la más fina.</summary>
        private static readonly Dictionary<string, Func<int, PinturaDeCinta[]>> _capas =
            new Dictionary<string, Func<int, PinturaDeCinta[]>>();

        /// <summary>v6.233 — Las capas ya resueltas: tipo de proyectil → pinturas.</summary>
        private static readonly Dictionary<int, PinturaDeCinta[]> _capasPorTipo =
            new Dictionary<int, PinturaDeCinta[]>();

        /// <summary>v6.233 — Las clases cuya estela deja runas escritas en el camino.</summary>
        private static readonly HashSet<string> _conRunas = new HashSet<string>();

        /// <summary>v6.233 — Los tipos cuya estela deja runas (ya resueltos).</summary>
        private static readonly HashSet<int> _tiposConRunas = new HashSet<int>();

        /// <summary>Las estelas vivas: casilla del proyectil → estela.</summary>
        private static readonly Dictionary<int, EstelaPintada> _estelas = new Dictionary<int, EstelaPintada>();

        /// <summary>
        /// Cómo era el proyectil cuando nació su estela: cuántas veces había
        /// nacido un proyectil en su casilla y de qué tipo era.
        /// </summary>
        private struct Cuna
        {
            public int Numero;
            public int Tipo;
        }

        /// <summary>Cuántas veces ha nacido un proyectil en cada casilla (lo cuenta <see cref="AnunciarNacimiento"/>).</summary>
        private static readonly Dictionary<int, int> _nacimientos = new Dictionary<int, int>();

        /// <summary>El nacimiento con el que nació cada estela (cambia si la casilla se reutiliza).</summary>
        private static readonly Dictionary<int, Cuna> _cuna = new Dictionary<int, Cuna>();

        /// <summary>Cuántos nacimientos ha avisado el juego desde que se cargó el mod.</summary>
        private static int _avisos;

        /// <summary>Las estelas empujadas en el frame que corre (las demás se borran).</summary>
        private static readonly HashSet<int> _vistas = new HashSet<int>();

        /// <summary>Los tipos con estela, en el orden en que se pintan (el orden de las casillas).</summary>
        private static readonly List<int> _orden = new List<int>();

        private static bool _preparado;
        private static bool _roto;
        private static int _pintadas;

        /// <summary>Cuántas clases de proyectil tienen receta apuntada.</summary>
        public static int Registradas => _recetas.Count;

        /// <summary>Cuántas de esas clases se encontraron en el contenido (0 antes de PostSetupContent).</summary>
        public static int Resueltas => _porTipo.Count;

        /// <summary>Cuántas estelas vivían en el último frame.</summary>
        public static int Vivas => _estelas.Count;

        /// <summary>Cuántas estelas pintó el último frame con tarjeta gráfica (0 en el servidor).</summary>
        public static int Pintadas => _pintadas;

        /// <summary>True si el sistema está listo para pintar en esta máquina.</summary>
        public static bool Activo => _preparado && !_roto && _porTipo.Count > 0;

        /// <summary>Cuántos nacimientos de proyectiles ha avisado el juego desde que se cargó el mod.</summary>
        public static int Nacimientos => _avisos;

        /// <summary>Cuántas veces ha nacido un proyectil en la casilla «whoAmI» (0 si nunca).</summary>
        public static int NacimientosDe(int whoAmI)
        {
            int n;
            return _nacimientos.TryGetValue(whoAmI, out n) ? n : 0;
        }

        /// <summary>
        /// Avisa de que un proyectil acaba de nacer (lo llama <see cref="NacimientoDeProyectil"/>).
        /// El juego avisa al final de cada nacimiento, pero el proyectil todavía
        /// no conoce su casilla (se la da al actualizarlo por primera vez), así
        /// que aquí se busca la casilla que lo contiene.
        /// </summary>
        public static void AnunciarNacimiento(Projectile pr)
        {
            if (pr == null || Main.projectile == null) return;
            int who = pr.whoAmI;
            if (who < 0 || who >= Main.maxProjectiles || !ReferenceEquals(Main.projectile[who], pr))
            {
                who = -1;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    if (ReferenceEquals(Main.projectile[i], pr)) { who = i; break; }
                }
                if (who < 0) return;
            }
            int n;
            _nacimientos[who] = _nacimientos.TryGetValue(who, out n) ? n + 1 : 1;
            _avisos++;
        }

        /// <summary>
        /// Apunta la receta de una clase de proyectil. «clase» es el nombre de
        /// la clase C# (por ejemplo «LagrimaSolarProyectil»); la receta recibe
        /// la casilla del proyectil y devuelve cómo pintar su estela.
        /// </summary>
        public static void Registrar(string clase, Func<int, PinturaDeCinta> receta)
        {
            if (string.IsNullOrEmpty(clase) || receta == null) return;
            _recetas[clase] = receta;
        }

        /// <summary>
        /// v6.233 — Apunta una estela DE CAPAS: «capas» devuelve las pinturas de la
        /// estela, de la más ancha a la más fina, y se pintan todas sumadas sobre el
        /// mismo camino. La primera capa hace de receta de siempre, así que el resto
        /// del sistema (<see cref="TieneEstela"/>, <see cref="PinturaDe"/>) no cambia.
        /// </summary>
        public static void RegistrarCapas(string clase, Func<int, PinturaDeCinta[]> capas)
        {
            if (string.IsNullOrEmpty(clase) || capas == null) return;
            _capas[clase] = capas;
            Registrar(clase, who =>
            {
                PinturaDeCinta[] pinturas = capas(who);
                return pinturas != null && pinturas.Length > 0 ? pinturas[0] : default(PinturaDeCinta);
            });
        }

        /// <summary>v6.233 — Pide que la estela de la clase lleve runas escritas en su camino.</summary>
        public static void RegistrarRunas(string clase)
        {
            if (string.IsNullOrEmpty(clase)) return;
            _conRunas.Add(clase);
        }

        /// <summary>v6.233 — Las capas de la estela de un tipo, de la más ancha a la más fina (null si su estela no va por capas).</summary>
        public static PinturaDeCinta[] CapasDe(int tipo)
        {
            PinturaDeCinta[] capas;
            return _capasPorTipo.TryGetValue(tipo, out capas) ? capas : null;
        }

        /// <summary>v6.233 — True si la estela del tipo deja runas escritas en su camino.</summary>
        public static bool LlevaRunas(int tipo) => _tiposConRunas.Contains(tipo);

        /// <summary>True si el tipo de proyectil tiene estela pintada.</summary>
        public static bool TieneEstela(int tipo) => _porTipo.ContainsKey(tipo);

        /// <summary>La pintura con la que se dibuja la estela de un tipo (o la pintura vacía si no tiene).</summary>
        public static PinturaDeCinta PinturaDe(int tipo)
        {
            Func<int, PinturaDeCinta> receta;
            return _porTipo.TryGetValue(tipo, out receta) ? receta(int.MinValue) : default(PinturaDeCinta);
        }

        /// <summary>La estela viva del proyectil de la casilla «whoAmI» (null si no tiene o no se ha movido).</summary>
        public static EstelaPintada EstelaDe(int whoAmI)
        {
            EstelaPintada estela;
            return _estelas.TryGetValue(whoAmI, out estela) ? estela : null;
        }

        /// <summary>Los nombres de las clases apuntadas, en orden alfabético.</summary>
        public static string[] ClasesRegistradas()
        {
            string[] nombres = new string[_recetas.Count];
            _recetas.Keys.CopyTo(nombres, 0);
            Array.Sort(nombres, StringComparer.Ordinal);
            return nombres;
        }

        /// <summary>Los nombres de las clases apuntadas que NO se encontraron en el contenido.</summary>
        public static string[] ClasesSinResolver()
        {
            List<string> faltan = new List<string>();
            foreach (KeyValuePair<string, Func<int, PinturaDeCinta>> par in _recetas)
            {
                ModProjectile ignorado;
                if (!ModContent.TryFind<ModProjectile>("AethonModPrueba", par.Key, out ignorado)) faltan.Add(par.Key);
            }
            return faltan.ToArray();
        }

        // ── LAS RECETAS DEL CONTENIDO ──
        // Cada clase de proyectil con su estela. Los colores salen de los que
        // ya usa cada proyectil (la lágrima solar arde naranja, el cometa errante
        // es azul, la palabra cortada deja tinta violeta…).

        public override void Load()
        {
            // los cuerpos de luz
            Registrar("EstrellaGrimorioProyectil", who => Efectos.Recetas.EstelaDegradada(
                new Color(255, 214, 96), new Color(255, 240, 190), 16f));
            Registrar("TormentaDePlasmaProyectil", who => Efectos.Recetas.EstelaDeBrillo(new Color(120, 220, 255), 18f));

            // el fuego y la lava
            Registrar("LagrimaSolarProyectil", who => Efectos.Recetas.EstelaDeFuego(new Color(255, 170, 60), 24f));
            Registrar("MeteoroProyectil", who => Efectos.Recetas.EstelaDeFuego(new Color(255, 120, 30), 34f));
            Registrar("AnguilaSolarProyectil", who => Efectos.Recetas.EstelaDeLava(new Color(255, 140, 40), 26f));

            // los rayos
            Registrar("TruenoPerlinProyectil", who => Efectos.Recetas.EstelaDeRayo(new Color(190, 230, 255), 12f));
            Registrar("RayoRunicoProyectil", who => Efectos.Recetas.EstelaDeRayo(new Color(255, 235, 170), 12f));
            Registrar("VenaTruenoProyectil", who => Efectos.Recetas.EstelaDeRayo(new Color(200, 225, 255), 12f));
            Registrar("HeridaElectricaProyectil", who => Efectos.Recetas.EstelaDeRayo(new Color(170, 200, 255), 12f));

            // los barridos anchos
            Registrar("CometaErranteProyectil", who => Efectos.Recetas.EstelaBarrida(new Color(90, 150, 255), 52f));
            Registrar("CometaEclipseSelladoProyectil", who => Efectos.Recetas.EstelaBarrida(new Color(120, 60, 210), 48f));
            Registrar("TajoAstralProyectil", who => Efectos.Recetas.EstelaBarrida(new Color(230, 220, 255), 56f));

            // la tinta y el humo
            Registrar("PalabraCortadaProyectil", who => Efectos.Recetas.EstelaDeTinta(new Color(126, 62, 200), 20f));
            Registrar("DivisionCuanticaProyectil", who => Efectos.Recetas.EstelaDeHumo(new Color(150, 110, 255), 30f));

            // v6.225 — las diez armas de estela de la v6.224 se retiraron
            // (la carta: «puedes borrar las nuevas armas todas se ven
            // horrible»): sus recetas también. El Cubo Solar y la Flor se
            // quedan.
            // v6.223 — el arma única: la esfera solar del Cubo Solar
            // dejaba una estela degradada ámbar→blanca (el rastro del sol que
            // viajaba dentro de su cubo de caras espaciales).
            // v6.233 — LA ESTELA DE LAS TRES FIGURAS (la carta: «quita todas
            // esas partículas que usan y en su lugar usa el sistema de estelas
            // para mejorar sus efectos»). El ámbar muere con el polvo: cada
            // figura deja CINCO CAPAS en la paleta de la familia (morado → azul →
            // blanco) y las runas del abecedario solar escritas en su camino.
            foreach (string figura in FigurasConEstela)
            {
                RegistrarCapas(figura, who => CapasDeLaFigura());
                RegistrarRunas(figura);
            }

            // v6.224 — LA FLOR DEL RECUERDO CON LA LIBRERÍA (la letra:
            // «con el arma la flor del recuerdo quiero que uses la
            // librería de estelas para mejorarla»). Sus dos proyectiles
        }

        // ── v6.233 — LA ESTELA DE LAS FIGURAS SOLARES ──

        /// <summary>Las clases de las tres figuras solares.</summary>
        public static readonly string[] FigurasConEstela =
            { "CuboSolarProyectil", "DodecaedroSolarProyectil", "IcosaedroSolarProyectil" };

        /// <summary>La rampa de la banda: morado en la cola, azul, y blanco en la punta.</summary>
        public static readonly Color[] BandaDeLaFigura =
        {
            new Color(118, 66, 206), new Color(132, 168, 255), new Color(226, 234, 255),
        };

        /// <summary>La rampa del núcleo: azul claro que acaba en blanco puro.</summary>
        public static readonly Color[] NucleoDeLaFigura = { new Color(150, 185, 255), new Color(255, 255, 255) };

        /// <summary>Runas: píxeles entre glifo y glifo.</summary>
        public const float PasoDeLasRunas = 34f;
        /// <summary>Runas: cuántos píxeles de camino se escriben detrás de la figura.</summary>
        public const float VidaDeLasRunas = 150f;
        /// <summary>La estela sigue entera este número de tics después de que el proyectil se pare.</summary>
        public const uint TicsDeEstelaParada = 8u;
        /// <summary>…y a este número de tics parado ya no se ve.</summary>
        public const uint TicsDeEstelaApagada = 28u;

        private static readonly Color RunaMorada = new Color(198, 150, 255);
        private static readonly Color RunaMoradaClara = new Color(238, 222, 255);

        /// <summary>
        /// Las cinco capas de la estela de una figura: la banda de luz (96 px),
        /// el humo violeta que la envuelve (150), la línea rugosa (34), las
        /// chispas (40) y el núcleo blanco (10), la más fina de todas.
        /// </summary>
        public static PinturaDeCinta[] CapasDeLaFigura()
        {
            return new PinturaDeCinta[]
            {
                Efectos.Recetas.EstelaDeRampa(BandaDeLaFigura, global::AethonModPrueba.Content.VFX.Mascaras.EstelaDeBrillo, 96f),
                Efectos.Recetas.EstelaDeRampa(BandaDeLaFigura, global::AethonModPrueba.Content.VFX.Mascaras.HumoDeEstela, 150f,
                    2f, 0.3f, FundidoEstela.Lineal, 0.55f, true),
                Efectos.Recetas.EstelaDeRampa(BandaDeLaFigura, global::AethonModPrueba.Content.VFX.Mascaras.LineaRugosa, 34f,
                    2f, 0.5f, FundidoEstela.Raiz, 1.1f),
                Efectos.Recetas.EstelaDeRampa(BandaDeLaFigura, global::AethonModPrueba.Content.VFX.Mascaras.Chispa5Continua, 40f,
                    3f, 1.1f, FundidoEstela.Raiz, 0.9f, true),
                Efectos.Recetas.EstelaDeRampa(NucleoDeLaFigura, global::AethonModPrueba.Content.VFX.Mascaras.EstelaDeBrilloDelgada, 10f,
                    1f, 0f, FundidoEstela.Cuadrado, 1.7f),
            };
        }

        /// <summary>
        /// v6.233 — Cuánta estela se pinta: 1 mientras el proyectil avanza y hasta
        /// <see cref="TicsDeEstelaParada"/> tics después de pararse; desde ahí se
        /// apaga en línea recta hasta <see cref="TicsDeEstelaApagada"/> (0 después).
        /// Una estela sin camino no pinta nada.
        /// </summary>
        public static float FuerzaDeLaEstela(EstelaPintada estela, uint tick)
        {
            if (estela == null || estela.Cuenta < 2) return 0f;
            uint parada = tick >= estela.TickDelUltimoAvance ? tick - estela.TickDelUltimoAvance : 0u;
            if (parada <= TicsDeEstelaParada) return 1f;
            if (parada >= TicsDeEstelaApagada) return 0f;
            return 1f - (parada - TicsDeEstelaParada) / (float)(TicsDeEstelaApagada - TicsDeEstelaParada);
        }

        // el respaldo de las runas de un frame (posición, rumbo, glifo y edad)
        private static readonly Vector2[] _posicionesDeRunas = new Vector2[16];
        private static readonly Vector2[] _rumbosDeRunas = new Vector2[16];
        private static readonly int[] _indicesDeRunas = new int[16];
        private static readonly float[] _edadesDeRunas = new float[16];

        /// <summary>
        /// v6.233 — Las runas del camino, SIN dibujar (función pura: el arnés la
        /// comprueba en el servidor). Escribe en «posiciones» dónde va cada glifo y en
        /// «indices» qué glifo del abecedario es, y devuelve cuántas caben. Los glifos
        /// van cada <see cref="PasoDeLasRunas"/> píxeles detrás de la punta, hasta
        /// <see cref="VidaDeLasRunas"/>; su índice sale del odómetro, así que cada
        /// glifo se queda clavado en el mundo mientras la figura avanza.
        /// </summary>
        public static int GlifosDelCamino(EstelaPintada estela, Vector2[] posiciones, int[] indices)
        {
            return GlifosDelCamino(estela, posiciones, indices, null, null);
        }

        private static int GlifosDelCamino(EstelaPintada estela, Vector2[] posiciones, int[] indices,
            Vector2[] rumbos, float[] edades)
        {
            if (estela == null || estela.Cuenta < 2 || posiciones == null || indices == null) return 0;
            int maximo = Math.Min(posiciones.Length, indices.Length);
            float resto = estela.Odometro % PasoDeLasRunas;
            int glifoBase = (int)(estela.Odometro / PasoDeLasRunas);
            int letras = LibreriaDeSigilos.RunasSolares.Length;
            int escritas = 0;
            for (int j = 0; escritas < maximo; j++)
            {
                float distancia = resto + j * PasoDeLasRunas;
                if (distancia > VidaDeLasRunas) break;
                Vector2 posicion, rumbo;
                if (!estela.PuntoAlRetroceso(distancia, out posicion, out rumbo)) break;
                posiciones[escritas] = posicion;
                indices[escritas] = ((glifoBase - j) % letras + letras) % letras;
                if (rumbos != null) rumbos[escritas] = rumbo;
                if (edades != null) edades[escritas] = MathHelper.Clamp(distancia / VidaDeLasRunas, 0f, 1f);
                escritas++;
            }
            return escritas;
        }

        /// <summary>
        /// v6.233 — Pinta las runas del camino de una estela (coordenadas de mundo,
        /// en el lote aditivo de la casa). Alternan el azul y el morado de la familia,
        /// se encogen y se apagan hacia la cola y se dibujan de pie sobre la
        /// dirección de avance (la misma postura de las runas que orbitan).
        /// </summary>
        public static void PintarRunasDelCamino(EstelaPintada estela, float fuerza, float tiempo)
        {
            if (estela == null || fuerza <= 0.01f) return;
            int cuantas = GlifosDelCamino(estela, _posicionesDeRunas, _indicesDeRunas, _rumbosDeRunas, _edadesDeRunas);
            if (cuantas == 0) return;
            VFXCore.Begin();
            for (int j = 0; j < cuantas; j++)
            {
                int indice = _indicesDeRunas[j];
                float edad = _edadesDeRunas[j];
                bool morada = (indice & 1) == 1;
                float brillo = (1f - edad) * (1f - edad) * 0.95f * fuerza;
                LibreriaDeSigilos.Runa(_posicionesDeRunas[j], _rumbosDeRunas[j].ToRotation() + MathHelper.PiOver2,
                    LibreriaDeSigilos.RunasSolares, indice, 1.2f * (1f - 0.4f * edad), tiempo, indice,
                    morada ? RunaMorada : LibreriaDeSigilos.CuerpoAzul,
                    morada ? RunaMoradaClara : LibreriaDeSigilos.PuntaAzul, brillo, true);
            }
            VFXCore.FlushAdditive();
        }

        public override void PostSetupContent()
        {
            _porTipo.Clear();
            foreach (KeyValuePair<string, Func<int, PinturaDeCinta>> par in _recetas)
            {
                ModProjectile contenido;
                if (!ModContent.TryFind<ModProjectile>("AethonModPrueba", par.Key, out contenido))
                {
                    // la clase cambió de nombre o ya no existe: se avisa, no se calla
                    RegistroSistema.Aviso("SistemaDeEstelas",
                        "clase de proyectil sin resolver: " + par.Key);
                    continue;
                }
                if (contenido.Type > ProjectileID.Count) _porTipo[contenido.Type] = par.Value;
            }
            // v6.233 — las capas y las runas se resuelven con las mismas clases
            _capasPorTipo.Clear();
            foreach (KeyValuePair<string, Func<int, PinturaDeCinta[]>> par in _capas)
            {
                ModProjectile contenido;
                if (!ModContent.TryFind<ModProjectile>("AethonModPrueba", par.Key, out contenido)) continue;   // ya avisó el bucle de arriba
                if (contenido.Type > ProjectileID.Count) _capasPorTipo[contenido.Type] = par.Value(int.MinValue);
            }
            _tiposConRunas.Clear();
            foreach (string clase in _conRunas)
            {
                ModProjectile contenido;
                if (ModContent.TryFind<ModProjectile>("AethonModPrueba", clase, out contenido)
                    && contenido.Type > ProjectileID.Count) _tiposConRunas.Add(contenido.Type);
            }
            _preparado = true;
        }

        /// <summary>Al cambiar de mundo todas las estelas se sueltan y el sistema se desbloquea.</summary>
        public override void ClearWorld()
        {
            _estelas.Clear();
            _nacimientos.Clear();
            _cuna.Clear();
            _vistas.Clear();
            _orden.Clear();
            _roto = false;
            _pintadas = 0;
        }

        /// <summary>Empuja el camino de todos los proyectiles con receta (funciona también en el servidor).</summary>
        public static void Actualizar()
        {
            uint tick = Main.GameUpdateCount;
            _vistas.Clear();
            _orden.Clear();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || !_porTipo.ContainsKey(pr.type)) continue;
                // «Projectile.identity» es el número de la casilla y no cambia cuando
                // la casilla se reutiliza; lo que cambia es el número de nacimientos.
                Cuna cuna = new Cuna { Numero = NacimientosDe(i), Tipo = pr.type };
                EstelaPintada estela;
                Cuna conocida;
                if (!_estelas.TryGetValue(i, out estela) || !_cuna.TryGetValue(i, out conocida)
                    || conocida.Numero != cuna.Numero || conocida.Tipo != cuna.Tipo)
                {
                    estela = new EstelaPintada(_porTipo[pr.type](i));
                    _estelas[i] = estela;
                    _cuna[i] = cuna;
                }
                estela.Empujar(pr.Center, tick);
                _vistas.Add(i);
                _orden.Add(i);
            }
            // las estelas cuyos proyectiles ya no existen se borran
            List<int> muertas = null;
            foreach (int who in _estelas.Keys)
            {
                if (_vistas.Contains(who)) continue;
                if (muertas == null) muertas = new List<int>();
                muertas.Add(who);
            }
            if (muertas != null)
            {
                for (int k = 0; k < muertas.Count; k++)
                {
                    _estelas.Remove(muertas[k]);
                    _cuna.Remove(muertas[k]);
                }
            }
        }

        public override void PostDrawTiles()
        {
            if (Main.netMode == NetmodeID.Server || Main.gameMenu || Main.dedServ) return;
            if (!_preparado || _roto) return;
            if (_porTipo.Count == 0) return;
            Actualizar();
            if (_orden.Count == 0) return;
            float tiempo = Main.GameUpdateCount / 60f;
            Vector2 pantalla = Main.screenPosition;
            _pintadas = 0;
            EstelaPintada.AbrirLote();
            try
            {
                uint tick = Main.GameUpdateCount;
                for (int k = 0; k < _orden.Count; k++)
                {
                    EstelaPintada estela;
                    if (!_estelas.TryGetValue(_orden[k], out estela)) continue;
                    int tipo = Main.projectile[_orden[k]].type;
                    PinturaDeCinta[] capas = CapasDe(tipo);
                    bool pinto = false;
                    if (capas == null || capas.Length == 0)
                    {
                        pinto = estela.Dibujar(pantalla, tiempo);
                    }
                    else
                    {
                        // v6.233 — las estelas por capas se apagan cuando el proyectil se para
                        float fuerza = FuerzaDeLaEstela(estela, tick);
                        if (fuerza > 0.01f)
                        {
                            for (int c = 0; c < capas.Length; c++)
                            {
                                PinturaDeCinta pintura = capas[c];
                                pintura.Intensidad *= fuerza;
                                if (estela.DibujarCon(pintura, pantalla, tiempo)) pinto = true;
                            }
                            if (LlevaRunas(tipo)) PintarRunasDelCamino(estela, fuerza, tiempo);
                        }
                    }
                    if (pinto) _pintadas++;
                }
            }
            catch (Exception ex)
            {
                _roto = true;
                RegistroSistema.Fallo("SistemaDeEstelas", ex);
            }
            finally
            {
                EstelaPintada.CerrarLote();
                try { VFXCore.CerrarLoteSiAbierto(); }
                catch (Exception ex) { RegistroSistema.Fallo("SistemaDeEstelas", ex); }
            }
        }

        public override void Unload()
        {
            _recetas.Clear();
            _porTipo.Clear();
            _capas.Clear();
            _capasPorTipo.Clear();
            _conRunas.Clear();
            _tiposConRunas.Clear();
            _estelas.Clear();
            _nacimientos.Clear();
            _cuna.Clear();
            _avisos = 0;
            _vistas.Clear();
            _orden.Clear();
            _preparado = false;
            _roto = false;
            _pintadas = 0;
            EstelaPintada.Descargar();
            Efectos.Mascaras.Descargar();
            // El cubo 3D del Cubo Solar guarda un BasicEffect (un shader del dispositivo): hay que devolverlo al descargar.
            global::AethonModPrueba.Content.Projectiles.Libreria.PintorDelCuboSolar.Descargar();
            // El dodecaedro 3D del Dodecaedro Solar guarda otro: lo mismo.
            global::AethonModPrueba.Content.Projectiles.Libreria.PintorDelDodecaedro.Descargar();
            // v6.233 — y el icosaedro 3D del Icosaedro Solar otro: se le había
            // olvidado devolverlo al descargar el mod.
            global::AethonModPrueba.Content.Projectiles.Libreria.PintorDelIcosaedro.Descargar();
        }
    }
}
