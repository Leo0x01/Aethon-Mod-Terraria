using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// VocesDeEventoSistema — v6.247 — EL GRIMORIO COMENTA LOS EVENTOS DE TERRARIA.
    ///
    /// El libro ya hablaba al caer un jefe, al tener hambre, al envidiar un
    /// arma y al despertar; le faltaba el calendario del mundo: la luna de
    /// sangre, el eclipse, las lunas de calabaza y gélida, la lluvia de slime,
    /// la lluvia, las invasiones y los pilares del Apocalipsis Lunar.
    ///
    /// LA REGLA (la carta de la v6.247): «al menos 1 vez por evento» — nada de
    /// frases cada poco rato. El sistema mira las banderas de Terraria una vez
    /// por tick, solo en el anfitrión (servidor dedicado, partida única o
    /// anfitrión de multijugador), y habla únicamente en el FLANCO DE SUBIDA:
    /// el tick en que el evento empieza. Mientras dura, calla; si vuelve a
    /// empezar, vuelve a hablar. La lluvia es la excepción (hay demasiadas):
    /// solo una de cada tres llama al libro.
    ///
    /// QUIÉN LO OYE: cada jugador con el grimorio a la vista en la barra rápida
    /// (EcoSistema.TieneLibroVisible), con la misma entrega de las voces de
    /// jefe (EcoRed: directa en partida única, paquete propio en multijugador)
    /// y en tono de susurro, sin el rugido. Dos eventos que empiezan a la vez
    /// se dicen espaciados: una frase por segundo, nunca encimadas.
    ///
    /// LOS TEXTOS viven en el hjson (Eco.Evento.*), en es-ES y en-US; una clave
    /// que no resuelva no se dice (jamás se imprime una clave a secas). Todo el
    /// cuerpo va en try/catch con RegistroSistema.Fallo: una voz perdida nunca
    /// puede tumbar un servidor.
    /// </summary>
    public class VocesDeEventoSistema : ModSystem
    {
        private struct Suceso
        {
            public string Clave;     // la base: Mods.AethonModPrueba.Eco.Evento.<Nombre>
            public int Variantes;    // cuántas frases hay (1..N)
            public Color Tinte;

            public Suceso(string clave, int variantes, int r, int g, int b)
            {
                Clave = clave; Variantes = variantes; Tinte = new Color(r, g, b);
            }
        }

        // El orden es el de las constantes de abajo: es el «número de suceso»
        // que el arnés lee (VecesPorSuceso, VecesDichasPorSuceso, UltimoSuceso).
        private const int S_LUNA_DE_SANGRE = 0, S_ECLIPSE = 1, S_LUNA_DE_CALABAZA = 2, S_LUNA_GELIDA = 3,
            S_LLUVIA_DE_SLIME = 4, S_LLUVIA = 5, S_GOBELINOS = 6, S_LEGION_DE_ESCARCHA = 7,
            S_PIRATAS = 8, S_MARCIANOS = 9, S_PILARES = 10, TOTAL = 11;

        // Las claves base se piden por su nombre literal para que la auditoría de
        // localización (paridad_localizacion) compruebe que existen en los dos idiomas.
        private static readonly Suceso[] Sucesos =
        {
            new Suceso("Mods.AethonModPrueba.Eco.Evento.LunaDeSangre", 3, 230, 90, 100),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.Eclipse", 3, 150, 110, 200),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.LunaDeCalabaza", 3, 255, 160, 70),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.LunaGelida", 3, 150, 220, 255),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.LluviaDeSlime", 3, 120, 230, 120),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.Lluvia", 2, 140, 170, 220),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.Gobelinos", 2, 140, 200, 110),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.LegionDeEscarcha", 2, 190, 230, 255),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.Piratas", 2, 230, 200, 120),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.Marcianos", 2, 160, 240, 190),
            new Suceso("Mods.AethonModPrueba.Eco.Evento.Pilares", 3, 210, 150, 255),
        };

        private const int ESPERA_ENTRE_VOCES = 60;   // dos eventos a la vez: una frase por segundo
        private const int CADA_CUANTAS_LLUVIAS = 3;  // una de cada tres lluvias llama al libro

        private static bool[] _antes = new bool[TOTAL];
        private static bool _arrancado;
        private static int _lluvias;
        private static int _enfriamiento;
        private static readonly List<int> _cola = new List<int>();

        // LA AUDITORÍA (el arnés las lee; el servidor dedicado no tiene pantalla)
        /// <summary>Flancos de subida detectados por suceso (índice = constante S_).</summary>
        public static readonly int[] VecesPorSuceso = new int[TOTAL];
        /// <summary>Frases entregadas por suceso: una por cada jugador con el libro a la vista.</summary>
        public static readonly int[] VecesDichasPorSuceso = new int[TOTAL];
        /// <summary>Lluvias que empezaron sin llamar al libro (las que no tocan).</summary>
        public static int LluviasSaltadas;
        /// <summary>Eventos que empezaron sin ningún jugador con el libro a la vista.</summary>
        public static int VecesSinLibro;
        /// <summary>Veces que la clave elegida no tenía texto (no se dice nada).</summary>
        public static int VecesSinTexto;
        public static int UltimoSuceso = -1;
        public static string UltimaClave = "";

        public override void ClearWorld()
        {
            _arrancado = false;
            _lluvias = 0;
            _enfriamiento = 0;
            _cola.Clear();
            Array.Clear(_antes, 0, TOTAL);
            Array.Clear(VecesPorSuceso, 0, TOTAL);
            Array.Clear(VecesDichasPorSuceso, 0, TOTAL);
            LluviasSaltadas = 0; VecesSinLibro = 0; VecesSinTexto = 0;
            UltimoSuceso = -1; UltimaClave = "";
        }

        /// <summary>El estado de un suceso ESTE tick, leído de las banderas de Terraria.</summary>
        public static bool EstadoDe(int suceso)
        {
            switch (suceso)
            {
                case S_LUNA_DE_SANGRE: return Main.bloodMoon;
                case S_ECLIPSE: return Main.eclipse;
                case S_LUNA_DE_CALABAZA: return Main.pumpkinMoon;
                case S_LUNA_GELIDA: return Main.snowMoon;
                case S_LLUVIA_DE_SLIME: return Main.slimeRain;
                case S_LLUVIA: return Main.raining;
                case S_GOBELINOS: return Main.invasionType == 1;
                case S_LEGION_DE_ESCARCHA: return Main.invasionType == 2;
                case S_PIRATAS: return Main.invasionType == 3;
                case S_MARCIANOS: return Main.invasionType == 4;
                case S_PILARES: return NPC.LunarApocalypseIsUp;
                default: return false;
            }
        }

        public override void PostUpdateWorld()
        {
            try
            {
                // EL PRIMER TICK: se aprende cómo está el mundo y no se habla
                // (cargar una partida a media luna de sangre no es «que empiece»)
                if (!_arrancado)
                {
                    for (int s = 0; s < TOTAL; s++) _antes[s] = EstadoDe(s);
                    _arrancado = true;
                    return;
                }
                for (int s = 0; s < TOTAL; s++)
                {
                    bool ahora = EstadoDe(s);
                    bool antes = _antes[s];
                    _antes[s] = ahora;
                    if (!ahora || antes) continue;
                    if (s == S_LLUVIA)
                    {
                        if (_lluvias % CADA_CUANTAS_LLUVIAS != 0)
                        {
                            _lluvias++;
                            LluviasSaltadas++;
                            continue;
                        }
                        _lluvias++;
                    }
                    VecesPorSuceso[s]++;
                    if (!_cola.Contains(s)) _cola.Add(s);
                }
                if (_enfriamiento > 0) { _enfriamiento--; return; }
                if (_cola.Count == 0) return;
                if (SubmundoGrimorio.VozInteriorActiva || SubmundoGrimorio.Aqui) return;   // dentro del mundo interior (o de un bolsillo) habla SU voz
                int cual = _cola[0];
                Suceso suceso = Sucesos[cual];
                string clave = LibreriaDeEcos.ElegirClave(suceso.Clave, suceso.Variantes);
                if (!TextoResuelto(clave))
                {
                    _cola.RemoveAt(0);
                    VecesSinTexto++;
                    RegistroSistema.Aviso("VocesDeEventoSistema", "clave sin texto, no se dice: " + clave);
                    return;
                }
                int dichas = 0;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player oyente = Main.player[i];
                    if (oyente == null || !oyente.active) continue;
                    if (!EcoSistema.TieneLibroVisible(oyente)) continue;
                    EcoRed.HablarAlPortador(oyente, clave, suceso.Tinte, false, 0.52f, false);
                    dichas++;
                }
                _cola.RemoveAt(0);
                _enfriamiento = ESPERA_ENTRE_VOCES;
                if (dichas == 0) VecesSinLibro++;
                VecesDichasPorSuceso[cual] += dichas;
                UltimoSuceso = cual;
                UltimaClave = clave;
            }
            catch (Exception ex) { RegistroSistema.Fallo("VocesDeEventoSistema", ex); }
        }

        /// <summary>Una clave sin texto (o que devuelve su propio nombre) no se dice.</summary>
        private static bool TextoResuelto(string clave)
        {
            string texto = Language.GetTextValue(clave);
            return !string.IsNullOrWhiteSpace(texto) && texto != clave && !texto.EndsWith(clave)
                && !texto.Contains("Mods.AethonModPrueba.");
        }
    }
}
