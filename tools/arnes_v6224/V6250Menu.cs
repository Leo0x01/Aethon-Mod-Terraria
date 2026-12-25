// AethonArnes/V6250Menu.cs — EL BANCO DEL MENÚ DE LA v6.250 (solo sandbox; NUNCA se publica).
//
//   modo «menu250»: el telón del menú se alimenta de los personajes guardados
//   que poseen el grimorio del eterno. Un servidor no tiene pantalla ni menú
//   (el gancho del dibujo se engancha sólo en el cliente), así que aquí se
//   mide TODO lo que no es pintar:
//     A) LA REGLA DEL MENÚ, peldaño a peldaño: una sombra por cada 10 niveles
//        de despertar y una por cada jefe devorado, nunca menos de una ni más
//        de 33; y la regla del mundo interior sigue siendo una por cada 20.
//     B) EL REPARTO EN CAPAS de la población del menú (lejos · medio · cerca
//        suman el total en cualquier nivel; los jefes pasan íntegros).
//     C) LA LECTURA de un personaje de mentira: con el grimorio en la mano o
//        en la última casilla del inventario; el despertar recortado a 0…120;
//        los jefes devorados cada tipo una vez y sin el cero; sin grimorio no
//        cuenta; sin jugador no cuenta y no se cae; el jugador vuelve como
//        estaba (inactivo).
//     D) LA COMBINACIÓN de varios personajes: sólo cuentan los que poseen el
//        grimorio; el despertar más alto; la unión de los jefes devorados.
//     E) LOS RELOJES DEL MENÚ: el latido (la misma onda del corazón, entre 0
//        y 1, cada 5 s) y la cámara lenta (un vaivén de ±1400 px, 28 vueltas
//        por hora del juego).
//     F) EL MARCO del telón del menú (el mismo struct del mundo interior: el
//        disco del eclipse puesto por el telón, la bruma en vivo, los
//        recuerdos de los personajes guardados).
//     G) EL CAMINO REAL DE LOS ARCHIVOS: cuatro personajes guardados de
//        verdad en .plr y .tplr (por la rutina de guardado del juego), leídos
//        por el lector del menú uno por lectura; uno que cambia en el disco se
//        vuelve a leer; uno que aparece entra en la cuenta; uno que
//        desaparece se va de ella; y el archivo inexistente o sin ruta no
//        cuenta. Al final, el registro de la casa sin ningún fallo.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.IO;
using Terraria.ModLoader;
using AethonMod.Content.Players;
using AethonMod.Content.Systems;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const BindingFlags M250 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private const BindingFlags E250 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        private const BindingFlags A250 = BindingFlags.NonPublic | BindingFlags.Public;

        private static bool _v250mCerrado;
        private static int _v250mBien, _v250mMal, _v250mTick, _v250mEtapa, _v250mDesde;
        private static string _v250mCarpeta, _v250mRutaAntes, _v250mRutaA, _v250mRutaB;
        private static bool _v250mRutaPrestada;
        private static Player _v250mA, _v250mB;

        // LOS MIEMBROS INTERNOS DEL MOD, por reflexión (el arnés es OTRO mod).
        private static readonly Type Cielo250 = typeof(global::AethonMod.Content.Effects.CieloInteriorEterno);
        private static readonly Type Menu250 = typeof(global::AethonMod.Content.Effects.MenuDelEternoSistema);
        private static readonly Type Lector250 = typeof(global::AethonMod.Content.Effects.GrimoriosGuardados);
        private static readonly Type Una250 = Menu250.Assembly.GetType("AethonMod.Content.Effects.EstadisticaDelGrimorio", true);
        private static readonly Type Varias250 = Menu250.Assembly.GetType("AethonMod.Content.Effects.EstadisticasDelMenu", true);
        private static readonly Type Poblacion250 = Cielo250.GetNestedType("PoblacionDelTelon", A250);
        private static readonly Type Marco250 = Cielo250.GetNestedType("MarcoDelTelon", A250);

        private static void C250m(string que, bool bien, string detalle = "")
        {
            _v250mBien += bien ? 1 : 0;
            _v250mMal += bien ? 0 : 1;
            Registrar("[v6.250] MENU250 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }
        private static void Etapa250m(int etapa) { _v250mEtapa = etapa; _v250mDesde = _v250mTick; }
        private static int T250m() { return _v250mTick - _v250mDesde; }
        private static void Fallar250m(string que, string detalle)
        {
            C250m(que, false, "etapa " + _v250mEtapa + " · t+" + T250m() + " · " + detalle);
            _v250mEtapa = 99;
        }
        /// <summary>El primer fotograma del juego o del mod en la traza (para
        /// no adivinar dónde saltó una excepción).</summary>
        private static string Traza250(Exception ex)
        {
            try
            {
                foreach (System.Diagnostics.StackFrame fotograma in new System.Diagnostics.StackTrace(ex, true).GetFrames())
                {
                    MethodBase metodo = fotograma.GetMethod();
                    if (metodo?.DeclaringType == null || metodo.DeclaringType.Namespace.StartsWith("System")) continue;
                    return "en " + metodo.DeclaringType.Name + "." + metodo.Name
                        + " (" + Path.GetFileName(fotograma.GetFileName()) + ":" + fotograma.GetFileLineNumber() + ")";
                }
            }
            catch { }
            return "";
        }

        private static void Cerrar250m()
        {
            VolverLaRuta250m();
            try { Olvidar250(); } catch { }
            _v250mCerrado = true;
            Registrar("v6.250 · MENU250 · RESUMEN: " + (_v250mBien + _v250mMal) + " comprobaciones · BIEN " + _v250mBien
                + " · MAL " + _v250mMal + " · resultado: " + (_v250mMal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v250mMal == 0 ? 0 : 7);
        }

        private static void PasoMenu250()
        {
            if (_v250mCerrado) return;
            _v250mTick++;
            try { BancoMenu250(); }
            catch (Exception ex)
            {
                // dónde: el primer fotograma del propio arnés (para no adivinar)
                string donde = "";
                Exception real = ex is TargetInvocationException refr && refr.InnerException != null ? refr.InnerException : ex;
                try
                {
                    foreach (System.Diagnostics.StackFrame fotograma in new System.Diagnostics.StackTrace(real, true).GetFrames())
                    {
                        MethodBase metodo = fotograma.GetMethod();
                        if (metodo?.DeclaringType == null || !metodo.DeclaringType.Name.Contains("Arnes")) continue;
                        donde = " · en " + metodo.Name + " (línea " + fotograma.GetFileLineNumber() + ") · " + real.GetType().Name;
                        break;
                    }
                }
                catch { }
                C250m("el banco del menú corre sin caerse", false, ex.GetType().Name + ": " + ex.Message + donde);
                _v250mEtapa = 99;
            }
            if (_v250mEtapa >= 98 || _v250mTick > 60 * 60 * 2) Cerrar250m();
        }

        // ═══ LOS MIEMBROS DEL MOD, POR REFLEXIÓN ═══
        private static int SombrasDeMenu250(int despertar, int jefes)
        {
            return (int)Cielo250.GetMethod("SombrasDelMenu", E250).Invoke(null, new object[] { despertar, jefes });
        }
        private static int SombrasDeMundo250(int despertar, int jefes)
        {
            return (int)Cielo250.GetMethod("SombrasDelDespertar", E250).Invoke(null, new object[] { despertar, jefes });
        }
        private static object PoblacionDeMenu250(int despertar, int[] jefes)
        {
            return Cielo250.GetMethod("PoblacionDelMenu", E250).Invoke(null, new object[] { despertar, jefes });
        }
        private static int EnteroDe250(object o, string campo) { return (int)o.GetType().GetField(campo).GetValue(o); }
        private static object UnaEstadistica250(bool posee, int despertar, int[] jefes)
        {
            object e = Activator.CreateInstance(Una250, true);
            Una250.GetField("PoseeElGrimorio").SetValue(e, posee);
            Una250.GetField("Despertar").SetValue(e, despertar);
            Una250.GetField("Jefes").SetValue(e, jefes);
            return e;
        }
        private static IList Lista250()
        {
            return (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Una250));
        }
        private static object Combinar250(IEnumerable personajes)
        {
            // hay DOS «Combinar» (el de la lista y el interno sin argumentos): se busca por firma
            MethodInfo metodo = Lector250.GetMethod("Combinar", E250, null,
                new[] { typeof(IEnumerable<>).MakeGenericType(Una250) }, null);
            return metodo.Invoke(null, new object[] { personajes });
        }
        private static int SombrasDe250(object varias) { return (int)Varias250.GetProperty("Sombras").GetValue(varias); }
        private static int[] JefesDe250(object leido) { return (int[])Una250.GetField("Jefes").GetValue(leido); }
        private static int[] JefesDeVarias250(object varias) { return (int[])Varias250.GetField("Jefes").GetValue(varias); }
        private static object LeerEstadisticas250(Player p)
        {
            return Lector250.GetMethod("LeerEstadisticas", E250).Invoke(null, new object[] { p });
        }
        private static object LeerElPersonaje250(string ruta)
        {
            return Lector250.GetMethod("LeerElPersonaje", E250).Invoke(null, new object[] { ruta, false });
        }
        private static void Olvidar250() { Lector250.GetMethod("Olvidar", E250).Invoke(null, null); }
        private static object Leer250() { return Lector250.GetMethod("Leer", E250).Invoke(null, null); }
        private static int Pendientes250() { return (int)Lector250.GetProperty("Pendientes", E250).GetValue(null); }
        private static float Latido250(float t) { return (float)Menu250.GetMethod("LatidoDelMenu", E250).Invoke(null, new object[] { t }); }
        private static float Camara250(float t) { return (float)Menu250.GetMethod("CamaraDe", E250).Invoke(null, new object[] { t }); }

        private static string JefesTexto250(int[] jefes)
        {
            return jefes == null ? "nulo" : "[" + string.Join(",", jefes) + "]";
        }
        /// <summary>¿La lista leída trae exactamente esos jefes (cada uno una
        /// vez, en el orden de su primera aparición)?</summary>
        private static bool Mismos250(int[] leidos, params int[] esperados)
        {
            if (leidos == null || leidos.Length != esperados.Length) return false;
            for (int i = 0; i < esperados.Length; i++) if (leidos[i] != esperados[i]) return false;
            return true;
        }

        // ═══ LOS PERSONAJES ═══
        private static Player Personaje250m(string nombre)
        {
            Player p = new Player();
            p.name = nombre;
            p.active = false;
            return p;
        }
        private static void PonerElGrimorio250m(Player p, int casilla, int despertar)
        {
            int eterno = ModContent.ItemType<global::AethonMod.Content.Weapons.GrimorioEterno>();
            p.inventory[casilla] = new Item();
            p.inventory[casilla].SetDefaults(eterno);
            p.inventory[casilla].stack = 1;
            p.inventory[casilla].GetGlobalItem<global::AethonMod.Content.Globals.AlmaEternoGlobalItem>().NivelDespertar = despertar;
        }
        private static void PonerDevorados250m(Player p, params int[] jefes)
        {
            p.GetModPlayer<JugadorDeFragmentos>().JefesDevorados = new List<int>(jefes);
        }
        /// <summary>Guarda el personaje con la rutina del juego que escribe el
        /// archivo (el mismo .plr de vanilla, el .tplr de los mods y el .bak),
        /// en la ruta que se le diga.</summary>
        private static void Guardar250m(Player p, string ruta)
        {
            // OJO: Player.SavePlayer empieza por Main.Achievements.Save(), y en un servidor
            // dedicado los logros no se encienden nunca (los enciende ClientInitialize);
            // su captura llama además a WorldGen.SaveAndQuit, que tumba el servidor. Por eso
            // se usa la rutina interna a la que SavePlayer delega el archivo.
            PlayerFileData archivo = new PlayerFileData(ruta, false);
            // (el constructor no pone los metadatos del archivo: el juego se los da al
            // cargar o al crear el personaje; sin ellos la escritura no tiene sello)
            archivo.Metadata = FileMetadata.FromCurrentSettings(FileType.Player);
            archivo.Player = p;
            MethodInfo guardar = typeof(Player).GetMethod("InternalSavePlayerFile", BindingFlags.NonPublic | BindingFlags.Static);
            if (guardar == null) throw new MissingMethodException("Player.InternalSavePlayerFile");
            try { guardar.Invoke(null, new object[] { archivo }); }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }

        private static void VolverLaRuta250m()
        {
            if (!_v250mRutaPrestada) return;
            Main.PlayerPath = _v250mRutaAntes;
            _v250mRutaPrestada = false;
        }

        private static string Estado250m()
        {
            object leidas = Leer250();
            return "personajes con grimorio " + EnteroDe250(leidas, "PersonajesConGrimorio")
                + " · despertar " + EnteroDe250(leidas, "Despertar")
                + " · jefes " + JefesTexto250(JefesDeVarias250(leidas))
                + " · sombras " + SombrasDe250(leidas) + " · pendientes " + Pendientes250();
        }

        // ═══ EL BANCO ═══
        private static void BancoMenu250()
        {
            switch (_v250mEtapa)
            {
                case 0:   // A) LA REGLA DEL MENÚ
                {
                    bool desistio = (bool)Menu250.GetProperty("Desistio", E250).GetValue(null);
                    C250m("el servidor no tiene menú (el gancho del dibujo es del cliente) y el sistema del menú no ha desistido",
                        Main.dedServ && !desistio, "dedServ " + Main.dedServ + " · desistió " + desistio);
                    // la tabla de la carta: 1 sombra por cada 10 de despertar + 1 por jefe
                    // devorado (la misma cuenta que en el mundo interior, donde 120 sin
                    // jefes son SEIS: allí una por cada 20; aquí una por cada 10 → DOCE, y
                    // cada jefe devorado suma una). Con menos de 10 niveles la cuenta da
                    // cero y el paisaje se queda en su mínimo de UNA sombra.
                    int[,] tabla =
                    {
                        { 0, 0, 1 },      // nunca baja de una
                        { 9, 0, 1 },      // nueve niveles: todavía no cumple los diez
                        { 10, 0, 1 },     // el primer peldaño se cumple (una sombra)
                        { 19, 0, 1 },
                        { 20, 0, 2 },     // dos peldaños
                        { 50, 0, 5 },
                        { 99, 0, 9 },
                        { 100, 0, 10 },
                        { 119, 0, 11 },
                        { 120, 0, 12 },   // el despertar máximo, sin jefes
                        { 120, 4, 16 },
                        { 120, 20, 32 },
                        { 120, 21, 33 },  // el techo
                        { 0, 3, 3 },      // sin despertar, tres jefes devorados
                        { 30, 5, 8 },
                        { -10, 0, 1 },    // lo negativo no resta
                        { -10, -5, 1 },
                        { 200, 0, 12 },   // por encima del máximo cuenta como 120
                    };
                    bool tablaBien = true;
                    string detalle = "";
                    for (int i = 0; i < tabla.GetLength(0); i++)
                    {
                        int sale = SombrasDeMenu250(tabla[i, 0], tabla[i, 1]);
                        if (sale != tabla[i, 2])
                        {
                            tablaBien = false;
                            detalle += " (" + tabla[i, 0] + "," + tabla[i, 1] + ")→" + sale + " y debía " + tabla[i, 2] + ";";
                        }
                    }
                    C250m("la regla del menú: una sombra por cada 10 de despertar y una por jefe devorado (mínimo 1, techo 33)",
                        tablaBien, "18 casos de la tabla" + (tablaBien ? ", todos cumplidos" : detalle));
                    // el barrido: nunca sale del 1…33 y nunca baja al subir el despertar o los jefes
                    bool dentro = true, crece = true, techoAlcanzado = false;
                    for (int d = -5; d <= 125; d++)
                    {
                        for (int j = -3; j <= 40; j++)
                        {
                            int n = SombrasDeMenu250(d, j);
                            if (n < 1 || n > 33) dentro = false;
                            if (d > -5 && n < SombrasDeMenu250(d - 1, j)) crece = false;
                            if (j > -3 && n < SombrasDeMenu250(d, j - 1)) crece = false;
                            if (n == 33) techoAlcanzado = true;
                        }
                    }
                    C250m("en el barrido (despertar de −5 a 125, jefes de −3 a 40) las sombras del menú quedan entre 1 y 33 y nunca bajan",
                        dentro && crece && techoAlcanzado, "dentro " + dentro + " · crece " + crece + " · llega al techo " + techoAlcanzado);
                    // el mundo interior conserva su regla: una por cada 20 (120 sin jefes → 6)
                    bool mundoBien = SombrasDeMundo250(0, 0) == 1 && SombrasDeMundo250(19, 0) == 1 && SombrasDeMundo250(20, 0) == 1
                        && SombrasDeMundo250(39, 0) == 1 && SombrasDeMundo250(40, 0) == 2
                        && SombrasDeMundo250(119, 0) == 5 && SombrasDeMundo250(120, 0) == 6 && SombrasDeMundo250(120, 4) == 10
                        && SombrasDeMundo250(120, 28) == 33;
                    C250m("la regla del mundo interior sigue siendo una sombra por cada 20 de despertar (120 sin jefes → 6; con 4 → 10)",
                        mundoBien, "(0,0)→" + SombrasDeMundo250(0, 0) + " · (20,0)→" + SombrasDeMundo250(20, 0) + " · (40,0)→" + SombrasDeMundo250(40, 0)
                        + " · (120,0)→" + SombrasDeMundo250(120, 0) + " · (120,4)→" + SombrasDeMundo250(120, 4));
                    Etapa250m(1);
                    break;
                }
                case 1:   // B) EL REPARTO EN CAPAS
                {
                    bool sumaBien = true, jefesBien = true;
                    string detalle = "";
                    for (int total = 1; total <= 33; total++)
                    {
                        int d = total <= 12 ? total * 10 : 120;                       // el despertar que da ese total
                        int j = total <= 12 ? 0 : total - 12;                          // …y los jefes que faltan
                        int[] estosJefes = new int[j];                                 // j de verdad: uno distinto por jefe
                        for (int k = 0; k < j; k++) estosJefes[k] = 100 + k * 7;
                        object poblacion = PoblacionDeMenu250(d, estosJefes);
                        int lejos = EnteroDe250(poblacion, "Lejos"), medio = EnteroDe250(poblacion, "Medio"), cerca = EnteroDe250(poblacion, "Cerca");
                        int sale = EnteroDe250(poblacion, "Total");
                        if (sale != total || lejos + medio + cerca != sale || lejos < 0 || medio < 0 || cerca < 0)
                        {
                            sumaBien = false;
                            detalle += " total " + total + "→" + sale + " en " + lejos + "+" + medio + "+" + cerca + ";";
                        }
                        if (!ReferenceEquals(poblacion.GetType().GetField("Jefes").GetValue(poblacion), estosJefes)) jefesBien = false;
                    }
                    C250m("el reparto del menú en lejos · medio · cerca suma EXACTAMENTE la población en los 33 niveles",
                        sumaBien, detalle.Length == 0 ? "la misma forma de la casa (seis · tres · dos para once)" : detalle);
                    C250m("la población del menú trae la lista de jefes tal cual (es la que viaja como recuerdos)", jefesBien);
                    object sinJefes = PoblacionDeMenu250(120, null);
                    C250m("sin lista de jefes la población del menú es la del despertar solo (120 → 12) y trae una lista vacía",
                        EnteroDe250(sinJefes, "Total") == 12 && ((int[])sinJefes.GetType().GetField("Jefes").GetValue(sinJefes)).Length == 0,
                        "total " + EnteroDe250(sinJefes, "Total"));
                    Etapa250m(2);
                    break;
                }
                case 2:   // C) LA LECTURA DE UN PERSONAJE
                {
                    Player vacio = Personaje250m("Vacio");
                    object leido = LeerEstadisticas250(vacio);
                    C250m("un personaje sin el grimorio del eterno no cuenta para el menú",
                        !(bool)Una250.GetField("PoseeElGrimorio").GetValue(leido) && JefesDe250(leido).Length == 0);
                    C250m("y el jugador leído vuelve como estaba (inactivo: el juego no lo ve nacer)", !vacio.active, "activo " + vacio.active);

                    Player conLibro = Personaje250m("ConLibro");
                    PonerElGrimorio250m(conLibro, 0, 57);
                    PonerDevorados250m(conLibro, 4, 113, 4, 0);
                    leido = LeerEstadisticas250(conLibro);
                    C250m("con el grimorio en la mano el personaje cuenta, con su despertar (57) y sus jefes devorados cada tipo UNA vez y sin el cero",
                        (bool)Una250.GetField("PoseeElGrimorio").GetValue(leido) && EnteroDe250(leido, "Despertar") == 57
                        && Mismos250(JefesDe250(leido), 4, 113),
                        "posee " + Una250.GetField("PoseeElGrimorio").GetValue(leido) + " · despertar " + EnteroDe250(leido, "Despertar")
                        + " · jefes " + JefesTexto250(JefesDe250(leido)));

                    Player alFinal = Personaje250m("AlFinal");
                    PonerElGrimorio250m(alFinal, 57, 120);
                    leido = LeerEstadisticas250(alFinal);
                    C250m("el grimorio también cuenta en la última casilla del inventario (la regla del grimorio activo del juego)",
                        (bool)Una250.GetField("PoseeElGrimorio").GetValue(leido) && EnteroDe250(leido, "Despertar") == 120);

                    Player exagerado = Personaje250m("Exagerado");
                    PonerElGrimorio250m(exagerado, 0, 999);
                    leido = LeerEstadisticas250(exagerado);
                    int arriba = EnteroDe250(leido, "Despertar");
                    PonerElGrimorio250m(exagerado, 0, -7);
                    int abajo = EnteroDe250(LeerEstadisticas250(exagerado), "Despertar");
                    C250m("el despertar leído queda recortado a 0…120 (999 → 120 · −7 → 0)", arriba == 120 && abajo == 0,
                        arriba + " · " + abajo);

                    object sinJugador = LeerEstadisticas250(null);
                    C250m("sin jugador no hay estadísticas y no se cae", !(bool)Una250.GetField("PoseeElGrimorio").GetValue(sinJugador));
                    Etapa250m(3);
                    break;
                }
                case 3:   // D) LA COMBINACIÓN
                {
                    IList personajes = Lista250();
                    personajes.Add(UnaEstadistica250(true, 57, new[] { 4, 113, 4 }));
                    personajes.Add(UnaEstadistica250(true, 120, new[] { 50, 113 }));
                    personajes.Add(UnaEstadistica250(false, 120, new[] { 266 }));   // sin grimorio: no cuenta
                    personajes.Add(null);
                    object suma = Combinar250(personajes);
                    int[] jefes = JefesDeVarias250(suma);
                    C250m("de varios personajes cuentan sólo los que poseen el grimorio (2 de 3)",
                        EnteroDe250(suma, "PersonajesConGrimorio") == 2, "personajes " + EnteroDe250(suma, "PersonajesConGrimorio"));
                    C250m("el despertar combinado es el MÁS ALTO (120) y los jefes devorados la UNIÓN, cada tipo una vez",
                        EnteroDe250(suma, "Despertar") == 120 && Mismos250(jefes, 4, 113, 50),
                        "despertar " + EnteroDe250(suma, "Despertar") + " · jefes " + JefesTexto250(jefes));
                    C250m("las sombras del menú salen de la estadística combinada con la regla del menú (120 y 3 jefes → 15)",
                        SombrasDe250(suma) == SombrasDeMenu250(120, 3) && SombrasDe250(suma) == 15, "sombras " + SombrasDe250(suma));
                    object nadie = Combinar250(Lista250());
                    C250m("sin personajes con grimorio la combinación es el mínimo del paisaje (una sombra)",
                        EnteroDe250(nadie, "PersonajesConGrimorio") == 0 && EnteroDe250(nadie, "Despertar") == 0
                        && JefesDeVarias250(nadie).Length == 0 && SombrasDe250(nadie) == 1, "sombras " + SombrasDe250(nadie));
                    object nulo = Combinar250(null);
                    C250m("y con la lista nula tampoco se cae", nulo != null && SombrasDe250(nulo) == 1);
                    Etapa250m(4);
                    break;
                }
                case 4:   // E) LOS RELOJES DEL MENÚ
                {
                    bool rangoBien = true, periodoBien = true;
                    float minimo = float.MaxValue, maximo = float.MinValue;
                    for (float t = 0f; t < 60f; t += 0.05f)
                    {
                        float latido = Latido250(t);
                        if (latido < 0f || latido > 1f) rangoBien = false;
                        if (latido < minimo) minimo = latido;
                        if (latido > maximo) maximo = latido;
                        if (Math.Abs(latido - Latido250(t + 5f)) > 0.001f) periodoBien = false;
                    }
                    C250m("el latido del menú es la onda del corazón: entre 0 y 1, cero en la mitad del ciclo y 1 en el pico, y se repite cada 5 s",
                        rangoBien && periodoBien && Math.Abs(Latido250(0f)) < 0.001f && Math.Abs(Latido250(1.25f) - 1f) < 0.001f
                        && Math.Abs(Latido250(3.75f)) < 0.001f,
                        "mínimo " + minimo.ToString("0.000") + " · máximo " + maximo.ToString("0.000"));
                    bool camaraBien = true, vaivenBien = true;
                    float amplitud = 0f;
                    float vuelta = 3600f / 28f;
                    for (float t = 0f; t < 3600f; t += 0.25f)
                    {
                        float camara = Camara250(t);
                        if (Math.Abs(camara) > 1400.01f) camaraBien = false;
                        if (Math.Abs(camara) > amplitud) amplitud = Math.Abs(camara);
                        // (el margen es de 1 px: en float el seno de un ángulo de 176 rad
                        // ya arrastra unas centésimas de píxel al sumar la vuelta)
                        if (Math.Abs(camara - Camara250(t + vuelta)) > 1f) vaivenBien = false;
                    }
                    C250m("la cámara del menú es un vaivén lento de ±1400 px que completa 28 vueltas por hora del juego (una cada 128,6 s)",
                        camaraBien && vaivenBien && Camara250(0f) == 0f && Math.Abs(amplitud - 1400f) < 0.5f,
                        "amplitud " + amplitud.ToString("0.0") + " px · vuelta " + vuelta.ToString("0.00") + " s");
                    Etapa250m(5);
                    break;
                }
                case 5:   // F) EL MARCO DEL TELÓN DEL MENÚ
                {
                    int[] recuerdos = { 4, 113, 50 };
                    object poblacion = PoblacionDeMenu250(120, recuerdos);
                    ConstructorInfo ctor = Marco250.GetConstructor(M250, null, new[]
                    {
                        typeof(float), typeof(float), typeof(float), typeof(float), typeof(float), typeof(float), typeof(float),
                        typeof(Matrix), typeof(Matrix), Poblacion250, typeof(Texture2D), typeof(int[]), typeof(bool)
                    }, null);
                    if (ctor == null) { Fallar250m("el marco del telón se construye", "no encontré el constructor de MarcoDelTelon"); break; }
                    object marco = ctor.Invoke(new object[]
                    {
                        1920f, 1080f, 500f, 10f, 10f, 0.5f, 1f, Matrix.Identity, Matrix.Identity, poblacion, null, recuerdos, true
                    });
                    // (GetField pide Instance o Static aparte; sin ello devuelve null)
                    FieldInfo campo(string nombre) { return Marco250.GetField(nombre, A250 | BindingFlags.Instance); }
                    C250m("el marco del menú guarda la pantalla, la cámara lenta, el latido y su población (15 sombras para 120 y 3 jefes)",
                        (float)campo("Ancho").GetValue(marco) == 1920f && (float)campo("Alto").GetValue(marco) == 1080f
                        && (float)campo("CamaraX").GetValue(marco) == 500f && (float)campo("Latido").GetValue(marco) == 0.5f
                        && (int)EnteroDe250(campo("Poblacion").GetValue(marco), "Total") == 15);
                    C250m("en el marco del menú el disco del eclipse lo pone el telón, la bruma se dibuja en vivo (sin postal) y los recuerdos son los de los personajes guardados",
                        (bool)campo("SolDelEclipse").GetValue(marco) && campo("Postal").GetValue(marco) == null
                        && ReferenceEquals(campo("Recuerdos").GetValue(marco), recuerdos));
                    Etapa250m(6);
                    break;
                }
                case 6:   // G) EL CAMINO REAL: TRES PERSONAJES GUARDADOS DE VERDAD
                {
                    _v250mCarpeta = Path.Combine(Salida, "menu250_personajes");
                    Directory.CreateDirectory(_v250mCarpeta);
                    // sólo los archivos de este banco (una corrida anterior puede haber dejado los suyos)
                    foreach (string viejo in Directory.GetFiles(_v250mCarpeta)) File.Delete(viejo);
                    _v250mRutaAntes = Main.PlayerPath;
                    _v250mRutaPrestada = true;
                    Main.PlayerPath = _v250mCarpeta;
                    Olvidar250();

                    _v250mA = Personaje250m("MenuA");
                    PonerElGrimorio250m(_v250mA, 0, 57);
                    PonerDevorados250m(_v250mA, 4, 113, 4);
                    _v250mB = Personaje250m("MenuB");
                    PonerElGrimorio250m(_v250mB, 3, 120);
                    PonerDevorados250m(_v250mB, 50, 113);
                    Player c = Personaje250m("MenuC");
                    PonerDevorados250m(c, 266);                                   // devoró a uno, pero no posee el grimorio
                    _v250mRutaA = Path.Combine(_v250mCarpeta, "MenuA.plr");
                    _v250mRutaB = Path.Combine(_v250mCarpeta, "MenuB.plr");
                    try
                    {
                        Guardar250m(_v250mA, _v250mRutaA);
                        Guardar250m(_v250mB, _v250mRutaB);
                        Guardar250m(c, Path.Combine(_v250mCarpeta, "MenuC.plr"));
                    }
                    catch (Exception ex) { Fallar250m("el servidor guarda los tres personajes en .plr", ex.GetType().Name + ": " + ex.Message + " · " + Traza250(ex)); break; }
                    string guardados = string.Join(" · ", Array.ConvertAll(Directory.GetFiles(_v250mCarpeta, "*.plr"), Path.GetFileName));
                    C250m("el juego guarda los tres personajes de verdad en .plr y .tplr (por su rutina de guardado: la de la partida)",
                        Directory.GetFiles(_v250mCarpeta, "*.plr").Length == 3 && File.Exists(Path.ChangeExtension(_v250mRutaA, ".tplr"))
                        && File.Exists(Path.ChangeExtension(_v250mRutaB, ".tplr")),
                        guardados);
                    Etapa250m(7);
                    break;
                }
                case 7:   // LA LECTURA DIRECTA Y LA PRIMERA VUELTA DEL LECTOR
                {
                    object a = LeerElPersonaje250(_v250mRutaA);
                    C250m("el lector lee un .plr de verdad: el grimorio guardado, el despertar 57 y sus dos jefes devorados",
                        (bool)Una250.GetField("PoseeElGrimorio").GetValue(a) && EnteroDe250(a, "Despertar") == 57
                        && Mismos250(JefesDe250(a), 4, 113),
                        "posee " + Una250.GetField("PoseeElGrimorio").GetValue(a) + " · despertar " + EnteroDe250(a, "Despertar")
                        + " · jefes " + JefesTexto250(JefesDe250(a)));
                    object sinLibro = LeerElPersonaje250(Path.Combine(_v250mCarpeta, "MenuC.plr"));
                    C250m("un personaje guardado sin el grimorio no cuenta aunque haya devorado jefes",
                        !(bool)Una250.GetField("PoseeElGrimorio").GetValue(sinLibro) && JefesDe250(sinLibro).Length == 0);
                    object perdido = LeerElPersonaje250(Path.Combine(_v250mCarpeta, "NoExiste.plr"));
                    object sinRuta = LeerElPersonaje250("");
                    C250m("un archivo que no existe o una ruta vacía no cuentan y no se cae",
                        !(bool)Una250.GetField("PoseeElGrimorio").GetValue(perdido) && !(bool)Una250.GetField("PoseeElGrimorio").GetValue(sinRuta));

                    // la primera vuelta: el lector lista en la PRIMERA llamada y lee A LO
                    // SUMO UN personaje por llamada (tres personajes → tres llamadas)
                    int llamadas = 0;
                    do { Leer250(); llamadas++; } while (Pendientes250() > 0 && llamadas < 50);
                    object leidas = Leer250();
                    int[] jefes = JefesDeVarias250(leidas);
                    C250m("el lector del menú lee los tres personajes guardados, uno por llamada, y se pone al día",
                        llamadas == 3 && Pendientes250() == 0, "llamadas " + llamadas + " · pendientes " + Pendientes250());
                    C250m("con los archivos reales: cuentan los dos que poseen el grimorio, el despertar más alto (120) y la unión de sus jefes",
                        EnteroDe250(leidas, "PersonajesConGrimorio") == 2 && EnteroDe250(leidas, "Despertar") == 120
                        && Mismos250(jefes, 4, 113, 50), Estado250m());
                    C250m("y el menú pintaría sus sombras por la regla del menú (120 y 3 jefes → 15)",
                        SombrasDe250(leidas) == 15 && SombrasDe250(leidas) == SombrasDeMenu250(120, jefes.Length), Estado250m());
                    Etapa250m(8);
                    break;
                }
                case 8:   // UN PERSONAJE CAMBIA EN EL DISCO
                {
                    PonerElGrimorio250m(_v250mB, 3, 30);
                    PonerDevorados250m(_v250mB, 50, 266);
                    Thread.Sleep(40);   // el sello del archivo lleva la fecha de escritura: que no sea la misma
                    try { Guardar250m(_v250mB, _v250mRutaB); }
                    catch (Exception ex) { Fallar250m("el personaje B se vuelve a guardar", ex.GetType().Name + ": " + ex.Message + " · " + Traza250(ex)); break; }
                    Etapa250m(9);   // el listado nuevo espera al siguiente tick del juego
                    break;
                }
                case 9:
                {
                    object leidas = Leer250();   // un tick nuevo: se vuelve a listar y el archivo cambiado se relee
                    int[] jefes = JefesDeVarias250(leidas);
                    C250m("un personaje que cambió en el disco se vuelve a leer (B baja al despertar 30 y devora a otro jefe)",
                        EnteroDe250(leidas, "PersonajesConGrimorio") == 2 && EnteroDe250(leidas, "Despertar") == 57
                        && Mismos250(jefes, 4, 113, 50, 266) && SombrasDe250(leidas) == SombrasDeMenu250(57, 4) && SombrasDe250(leidas) == 9,
                        Estado250m());
                    Etapa250m(10);
                    break;
                }
                case 10:   // UN PERSONAJE NUEVO APARECE
                {
                    Player d = Personaje250m("MenuD");
                    PonerElGrimorio250m(d, 57, 119);
                    try { Guardar250m(d, Path.Combine(_v250mCarpeta, "MenuD.plr")); }
                    catch (Exception ex) { Fallar250m("el personaje D se guarda", ex.GetType().Name + ": " + ex.Message + " · " + Traza250(ex)); break; }
                    Etapa250m(11);
                    break;
                }
                case 11:
                {
                    object leidas = Leer250();
                    C250m("un personaje nuevo con el grimorio entra en la cuenta (tres personajes, despertar 119, cuatro jefes → 15 sombras)",
                        EnteroDe250(leidas, "PersonajesConGrimorio") == 3 && EnteroDe250(leidas, "Despertar") == 119
                        && JefesDeVarias250(leidas).Length == 4 && SombrasDe250(leidas) == 15, Estado250m());
                    Etapa250m(12);
                    break;
                }
                case 12:   // UN PERSONAJE DESAPARECE
                {
                    foreach (string resto in Directory.GetFiles(_v250mCarpeta, "MenuA.*")) File.Delete(resto);
                    Etapa250m(13);
                    break;
                }
                case 13:
                {
                    object leidas = Leer250();
                    int[] jefes = JefesDeVarias250(leidas);
                    C250m("un personaje que ya no está en el disco se va de la cuenta (quedan dos, los jefes de A con ellos)",
                        EnteroDe250(leidas, "PersonajesConGrimorio") == 2 && Mismos250(jefes, 50, 266) && SombrasDe250(leidas) == 13,
                        Estado250m());
                    Etapa250m(14);
                    break;
                }
                case 14:   // EL FINAL: SIN PERSONAJES, LA RUTA VUELVE Y EL REGISTRO LIMPIO
                {
                    Olvidar250();
                    string vacia = Path.Combine(Salida, "menu250_vacia");
                    Directory.CreateDirectory(vacia);
                    Main.PlayerPath = vacia;
                    object leidas = Leer250();
                    C250m("sin personajes que posean el grimorio el lector deja el paisaje en su mínimo (una sombra) y nada pendiente",
                        EnteroDe250(leidas, "PersonajesConGrimorio") == 0 && SombrasDe250(leidas) == 1 && Pendientes250() == 0, Estado250m());
                    VolverLaRuta250m();
                    Olvidar250();
                    C250m("la ruta de personajes del servidor vuelve a ser la suya",
                        !_v250mRutaPrestada && string.Equals(Main.PlayerPath, _v250mRutaAntes, StringComparison.Ordinal),
                        "ruta restaurada " + string.Equals(Main.PlayerPath, _v250mRutaAntes, StringComparison.Ordinal));
                    C250m("el registro de la casa no anotó ningún fallo del lector del menú", RegistroSistema.TotalFallos == 0,
                        "FALLOS " + RegistroSistema.TotalFallos);
                    Etapa250m(98);
                    break;
                }
            }
        }
    }
}
