using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// VozDeMuerteSistema — v6.248 — LA BURLA ANTE LA MUERTE.
    ///
    /// La carta de la v6.248: «a veces, cuando el jugador muera, el grimorio se
    /// burlará de ello, pero solo a veces: de cada 10 muertes del jugador el
    /// grimorio se burla 1, usando la librería de ecos, ya que el grimorio
    /// siempre le habla directamente a la mente, nunca por chat normal».
    ///
    /// LA REGLA: cada muerte del portador con el grimorio A MANO (barra rápida
    /// — la misma puerta de todas las voces del libro) cuenta en un BLOQUE de
    /// diez. Cada bloque tiene UN turno de burla, sorteado al empezar el bloque
    /// entre sus diez muertes: la tasa es exacta (una de cada diez) pero el
    /// momento no se puede predecir. Morir con el libro guardado no cuenta:
    /// el libro duerme y la muerte pasa de largo. La cuenta vive en la partida
    /// (al cerrar el mundo se empieza de nuevo) y es de cada jugador.
    ///
    /// QUIÉN LO OYE: solo el jugador que muere, por la biblioteca de ecos
    /// (EcoRed.HablarAlPortador: directa en partida única, paquete propio en
    /// multijugador), en el mismo tono de susurro de los eventos. NUNCA por
    /// chat: no se toca Main.NewText ni los anuncios de EcoRed.
    ///
    /// DENTRO del mundo interior calla, como todas las voces de fuera: allí
    /// manda el set exclusivo del interior (SubmundoGrimorio.VozInteriorActiva).
    ///
    /// LOS TEXTOS viven en el hjson (Eco.Burla.Muerte1..6), en es-ES y en-US;
    /// una clave que no resuelva no se dice. Todo el cuerpo va en try/catch con
    /// RegistroSistema.Fallo: una burla perdida nunca puede tumbar un servidor.
    /// </summary>
    public class VozDeMuerteSistema : ModSystem
    {
        // La clave base se pide por su nombre literal para que la auditoría de
        // localización (paridad_localizacion) compruebe que existe en los dos idiomas.
        public const string ClaveBase = "Mods.AethonModPrueba.Eco.Burla.Muerte";
        public const int Variantes = 6;
        public const int MuertesPorBloque = 10;

        private static readonly Color Tinte = new Color(176, 146, 206);

        private static readonly int[] _muertes = new int[Main.maxPlayers];   // 0..9: las del bloque en curso
        private static readonly int[] _turno = new int[Main.maxPlayers];     // 1..10: en qué muerte del bloque se burla
        private static readonly bool[] _estabaMuerto = new bool[Main.maxPlayers];

        // LA AUDITORÍA (el arnés las lee; el servidor dedicado no tiene pantalla)
        /// <summary>Muertes que contaron (con el libro a la mano y fuera del interior).</summary>
        public static int MuertesContadas;
        /// <summary>Veces que el libro se burló (una voz entregada por cada una).</summary>
        public static int VecesBurladas;
        /// <summary>Muertes con el libro guardado: no cuentan.</summary>
        public static int MuertesSinLibro;
        /// <summary>Muertes dentro del mundo interior: no cuentan (allí manda la voz del interior).</summary>
        public static int MuertesEnElInterior;
        /// <summary>Veces que el turno tocó pero la clave no tenía texto (no se dice nada).</summary>
        public static int VecesSinTexto;
        /// <summary>El número de muerte contada (1, 2, 3…) en que dijo cada burla (para el arnés).</summary>
        public static readonly List<int> BurlasDichas = new List<int>();
        public static string UltimaClave = "";
        /// <summary>Las muertes del bloque en curso de un jugador (para el arnés).</summary>
        public static int MuertesDelBloque(int quien) { return quien >= 0 && quien < Main.maxPlayers ? _muertes[quien] : -1; }
        /// <summary>El turno de burla del bloque en curso (0 si el bloque aún no empezó).</summary>
        public static int TurnoDelBloque(int quien) { return quien >= 0 && quien < Main.maxPlayers ? _turno[quien] : -1; }

        public override void ClearWorld()
        {
            Array.Clear(_muertes, 0, Main.maxPlayers);
            Array.Clear(_turno, 0, Main.maxPlayers);
            Array.Clear(_estabaMuerto, 0, Main.maxPlayers);
            MuertesContadas = 0; VecesBurladas = 0; MuertesSinLibro = 0; MuertesEnElInterior = 0; VecesSinTexto = 0;
            BurlasDichas.Clear();
            UltimaClave = "";
        }

        public override void PostUpdateWorld()
        {
            try
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active)
                    {
                        // El hueco quedó libre: la cuenta no se le hereda al que venga.
                        _muertes[i] = 0; _turno[i] = 0; _estabaMuerto[i] = false;
                        continue;
                    }
                    bool ahora = p.dead;
                    bool antes = _estabaMuerto[i];
                    _estabaMuerto[i] = ahora;
                    if (ahora && !antes) Muerte(p);
                }
            }
            catch (Exception ex) { RegistroSistema.Fallo("VozDeMuerteSistema", ex); }
        }

        /// <summary>El flanco de subida de la muerte de un jugador: aquí se cuenta y, si es el turno, se burla.</summary>
        private static void Muerte(Player p)
        {
            if (!EcoSistema.TieneLibroVisible(p)) { MuertesSinLibro++; return; }
            if (SubmundoGrimorio.VozInteriorDe(p)) { MuertesEnElInterior++; return; }

            int quien = p.whoAmI;
            int numero = _muertes[quien] + 1;          // 1..10 dentro del bloque
            _muertes[quien] = numero;
            MuertesContadas++;
            if (_turno[quien] < 1) _turno[quien] = Main.rand.Next(1, MuertesPorBloque + 1);   // el turno se sortea al empezar el bloque

            if (numero == _turno[quien]) Burlar(p, numero);

            if (numero >= MuertesPorBloque)
            {
                _muertes[quien] = 0;    // el bloque se cierra: el siguiente sortea otro turno
                _turno[quien] = 0;
            }
        }

        private static void Burlar(Player p, int numero)
        {
            string clave = LibreriaDeEcos.ElegirClave(ClaveBase, Variantes);
            if (!TextoResuelto(clave))
            {
                VecesSinTexto++;
                RegistroSistema.Aviso("VozDeMuerteSistema", "clave sin texto, no se dice: " + clave);
                return;
            }
            EcoRed.HablarAlPortador(p, clave, Tinte, rugido: false, escala: 0.56f, prioridad: true);
            VecesBurladas++;
            BurlasDichas.Add(MuertesContadas);
            UltimaClave = clave;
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
