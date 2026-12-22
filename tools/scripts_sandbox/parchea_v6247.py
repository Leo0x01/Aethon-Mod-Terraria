#!/usr/bin/env python3
"""parchea_v6247.py — aplica la v6.247 sobre un árbol limpio de la v6.246 publicada.

  python3 /home/z/my-project/scripts/parchea_v6247.py --revisar   # solo comprueba los anclajes, no escribe
  python3 /home/z/my-project/scripts/parchea_v6247.py            # escribe todo

Crea dos sistemas nuevos (las voces de los eventos de Terraria y el grito de
fase con ondas de mapa entero), engancha el grito en el dios, añade las 28
frases en los dos idiomas, sube la versión a 6.247 y deja los dos bancos del
arnés (eventos247 y grito247) con su lista de catorce bancos.
No corre mientras haya una lista de bancos en marcha (el arnés se recompila
en cada banco y no puede cambiar a mitad)."""
import os
import re
import subprocess
import sys
from pathlib import Path

REPO = Path('/home/z/my-project/Aethon-Mod-Terraria')
MOD = REPO / 'AethonMod'
REVISAR = '--revisar' in sys.argv

VOCES = r'''using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Systems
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
            public string Clave;     // la base: Mods.AethonMod.Eco.Evento.<Nombre>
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
            new Suceso("Mods.AethonMod.Eco.Evento.LunaDeSangre", 3, 230, 90, 100),
            new Suceso("Mods.AethonMod.Eco.Evento.Eclipse", 3, 150, 110, 200),
            new Suceso("Mods.AethonMod.Eco.Evento.LunaDeCalabaza", 3, 255, 160, 70),
            new Suceso("Mods.AethonMod.Eco.Evento.LunaGelida", 3, 150, 220, 255),
            new Suceso("Mods.AethonMod.Eco.Evento.LluviaDeSlime", 3, 120, 230, 120),
            new Suceso("Mods.AethonMod.Eco.Evento.Lluvia", 2, 140, 170, 220),
            new Suceso("Mods.AethonMod.Eco.Evento.Gobelinos", 2, 140, 200, 110),
            new Suceso("Mods.AethonMod.Eco.Evento.LegionDeEscarcha", 2, 190, 230, 255),
            new Suceso("Mods.AethonMod.Eco.Evento.Piratas", 2, 230, 200, 120),
            new Suceso("Mods.AethonMod.Eco.Evento.Marcianos", 2, 160, 240, 190),
            new Suceso("Mods.AethonMod.Eco.Evento.Pilares", 3, 210, 150, 255),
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
                if (SubmundoGrimorio.VozInteriorActiva) return;   // dentro del mundo interior habla SU voz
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
                && !texto.Contains("Mods.AethonMod.");
        }
    }
}
'''

