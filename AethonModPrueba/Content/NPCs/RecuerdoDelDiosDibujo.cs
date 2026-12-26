using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  v6.249 — EL SOL DE CÓDIGO DEL RECUERDO DEL DIOS (la otra mitad del
    //  archivo RecuerdoDelDios.cs).
    //
    //  LA CARTA: «deben usarse las versiones creadas de luz sin texturas,
    //  solo código». El sol que el dios saca en la cinemática es EL MISMO sol
    //  de código de Aethon Recuerdo (los tramos 1 a 6 de su PreDraw: velo,
    //  halo, rayos, las dos coronas de perlas, chispas y núcleo), copiado
    //  aquí palabra por palabra y parametrizado por la paleta y el tamaño
    //  del cuerpo. Nada de él sale de un PNG de cuerpo: las únicas imágenes
    //  que toca son las dos herramientas radiales de la casa (el resplandor
    //  suave y el aro), que no se ven como rectángulos.
    //
    //  LAS DOS VERSIONES (v6.250: cada recuerdo es UNA versión fija, la que
    //  trae en su ai[2] — ya no cambia con las figuras):
    //
    //    · EL DE LUZ   → el dios de LUZ          (AethonRecuerdo: oro,
    //                     violeta y núcleo blanco; cuerpo 2,50). Persigue.
    //    · EL OSCURO   → el gemelo de OSCURIDAD  (AethonRecuerdoOscuro: sus
    //                     tres paletas oscuras; cuerpo 2,50). Rodea al dios.
    //
    //  El tamaño del sol es el de cada versión multiplicado por
    //  EscalaDelSol. El sol del JEFE (AethonRecuerdoDibujo.cs) no se toca.
    //
    //  NACER Y ENTRAR SE CUENTAN AQUÍ, con el reloj del dios (que viaja por
    //  red): la IA del recuerdo no corre en los clientes, y el sol debe
    //  crecer al salir del dios y apagarse al volver en TODAS las máquinas.
    // ======================================================================
    public partial class RecuerdoDelDios
    {
        /// <summary>El tamaño del sol frente al cuerpo de cada versión (el
        /// sol de la cinemática mide el 36 % del de los jefes).</summary>
        internal const float EscalaDelSol = 0.36f;

        /// <summary>Las tres versiones de luz que conoce el sol.</summary>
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

        /// <summary>El cuerpo del coloso (AethonRecuerdoCompleto.EscalaCuerpo).
        /// (La versión completa ya no sale en la cinemática: quedó para el
        /// que la quiera volver a usar.)</summary>
        internal const float CuerpoDelColoso = 3.40f;

        /// <summary>La fase de luz de cada versión (los rayos y las perlas
        /// del jefe crecen con su fase).</summary>
        internal const int FaseDeLosGemelos = 1;
        internal const int FaseDelColoso = 5;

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

        /// <summary>El cuerpo del sol de una versión (ya con
        /// <see cref="EscalaDelSol"/>).</summary>
        internal static float CuerpoDe(int version)
        {
            ParametrosDe(version, out _, out _, out _, out float cuerpo, out _, out _);
            return cuerpo * EscalaDelSol;
        }

        /// <summary>Si una versión lleva el disco del eclipse.</summary>
        internal static bool LlevaEclipse(int version)
        {
            ParametrosDe(version, out _, out _, out _, out _, out _, out bool eclipse);
            return eclipse;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // EL SERVIDOR Y EL CATÁLOGO no dibujan (la pose del catálogo
            // vive en su propia imagen: SetStaticDefaults).
            if (Main.dedServ || NPC.IsABestiaryIconDummy) return false;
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

                // LA VERSIÓN (la suya propia: luz u oscuridad)
                ParametrosDe(Version, out Color oro, out Color violeta, out Color nucleo,
                    out float cuerpo, out int fase, out bool eclipse);

                // NACE Y SE METE EN EL DIOS — con el RELOJ DEL DIOS, para que
                // sea lo mismo en todas las máquinas: crece y se enciende al
                // salir del cuerpo del dios; al volver se recoge, se apaga y
                // se apaga dentro. El apagón al entrar es lo que lee el
                // jugador como «el dios se lo tragó».
                byte faseDelDios = sellado.DefinitivoFase;
                int relojDelDios = sellado.DefinitivoReloj;
                // el reloj −1 es el arranque de una fase: se dibuja con su primer tick (no a tamaño pleno un instante)
                int escena = EscenaEn(faseDelDios, Math.Max(0, relojDelDios));
                float nacio = escena >= 0 ? NacimientoEn(escena) : 1f;
                float entra = EntradaEn(faseDelDios, relojDelDios);
                if (nacio <= 0.02f && entra <= 0f) return false;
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

                    // EL GOLPE DE LA ANDANADA: el núcleo respira cuando salen los pernos.
                    if (NPC.ai[1] < 12f && entra <= 0f)
                        LibreriaDeLumen.Bloom(spriteBatch, posC, 210f * cuerpo, nucleo,
                            0.35f * (1f - NPC.ai[1] / 12f) * brillo, 3);
                }
                finally { spriteBatch.End(); }
            }
            catch (Exception ex)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RecuerdoDelDios", ex);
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
