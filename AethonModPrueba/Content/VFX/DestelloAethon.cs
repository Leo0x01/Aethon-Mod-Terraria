// ============================================================================
//  DestelloAethon — v6.215 — EL DESTELLO DE LUZ DE AETHON, COMPARTIDO.
//
//  El cuerpo de luz que la casa dibuja POR CÓDIGO (no hay PNG): el velo
//  violeta, el halo dorado, la rueda de diez rayos, las dos coronas de
//  perlas, las chispas orbitantes y el núcleo blanco con su corazón
//  dorado — LAS SEIS SECCIONES DEL JEFE, a la escala 0.22.
//
//  LO USAN DOS MIEMBROS DE LA CASA, CON EL MISMO DIBUJO:
//   · la mascota «Pequeño Fragmento de Aethon» (MascotaAethonMenor) — desde
//     la v6.50.53; hasta la v6.214 las seis secciones vivían dentro de su
//     PreDraw;
//   · la montura «Andar Estelar» (v6.215): la carta pide «un destello de
//     luz igual a la mascota Pequeño Fragmento de Aethon».
//
//  NO ABRE NI CIERRA LOTES: solo llena el búfer de la casa
//  (VFXCore.Quad). Quien llama es dueño del contrato del lote.
// ============================================================================

using Microsoft.Xna.Framework;
using System;

namespace AethonModPrueba.Content.VFX
{
    public static class DestelloAethon
    {
        /// <summary>La escala del retrato: el jefe mide ~540 px de velo; el destello, su 0,22.</summary>
        public const float ESCALA = 0.22f;