GRITO = r'''using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using AethonMod.Content.Systems;

namespace AethonMod.Content.VFX
{
    /// <summary>
    /// GritoDeFase — v6.247 — EL GRITO QUE OCUPA TODO EL MAPA.
    ///
    /// La carta: «lo que el jefe necesita para identificar que cambia de fase
    /// es un grito del jefe con ondas expansivas que ocupen todo el mapa, y
    /// efectos visuales que salgan del jefe, en cada fase más poderoso y así
    /// en sus 3 fases».
    ///
    /// La onda de PantallaLib (OndaExpansiva) vive en la interfaz y no pasa de
    /// 3000 px: no puede cruzar un mundo de 134 400 px de ancho. Este sistema
    /// dibuja las ondas EN EL MUNDO (PostDrawTiles, por debajo de jefes y
    /// jugadores): anillos que nacen en el dios y corren a VELOCIDAD px por
    /// tick hasta cubrir la diagonal entera del mapa (unos 9–12 s según el
    /// tamaño del mundo). Cada fase suma frentes y grosor: la 1 lanza dos
    /// anillos dorados, la 2 tres violetas y la 3 cuatro carmesí.
    ///
    /// CUÁNDO LLEGA: cuando el frente alcanza al jugador local, la pantalla
    /// tiembla, destella y el rugido suena a todo volumen SIN posición: el
    /// jugador que esté al otro lado del mundo lo oye cuando la onda lo
    /// alcanza, no antes.
    ///
    /// EL ANFITRIÓN: el servidor dedicado solo cuenta (Veces[fase]); el
    /// anfitrión de una partida multijugador (que sí tiene pantalla) ve sus
    /// propias ondas. Los demás clientes no reciben el grito por red: lo
    /// deducen del cambio de fase que ya viaja en ReceiveExtraAI del dios
    /// (AethonSelladoMotorDivino).
    ///
    /// Todo el dibujo va en su propio lote aditivo, con try/catch y el sello
    /// _roto de la casa (SistemaDeEstelas): un fallo de dibujo se apaga a sí
    /// mismo y nunca arrastra el frame.
    /// </summary>
    public class GritoDeFase : ModSystem
    {
        /// <summary>Píxeles por tick que corre cada frente (12 000 px por segundo).</summary>
        public const float VELOCIDAD = 200f;

        private struct Frente
        {
            public Vector2 Centro;
            public int Fase;
            public int Tick;       // desde que nació este frente (negativo: aún en la espera)
            public float Escala;
            public bool Pasada;    // ya alcanzó al jugador local
        }

        // Retardo (ticks) y escala de cada frente, por fase: la 3 es la más ancha y la más repetida
        private static readonly float[][] Retardos =
        {
            new float[0], new float[] { 0f, 14f }, new float[] { 0f, 12f, 26f }, new float[] { 0f, 10f, 22f, 38f },
        };
        private static readonly float[][] Escalas =
        {
            new float[0], new float[] { 1f, 0.45f }, new float[] { 1f, 0.8f, 0.45f }, new float[] { 1.15f, 1f, 0.8f, 0.5f },
        };
        private static readonly Color[] Tintes =
        {
            Color.White,
            new Color(255, 186, 84),     // fase 1: oro
            new Color(196, 150, 255),    // fase 2: violeta
            new Color(255, 92, 92),      // fase 3: carmesí
        };

        private static readonly List<Frente> _vivos = new List<Frente>();
        private static Vector2 _epicentro;
        private static int _rayosTick = -1;   // ticks desde el último grito (los rayos viven 24; -1: ninguno)
        private static int _rayosFase;
        private static bool _roto;

        // LA AUDITORÍA (el arnés las lee; el servidor dedicado no dibuja)
        /// <summary>Gritos que han sonado por fase (índice 1..3).</summary>
        public static readonly int[] Veces = new int[4];
        public static int UltimaFase;

        /// <summary>La diagonal del mapa en píxeles, con margen: la onda termina fuera de las cuatro esquinas.</summary>
        public static float RadioMaximo()
        {
            double ancho = (double)Main.maxTilesX * 16.0, alto = (double)Main.maxTilesY * 16.0;
            return (float)(Math.Sqrt(ancho * ancho + alto * alto) + 2000.0);
        }

        /// <summary>Hasta dónde ha llegado un frente al cabo de tantos ticks.</summary>
        public static float RadioDe(int tick) { return Math.Max(0, tick) * VELOCIDAD; }

        /// <summary>Cuántos frentes lanza cada fase (1..3).</summary>
        public static int FrentesDe(int fase) { return fase < 1 || fase > 3 ? 0 : Retardos[fase].Length; }

        public override void ClearWorld()
        {
            _vivos.Clear();
            _rayosTick = -1;
            _rayosFase = 0;
            Array.Clear(Veces, 0, Veces.Length);
            UltimaFase = 0;
        }

        /// <summary>
        /// EL GRITO. Lo llama el dios una sola vez por fase (DetonarElGrito, en
        /// el motor del dios, es quien decide; esto solo obedece).
        /// </summary>
        public static void Detonar(Vector2 centro, int fase)
        {
            try
            {
                if (fase < 1) return;
                if (fase > 3) fase = 3;
                Veces[fase]++;
                UltimaFase = fase;
                _epicentro = centro;
                // El servidor dedicado no tiene pantalla: solo cuenta.
                if (Main.dedServ || Main.gameMenu) return;

                for (int i = 0; i < Retardos[fase].Length; i++)
                    _vivos.Add(new Frente
                    {
                        Centro = centro, Fase = fase, Tick = -(int)Retardos[fase][i],
                        Escala = Escalas[fase][i], Pasada = false,
                    });
                _rayosTick = 0;
                _rayosFase = fase;

                // LO QUE SALE DEL DIOS: la bocanada de polvo dorado
                int polvos = 30 + 20 * fase;
                for (int i = 0; i < polvos; i++)
                {
                    Vector2 vel = Vector2.UnitY.RotatedByRandom(Math.PI * 2.0) * (2f + (float)Main.rand.NextDouble() * 6f * fase);
                    Dust d = Dust.NewDustPerfect(centro + new Vector2(Main.rand.Next(-40, 40), Main.rand.Next(-40, 40)),
                        DustID.GoldFlame, vel, 0, Tintes[fase], 1.2f + 0.3f * fase);
                    d.noGravity = true;
                    d.noLight = true;
                }
                Pantalla.Flash(Tintes[fase], 0.35f + 0.1f * fase, 0.5f + 0.12f * fase);
                Pantalla.Sacudir(6f + 2f * fase, 0.6f + 0.15f * fase, "Sellado-grito-" + fase);
                Pantalla.Vineta(0.5f + 0.15f * fase, 1.6f + 0.3f * fase);
                Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/Sellado_Rugido")
                {
                    Volume = 1f, MaxInstances = 1, Pitch = 0.25f - 0.15f * (fase - 1),
                }, centro);
            }
            catch (Exception ex) { RegistroSistema.Fallo("GritoDeFase.Detonar", ex); }
        }

        /// <summary>El avance de los frentes y su llegada al jugador local (todos los lados con pantalla).</summary>
        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.gameMenu) return;
            try
            {
                if (_rayosTick >= 0)
                {
                    _rayosTick++;
                    if (_rayosTick > 24) _rayosTick = -1;
                }
                if (_vivos.Count == 0) return;
                Player local = Main.player[Main.myPlayer];
                if (local == null || !local.active) return;
                Vector2 aqui = local.Center;
                float maximo = RadioMaximo();
                for (int i = _vivos.Count - 1; i >= 0; i--)
                {
                    Frente f = _vivos[i];
                    f.Tick++;
                    float radio = RadioDe(f.Tick);
                    if (radio >= maximo) { _vivos.RemoveAt(i); continue; }
                    if (!f.Pasada && f.Tick >= 0 && radio >= Vector2.Distance(aqui, f.Centro))
                    {
                        f.Pasada = true;
                        // EL IMPACTO: la onda alcanza a este jugador donde esté
                        Pantalla.Sacudir(5f + 3f * f.Escala, 0.55f, "Sellado-grito-llega-" + f.Fase);
                        Pantalla.Flash(Tintes[f.Fase], 0.22f, 0.25f + 0.25f * f.Escala);
                        Pantalla.Vineta(0.3f + 0.2f * f.Escala, 0.9f);
                        // Solo el frente principal trae el rugido a todo volumen
                        if (f.Escala >= 1f)
                            Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/Sellado_Rugido")
                            {
                                Volume = 1f, MaxInstances = 1, Pitch = 0.25f - 0.15f * (f.Fase - 1),
                            });
                    }
                    _vivos[i] = f;
                }
            }
            catch (Exception ex) { RegistroSistema.Fallo("GritoDeFase.Llegada", ex); }
        }

        public override void PostDrawTiles()
        {
            if (Main.netMode == NetmodeID.Server || Main.dedServ || Main.gameMenu || _roto) return;
            if (_vivos.Count == 0 && _rayosTick < 0) return;
            try
            {
                SpriteBatch batch = Main.spriteBatch;
                batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None,
                    Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
                Vector2 pantalla = Main.screenPosition;
                Texture2D pixel = Terraria.GameContent.TextureAssets.MagicPixel.Value;

                // LOS RAYOS que salen del dios en el primer medio segundo
                if (_rayosTick >= 0 && _rayosTick <= 24)
                {
                    int n = 4 + 3 * _rayosFase;
                    for (int i = 0; i < n; i++)
                    {
                        var dado = new UnifiedRandom(_rayosTick / 3 * 7919 + i * 131 + _rayosFase * 17);
                        double angulo = dado.NextDouble() * Math.PI * 2.0;
                        float distancia = 320f + (float)dado.NextDouble() * 440f;
                        Vector2 fin = _epicentro + Vector2.UnitX.RotatedBy(angulo) * distancia;
                        LibreriaDeTormentas.Bolt(batch, _epicentro - pantalla, fin - pantalla, i * 131 + _rayosFase,
                            _rayosTick / 2, 5f + 2f * _rayosFase, Tintes[_rayosFase], Color.White, 0.8f, 6, 30f);
                    }
                }

                // LAS ONDAS: anillos en el mundo, uno por frente vivo
                Vector2 centroPantalla = new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
                float mediaDiagonal = (float)Math.Sqrt(centroPantalla.X * centroPantalla.X + centroPantalla.Y * centroPantalla.Y) + 80f;
                float maximo = RadioMaximo();
                for (int k = 0; k < _vivos.Count; k++)
                {
                    Frente f = _vivos[k];
                    if (f.Tick < 0) continue;
                    float radio = RadioDe(f.Tick);
                    if (radio < 8f) continue;
                    Color tinte = Tintes[f.Fase];
                    float fuerza = f.Escala * MathHelper.Clamp(1f - radio / maximo, 0.06f, 1f);
                    // El frente completo mientras cabe en pantalla; después, solo el arco que se ve
                    // (la pantalla es un círculo de radio «mediaDiagonal» alrededor de su centro)
                    Vector2 relativo = f.Centro - pantalla - centroPantalla;
                    double distancia = relativo.Length();
                    double a0, a1;
                    if (distancia < 1.0 || distancia + radio <= mediaDiagonal)
                    {
                        a0 = 0.0; a1 = Math.PI * 2.0;   // el anillo entero cabe a la vista
                    }
                    else
                    {
                        double rumbo = Math.Atan2(relativo.Y, relativo.X);
                        double coseno = (distancia * distancia + (double)radio * radio - (double)mediaDiagonal * mediaDiagonal)
                            / (2.0 * distancia * radio);
                        double medio = Math.Acos(MathHelper.Clamp((float)coseno, -1f, 1f));
                        if (medio < 0.02) continue;   // la pantalla quedó dentro del anillo: ya no se ve
                        a0 = rumbo - medio - 0.05; a1 = rumbo + medio + 0.05;
                    }
                    int tramos = (int)MathHelper.Clamp((float)((a1 - a0) * radio / 36.0), 6f, 420f);
                    float grosor = 9f * f.Escala + 3f;
                    for (int i = 0; i < tramos; i++)
                    {
                        double t0 = a0 + (a1 - a0) * i / tramos, t1 = a0 + (a1 - a0) * (i + 1) / tramos;
                        Vector2 p0 = f.Centro + radio * new Vector2((float)Math.Cos(t0), (float)Math.Sin(t0)) - pantalla;
                        Vector2 p1 = f.Centro + radio * new Vector2((float)Math.Cos(t1), (float)Math.Sin(t1)) - pantalla;
                        Vector2 mitad = (p0 + p1) * 0.5f;
                        Vector2 eje = p1 - p0;
                        float largo = eje.Length();
                        if (largo < 0.5f) continue;
                        float giro = (float)Math.Atan2(eje.Y, eje.X);
                        Color nucleo = tinte * fuerza;
                        Color halo = tinte * (fuerza * 0.28f);
                        batch.Draw(pixel, mitad, null, halo, giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, grosor * 4.2f), SpriteEffects.None, 0f);
                        batch.Draw(pixel, mitad, null, nucleo, giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, grosor), SpriteEffects.None, 0f);
                        // EL RASTRO: dos hilos finos por detrás del frente
                        batch.Draw(pixel, mitad + new Vector2(-(float)Math.Sin(giro), (float)Math.Cos(giro)) * grosor * 2.6f, null,
                            tinte * (fuerza * 0.35f), giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, 1.6f), SpriteEffects.None, 0f);
                        batch.Draw(pixel, mitad - new Vector2(-(float)Math.Sin(giro), (float)Math.Cos(giro)) * grosor * 2.6f, null,
                            tinte * (fuerza * 0.35f), giro, new Vector2(0.5f, 0.5f), new Vector2(largo * 1.08f, 1.6f), SpriteEffects.None, 0f);
                    }
                }
                batch.End();
            }
            catch (Exception ex)
            {
                _roto = true;
                RegistroSistema.Fallo("GritoDeFase.Dibujo", ex);
            }
        }
    }
}
'''

