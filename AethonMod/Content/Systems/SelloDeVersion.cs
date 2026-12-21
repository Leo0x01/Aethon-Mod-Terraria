using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonMod.Content.Systems
{
    // ======================================================================
    //  EL SELLO DE LA VERSIÓN (v6.239) — «QUE EL JUGADOR SEPA SIEMPRE QUÉ
    //  EDICIÓN CARGA Y SI ES LA ÚLTIMA PUBLICADA».
    //
    //  LA LETRA DEL USUARIO: «hagamos algo para saber que siempre tengo
    //  el último commit descargado». Dos piezas:
    //    · /aethon (comando de chat): canta la versión que corre
    //      (Mod.Version — LA VERDAD del build.txt empaquetado en el
    //      .tmod, la regla v6.50.13) y le pregunta AL CIELO DE GITHUB
    //      cuál es la última Release publicada del repo
    //      (Leo0x01/Aethon-Mod-Terraria): «TIENES LA ÚLTIMA PUBLICADA»
    //      o «HAY UNA MÁS NUEVA».
    //    · El tooltip del Grimorio del Eterno (GrimorioEterno) lleva la
    //      misma marca SIEMPRE visible (Sello.LineaTooltip) — el libro
    //      dice qué edición es sin abrir nada más.
    //
    //  LA RED: la consulta vive en un HILO PROPIO (Task.Run) con su
    //  candado — el juego JAMÁS se congela esperando a GitHub. El hilo
    //  escribe SOLO datos planos (estado + etiqueta); el hilo del juego
    //  (PreUpdateEntity) arma los textos localizados y los canta. El
    //  veredicto se recuerda 10 minutos (MemoriaDelCielo) y un /aethon
    //  en pleno vuelo no lanza otra consulta.
    //
    //  LOS ESTADOS DEL CIELO: -2 nunca consultado · -1 sin conexión
    //  (o respuesta ilegible) · 0 al día · 1 hay una más nueva.
    // ======================================================================

    /// <summary>El sello: la versión que corre y la última publicada en
    /// GitHub — la voz del /aethon y la memoria del veredicto.</summary>
    public class SelloDeVersionSistema : ModSystem
    {
        /// <summary>El cielo al que se le pregunta (la última Release del repo).</summary>
        private const string UrlDeLaUltima =
            "https://api.github.com/repos/Leo0x01/Aethon-Mod-Terraria/releases/latest";

        /// <summary>Donde descarga el jugador (el texto de «HAY UNA MÁS NUEVA»).</summary>
        private const string UrlDeReleases =
            "https://github.com/Leo0x01/Aethon-Mod-Terraria/releases";

        /// <summary>El violeta del sello (el tinte de siempre).</summary>
        private static readonly Color TinteDelSello = new(178, 110, 236);

        /// <summary>Cuánto se recuerda un veredicto antes de volver a preguntar.</summary>
        private static readonly TimeSpan MemoriaDelCielo = TimeSpan.FromMinutes(10);

        /// <summary>El candado del hilo (TODO lo tocado por la red pasa por aquí).</summary>
        private static readonly object Candado = new();

        /// <summary>El cliente del cielo (UNO para toda la vida del sello).</summary>
        private static HttpClient _cliente;

        /// <summary>La etiqueta de la última Release que GitHub dijo ("-2" = nunca).</summary>
        private static string _tagRemota = "";

        /// <summary>El estado del cielo (-2 nunca · -1 sin conexión · 0 al día · 1 más nueva).</summary>
        private static int _estado = -2;

        /// <summary>Cuándo se preguntó por última vez (UTC).</summary>
        private static DateTime _cuando = DateTime.MinValue;

        /// <summary>¿Hay una consulta en pleno vuelo?</summary>
        private static bool _enVuelo;

        /// <summary>El resultado pendiente de cantar (escrito por el hilo, leído por el juego).</summary>
        private static bool _pendiente;
        private static int _pendienteEstado;
        private static string _pendienteTag = "";

        // ================================================================
        //  LA VOZ DEL SELLO (el /aethon)
        // ================================================================

        /// <summary>LA COMPROBACIÓN (lo llama el /aethon): canta el título
        /// (la versión que corre) y, si no hay veredicto fresco, lanza la
        /// consulta al cielo; el veredicto llega unos instantes después por
        /// el hilo del juego.</summary>
        public static void Comprobar(Player p)
        {
            try
            {
                if (p == null || !p.active) return;

                // EL TÍTULO SIEMPRE: qué edición corre esta copia.
                Main.NewText(TituloActual(), TinteDelSello);

                bool enVuelo; int estado; string tag;
                lock (Candado)
                {
                    enVuelo = _enVuelo; estado = _estado; tag = _tagRemota;
                }
                if (enVuelo)
                {
                    Main.NewText(Language.GetTextValue("Mods.AethonMod.Sello.Consultando"),
                        new Color(150, 60, 220));
                    return;
                }
                // ¿HAY VEREDICTO FRESCO? Se canta YA (sin tocar la red).
                if (estado != -2 && DateTime.UtcNow - _cuando < MemoriaDelCielo)
                {
                    Main.NewText(TextoVeredicto(estado, tag), new Color(150, 60, 220));
                    return;
                }

                // LA CONSULTA NUEVA (el cielo tarda: el hilo la lleva).
                lock (Candado)
                {
                    if (_enVuelo) return;    // otra llamada la lanzó primero
                    _enVuelo = true;
                }
                Main.NewText(Language.GetTextValue("Mods.AethonMod.Sello.Consultando"),
                    new Color(150, 60, 220));
                Task.Run(Vuelo);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SelloDeVersion", exRegistro); }
        }

        /// <summary>EL TÍTULO del sello: «Aethon, el Grimorio Eterno —
        /// cargas la v6.239 (tModLoader 2026.9.3.1)».</summary>
        public static string TituloActual()
        {
            var m = Terraria.ModLoader.ModLoader.GetMod("AethonMod");
            return Language.GetTextValue("Mods.AethonMod.Sello.Titulo",
                m != null ? m.Version.ToString() : "?",
                m != null ? m.TModLoaderVersion.ToString() : "?");
        }

        /// <summary>LA COMPARACIÓN con una etiqueta de GitHub («v6.239»):
        /// 1 = la remota es más nueva · 0 = al día (o por delante) ·
        /// -1 = etiqueta ilegible. Público para el banco del arnés.</summary>
        public static int CompararConLaRemota(string tagRemota)
        {
            try
            {
                if (string.IsNullOrEmpty(tagRemota)) return -1;
                string limpia = tagRemota.Trim();
                if (limpia.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                    limpia = limpia.Substring(1);
                var m = Terraria.ModLoader.ModLoader.GetMod("AethonMod");
                if (m == null) return -1;
                if (!System.Version.TryParse(limpia, out var remota)) return -1;
                return remota.CompareTo(m.Version) > 0 ? 1 : 0;
            }
            catch { return -1; }
        }

        // ================================================================
        //  LA RED (el hilo propio — NUNCA el hilo del juego)
        // ================================================================

        /// <summary>EL VUELO: pregunta a GitHub cuál es la última Release y
        /// deja el veredicto listo para el hilo del juego. SOLO datos
        /// planos: ni Terraria ni Language viven aquí. El cliente es UNO
        /// (HttpClient — el moderno del .NET 8, sin lo obsoleto).</summary>
        private static async Task Vuelo()
        {
            string tag = "";
            int estado = -1;
            try
            {
                HttpClient cielo;
                lock (Candado)
                {
                    if (_cliente == null)
                    {
                        _cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
                        _cliente.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "AethonMod-SelloDeVersion");
                        _cliente.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/vnd.github+json");
                    }
                    cielo = _cliente;
                }
                string cuerpo = await cielo.GetStringAsync(UrlDeLaUltima);
                tag = LeerLaEtiqueta(cuerpo);
                estado = CompararConLaRemota(tag);
            }
            catch { estado = -1; }
            lock (Candado)
            {
                _tagRemota = tag;
                _estado = estado;
                _cuando = DateTime.UtcNow;
                _enVuelo = false;
                _pendienteEstado = estado;
                _pendienteTag = tag;
                _pendiente = true;
            }
        }

        /// <summary>Saca la etiqueta («v6.239») del JSON de la respuesta sin
        /// bibliotecas ajenas: busca "tag_name" y lee su comilla.</summary>
        private static string LeerLaEtiqueta(string cuerpo)
        {
            if (string.IsNullOrEmpty(cuerpo)) return "";
            int llave = cuerpo.IndexOf("\"tag_name\"", StringComparison.Ordinal);
            if (llave < 0) return "";
            int abre = cuerpo.IndexOf('"', llave + 9);
            if (abre < 0) return "";
            int cierra = cuerpo.IndexOf('"', abre + 1);
            if (cierra <= abre) return "";
            return cuerpo.Substring(abre + 1, cierra - abre - 1);
        }

        // ================================================================
        //  EL HILO DEL JUEGO (cantar lo que el cielo contestó)
        // ================================================================

        public override void PostUpdateTime()
        {
            try
            {
                if (!_pendiente) return;
                int estado; string tag;
                lock (Candado)
                {
                    if (!_pendiente) return;
                    _pendiente = false;
                    estado = _pendienteEstado; tag = _pendienteTag;
                }
                if (Main.gameMenu || Main.netMode == NetmodeID.Server) return;
                Main.NewText(TextoVeredicto(estado, tag), new Color(150, 60, 220));
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SelloDeVersion", exRegistro); }
        }

        /// <summary>EL VEREDICTO en texto (localizado, en el hilo del juego).</summary>
        private static string TextoVeredicto(int estado, string tag)
        {
            var m = Terraria.ModLoader.ModLoader.GetMod("AethonMod");
            string local = "v" + (m != null ? m.Version.ToString() : "?");
            if (estado == 1)
                return Language.GetTextValue("Mods.AethonMod.Sello.Nueva", tag, UrlDeReleases);
            if (estado == 0)
                return Language.GetTextValue("Mods.AethonMod.Sello.AlDia", tag);
            return Language.GetTextValue("Mods.AethonMod.Sello.Error", local);
        }
    }

    /// <summary>/aethon — EL COMANDO DEL SELLO: escribe /aethon en el chat y
    /// el grimorio dice qué edición cargas y si es la última publicada.</summary>
    public class SelloDeVersionComando : ModCommand
    {
        public override string Command => "aethon";

        public override CommandType Type => CommandType.Chat;

        public override string Description =>
            Language.GetTextValue("Mods.AethonMod.Sello.Descripcion");

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            SelloDeVersionSistema.Comprobar(caller.Player);
        }
    }
}
