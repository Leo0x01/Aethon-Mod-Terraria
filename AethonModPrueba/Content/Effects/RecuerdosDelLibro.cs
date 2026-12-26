using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Players;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Effects
{
    // ======================================================================
    //  RecuerdosDelLibro — v6.195 (T9) — LOS RECUERDOS DEL LIBRO.
    //
    //  LA LETRA: que cada jefe DEVORADO aparezca a lo lejos en el fondo del
    //  mundo interior como su silueta, viajando como un recuerdo.
    //
    //  CÓMO SE LEE: el interior del grimorio es el cuerpo del dios — y lo
    //  que el libro devoró vive DENTRO, en su memoria. Cada tipo de jefe de
    //  la lista del portador (JugadorDeFragmentos.JefesDevorados — la primera cena
    //  de cada jefe, la que persiste en el .plr) es UN RECUERDO: su
    //  silueta de tinta, LEJOS (pequeña, en el cuarto superior de la
    //  pantalla), viajando lento de lado a lado con un paralaje mínimo.
    //
    //  EL MOVIMIENTO DE UN RECUERDO (reloj puro: ningún estado por frame,
    //  ningún Main.rand — el patrón determinista de la casa):
    //    · VIAJA en su carril (altura propia por tipo) a 5–14 px/s, hacia
    //      la izquierda o la derecha; mira hacia donde va.
    //    · ONDEA (±9 px, ±0,05 rad) con su propia fase.
    //    · NACE Y SE DISUELVE: cada carril cuenta turnos de 45 s
    //      desfasados entre sí; en el borde del turno el recuerdo se funde
    //      (sin cortes) y entra el siguiente jefe devorado. Con hasta 6
    //      carriles, la lista entera desfila aunque el portador haya
    //      devorado decenas de jefes.
    //    · LA NIEBLA LO VISTE: tinta clara (96,74,146) a alfa 0,20–0,40
    //      sobre la carne oscura — lo lejano se lee MÁS CLARO que el fondo
    //      (perspectiva aérea), nunca como un recorte negro.
    //
    //  LA SILUETA DE VERDAD (sin sombreado interno): el sprite del jefe se
    //  HORNEA UNA VEZ por tipo — se lee su hoja (frame 0, el mismo cuadro
    //  que usa el bestiario: NPC.SetFrameSize con Main.npcFrameCount, y
    //  para las hojas en tira de otros mods el alto que su propio
    //  FindFrame declara sobre el muñeco del bestiario) y se escribe en una
    //  textura nueva con el color plano de la tinta y el alfa del original.
    //  Así el Muro de Carne (rojo oscuro) y el Señor de la Luna (gris claro)
    //  se leen IGUAL: sólo la forma. El horneado se hace en Update (hilo
    //  principal), UN tipo por tick, y el dibujo sólo usa lo ya horneado —
    //  el cielo nunca espera una lectura de GPU.
    // ======================================================================
    public static class RecuerdosDelLibro
    {
        /// <summary>CUÁNTOS recuerdos viajan a la vez (carriles).</summary>
        private const int Carriles = 6;

        /// <summary>El turno de cada carril: cada 45 s le toca a otro jefe devorado.</summary>
        private const float TurnoSeg = 45f;

        /// <summary>El sobregiro del viaje: el recuerdo nace y muere FUERA de la pantalla.</summary>
        private const float Margen = 260f;

        /// <summary>LA TINTA del recuerdo (la niebla violeta clara de la lejanía).</summary>
        private static readonly Color Tinta = new Color(96, 74, 146);

        private static readonly Dictionary<int, Texture2D> _siluetas = new Dictionary<int, Texture2D>();
        private static readonly HashSet<int> _fallidos = new HashSet<int>();

        /// <summary>La lista de tipos devorados (reutilizada: cero basura por frame).</summary>
        private static readonly List<int> _tipos = new List<int>();

        /// <summary>Libera las siluetas horneadas (descarga del mod: ninguna textura de casa sobrevive).</summary>
        public static void Descargar()
        {
            foreach (var par in _siluetas)
            {
                try { par.Value?.Dispose(); } catch { }
            }
            _siluetas.Clear();
            _fallidos.Clear();
            _tipos.Clear();
        }

        /// <summary>Refresca la lista con los jefes que el portador LOCAL ya devoró.</summary>
        private static void LeerTipos()
        {
            _tipos.Clear();
            if (Main.gameMenu) return;
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return;
            var sp = p.GetModPlayer<JugadorDeFragmentos>();
            if (sp == null) return;
            var devorados = sp.JefesDevorados;
            for (int i = 0; i < devorados.Count; i++)
            {
                int tipo = devorados[i];
                if (tipo > 0 && tipo < NPCID.Count && !_tipos.Contains(tipo))
                    _tipos.Add(tipo);
            }
        }

        /// <summary>Precalienta: hornea la silueta de UN tipo pendiente por
        /// llamada (lo llama el cielo desde su Update — hilo principal).
        /// Devuelve true si quedó algo por hornear.</summary>
        public static bool Precalentar()
        {
            if (Main.dedServ || Main.gameMenu || !SubmundoGrimorio.Aqui) return false;
            try
            {
                LeerTipos();
                return HornearUno(_tipos);
            }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RecuerdosDelLibro", exRegistro);
            }
            return false;
        }

        /// <summary>v6.250 — EL PRECALENTADO DEL MENÚ: hornea la silueta de UN
        /// tipo pendiente de la lista que traiga el llamador (los jefes
        /// devorados por los personajes guardados que poseen el grimorio —
        /// en el menú no hay jugador local que leer). Mismo hilo principal,
        /// mismo uno por llamada.</summary>
        internal static bool Precalentar(IList<int> tipos)
        {
            if (Main.dedServ || tipos == null) return false;
            try { return HornearUno(tipos); }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RecuerdosDelLibro", exRegistro);
            }
            return false;
        }

        /// <summary>Hornea la silueta del primer tipo de la lista que aún no
        /// la tenga. Devuelve true si quedó algo por hornear.</summary>
        private static bool HornearUno(IList<int> tipos)
        {
            for (int i = 0; i < tipos.Count; i++)
            {
                int tipo = tipos[i];
                if (tipo <= 0 || _fallidos.Contains(tipo)) continue;
                if (_siluetas.TryGetValue(tipo, out Texture2D vieja) && vieja != null && !vieja.IsDisposed)
                    continue;
                Texture2D silueta = Hornear(tipo);
                if (silueta == null) { _fallidos.Add(tipo); continue; }
                if (vieja != null) { try { vieja.Dispose(); } catch { } }
                _siluetas[tipo] = silueta;
                return true;             // UNO por tick: el tirón se reparte
            }
            return false;
        }

        /// <summary>EL DIBUJO: viaja en el lote ABIERTO del llamador (el cielo
        /// abre y cierra su propio lote con la matriz del paisaje — la
        /// lección v6.122 de este mismo archivo: el que dibuja, abre su lote).</summary>
        public static void Dibujar(SpriteBatch sb, float w, float h, float camX, float t, float alfa)
        {
            LeerTipos();
            Dibujar(sb, w, h, camX, t, alfa, _tipos);
        }

        /// <summary>v6.250 — EL DIBUJO CON LA LISTA DEL LLAMADOR: el mundo
        /// interior pasa las del jugador local y el menú las de sus
        /// personajes guardados.</summary>
        internal static void Dibujar(SpriteBatch sb, float w, float h, float camX, float t, float alfa, IList<int> tipos)
        {
            if (sb == null || alfa <= 0.01f || tipos == null) return;
            int vivos = Math.Min(Carriles, tipos.Count);
            if (vivos <= 0) return;

            float recorrido = w + Margen * 2f;
            for (int carril = 0; carril < vivos; carril++)
            {
                // EL ENROQUE: cada carril cuenta sus turnos desfasados; en el
                // borde del turno el recuerdo se disuelve y entra el siguiente
                float fase = t / TurnoSeg + carril * 0.37f;
                float turnoF = MathF.Floor(fase);
                float u = fase - turnoF;
                float entrada = MathF.Sin(u * MathHelper.Pi);
                entrada *= entrada;                           // 0 en los bordes, 1 en pleno turno
                if (entrada <= 0.01f) continue;

                // QUÉ recuerdo viaja en este carril en este turno (con dos
                // carriles o más la lista entera desfila)
                int turno = (int)turnoF;
                int indice = (int)(((long)turno * vivos + carril) % tipos.Count);
                if (indice < 0) indice += tipos.Count;
                int tipo = tipos[indice];
                if (!_siluetas.TryGetValue(tipo, out Texture2D sil) || sil == null || sil.IsDisposed)
                    continue;                                  // aún sin hornear: este frame no viaja

                // LA FICHA DEL RECUERDO (determinista por tipo: el mismo
                // jefe viaja SIEMPRE igual — es su forma de moverse)
                float d1 = VFXCore.Hash01(tipo, 1, 6195);
                float d2 = VFXCore.Hash01(tipo, 2, 6195);
                float d3 = VFXCore.Hash01(tipo, 3, 6195);
                float d4 = VFXCore.Hash01(tipo, 4, 6195);
                float d5 = VFXCore.Hash01(tipo, 5, 6195);
                float d6 = VFXCore.Hash01(tipo, 6, 6195);
                bool haciaDerecha = d1 >= 0.5f;
                float vel = 5f + 9f * d2;                      // px/s: lejos se viaja despacio
                float alto = h * (0.050f + 0.070f * d3);       // 5 %…12 % de la pantalla
                float escala = alto / Math.Max(1f, sil.Height);
                // el carril fija la franja; el tipo la mueve dentro de ella
                float carrilY = (carril + 0.15f + 0.70f * d4) / vivos;
                float y0 = h * (0.10f + 0.50f * carrilY);      // entre el 10 % y el 60 %
                float x = Mod(d5 * recorrido + (haciaDerecha ? 1f : -1f) * vel * t - camX * 0.02f, recorrido) - Margen;
                float y = y0 + MathF.Sin(t * 0.45f + d6 * 6.283f) * 9f;
                float rot = MathF.Sin(t * 0.30f + d5 * 6.283f) * 0.05f;
                float breathe = 0.30f + 0.10f * MathF.Sin(t * 0.7f + carril * 1.9f + d6 * 6.283f);
                float alfaRecuerdo = entrada * breathe * alfa;

                sb.Draw(sil, new Vector2(x, y), null, Color.White * alfaRecuerdo, rot,
                    new Vector2(sil.Width * 0.5f, sil.Height * 0.5f), escala,
                    haciaDerecha ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
            }
        }

        // ==================================================================
        //  EL HORNEADO — la silueta plana del sprite del jefe
        // ==================================================================
        private static Texture2D Hornear(int tipo)
        {
            GraphicsDevice gd = Main.graphics?.GraphicsDevice;
            if (gd == null || gd.IsDisposed) return null;
            if (tipo <= 0 || tipo >= TextureAssets.Npc.Length) return null;
            Asset<Texture2D> activo = TextureAssets.Npc[tipo];
            if (activo == null || activo.State != AssetState.Loaded) { Main.instance.LoadNPC(tipo); }
            Texture2D hoja = activo.Value;
            if (hoja == null || hoja.IsDisposed || hoja.Width <= 0 || hoja.Height <= 0) return null;

            // EL MUÑECO DEL BESTIARIO: el mismo camino que sigue el juego para
            // pintar el icono de cualquier NPC (vanilla o de otro mod) — su
            // bandera dice a los FindFrame de los mods que es un dibujo.
            NPC muneco = new NPC();
            muneco.IsABestiaryIconDummy = true;
            muneco.SetDefaults(tipo);
            muneco.SetFrameSize();
            Rectangle marco = muneco.frame;
            if (marco.Width <= 0 || marco.Height <= 0)
                marco = new Rectangle(0, 0, hoja.Width, hoja.Height);
            // LA TIRA DE OTRO MOD: npcFrameCount queda en 1 y el mod reparte
            // la hoja él solo en FindFrame — el muñeco lo dice (alto real de
            // su cuadro); si falla, se queda el cuadro entero.
            if (Main.npcFrameCount[tipo] <= 1 && hoja.Height >= hoja.Width * 2)
            {
                try
                {
                    muneco.FindFrame();
                    int altoMod = muneco.frame.Height;
                    if (altoMod > 0 && altoMod < hoja.Height && muneco.frame.Width == hoja.Width)
                        marco = new Rectangle(0, 0, hoja.Width, altoMod);
                }
                catch { }
            }
            marco.X = 0;
            marco.Y = 0;
            if (marco.Width > hoja.Width) marco.Width = hoja.Width;
            if (marco.Height > hoja.Height) marco.Height = hoja.Height;
            if (marco.Width <= 0 || marco.Height <= 0) return null;

            // LA LECTURA de la hoja entera (nivel 0): FNA3D entrega los
            // píxeles descomprimidos también en las hojas comprimidas.
            Color[] datos = new Color[hoja.Width * hoja.Height];
            hoja.GetData(datos);

            // LA ESCRITURA: color plano de la tinta, alfa del original
            // (los bordes suaves del sprite siguen siendo suaves).
            Color[] silueta = new Color[marco.Width * marco.Height];
            int n = 0;
            for (int y = 0; y < marco.Height; y++)
            {
                int fila = y * hoja.Width;
                for (int x = 0; x < marco.Width; x++, n++)
                {
                    byte a = datos[fila + x].A;
                    if (a <= 12) continue;                    // el hueco queda transparente
                    silueta[n] = new Color(Tinta.R, Tinta.G, Tinta.B, a);
                }
            }

            Texture2D tex = new Texture2D(gd, marco.Width, marco.Height, false, SurfaceFormat.Color);
            try { tex.SetData(silueta); }
            catch { tex.Dispose(); throw; }
            return tex;
        }

        /// <summary>El módulo del viaje (el resto positivo de x/m).</summary>
        private static float Mod(float x, float m)
        {
            float f = x % m;
            return f < 0f ? f + m : f;
        }
    }
}
