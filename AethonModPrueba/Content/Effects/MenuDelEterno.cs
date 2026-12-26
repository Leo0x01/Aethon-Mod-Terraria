using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.IO;
using Terraria.ModLoader;
using AethonModPrueba.Content.Globals;
using AethonModPrueba.Content.Players;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Effects
{
    // ======================================================================
    //  MenuDelEterno — v6.250 — EL CUERPO DEL DIOS PROYECTADO EN EL MENÚ.
    //
    //  LA LETRA: «a mayor nivel de despertar del grimorio del eterno del
    //  jugador la pantalla del menú y fondo del mismo cambian, haciendo que
    //  el bioma usado para el mundo interior se proyecte en el menú con sus
    //  diversas sombras de la página de fondo; aquí sí sería 1 sombra de la
    //  página por cada 10 niveles de despertar y una sombra extra por cada
    //  jefe devorado del jugador; en este caso siempre se tomará las
    //  estadísticas de los personajes que posean el grimorio del eterno; el
    //  total máximo de sombras de la página de fondo siempre será 33».
    //
    //  CÓMO SE LEE:
    //    · ES AUTOMÁTICO. No es un «tema» que haya que elegir en la lista
    //      de menús de mods (un ModMenu sólo aparece si el jugador lo
    //      selecciona a mano): el fondo del menú de SIEMPRE es ahora el
    //      paisaje del mundo interior — la página del cuerpo del dios, sus
    //      tres capas de sombras, las motas de tinta, los recuerdos del
    //      libro, las brumas de paralaje y el abrazo del eclipse.
    //    · LA REGLA DEL MENÚ (CieloInteriorEterno.SombrasDelMenu): UNA sombra
    //      por cada 10 niveles de despertar completos MÁS UNA por cada jefe
    //      devorado (cada tipo cuenta una vez). El mundo interior conserva
    //      su regla de siempre (una por cada 20: SombrasDelDespertar) —
    //      «aquí SÍ sería 1 sombra … por cada 10».
    //    · DE QUIÉN: en el menú no hay jugador local. Se leen LOS PERSONAJES
    //      GUARDADOS que posean el grimorio del eterno (en la mano o en el
    //      inventario: la regla del grimorio activo del juego) y se combinan
    //      sus estadísticas: el DESPERTAR más alto entre ellos y la UNIÓN de
    //      sus jefes devorados. Quien no posee el grimorio no cuenta.
    //    · EL TECHO: 33 sombras, como en el mundo interior.
    //    · Sin ningún personaje con el grimorio, el paisaje sale en su mínimo
    //      (una sombra): el menú ya es el cuerpo del dios.
    //
//  CÓMO SE PINTA (el camino comprobado en el IL del tModLoader): Main.DoDraw
//  abre el lote del menú (Deferred · AlphaBlend · LinearClamp · None ·
//  Main.Rasterizer · Main.UIScaleMatrix) y llama a Main.DrawMenu; ahí se
//  dibujan el logo, los botones y los textos. Un gancho de PREFIJO sobre
//  Main.DrawMenu pinta el telón ANTES de todo eso: cierra el lote de
//  vanilla, pinta con sus propios lotes EN LA MATRIZ DE LA INTERFAZ
//  (Main.UIScaleMatrix — la misma del lote del menú: la pantalla lógica del
//  menú es la ventana dividida por UIScale, y esa matriz la vuelve a poner
//  entera) y devuelve el lote ABIERTO con esa misma matriz — el contrato de
//  lote del cielo del mundo interior. v6.251: pintar aquí con otra matriz
//  (la Identity de las primeras versiones) dejaba el telón en un CUADRADO
//  anclado arriba a la izquierda, con el panorama y el sol y la luna de
//  Terraria asomando alrededor.
    //
    //  EL TELÓN ES EL MISMO (CieloInteriorEterno.PintarElTelon): ni una línea
    //  de dibujo duplicada — el menú sólo cambia el marco (su cámara lenta,
    //  la población de los personajes guardados y el disco del eclipse, que
    //  en el mundo interior pone vanilla).
    // ======================================================================

    /// <summary>Las estadísticas de UN personaje guardado, tal y como las
    /// lee el juego: si posee el grimorio del eterno, el despertar de su
    /// grimorio activo y los jefes que ha devorado (cada tipo una vez).</summary>
    internal sealed class EstadisticaDelGrimorio
    {
        public bool PoseeElGrimorio;
        public int Despertar;
        public int[] Jefes = Array.Empty<int>();
    }

    /// <summary>Lo que el menú pinta: el despertar más alto y los jefes
    /// devorados de TODOS los personajes guardados que poseen el grimorio.</summary>
    internal sealed class EstadisticasDelMenu
    {
        /// <summary>El despertar más alto entre los personajes con grimorio.</summary>
        public int Despertar;

        /// <summary>La unión de los jefes devorados (cada tipo una vez, en el
        /// orden de la primera aparición).</summary>
        public int[] Jefes = Array.Empty<int>();

        /// <summary>Cuántos personajes guardados poseen el grimorio.</summary>
        public int PersonajesConGrimorio;

        /// <summary>Las sombras que esta estadística pone en el telón del menú.</summary>
        public int Sombras => CieloInteriorEterno.SombrasDelMenu(Despertar, Jefes.Length);
    }

    // ======================================================================
    //  EL LECTOR DE LOS PERSONAJES GUARDADOS
    // ======================================================================
    public static class GrimoriosGuardados
    {
        private sealed class Entrada
        {
            public string Ruta = "";
            public bool Nube;
            /// <summary>El sello del archivo (fecha de escritura y tamaño):
            /// si cambia, el personaje se vuelve a leer.</summary>
            public long Sello;
            public bool Leida;
            public EstadisticaDelGrimorio Datos = new EstadisticaDelGrimorio();
        }

        private static readonly List<Entrada> _entradas = new List<Entrada>();
        private static readonly EstadisticasDelMenu _combinadas = new EstadisticasDelMenu();
        private static readonly List<KeyValuePair<string, bool>> _rutas = new List<KeyValuePair<string, bool>>();
        private static uint _tickDelListado = uint.MaxValue;

        // ── LA PUERTA DE LA CARGA (versión de prueba 0.6.253) ─────────────
        //  EL REGISTRO DEL JUGADOR (client.log del 25/12/2026): seis
        //  «Excepción silenciosa» seguidas mientras los mods cargaban —
        //  IndexOutOfRange en Item.SetDefaults, KeyNotFound en
        //  UnloadedGlobalItem y un nulo en Main.LoadItem — y todas nacían
        //  aquí. El menú se dibuja EN PARALELO a la carga (tModLoader carga
        //  los mods en otro hilo y el principal sigue pintando), y este
        //  lector intentaba abrir los personajes guardados antes de que los
        //  objetos de los mods existieran. El catch de siempre las recogía
        //  (el juego nunca se cayó), pero tModLoader registra toda excepción
        //  que se lanza, y encima el personaje quedaba marcado como leído
        //  SIN datos: el menú pintaba el mínimo hasta salir de un mundo.
        //  LA CURA: no abrir ningún personaje hasta que termine la carga.
        //  tModLoader no ofrece ninguna señal pública de «carga terminada»
        //  (ni ModContent ni ModLoader traen una, visto en su código); la
        //  que hay es el campo interno ModLoader.isLoading, verdadero desde
        //  el arranque de ModLoader.Load hasta su finally, ya con el
        //  contenido entero montado. Se lee por reflexión, cacheado una sola
        //  vez — la misma clase de sonda que la casa usa para el lote del
        //  SpriteBatch. Si un tModLoader futuro cambia el nombre del campo,
        //  manda la red de la casa (_contenidoPreparado): la puerta no se
        //  abre hasta el PostSetupRecipes del sistema, el ÚLTIMO enganche de
        //  los mods en toda la carga (tModLoader lo llama después de
        //  ItemLoader.FinishSetup, que es donde se montan los datos que
        //  guardan los objetos de los mods, y después de las recetas).

        /// <summary>El campo interno «isLoading» de tModLoader (null si este
        /// tModLoader no lo tiene con ese nombre).</summary>
        private static System.Reflection.FieldInfo _sondaDeCarga;
        private static bool _sondaBuscada;

        /// <summary>La red de la casa: el PostSetupRecipes del sistema ya
        /// corrió (la carga entera de los mods terminó). La sonda de
        /// tModLoader manda; esto sólo cuenta si un tModLoader futuro no
        /// trae el campo que ella mira.</summary>
        private static volatile bool _contenidoPreparado;

        /// <summary>¿Encontró la sonda el campo de tModLoader? El arnés de la
        /// versión de prueba lo exige: sin él mandaría la red de la casa.</summary>
        internal static bool SondaDeCargaEncontrada => _sondaDeCarga != null;

        /// <summary>La red de la casa: la llama el PostSetupRecipes del
        /// sistema del menú.</summary>
        internal static void ContenidoPreparado() { _contenidoPreparado = true; }

        /// <summary>Se apaga todo (el sistema se descarga): la puerta vuelve
        /// a empezar.</summary>
        internal static void ReiniciarLaPuertaDeCarga()
        {
            _contenidoPreparado = false;
            _sondaBuscada = false;
            _sondaDeCarga = null;
        }

        /// <summary>¿Los mods se están cargando todavía? Mientras tanto un
        /// personaje guardado no se puede abrir: sus objetos de otros mods
        /// aún no existen. La sonda es el campo interno de tModLoader; si
        /// este tModLoader no lo trae, la red de la casa.</summary>
        internal static bool LosModsEstanCargando()
        {
            try
            {
                if (!_sondaBuscada)
                {
                    _sondaBuscada = true;
                    _sondaDeCarga = typeof(ModLoader).GetField("isLoading",
                        System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic
                        | System.Reflection.BindingFlags.Public);
                }
                if (_sondaDeCarga != null)
                    return _sondaDeCarga.GetValue(null) is bool cargando && cargando;
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("MenuDelEterno", exRegistro); }
            return !_contenidoPreparado;
        }

        /// <summary>Las estadísticas combinadas de los personajes guardados
        /// que poseen el grimorio. Lee A LO SUMO UN personaje por llamada
        /// (el resto de la lista queda para los fotogramas siguientes: el
        /// menú nunca se detiene a cargar nada).</summary>
        internal static EstadisticasDelMenu Leer()
        {
            try
            {
                // LA PUERTA DE LA CARGA: mientras los mods se cargan no se
                // lista ni se lee a nadie (los personajes se leen en cuanto
                // la carga termina, y nada queda marcado como leído sin datos)
                if (LosModsEstanCargando()) return _combinadas;
                if (Main.GameUpdateCount != _tickDelListado)
                {
                    _tickDelListado = Main.GameUpdateCount;
                    Relistar();
                }
                LeerUno();
            }
            catch (Exception exRegistro)
            {
                RegistroSistema.Fallo("MenuDelEterno", exRegistro);
            }
            return _combinadas;
        }

        /// <summary>Lo olvida todo (otro mundo, otra partida: los personajes
        /// acaban de guardarse y se leen otra vez).</summary>
        internal static void Olvidar()
        {
            lock (_entradas)
            {
                _entradas.Clear();
            }
            _combinadas.Despertar = 0;
            _combinadas.Jefes = Array.Empty<int>();
            _combinadas.PersonajesConGrimorio = 0;
            _tickDelListado = uint.MaxValue;      // fuerza el listado en la próxima lectura
        }

        /// <summary>CUÁNTOS personajes faltan por leer (el arnés lo
        /// pregunta para saber cuándo está al día).</summary>
        internal static int Pendientes
        {
            get
            {
                lock (_entradas)
                {
                    int n = 0;
                    foreach (Entrada e in _entradas) if (!e.Leida) n++;
                    return n;
                }
            }
        }

        /// <summary>LA LISTA de personajes: la del juego si ya la hizo
        /// (Main.PlayerList, la misma que pinta la selección de personaje)
        /// y, si todavía no, la carpeta de personajes (lo mismo que hace
        /// Main.LoadPlayers). Cada personaje lleva su sello de archivo.</summary>
        private static void Relistar()
        {
            _rutas.Clear();
            try
            {
                if (Main.PlayerList != null)
                {
                    foreach (PlayerFileData archivo in Main.PlayerList)
                    {
                        if (archivo == null || string.IsNullOrEmpty(archivo.Path)) continue;
                        _rutas.Add(new KeyValuePair<string, bool>(archivo.Path, archivo.IsCloudSave));
                    }
                }
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("MenuDelEterno", exRegistro); }

            if (_rutas.Count == 0)
            {
                try
                {
                    string carpeta = Main.PlayerPath;
                    if (!string.IsNullOrEmpty(carpeta) && Directory.Exists(carpeta))
                    {
                        string[] archivos = Directory.GetFiles(carpeta, "*.plr");
                        Array.Sort(archivos, string.CompareOrdinal);
                        foreach (string ruta in archivos)
                            _rutas.Add(new KeyValuePair<string, bool>(ruta, false));
                    }
                }
                catch (Exception exRegistro) { RegistroSistema.Fallo("MenuDelEterno", exRegistro); }
            }

            lock (_entradas)
            {
                // los personajes que ya no existen se van
                bool seFueAlguno = _entradas.RemoveAll(e => !EstaEnLaLista(e.Ruta)) > 0;

                foreach (KeyValuePair<string, bool> par in _rutas)
                {
                    long sello = SelloDe(par.Key, par.Value);
                    Entrada entrada = _entradas.Find(e => string.Equals(e.Ruta, par.Key, StringComparison.Ordinal));
                    if (entrada == null)
                    {
                        entrada = new Entrada { Ruta = par.Key, Nube = par.Value };
                        _entradas.Add(entrada);
                    }
                    if (entrada.Nube != par.Value || entrada.Sello != sello)
                    {
                        entrada.Nube = par.Value;
                        entrada.Sello = sello;
                        entrada.Leida = false;              // archivo nuevo o cambiado: se relee
                    }
                }

                // un personaje que se fue se descuenta EN EL MOMENTO: la combinación
                // sólo se recalcula al leer uno, y si nadie más cambia, su despertar
                // y sus jefes seguirían pintando en el menú (el banco lo cazó)
                if (seFueAlguno) Combinar();
            }
        }

        private static bool EstaEnLaLista(string ruta)
        {
            foreach (KeyValuePair<string, bool> par in _rutas)
                if (string.Equals(par.Key, ruta, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>El sello de un archivo de personaje: fecha de última
        /// escritura y tamaño. Los de la nube no se sellan (se leen una vez
        /// por lista: el juego los sincroniza antes de mostrarlos).</summary>
        private static long SelloDe(string ruta, bool nube)
        {
            if (nube) return 0;
            try
            {
                var info = new FileInfo(ruta);
                return info.LastWriteTimeUtc.Ticks ^ (info.Length << 20);
            }
            catch { return 0; }
        }

        /// <summary>Lee UN personaje de los que faltan y combina sus datos.</summary>
        private static void LeerUno()
        {
            Entrada pendiente = null;
            lock (_entradas)
            {
                foreach (Entrada e in _entradas)
                {
                    if (e.Leida) continue;
                    e.Leida = true;                        // se intenta UNA vez por sello
                    pendiente = e;
                    break;
                }
            }
            if (pendiente == null) return;

            pendiente.Datos = LeerElPersonaje(pendiente.Ruta, pendiente.Nube);
            Combinar();
        }

        /// <summary>Combina lo leído: el despertar más alto y la unión de los
        /// jefes devorados de los personajes que poseen el grimorio.</summary>
        private static void Combinar()
        {
            EstadisticasDelMenu suma;
            lock (_entradas)
            {
                suma = Combinar(_entradas.ConvertAll(e => e.Datos));
            }
            _combinadas.Despertar = suma.Despertar;
            _combinadas.Jefes = suma.Jefes;
            _combinadas.PersonajesConGrimorio = suma.PersonajesConGrimorio;
        }

        /// <summary>LEE UN PERSONAJE por el camino del juego: el mismo con el
        /// que la selección de personaje carga sus datos (Player.LoadPlayer).
        /// Devuelve un personaje nuevo, ya montado; el juego no se entera.</summary>
        internal static EstadisticaDelGrimorio LeerElPersonaje(string ruta, bool nube)
        {
            var vacio = new EstadisticaDelGrimorio();
            try
            {
                if (string.IsNullOrEmpty(ruta)) return vacio;
                if (!nube && !File.Exists(ruta)) return vacio;
                PlayerFileData datos = Player.LoadPlayer(ruta, nube);
                return LeerEstadisticas(datos?.Player);
            }
            catch (Exception exRegistro)
            {
                RegistroSistema.Fallo("MenuDelEterno", exRegistro);
            }
            return vacio;
        }

        /// <summary>Las estadísticas de UN jugador ya montado. Función pura:
        /// el arnés la comprueba con un jugador de mentira. La regla del
        /// grimorio activo (AlmaEternoGlobalItem.Activo) exige un jugador
        /// «vivo»: el jugador leído se activa un instante y se devuelve como
        /// estaba.</summary>
        internal static EstadisticaDelGrimorio LeerEstadisticas(Player p)
        {
            var leido = new EstadisticaDelGrimorio();
            if (p == null) return leido;
            bool activoDeAntes = p.active;
            try
            {
                p.active = true;
                Item libro = AlmaEternoGlobalItem.Activo(p);
                if (libro == null || libro.type <= Terraria.ID.ItemID.None) return leido;
                leido.PoseeElGrimorio = true;
                leido.Despertar = AlmaEternoGlobalItem.NivelDe(libro);
                JugadorDeFragmentos fragmentos = p.GetModPlayer<JugadorDeFragmentos>();
                if (fragmentos?.JefesDevorados != null)
                {
                    var vistos = new HashSet<int>();
                    var jefes = new List<int>();
                    foreach (int tipo in fragmentos.JefesDevorados)
                        if (tipo > 0 && vistos.Add(tipo)) jefes.Add(tipo);
                    leido.Jefes = jefes.ToArray();
                }
            }
            catch (Exception exRegistro)
            {
                RegistroSistema.Fallo("MenuDelEterno", exRegistro);
            }
            finally { p.active = activoDeAntes; }
            return leido;
        }

        /// <summary>LA COMBINACIÓN (función pura): sólo cuentan los
        /// personajes que poseen el grimorio; el despertar es el MÁS ALTO y
        /// los jefes devorados, la UNIÓN (cada tipo una vez).</summary>
        internal static EstadisticasDelMenu Combinar(IEnumerable<EstadisticaDelGrimorio> personajes)
        {
            var suma = new EstadisticasDelMenu();
            if (personajes == null) return suma;
            var vistos = new HashSet<int>();
            var jefes = new List<int>();
            foreach (EstadisticaDelGrimorio e in personajes)
            {
                if (e == null || !e.PoseeElGrimorio) continue;
                suma.PersonajesConGrimorio++;
                if (e.Despertar > suma.Despertar) suma.Despertar = e.Despertar;
                if (e.Jefes == null) continue;
                foreach (int tipo in e.Jefes)
                    if (tipo > 0 && vistos.Add(tipo)) jefes.Add(tipo);
            }
            suma.Jefes = jefes.ToArray();
            return suma;
        }
    }

    // ======================================================================
    //  EL SISTEMA — el gancho que pinta el telón bajo el menú
    // ======================================================================
    public class MenuDelEternoSistema : ModSystem
    {
        /// <summary>El nacimiento del telón (fotogramas del fundido).</summary>
        private const int FotogramasDelFundido = 90;

        /// <summary>Fallos seguidos del pintado a partir de los que el menú
        /// se queda con el fondo de vanilla (nunca un menú roto).</summary>
        private const int FallosParaDesistir = 30;

        /// <summary>La cámara lenta del menú: un vaivén de ±1400 px.</summary>
        private const float CamaraDelMenu = 1400f;

        /// <summary>La velocidad del vaivén: 28 vueltas por hora del juego
        /// (el reloj da la vuelta cada 3600 s: 28 vueltas enteras — el
        /// paisaje no da ningún salto a la hora).</summary>
        private const float VueltasPorHora = 28f;

        /// <summary>El viento suave y fijo de las brumas del menú (en el
        /// menú no hay clima: sin él la niebla estaría quieta).</summary>
        private const float VientoDelMenu = 0.22f;

        /// <summary>La opacidad del telón (nace fundido sobre el fondo de vanilla).</summary>
        private static float _alfa;

        private static int _fallosSeguidos;

        /// <summary>El telón en el fondo del menú está desactivado para esta
        /// sesión (el arnés lo lee).</summary>
        internal static bool Desistio { get; private set; }

        public override void Load()
        {
            // El servidor no dibuja menú; el gancho es de cliente.
            if (Main.dedServ) return;
            Terraria.On_Main.DrawMenu += AntesDelMenu;
        }

        public override void Unload()
        {
            try { Terraria.On_Main.DrawMenu -= AntesDelMenu; } catch { }
            GrimoriosGuardados.Olvidar();
            GrimoriosGuardados.ReiniciarLaPuertaDeCarga();
            _alfa = 0f;
            _fallosSeguidos = 0;
            Desistio = false;
        }

        public override void PostSetupRecipes()
        {
            // LA RED DE LA CASA de la puerta de la carga. Se engancha al
            // último enganche de los mods en toda la carga y no al
            // PostSetupContent a propósito: en este tModLoader los datos que
            // guardan los objetos de los mods se montan en
            // ItemLoader.FinishSetup, DESPUÉS de los PostSetupContent (lo
            // enseñó la sonda del arnés: un personaje guardado en ese
            // momento sale sin el nivel de despertar). Aquí ya están montados
            // y las recetas también. La sonda de tModLoader manda; esto sólo
            // cuenta si un tModLoader futuro no trae el campo que ella mira.
            GrimoriosGuardados.ContenidoPreparado();
        }

        public override void OnWorldUnload()
        {
            // Al salir de un mundo el personaje acaba de guardarse: se lee otra vez.
            GrimoriosGuardados.Olvidar();
        }

        /// <summary>EL GANCHO: antes de que vanilla dibuje el logo, los
        /// botones y los textos del menú, el telón del cuerpo del dios.</summary>
        private static void AntesDelMenu(Terraria.On_Main.orig_DrawMenu orig, Main self, GameTime gameTime)
        {
            PintarElFondo();
            orig(self, gameTime);
        }

        /// <summary>El latido del corazón del menú: la misma onda de siempre
        /// (~5 s; una ola que sube y muere), calculada aquí para no depender
        /// del estado del último mundo jugado.</summary>
        internal static float LatidoDelMenu(float t)
        {
            float fase = (t % 5f) / 5f;
            return MathF.Pow(MathF.Max(0f, MathF.Sin(fase * MathHelper.TwoPi)), 3f);
        }

        /// <summary>La cámara lenta del menú (px): un vaivén suave que
        /// separa las profundidades de las sombras. Continua cuando el reloj
        /// del juego da la vuelta (28 vueltas por hora).</summary>
        internal static float CamaraDe(float t)
            => CamaraDelMenu * MathF.Sin(t * (MathHelper.TwoPi * VueltasPorHora / 3600f));

        private static void PintarElFondo()
        {
            SpriteBatch sb = Main.spriteBatch;
            if (sb == null || Desistio || CieloInteriorEterno.Descargado) return;
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                _alfa = Math.Min(1f, _alfa + 1f / FotogramasDelFundido);

                if (!CieloInteriorEterno.AsegurarTexturas()) return;

                // DE QUIÉN: los personajes guardados que poseen el grimorio
                EstadisticasDelMenu stats = GrimoriosGuardados.Leer();
                RecuerdosDelLibro.Precalentar(stats.Jefes);

                // Las brumas del menú leen un viento suave propio
                float? vientoDeAntes = global::AethonModPrueba.Content.Effects.Bruma.EfectoDeBruma.VientoCongelado;
                try
                {
                    global::AethonModPrueba.Content.Effects.Bruma.EfectoDeBruma.VientoCongelado = VientoDelMenu;

                    // EL MARCO DEL MENÚ: el telón cubre la ventana de borde a
                    // borde y EN LA ESCALA DEL MENÚ. v6.251 — LA MATRIZ DEL MENÚ
                    // ES LA DE LA INTERFAZ (la cura del cuadrado corrido): antes
                    // el telón se pintaba con Matrix.Identity mientras
                    // Main.screenWidth/Height valían el TAMAÑO LÓGICO del menú —
                    // PreDrawMenu acaba de dividirlos por UIScale
                    // (PlayerInput.SetZoom_UI → SetZoom_Scaled(1/UIScale)) y el
                    // lote del menú dibuja con Main.UIScaleMatrix (una escala
                    // pura desde arriba-izquierda: CreateScale(UIScale)). El
                    // telón pintaba sólo el cuadrado lógico (ventana/UIScale) en
                    // la esquina de arriba a la izquierda — el resto seguía siendo
                    // el panorama de Terraria, con su sol y su luna. Con la
                    // matriz de la interfaz el telón ocupa EXACTAMENTE lo que
                    // ocupan el logo y los botones: la ventana entera, alineada.
                    var marco = new CieloInteriorEterno.MarcoDelTelon(
                        Main.screenWidth, Main.screenHeight, CamaraDe(t), t, t,
                        LatidoDelMenu(t), _alfa, Main.UIScaleMatrix, Main.UIScaleMatrix,
                        CieloInteriorEterno.PoblacionDelMenu(stats.Despertar, stats.Jefes),
                        null, stats.Jefes, solDelEclipse: true);
                    CieloInteriorEterno.PintarElTelon(sb, marco);
                }
                finally
                {
                    global::AethonModPrueba.Content.Effects.Bruma.EfectoDeBruma.VientoCongelado = vientoDeAntes;
                }
                _fallosSeguidos = 0;
            }
            catch (Exception exRegistro)
            {
                // Nunca un menú roto: si el telón falla seguido, se retira y
                // el menú se queda con el fondo de siempre. El primer fallo
                // se escribe completo; las repeticiones, sólo al retirarse.
                _fallosSeguidos++;
                if (_fallosSeguidos == 1)
                    RegistroSistema.Fallo("MenuDelEterno", exRegistro);
                else if (_fallosSeguidos == FallosParaDesistir)
                {
                    Desistio = true;
                    RegistroSistema.Fallo("MenuDelEterno", new InvalidOperationException(
                        "El telón del menú se retira tras " + _fallosSeguidos + " fallos seguidos: "
                        + exRegistro.Message, exRegistro));
                }
            }
            finally
            {
                // EL LOTE DE VANILLA, COMO ESTABA: abierto con la matriz de la
                // interfaz (Main.DrawMenu dibuja el logo y los botones ahí).
                try
                {
                    if (!VFXCore.LoteAbierto)
                        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                            DepthStencilState.None, Main.Rasterizer, null, Main.UIScaleMatrix);
                }
                catch { }
            }
        }
    }
}
