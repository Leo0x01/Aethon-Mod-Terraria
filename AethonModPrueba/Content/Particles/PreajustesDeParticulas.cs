using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace AethonModPrueba.Content.SistemaDeParticulas
{
    /// <summary>
    /// Efectos pre-construidos sobre la librería de partículas.
    /// </summary>
    public static class PreajustesDeParticulas
    {
        /// <summary>
        /// Explosión: ráfaga radial con interpolación de color núcleo→borde,
        /// anillo expansivo de shockwave y chispas con desaceleración.
        ///
        /// v6.50.17 — EL ANILLO ANTI-MESETA (la causa raíz del «círculo
        /// gigante blanco sólido» del destello final): la ráfaga nacía
        /// repartida por TODO el disco (0.2·r → r) y la SUMA aditiva de
        /// decenas de glows solapados saturaba el centro a blanco plano
        /// — la meseta de la convolución. Ahora la ráfaga es un ANILLO
        /// (0.55·r → r): el CENTRO le pertenece al gradiente único del
        /// <see cref="NovaFlash"/> y las partículas son el DETALLE que
        /// rodea, con el 80% del alfa de antes para que la pila jamás
        /// clipee.
        /// </summary>
        public static void Explosion(Vector2 center, float radius, int count,
            Color coreColor, Color edgeColor, int duration = 45)
        {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) return;

            // Ráfaga radial — ColorShift núcleo → borde + FadeOut + ScaleDown
            var template = new DatosDeParticula
            {
                Velocity = Vector2.Zero,
                Scale = Vector2.One * Main.rand.NextFloat(0.9f, 1.6f),
                PackedColor = AdministradorDeParticulas.PackColor(ConAlfa(coreColor, 0.8f)),
                PackedStartColor = AdministradorDeParticulas.PackColor(ConAlfa(coreColor, 0.8f)),
                PackedEndColor = AdministradorDeParticulas.PackColor(ConAlfa(edgeColor, 0.8f)),
                TimeLeft = duration,
                Duration = duration,
                TextureId = TexturaDeParticula.SoftGlow,
                BlendMode = 1, // Additive
                LayerPriority = PrioridadesDeCapa.BeforeProjectiles,
            };
            template.EnableComponent(MarcaDeComponente.FadeOut);
            template.EnableComponent(MarcaDeComponente.ScaleDown);
            template.EnableComponent(MarcaDeComponente.ColorShift);

            for (int i = 0; i < count; i++)
            {
                float angle = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                // v6.50.17 — EL ANILLO: 0.55·r → r (antes 0.2·r → r): el
                // centro es del gradiente NovaFlash, la ráfaga lo RODEA.
                float dist = Main.rand.NextFloat(radius * 0.55f, radius);
                DatosDeParticula p = template;
                p.Position = center + new Vector2(
                    (float)System.Math.Cos(angle) * dist,
                    (float)System.Math.Sin(angle) * dist);
                // Velocidad radial con desaceleración integrada (Gravity no; fricción via ScaleDown visual)
                p.Velocity = new Vector2(
                    (float)System.Math.Cos(angle) * Main.rand.NextFloat(0.5f, 2f),
                    (float)System.Math.Sin(angle) * Main.rand.NextFloat(0.5f, 2f));
                AdministradorDeParticulas.Spawn(p);
            }

            // Anillo de shockwave — Ring con ScaleUp expansivo
            var ring = new DatosDeParticula
            {
                Position = center,
                Velocity = Vector2.Zero,
                Scale = Vector2.One,
                PackedColor = AdministradorDeParticulas.PackColor(edgeColor * 0.85f),
                PackedStartColor = AdministradorDeParticulas.PackColor(edgeColor),
                PackedEndColor = AdministradorDeParticulas.PackColor(Color.Transparent),
                TimeLeft = duration,
                Duration = duration,
                TextureId = TexturaDeParticula.Ring,
                BlendMode = 1,
                LayerPriority = PrioridadesDeCapa.BeforeProjectiles,
            };
            // v5.94 — Ring.png pasó de 64px a 1024px (textura HD de v5.93):
            // la escala final se calculaba como radio/64 → anillos 16× más
            // grandes de lo pedido. Ahora con el radio REAL de la textura
            // (mitad de 1024 = 512): escala = radio/512 → el anillo visible
            // queda a ~0.92·radio (núcleo del Ring a 0.92 de su radio).
            ring.UserData1 = radius / 512f;  // escala final X (Ring HD = 1024px)
            ring.UserData2 = radius / 512f;  // escala final Y
            ring.EnableComponent(MarcaDeComponente.ScaleUp);
            ring.EnableComponent(MarcaDeComponente.FadeOut);
            AdministradorDeParticulas.Spawn(ring);

            // Chispas — Star con rotación y vida corta
            var spark = new DatosDeParticula
            {
                Velocity = Vector2.Zero,
                Scale = Vector2.One * Main.rand.NextFloat(0.5f, 1.1f),
                PackedColor = AdministradorDeParticulas.PackColor(Color.White),
                PackedStartColor = AdministradorDeParticulas.PackColor(coreColor),
                PackedEndColor = AdministradorDeParticulas.PackColor(edgeColor),
                TimeLeft = duration * 2 / 3,
                Duration = duration * 2 / 3,
                TextureId = TexturaDeParticula.Star,
                BlendMode = 1,
                RotationSpeed = Main.rand.NextFloat(-0.3f, 0.3f),
                LayerPriority = PrioridadesDeCapa.BeforeProjectiles,
            };
            spark.EnableComponent(MarcaDeComponente.FadeOut);
            AdministradorDeParticulas.SpawnShape(center, DescriptorDeForma.Circle(radius * 1.2f), count / 3, spark);
        }

        /// <summary>
        /// v6.50.17 — EL DESTELLO FINAL DE GRADIENTE SUAVE (la respuesta al
        /// reporte: «el destello final de Sol todavía tiene esos círculos
        /// planos»). UNA sola partícula NovaBurst — núcleo pequeño + falda
        /// larga con caída monótona — que EXPANDE desde 0 y se disuelve:
        /// el degradado grande que antes intentaban conseguir ~90 SoftGlow
        /// apilados (y su suma saturaba el centro a un círculo blanco
        /// plano). Compañero natural del velo de Pantalla.Flash: el velo
        /// da el GOLPE instantáneo, esto da el BLOOM que respira.
        ///
        /// Contrato: `sizePx` = diámetro FINAL en píxeles (la partícula
        /// crece desde 0 hasta él — el bloom «estalla» hacia afuera);
        /// `duracionTicks` ≈ 14 (crece ~8, se disuelve el resto).
        /// </summary>
        public static void NovaFlash(Vector2 center, float sizePx, Color coreColor,
            Color skirtColor, int duracionTicks = 14)
        {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) return;

            float escala = sizePx / 256f;   // NovaBurst es 256x256
            var p = new DatosDeParticula
            {
                Position = center,
                Velocity = Vector2.Zero,
                Scale = Vector2.One * 0.05f,
                PackedColor = AdministradorDeParticulas.PackColor(coreColor),
                PackedStartColor = AdministradorDeParticulas.PackColor(coreColor),
                PackedEndColor = AdministradorDeParticulas.PackColor(ConAlfa(skirtColor, 0.7f)),
                TimeLeft = duracionTicks,
                Duration = duracionTicks,
                TextureId = TexturaDeParticula.NovaBurst,
                BlendMode = 1, // Additive
                LayerPriority = PrioridadesDeCapa.AboveTiles,
            };
            p.UserData1 = escala;          // ScaleUp: crece desde 0 hasta el tamaño final
            p.UserData2 = escala;
            p.EnableComponent(MarcaDeComponente.ScaleUp);
            p.EnableComponent(MarcaDeComponente.FadeOut);
            p.EnableComponent(MarcaDeComponente.ColorShift);
            AdministradorDeParticulas.Spawn(p);
        }

        /// <summary>
        /// v6.50.27 — EL DESTELLO DE RAYOS ESTELARES (el final del «círculo
        /// grande y liso», reporte 3ª vez: «lo mejor es quitarlo o crear un
        /// sprite de destello que se vea bien»). El degradado radial — por
        /// suave que muera — SIEMPRE se lee como un círculo liso: la forma
        /// de un destello de verdad son los RAYOS (el lens-flare
        /// anamórfico). DOS partículas: la CRUZ DE 8 BRAZOS (crece de 0.55×
        /// a 1.2× y se disuelve) y el CORAZÓN caliente (SoftGlow pequeño
        /// que dura MENOS — el flash aprieta y suelta).
        ///
        /// Contrato: `sizePx` = envergadura FINAL de la cruz (los rayos
        /// horizontales llegan a ~0.97×); `duracionTicks` ≈ 11.
        /// </summary>
        public static void DestelloFinal(Vector2 center, float sizePx, Color coreColor,
            Color rayColor, int duracionTicks = 11)
        {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) return;

            // === LA CRUZ DE RAYOS (la forma del destello) ===
            float escala = sizePx / 256f;   // DestelloFinal.png es 256x256
            var p = new DatosDeParticula
            {
                Position = center,
                Velocity = Vector2.Zero,
                Scale = Vector2.One * 0.55f,
                PackedColor = AdministradorDeParticulas.PackColor(coreColor),
                PackedStartColor = AdministradorDeParticulas.PackColor(coreColor),
                PackedEndColor = AdministradorDeParticulas.PackColor(ConAlfa(rayColor, 0.7f)),
                TimeLeft = duracionTicks,
                Duration = duracionTicks,
                TextureId = TexturaDeParticula.DestelloFinal,
                BlendMode = 1, // Additive
                LayerPriority = PrioridadesDeCapa.AboveTiles,
            };
            p.UserData1 = escala * 1.2f;    // ScaleUp: nace a 0.55× y ESTALLA a 1.2×
            p.UserData2 = escala * 1.2f;
            p.EnableComponent(MarcaDeComponente.ScaleUp);
            p.EnableComponent(MarcaDeComponente.FadeOut);
            p.EnableComponent(MarcaDeComponente.ColorShift);
            AdministradorDeParticulas.Spawn(p);

            // === EL CORAZÓN (el punto cegador — muere ANTES que los rayos) ===
            var c = new DatosDeParticula
            {
                Position = center,
                Velocity = Vector2.Zero,
                Scale = Vector2.One * (sizePx * 0.16f / 64f),   // SoftGlow 64x64
                PackedColor = AdministradorDeParticulas.PackColor(coreColor),
                PackedStartColor = AdministradorDeParticulas.PackColor(coreColor),
                PackedEndColor = AdministradorDeParticulas.PackColor(ConAlfa(rayColor, 0.55f)),
                TimeLeft = Math.Max(4, duracionTicks * 2 / 3),
                Duration = Math.Max(4, duracionTicks * 2 / 3),
                TextureId = TexturaDeParticula.SoftGlow,
                BlendMode = 1, // Additive
                LayerPriority = PrioridadesDeCapa.AboveTiles,
            };
            c.EnableComponent(MarcaDeComponente.FadeOut);
            c.EnableComponent(MarcaDeComponente.ColorShift);
            AdministradorDeParticulas.Spawn(c);
        }

        /// <summary>El color con el alfa remultiplicado (RGB intacto: en el
        /// lote aditivo el alfa GATEA la intensidad — el mando correcto
        /// para dosar la pila sin apagar el tono).</summary>
        private static Color ConAlfa(Color c, float f)
            => new Color(c.R, c.G, c.B, (byte)MathHelper.Clamp(c.A * f, 0f, 255f));

        /// <summary>
        /// Implosión: partículas convergen en espiral hacia el centro
        /// (colapso gravitatorio del agujero negro).
        /// </summary>
        public static void Implosion(Vector2 center, float radius, int count, Color color, int duration = 30)
        {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) return;

            for (int i = 0; i < count; i++)
            {
                float angle = (MathHelper.TwoPi / count) * i + Main.rand.NextFloat(-0.15f, 0.15f);
                float dist = Main.rand.NextFloat(radius * 0.6f, radius);
                Vector2 spawnPos = center + new Vector2(
                    (float)System.Math.Cos(angle) * dist,
                    (float)System.Math.Sin(angle) * dist);

                // Velocidad: radial hacia el centro + componente tangencial → espiral
                Vector2 toCenter = center - spawnPos;
                if (toCenter.LengthSquared() < 0.01f) continue;
                toCenter.Normalize();
                Vector2 tangent = new Vector2(-toCenter.Y, toCenter.X);

                var p = new DatosDeParticula
                {
                    Position = spawnPos,
                    Velocity = toCenter * (dist / duration) + tangent * (dist / duration) * 0.6f,
                    Scale = Vector2.One * Main.rand.NextFloat(0.7f, 1.4f),
                    PackedColor = AdministradorDeParticulas.PackColor(color),
                    PackedStartColor = AdministradorDeParticulas.PackColor(color),
                    PackedEndColor = AdministradorDeParticulas.PackColor(Color.White),
                    TimeLeft = duration,
                    Duration = duration,
                    TextureId = TexturaDeParticula.SoftGlow,
                    BlendMode = 1,
                    LayerPriority = PrioridadesDeCapa.BeforeProjectiles,
                };
                p.EnableComponent(MarcaDeComponente.FadeOut);
                p.EnableComponent(MarcaDeComponente.ColorShift);
                p.EnableComponent(MarcaDeComponente.ScaleDown);
                AdministradorDeParticulas.Spawn(p);
            }
        }

        /// <summary>
        /// Pulso de anillo: onda circular que se expande y desvanece
        /// (aura, shockwave de impacto).
        /// </summary>
        public static void RingPulse(Vector2 center, float maxRadius, Color color, int duration = 36)
        {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) return;

            var ring = new DatosDeParticula
            {
                Position = center,
                Velocity = Vector2.Zero,
                Scale = Vector2.One,
                PackedColor = AdministradorDeParticulas.PackColor(color),
                PackedStartColor = AdministradorDeParticulas.PackColor(color),
                TimeLeft = duration,
                Duration = duration,
                TextureId = TexturaDeParticula.Ring,
                BlendMode = 1,
                LayerPriority = PrioridadesDeCapa.BeforeProjectiles,
            };
            // v5.94 — fix del 16× (Ring.png 64→1024px): radio REAL de la textura.
            ring.UserData1 = maxRadius / 512f;
            ring.UserData2 = maxRadius / 512f;
            ring.EnableComponent(MarcaDeComponente.ScaleUp);
            ring.EnableComponent(MarcaDeComponente.FadeOut);
            AdministradorDeParticulas.Spawn(ring);
        }

        /// <summary>
        /// Vórtice: partículas en brazos espirales alrededor del centro
        /// (portal, succión gravitatoria).
        /// </summary>
        public static void VortexSwirl(Vector2 center, float radius, int count, Color innerColor, Color outerColor, int duration = 50)
        {
            if (Main.netMode == Terraria.ID.NetmodeID.Server) return;

            var template = new DatosDeParticula
            {
                Velocity = Vector2.Zero,
                Scale = Vector2.One * 0.8f,
                PackedColor = AdministradorDeParticulas.PackColor(outerColor),
                PackedStartColor = AdministradorDeParticulas.PackColor(outerColor),
                PackedEndColor = AdministradorDeParticulas.PackColor(innerColor),
                TimeLeft = duration,
                Duration = duration,
                TextureId = TexturaDeParticula.SoftGlow,
                BlendMode = 1,
                LayerPriority = PrioridadesDeCapa.BeforeProjectiles,
            };
            template.EnableComponent(MarcaDeComponente.FadeOut);
            template.EnableComponent(MarcaDeComponente.ColorShift);

            AdministradorDeParticulas.SpawnShape(center, DescriptorDeForma.Vortex(radius, 2f), count, template);
        }
    }
}