BANCO = r'''// AethonArnes/V6247.cs — LOS DOS BANCOS DE LA v6.247 (solo sandbox; NUNCA se publica).
//
//   modo «eventos247»: el grimorio comenta los eventos de Terraria. El banco
//   enciende y apaga las banderas de Terraria en el servidor y mide que cada
//   evento se detecte UNA vez al empezar, que no repita mientras dura, que dos
//   eventos a la vez se digan espaciados, que solo una de cada tres lluvias
//   hable, que sin el libro a la vista no se diga nada, que las 28 frases
//   tengan texto y que el mod no registre ningún fallo.
//   modo «grito247»: el grito del cambio de fase. El dios pelea de verdad
//   contra el muñeco: grita una vez al nacer, otra al entrar en la fase 2 y
//   otra en la 3; pedir el grito de una fase ya gritada no hace nada; las
//   ondas alcanzan las cuatro esquinas de los tres tamaños de mundo y cada
//   fase lanza más frentes que la anterior.
using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Players;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static bool _v247Cerrado;
        private static int _v247Bien, _v247Mal, _v247Tick, _v247Etapa, _v247Desde, _v247Presa = -1, _v247Dios = -1, _v247Fallos0;

        private static string Modo247 { get { return _modo == "grito247" ? "GRITO247" : "EVENTOS247"; } }

        private static void C247(string que, bool bien, string detalle = "")
        {
            _v247Bien += bien ? 1 : 0;
            _v247Mal += bien ? 0 : 1;
            Registrar("[v6.247] " + Modo247 + " · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }
        private static void Etapa247(int etapa) { _v247Etapa = etapa; _v247Desde = _v247Tick; }
        private static int T247() { return _v247Tick - _v247Desde; }
        private static bool Vencio247(int ticks) { return T247() > ticks; }
        private static NPC Dios247() { return _v247Dios >= 0 && _v247Dios < Main.maxNPCs ? Main.npc[_v247Dios] : null; }

        /// <summary>Espera una condición (como Vencio246): devuelve true cuando se cumple; si se pasa del plazo, la marca en rojo.</summary>
        private static bool Esperar247(Func<bool> condicion, int maximo, string que)
        {
            if (condicion()) return true;
            if (Vencio247(maximo)) Fallar247(que, "no llegó en " + maximo + " t · " + Cuadro247());
            return false;
        }

        private static void Fallar247(string que, string detalle)
        {
            C247(que, false, "etapa " + _v247Etapa + " · t+" + T247() + " · " + detalle);
            _v247Etapa = 99;
        }

        private static void Cerrar247()
        {
            _v247Cerrado = true;
            Registrar("v6.247 · " + Modo247 + " · RESUMEN: " + (_v247Bien + _v247Mal) + " comprobaciones · BIEN " + _v247Bien
                + " · MAL " + _v247Mal + " · resultado: " + (_v247Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v247Mal == 0 ? 0 : 7);
        }

        // ═══ EL BANCO DE LOS EVENTOS ═══
        private static readonly string[] Bases247 =
        {
            "LunaDeSangre", "Eclipse", "LunaDeCalabaza", "LunaGelida", "LluviaDeSlime", "Lluvia",
            "Gobelinos", "LegionDeEscarcha", "Piratas", "Marcianos", "Pilares",
        };
        private static readonly int[] Variantes247 = { 3, 3, 3, 3, 3, 2, 2, 2, 2, 2, 3 };

        private static int V247(int s) { return VocesDeEventoSistema.VecesPorSuceso[s]; }
        private static int D247(int s) { return VocesDeEventoSistema.VecesDichasPorSuceso[s]; }
        private static int TotalV247() { int n = 0; foreach (int v in VocesDeEventoSistema.VecesPorSuceso) n += v; return n; }
        private static int TotalD247() { int n = 0; foreach (int v in VocesDeEventoSistema.VecesDichasPorSuceso) n += v; return n; }
        private static string Cuadro247()
        {
            var sb = new System.Text.StringBuilder();
            for (int s = 0; s < Bases247.Length; s++) sb.Append(Bases247[s]).Append(' ').Append(V247(s)).Append('/').Append(D247(s)).Append(" · ");
            return sb.ToString() + "lluvias saltadas " + VocesDeEventoSistema.LluviasSaltadas + " · sin libro " + VocesDeEventoSistema.VecesSinLibro
                + " · sin texto " + VocesDeEventoSistema.VecesSinTexto + " · última clave " + VocesDeEventoSistema.UltimaClave;
        }
        private static void Lluvia247(bool encendida)
        {
            Main.raining = encendida;
            Main.rainTime = encendida ? 36000 : 0;
            Main.maxRaining = encendida ? 1f : 0f;
        }

        private static void PasoEventos247()
        {
            if (_v247Cerrado) return;
            _v247Tick++;
            try { BancoEventos247(); }
            catch (Exception ex)
            {
                C247("el banco de los eventos corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v247Etapa = 99;
            }
            if (_v247Etapa == 99 || _v247Tick > 60 * 60 * 3) Cerrar247();
        }

        private static void BancoEventos247()
        {
            if (_v247Presa >= 0)
            {
                Player vivo = Main.player[_v247Presa];
                if (vivo.active) { vivo.dead = false; vivo.statLife = vivo.statLifeMax2; }
            }
            switch (_v247Etapa)
            {
                case 0:
                {
                    ModSystem eventos, grito;
                    bool hay = ModContent.TryFind<ModSystem>("AethonMod", "VocesDeEventoSistema", out eventos);
                    bool hayGrito = ModContent.TryFind<ModSystem>("AethonMod", "GritoDeFase", out grito);
                    C247("el mod trae el sistema de voces de evento y el del grito de fase", hay && hayGrito, "voces " + hay + " · grito " + hayGrito);
                    if (!hay) { _v247Etapa = 99; return; }
                    for (int i = 0; i < Main.maxPlayers; i++) if (Main.player[i].active) { _v247Presa = i; break; }
                    Player p0 = Main.player[_v247Presa];
                    p0.statLifeMax2 = Math.Max(p0.statLifeMax2, 20000);
                    p0.statLife = p0.statLifeMax2;
                    p0.inventory[0] = Libro245(1);
                    _v247Fallos0 = RegistroSistema.TotalFallos;
                    C247("arranca limpio: ningún evento contado y el libro del muñeco en la barra rápida",
                        TotalV247() == 0 && TotalD247() == 0 && EcoSistema.TieneLibroVisible(p0), Cuadro247());
                    Etapa247(1);
                    break;
                }
                case 1:   // LA LUNA DE SANGRE QUE EMPIEZA
                {
                    if (T247() < 15) break;   // el sistema aprende el estado del mundo en su primer tick
                    // De día el juego apaga la luna de sangre en cada tic (Main.UpdateTime): primero se hace de noche.
                    if (T247() == 15) { Main.dayTime = false; Main.time = 0.0; Main.bloodMoon = true; }
                    if (!Esperar247(() => V247(0) >= 1 && D247(0) >= 1, 120, "la luna de sangre se dice al empezar")) break;
                    C247("la luna de sangre que empieza: UNA frase, al muñeco con el libro",
                        V247(0) == 1 && D247(0) == 1 && VocesDeEventoSistema.UltimaClave.StartsWith("Mods.AethonMod.Eco.Evento.LunaDeSangre"), Cuadro247());
                    Etapa247(2);
                    break;
                }
                case 2:   // MIENTRAS DURA, CALLA; LUEGO EL ECLIPSE (un evento de día)
                {
                    if (T247() < 100) break;
                    C247("mientras la luna de sangre sigue arriba, el grimorio no repite", V247(0) == 1 && D247(0) == 1 && Main.bloodMoon, Cuadro247());
                    Main.dayTime = true; Main.time = 0.0;     // de noche el juego apaga el eclipse en cada tic
                    Main.eclipse = true;
                    Etapa247(3);
                    break;
                }
                case 3:
                {
                    if (!Esperar247(() => V247(1) >= 1 && D247(1) >= 1, 120, "el eclipse que empieza de día")) break;
                    C247("el eclipse que empieza de día", V247(1) == 1 && D247(1) == 1, Cuadro247());
                    Main.dayTime = false; Main.time = 0.0;    // las lunas solo existen de noche
                    Main.snowMoon = true;
                    Main.slimeRain = true;
                    Main.slimeRainTime = 36000.0;
                    Etapa247(4);
                    break;
                }
                case 4:   // DOS EVENTOS A LA VEZ: LA LUNA GÉLIDA Y LA LLUVIA DE SLIME
                {
                    if (!Esperar247(() => V247(3) >= 1 && V247(4) >= 1, 120, "la luna gélida y la lluvia de slime se detectan")) break;
                    C247("la luna gélida y la lluvia de slime que empiezan a la vez: se detectan las dos", V247(3) == 1 && V247(4) == 1, Cuadro247());
                    if (!Esperar247(() => D247(3) + D247(4) >= 1, 120, "la primera de las dos frases")) break;
                    C247("dos eventos a la vez se dicen espaciados (de momento solo uno)", D247(3) + D247(4) == 1, "gélida " + D247(3) + " · slime " + D247(4));
                    Etapa247(5);
                    break;
                }
                case 5:
                {
                    if (!Esperar247(() => D247(3) >= 1 && D247(4) >= 1, 150, "la segunda frase llega espaciada")) break;
                    C247("la segunda frase llega un momento después, sin encimarse", D247(3) == 1 && D247(4) == 1, "gélida " + D247(3) + " · slime " + D247(4) + " · t+" + T247());
                    Main.snowMoon = false;
                    Main.slimeRain = false;
                    Lluvia247(true);
                    Etapa247(6);
                    break;
                }
                case 6:   // LA PRIMERA LLUVIA HABLA
                {
                    if (!Esperar247(() => V247(5) >= 1 && D247(5) >= 1, 150, "la primera lluvia llama al grimorio")) break;
                    C247("la primera lluvia llama al grimorio", V247(5) == 1 && D247(5) == 1 && VocesDeEventoSistema.LluviasSaltadas == 0, Cuadro247());
                    Lluvia247(false);
                    Etapa247(7);
                    break;
                }
                case 7: if (T247() < 10) break; Lluvia247(true); Etapa247(8); break;
                case 8:
                {
                    if (T247() < 10) break;
                    C247("la segunda lluvia no llama (solo una de cada tres)", V247(5) == 1 && VocesDeEventoSistema.LluviasSaltadas == 1, Cuadro247());
                    Lluvia247(false);
                    Etapa247(9);
                    break;
                }
                case 9: if (T247() < 10) break; Lluvia247(true); Etapa247(10); break;
                case 10:
                {
                    if (T247() < 10) break;
                    C247("la tercera lluvia tampoco", V247(5) == 1 && VocesDeEventoSistema.LluviasSaltadas == 2, Cuadro247());
                    Lluvia247(false);
                    Etapa247(11);
                    break;
                }
                case 11: if (T247() < 10) break; Lluvia247(true); Etapa247(12); break;
                case 12:
                {
                    if (!Esperar247(() => V247(5) >= 2 && D247(5) >= 2, 150, "la cuarta lluvia vuelve a llamar")) break;
                    C247("la cuarta lluvia vuelve a llamar al grimorio", V247(5) == 2 && D247(5) == 2 && VocesDeEventoSistema.LluviasSaltadas == 2, Cuadro247());
                    Lluvia247(false);
                    Main.dayTime = false; Main.time = 0.0;    // las lunas solo existen de noche
                    Main.pumpkinMoon = true;                 // junto a la invasión: dos eventos distintos a la vez
                    Main.invasionType = 1;
                    Main.invasionSize = 1000000;
                    Etapa247(13);
                    break;
                }
                case 13:   // LAS CUATRO INVASIONES (la primera, con la luna de calabaza)
                {
                    if (!Esperar247(() => V247(6) >= 1 && D247(6) >= 1 && V247(2) >= 1 && D247(2) >= 1, 200, "la invasión de los gobelinos y la luna de calabaza")) break;
                    C247("la invasión de los gobelinos y la luna de calabaza, a la vez, se dicen las dos", V247(6) == 1 && D247(6) == 1 && V247(2) == 1 && D247(2) == 1, Cuadro247());
                    Main.invasionType = 2;
                    Etapa247(14);
                    break;
                }
                case 14:
                {
                    if (!Esperar247(() => V247(7) >= 1 && D247(7) >= 1, 150, "la legión de escarcha")) break;
                    C247("la legión de escarcha", V247(7) == 1 && D247(7) == 1, Cuadro247());
                    Main.invasionType = 3;
                    Etapa247(15);
                    break;
                }
                case 15:
                {
                    if (!Esperar247(() => V247(8) >= 1 && D247(8) >= 1, 150, "los piratas")) break;
                    C247("los piratas", V247(8) == 1 && D247(8) == 1, Cuadro247());
                    Main.invasionType = 4;
                    Etapa247(16);
                    break;
                }
                case 16:
                {
                    if (!Esperar247(() => V247(9) >= 1 && D247(9) >= 1, 150, "los marcianos")) break;
                    C247("los marcianos", V247(9) == 1 && D247(9) == 1, Cuadro247());
                    Main.invasionType = 0;
                    NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(), (int)Main.player[_v247Presa].Center.X, (int)Main.player[_v247Presa].Center.Y - 320, NPCID.LunarTowerSolar);
                    NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(), (int)Main.player[_v247Presa].Center.X, (int)Main.player[_v247Presa].Center.Y - 320, NPCID.LunarTowerSolar);
                    NPC.TowerActiveSolar = true;
                    NPC.LunarApocalypseIsUp = true;
                    Etapa247(17);
                    break;
                }
                case 17:   // LOS PILARES
                {
                    if (!Esperar247(() => V247(10) >= 1 && D247(10) >= 1, 150, "los pilares del Apocalipsis Lunar")) break;
                    C247("los cuatro pilares del Apocalipsis Lunar", V247(10) == 1 && D247(10) == 1, Cuadro247());
                    for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == NPCID.LunarTowerSolar) Main.npc[i].active = false;
                    for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == NPCID.LunarTowerSolar) Main.npc[i].active = false;
                    NPC.TowerActiveSolar = false;
                    NPC.LunarApocalypseIsUp = false;
                    Etapa247(18);
                    break;
                }
                case 18:   // EL RECUENTO
                {
                    C247("doce eventos, doce frases: ni una más", TotalV247() == 12 && TotalD247() == 12
                        && VocesDeEventoSistema.VecesSinTexto == 0 && VocesDeEventoSistema.VecesSinLibro == 0, Cuadro247());
                    Main.player[_v247Presa].inventory[0].TurnToAir();
                    Main.pumpkinMoon = false;
                    Main.bloodMoon = true;
                    Etapa247(19);
                    break;
                }
                case 19:   // SIN EL LIBRO A LA VISTA NO SE HABLA
                {
                    if (!Esperar247(() => V247(0) >= 2 && VocesDeEventoSistema.VecesSinLibro >= 1, 200, "el evento sin libro se nota y no se habla")) break;
                    C247("sin el grimorio a la vista en la barra, el evento se nota pero no se habla",
                        V247(0) == 2 && D247(0) == 1 && VocesDeEventoSistema.VecesSinLibro == 1, Cuadro247());
                    Main.bloodMoon = false;
                    Etapa247(20);
                    break;
                }
                case 20:   // LOS TEXTOS Y LOS FALLOS
                {
                    int sinTexto = 0;
                    string falta = "";
                    for (int s = 0; s < Bases247.Length; s++)
                        for (int n = 1; n <= Variantes247[s]; n++)
                        {
                            string clave = "Mods.AethonMod.Eco.Evento." + Bases247[s] + n;
                            if (Language.GetTextValue(clave) == clave) { sinTexto++; falta += clave + " "; }
                        }
                    C247("las 28 frases de evento tienen texto en el idioma del servidor", sinTexto == 0, "sin texto " + sinTexto + (falta.Length > 0 ? " · " + falta : ""));
                    C247("ningún fallo del mod durante el banco", RegistroSistema.TotalFallos == _v247Fallos0, "fallos " + _v247Fallos0 + " → " + RegistroSistema.TotalFallos);
                    _v247Etapa = 99;
                    break;
                }
            }
        }

        // ═══ EL BANCO DEL GRITO ═══
        private static int G247(int fase) { return GritoDeFase.Veces[fase]; }

        private static void PasoGrito247()
        {
            if (_v247Cerrado) return;
            _v247Tick++;
            try { BancoGrito247(); }
            catch (Exception ex)
            {
                C247("el banco del grito corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v247Etapa = 99;
            }
            if (_v247Etapa == 99 || _v247Tick > 60 * 60 * 3) Cerrar247();
        }

        private static void BancoGrito247()
        {
            NPC dios = Dios247();
            if (_v247Presa >= 0)
            {
                Player presa = Main.player[_v247Presa];
                if (presa.active) { presa.dead = false; presa.statLife = presa.statLifeMax2; }
            }
            switch (_v247Etapa)
            {
                case 0:
                {
                    for (int i = 0; i < Main.maxPlayers; i++) if (Main.player[i].active) { _v247Presa = i; break; }
                    Player p0 = Main.player[_v247Presa];
                    p0.statLifeMax2 = Math.Max(p0.statLifeMax2, 20000);
                    p0.statLife = p0.statLifeMax2;
                    C247("antes de nacer, el dios no ha gritado", G247(1) == 0 && G247(2) == 0 && G247(3) == 0,
                        "fase 1 " + G247(1) + " · 2 " + G247(2) + " · 3 " + G247(3));
                    _v247Dios = NPC.NewNPC(p0.GetSource_FromThis(), (int)p0.Center.X, (int)p0.Center.Y - 300,
                        ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
                    Main.npc[_v247Dios].target = _v247Presa;
                    _v247Fallos0 = RegistroSistema.TotalFallos;
                    Etapa247(1);
                    break;
                }
                case 1:   // EL PRIMER GRITO: AL NACER
                {
                    if (dios == null || !dios.active) { Fallar247("el dios nace y sigue en pelea", "sin dios"); break; }
                    if (dios.ai[0] == 1f || dios.ai[1] >= 300f)
                    {
                        C247("al nacer, con la mirada abierta, el dios grita UNA vez (fase 1)", G247(1) == 1 && GritoDeFase.UltimaFase == 1,
                            "gritos " + G247(1) + " · cine " + dios.ai[1] + " t · estado " + dios.ai[0]);
                        Etapa247(2);
                    }
                    else if (Vencio247(900)) Fallar247("el nacimiento del dios termina", "cine " + dios.ai[1] + " t · estado " + dios.ai[0]);
                    break;
                }
                case 2:   // LA FASE 2
                {
                    if (dios == null || !dios.active) { Fallar247("el dios sigue en pelea", "sin dios"); break; }
                    if (T247() == 20) dios.life = (int)(dios.lifeMax * 0.60f);
                    if (Entero246(dios.ModNPC, "_mFaseVida") >= 2)
                    {
                        C247("al entrar en la fase 2 el dios grita UNA vez", G247(2) == 1 && G247(1) == 1 && GritoDeFase.UltimaFase == 2,
                            "gritos 1 " + G247(1) + " · 2 " + G247(2) + " · t+" + T247());
                        Etapa247(3);
                    }
                    else if (Vencio247(400)) Fallar247("el 60 % de vida abre la fase 2", Estado246(dios));
                    break;
                }
                case 3:   // NO SE REPITE
                {
                    if (T247() < 30) break;
                    MethodInfo gritar = typeof(global::AethonMod.Content.NPCs.AethonSellado).GetMethod("DetonarElGrito", B246);
                    gritar.Invoke(dios.ModNPC, new object[] { 2 });
                    gritar.Invoke(dios.ModNPC, new object[] { 1 });
                    C247("pedir el grito de una fase ya gritada no hace nada", G247(1) == 1 && G247(2) == 1,
                        "gritos 1 " + G247(1) + " · 2 " + G247(2));
                    Etapa247(4);
                    break;
                }
                case 4:   // LA FASE 3
                {
                    if (dios == null || !dios.active) { Fallar247("el dios sigue en pelea", "sin dios"); break; }
                    if (T247() == 10) dios.life = (int)(dios.lifeMax * 0.30f);
                    if (Entero246(dios.ModNPC, "_mFaseVida") >= 3)
                    {
                        C247("al entrar en la fase 3 el dios grita UNA vez", G247(3) == 1 && G247(2) == 1 && G247(1) == 1 && GritoDeFase.UltimaFase == 3,
                            "gritos 1 " + G247(1) + " · 2 " + G247(2) + " · 3 " + G247(3) + " · t+" + T247());
                        Etapa247(5);
                    }
                    else if (Vencio247(400)) Fallar247("el 30 % de vida abre la fase 3", Estado246(dios));
                    break;
                }
                case 5:   // LA GEOMETRÍA: TODO EL MAPA, EN LOS TRES TAMAÑOS DE MUNDO
                {
                    double ancho = (double)Main.maxTilesX * 16.0, alto = (double)Main.maxTilesY * 16.0;
                    double diagonal = Math.Sqrt(ancho * ancho + alto * alto);
                    C247("la onda alcanza las cuatro esquinas de este mundo", GritoDeFase.RadioMaximo() >= diagonal,
                        "radio máximo " + GritoDeFase.RadioMaximo().ToString("F0") + " px · diagonal " + diagonal.ToString("F0") + " px");
                    double grande = Math.Sqrt((8400.0 * 16.0) * (8400.0 * 16.0) + (2400.0 * 16.0) * (2400.0 * 16.0));
                    int ticksGrande = (int)Math.Ceiling(grande / GritoDeFase.VELOCIDAD);
                    C247("en el mapa grande (8400 × 2400) la onda lo cubre entero en menos de 12 segundos",
                        GritoDeFase.RadioDe(ticksGrande) >= grande && ticksGrande <= 720,
                        "diagonal " + grande.ToString("F0") + " px · " + ticksGrande + " t · " + (GritoDeFase.VELOCIDAD * 60f).ToString("F0") + " px por segundo");
                    C247("cada fase lanza más frentes que la anterior",
                        GritoDeFase.FrentesDe(1) == 2 && GritoDeFase.FrentesDe(2) == 3 && GritoDeFase.FrentesDe(3) == 4,
                        "fase 1 " + GritoDeFase.FrentesDe(1) + " · 2 " + GritoDeFase.FrentesDe(2) + " · 3 " + GritoDeFase.FrentesDe(3));
                    Etapa247(6);
                    break;
                }
                case 6:   // UN SOLO GRITO POR FASE AUNQUE LA PELEA SIGA
                {
                    if (T247() < 300) break;
                    C247("tras 300 t más de pelea, cada fase sigue teniendo un solo grito", G247(1) == 1 && G247(2) == 1 && G247(3) == 1,
                        "gritos 1 " + G247(1) + " · 2 " + G247(2) + " · 3 " + G247(3));
                    C247("ningún fallo del mod durante el banco", RegistroSistema.TotalFallos == _v247Fallos0, "fallos " + _v247Fallos0 + " → " + RegistroSistema.TotalFallos);
                    if (dios != null && dios.active) { dios.life = 0; dios.checkDead(); }
                    _v247Etapa = 99;
                    break;
                }
            }
        }
    }
}
'''

