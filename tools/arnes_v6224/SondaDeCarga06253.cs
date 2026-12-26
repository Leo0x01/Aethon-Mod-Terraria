// AethonArnes/SondaDeCarga06253.cs — LA SONDA DE LA CARGA DEL LECTOR DE PERSONAJES
// (versión de prueba 0.6.253). Nació en tools/arnes_prueba (sólo la versión de
// prueba tenía la puerta); desde la 6.253 la puerta vive en las DOS versiones
// y esta sonda también: el archivo pasó a tools/arnes_v6224, el arnés común,
// y el guion de la variante de prueba lo arrastra igual que al resto.
//
//   EL MOTIVO: el registro del jugador (client.log del 25/12/2026) enseñó
//   que el lector del fondo del menú abría los personajes guardados mientras
//   los mods todavía se cargaban (seis «Excepción silenciosa»: los objetos de
//   sus otros mods aún no existían). Un servidor no dibuja menú, pero sí
//   carga mods: tModLoader llama al PostSetupContent de este arnés TODAVÍA
//   DURANTE LA CARGA. Aquí se repite aquel momento y luego su opuesto.
//
//   Corre dentro del modo «menu250» y escribe tres líneas en su informe:
//     1) LA SONDA: durante la carga el lector dice «los mods se están
//        cargando», y su sonda encontró el campo interno de tModLoader.
//     2) LA PUERTA: con un personaje guardado de verdad a la vista (el
//        grimorio en la mano), cinco lecturas del lector durante la carga
//        no leen a nadie: nada queda pendiente, ningún personaje cuenta y
//        el registro de la casa no suma fallos.
//     3) TRAS LA CARGA (el primer paso del mundo): el lector dice que los
//        mods ya no se cargan y lee el archivo; luego el juego guarda el
//        personaje otra vez por su propia rutina — lo que pasa cada vez que
//        el jugador guarda al salir de un mundo — y el lector, que lo olvida
//        todo al salir del mundo (como hace el menú), lo lee entero: un
//        personaje con grimorio, despertar 57.
//
//   POR QUÉ EL NIVEL SE EXIGE DESPUÉS DE VOLVER A GUARDAR: el archivo que
//   esta sonda escribe durante la carga lleva el grimorio pero NO su nivel.
//   No es un fallo del lector ni del juego: en este tModLoader la lista de
//   «qué objetos de mod guardan datos» se monta en ItemLoader.FinishSetup,
//   que tModLoader llama DESPUÉS de los PostSetupContent de los mods (visto
//   en su código descompilado). Un jugador de verdad guarda su personaje
//   jugando, con todo montado; la sonda repite exactamente eso.
using System;
using System.IO;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string Marca253 = "[carga 253] SONDA DE CARGA · ";
        private const string Carpeta253 = "carga253_personajes";
        private const string Archivo253 = "Carga253.plr";
        private const int Despertar253 = 57;
        private const int Lecturas253 = 5;

        private static bool _sc253Midio;
        /// <summary>La sonda ya escribió sus líneas (una sola vez).</summary>
        private static bool _sc253EnElInforme;
        private static bool _sc253PersonajeEscrito, _sc253Sonda, _sc253Cargaba, _sc253Puerta, _sc253SinFallos,
            _sc253YaNoCarga, _sc253Leido;
        private static int _sc253Pendientes, _sc253ConGrimorio, _sc253GrimorioAntes, _sc253DespertarAntes;
        private static Player _sc253Personaje;
        private static string _sc253Detalle = "";
        private static Exception _sc253Error;

        /// <summary>tModLoader llama aquí todavía durante la carga: el
        /// momento del registro del jugador.</summary>
        public override void PostSetupContent()
        {
            string modo = (Environment.GetEnvironmentVariable("ARNES_MODO") ?? "").Trim().ToLowerInvariant();
            if (modo != "menu250") return;
            try { MedirDuranteLaCarga253(); }
            catch (Exception ex) { _sc253Error = ex; }
            _sc253Midio = true;
        }

        /// <summary>El primer paso del mundo: la carga ya terminó. Se engancha
        /// al final de todo el paso (PostUpdateEverything, el último enganche
        /// de sistemas que llama Main.DoUpdateInWorld), antes de que el banco
        /// del arnés arranque a los 30 pasos.</summary>
        public override void PostUpdateEverything()
        {
            if (_sc253EnElInforme || !_sc253Midio || Main.netMode != NetmodeID.Server || Main.gameMenu) return;
            try
            {
                if (_sc253Error == null) MedirTrasLaCarga253();
            }
            catch (Exception ex) { _sc253Error = ex; }
            Escribir253();
            _sc253EnElInforme = true;
        }

        private static MethodInfo Cargando253()
        {
            return Lector250.GetMethod("LosModsEstanCargando", E250);
        }

        /// <summary>Deja al lector al día con la carpeta prestada (las
        /// lecturas que haga el menú, una por fotograma, sin pasar de un
        /// techo). Devuelve la combinación.</summary>
        private static object PonerAlDia253(int fallosAntes, out int llamadas)
        {
            llamadas = 0;
            do { Leer250(); llamadas++; } while (Pendientes250() > 0 && llamadas < 50);
            if (AethonMod.Content.Systems.RegistroSistema.TotalFallos != fallosAntes)
                throw new InvalidOperationException("el lector sumó fallos al registro de la casa: " + Estado250m());
            return Leer250();
        }

        private static void MedirDuranteLaCarga253()
        {
            MethodInfo cargando = Cargando253();
            // OJO EL ORDEN: el campo de tModLoader se busca la PRIMERA vez que
            // el lector responde; sólo después se puede preguntar si lo halló
            _sc253Cargaba = cargando != null && (bool)cargando.Invoke(null, null);
            PropertyInfo sonda = Lector250.GetProperty("SondaDeCargaEncontrada", E250);
            _sc253Sonda = cargando != null && sonda != null && (bool)sonda.GetValue(null);

            // EL PERSONAJE DE VERDAD, por la rutina del juego que escribe el archivo
            string carpeta = Path.Combine(Salida, Carpeta253);
            Directory.CreateDirectory(carpeta);
            foreach (string viejo in Directory.GetFiles(carpeta)) File.Delete(viejo);
            _sc253Personaje = Personaje250m("Carga253");
            PonerElGrimorio250m(_sc253Personaje, 0, Despertar253);
            Guardar250m(_sc253Personaje, Path.Combine(carpeta, Archivo253));
            _sc253PersonajeEscrito = File.Exists(Path.Combine(carpeta, Archivo253));

            // LO QUE EL MENÚ HABRÍA HECHO: una lectura por fotograma
            string rutaDeAntes = Main.PlayerPath;
            try
            {
                Main.PlayerPath = carpeta;
                Olvidar250();
                int fallosAntes = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
                object leidas = null;
                for (int i = 0; i < Lecturas253; i++) leidas = Leer250();
                _sc253Pendientes = Pendientes250();
                _sc253ConGrimorio = leidas == null ? -1 : EnteroDe250(leidas, "PersonajesConGrimorio");
                _sc253SinFallos = AethonMod.Content.Systems.RegistroSistema.TotalFallos == fallosAntes;
                _sc253Puerta = _sc253Pendientes == 0 && _sc253ConGrimorio == 0;
            }
            finally
            {
                Main.PlayerPath = rutaDeAntes;
                Olvidar250();
            }
        }

        private static void MedirTrasLaCarga253()
        {
            MethodInfo cargando = Cargando253();
            _sc253YaNoCarga = cargando != null && !(bool)cargando.Invoke(null, null);
            string rutaDeAntes = Main.PlayerPath;
            try
            {
                Main.PlayerPath = Path.Combine(Salida, Carpeta253);
                int fallosAntes = AethonMod.Content.Systems.RegistroSistema.TotalFallos;

                // A) LA PUERTA SE ABRIÓ: el archivo escrito durante la carga
                //    ya se puede leer (trae el grimorio; su nivel no viaja en
                //    él — véase la cabecera)
                Olvidar250();
                object antes = PonerAlDia253(fallosAntes, out _);
                _sc253GrimorioAntes = EnteroDe250(antes, "PersonajesConGrimorio");
                _sc253DespertarAntes = EnteroDe250(antes, "Despertar");

                // B) EL JUGADOR GUARDA AL SALIR DEL MUNDO: la rutina del juego,
                //    ya con todo montado; el menú olvida lo leído y vuelve a leer
                Guardar250m(_sc253Personaje, Path.Combine(Salida, Carpeta253, Archivo253));
                Olvidar250();
                object leidas = PonerAlDia253(fallosAntes, out int llamadas);
                _sc253Leido = _sc253GrimorioAntes == 1 && EnteroDe250(leidas, "PersonajesConGrimorio") == 1
                    && EnteroDe250(leidas, "Despertar") == Despertar253;
                _sc253Detalle = "archivo de la carga: personajes con grimorio " + _sc253GrimorioAntes + " · despertar "
                    + _sc253DespertarAntes + " · tras guardarlo jugando (" + llamadas + " lectura/s): " + Estado250m();
            }
            finally
            {
                Main.PlayerPath = rutaDeAntes;
                Olvidar250();
            }
        }

        private static void Escribir253()
        {
            if (_sc253Error != null)
            {
                Registrar(Marca253 + "MAL — la sonda no pudo medir" + (_sc253PersonajeEscrito ? "" : " (el personaje de la prueba no llegó a escribirse)")
                    + " · " + _sc253Error.GetType().Name + " · " + _sc253Error.Message);
                return;
            }
            Registrar(Marca253 + (_sc253Sonda && _sc253Cargaba ? "BIEN" : "MAL") + " — 1) durante la carga el lector dice que los mods se están cargando"
                + " · sonda de tModLoader " + (_sc253Sonda ? "encontrada" : "NO encontrada") + " · cargando=" + _sc253Cargaba);
            Registrar(Marca253 + (_sc253PersonajeEscrito && _sc253Puerta && _sc253SinFallos ? "BIEN" : "MAL") + " — 2) la puerta: " + Lecturas253
                + " lecturas durante la carga no leen a nadie · personaje escrito " + _sc253PersonajeEscrito
                + " · pendientes " + _sc253Pendientes + " · personajes con grimorio " + _sc253ConGrimorio
                + " · el registro de la casa sumó fallos: " + !_sc253SinFallos);
            Registrar(Marca253 + (_sc253YaNoCarga && _sc253Leido ? "BIEN" : "MAL") + " — 3) tras la carga los mods ya no se cargan y el personaje"
                + " guardado jugando se lee entero (grimorio y despertar " + Despertar253 + ")"
                + " · " + _sc253Detalle + " · cargando=" + !_sc253YaNoCarga);
        }
    }
}
