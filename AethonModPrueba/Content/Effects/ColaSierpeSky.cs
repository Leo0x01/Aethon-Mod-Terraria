using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;
using AethonModPrueba.Content.NPCs;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Effects
{
    // ======================================================================
    //  v6.50.41 — EL CIELO DE LA LLEGADA (EL MEDIO DÍA DEL DESTELLO).
    //
    //  Petición del usuario: «el destello inicial de cuando aparece el
    //  jefe debe ser un brillo que viene del mismo sol en donde aparece
    //  el jefe, debe estar centrado en el sol y difuminarse hacia los
    //  bordes hasta ser transparente, además el sol no se apaga».
    //
    //  LA SECUENCIA (leída del espejo AethonRecuerdo.SubLlegada — vive en
    //  TODAS las máquinas):
    //  · SUB 10 (EL MUNDO TIEMBLA): LOS DESTELLOS — chispas de luz
    //    naciendo y muriendo por todo el cielo + las SIETE COLUMNAS
    //    lejanas alzándose (el eco del Juicio) + LA VENTANA pequeña
    //    abriéndose DONDE ESTÁ EL SOL.
    //  · SUB 11 (EL TIEMPO CORRE): el sol ATRAVIESA el cielo — LA
    //    VENTANA LO SIGUE (la puerta de la luz persiguiendo a su dueño).
    //  · SUB 12 (EL DESTELLO NACE DEL SOL): EL BRILLO RADIAL — centrado
    //    en el sol, creciendo hasta inundar la pantalla y muriendo en
    //    TRANSPARENTE justo en los bordes (el degradé del SoftGlow
    //    termina donde termina la pantalla); en su pico, Aethon se
    //    materializa BAJO el sol. El sol NO SE APAGA: el brillo es
    //    aditivo ENCIMA de él — brilla con intensidad, vivo.
    //  · SUB 13 (EL DESCENSO): el cielo de la llegada se disuelve — la
    //    oscuridad y el sol negro MURIERON (v6.50.41); solo queda el
    //    resplandor dorado permanente mientras la luz viva (y el
    //    violeta del ECLIPSE, el ataque, cuando la luz se apaga).
    //
    //  El mecanismo es EL MISMO DE SIEMPRE (el hallazgo R59-a que la
    //  casa hereda): SkyManager.DrawToDepth pinta ENTRE LAS CAPAS del
    //  paisaje — el resplandor queda DETRÁS de las montañas cercanas y
    //    DELANTE de las nubes lejanas (la luz baña el horizonte).
    // ======================================================================
    public class ColaSierpeSky : CustomSky
    {
        /// <summary>Profundidad falsa de la luz (la banda de montañas).</summary>
        private const float Profundidad = 6.5f;

        /// <summary>El resplandor aparece al presentar la luz (fade 2 s).</summary>
        private float _alpha = 0f;
        private bool _activo = false;
        private bool _pintadoEsteFrame = false;

        /// <summary>Bandera de descarga (la casa: el cielo muerto jamás toca ModContent).</summary>
        public static bool Descargado = false;

        // === LOS DESTELLOS DEL CIELO (las chispas de la llegada) ===
        private struct Destello
        {
            public Vector2 Pos;
            public int Edad;
            public int Vida;
            public float Tam;
        }
        private readonly Destello[] _destellos = new Destello[18];
        private int _cursor = 0;

        // ==================================================================
        //  EL CICLO DE VIDA (GameEffect 2026: Activate/Deactivate con params)
        // ==================================================================
        public override void Activate(Vector2 position, params object[] args) => _activo = true;

        public override void Deactivate(params object[] args) => _activo = false;

        public override void Reset()
        {
            _activo = false;
            _alpha = 0f;
        }

        public override bool IsActive() => _activo || _alpha > 0.001f;

        public override void Update(GameTime gameTime)
        {
            if (Descargado) { _alpha = 0f; return; }
            // EL FADE DE PRESENTACIÓN: 2 s de entrante, 1.5 s de salida.
            float objetivo = _activo ? 1f : 0f;
            float paso = _activo ? (1f / 120f) : (1f / 90f);
            _alpha = MathHelper.Clamp(_alpha + MathF.Sign(objetivo - _alpha) * paso, 0f, 1f);
            _pintadoEsteFrame = false;

            // === LOS DESTELLOS NACEN (subs 9-10: la presentación (la
            //     carrera) y la aparición — v6.50.52: la presentación ES
            //     la carrera; el cielo se llena de chispas que nacen y
            //     mueren, cada cliente las ve suyas) ===
            int sub = AethonRecuerdo.SubLlegada;
            if (!Main.gameMenu && (sub == 9 || sub == 10) && Main.rand.NextBool(5))
            {
                ref Destello d = ref _destellos[_cursor];
                d.Pos = new Vector2(
                    Main.screenWidth * Main.rand.NextFloat(0.04f, 0.96f),
                    Main.screenHeight * Main.rand.NextFloat(0.04f, 0.42f));
                d.Edad = 0;
                d.Vida = Main.rand.Next(26, 52);
                d.Tam = Main.rand.NextFloat(22f, 58f);
                _cursor = (_cursor + 1) % _destellos.Length;
            }
            // todos envejecen
            for (int i = 0; i < _destellos.Length; i++)
                if (_destellos[i].Edad < _destellos[i].Vida) _destellos[i].Edad++;
        }

        // ==================================================================
        //  EL DIBUJO — EN LA BANDA DE MONTAÑAS (después de las nubes
        //  lejanas, antes de las capas frontales → el resplandor baña
        //  el horizonte de verdad).
        // ==================================================================
        public override void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth)
        {
            if (Descargado || _alpha <= 0.01f || _pintadoEsteFrame) return;
            if (!(minDepth < 8.2f && minDepth > 1.5f)) return;
            _pintadoEsteFrame = true;

            // La red de seguridad de siempre (v6.50.20): el cielo jamás
            // puede romper el render del juego.
            try { PintarResplandor(spriteBatch); }
            catch
            {
                _alpha = 0f;
                _activo = false;
            }
        }

        // ==================================================================
        //  EL RESPLANDOR — v6.50.37 — EL CIELO DE LA LLEGADA
        //
        //  EL CONTRATO DEL LOTE (la lección del client.log, v6.50.20):
        //  CustomSky.Draw corre DENTRO del lote del fondo de vanilla
        //  (lote ABIERTO). El patrón del cielo de jefe: End del lote de vanilla
        //  → lotes propios con LA MISMA MATRIZ del fondo → devolver el
        //  lote del fondo ABIERTO para el End de vanilla. Las sondas de
        //  la casa blindan cada cierre.
        // ==================================================================
        private void PintarResplandor(SpriteBatch sb)
        {
            if (Main.gameMenu) return;

            // === LEER EL ESTADO DEL MUNDO (el espejo de la casa — vive
            //     en todas las máquinas leyendo ai[] del jefe) ===
            int sub = AethonRecuerdo.SubLlegada;
            bool eclipse = false;
            int tipoJefe = ModContent.NPCType<AethonRecuerdo>();
            try
            {
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n != null && n.active && n.type == tipoJefe && n.ai[1] == 3f)
                    {
                        eclipse = true;
                        break;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }

            // LA LLEGADA: intensidad 1 mientras los subs 9-10 (v6.50.52 —
            // la presentación ES la carrera; la aparición es el sub 10);
            // después la puerta de la luz se disuelve.
            float objetivoLlegada = (sub == 9 || sub == 10) ? 1f : 0f;
            float pasoLlegada = objetivoLlegada > _llegadaVista ? (1f / 25f) : (1f / 22f);
            _llegadaVista = MathHelper.Clamp(
                _llegadaVista + MathF.Sign(objetivoLlegada - _llegadaVista) * pasoLlegada,
                0f, 1f);

            // === LA MATRIZ DEL PAISAJE (la reconstrucción EXACTA del lote
            //     del fondo — literal de la investigación) ===
            Matrix m = Main.BackgroundViewMatrix.TransformationMatrix;
            m.Translation -= Main.BackgroundViewMatrix.ZoomMatrix.Translation *
                new Vector3(1f,
                    Main.BackgroundViewMatrix.Effects.HasFlag(SpriteEffects.FlipVertically) ? -1f : 1f,
                    1f);

            float t = Main.GlobalTimeWrappedHourly;
            Texture2D glow = VFXCore.SoftGlow;
            Texture2D orbe = VFXCore.GlowOrb;
            Vector2 origen = new Vector2(glow.Width, glow.Height) * 0.5f;
            float w = Main.screenWidth;
            float h = Main.screenHeight;

            // === 0. CERRAR el lote del fondo de vanilla (llega ABIERTO) ===
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                // === 1) EL VELO DEL CIELO (lote aditivo: la luz inunda) ===
                sb.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None,
                    Main.Rasterizer, null, m);
                try
                {
                    // EL COLOR del cielo: dorado vivo… o el violeta del
                    // ECLIPSE (el ataque — la oscuridad de la llegada
                    // MURIÓ en la v6.50.41; mientras la luz vive, el
                    // horizonte ARDE dorado).
                    Color cLuz = eclipse ? new Color(110, 70, 190)
                        : new Color(255, 226, 140);

                    // EL RESPLANDOR PERMANENTE: mientras la luz vive, el
                    // horizonte arde suave.
                    float pulso = 0.82f + 0.18f * MathF.Sin(t * 0.9f);
                    float baseBrillo = eclipse ? 0.05f : 0.10f;
                    sb.Draw(glow, new Vector2(w * 0.5f, -h * 0.55f), null,
                        cLuz * (_alpha * baseBrillo * pulso), 0f, origen,
                        new Vector2(w * 2.6f / glow.Width, h * 1.6f / glow.Height),
                        SpriteEffects.None, 0f);

                    // =============================================================
                    //  v6.50.59 — LA AURORA DE LA PRESENTACIÓN (la letra:
                    //  «el cielo entero no se ilumina, solo salen particulas,
                    //  debe tambien iluminarce con aurora blanca y dorada
                    //  igual que la aurora de la emperatriz pero en todo el
                    //  cielo»): durante la presentación (sub 9) TODO EL
                    //  CIELO se enciende — (1) EL VELO ENTERO: un
                    //  resplandor blanco-dorado que cubre la pantalla
                    //  COMPLETA de borde a borde (no solo el horizonte) y
                    //  (2) LAS ONCE CORTINAS DE AURORA: bandas verticales
                    //  que ONDULAN de extremo a extremo — el borde inferior
                    //  ondea con su propia ola y la luz TIEMBLA dentro,
                    //  alternando el BLANCO y el ORO de la casa (la lluvia
                    //  de polvos de la .51 sigue cayendo ENCIMA). Se funde
                    //  al aparecer el jefe (sub 10) en ~¼ s.
                    // =============================================================
                    float objetivoAurora = sub == 9 ? 1f : 0f;
                    float pasoAurora = objetivoAurora > _auroraVista ? (1f / 20f) : (1f / 14f);
                    _auroraVista = MathHelper.Clamp(
                        _auroraVista + MathF.Sign(objetivoAurora - _auroraVista) * pasoAurora,
                        0f, 1f);

                    if (_auroraVista > 0.02f)
                    {
                        float avA = _auroraVista;

                        // (1) EL VELO ENTERO — el cielo COMPLETO bañado en
                        //     blanco-dorado: DOS capas que cubren TODO.
                        float latidoA = 0.86f + 0.14f * MathF.Sin(t * 1.15f);
                        sb.Draw(glow, new Vector2(w * 0.5f, h * 0.30f), null,
                            new Color(255, 248, 224) * (_alpha * avA * 0.16f * latidoA),
                            0f, origen,
                            new Vector2(w * 2.9f / glow.Width, h * 2.6f / glow.Height),
                            SpriteEffects.None, 0f);
                        sb.Draw(glow, new Vector2(w * 0.5f, h * 0.30f), null,
                            new Color(255, 236, 176) * (_alpha * avA * 0.12f * latidoA),
                            0f, origen,
                            new Vector2(w * 2.2f / glow.Width, h * 2.0f / glow.Height),
                            SpriteEffects.None, 0f);

                        // (2) LAS ONCE CORTINAS — la aurora de borde a
                        //     borde: cada cortina son CUATRO tramos apilados
                        //     que se CURVAN (la ondulación arrastra el borde
                        //     inferior) y el brillo VIVE abajo (la aurora
                        //     arde donde corta el cielo).
                        int cortinas = 11;
                        for (int iC = 0; iC < cortinas; iC++)
                        {
                            float fase = iC * 1.93f;
                            float xBase = w * (iC + 0.5f) / cortinas;
                            float ondula = MathF.Sin(t * 0.55f + fase) * (w * 0.030f);
                            float hCol = h * (0.52f + 0.10f * MathF.Sin(t * 0.80f + fase * 1.37f));
                            float shimmer = 0.55f + 0.45f * MathF.Sin(t * 1.65f + fase * 2.61f);
                            Color cCortina = (iC & 1) == 0
                                ? new Color(255, 255, 250)      // la blanca
                                : new Color(255, 238, 186);     // la dorada
                            float anchoTop = 120f + 46f * MathF.Sin(fase * 3.1f);
                            float anchoBot = 58f + 26f * MathF.Sin(fase * 1.7f + 1.2f);

                            for (int seg = 0; seg < 4; seg++)
                            {
                                float u0 = seg * 0.25f;
                                float u1 = (seg + 1f) * 0.25f;
                                float x0 = xBase + ondula * u0 +
                                    MathF.Sin(t * 0.9f + fase + u0 * 2.4f) * 26f;
                                float x1 = xBase + ondula * u1 +
                                    MathF.Sin(t * 0.9f + fase + u1 * 2.4f) * 26f;
                                float y0 = -h * 0.06f + u0 * hCol;
                                float y1 = -h * 0.06f + u1 * hCol;

                                Vector2 p0 = new Vector2(x0, y0);
                                Vector2 p1 = new Vector2(x1, y1);
                                Vector2 centroSeg = (p0 + p1) * 0.5f;
                                Vector2 dirSeg = p1 - p0;
                                float largoSeg = dirSeg.Length();
                                if (largoSeg < 1f) continue;
                                // el eje Y del quad alineado con la dirección
                                // del tramo (la cortina CUELGA hacia abajo).
                                float angSeg = MathF.Atan2(dirSeg.Y, dirSeg.X) - MathHelper.PiOver2;
                                float anchoSeg = MathHelper.Lerp(anchoTop, anchoBot, (u0 + u1) * 0.5f);
                                float brilloSeg = (0.07f + 0.26f * u1) * shimmer;
                                sb.Draw(glow, centroSeg, null,
                                    cCortina * (_alpha * avA * brilloSeg), angSeg, origen,
                                    new Vector2(anchoSeg / glow.Width,
                                                largoSeg * 1.35f / glow.Height),
                                    SpriteEffects.None, 0f);
                            }
                        }
                    }

                    // === LA LLEGADA ===
                    if (_llegadaVista > 0.02f)
                    {
                        float av = _llegadaVista;

                        // EL DILUVIO: el resplandor que CRECE hasta inundar.
                        sb.Draw(glow, new Vector2(w * 0.5f, -h * 0.30f), null,
                            cLuz * (_alpha * av * 0.42f * pulso), 0f, origen,
                            new Vector2(w * 3.4f / glow.Width, h * 2.2f / glow.Height),
                            SpriteEffects.None, 0f);

                        // LAS SIETE COLUMNAS LEJANAS: el eco del Juicio —
                        // pilares de luz alzándose del borde del mundo.
                        for (int i = 0; i < 7; i++)
                        {
                            float u = (i - 3f) / 3.5f;                       // -1..1
                            float x = w * (0.5f + u * 0.46f);
                            float alto = h * (0.34f + 0.16f * MathF.Sin(t * 1.3f + i * 1.7f));
                            float lat = 0.6f + 0.4f * MathF.Sin(t * 2.4f + i * 2.3f);
                            sb.Draw(glow, new Vector2(x, h * 0.42f - alto * 0.5f), null,
                                cLuz * (_alpha * av * 0.16f * lat), 0f, origen,
                                new Vector2(90f / glow.Width, alto / glow.Height),
                                SpriteEffects.None, 0f);
                        }

                        // === LA VENTANA Y EL DESTELLO — DONDE ESTÁ EL
                        //     SOL: durante la carrera la puerta de la luz
                        //     SIGUE al sol; en el climax EL DESTELLO nace
                        //     de él: UN BRILLO RADIAL centrado en el sol
                        //     que crece hasta inundar la pantalla y muere
                        //     TRANSPARENTE justo en los bordes. La
                        //     posición es la EXACTA de vanilla (el
                        //     decompile de DrawSunAndMoon — la casa la
                        //     replica) y vive CADA FRAME: el brillo
                        //     PERSIGUE a su dueño. De NOCHE no hay sol en
                        //     el cielo — la puerta espera al alba de LA
                        //     CARRERA. ===
                        if (Main.dayTime)
                        {
                            Vector2 posSol = AethonRecuerdo.PosicionSolEnCielo();

                            if (sub == 10)
                            {
                                // ============ EL DESTELLO (v6.50.41 → .52) ============
                                // «un brillo que viene del mismo sol, centrado
                                // en el sol y difuminándose hacia los bordes
                                // hasta ser transparente». LA CURVA COMPRIMIDA
                                // (el aparecer dura 80 t): crece (0-20 t),
                                // ARDE en el pico (20-40 t — ahí se materializa
                                // Aethon, BAJO el sol) y se disuelve (40-80 t)
                                // hasta volverse la ventana.
                                float tick = ContarTickClimax();
                                float f;
                                if (tick < 20f) f = tick / 20f;
                                else if (tick < 40f) f = 1f;
                                else f = Math.Max(0f, 1f - (tick - 40f) / 40f);
                                float suave = f * f * (3f - 2f * f);   // smoothstep
                                float latidoF = 0.90f + 0.10f *
                                    MathF.Sin(t * (3.2f + 8f * suave));

                                // EL ALCANCE: del sol a la ESQUINA más
                                // lejana de la pantalla — ahí muere el
                                // degradé: en los bordes ya es transparente.
                                float dEsq = MathF.Max(
                                    Vector2.Distance(posSol, new Vector2(w, h)),
                                    Vector2.Distance(posSol, Vector2.Zero));
                                float alcance = MathF.Max(dEsq,
                                    MathF.Max(Vector2.Distance(posSol, new Vector2(w, 0f)),
                                        Vector2.Distance(posSol, new Vector2(0f, h))));

                                // 1) EL BRAZO DEL DESTELLO — el degradé que
                                //    llena la pantalla desde el sol.
                                float radio = MathHelper.Lerp(120f, alcance * 1.06f, suave);
                                sb.Draw(glow, posSol, null,
                                    new Color(255, 250, 226) *
                                    (_alpha * av * (0.30f + 0.62f * suave) * latidoF),
                                    0f, origen,
                                    new Vector2(radio * 2f / glow.Width,
                                                radio * 2f / glow.Height),
                                    SpriteEffects.None, 0f);

                                // 2) EL HALO CÁLIDO — la temperatura del sol.
                                float radioH = MathHelper.Lerp(170f, alcance * 0.52f, suave);
                                sb.Draw(glow, posSol, null,
                                    cLuz * (_alpha * av * (0.22f + 0.50f * suave) * latidoF),
                                    0f, origen,
                                    new Vector2(radioH * 2f / glow.Width,
                                                radioH * 2f / glow.Height),
                                    SpriteEffects.None, 0f);

                                // 3) EL NÚCLEO — el corazón del sol, cegador
                                //    en el pico (el sol NO se apaga: brilla
                                //    con intensidad, VIVO, bajo el destello).
                                float tamN = MathHelper.Lerp(58f, 250f, suave) * latidoF;
                                sb.Draw(orbe, posSol, null,
                                    new Color(255, 252, 238) *
                                    (_alpha * av * (0.60f + 0.40f * suave)),
                                    0f, new Vector2(orbe.Width, orbe.Height) * 0.5f,
                                    tamN / orbe.Width, SpriteEffects.None, 0f);

                                // 4) LOS RAYOS DEL DESTELLO — los brazos del
                                //    sol alargándose por el cielo en el pico.
                                if (suave > 0.04f)
                                {
                                    Vector2 origenR = new Vector2(glow.Width, glow.Height) * 0.5f;
                                    for (int i = 0; i < 8; i++)
                                    {
                                        float ang = i * MathHelper.PiOver4 + t * 0.3f;
                                        float largo = (tamN * 0.9f + alcance * 0.34f) * suave;
                                        sb.Draw(glow, posSol + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) *
                                            (tamN * 0.7f + largo * 0.5f), null,
                                            new Color(255, 244, 200) * (_alpha * av * 0.30f * suave),
                                            ang, origenR,
                                            new Vector2(largo / glow.Width,
                                                        (6f + 10f * suave) / glow.Height),
                                            SpriteEffects.None, 0f);
                                    }
                                }
                            }
                            else
                            {
                                // ============ LA VENTANA (la carrera) ============
                                // la puerta de la luz siguiendo al sol en su
                                // carrera a través del cielo.
                                float tam = (34f + 66f * av) *
                                    (0.92f + 0.08f * MathF.Sin(t * 3.2f));

                                // EL NÚCLEO de la ventana
                                sb.Draw(orbe, posSol, null,
                                    new Color(255, 250, 224) * (_alpha * av * 0.55f),
                                    0f, new Vector2(orbe.Width, orbe.Height) * 0.5f,
                                    tam / orbe.Width, SpriteEffects.None, 0f);
                                // el halo de la ventana
                                sb.Draw(glow, posSol, null,
                                    cLuz * (_alpha * av * 0.20f), 0f, origen,
                                    new Vector2(tam * 2.6f / glow.Width,
                                                tam * 2.6f / glow.Height),
                                    SpriteEffects.None, 0f);
                            }
                        }
                    }

                    // === LOS DESTELLOS DEL CIELO (las chispas de la
                    //     llegada: nacen, arden y mueren — el cielo anuncia
                    //     que la luz está LLEGANDO) ===
                    for (int i = 0; i < _destellos.Length; i++)
                    {
                        Destello d = _destellos[i];
                        if (d.Edad >= d.Vida) continue;
                        float progreso = d.Edad / (float)d.Vida;
                        float brillo = MathF.Sin(progreso * MathHelper.Pi);   // nace y muere
                        if (brillo <= 0f) continue;
                        // EL CRUZADO: la chispa con estrella (la firma de
                        // la casa para los destellos con FORMA)
                        Texture2D cruz = VFXCore.DestelloFinal;
                        if (cruz != null)
                        {
                            sb.Draw(cruz, d.Pos, null,
                                new Color(255, 248, 220) * (_alpha * 0.30f * brillo),
                                d.Edad * 0.06f,
                                new Vector2(cruz.Width, cruz.Height) * 0.5f,
                                d.Tam * (0.8f + 0.4f * brillo) / cruz.Width,
                                SpriteEffects.None, 0f);
                        }
                        else
                        {
                            sb.Draw(glow, d.Pos, null,
                                new Color(255, 248, 220) * (_alpha * 0.30f * brillo),
                                0f, origen,
                                new Vector2(d.Tam / glow.Width, d.Tam / glow.Height),
                                SpriteEffects.None, 0f);
                        }
                    }
                }
                finally { VFXCore.CerrarLoteSiAbierto(); } // el propio, sin first-chance
            }
            finally
            {
                // === 2. DEVOLVER EL LOTE DEL FONDO ABIERTO (el patrón del
                //     cielo de jefe — el End de vanilla lo cerrará con naturalidad) ===
                if (!VFXCore.LoteAbierto)
                {
                    try
                    {
                        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                            SamplerState.LinearClamp, DepthStencilState.None,
                            Main.Rasterizer, null, m);
                    }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }
                }
            }
        }

        /// <summary>El tick del climax leído del jefe (para el crescendo de la ventana).</summary>
        private static float ContarTickClimax()
        {
            try
            {
                int tipo = ModContent.NPCType<AethonRecuerdo>();
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n != null && n.active && n.type == tipo && n.ai[0] == 0f)
                        return n.ai[2];
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }
            return 0f;
        }

        // accesores internos para el sistema registrador (mismo archivo)
        internal bool ActivoInterno => _activo;
        internal float AlfaInterno => _alpha;

        // LA LLEGADA: la intensidad del encendido (vive mientras la luz
        // llega; se disuelve cuando la oscuridad toma el control).
        private float _llegadaVista = 0f;

        // v6.50.59 — LA AURORA DE LA PRESENTACIÓN: el fundido propio de
        // las cortinas (vive SOLO en sub 9 — la presentación pura).
        private float _auroraVista = 0f;
    }

    // ======================================================================
    //  EL REGISTRO (la casa: SkyManager + armadura de descarga)
    // ======================================================================
    public class ColaSierpeSistema : ModSystem
    {
        private static ColaSierpeSky _cielo;

        public override void Load()
        {
            ColaSierpeSky.Descargado = false;
            if (Main.dedServ) return;
            try
            {
                _cielo = new ColaSierpeSky();
                SkyManager.Instance["AethonModPrueba:ColaSierpe"] = _cielo;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }
        }

        public override void Unload()
        {
            // tML no expone Remove de SkyManager (verificado R59-a):
            // el cielo queda registrado pero MUERTO — IsActive() falso
            // para siempre, cero referencias a ModContent en Draw.
            ColaSierpeSky.Descargado = true;
            try { _cielo?.Reset(); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }
            _cielo = null;
        }

        public override void OnWorldUnload()
        {
            // v6.50.42 — el servidor NUNCA registró el cielo (Load hace
            // return con dedServ): desactivarlo ahí era un error de
            // «effect not found» en cada descarga de mundo (ruido en el
            // log del servidor, nada más).
            if (Main.dedServ) return;
            try { SkyManager.Instance.Deactivate("AethonModPrueba:ColaSierpe"); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }
            try { _cielo?.Reset(); }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }
        }

        /// <summary>
        /// EL ACTIVADOR: el cielo se enciende cuando LA LUZ se presenta,
        /// y se funde cuando ella muere (el fade la apaga).
        /// </summary>
        public override void PostUpdateWorld()
        {
            // v6.50.42 — el cielo es un VISUAL DE CLIENTE: el servidor no
            // lo registró (Load hace return con dedServ) y Activarlo ahí
            // solo escupía «Unable to find effect» al log.
            if (Main.dedServ || ColaSierpeSky.Descargado || Main.gameMenu) return;
            bool jefeVivo = false;
            try
            {
                int tipo = ModContent.NPCType<AethonRecuerdo>();
                for (int i = 0; i < Main.maxNPCs && !jefeVivo; i++)
                    if (Main.npc[i].active && Main.npc[i].type == tipo)
                        jefeVivo = true;
            }
            catch { return; }

            try
            {
                if (jefeVivo && (_cielo == null || !_cielo.ActivoInterno))
                    SkyManager.Instance.Activate("AethonModPrueba:ColaSierpe");
                else if (!jefeVivo && _cielo != null && _cielo.ActivoInterno &&
                         _cielo.AlfaInterno <= 0.02f)
                    SkyManager.Instance.Deactivate("AethonModPrueba:ColaSierpe");
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ColaSierpeSky", exRegistro); }
        }
    }
}