LISTA = '''#!/usr/bin/env bash
# repite_bancos_v6247.sh — corre los CATORCE bancos de la casa sobre el .tmod
# FINAL de la v6.247 (el que se entrega), uno detrás de otro. El resumen queda
# en arnes/salida/bancos_finales_v6247.txt.
#
# Los doce de la v6.246 más los dos nuevos de esta versión: eventos247 (las
# frases del grimorio en los eventos de Terraria) y grito247 (el grito de
# cambio de fase con ondas que ocupan todo el mapa).
set -u
REPO=/home/z/my-project/Aethon-Mod-Terraria
SALIDA=/home/z/my-project/arnes/salida
RESUMEN=$SALIDA/bancos_finales_v6247.txt
cd "$REPO" || exit 2
mkdir -p "$SALIDA"
: > "$RESUMEN"
md5sum "$HOME/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod" >> "$RESUMEN"
ROJOS=0
while read -r nombre modo segundos; do
  [ -z "$nombre" ] && continue
  bash tools/arnes_v6227.sh "$nombre" "$modo" "$segundos" > "/tmp/banco_${nombre}.log" 2>&1
  rc=$?
  [ "$rc" = "0" ] || ROJOS=$((ROJOS + 1))
  printf '%-14s ' "$nombre" >> "$RESUMEN"
  grep -m1 -o "RESUMEN: .*" "$SALIDA/${nombre}_informe.txt" >> "$RESUMEN" || echo "SIN RESUMEN" >> "$RESUMEN"
  grep -m1 "→ ARNÉS" "/tmp/banco_${nombre}.log" | sed 's/^ *//' >> "$RESUMEN"
  grep -m1 -o "excepciones ajenas a la sonda en el servidor: [0-9]*" "/tmp/banco_${nombre}.log" >> "$RESUMEN"
done <<'LISTA'
llegada240 llegada240 130
definitivo238 definitivo238 200
figuras233 figuras233 60
recuerdo222 recuerdo222 90
guardado guardado 60
vidadios vidadios 60
red red 60
vacio vacio 60
densidad densidad 240
cima244 cima244 60
hambre245 hambre245 90
fases246 fases246 170
eventos247 eventos247 60
grito247 grito247 150
LISTA
echo "bancos en rojo: $ROJOS" >> "$RESUMEN"
echo LISTO >> "$RESUMEN"
[ "$ROJOS" = "0" ] || exit 1
'''

