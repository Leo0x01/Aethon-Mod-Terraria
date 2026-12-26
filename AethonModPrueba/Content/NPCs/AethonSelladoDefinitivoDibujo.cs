using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Coreografia;
using AethonModPrueba.Content.VFX;
using Figuras = AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  v6.234 — EL DIBUJO DEL ATAQUE DEFINITIVO DE AETHON SELLADO.
    //
    //  Las tres figuras (el cubo solar, el dodecaedro y el icosaedro) las
    //  pinta el PROPIO DIOS, con la geometría y los pintores de la librería
    //  (los mismos de sus proyectiles): no nace ningún proyectil de figura.
    //  La postura se arma cerrada y brillante, se reescala para el
    //  nacimiento y la implosión, y se agita con un hash determinista (R5 de
    //  la casa: cero dados en el dibujo) mientras se contrae.
    //
    //  El contrato del lote es el del cubo: se cierra el lote de sprites, se
    //  pinta la malla y se reabri el lote como estaba.
    // ======================================================================
    public partial class AethonSellado
    {
        /// <summary>La figura del definitivo es más grande que la del arma:
        /// es el centro de la pantalla.</summary>
        internal const float DEF_ESCALA_DE_LA_FIGURA = 1.35f;

        /// <summary>El giro continuo de la figura (radianes por frame de
        /// dibujo): «el cubo se queda rotando en el centro».</summary>
        internal const float DEF_GIRO_DE_LA_FIGURA = 0.022f;

        private Figuras.EscenaDelCuboSolar _defEscenaDelCubo;
        private Figuras.EscenaDelDodecaedro _defEscenaDelDodecaedro;
        private Figuras.EscenaDelIcosaedro _defEscenaDelIcosaedro;
        private Figuras.TexturasDelCuboSolar _defTexturasDelCubo;
        private Figuras.TexturasDelDodecaedro _defTexturasDelDodecaedro;
        private Figuras.TexturasDelIcosaedro _defTexturasDelIcosaedro;
        private bool _defTexturasCargadas;
        private int _defIntentosDeTexturas;
        private Vector2[][] _defCarasDelEstallido;   // las 20 caras del icosaedro en el instante del estallido
        private int _defEdad;                        // la edad de dibujo (el giro y el sol de la figura)

        /// <summary>LA ENTRADA DEL DIBUJO: el reloj de los clientes, la cámara
        /// y la figura. Lo llama PreDraw, encima del cuerpo del dios.</summary>
        private void DibujarElDefinitivo(Vector2 screenPos)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient && DefinitivoActivo) _mDefReloj++;   // el reloj del cliente corre aquí

            if (!Main.dedServ)
            {
                // v6.237 — «durante todo este proceso la camara estara sujeta
                // al jefe … una vez todo el proceso de la creacion de los
                // limites termine entonces el jefe suelta al jugador y
                // devuelve el control de la camara»: la cámara es del dios
                // desde el arranque hasta que el grito ha creado el aro; con
                // las figuras ya es del jugador (DefinitivoSujetaLaCamara).
                if (DefinitivoSujetaLaCamara)
                    CamaraCine.Fijar(_mDefAncla, DURACION_DEL_DEFINITIVO + 120);
                else
                    CamaraCine.Soltar();
            }

            if (!DefinitivoActivo) return;
            // v6.250 — desde la entrada de los recuerdos ya no hay figura
            // (el número 8 fue el grimorio que perseguía al jugador: se fue)
            if (_mDefFase == D_CAMARA || _mDefFase >= D_ENTRADA || _mDefFase == D_ATURDIDO) return;
            GraphicsDevice gd = Main.graphics?.GraphicsDevice;
            if (gd == null || gd.IsDisposed) return;
            DibujarLaFiguraDelDefinitivo(screenPos, gd);
        }

        /// <summary>La figura de este frame: 0 cubo · 1 dodecaedro · 2 icosaedro
        /// (falso: no hay figura que pintar), con su escala, su brillo, el
        /// temblor de la implosión y su centro en el mundo.</summary>
        /// <remarks>«cierre» es el ensamblaje del cubo: 0 con las caras sueltas
        /// y 1 cerrado (la geometría de la casa lo lee como su fase de cierre).</remarks>
        private bool PosturaDelDefinitivo(out int figura, out float escala, out float brillo,
            out float temblor, out Vector2 centroMundo, out float cierre)
        {
            figura = -1;
            escala = 1f;
            brillo = 0.35f;
            temblor = 0f;
            centroMundo = _mDefAncla;
            cierre = 1f;
            int r = Math.Max(0, _mDefReloj);
            switch (_mDefFase)
            {
                case D_OJOS:
                    // «los rayos convergen y forman las 6 caras del cubo … las
                    // caras aparecen desde puntos dispersos y se colocan en su
                    // posición»: las seis caras nacen SUELTAS alrededor del punto
                    // donde convergen los rayos y se cierran (el cierre de la
                    // casa, de 0 a 1) mientras el cubo crece; luego sube al centro
                    if (r < DEF_CUBO_NACE) return false;
                    figura = 0;
                    cierre = Suave01((r - DEF_CUBO_NACE) / (float)(DEF_CUBO_SUBE - DEF_CUBO_NACE));
                    if (r < DEF_CUBO_SUBE)
                    {
                        escala = MathHelper.Lerp(0.35f, 1f, cierre);
                        centroMundo = _mDefAncla + new Vector2(0f, DEF_NACIMIENTO_Y);
                    }
                    else
                    {
                        float sube = Suave01((r - DEF_CUBO_SUBE) / (float)(DURACION_OJOS - DEF_CUBO_SUBE));
                        centroMundo = _mDefAncla + new Vector2(0f, DEF_NACIMIENTO_Y * (1f - sube));
                    }
                    brillo = 0.35f + 0.65f * cierre;   // el brillo de las caras sube con el cierre
                    return true;

                case D_CUBO:
                case D_DODECAEDRO:
                case D_ICOSAEDRO:
                    figura = _mDefFase - D_CUBO;
                    brillo = BrilloDeLaFigura(r);
                    if (_mDefFase != D_CUBO && r < FIG_NACE)
                        escala = MathHelper.Lerp(0.22f, 1f, Suave01(r / (float)FIG_NACE));
                    int implosion = EntraLaImplosion(_mDefFase);
                    if (r >= implosion)
                    {
                        // «implosiona»: la figura se contrae y se agita (el
                        // icosaedro, con violencia: casi el doble de temblor)
                        float hondo = Suave01((r - implosion) / (float)FIG_IMPLOSIONA);
                        escala *= MathHelper.Lerp(1f, 0.22f, hondo);
                        temblor = (_mDefFase == D_ICOSAEDRO ? 12f : 7f) * hondo;
                    }
                    return true;

                case D_EXPLOSION:
                    if (r >= DEF_ESTALLA_EN) return false;
                    // «se contrae y agita violentamente» mientras nacen los cuatro
                    // haces: la contracción SIGUE desde donde quedó el icosaedro
                    // (0,22) hasta casi nada — sin saltos de tamaño
                    figura = 2;
                    escala = MathHelper.Lerp(0.22f, 0.05f, Suave01(r / (float)DEF_ESTALLA_EN));
                    temblor = 12f + 10f * (r / (float)DEF_ESTALLA_EN);
                    brillo = 1f;
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>El brillo de las caras: la figura nace apagada, «brilla
        /// en el centro» al empezar los barridos y arde hasta implosionar.</summary>
        private static float BrilloDeLaFigura(int r)
        {
            if (r < FIG_NACE) return 0.35f;
            if (r < FIG_BARRIDO_LARGO_EN) return MathHelper.Lerp(0.35f, 1f, (r - FIG_NACE) / (float)FIG_BRILLA);
            return 1f;
        }

        private bool CargarLasTexturasDelDefinitivo()
        {
            if (_defTexturasCargadas) return true;
            if (_defIntentosDeTexturas >= 3) return false;
            _defIntentosDeTexturas++;
            try
            {
                _defTexturasDelCubo.Espacio = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/Libreria/EspacioDeLasFiguras", AssetRequestMode.ImmediateLoad).Value;
                _defTexturasDelCubo.Estrellas = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/Libreria/EstrellasDeLasFiguras", AssetRequestMode.ImmediateLoad).Value;
                _defTexturasDelCubo.Marco = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/Libreria/MarcoDelCuboSolar", AssetRequestMode.ImmediateLoad).Value;
                _defTexturasDelDodecaedro.Espacio = _defTexturasDelCubo.Espacio;
                _defTexturasDelDodecaedro.Estrellas = _defTexturasDelCubo.Estrellas;
                _defTexturasDelDodecaedro.Arista = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/Libreria/AristaDodecaedro", AssetRequestMode.ImmediateLoad).Value;
                _defTexturasDelDodecaedro.Pixel = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/Libreria/PixelDorado", AssetRequestMode.ImmediateLoad).Value;
                _defTexturasDelIcosaedro.Espacio = _defTexturasDelCubo.Espacio;
                _defTexturasDelIcosaedro.Estrellas = _defTexturasDelCubo.Estrellas;
                _defTexturasDelIcosaedro.Arista = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/Libreria/AristaIcosaedro", AssetRequestMode.ImmediateLoad).Value;
                _defTexturasDelIcosaedro.Pixel = _defTexturasDelDodecaedro.Pixel;
                _defTexturasCargadas = _defTexturasDelCubo.Completas() && _defTexturasDelDodecaedro.Completas()
                    && _defTexturasDelIcosaedro.Completas() && _defTexturasDelDodecaedro.Pixel != null
                    && _defTexturasDelIcosaedro.Pixel != null;
            }
            catch (Exception ex)
            {
                _defTexturasCargadas = false;
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo.Texturas", ex);
            }
            return _defTexturasCargadas;
        }

        private void DibujarLaFiguraDelDefinitivo(Vector2 screenPos, GraphicsDevice gd)
        {
            // «al explotar del todo»: las caras del icosaedro salen despedidas
            if (_mDefFase == D_EXPLOSION && _mDefReloj >= DEF_ESTALLA_EN)
            {
                if (_defCarasDelEstallido == null) return;
                VFXCore.CerrarLoteSiAbierto();
                try
                {
                    Figuras.EstallidoDeLaFigura.Dibujar(_mDefAncla - screenPos, _mDefReloj - DEF_ESTALLA_EN,
                        170f, NPC.whoAmI * 17 + 3, _defCarasDelEstallido);
                }
                catch (Exception ex)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo.Estallido", ex); }
                VFXCore.ReabrirLoteVanilla();
                return;
            }

            if (!PosturaDelDefinitivo(out int figura, out float escala, out float brillo, out float temblor,
                out Vector2 centroMundo, out float cierre))
                return;
            if (!CargarLasTexturasDelDefinitivo()) return;

            _defEdad++;
            Vector2 pantalla = centroMundo - screenPos;
            if (temblor > 0f)
            {
                pantalla += new Vector2(
                    (VFXCore.Hash01(NPC.whoAmI, _mDefReloj, 3) - 0.5f) * 2f * temblor,
                    (VFXCore.Hash01(NPC.whoAmI, _mDefReloj, 5) - 0.5f) * 2f * temblor);
            }
            Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
            int ancho = gd.Viewport.Width, alto = gd.Viewport.Height;
            int semilla = NPC.whoAmI * 17 + 3;
            float factor = escala * DEF_ESCALA_DE_LA_FIGURA;
            float giro = _defEdad * DEF_GIRO_DE_LA_FIGURA;

            // Se cierra el lote de sprites, se pinta la malla y se reabre tal como estaba
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                switch (figura)
                {
                    case 0:
                    {
                        // EL ENSAMBLAJE: las caras nacen sueltas y se cierran (la fase
                        // de cierre de la casa); cerradas del todo, el cubo brilla
                        Figuras.PosturaDelCuboSolar p = Figuras.GeometriaDelCuboSolar.Postura(
                            cierre < 1f ? 1f : 2f, Figuras.GeometriaDelCuboSolar.DuracionDelBrillo, _defEdad, cierre, centroMundo);
                        p.Brillo = brillo;
                        p.Giro += giro;
                        p.Despegue *= factor;
                        p.Lado *= factor;
                        p.Radio *= factor;
                        _defEscenaDelCubo ??= new Figuras.EscenaDelCuboSolar();
                        Figuras.GeometriaDelCuboSolar.Armar(in p, pantalla, matriz, ancho, alto, _defEscenaDelCubo);
                        Figuras.TexturasDelCuboSolar tx = _defTexturasDelCubo;
                        Figuras.PintorDelCuboSolar.Dibujar(in p, _defEscenaDelCubo, in tx, pantalla,
                            Figuras.PintorDelCuboSolar.FueraDePantalla(_defEscenaDelCubo, matriz, ancho, alto), semilla);
                        break;
                    }
                    case 1:
                    {
                        Figuras.PosturaDelDodecaedro p = Figuras.GeometriaDelDodecaedro.Postura(
                            2f, Figuras.GeometriaDelDodecaedro.DuracionDelBrillo, _defEdad, 1f, centroMundo);
                        p.Brillo = brillo;
                        p.Giro += giro;
                        p.Despegue *= factor;
                        p.RadioPentagono *= factor;
                        p.Radio *= factor;
                        _defEscenaDelDodecaedro ??= new Figuras.EscenaDelDodecaedro();
                        Figuras.GeometriaDelDodecaedro.Armar(in p, pantalla, matriz, ancho, alto, _defEscenaDelDodecaedro);
                        Figuras.TexturasDelDodecaedro tx = _defTexturasDelDodecaedro;
                        Figuras.PintorDelDodecaedro.Dibujar(in p, _defEscenaDelDodecaedro, in tx, pantalla,
                            Figuras.PintorDelDodecaedro.FueraDePantalla(_defEscenaDelDodecaedro, matriz, ancho, alto), semilla);
                        break;
                    }
                    default:
                    {
                        Figuras.PosturaDelIcosaedro p = Figuras.GeometriaDelIcosaedro.Postura(
                            2f, Figuras.GeometriaDelIcosaedro.DuracionDelBrillo, _defEdad, 1f, centroMundo);
                        p.Brillo = brillo;
                        p.Giro += giro;
                        p.Despegue *= factor;
                        p.RadioTriangulo *= factor;
                        p.Radio *= factor;
                        _defEscenaDelIcosaedro ??= new Figuras.EscenaDelIcosaedro();
                        Figuras.GeometriaDelIcosaedro.Armar(in p, pantalla, matriz, ancho, alto, _defEscenaDelIcosaedro);
                        Figuras.TexturasDelIcosaedro tx = _defTexturasDelIcosaedro;
                        Figuras.PintorDelIcosaedro.Dibujar(in p, _defEscenaDelIcosaedro, in tx, pantalla,
                            Figuras.PintorDelIcosaedro.FueraDePantalla(_defEscenaDelIcosaedro, matriz, ancho, alto), semilla);

                        // EL ESTALLIDO SE PREPARA: las caras del icosaedro contraído,
                        // tal como se ven en el último frame antes de explotar
                        if (_mDefFase == D_EXPLOSION)
                        {
                            if (_defCarasDelEstallido == null || _defCarasDelEstallido.Length != Figuras.GeometriaDelIcosaedro.Caras)
                            {
                                _defCarasDelEstallido = new Vector2[Figuras.GeometriaDelIcosaedro.Caras][];
                                for (int i = 0; i < _defCarasDelEstallido.Length; i++) _defCarasDelEstallido[i] = new Vector2[3];
                            }
                            for (int i = 0; i < _defCarasDelEstallido.Length; i++)
                            {
                                Figuras.CaraTriangular cara = _defEscenaDelIcosaedro.Caras[i];
                                Vector2[] v = _defCarasDelEstallido[i];
                                v[0] = cara.Pantalla0;
                                v[1] = cara.Pantalla1;
                                v[2] = cara.Pantalla2;
                            }
                        }
                        break;
                    }
                }
            }
            catch (Exception ex)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonSellado.Definitivo.Figura", ex); }
            VFXCore.ReabrirLoteVanilla();
        }

        /// <summary>EL RAYO DE UN OJO: de la almendra al punto donde nace el
        /// cubo (en el lote de coords de mundo de la corona).</summary>
        private void DibujarElRayoDelNacimiento(Vector2 ojo)
        {
            float crece, alfa;
            Vector2 meta;
            if (DefinitivoRayosArden)
            {
                int r = _mDefReloj;
                crece = Suave01((r - DEF_RAYOS_NACEN) / 20f);
                alfa = 1f - Suave01((r - (DEF_RAYOS_MUEREN - 20)) / 20f);
                meta = _mDefAncla + new Vector2(0f, DEF_NACIMIENTO_Y);
            }
            else
            {
                // v6.237 — «los ojos del jefe Aethon sellado se quedan rodeando
                // la geometria y son estos los que provocan que de la geometria
                // salga el ataque de ira con shader de universo»: mientras
                // cargan un barrido, sus rayos corren de cada ojo al centro
                // de la figura (donde nace el haz) y arden hasta que este
                // muere.
                float carga = DefinitivoActivo ? CargaDeLosOjos(_mDefFase, _mDefReloj) : -1f;
                if (carga < 0f) return;
                crece = Suave01(carga);
                alfa = 0.30f + 0.70f * carga;
                meta = _mDefAncla;
            }
            if (alfa <= 0.01f) return;
            Vector2 fin = Vector2.Lerp(ojo, meta, crece);
            if (Vector2.Distance(ojo, fin) < 4f) return;
            // v6.235 — el rayo nació dibujándose con la librería de órbitas,
            // que pinta sobre el lote VANILLA; aquí la corona está dibujando
            // en el lote VFX de coords de mundo y el lote vanilla está
            // CERRADO, así que el Draw moría con «Begin must be called» en
            // cada frame de la fase de los ojos (77 fallos en el client.log
            // de la v6.234). Ahora es una LÍNEA de la casa, del mismo lote
            // que la corona que la llama, con el mismo grosor de cápsula.
            VFXCore.Line(ojo, fin, LibreriaDeOrbitas.Tint(new Color(255, 226, 150), 0.8f * alfa),
                (3.5f + 5f * crece) * 1.9f);
        }

        /// <summary>Los ojos se hinchan con la carga del definitivo.</summary>
        private float DefCargaDelOjo()
        {
            if (DefinitivoMiradaAbajo) return 1f + 0.45f * Suave01(_mDefReloj / 30f);
            // v6.237 — los ojos también se hinchan con la carga de los barridos
            // de la geometría
            float carga = DefinitivoActivo ? CargaDeLosOjos(_mDefFase, _mDefReloj) : -1f;
            return carga > 0f ? 1f + 0.45f * carga : 1f;
        }

        /// <summary>El vaivén del dios aturdido (los 2 segundos de la carta).</summary>
        private float DefVaivenDelAturdido(float t)
            => DefinitivoAturdido ? 0.22f * MathF.Sin(t * 7.5f) : 0f;
    }
}
