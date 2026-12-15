// V6227.cs — v6.227 — EL BANCO DE LA SONDA Y DE LA TELEMETRÍA DEL CUBO.
//
// LA LETRA: «sigo viendo solo la bolita». La v6.226 cerró con 0 FALLO y
// 0 avisos: la malla 3D corrió sin excepción y la vía 2D jamás se usó. La
// v6.227 trae dos instrumentos para mirar dentro de la tarjeta del jugador:
// la telemetría de la malla (una línea por sesión: órdenes, texturas,
// viewport, esquinas de la cara 0 en píxeles de pantalla) y la sonda (pinta
// el cubo ideal en un lienzo propio y cuenta los píxeles de cada familia,
// con las dos variantes de dibujo de las caras). Este banco los ejecuta DE
// VERDAD en el dispositivo de software del arnés (FNA3D + OpenGL llvmpipe,
// sin GPU): dice que el código nuevo corre de principio a fin y que pinta
// en UN dispositivo FNA. NO dice nada de la tarjeta Intel con D3D11 del
// jugador: eso solo lo mide su propio client.log.
//
// Un modo, de servidor:
//   sonda227 — sin jefe:
//   · el dispositivo de software existe y sus texturas cargan;
//   · la escena ideal de la sonda proyecta la cara 0 dentro del lienzo
//     (la misma matriz Vista·Proyección y el mismo reparto por w);
//   · la sonda real corre sin excepción, su control pinta y las caras dejan
//     píxeles por alguna de las dos variantes;
//   · el veredicto queda aplicado donde la malla lo lee, y la sonda devuelve
//     el dispositivo con sus lienzos y su viewport de antes;
//   · el instrumento del arnés sirve: un sprite opaco de 64×64 deja 4096 px
//     leídos del búffer;
//   · LA MALLA PINTA: RenderizadorDelCuboTardio.Dibujar deja píxeles en el
//     centro de la pantalla y UsoLaMalla es verdad;
//   · la telemetría de la malla dice órdenes, esquinas y caja (sin
//     «NO CONCLUYENTE»);
//   · el forzador de la vía 2D cambia el camino (sin la malla, el plano pinta);
//   · el PreDraw REAL del proyectil pinta el cubo por la malla.
using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const int Lado227 = 384;   // el lado del lienzo de la sonda (SondaDelCuboTardio.Lado)
        private static int _v227Bien, _v227Mal, _v227Paso, _v227NoMedible;
        // Una comprobación que NO se puede hacer en este servidor se registra así: no cuenta como BIEN ni como MAL.
        private static void NM227(string que, string detalle)
        {
            _v227NoMedible++;
            Registrar("v6.227 · SONDA227 · NO MEDIBLE — " + que + " · " + detalle);
        }
        private static bool _v227Cerrado;
        private static int _v227Proyectil = -1;
        private static readonly Color Fondo227 = new Color(1, 2, 3);
        private static readonly Color[] _v227Pixeles = new Color[Gl.Ancho * Gl.Alto];

        private static void C227(string que, bool bien, string detalle = "")
        {
            if (bien) _v227Bien++; else _v227Mal++;
            Registrar("v6.227 · SONDA227 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle));
        }

        internal static void PasoSonda227()
        {
            if (_v227Cerrado) return;
            try
            {
                if (_v227Paso == 0) { Nacer227(); return; }
                Medir227();
                Cerrar227();
            }
            catch (Exception ex)
            {
                C227("el banco corre sin caerse (paso " + _v227Paso + ")", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar227();
            }
        }

        /// <summary>El tick 1: el terreno, el muñeco y el proyectil REAL del arma (el que
        /// pinta su PreDraw en el último punto del banco).</summary>
        private static void Nacer227()
        {
            _v227Paso = 1;
            BancoTerreno(false);
            PrepararArma224(Main.player[0]);
            _v227Proyectil = Projectile.NewProjectile(new EntitySource_WorldEvent(), Main.player[0].Center, Vector2.Zero,
                ModContent.ProjectileType<MetronomoTardioProyectil>(), 0, 0f, Main.myPlayer);
        }

        private static void Medir227()
        {
            GraphicsDevice gd = Gl.Dispositivo;
            C227("el dispositivo de software del arnés existe (FNA3D + OpenGL llvmpipe)", gd != null && !gd.IsDisposed,
                Gl.Asegurar() ?? "listo");

            // ── LAS TEXTURAS: el mismo reparto de siempre, y las cinco de la malla ──
            if (!_texturasListas) CargarTexturas();
            TexturasDelCuboTardio texturas = MetronomoTardioProyectil.TexturasDelCubo();
            try
            {
                if (!texturas.Completas())
                {
                    // el proyectil solo las pide en su PreDraw: aquí se le entregan las mismas
                    texturas.Espacio = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/EspacioTardio").Value;
                    texturas.Estrellas = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/EstrellasTardias").Value;
                    texturas.Marco = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/MarcoTardio").Value;
                    texturas.Sol = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/SuperficieSolarTardia").Value;
                    texturas.Brillo = VFXCore.SoftGlow;
                }
            }
            catch (Exception ex) { C227("las cinco texturas de la malla se cargan en el dispositivo de software", false, ex.GetType().Name + ": " + ex.Message); }
            bool completas = false;
            try { completas = texturas.Completas(); } catch { }
            C227("las cinco texturas de la malla se cargan en el dispositivo de software", completas,
                completas ? "espacio " + texturas.Espacio.Width + "×" + texturas.Espacio.Height + " · marco " + texturas.Marco.Width
                    + " · sol " + texturas.Sol.Width + "×" + texturas.Sol.Height + " · brillo " + texturas.Brillo.Width : "falta alguna");
            if (!completas) return;   // sin texturas no hay nada que medir: los puntos siguientes quedan sin correr

            // ── 1. LA GEOMETRÍA IDEAL DE LA SONDA, por CPU ──
            PosturaDelCuboTardio postura = GeometriaDelCuboTardio.Postura(0f, 0f, 0f, 0f, new Vector2(2100f * 16f, 600f * 16f));
            EscenaDelCuboTardio escenaIdeal = new EscenaDelCuboTardio();
            Vector2 centroIdeal = new Vector2(Lado227 * 0.5f, Lado227 * 0.5f);
            GeometriaDelCuboTardio.Armar(in postura, centroIdeal, Matrix.Identity, Lado227, Lado227, escenaIdeal);
            Matrix vistaProyeccion = escenaIdeal.Vista * escenaIdeal.Proyeccion;
            CaraProyectada cara0 = escenaIdeal.Caras[0];
            Vector4 c0 = Proyectar227(cara0.Esquina0, vistaProyeccion), c1 = Proyectar227(cara0.Esquina1, vistaProyeccion),
                c2 = Proyectar227(cara0.Esquina2, vistaProyeccion), c3 = Proyectar227(cara0.Esquina3, vistaProyeccion);
            float minX = Math.Min(Math.Min(c0.X, c1.X), Math.Min(c2.X, c3.X)), maxX = Math.Max(Math.Max(c0.X, c1.X), Math.Max(c2.X, c3.X));
            float minY = Math.Min(Math.Min(c0.Y, c1.Y), Math.Min(c2.Y, c3.Y)), maxY = Math.Max(Math.Max(c0.Y, c1.Y), Math.Max(c2.Y, c3.Y));
            bool dentro = minX >= -4f && minY >= -4f && maxX <= Lado227 + 4f && maxY <= Lado227 + 4f
                && c0.Z > 0f && c1.Z > 0f && c2.Z > 0f && c3.Z > 0f && maxX - minX >= 50f;
            C227("la escena ideal de la sonda proyecta la cara 0 DENTRO del lienzo de 384×384 (Vista·Proyección con el reparto por w)",
                dentro, "esquinas (" + F227(minX) + "," + F227(minY) + ")..(" + F227(maxX) + "," + F227(maxY) + ") px · w="
                + F227(c0.Z) + " · caja del cubo " + F227(escenaIdeal.Maximo.X - escenaIdeal.Minimo.X) + "×"
                + F227(escenaIdeal.Maximo.Y - escenaIdeal.Minimo.Y) + " · deriva " + F227(postura.Deriva.X));

            // ── por qué (si algo falla) el servidor de pruebas no puede medir: cada pieza del dispositivo, por separado ──
            string falloLote = Probar227("SpriteBatch", () => { using (SpriteBatch s = new SpriteBatch(gd)) { } });
            string falloEfecto = Probar227("BasicEffect", () => { using (BasicEffect e = new BasicEffect(gd)) { } });
            string falloLienzo = Probar227("RenderTarget2D", () => { using (RenderTarget2D r = new RenderTarget2D(gd, 64, 64, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.DiscardContents)) { } });
            bool sinGpu = falloLote.Length > 0 || falloEfecto.Length > 0;   // sin Effect no hay lote ni píxeles: solo la IA y la geometría son medibles aquí
            string piezas = (falloLote.Length == 0 ? "lote sí" : "lote NO") + " · " + (falloEfecto.Length == 0 ? "efecto sí" : "efecto NO") + " · "
                + (falloLienzo.Length == 0 ? "lienzo sí" : "lienzo NO");
            if (sinGpu)
            {
                NM227("las tres piezas del dispositivo se crean en el servidor de pruebas (lote de sprites, BasicEffect, lienzo)",
                    piezas + " · el dispositivo del arnés no tiene contexto OpenGL de verdad (FNA3D: «Call FNA3D_PrepareWindowAttributes first!») · ver tools/prueba_efecto_fna.sh");
            }
            else
            {
                C227("las tres piezas del dispositivo se crean en el servidor de pruebas (lote de sprites, BasicEffect, lienzo)", falloLienzo.Length == 0, piezas);
            }

            // ── 2. LA SONDA REAL, en el dispositivo ──
            Viewport viewportAntes = gd.Viewport;
            int lienzosAntes = gd.GetRenderTargets().Length;
            int fallosAntes = RegistroSistema.TotalFallos;
            SondaDelCuboTardio.Correr(gd, in texturas);
            string linea = SondaDelCuboTardio.Linea ?? "";
            int control = Valor227(linea, "control"), carasSueltas = Valor227(linea, "carasSueltas"),
                carasIndexadas = Valor227(linea, "carasIndexadas"), sol = Valor227(linea, "sol"), halos = Valor227(linea, "halos");
            Registrar("v6.227 · SONDA227 · la línea de la sonda en el dispositivo de software: " + linea);
            if (sinGpu)
            {
                NM227("la sonda real corre y su control de sprites pinta en el lienzo", "sin lote de sprites: " + linea);
                NM227("las caras dejan píxeles en el lienzo por alguna de las dos variantes de dibujo (sueltas o indexadas)",
                    "sin lote de sprites: sueltas " + carasSueltas + " · indexadas " + carasIndexadas + " px (mínimo 2000)");
            }
            else
            {
                C227("la sonda real corre sin excepción y su control de sprites pinta en el lienzo (no empieza por «NO CONCLUYENTE»)",
                    linea.Length > 0 && !linea.StartsWith("NO CONCLUYENTE", StringComparison.Ordinal) && control >= 1000,
                    "control " + control + " de 4096 px esperados");
                C227("las caras dejan píxeles en el lienzo por alguna de las dos variantes de dibujo (sueltas o indexadas)",
                    carasSueltas >= 2000 || carasIndexadas >= 2000, "sueltas " + carasSueltas + " · indexadas " + carasIndexadas + " px (mínimo 2000)");
            }
            bool sueltasSanas = carasSueltas >= 2000, indexadasSanas = carasIndexadas >= 2000;
            bool ciegaEsperada = control >= 1000 && !sueltasSanas && !indexadasSanas, indexadasEsperadas = !sueltasSanas && indexadasSanas;
            C227("el veredicto de la sonda queda aplicado donde la malla lo lee (MallaCiega / CarasIndexadas)",
                RenderizadorDelCuboTardio.MallaCiega == ciegaEsperada && RenderizadorDelCuboTardio.CarasIndexadas == indexadasEsperadas,
                "esperado: ciega=" + ciegaEsperada + " · indexadas=" + indexadasEsperadas + " · leído: ciega="
                + RenderizadorDelCuboTardio.MallaCiega + " · indexadas=" + RenderizadorDelCuboTardio.CarasIndexadas);
            C227("la sonda devuelve el dispositivo como estaba (sus lienzos y su viewport)",
                gd.GetRenderTargets().Length == lienzosAntes && gd.Viewport.Width == viewportAntes.Width && gd.Viewport.Height == viewportAntes.Height,
                "lienzos " + lienzosAntes + "→" + gd.GetRenderTargets().Length + " · viewport " + gd.Viewport.Width + "×" + gd.Viewport.Height);
            C227("la sonda no dejó ningún FALLO en el registro de la casa", RegistroSistema.TotalFallos == fallosAntes,
                "fallos " + fallosAntes + "→" + RegistroSistema.TotalFallos);

            // ── 3. EL DISPOSITIVO PRESTADO: el mismo protocolo de Render() ──
            SpriteBatch lote = Gl.Lote;
            if (sinGpu)
            {
                NM227("el lote de sprites del arnés existe (el Effect de FNA compila en el servidor de pruebas) y con él la malla, su telemetría, el forzador y el PreDraw real",
                    "sin SpriteBatch: el cubo solo se puede medir en el equipo del jugador (client.log)");
            }
            else
            {
                C227("el lote de sprites del arnés existe (el Effect de FNA compila en el servidor de pruebas)", lote != null,
                    lote == null ? "sin SpriteBatch" : "listo");
            }
            if (lote == null) return;

            SpriteBatch loteViejo = Main.spriteBatch;
            int netViejo = Main.netMode, myViejo = Main.myPlayer, swViejo = Main.screenWidth, shViejo = Main.screenHeight;
            bool dedViejo = Main.dedServ;
            GraphicsDeviceManager grafViejo = Main.graphics;
            var vistaVieja = Main.GameViewMatrix;
            var rasterViejo = Main.Rasterizer;
            var chatViejo = Main.chatMonitor;
            Vector2 scrViejo = Main.screenPosition;
            try
            {
                if (_graficos == null) _graficos = PrestarGestor(gd);
                Main.spriteBatch = lote;
                Main.graphics = _graficos;
                Main.netMode = NetmodeID.SinglePlayer;
                Main.dedServ = false;
                Main.myPlayer = 0;
                Main.screenWidth = Gl.Ancho;
                Main.screenHeight = Gl.Alto;
                Main.GameViewMatrix = new Terraria.Graphics.SpriteViewMatrix(gd);
                Main.GameViewMatrix.Zoom = Vector2.One;
                if (Main.Rasterizer == null) Main.Rasterizer = new RasterizerState { CullMode = CullMode.None };
                Main.chatMonitor = _chatMudo ?? (_chatMudo = new ChatMudo());
                Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
                Vector2 centro = new Vector2(Gl.Ancho * 0.5f, Gl.Alto * 0.5f);

                // ── 4. EL INSTRUMENTO: un sprite opaco de 64×64 deja 4096 px ──
                gd.Clear(Fondo227);
                lote.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
                lote.Draw(texturas.Espacio, centro - new Vector2(32f, 32f), new Rectangle(0, 0, 64, 64), Color.White);
                lote.End();
                int instrumento = ContarPintados227(gd);
                C227("el instrumento del arnés sirve: un sprite opaco de 64×64 deja 4096 px leídos del búffer",
                    instrumento >= 4060 && instrumento <= 4132, instrumento + " px");

                // ── 5. LA MALLA REAL ──
                PosturaDelCuboTardio p = GeometriaDelCuboTardio.Postura(0f, 30f, 30f, 0f, new Vector2(2100f * 16f, 600f * 16f));
                EscenaDelCuboTardio escena = new EscenaDelCuboTardio();
                GeometriaDelCuboTardio.Armar(in p, centro, matriz, gd.Viewport.Width, gd.Viewport.Height, escena);
                int fallosAntesMalla = RegistroSistema.TotalFallos;
                int malla = Pintar227(lote, in p, escena, in texturas, centro, out bool usoMalla);
                C227("LA MALLA PINTA en el dispositivo de software: Dibujar sale por la malla y deja píxeles en el centro de la pantalla",
                    usoMalla && malla >= 2000, malla + " px pintados de " + (Gl.Ancho * Gl.Alto) + " · UsoLaMalla=" + usoMalla
                    + (RenderizadorDelCuboTardio.MallaCiega ? " (la sonda la dio por ciega)" : ""));

                // ── 6. LA TELEMETRÍA ──
                string telemetria = RegistroSistema.UltimaTelemetria("CuboTardio/telemetria");
                Registrar("v6.227 · SONDA227 · la línea de telemetría de la malla: " + telemetria);
                C227("la telemetría de la malla dice órdenes, texturas, viewport, esquinas de la cara 0 y caja (sin «NO CONCLUYENTE»)",
                    telemetria.Contains("ordenes=") && telemetria.Contains("texturas=") && telemetria.Contains("viewport=")
                    && telemetria.Contains("cara0=") && telemetria.Contains("caja=") && !telemetria.Contains("NO CONCLUYENTE"),
                    telemetria.Length > 90 ? telemetria.Substring(0, 90) + "…" : telemetria);
                C227("la caja de telemetría rodea el centro de la pantalla (el cubo quedó donde se le pidió)",
                    DentroDeCaja227(telemetria, centro.X, centro.Y), "centro " + F227(centro.X) + "," + F227(centro.Y)
                    + " · " + Entre227(telemetria, "caja=", " tarjeta"));
                C227("la malla no dejó ningún FALLO en el registro de la casa", RegistroSistema.TotalFallos == fallosAntesMalla,
                    "fallos " + fallosAntesMalla + "→" + RegistroSistema.TotalFallos);

                // ── 7. EL FORZADOR DE LA VÍA 2D ──
                RenderizadorDelCuboTardio.ForzarVia2D = true;
                int plano = Pintar227(lote, in p, escena, in texturas, centro, out bool usoMallaForzada);
                RenderizadorDelCuboTardio.ForzarVia2D = false;
                C227("el forzador de la vía 2D cambia el camino: sin la malla, el plano de sprites pinta el cubo",
                    !usoMallaForzada && plano >= 2000, plano + " px por la vía 2D · UsoLaMalla=" + usoMallaForzada);

                // ── 8. EL PREDRAW REAL DEL PROYECTIL ──
                Projectile pr = _v227Proyectil >= 0 && _v227Proyectil < Main.maxProjectiles ? Main.projectile[_v227Proyectil] : null;
                int real = 0; bool usoMallaReal = false; string estado = "el proyectil no existe";
                if (pr != null && pr.active && pr.ModProjectile != null)
                {
                    pr.position = Main.player[0].Center - new Vector2(pr.width * 0.5f, pr.height * 0.5f);
                    Main.screenPosition = pr.Center - new Vector2(Gl.Ancho * 0.5f, Gl.Alto * 0.5f);
                    gd.Clear(Fondo227);
                    Color luz = Color.White;
                    lote.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
                        Main.Rasterizer, null, matriz);
                    pr.ModProjectile.PreDraw(ref luz);
                    if (VFXCore.LoteAbierto) lote.End();
                    real = ContarPintados227(gd);
                    usoMallaReal = RenderizadorDelCuboTardio.UsoLaMalla;
                    estado = real + " px · UsoLaMalla=" + usoMallaReal + " · fase " + pr.ai[0];
                }
                C227("el PreDraw REAL del proyectil pinta el cubo por la malla (el protocolo del juego: lote abierto, cierre, malla, reapertura)",
                    usoMallaReal && real >= 2000, estado);
            }
            finally
            {
                // el contrato del arnés: el servidor vuelve a ser servidor
                try { if (VFXCore.LoteAbierto) lote.End(); } catch { }
                RenderizadorDelCuboTardio.ForzarVia2D = false;
                Main.spriteBatch = loteViejo;
                Main.graphics = grafViejo;
                Main.netMode = netViejo;
                Main.myPlayer = myViejo;
                Main.screenWidth = swViejo;
                Main.screenHeight = shViejo;
                Main.dedServ = dedViejo;
                Main.screenPosition = scrViejo;
                Main.GameViewMatrix = vistaVieja;
                Main.Rasterizer = rasterViejo;
                Main.chatMonitor = chatViejo;
            }
        }

        /// <summary>Prueba una construcción del dispositivo y, si falla, deja por escrito
        /// dónde (la primera llamada de la pila). Devuelve "" si salió bien.</summary>
        private static string Probar227(string que, Action probar)
        {
            try
            {
                probar();
                return "";
            }
            catch (Exception ex)
            {
                string[] tramos = (ex.StackTrace ?? "").Split('\n');
                string linea = que + " NO se crea: " + ex.GetType().Name + ": " + ex.Message
                    + " ← " + (tramos.Length > 0 ? tramos[0].Trim() : "(sin pila)");
                Registrar("v6.227 · SONDA227 · " + linea);
                return linea;
            }
        }

        /// <summary>El protocolo del proyectil real alrededor de la malla: lote del mundo abierto,
        /// CerrarLoteSiAbierto, Dibujar, ReabrirLoteVanilla, y el End final. Devuelve los píxeles pintados.</summary>
        private static int Pintar227(SpriteBatch lote, in PosturaDelCuboTardio p, EscenaDelCuboTardio escena,
            in TexturasDelCuboTardio texturas, Vector2 centro, out bool usoMalla)
        {
            GraphicsDevice gd = Gl.Dispositivo;
            gd.Clear(Fondo227);
            Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
            lote.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
                Main.Rasterizer, null, matriz);
            try
            {
                VFXCore.CerrarLoteSiAbierto();
                RenderizadorDelCuboTardio.Dibujar(in p, escena, in texturas, centro,
                    RenderizadorDelCuboTardio.FueraDePantalla(escena, matriz, gd.Viewport.Width, gd.Viewport.Height));
                VFXCore.ReabrirLoteVanilla();
            }
            finally
            {
                try { if (VFXCore.LoteAbierto) lote.End(); } catch { }
            }
            usoMalla = RenderizadorDelCuboTardio.UsoLaMalla;
            return ContarPintados227(gd);
        }

        /// <summary>Cuántos píxeles del búffer se apartan del fondo de la prueba.</summary>
        private static int ContarPintados227(GraphicsDevice gd)
        {
            gd.GetBackBufferData(_v227Pixeles);
            int pintados = 0;
            for (int i = 0; i < _v227Pixeles.Length; i++)
            {
                Color c = _v227Pixeles[i];
                if (Math.Abs(c.R - Fondo227.R) + Math.Abs(c.G - Fondo227.G) + Math.Abs(c.B - Fondo227.B) > 12) pintados++;
            }
            return pintados;
        }

        /// <summary>Lo mismo que RenderizadorDelCuboTardio.Esquina: la esquina en píxeles del
        /// lienzo (X, Y) y su w (Z), con el reparto por w.</summary>
        private static Vector4 Proyectar227(Vector3 esquina, Matrix vistaProyeccion)
        {
            Vector4 clip = Vector4.Transform(new Vector4(esquina, 1f), vistaProyeccion);
            float w = clip.W == 0f ? 1f : clip.W;
            return new Vector4((clip.X / w + 1f) * 0.5f * Lado227, (1f - clip.Y / w) * 0.5f * Lado227, clip.W, 0f);
        }

        /// <summary>Lee «clave=número» en una línea de telemetría (−1 si no está).</summary>
        private static int Valor227(string linea, string clave)
        {
            int i = linea.IndexOf(clave + "=", StringComparison.Ordinal);
            if (i < 0) return -1;
            i += clave.Length + 1;
            int fin = i;
            while (fin < linea.Length && char.IsDigit(linea[fin])) fin++;
            return fin > i && int.TryParse(linea.Substring(i, fin - i), NumberStyles.Integer, CultureInfo.InvariantCulture, out int valor) ? valor : -1;
        }

        private static string Entre227(string linea, string desde, string hasta)
        {
            int i = linea.IndexOf(desde, StringComparison.Ordinal);
            if (i < 0) return "";
            i += desde.Length;
            int fin = linea.IndexOf(hasta, i, StringComparison.Ordinal);
            return fin < 0 ? linea.Substring(i) : linea.Substring(i, fin - i);
        }

        /// <summary>¿El punto cae dentro de la caja «min..max» de la telemetría (con 40 px de margen)?</summary>
        private static bool DentroDeCaja227(string telemetria, float x, float y)
        {
            string caja = Entre227(telemetria, "caja=", " tarjeta");
            string[] esquinas = caja.Split(new[] { ".." }, StringSplitOptions.None);
            if (esquinas.Length != 2) return false;
            string[] a = esquinas[0].Split(','), b = esquinas[1].Split(',');
            if (a.Length != 2 || b.Length != 2) return false;
            if (!float.TryParse(a[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x0)) return false;
            if (!float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y0)) return false;
            if (!float.TryParse(b[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x1)) return false;
            if (!float.TryParse(b[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y1)) return false;
            return x >= Math.Min(x0, x1) - 40f && x <= Math.Max(x0, x1) + 40f && y >= Math.Min(y0, y1) - 40f && y <= Math.Max(y0, y1) + 40f;
        }

        private static string F227(float f) => f.ToString("0.0", CultureInfo.InvariantCulture);

        private static void Cerrar227()
        {
            if (_v227Cerrado) return;
            _v227Cerrado = true;
            string resultado227 = _v227Mal != 0 ? "ROJO" : (_v227NoMedible > 0 ? "VERDE EN LO MEDIBLE · GPU NO MEDIBLE EN ESTE SERVIDOR (" + _v227NoMedible + " comprobaciones solo posibles en el equipo del jugador)" : "VERDE");
            Registrar("v6.227 · SONDA227 · RESUMEN: " + (_v227Bien + _v227Mal) + " comprobaciones · BIEN " + _v227Bien + " · MAL " + _v227Mal
                + (_v227NoMedible > 0 ? " · NO MEDIBLE " + _v227NoMedible : "") + " · resultado: " + resultado227);
            try { Informe(null); } catch { }
            Terminar(_v227Mal == 0 ? 0 : 6);
        }
    }
}