        /// <summary>
        /// Dibuja el destello en el búfer de VFXCore. Mismos números, mismo
        /// orden y mismo compás que la mascota (el latido 1,6 Hz, el giro
        /// 0,10 de la rueda, los sentidos opuestos de las coronas).
        /// </summary>
        /// <param name="c">Centro del destello (mundo).</param>
        /// <param name="t">El reloj (Main.GlobalTimeWrappedHourly).</param>
        /// <param name="inclinacion">Cuánto se inclina el sol hacia donde vuela (rad).</param>
        /// <param name="estiro">Cuánto respira de grande la velocidad (1 = quieto).</param>
        /// <param name="animo">El fervor: acelera la rueda y las perlas (1 = sereno).</param>
        /// <param name="giroRueda">La carga: acelera solo la rueda (1 = sereno).</param>
        /// <param name="comprimePerlas">Acerca las coronas al centro (1 = sereno).</param>
        /// <param name="brillo">Multiplicador de la intensidad de toda la luz (1 = sereno).</param>
        /// <param name="rastro">Las posiciones recientes (el rastro de corazones; null = sin rastro).</param>
        /// <param name="velocidad">La rapidez actual: el rastro solo existe corriendo de verdad.</param>
        public static void Dibujar(Vector2 c, float t, float inclinacion, float estiro, float animo,
            float giroRueda, float comprimePerlas, float brillo,
            Vector2[] rastro = null, float velocidad = 0f)
        {
            float S = ESCALA;

            // EL RASTRO (debajo del cuerpo: los corazones de hace un
            // instante, apagándose — el recuerdo del vuelo).
            if (rastro != null && velocidad > 7f)
            {
                for (int r = 0; r < rastro.Length; r += 2)
                {
                    Vector2 pos = rastro[r];
                    if (pos == Vector2.Zero) continue;
                    float apaga = 1f - r / (float)rastro.Length;   // viejo = tenue
                    float tam = (46f * S) * apaga * estiro;
                    VFXCore.Quad(pos, new Color(255, 236, 170, 255) * (0.16f * apaga),
                        new Vector2(tam * 1.5f, tam * 1.5f), 0f, VFXCore.SoftGlow);
                    VFXCore.Quad(pos, new Color(255, 252, 240, 255) * (0.20f * apaga),
                        new Vector2(tam * 0.6f, tam * 0.6f), 0f, VFXCore.SoftGlow);
                }
            }

            // EL MISMO LATIDO y EL MISMO BRILLO del jefe (su PreDraw).
            float latido = 0.84f + 0.16f * (float)Math.Sin(t * 1.6f);

            // === 1. EL VELO VIOLETA (la profundidad del sol — la
            //     sección 1 del jefe: Bloom 540, VioletaLuz, 0.10) ===
            VFXCore.Quad(c, new Color(196, 150, 255, 255) * (0.055f * brillo),
                new Vector2(540f * 1.5f * S, 540f * 1.5f * S), 0f, VFXCore.SoftGlow);
            VFXCore.Quad(c, new Color(196, 150, 255, 255) * (0.10f * brillo),
                new Vector2(540f * 0.8f * S, 540f * 0.8f * S), 0f, VFXCore.SoftGlow);

            // === 2. EL HALO DORADO (la corona del sol — la sección 2
            //     del jefe: BloomPulse 295·latido, OroLuz, 0.50) ===
            float pulsoH = 0.82f + 0.18f * (float)Math.Sin(t * 1.6f);
            float halo = 295f * latido * S;
            VFXCore.Quad(c, new Color(255, 240, 190, 255) * (0.32f * brillo * pulsoH),
                new Vector2(halo * 2.85f, halo * 2.85f), 0f, VFXCore.SoftGlow);
            VFXCore.Quad(c, new Color(255, 248, 225, 255) * (0.42f * brillo * pulsoH),
                new Vector2(halo * 1.5f, halo * 1.5f), 0f, VFXCore.SoftGlow);
            VFXCore.Quad(c, new Color(255, 252, 240, 255) * (0.50f * brillo * pulsoH),
                new Vector2(halo * 0.8f, halo * 0.8f), 0f, VFXCore.SoftGlow);

            // === 3. LA RUEDA DE RAYOS RADIALES (la sección 3 del
            //     jefe: 10 rayos de la fase 1 girando a 0.10 — el sol
            //     de Aethon es una RUEDA DE LUZ; el quad mide 2×largo
            //     × 2×ancho como el Draw del jefe: el rayo sale del
            //     centro hacia AMBOS lados). LA RUEDA VIVA: gira al
            //     ÁNIMO, se acelera al cargar… y el sol entero se
            //     INCLINA hacia el vuelo. ===
            {
                int nRayos = 10;
                float giro = t * 0.10f * animo * giroRueda + inclinacion;
                for (int i = 0; i < nRayos; i++)
                {
                    float ang = giro + i * MathHelper.TwoPi / nRayos;
                    float largo = (255f + 165f * 0.55f) * S *          // faseInt 0.55 (la fase 2)
                        (0.78f + 0.22f * (float)Math.Sin(t * 2.1f + i * 1.9f)) * estiro;
                    float ancho = (34f - 12f * 0.55f) * S;
                    VFXCore.Quad(c, new Color(255, 240, 190, 255) * (0.30f * brillo),
                        new Vector2(largo * 2f, ancho * 2f), ang, VFXCore.SoftGlow);
                }
            }

            // === 4. LAS DOS CORONAS DE PERLAS (la sección 4 del jefe:
            //     13 perlas por anillo, rx 218/ry 134 y rx 300/ry 90,
            //     sentidos OPUESTOS +0.55/−0.38 — el efecto 3D de
            //     Saturno). VIVEN AL ÁNIMO: giran con el compás y se
            //     ACERCAN al centro en la carga (la espiral). ===
            for (int anillo = 0; anillo < 2; anillo++)
            {
                float rx = (anillo == 0 ? 218f : 300f) * S * comprimePerlas;
                float ry = (anillo == 0 ? 134f : 90f) * S * comprimePerlas;
                float w = (anillo == 0 ? 0.55f : -0.38f) * animo;  // sentidos opuestos, al ánimo
                Color cP = anillo == 0 ? new Color(255, 240, 190) : new Color(196, 150, 255);
                for (int i = 0; i < 13; i++)
                {
                    float ang = t * w + i * MathHelper.TwoPi / 13f;
                    Vector2 perla = c + new Vector2((float)Math.Cos(ang) * rx,
                        (float)Math.Sin(ang) * ry);
                    float tw = 0.5f + 0.5f * (float)Math.Sin(t * 3f + i * 2.1f + anillo);
                    // LA PERLA (Bloom 12 → 2.6 px + su halo).
                    VFXCore.Quad(perla, new Color(cP.R, cP.G, cP.B, 255) *
                        (0.42f * (0.5f + 0.5f * tw) * brillo),
                        new Vector2(12f * 1.5f * S, 12f * 1.5f * S), 0f, VFXCore.SoftGlow);
                    VFXCore.Quad(perla, new Color(255, 250, 235, 255) *
                        (0.42f * (0.5f + 0.5f * tw) * brillo),
                        new Vector2(12f * 0.8f * S, 12f * 0.8f * S), 0f, VFXCore.SoftGlow);
                }
            }

            // === 5. LAS CHISPAS ORBITANTES (la sección 5 del jefe:
            //     6 motas en r 176·0.72 elíptico) ===
            for (int m = 0; m < 6; m++)
            {
                float ang = t * (1.1f + m * 0.17f) + m * 2.1f;
                float r = 176f * S + 3.5f * (float)Math.Sin(t * 2.4f + m);
                Vector2 mota = c + new Vector2((float)Math.Cos(ang) * r,
                    (float)Math.Sin(ang) * r * 0.72f);
                VFXCore.Quad(mota, new Color(255, 240, 190, 255) * (0.40f * brillo),
                    new Vector2(20f * 1.5f * S, 20f * 1.5f * S), 0f, VFXCore.SoftGlow);
                VFXCore.Quad(mota, new Color(255, 252, 240, 255) * (0.40f * brillo),
                    new Vector2(20f * 0.8f * S, 20f * 0.8f * S), 0f, VFXCore.SoftGlow);
            }

            // === 6. EL NÚCLEO (la sección 6 del jefe: el corazón
            //     BLANCO de 130·latido al 1.0 + su alma DORADA de
            //     0.42× al 0.65 — el centro del dios). EL ESTIRO DEL
            //     VUELO: el corazón respira MÁS GRANDE cuando corre. ===
            float tamNucleo = 130f * latido * S * estiro;
            VFXCore.Quad(c, new Color(255, 252, 240, 255) * (1.0f * brillo),
                new Vector2(tamNucleo * 2.85f, tamNucleo * 2.85f), 0f, VFXCore.SoftGlow);
            VFXCore.Quad(c, new Color(255, 252, 240, 255) * (1.0f * brillo),
                new Vector2(tamNucleo * 1.5f, tamNucleo * 1.5f), 0f, VFXCore.SoftGlow);
            VFXCore.Quad(c, new Color(255, 252, 240, 255) * (1.0f * brillo),
                new Vector2(tamNucleo * 0.8f, tamNucleo * 0.8f), 0f, VFXCore.SoftGlow);
            VFXCore.Quad(c, new Color(255, 240, 190, 255) * (0.65f * brillo),
                new Vector2(tamNucleo * 0.42f * 1.5f, tamNucleo * 0.42f * 1.5f), 0f, VFXCore.SoftGlow);
            VFXCore.Quad(c, new Color(255, 240, 190, 255) * (0.65f * brillo),
                new Vector2(tamNucleo * 0.42f * 0.8f, tamNucleo * 0.42f * 0.8f), 0f, VFXCore.SoftGlow);
        }
    }
}