FRASES = {
    'es-ES': [
        ('LunaDeSangre', [
            'La luna sabe a hierro esta noche. Algo en ti también.',
            'No es la luna la que mira: son los que la miran. Tú, sobre todo.',
            'Roja otra vez. Bebe, que yo ya comí.',
        ]),
        ('Eclipse', [
            'El sol se ha cerrado. Yo nunca cierro.',
            'Un ojo tapado no es un ojo muerto. Lo digo por experiencia.',
            'Quédate a la sombra: lo que sale hoy no debe confundirte conmigo.',
        ]),
        ('LunaDeCalabaza', [
            'Huele a huecos y a risa podrida. No te rías.',
            'Las calabazas de esta noche tienen dientes. Como yo.',
            'Vienen de la tierra hueca. Vuelve a casa con las manos llenas.',
        ]),
        ('LunaGelida', [
            'El frío de esta noche no es de este mundo. No lo inspires.',
            'Los muertos que llegan con el hielo no sienten hambre. Qué envidia.',
            'Escarcha en mis páginas. Alguien quiere que me calle.',
        ]),
        ('LluviaDeSlime', [
            'Llueve gelatina. El cielo está enfermo.',
            'De esa lluvia nace un rey sin huesos. Yo aún tengo hueco.',
            'No te quedes quieto: aquí lo que cae se acumula.',
        ]),
        ('Lluvia', [
            'Llueve. El agua no borra la tinta: la corre.',
            'Otra vez el cielo llorando. Yo no sé llorar. Sé esperar.',
        ]),
        ('Gobelinos', [
            'Vienen los pequeños verdes. Huelen a miedo y a hierro barato.',
            'Un ejército entero y ninguno sabe leer. Qué triste.',
        ]),
        ('LegionDeEscarcha', [
            'Legiones de escarcha: caminan, pero ya están frías.',
            'El invierno ha aprendido a formar filas.',
        ]),
        ('Piratas', [
            'Barcos. Cañones. Oro. Lo del oro me interesa.',
            'Los piratas buscan un mapa. Yo soy un mapa. Qué tentación.',
        ]),
        ('Marcianos', [
            'Luces en el cielo que no son estrellas. Al fin, compañía.',
            'Vienen de arriba. Yo también, aunque ya no me acuerde.',
        ]),
        ('Pilares', [
            'Cuatro torres. Cuatro mareas. La luna se prepara, y tú también.',
            'Algo enorme se asoma detrás de la luna. Lo conozco: sabe a antiguo.',
            'Las torres cantan en un idioma que casi recuerdo.',
        ]),
    ],
    'en-US': [
        ('LunaDeSangre', [
            'The moon tastes of iron tonight. So does something in you.',
            'It is not the moon that watches: it is the ones who watch it. You, above all.',
            'Red again. Drink up; I have already eaten.',
        ]),
        ('Eclipse', [
            'The sun has shut its eye. I never shut mine.',
            'A covered eye is not a dead eye. I speak from experience.',
            'Stay in the shade: what comes out today must not mistake you for me.',
        ]),
        ('LunaDeCalabaza', [
            'It smells of hollows and rotten laughter. Do not laugh.',
            "Tonight's pumpkins have teeth. Like me.",
            'They crawl out of the hollow earth. Come home with your hands full.',
        ]),
        ('LunaGelida', [
            "Tonight's cold does not belong to this world. Do not breathe it in.",
            'The dead that come with the ice feel no hunger. How I envy them.',
            'Frost on my pages. Someone wants me quiet.',
        ]),
        ('LluviaDeSlime', [
            'It is raining jelly. The sky is sick.',
            'A boneless king is born from that rain. I still have room.',
            'Do not stand still: what falls here piles up.',
        ]),
        ('Lluvia', [
            'Rain. Water does not erase ink: it spreads it.',
            'The sky is crying again. I cannot cry. I can wait.',
        ]),
        ('Gobelinos', [
            'The little green ones are coming. They smell of fear and cheap iron.',
            'A whole army and not one of them can read. Sad.',
        ]),
        ('LegionDeEscarcha', [
            'Frost legions: they march, but they are already cold.',
            'Winter has learned to form ranks.',
        ]),
        ('Piratas', [
            'Ships. Cannons. Gold. The gold interests me.',
            'The pirates are looking for a map. I am a map. Such a temptation.',
        ]),
        ('Marcianos', [
            'Lights in the sky that are not stars. Company, at last.',
            'They come from above. So did I, though I no longer remember.',
        ]),
        ('Pilares', [
            'Four towers. Four tides. The moon is getting ready, and so are you.',
            'Something enormous peeks out from behind the moon. I know it: it tastes ancient.',
            'The towers sing in a language I almost remember.',
        ]),
    ],
}


