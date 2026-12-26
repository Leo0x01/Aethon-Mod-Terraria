using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Dusts
{
    /// <summary>
    /// PolvoEstrellaVacio — v6.190 — LA ESTRELLITA DE 7 PUNTAS DE LA QUEMADURA
    /// DEL VACÍO.
    ///
    /// LA LETRA (v6.189): «a las partículas del debuff de quemadura del vacío
    /// dale forma de una pequeña estrellita de 7 puntas; actualmente su forma
    /// son círculos planos, así que serán pequeñas estrellitas de 7 puntas
    /// moradas con diferentes tonos de morado, según como sucede en el
    /// despertar 118».
    ///
    /// LA LETRA (v6.190): «se ve un circulo plano con la estrellita de 7 puntas
    /// dentro, debes quitar el circulo plano y solo dejar la estrellita de 7
    /// puntas […] disminuye el tamaño de esas particulas […] cada particula
    /// individual es muy grande y deben ser mas pequeñas, al menos un 50% mas
    /// pequeñas». EL CÍRCULO PLANO era el HALO gaussiano de la textura
    /// (gen_textura_estrella7_v6189.py): eliminado — la textura ahora es la
    /// estrella AFILADA sola (solo las 7 puntas cruzan el radio 8). Y el
    /// tamaño: el dibujo baja de scale*0.6f a scale*0.3f (el 50 % pedido) y
    /// los spawns nacen a 0.45-0.55 en vez de 0.7-1.4.
    ///
    /// El PolvoVacioInvertido de la casa (el núcleo negro + halo + perla) NO
    /// se toca: lo usan el tentáculo, el aura, el cronista y el muñeco. Este
    /// es su hermano pequeño: la textura blanca de 32×32 de SIETE puntas
    /// SIN halo (gen_textura_estrella7_v6189.py) teñida por el tono de morado
    /// del polvo. Flota hacia arriba girando despacio (como si el vacío la
    /// fuera aspirando), frena suave, se encoge y se apaga en poco más de un
    /// segundo.
    ///
    /// Tuberías de la casa: el Update devuelve FALSE (toda la física es
    /// manual — el patrón de PolvoExpulsionJuicio) y el PreDraw devuelve
    /// FALSE (el dibujo es manual sobre el lote de polvos de vanilla, que
    /// va en alpha blend: el tinte se PREmultiplica por el fundido para
    /// que no dibuje aditivo — ver EfectoDeBruma).
    /// </summary>
    public class PolvoEstrellaVacio : ModDust
    {
        public override string Texture => "AethonModPrueba/Content/Dusts/PolvoEstrellaVacio";

        private const int LADO = 32;
        private const int ALFA_POR_TICK = 4;       // ~1 s de vida (255/4)

        /// <summary>Los tonos de morado del despertar 118: del lila pálido al
        /// violeta profundo. La comparten la quemadura y la zona de la gigante.</summary>
        public static Color Tono()
        {
            switch (Main.rand.Next(4))
            {
                case 0: return new Color(224, 176, 255);
                case 1: return new Color(150, 84, 235);
                case 2: return new Color(186, 130, 255);
                default: return new Color(110, 52, 200);
            }
        }

        public override void OnSpawn(Dust dust)
        {
            dust.frame = new Rectangle(0, 0, LADO, LADO);
            dust.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
            dust.noGravity = true;
            dust.noLight = true;                  // la luz la emite Update (tenue)
            if (dust.alpha < 0) dust.alpha = 0;
        }

        public override bool Update(Dust dust)
        {
            // LA FÍSICA de la estrella: sube, frena, gira despacio (el signo del
            // rumbo decide el sentido — la casa), se encoge y se apaga.
            dust.position += dust.velocity;
            dust.velocity *= 0.97f;
            dust.velocity.Y -= 0.012f;
            dust.rotation += 0.04f * MathF.Sign(dust.velocity.X + 0.001f);
            dust.scale *= 0.992f;
            dust.alpha += ALFA_POR_TICK;
            if (dust.alpha >= 255 || dust.scale < 0.15f)
            {
                dust.active = false;
                return false;
            }

            // LA VELA PERDIDA — la luz tenue del vacío violeta.
            if (!dust.noLightEmittence)
            {
                float fade = 1f - dust.alpha / 255f;
                Lighting.AddLight(dust.position, dust.color.ToVector3() * (0.28f * fade * MathHelper.Clamp(dust.scale, 0.3f, 1.5f)));
            }
            return false;   // TODO manual: ni gravedad ni velocidad vanilla
        }

        public override bool PreDraw(Dust dust)
        {
            Texture2D tex = ModContent.Request<Texture2D>(Texture).Value;
            if (tex == null) return false;

            float fade = MathHelper.Clamp(1f - dust.alpha / 255f, 0f, 1f);
            // el tinte PREmultiplicado por el fundido: (r·f, g·f, b·f, a·f) — en el
            // lote alpha blend de FNA (One, InvSourceAlpha) esto es un fundido de
            // verdad; un color con A=0 dibujaría aditivo.
            Color tinte = new Color(dust.color.R, dust.color.G, dust.color.B, 255) * fade;
            Vector2 pos = dust.position - Main.screenPosition;
            // v6.190 — LA LETRA: «disminuye el tamaño de esas particulas […] cada
            // particula individual es muy grande y deben ser mas pequeñas, al
            // menos un 50% mas pequeñas» — el dibujo pasa de scale*0.6f a
            // scale*0.3f: EXACTAMENTE la mitad (el 50 % pedido). El que nace a
            // escala 0.45-0.55 (los spawns de la quemadura y la zona) ahora
            // pinta la estrellita a ~0.14-0.17 de escala efectiva: una chispa
            // menuda, ya no un plato.
            Main.spriteBatch.Draw(tex, pos, null, tinte, dust.rotation,
                new Vector2(LADO * 0.5f, LADO * 0.5f), dust.scale * 0.3f,
                SpriteEffects.None, 0f);
            return false;
        }
    }
}
