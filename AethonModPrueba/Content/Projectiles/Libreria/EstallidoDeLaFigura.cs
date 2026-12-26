using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects.Bruma;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Libreria
{
    /// <summary>
    /// EstallidoDeLaFigura — v6.232 → v6.233 — EL ESTALLIDO DE LAS TRES FIGURAS
    /// SOLARES. La carta de la v6.232 pedía la bruma de la gigante roja y nada
    /// de texturas; la de la v6.233 añade: «asegúrate de mejorar sus
    /// animaciones en especial al momento de estallar; cada cara de las 3
    /// geometrías debe brillar y en el momento de explotar esta debe ser
    /// impresionante».
    ///
    /// LA RECETA, todo procedural (sin texturas de explosión y sin polvo):
    ///  · LA BRUMA DE LA GIGANTE ROJA (la de la v6.232, intacta): la nube
    ///    madre, el círculo exterior de dieciséis cúmulos, el círculo interior
    ///    morado y el aliento aditivo.
    ///  · EL BAÑO DE LUZ: el fogonazo blanco de la ignición (los primeros 9
    ///    ticks) y la FLOR MORADA de ocho pétalos que se abre entre los ticks
    ///    2 y 22; con el destello local y el golpe de cámara de la casa.
    ///  · LA CRUZ y los CATORCE RAYOS: líneas de luz que corren al borde y se
    ///    afilan hasta desaparecer.
    ///  · LAS CARAS HECHAS FRAGMENTOS: el proyectil le entrega los polígonos
    ///    de la figura cerrada y cada una vuela hacia su propio borde (4 ticks
    ///    pegada al conjunto), gira hasta ±3,5 rad, se encoge a la mitad y se
    ///    apaga del blanco al azul y al morado.
    ///  · LAS 46 CHISPAS: trazos que salen despedidos y dejan su estela.
    ///  · LAS 10 RUNAS del abecedario solar, girando hacia fuera.
    ///  · LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA (LibreriaDeOndas.Shock;
    ///    el frente llega al borde en 14 ticks) y su ECO, más ancho y lento.
    ///
    /// Es cosmético: cada pantalla pinta el suyo.
    /// </summary>
    public static class EstallidoDeLaFigura
    {
        /// <summary>LA VIDA DE LA BRUMA: 54 ticks (0,9 s), para que el humo
        /// alcance a abrirse y disolverse. El banco del cubo deja morir a la
        /// esfera hasta 60 ticks después del brillo: la bruma cabe (54).</summary>
        public const int VidaDeLaBruma = 54;

        /// <summary>El frente de la onda de choque llega al borde en 14 ticks
        /// (el «onda 14» del contrato de las tres figuras).</summary>
        public const int TicksDeLaOnda = 14;

        /// <summary>La vida de los fragmentos (las caras hechas añicos): 30 ticks.</summary>
        public const int VidaDeLosFragmentos = 30;

        /// <summary>La vida de las chispas y de las runas: 36 ticks.</summary>
        public const int VidaDeLasChispas = 36;

        /// <summary>La vida de los rayos: 16 ticks.</summary>
        public const int VidaDeLosRayos = 16;

        /// <summary>Las chispas del estallido.</summary>
        public const int Chispas = 46;

        /// <summary>Los rayos del estallido.</summary>
        public const int Rayos = 14;

        /// <summary>Las runas del abecedario solar que salen despedidas.</summary>
        public const int RunasDelEstallido = 10;

        private const int Cumulos = 16;
        private const int CumulosDelVacio = 10;
        private const int Petalos = 8;

        /// <summary>La escala de la bruma: la de la gigante es radio/920; la
        /// figura (240 px) usa radio/640 para que su círculo quede MÁS
        /// cargado de humo que el de la gigante, como pide la carta.</summary>
        private const float RadioDeReferencia = 640f;

        // ── LA PALETA DEL ESTALLIDO: el humo del sol blanco-azul-morado apagándose ──
        /// <summary>El humo ÍNDIGO de la figura disuelta (oscuro: la luz la pone el estallido).</summary>
        private static readonly Color Masa = new Color(52, 44, 118);
        /// <summary>El azul claro del interior de los cúmulos.</summary>
        private static readonly Color MasaClara = new Color(128, 146, 232);
        /// <summary>La bruma MORADA del vacío (la quemadura que deja).</summary>
        private static readonly Color MasaVioleta = new Color(92, 54, 158);
        /// <summary>El aliento aditivo de afuera (azul) y el de adentro (morado).</summary>
        private static readonly Color Aliento = new Color(176, 200, 255);
        private static readonly Color AlientoVacio = new Color(178, 124, 255);
        /// <summary>El fogonazo: la primera luz blanca del círculo.</summary>
        private static readonly Color Destello = new Color(255, 246, 255);
        /// <summary>El color de la onda de choque.</summary>
        private static readonly Color ColorDeLaOnda = new Color(214, 206, 255);
        /// <summary>La luz del festival: blanco → azul → morado.</summary>
        private static readonly Color Blanco = new Color(255, 255, 255);
        private static readonly Color Azul = new Color(168, 196, 255);
        private static readonly Color Morado = new Color(158, 112, 240);
        private static readonly Color RunaMorada = new Color(198, 150, 255);
        private static readonly Color RunaMoradaClara = new Color(238, 222, 255);

        // EL GOLPE DE CÁMARA: una sola vez por estallido (el pintado corre
        // más de una vez por tick cuando los FPS pasan de 60).
        private static int _semillaDelGolpe = int.MinValue;
        private static uint _tickDelGolpe;

        /// <summary>El polígono de trabajo del fragmento (sin basura por frame).</summary>
        private static readonly Vector2[] _fragmento = new Vector2[8];

        /// <summary>La fracción del radio que ya ocupa la bruma a una edad
        /// (el easeOutCubic de la gigante: arranca EXPLOTA y frena).</summary>
        public static float Apertura(float edad)
        {
            float vida = MathHelper.Clamp(edad / VidaDeLaBruma, 0f, 1f);
            return 1f - (1f - vida) * (1f - vida) * (1f - vida);
        }

        /// <summary>El vuelo de todo lo que sale despedido: de 0 a 1 en
        /// «vida» ticks, con el mismo easeOutCubic de la bruma.</summary>
        public static float Vuelo(float edad, float vida)
        {
            float f = MathHelper.Clamp(edad / MathF.Max(vida, 1f), 0f, 1f);
            return 1f - (1f - f) * (1f - f) * (1f - f);
        }

        /// <summary>
        /// PINTA EL ESTALLIDO en el lote de la figura. «centro» llega en
        /// coordenadas de PANTALLA; el radio, en px del mundo. Deja el lote
        /// vanilla abierto tal como lo encontró.
        /// </summary>
        public static void Dibujar(Vector2 centro, int edad, float radio, int semilla)
            => Dibujar(centro, edad, radio, semilla, null);

        /// <summary>
        /// PINTA EL ESTALLIDO con LAS CARAS DE LA FIGURA: «caras» son los
        /// polígonos de la figura cerrada (coordenadas de pantalla, las mismas
        /// del centro) y vuelan hechas fragmentos. Sin caras (null), el
        /// estallido es el mismo sin los fragmentos.
        /// </summary>
        public static void Dibujar(Vector2 centro, int edad, float radio, int semilla, Vector2[][] caras)
        {
            if (Main.dedServ || radio < 4f) return;
            try
            {
                DibujarLaBruma(centro, edad, radio, semilla);
                DibujarElFestival(centro, edad, radio, semilla, caras);
            }
            catch (Exception ex)
            {
                RegistroSistema.Fallo("EstallidoDeLaFigura", ex);
            }
            finally
            {
                VFXCore.RestaurarLoteVanilla();
            }
        }

        private static void DibujarLaBruma(Vector2 centro, int edad, float radio, int semilla)
        {
            float t = Main.GlobalTimeWrappedHourly;
            float vida = MathHelper.Clamp(edad / (float)VidaDeLaBruma, 0f, 1f);
            float fadeIn = MathHelper.Clamp(vida * 5f, 0f, 1f);
            float apagon = 1f - vida;                            // se muere disolviéndose
            if (apagon <= 0.03f) return;

            // EL RADIO DEL CÍRCULO: easeOutCubic — arranca EXPLOTA y frena.
            float abre = Apertura(edad);
            float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * radio;
            float esc = radio / RadioDeReferencia;
            semilla = semilla % 97 + 11;
            // El aliento (VFXCore.Quad) viaja en coordenadas del MUNDO; el
            // humo y la onda de choque, en las de la pantalla.
            Vector2 centroMundo = centro + Main.screenPosition;

            // EL HUMO: el lote de masa de la casa (alpha: el humo que OCLUYE).
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginMass();
                // LA NUBE MADRE: la figura cerrada disolviéndose.
                if (vida < 0.35f)
                {
                    float corazon = 1f - vida / 0.35f;
                    EfectoDeBruma.Cloud(centro, 300f * esc * (0.6f + 0.4f * corazon), Masa,
                        semilla, t, 5, alpha: 0.55f * apagon * corazon);
                    EfectoDeBruma.Cloud(centro, 170f * esc * (0.6f + 0.4f * corazon), MasaVioleta,
                        semilla + 7, t * 0.9f, 4, alpha: 0.40f * apagon * corazon);
                }
                // EL CÍRCULO EXTERIOR: se expande, SE DESGARRA (crece) y DERIVA tangencialmente.
                for (int k = 0; k < Cumulos; k++)
                {
                    float ang = k / (float)Cumulos * MathHelper.TwoPi
                        + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float tamano = (150f + 130f * vida) * esc;
                    EfectoDeBruma.Cloud(pos, tamano, Masa,
                        semilla + 17 + k * 31, t + k * 0.53f, 3,
                        alpha: 0.58f * apagon * fadeIn);
                    EfectoDeBruma.Cloud(pos, tamano * 0.55f, MasaClara,
                        semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2,
                        alpha: 0.34f * apagon * fadeIn);
                }
                // EL CÍRCULO INTERIOR (el 55 % — la nova densa de la receta) EN MORADO: el vacío.
                for (int k = 0; k < CumulosDelVacio; k++)
                {
                    float ang = k / (float)CumulosDelVacio * MathHelper.TwoPi
                        + semilla * 0.31f - vida * 0.6f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                    EfectoDeBruma.Cloud(pos, (110f + 80f * vida) * esc, MasaVioleta,
                        semilla + 101 + k * 37, t + k * 0.61f, 3,
                        alpha: 0.46f * apagon * fadeIn);
                }
            }
            finally
            {
                try { Main.spriteBatch.End(); } catch (Exception ex) { RegistroSistema.Fallo("EstallidoDeLaFigura.bruma", ex); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL ALIENTO de la nova (toda bruma oscura necesita aliento
            // aditivo para leerse de noche): azul afuera, morado adentro.
            try
            {
                VFXCore.Begin();
                for (int k = 0; k < Cumulos; k++)
                {
                    float ang = k / (float)Cumulos * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos + Main.screenPosition, Aliento * (0.13f * apagon * fadeIn * late),
                        new Vector2(150f * esc, 150f * esc));
                }
                for (int k = 0; k < CumulosDelVacio; k++)
                {
                    float ang = k / (float)CumulosDelVacio * MathHelper.TwoPi + semilla * 0.31f - vida * 0.6f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 1.7f + k * 2.11f);
                    VFXCore.Quad(pos + Main.screenPosition, AlientoVacio * (0.10f * apagon * fadeIn * late),
                        new Vector2(120f * esc, 120f * esc));
                }
                // EL FOGONAZO INICIAL (la primera luz del círculo).
                if (edad < 12f)
                {
                    float fogonazo = 1f - edad / 12f;
                    VFXCore.Quad(centroMundo, Destello * (0.65f * fogonazo * fogonazo),
                        new Vector2(420f * fogonazo * esc + 40f, 420f * fogonazo * esc + 40f));
                }
                VFXCore.FlushAdditive();
            }
            catch (Exception ex)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("EstallidoDeLaFigura.aliento", ex);
            }
        }

        /// <summary>
        /// EL FESTIVAL DE LUZ (v6.233): el baño de luz, la cruz, los rayos,
        /// las chispas, los fragmentos de las caras y las runas en UN lote
        /// aditivo; después las dos ondas. Todo determinista por semilla.
        /// </summary>
        private static void DibujarElFestival(Vector2 centro, int edad, float radio, int semilla, Vector2[][] caras)
        {
            float esc = radio / RadioDeReferencia;
            semilla = semilla % 97 + 11;
            Vector2 centroMundo = centro + Main.screenPosition;

            // EL DESTELLO LOCAL Y EL GOLPE DE CÁMARA: al nacer el estallido, una vez.
            if (edad <= 0 && (_semillaDelGolpe != semilla || _tickDelGolpe != Main.GameUpdateCount))
            {
                _semillaDelGolpe = semilla;
                _tickDelGolpe = Main.GameUpdateCount;
                LibreriaDeOndas.Flash(Destello, 0.42f, 10, centroMundo);
                LibreriaDeOndas.Kick(5f, 10);
            }

            try
            {
                VFXCore.Begin();
                DibujarElBanoDeLuz(centroMundo, edad, radio, esc, semilla);
                DibujarLaCruz(centroMundo, edad, radio, esc);
                DibujarLosRayos(centroMundo, edad, radio, esc, semilla);
                DibujarLasChispas(centroMundo, edad, radio, semilla);
                DibujarLosFragmentos(centro, centroMundo, edad, radio, semilla, caras);
                DibujarLasRunas(centroMundo, edad, radio, semilla);
                VFXCore.FlushAdditive();
            }
            catch (Exception ex)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("EstallidoDeLaFigura.festival", ex);
            }

            // LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA: el frente corre al
            // borde en 14 ticks…
            float frente = edad / (TicksDeLaOnda + 6f);
            if (frente < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, centro, frente, radio, ColorDeLaOnda,
                        0.75f * (1f - frente), semilla, 14f, CaidaDeOnda.Quadratic, chromatic: true);
                }
                catch (Exception ex)
                {
                    RegistroSistema.Fallo("EstallidoDeLaFigura.onda", ex);
                }
                VFXCore.CerrarLoteSiAbierto();
            }
            // …Y SU ECO: una segunda onda, más ancha (1,3 veces el radio) y
            // lenta, que sale 7 ticks después y tarda 30 en irse.
            float eco = (edad - 7f) / 30f;
            if (eco > 0f && eco < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, centro, eco, radio * 1.3f, Morado,
                        0.45f * (1f - eco), semilla + 5, 9f, CaidaDeOnda.Slow);
                }
                catch (Exception ex)
                {
                    RegistroSistema.Fallo("EstallidoDeLaFigura.eco", ex);
                }
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>EL BAÑO DE LUZ: el fogonazo blanco de la ignición (9
        /// ticks), la flor morada de ocho pétalos (ticks 2 a 22) y el corazón
        /// que respira mientras vive la bruma.</summary>
        private static void DibujarElBanoDeLuz(Vector2 centroMundo, int edad, float radio, float esc, int semilla)
        {
            if (edad < 9)
            {
                float apaga = 1f - edad / 9f;
                float diametro = radio * 2.3f * (0.55f + 0.45f * apaga);
                VFXCore.Quad(centroMundo, Blanco * (0.80f * apaga * apaga),
                    new Vector2(diametro, diametro));
            }
            float flor = (edad - 2f) / 20f;
            if (flor >= 0f && flor < 1f)
            {
                float abre = Vuelo(edad - 2, 20f);
                float giro = semilla * 0.21f + abre * 0.6f;
                for (int k = 0; k < Petalos; k++)
                {
                    float ang = giro + k / (float)Petalos * MathHelper.TwoPi;
                    float largo = radio * (0.5f + 0.9f * abre);
                    VFXCore.Quad(centroMundo, Morado * (0.34f * (1f - flor) * (1f - flor)),
                        new Vector2(largo, radio * 0.30f * (1f - 0.5f * abre)), ang);
                }
            }
            if (edad < VidaDeLaBruma)
            {
                float vida = edad / (float)VidaDeLaBruma;
                float late = 0.8f + 0.2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 6f);
                float diametroCorazon = radio * 1.5f * MathHelper.Lerp(1f, 0.62f, vida);
                VFXCore.Quad(centroMundo, Azul * (0.26f * (1f - vida) * (1f - vida) * late),
                    new Vector2(diametroCorazon, diametroCorazon));
            }
        }

        /// <summary>LA CRUZ de la ignición: dos rayos que cruzan el centro
        /// (horizontal y vertical), gruesos al nacer y afinados al morir.</summary>
        private static void DibujarLaCruz(Vector2 centroMundo, int edad, float radio, float esc)
        {
            if (edad >= 12) return;
            float f = edad / 12f;
            float fuerza = (1f - f) * (1f - f);
            float largo = radio * (1.1f + 0.5f * f);
            float grosor = (26f * esc + 6f) * (1f - 0.6f * f);
            Color tinta = Blanco * (0.55f * fuerza);
            VFXCore.Line(centroMundo - Vector2.UnitX * largo, centroMundo + Vector2.UnitX * largo, tinta, grosor);
            VFXCore.Line(centroMundo - Vector2.UnitY * largo, centroMundo + Vector2.UnitY * largo, tinta, grosor);
        }

        /// <summary>LOS CATORCE RAYOS: salen del centro, corren hasta su
        /// alcance con el easeOutCubic y se afilan hasta desaparecer; cada
        /// uno con su largo (0,55 a 1,05 del radio) y su sesgo.</summary>
        private static void DibujarLosRayos(Vector2 centroMundo, int edad, float radio, float esc, int semilla)
        {
            if (edad >= VidaDeLosRayos) return;
            float f = edad / (float)VidaDeLosRayos;
            float vuelo = Vuelo(edad, VidaDeLosRayos);
            float fuerza = (1f - f) * (1f - f);
            for (int k = 0; k < Rayos; k++)
            {
                float ang = k / (float)Rayos * MathHelper.TwoPi + semilla * 0.37f + (k % 2) * 0.11f;
                Vector2 rumbo = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                float largo = radio * (0.55f + 0.5f * VFXCore.Hash01(semilla, 510 + k, 61)) * vuelo;
                if (largo < 2f) continue;
                float grosor = (7f * esc + 3f) * (1f - f) + 1f;
                Color tinta = Color.Lerp(Morado, Blanco, fuerza) * (0.55f * fuerza);
                VFXCore.Line(centroMundo + rumbo * radio * 0.05f, centroMundo + rumbo * largo, tinta, grosor);
                VFXCore.Line(centroMundo + rumbo * radio * 0.05f, centroMundo + rumbo * largo * 0.7f,
                    Blanco * (0.45f * fuerza), MathF.Max(1.2f, grosor * 0.4f));
            }
        }

        /// <summary>LAS 46 CHISPAS: trazos que salen despedidos del centro
        /// (cada uno con su rumbo, su alcance y su vida), dejan su estela y
        /// se apagan del blanco al morado.</summary>
        private static void DibujarLasChispas(Vector2 centroMundo, int edad, float radio, int semilla)
        {
            if (edad >= VidaDeLasChispas) return;
            for (int k = 0; k < Chispas; k++)
            {
                float vidaK = 18f + 18f * VFXCore.Hash01(semilla, 600 + k, 67);
                float f = MathHelper.Clamp(edad / vidaK, 0f, 1f);
                if (f >= 1f) continue;
                float ang = VFXCore.Hash01(semilla, 601 + k, 69) * MathHelper.TwoPi;
                Vector2 rumbo = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                float alcance = radio * (0.25f + 0.85f * VFXCore.Hash01(semilla, 602 + k, 71)) * Vuelo(edad, vidaK);
                Vector2 punta = centroMundo + rumbo * alcance;
                float estela = (10f + 24f * VFXCore.Hash01(semilla, 603 + k, 73)) * (1f - f);
                Color tinta = Color.Lerp(Morado, Blanco, 1f - f) * (0.85f * (1f - f * f));
                VFXCore.Line(punta - rumbo * estela, punta, tinta, 2.6f);
            }
        }

        /// <summary>
        /// LOS FRAGMENTOS: cada cara de la figura cerrada vuela hacia SU
        /// borde (el rumbo del centro a su baricentro), pegada al conjunto
        /// los 4 primeros ticks, hasta el 42-100 % del radio; gira hasta
        /// ±3,5 rad, se encoge a la mitad y se apaga del blanco al azul y al
        /// morado. El relleno es un abanico de triángulos hecho con líneas.
        /// </summary>
        private static void DibujarLosFragmentos(Vector2 centro, Vector2 centroMundo, int edad, float radio,
            int semilla, Vector2[][] caras)
        {
            if (caras == null || edad >= VidaDeLosFragmentos) return;
            float vida = edad / (float)VidaDeLosFragmentos;
            float vuelo = edad <= 4 ? 0f : Vuelo(edad - 4, VidaDeLosFragmentos - 4);
            float alpha = vida < 0.6f ? 1f : 1f - (vida - 0.6f) / 0.4f;
            Color fuego = vida < 0.3f ? Blanco : vida < 0.65f ? Azul : Morado;
            Color relleno = fuego * (0.5f * alpha);
            Color borde = Color.Lerp(Blanco, fuego, 0.35f) * (0.9f * alpha);

            for (int i = 0; i < caras.Length; i++)
            {
                Vector2[] v = caras[i];
                if (v == null || v.Length < 3) continue;
                Vector2 baricentro = Vector2.Zero;
                for (int j = 0; j < v.Length; j++) baricentro += v[j];
                baricentro /= v.Length;

                Vector2 rumbo = baricentro - centro;
                if (rumbo.LengthSquared() < 4f)
                {
                    float ang = VFXCore.Hash01(semilla, 650 + i, 77) * MathHelper.TwoPi;
                    rumbo = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                }
                else rumbo.Normalize();

                float distancia = radio * (0.42f + 0.58f * VFXCore.Hash01(semilla, 651 + i, 79)) * vuelo;
                float giro = (VFXCore.Hash01(semilla, 652 + i, 81) - 0.5f) * 7f * vuelo;
                float escala = 1f - 0.5f * vuelo;
                Vector2 asiento = centroMundo + rumbo * distancia + (baricentro - centro);

                for (int j = 0; j < v.Length; j++)
                    _fragmento[j] = asiento + (v[j] - baricentro) * escala;
                if (giro != 0f)
                    for (int j = 0; j < v.Length; j++)
                        _fragmento[j] = asiento + (_fragmento[j] - asiento).RotatedBy(giro);
                PoligonoLleno(_fragmento, v.Length, relleno, borde);
            }
        }

        /// <summary>
        /// LAS 10 RUNAS del abecedario solar salen despedidas, girando
        /// hacia fuera (las pares moradas, las impares azules), encogiéndose
        /// y apagándose con el cuadrado de su vida.
        /// </summary>
        private static void DibujarLasRunas(Vector2 centroMundo, int edad, float radio, int semilla)
        {
            if (edad >= VidaDeLasChispas) return;
            float vida = edad / (float)VidaDeLasChispas;
            float brillo = (1f - vida) * (1f - vida) * 0.95f;
            float escalaBase = Math.Max(0.6f, radio / 240f);
            for (int k = 0; k < RunasDelEstallido; k++)
            {
                float ang = VFXCore.Hash01(semilla, 720 + k, 87) * MathHelper.TwoPi
                    + vida * (k % 2 == 0 ? 0.9f : -0.9f);
                float alcance = radio * (0.30f + 0.62f * VFXCore.Hash01(semilla, 721 + k, 89)) * Vuelo(edad, VidaDeLasChispas);
                Vector2 pos = centroMundo + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * alcance;
                bool morada = k % 2 == 0;
                LibreriaDeSigilos.Runa(pos, ang + MathHelper.PiOver2, LibreriaDeSigilos.RunasSolares,
                    (k * 3 + semilla) % LibreriaDeSigilos.RunasSolares.Length, (1.25f - 0.5f * vida) * escalaBase,
                    Main.GlobalTimeWrappedHourly, k * 0.7f,
                    morada ? RunaMorada : LibreriaDeSigilos.CuerpoAzul,
                    morada ? RunaMoradaClara : LibreriaDeSigilos.PuntaAzul, brillo);
            }
        }

        /// <summary>Un polígono convexo LLENO (el fragmento de una cara): un
        /// abanico de triángulos desde el baricentro, cada triángulo tendido
        /// con líneas paralelas a su base (sin textura), y el borde encima.</summary>
        private static void PoligonoLleno(Vector2[] v, int lados, Color relleno, Color borde)
        {
            Vector2 baricentro = Vector2.Zero;
            for (int j = 0; j < lados; j++) baricentro += v[j];
            baricentro /= lados;
            for (int j = 0; j < lados; j++)
                TrianguloLleno(baricentro, v[j], v[(j + 1) % lados], relleno);
            for (int j = 0; j < lados; j++)
                VFXCore.Line(v[j], v[(j + 1) % lados], borde, 2.2f);
        }

        /// <summary>Un triángulo lleno: el lado más largo hace de base y la
        /// altura se tiende con líneas de unos 3,5 px (entre 2 y 16 tramas).</summary>
        private static void TrianguloLleno(Vector2 a, Vector2 b, Vector2 c, Color tinta)
        {
            float ab = Vector2.DistanceSquared(a, b), bc = Vector2.DistanceSquared(b, c), ca = Vector2.DistanceSquared(c, a);
            Vector2 punta, izquierda, derecha;
            if (ab >= bc && ab >= ca) { punta = c; izquierda = a; derecha = b; }
            else if (bc >= ca) { punta = a; izquierda = b; derecha = c; }
            else { punta = b; izquierda = c; derecha = a; }

            float altura = Vector2.Distance(punta, (izquierda + derecha) * 0.5f);
            int tramas = Math.Clamp((int)MathF.Ceiling(altura / 3.5f), 2, 16);
            float grosor = altura / tramas + 0.6f;
            for (int i = 1; i <= tramas; i++)
            {
                float f = i / (float)tramas;
                VFXCore.Line(Vector2.Lerp(punta, izquierda, f), Vector2.Lerp(punta, derecha, f), tinta, grosor);
            }
        }
    }
}