def bloque_evento(idioma):
    lineas = ['\tEvento: {']
    for base, frases in FRASES[idioma]:
        for n, frase in enumerate(frases, 1):
            lineas.append('\t\t%s%d: "%s"' % (base, n, frase.replace('"', '\\"')))
    lineas.append('\t}')
    lineas.append('')
    return lineas


def leer(ruta):
    return ruta.read_text(encoding='utf-8')


def escribir(ruta, texto):
    print('escribe', ruta.relative_to(REPO))
    if not REVISAR:
        ruta.write_text(texto, encoding='utf-8')


def cambiar(texto, viejo, nuevo, nombre, veces=1):
    n = texto.count(viejo)
    if n != veces:
        raise SystemExit('ANCLAJE "%s": esperado %d vez/veces, encontrado %d' % (nombre, veces, n))
    return texto.replace(viejo, nuevo)


def main():
    en_marcha = subprocess.run(['pgrep', '-f', 'repite_bancos_v62'], capture_output=True, text=True).stdout.strip()
    if en_marcha:
        raise SystemExit('Hay una lista de bancos en marcha (pid %s): el arnés no se toca hasta que termine' % en_marcha.split()[0])
    nuevo_voces = MOD / 'Content/Systems/VocesDeEventoSistema.cs'
    nuevo_grito = MOD / 'Content/VFX/GritoDeFase.cs'
    nuevo_banco = REPO / 'tools/arnes_v6224/V6247.cs'
    if '--solo-nuevos' in sys.argv:
        # Solo los dos sistemas nuevos (para cuando el resto ya está aplicado)
        escribir(nuevo_voces, VOCES)
        escribir(nuevo_grito, GRITO)
        return
    for ruta in (nuevo_voces, nuevo_grito, nuevo_banco):
        if ruta.exists():
            raise SystemExit('ya existe %s: la v6.247 ya está aplicada' % ruta)
    # ── 0) los dos sistemas nuevos ──
    escribir(nuevo_voces, VOCES)
    escribir(nuevo_grito, GRITO)

    # ── 1) el motor del dios ──
    motor = MOD / 'Content/NPCs/AethonSelladoMotorDivino.cs'
    t = leer(motor)
    t = cambiar(t, '        private int _mRugido;\n',
                '        private int _mRugido;\n'
                '        private int _mGritoFase;                      // v6.247 — la última fase cuyo grito ya sonó (0: ninguna)\n'
                '        private bool _mRedVisto;                      // v6.247 — este cliente ya recibió al dios por red (el grito suena solo en los cambios)\n',
                'campo _mRugido')
    metodo = (
        '        /// <summary>\n'
        '        /// v6.247 — EL GRITO DEL CAMBIO DE FASE. Cada fase tiene UN grito (el de la\n'
        '        /// fase 1 suena con la mirada del nacimiento, en Nacer); pedir el de una fase ya\n'
        '        /// gritada no hace nada. Las ondas que ocupan todo el mapa viven en GritoDeFase.\n'
        '        /// </summary>\n'
        '        private void DetonarElGrito(int fase)\n'
        '        {\n'
        '            if (fase <= _mGritoFase) return;\n'
        '            _mGritoFase = fase;\n'
        '            global::AethonMod.Content.VFX.GritoDeFase.Detonar(NPC.Center, fase);\n'
        '        }\n\n'
    )
    t = cambiar(t, '        //  LOS CINES DE FASE (la carta) — cámara, bruma, tentáculos, rugido\n',
                metodo + '        //  LOS CINES DE FASE (la carta) — cámara, bruma, tentáculos, rugido\n', 'cabecera de los cines')
    t = cambiar(t, '            AnunciarFaseDivina(fase);\n',
                '            AnunciarFaseDivina(fase);\n'
                '            DetonarElGrito(fase);   // v6.247 — EL GRITO DEL CAMBIO DE FASE (las ondas que ocupan todo el mapa)\n',
                'AnunciarFaseDivina en el cine')
    t = cambiar(t, '            _mPaso = reader.ReadInt32();\n            _mFaseVida = reader.ReadInt32();\n',
                '            _mPaso = reader.ReadInt32();\n'
                '            int faseAntes = _mFaseVida;   // v6.247 — para oír el grito del cambio de fase que llega por red\n'
                '            _mFaseVida = reader.ReadInt32();\n', 'ReceiveExtraAI fase')
    t = cambiar(t, '            AdoptarElDefinitivoDeLaRed();   // el hierro y el daño de contacto siguen a la fase aquí también\n        }\n',
                '            AdoptarElDefinitivoDeLaRed();   // el hierro y el daño de contacto siguen a la fase aquí también\n'
                '            // v6.247 — EL GRITO EN RED: el cliente no recibe «el grito», lo deduce del\n'
                '            // cambio de fase. Solo si ya conocía a este dios: quien llega tarde a la pelea\n'
                '            // no oye un grito del pasado.\n'
                '            if (_mRedVisto && _mFaseVida > faseAntes) DetonarElGrito(_mFaseVida);\n'
                '            _mRedVisto = true;\n'
                '        }\n', 'cierre de ReceiveExtraAI')
    escribir(motor, t)

    # ── 2) el nacimiento del dios ──
    dios = MOD / 'Content/NPCs/AethonSellado.cs'
    t = leer(dios)
    t = cambiar(t, '            if (T == CineDeBruma.T_MIRADA + 12f && Main.netMode != NetmodeID.MultiplayerClient)\n            {\n                // LA PRIMERA SOMBRA sale con la mirada\n',
                '            // v6.247 — EL PRIMER GRITO: con la mirada abierta, y hasta que acaba el cine,\n'
                '            // el dios grita por primera vez y la onda ocupa todo el mapa. La ventana\n'
                '            // [T_MIRADA, DURACION) deja que un cliente que sincronice el reloj a saltos\n'
                '            // no se lo pierda; uno que llegue cuando el cine ya acabó no lo oye.\n'
                '            if (T >= CineDeBruma.T_MIRADA && T < CineDeBruma.DURACION) DetonarElGrito(1);\n'
                '            if (T == CineDeBruma.T_MIRADA + 12f && Main.netMode != NetmodeID.MultiplayerClient)\n            {\n                // LA PRIMERA SOMBRA sale con la mirada\n',
                'la primera sombra en Nacer')
    escribir(dios, t)

    # ── 3) los dos archivos de localización ──
    for idioma in ('es-ES', 'en-US'):
        ruta = MOD / ('Localization/%s_Mods.AethonMod.hjson' % idioma)
        lineas = leer(ruta).split('\n')
        anclas = [i for i, ln in enumerate(lineas) if ln.startswith('\tVozCincoEstrellas:')]
        if len(anclas) != 1:
            raise SystemExit('ancla VozCincoEstrellas en %s: encontrada %d veces' % (idioma, len(anclas)))
        if any(ln.startswith('\tEvento: {') for ln in lineas):
            raise SystemExit('el bloque Evento ya existe en %s' % idioma)
        i = anclas[0]
        lineas[i:i] = bloque_evento(idioma)
        escribir(ruta, '\n'.join(lineas))

    # ── 4) la versión ──
    build = MOD / 'build.txt'
    t = leer(build)
    if not re.search(r'^version = 6\.246$', t, re.M):
        raise SystemExit('build.txt no está en la versión 6.246')
    escribir(build, re.sub(r'^version = 6\.246$', 'version = 6.247', t, flags=re.M))

    # ── 5) el arnés ──
    sistema = REPO / 'tools/arnes_v6224/Sistema.cs'
    lineas = leer(sistema).split('\n')
    for prefijo, extra in (
        ('            if (_modo == "fases246") { PrepararSinJefeV6217(); return; }',
         ['            if (_modo == "eventos247") { PrepararSinJefeV6217(); return; }       // v6.247: las frases del grimorio en los eventos de Terraria',
          '            if (_modo == "grito247") { PrepararSinJefeV6217(); return; }         // v6.247: el grito de cambio de fase con ondas de mapa entero']),
        ('            if (_modo == "fases246") { PasoFases246(); return; }',
         ['            if (_modo == "eventos247") { PasoEventos247(); return; }             // v6.247: las frases del grimorio en los eventos de Terraria',
          '            if (_modo == "grito247") { PasoGrito247(); return; }                 // v6.247: el grito de cambio de fase con ondas de mapa entero']),
    ):
        anclas = [i for i, ln in enumerate(lineas) if ln.startswith(prefijo)]
        if len(anclas) != 1:
            raise SystemExit('ancla del arnés "%s": encontrada %d veces' % (prefijo, len(anclas)))
        lineas[anclas[0] + 1:anclas[0] + 1] = extra
    escribir(sistema, '\n'.join(lineas))
    escribir(nuevo_banco, BANCO)
    escribir(REPO / 'tools/repite_bancos_v6247.sh', LISTA)
    if not REVISAR:
        os.chmod(REPO / 'tools/repite_bancos_v6247.sh', 0o755)
    print('REVISAR' if REVISAR else 'LISTO', '· frases por idioma:', sum(len(f) for _, f in FRASES['es-ES']))


main()
