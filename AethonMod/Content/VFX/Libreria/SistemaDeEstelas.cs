using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Systems;

namespace AethonMod.Content.VFX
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
    /// </summary>
    public class SistemaDeEstelas : ModSystem
    {
        /// <summary>Las recetas apuntadas, por nombre de clase de proyectil.</summary>
        private static readonly Dictionary<string, Func<int, PinturaDeCinta>> _recetas =
            new Dictionary<string, Func<int, PinturaDeCinta>>();

        /// <summary>Las recetas ya resueltas: tipo de proyectil → receta.</summary>
        private static readonly Dictionary<int, Func<int, PinturaDeCinta>> _porTipo =
            new Dictionary<int, Func<int, PinturaDeCinta>>();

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
                if (!ModContent.TryFind<ModProjectile>("AethonMod", par.Key, out ignorado)) faltan.Add(par.Key);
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

            // v6.224 — EL SET NUEVO DE ARMAS DE ESTELA (la carta: «borralas
            // todas […] y crea un nuevo set de armas, asegurate de usar
            // texturas diferentes siempre usas las mismas»): las veintisiete
            // armas viejas de la librería se retiraron con sus estelas. Las
            // DIEZ nuevas (texturas del proyecto que nadie usaba) llevan cada
            // una su receta y SU color:
            //   el anillo que orbita           — degradada dorada
            //   el dardo del eco               — brillo delgada, azul
            //   el rayo que cae del cielo      — brillo blanca, ancha
            //   el ojo que renace              — tinta violácea
            //   la llama que persigue          — fuego ámbar
            //   la onda que empuja             — barrida celeste
            //   la pesa que oscila             — brillo lavanda
            //   la pluma que marea             — humo lila
            //   la nube de los siete ángulos   — chispas violetas
            //   la nota que rebota             — rayo dorado
            Registrar("VeredictoDelAlbaProyectil", who => Efectos.Recetas.EstelaDegradada(
                new Color(255, 214, 96), new Color(255, 250, 220), 14f));
            Registrar("TruenoDelEcoProyectil", who => Efectos.Recetas.EstelaDeBrilloDelgada(
                new Color(150, 190, 255), 10f));
            Registrar("ColumnaDelCieloProyectil", who => Efectos.Recetas.EstelaDeBrillo(
                new Color(235, 240, 255), 26f));
            Registrar("OjosDelEspejoProyectil", who => Efectos.Recetas.EstelaDeTinta(
                new Color(220, 200, 255), 22f));
            Registrar("VelaDelAlbaProyectil", who => Efectos.Recetas.EstelaDeFuego(
                new Color(255, 226, 150), 16f));
            Registrar("CuernoDeLaMareaProyectil", who => Efectos.Recetas.EstelaBarrida(
                new Color(96, 200, 255), 56f));
            Registrar("RelojDeLasDosLunasProyectil", who => Efectos.Recetas.EstelaDeBrillo(
                new Color(230, 200, 255), 18f));
            Registrar("AbanicoDePlumasProyectil", who => Efectos.Recetas.EstelaDeHumo(
                new Color(210, 170, 255), 28f));
            Registrar("PrismaDeLosSieteAngulosProyectil", who => Efectos.Recetas.EstelaDeChispas(
                new Color(190, 160, 255), 12f));
            Registrar("ArpaDeEstrellasProyectil", who => Efectos.Recetas.EstelaDeRayo(
                new Color(255, 226, 170), 12f));

            // v6.223 — el arma única: la esfera solar del Metrónomo Tardío
            // deja una estela degradada ámbar→blanca (el rastro del sol que
            // viaja dentro de su cubo de caras espaciales).
            Registrar("MetronomoTardioProyectil", who => Efectos.Recetas.EstelaDegradada(
                new Color(255, 170, 60), new Color(255, 244, 200), 24f));

            // v6.224 — LA FLOR DEL RECUERDO CON LA LIBRERÍA (la letra:
            // «con el arma la flor del recuerdo quiero que uses la
            // librería de estelas para mejorarla»). Sus dos proyectiles
            // entran en el registro: la FLOR que florece (la corola entera
            // deja el rastro degradado rosa→blanco del recuerdo mientras
            // cae al punto donde abrirá) y el PÉTALO CORTANTE (la hoja
            // giratoria, una estela de brillo delgada en el rosa de la
            // flor). Las recetas viajan por NOMBRE de clase, como siempre.
            Registrar("FlorQueFloreceProyectil", who => Efectos.Recetas.EstelaDegradada(
                new Color(255, 182, 220), new Color(255, 250, 245), 22f));
            Registrar("PetaloCortanteProyectil", who => Efectos.Recetas.EstelaDeBrilloDelgada(
                new Color(255, 196, 228), 9f));
        }

        public override void PostSetupContent()
        {
            _porTipo.Clear();
            foreach (KeyValuePair<string, Func<int, PinturaDeCinta>> par in _recetas)
            {
                ModProjectile contenido;
                if (!ModContent.TryFind<ModProjectile>("AethonMod", par.Key, out contenido))
                {
                    // la clase cambió de nombre o ya no existe: se avisa, no se calla
                    RegistroSistema.Aviso("SistemaDeEstelas",
                        "clase de proyectil sin resolver: " + par.Key);
                    continue;
                }
                if (contenido.Type > ProjectileID.Count) _porTipo[contenido.Type] = par.Value;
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
                for (int k = 0; k < _orden.Count; k++)
                {
                    EstelaPintada estela;
                    if (!_estelas.TryGetValue(_orden[k], out estela)) continue;
                    if (estela.Dibujar(pantalla, tiempo)) _pintadas++;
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
            // El cubo 3D del Metrónomo Tardío guarda un BasicEffect (un shader del dispositivo): hay que devolverlo al descargar.
            global::AethonMod.Content.Projectiles.Libreria.RenderizadorDelCuboTardio.Descargar();
        }
    }
}
