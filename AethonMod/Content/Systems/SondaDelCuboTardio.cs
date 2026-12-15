using System;
using System.Globalization;
using System.Text;
using AethonMod.Content.Projectiles.Libreria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonMod.Content.Systems
{
    /// <summary>
    /// SondaDelCuboTardio — v6.227 — LA SONDA del cubo del Metrónomo Tardío:
    /// el mod mide su propia pantalla. La carta seguía abierta («sigo viendo
    /// solo la bolita») y el registro de la v6.226 salió limpio (0 FALLO,
    /// 0 aviso): la malla corría sin excepción y aun así el jugador no la
    /// veía. Así que el mod deja de suponer y MIDE las órdenes del cubo
    /// en un lienzo aparte, igual que las pinta el juego.
    ///
    /// CÓMO MIDE:
    /// 1. Pinta con el SpriteBatch un cuadrado de 64×64 px de la nebulosa en
    ///    el lienzo y lo cuenta: es el CONTROL. Si el control no deja píxeles,
    ///    la lectura no sirve en este equipo y la sonda no decide nada
    ///    (NO CONCLUYENTE).
    /// 2. Pinta la misma escena del cubo, por partes (ventana, marco, caras,
    ///    sol, halos) y cuenta los píxeles que deja cada parte.
    /// 3. Las caras se prueban por los DOS caminos: triángulos sueltos (el de
    ///    casa) y triángulos indexados. Si sueltos e indexados no pintan y el
    ///    control sí pintó, la malla es CIEGA en este equipo y el cubo nace
    ///    por la vía 2D; si solo pintan los indexados, la malla los usa.
    ///
    /// El veredicto y las cuentas van al client.log con el prefijo
    /// «[AethonMod] telemetria: CuboTardio/sonda».
    ///
    /// LA TECLA F9 (sin mayúsculas) fuerza la vía 2D a mano — la comparación
    /// que el jugador puede hacer en plena partida. Shift+F9 es del juego
    /// (enciende y apaga la iluminación): aquí no se toca.
    /// </summary>
    public class SondaDelCuboTardio : ModSystem
    {
        /// <summary>El lado del lienzo donde se mide (384×384 px).</summary>
        private const int Lado = 384;

        /// <summary>Mínimo de píxeles que debe dejar el control para fiarse de la lectura.</summary>
        private const int MinimoDeControl = 1000;

        /// <summary>Mínimo de píxeles que deben dejar las caras para darlas por sanas.</summary>
        private const int MinimoDeCaras = 2000;

        private static bool _hecha;

        /// <summary>¿La tecla F9 estaba pulsada en la actualización anterior? (para que un apretón cuente una vez).</summary>
        private static bool _teclaAntes;

        /// <summary>La última línea de la sonda (el arnés la lee para saber qué midió el equipo).</summary>
        public static string Linea { get; private set; } = "";

        private static readonly Func<OrdenDePintado, bool> SoloVentana = o => !o.Esfera && o.Textura == GeometriaDelCuboTardio.TexturaEspacio;
        private static readonly Func<OrdenDePintado, bool> SoloMarco = o => !o.Esfera && o.Textura == GeometriaDelCuboTardio.TexturaMarco;
        private static readonly Func<OrdenDePintado, bool> SoloCaras = o => !o.Esfera && o.Textura != GeometriaDelCuboTardio.TexturaBrillo;
        private static readonly Func<OrdenDePintado, bool> SoloSol = o => o.Esfera;
        private static readonly Func<OrdenDePintado, bool> SoloHalos = o => !o.Esfera && o.Textura == GeometriaDelCuboTardio.TexturaBrillo;

        /// <summary>¿La sonda ya corrió en esta sesión?</summary>
        public static bool Hecha => _hecha;

        public override void Unload()
        {
            _hecha = false;
            _teclaAntes = false;
            Linea = "";
        }

        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.gameMenu) return;
            AlternarConLaTecla();
            if (_hecha || !MetronomoTardioProyectil.TexturasListas()) return;
            GraphicsDevice gd = Main.graphics == null ? null : Main.graphics.GraphicsDevice;
            if (gd == null || gd.IsDisposed) return;
            _hecha = true;
            Correr(gd, MetronomoTardioProyectil.TexturasDelCubo());
        }

        /// <summary>La tecla F9 (sin mayúsculas) alterna la vía 2D del cubo: un aviso en el chat y una línea de telemetría.</summary>
        private static void AlternarConLaTecla()
        {
            bool tecla = Main.keyState.IsKeyDown(Keys.F9)
                && !Main.keyState.IsKeyDown(Keys.LeftShift)
                && !Main.keyState.IsKeyDown(Keys.RightShift);
            if (tecla && !_teclaAntes)
            {
                bool forzado = !RenderizadorDelCuboTardio.ForzarVia2D;
                RenderizadorDelCuboTardio.ForzarVia2D = forzado;
                Main.NewText(Language.GetTextValue(forzado
                        ? "Mods.AethonMod.CuboTardio.Via2DOn"
                        : "Mods.AethonMod.CuboTardio.Via2DOff"),
                    new Color(255, 200, 120));
                RegistroSistema.Telemetria("CuboTardio/F9", forzado
                    ? "el jugador FORZÓ la vía 2D (el cubo se pinta por SpriteBatch)"
                    : "el jugador soltó la vía 2D (vuelve la malla 3D si la sonda no la dio por ciega)");
            }
            _teclaAntes = tecla;
        }

        /// <summary>
        /// LA MEDICIÓN. Se hace una vez por sesión, con las texturas del
        /// proyectil ya cargadas. Todo ocurre en un lienzo propio (nunca en
        /// la pantalla del jugador) y el dispositivo queda como estaba:
        /// lienzos, viewport y el efecto se devuelven en el finally.
        /// </summary>
        public static void Correr(GraphicsDevice gd, in TexturasDelCuboTardio texturas)
        {
            Viewport viewportAntes = gd.Viewport;
            RenderTargetBinding[] lienzosAntes = gd.GetRenderTargets();
            RenderTarget2D lienzo = null;
            BasicEffect efecto = null;
            try
            {
                if (!texturas.Completas())
                {
                    RegistroSistema.Telemetria("CuboTardio/sonda", "NO CONCLUYENTE: faltan texturas del cubo");
                    return;
                }
                // La escena de la sonda: el cubo en reposo, centrado en el
                // lienzo, con una deriva de paralaje real (un punto lejano
                // del mundo) para que la ventana muestre nebulosa.
                PosturaDelCuboTardio postura = GeometriaDelCuboTardio.Postura(0f, 0f, 0f, 0f, new Vector2(33600f, 9600f));
                EscenaDelCuboTardio escena = new EscenaDelCuboTardio();
                Vector2 centro = new Vector2(192f, 192f);
                GeometriaDelCuboTardio.Armar(in postura, centro, Matrix.Identity, Lado, Lado, escena);
                VertexPositionColorTexture[] vertices = new VertexPositionColorTexture[GeometriaDelCuboTardio.CapacidadDeVertices];
                OrdenDePintado[] orden = new OrdenDePintado[GeometriaDelCuboTardio.CapacidadDeOrdenes];
                int ordenes = GeometriaDelCuboTardio.Ordenar(in postura, escena, centro, vertices, orden);
                short[] indicesDelSol = new short[GeometriaDelCuboTardio.MallaDelSol.Indices.Length];
                Buffer.BlockCopy(GeometriaDelCuboTardio.MallaDelSol.Indices, 0, indicesDelSol, 0, indicesDelSol.Length * 2);
                short[] indicesSeguidos = new short[vertices.Length];
                for (int i = 0; i < indicesSeguidos.Length; i++)
                {
                    indicesSeguidos[i] = (short)i;
                }
                efecto = new BasicEffect(gd)
                {
                    LightingEnabled = false,
                    VertexColorEnabled = true,
                    TextureEnabled = true,
                    Alpha = 1f,
                    World = Matrix.Identity,
                    View = escena.Vista,
                    Projection = escena.Proyeccion,
                };
                lienzo = new RenderTarget2D(gd, Lado, Lado, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
                Color[] pixeles = new Color[Lado * Lado];

                // EL CONTROL: lo pinta el SpriteBatch del juego. Si esto no
                // deja píxeles, leer el lienzo no sirve en este equipo.
                gd.SetRenderTarget(lienzo);
                gd.Clear(new Color(0, 0, 0, 0));
                SpriteBatch lote = Main.spriteBatch;
                bool lotePropio = lote == null || lote.IsDisposed;
                if (lotePropio)
                {
                    lote = new SpriteBatch(gd);
                }
                try
                {
                    lote.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
                        DepthStencilState.None, RasterizerState.CullNone);
                    lote.Draw(texturas.Espacio, centro - new Vector2(32f, 32f), new Rectangle(0, 0, 64, 64), Color.White);
                    lote.End();
                }
                finally
                {
                    if (lotePropio)
                    {
                        lote.Dispose();
                    }
                }
                int control = Contar(lienzo, pixeles);

                // LAS MEDICIONES, por partes y por los dos caminos de las caras.
                int ventana = Medir(gd, lienzo, pixeles, efecto, vertices, orden, ordenes, in texturas,
                    indicesDelSol, indicesSeguidos, false, SoloVentana);
                int marco = Medir(gd, lienzo, pixeles, efecto, vertices, orden, ordenes, in texturas,
                    indicesDelSol, indicesSeguidos, false, SoloMarco);
                int carasSueltas = Medir(gd, lienzo, pixeles, efecto, vertices, orden, ordenes, in texturas,
                    indicesDelSol, indicesSeguidos, false, SoloCaras);
                int carasIndexadas = Medir(gd, lienzo, pixeles, efecto, vertices, orden, ordenes, in texturas,
                    indicesDelSol, indicesSeguidos, true, SoloCaras);
                int sol = Medir(gd, lienzo, pixeles, efecto, vertices, orden, ordenes, in texturas,
                    indicesDelSol, indicesSeguidos, false, SoloSol);
                int halos = Medir(gd, lienzo, pixeles, efecto, vertices, orden, ordenes, in texturas,
                    indicesDelSol, indicesSeguidos, false, SoloHalos);

                // EL VEREDICTO.
                bool concluyente = control >= MinimoDeControl;
                bool sueltasSanas = carasSueltas >= MinimoDeCaras;
                bool indexadasSanas = carasIndexadas >= MinimoDeCaras;
                bool mallaCiega = concluyente && !sueltasSanas && !indexadasSanas;
                bool usarIndexadas = !sueltasSanas && indexadasSanas;
                RenderizadorDelCuboTardio.VeredictoDeLaSonda(mallaCiega, usarIndexadas);

                StringBuilder linea = new StringBuilder(480);
                linea.Append("control=").Append(control).Append(" ventana=").Append(ventana)
                    .Append(" marco=").Append(marco)
                    .Append(" carasSueltas=").Append(carasSueltas)
                    .Append(" carasIndexadas=").Append(carasIndexadas)
                    .Append(" sol=").Append(sol)
                    .Append(" halos=").Append(halos)
                    .Append(" de ").Append(Lado * Lado)
                    .Append(" px · ordenes=").Append(ordenes)
                    .Append(" deriva=")
                    .Append(postura.Deriva.X.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                    .Append(postura.Deriva.Y.ToString("0.0", CultureInfo.InvariantCulture));
                try
                {
                    linea.Append(" tarjeta=").Append(gd.Adapter == null ? "?" : gd.Adapter.Description);
                }
                catch (Exception ex)
                {
                    linea.Append(" tarjeta=? (").Append(ex.GetType().Name).Append(')');
                }
                linea.Append(" · ");
                if (!concluyente)
                {
                    linea.Append("NO CONCLUYENTE: el control de sprites no pintó en el lienzo (la lectura no sirve en este equipo; no se decide nada)");
                }
                else if (mallaCiega)
                {
                    linea.Append("MALLA CIEGA: las caras no pintan en este equipo con ninguna de las dos variantes — el cubo sigue por la vía 2D");
                }
                else if (usarIndexadas)
                {
                    linea.Append("CARAS INDEXADAS: los triángulos sueltos no pintan y los indexados sí — la malla usa el camino indexado");
                }
                else
                {
                    linea.Append("MALLA SANA: las caras pintan en este equipo").Append(sol > 0 ? "" : " (el sol no dejó píxeles)");
                }
                Linea = linea.ToString();
                RegistroSistema.Telemetria("CuboTardio/sonda", Linea);
            }
            catch (Exception ex)
            {
                Linea = "NO CONCLUYENTE: " + ex.GetType().Name + ": " + ex.Message + Donde(ex);
                RegistroSistema.Telemetria("CuboTardio/sonda", Linea);
            }
            finally
            {
                try { gd.SetRenderTargets(lienzosAntes); } catch { }
                try { efecto?.Dispose(); } catch { }
                try { lienzo?.Dispose(); } catch { }
                try { gd.Viewport = viewportAntes; } catch { }
            }
        }

        /// <summary>El primer tramo del stack de una excepción (el método donde
        /// ocurrió), recortado: el «dónde» de la sonda cabe en una línea.</summary>
        private static string Donde(Exception ex)
        {
            try
            {
                string[] tramos = (ex.StackTrace ?? "").Split('\n');
                for (int i = 0; i < tramos.Length; i++)
                {
                    string tramo = tramos[i].Trim();
                    if (tramo.Length == 0) continue;
                    int corte = tramo.IndexOf(" en ", StringComparison.Ordinal);
                    int corteIngles = tramo.IndexOf(" in ", StringComparison.Ordinal);
                    if (corte < 0 || (corteIngles >= 0 && corteIngles < corte))
                    {
                        corte = corteIngles;
                    }
                    if (corte > 0)
                    {
                        tramo = tramo.Substring(0, corte);
                    }
                    int espacio = tramo.IndexOf(' ');
                    if (espacio > 0 && espacio < 4)
                    {
                        tramo = tramo.Substring(espacio + 1);
                    }
                    if (tramo.Length > 110)
                    {
                        tramo = tramo.Substring(0, 110) + "…";
                    }
                    return " · en " + tramo;
                }
            }
            catch
            {
            }
            return "";
        }

        /// <summary>Pinta solo las órdenes que pasa el filtro y devuelve cuántos píxeles del lienzo quedaron pintados.</summary>
        private static int Medir(GraphicsDevice gd, RenderTarget2D lienzo, Color[] pixeles, BasicEffect efecto,
            VertexPositionColorTexture[] vertices, OrdenDePintado[] orden, int ordenes, in TexturasDelCuboTardio texturas,
            short[] indicesDelSol, short[] indicesSeguidos, bool carasIndexadas, Func<OrdenDePintado, bool> filtro)
        {
            gd.Clear(new Color(0, 0, 0, 0));
            RenderizadorDelCuboTardio.PintarOrdenes(gd, efecto, vertices, orden, ordenes, in texturas,
                indicesDelSol, indicesSeguidos, carasIndexadas, filtro);
            lienzo.GetData(pixeles);
            int pintados = 0;
            for (int i = 0; i < pixeles.Length; i++)
            {
                if (pixeles[i].PackedValue != 0)
                {
                    pintados++;
                }
            }
            return pintados;
        }

        /// <summary>Cuántos píxeles del lienzo no son transparentes.</summary>
        private static int Contar(RenderTarget2D lienzo, Color[] pixeles)
        {
            lienzo.GetData(pixeles);
            int pintados = 0;
            for (int i = 0; i < pixeles.Length; i++)
            {
                if (pixeles[i].PackedValue != 0)
                {
                    pintados++;
                }
            }
            return pintados;
        }
    }
}
