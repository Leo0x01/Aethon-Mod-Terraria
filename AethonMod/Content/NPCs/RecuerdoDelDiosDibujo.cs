using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  v6.249 — EL SOL DE CÓDIGO DEL RECUERDO DEL DIOS (la otra mitad del
    //  archivo RecuerdoDelDios.cs).
    //
    //  LA CARTA: «deben usarse las versiones creadas de luz sin texturas,
    //  solo código». El sol que el dios saca en la cinemática de las
    //  geometrías es EL MISMO sol de código de Aethon Recuerdo (los tramos
    //  1 a 6 de su PreDraw: velo, halo, rayos, las dos coronas de perlas,
    //  chispas y núcleo), copiado aquí palabra por palabra y parametrizado
    //  por la paleta, el tamaño del cuerpo y la fase de luz. Nada de él
    //  sale de un PNG de cuerpo: las únicas imágenes que toca son las dos
    //  herramientas radiales de la casa (el resplandor suave y el aro), que
    //  no se ven como rectángulos.
    //
    //  LAS TRES VERSIONES, UNA POR FIGURA (con un fundido de 30 ticks al
    //  cambiar: no hay un salto de color):
    //
    //    · EL CUBO        → el dios de LUZ          (AethonRecuerdo: oro,
    //                        violeta y núcleo blanco; cuerpo 2,50)
    //    · EL DODECAEDRO  → el gemelo de OSCURIDAD  (AethonRecuerdoOscuro:
    //                        sus tres paletas oscuras; cuerpo 2,50)
    //    · EL ICOSAEDRO   → el RECUERDO COMPLETO    (AethonRecuerdoCompleto:
    //                        el coloso 3,40, la fase 5 y el disco del eclipse)
    //
    //  El tamaño del sol es el de cada versión multiplicado por
    //  EscalaDelSol (el sol cabe en la pantalla de la cinemática, sobre la
    //  figura). El sol del JEFE (AethonRecuerdoDibujo.cs) no se toca.
    // ======================================================================
    public partial class RecuerdoDelDios
    {
        /// <summary>El tamaño del sol frente al cuerpo de cada versión (el
        /// sol de la cinemática mide el 36 % del de los jefes).</summary>
        internal const float EscalaDelSol = 0.36f;

        /// <summary>Las tres versiones de luz (el orden de los fundidos).</summary>
        internal const int VersionLuz = 0;
        internal const int VersionOscuridad = 1;
        internal const int VersionCompleta = 2;

        // LAS PALETAS, TAL Y COMO LAS CREÓ LA CASA (AethonRecuerdo.cs para
        // la luz, AethonRecuerdoOscuro.cs para la oscuridad). El arnés
        // compara estas constantes con las de los jefes de verdad.
        internal static readonly Color OroDeLaLuz = new(255, 240, 190);
        internal static readonly Color VioletaDeLaLuz = new(196, 150, 255);
        internal static readonly Color NucleoDeLaLuz = new(255, 252, 240);
        internal static readonly Color OroDeLaOscuridad = new(90, 20, 140);
        internal static readonly Color VioletaDeLaOscuridad = new(24, 10, 38);
        internal static readonly Color NucleoDeLaOscuridad = new(150, 90, 220);

        /// <summary>El cuerpo de los dos gemelos (AethonRecuerdo.EscalaCuerpo).</summary>
        internal const float CuerpoDeLosGemelos = 2.50f;

        /// <summary>El cuerpo del coloso (AethonRecuerdoCompleto.EscalaCuerpo).</summary>
        internal const float CuerpoDelColoso = 3.40f;

        /// <summary>La fase de luz de cada versión (los rayos y las perlas
        /// del jefe crecen con su fase: la luz y la oscuridad nacen en la 1,
        /// el coloso en la 5 — sus 18 rayos y su mezcla al violeta).</summary>
        internal const int FaseDeLosGemelos = 1;
        internal const int FaseDelColoso = 5;

        /// <summary>Las dos versiones entre las que está el sol en una fase
        /// y un reloj del dios dados, y lo fundido que está (0: todavía es
        /// <paramref name="desde"/>; 1: ya es <paramref name="hasta"/>).</summary>
        internal static void MezclaEn(byte fase, int reloj, out int desde, out int hasta, out float fundido)
        {
            switch (fase)
            {
                case AethonSellado.D_DODECAEDRO:
                    desde = VersionLuz;
                    hasta = VersionOscuridad;
                    fundido = Suave(MathHelper.Clamp(reloj / (float)FundeEn, 0f, 1f));
                    break;
                case AethonSellado.D_ICOSAEDRO:
                    desde = VersionOscuridad;
                    hasta = VersionCompleta;
                    fundido = Suave(MathHelper.Clamp(reloj / (float)FundeEn, 0f, 1f));
                    break;
                case AethonSellado.D_EXPLOSION:
                    desde = VersionCompleta;
                    hasta = VersionCompleta;
                    fundido = 1f;
                    break;
                default:
                    desde = VersionLuz;
                    hasta = VersionLuz;
                    fundido = 1f;
                    break;
            }
        }

        /// <summary>Los parámetros de una versión: sus tres paletas, el
        /// tamaño de su cuerpo, su fase de luz y si lleva el eclipse.</summary>
        internal static void ParametrosDe(int version, out Color oro, out Color violeta, out Color nucleo,
            out float cuerpo, out int fase, out bool eclipse)
        {
            switch (version)
            {
                case VersionOscuridad:
                    oro = OroDeLaOscuridad;
                    violeta = VioletaDeLaOscuridad;
                    nucleo = NucleoDeLaOscuridad;
                    cuerpo = CuerpoDeLosGemelos;
                    fase = FaseDeLosGemelos;
                    eclipse = false;
                    break;
                case VersionCompleta:
                    oro = OroDeLaLuz;
                    violeta = VioletaDeLaLuz;
                    nucleo = NucleoDeLaLuz;
                    cuerpo = CuerpoDelColoso;
                    fase = FaseDelColoso;
                    eclipse = true;
                    break;
                default:
                    oro = OroDeLaLuz;
                    violeta = VioletaDeLaLuz;
                    nucleo = NucleoDeLaLuz;
                    cuerpo = CuerpoDeLosGemelos;
                    fase = FaseDeLosGemelos;
                    eclipse = false;
                    break;
            }
        }

        /// <summary>El cuerpo del sol (ya con <see cref="EscalaDelSol"/>) en
        /// una fase y un reloj del dios dados.</summary>
        internal static float CuerpoEn(byte fase, int reloj)
        {
            MezclaEn(fase, reloj, out int desde, out int hasta, out float fundido);
            ParametrosDe(desde, out _, out _, out _, out float cuerpoA, out _, out _);
            ParametrosDe(hasta, out _, out _, out _, out float cuerpoB, out _, out _);
            return MathHelper.Lerp(cuerpoA, cuerpoB, fundido) * EscalaDelSol;
        }

        /// <summary>Si el sol lleva el disco del eclipse (la versión completa
        /// del todo).</summary>
        internal static bool EsEclipseEn(byte fase, int reloj)
        {
            MezclaEn(fase, reloj, out int _, out int hasta, out float fundido);
            ParametrosDe(hasta, out _, out _, out _, out _, out _, out bool eclipse);
            return eclipse && fundido >= 1f;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // EL SERVIDOR Y EL CATÁLOGO no dibujan (la pose del catálogo
            // vive en su propia imagen: SetStaticDefaults).
            if (Main.dedServ || NPC.IsABestiaryIconDummy) return false;
            // AÚN DENTRO DEL DIOS: en red el reloj del dios llega unos ticks
            // tarde y el recuerdo todavía está por nacer.
            if (_nacio <= 0.02f) return false;
            NPC dios = Dios;
            AethonSellado sellado = dios != null && DiosVivo ? dios.ModNPC as AethonSellado : null;
            if (sellado == null) return false;

            // EL CONTRATO DE LOTES DE LA CASA (el del sol del jefe): se
            // cierra el lote de vanilla, se abre uno aditivo, y a la salida
            // el lote de vanilla queda ABIERTO otra vez.
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                Vector2 posC = NPC.Center - Main.screenPosition;

                // LA VERSIÓN (con su fundido entre figuras)
                MezclaEn(sellado.DefinitivoFase, sellado.DefinitivoReloj, out int desde, out int hasta, out float fundido);
                ParametrosDe(desde, out Color oroA, out Color violetaA, out Color nucleoA, out float cuerpoA, out int faseA, out bool _);
                ParametrosDe(hasta, out Color oroB, out Color violetaB, out Color nucleoB, out float cuerpoB, out int faseB, out bool eclipse);
                Color oro = Color.Lerp(oroA, oroB, fundido);
                Color violeta = Color.Lerp(violetaA, violetaB, fundido);
                Color nucleo = Color.Lerp(nucleoA, nucleoB, fundido);
                float cuerpo = MathHelper.Lerp(cuerpoA, cuerpoB, fundido) * EscalaDelSol;
                int fase = (int)MathF.Round(MathHelper.Lerp(faseA, faseB, fundido));
                if (fundido < 1f) eclipse = false;

                // NACE Y SE METE EN EL DIOS: crece y se enciende al salir del
                // cuerpo del dios; al volver se recoge, se apaga y se apaga
                // dentro. El apagón al entrar es lo que lee el jugador como
                // «el dios se lo tragó».
                float nacio = MathHelper.Clamp(_nacio, 0f, 1f);
                float entra = MathHelper.Clamp(_entra, 0f, 1f);
                float brillo = nacio * (1f - 0.85f * entra);
                float colapso = (0.35f + 0.65f * nacio) * (1f - 0.6f * entra);

                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                    PintarElSol(spriteBatch, posC, oro, violeta, nucleo, cuerpo, fase, brillo, colapso, t);

                    if (eclipse) PintarElEclipse(spriteBatch, posC, cuerpo, brillo, t);

                    // EL DESTELLO DE SALIR Y DE ENTRAR: el chispazo de cuatro
                    // puntas de la casa, a mitad de camino (nunca un rectángulo).
                    float alSalir = nacio * (1f - nacio) * 4f;
                    float alEntrar = entra * (1f - entra) * 4f;
                    float chispazo = MathF.Max(alSalir, alEntrar);
                    if (chispazo > 0.02f)
                        LibreriaDeLumen.Flare(spriteBatch, posC, (150f + 190f * chispazo) * cuerpo,
                            nucleo, 0.55f * chispazo, t * 0.4f);

                    // EL GOLPE DE LA ANDANADA: el núcleo respira cuando llueven los pernos.
                    if (NPC.ai[1] < 12f && entra <= 0f)
                        LibreriaDeLumen.Bloom(spriteBatch, posC, 210f * cuerpo, nucleo,
                            0.35f * (1f - NPC.ai[1] / 12f) * brillo, 3);
                }
                finally { spriteBatch.End(); }
            }
            catch (Exception ex)
            {
                global::AethonMod.Content.Systems.RegistroSistema.Fallo("RecuerdoDelDios", ex);
            }
            finally
            {
                VFXCore.CerrarLoteSiAbierto();
                VFXCore.ReabrirLoteVanilla();
            }
            return false; // el sol de código se dibuja a sí mismo
        }

        /// <summary>EL SOL: los tramos 1 a 6 del PreDraw de AethonRecuerdo
        /// (velo, halo, rayos, perlas, chispas y núcleo), con la paleta, el
        /// cuerpo y la fase de la versión que toque.</summary>
        private static void PintarElSol(SpriteBatch spriteBatch, Vector2 posC, Color oro, Color violeta, Color nucleo,
            float cuerpo, int fase, float brillo, float colapso, float t)
        {
            float faseInt = 0.55f + 0.45f * (fase - 1) / 4f;   // la furia brilla más
            float latido = 0.84f + 0.16f * MathF.Sin(t * 1.6f);

            // === 1. EL VELO (el aura violeta de la profundidad) ===
            LibreriaDeLumen.Bloom(spriteBatch, posC, 540f * cuerpo, violeta, 0.10f * brillo, 2);

            // === 2. EL HALO DORADO (la corona del sol) ===
            LibreriaDeLumen.BloomPulse(spriteBatch, posC, 295f * cuerpo * latido, oro, 0.50f * brillo, t, 1.6f);

            // === 3. LOS RAYOS RADIALES (la rueda de luz girando) ===
            int nRayos = 8 + fase * 2;                       // 10 en la fase 1 → 18 en la 5
            float giro = t * 0.10f;
            Vector2 origen = new Vector2(VFXCore.SoftGlow.Width, VFXCore.SoftGlow.Height) * 0.5f;
            for (int i = 0; i < nRayos; i++)
            {
                float ang = giro + i * MathHelper.TwoPi / nRayos;
                float largo = (255f + 165f * faseInt) * cuerpo *
                    (0.78f + 0.22f * MathF.Sin(t * 2.1f + i * 1.9f)) * colapso;
                float ancho = (34f - 12f * faseInt) * cuerpo;
                Color cR = fase >= 4 ? Color.Lerp(oro, violeta, 0.45f) : oro;
                spriteBatch.Draw(VFXCore.SoftGlow, posC, null, cR * (0.30f * brillo), ang, origen,
                    new Vector2(largo / VFXCore.SoftGlow.Width * 2f, ancho / VFXCore.SoftGlow.Height * 2f),
                    SpriteEffects.None, 0f);
            }

            // === 4. LAS DOS CORONAS DE PERLAS (los anillos de Saturno) ===
            for (int anillo = 0; anillo < 2; anillo++)
            {
                float rx = (anillo == 0 ? 218f : 300f) * cuerpo * colapso;
                float ry = (anillo == 0 ? 134f : 90f) * cuerpo * colapso;
                float w = anillo == 0 ? 0.55f : -0.38f;          // sentidos opuestos
                Color cP = anillo == 0 ? oro : violeta;
                const int nPerlas = 13;
                for (int i = 0; i < nPerlas; i++)
                {
                    float ang = t * w + i * MathHelper.TwoPi / nPerlas;
                    Vector2 perla = posC + new Vector2(MathF.Cos(ang) * rx, MathF.Sin(ang) * ry);
                    float tw = 0.5f + 0.5f * MathF.Sin(t * 3f + i * 2.1f + anillo);
                    LibreriaDeLumen.Bloom(spriteBatch, perla, 12f * cuerpo * colapso, cP,
                        0.42f * (0.5f + 0.5f * tw) * brillo, 2);
                }
            }

            // === 5. LAS CHISPAS ORBITANTES (el enjambre cercano) ===
            int nChispas = 5 + fase;
            Color cMota = fase >= 4 ? violeta : oro;
            for (int m = 0; m < nChispas; m++)
            {
                float ang = t * (1.1f + m * 0.17f) + m * 2.1f;
                float r = 176f * cuerpo * colapso + 16f * MathF.Sin(t * 2.4f + m);
                Vector2 mota = posC + new Vector2(MathF.Cos(ang) * r, MathF.Sin(ang) * r * 0.72f);
                LibreriaDeLumen.Bloom(spriteBatch, mota, 20f * cuerpo * colapso, cMota, 0.40f * brillo, 2);
            }

            // === 6. EL NÚCLEO (el corazón blanco de Aethon) ===
            float tamNucleo = 130f * cuerpo * latido * colapso;
            LibreriaDeLumen.Bloom(spriteBatch, posC, tamNucleo, nucleo, 1.0f * brillo, 3);
            LibreriaDeLumen.Bloom(spriteBatch, posC, tamNucleo * 0.42f, oro, 0.65f * brillo, 2);
        }

        /// <summary>EL DISCO DEL ECLIPSE (el tramo 1 del PreDraw de
        /// AethonRecuerdoCompleto): la mitad oscura del recuerdo, que se
        /// desliza despacio alrededor del núcleo.</summary>
        private static void PintarElEclipse(SpriteBatch spriteBatch, Vector2 posC, float cuerpo, float brillo, float t)
        {
            Vector2 offD = new Vector2(MathF.Cos(t * 0.35f), MathF.Sin(t * 0.35f)) * (46f * cuerpo);
            LibreriaDeLumen.Bloom(spriteBatch, posC + offD, 150f * cuerpo, new Color(45, 12, 70), 0.85f * brillo, 3);
            LibreriaDeLumen.Bloom(spriteBatch, posC + offD, 92f * cuerpo, new Color(90, 20, 140), 0.90f * brillo, 2);
            // EL RIM DEL ECLIPSE (el borde morado que lo recorta).
            Vector2 ringTam = new Vector2(VFXCore.Ring.Width, VFXCore.Ring.Height);
            spriteBatch.Draw(VFXCore.Ring, posC + offD, null, new Color(140, 60, 210) * (0.35f * brillo), 0f,
                ringTam * 0.5f, VFXCore.RingQuadSize(96f * cuerpo) / ringTam, SpriteEffects.None, 0f);
        }
    }
}
