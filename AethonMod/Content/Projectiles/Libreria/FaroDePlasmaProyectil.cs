using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// FaroDePlasmaProyectil — v6.221 — EL FARO DE PLASMA Y EL FARO DE ESCARCHA.
    ///
    /// El haz SOSTENIDO de la familia: mientras el jugador mantiene el clic
    /// sale de su mano un haz de la librería — el mismo de cinco capas que
    /// pintó el jefe (Efectos.Recetas.HazDePlasma), aquí a escala de arma. Dos
    /// variantes en una sola clase (ai[0]): plasma (cálido, prende) y escarcha
    /// (frío, escarcha).
    ///
    ///     · ai[0] = 0 → plasma · ai[0] = 1 → escarcha
    ///
    /// EL CONTRATO DE LOTES: el haz abre y cierra su propio lote (HazPorCapas
    /// deja el lote ADITIVO abierto); el núcleo de la lente se dibuja en ese
    /// lote y PreDraw termina SIEMPRE con el lote de vanilla abierto.
    /// </summary>
    public class FaroDePlasmaProyectil : ModProjectile
    {
        /// <summary>La variante de plasma (ai[0]).</summary>
        public const int VariantePlasma = 0;

        /// <summary>La variante de escarcha (ai[0]).</summary>
        public const int VarianteEscarcha = 1;

        /// <summary>El largo del haz (px): se acorta si choca con un bloque sólido.</summary>
        public const float LargoDelHaz = 720f;

        /// <summary>Cada cuántos ticks golpea el haz a los enemigos que toca.</summary>
        public const int CadaCuantoGolpea = 10;

        /// <summary>El ancho con el que el haz toca a un enemigo (px).</summary>
        public const float AnchoDeGolpe = 26f;

        /// <summary>Los ticks de «En llamas» / «Escarcha» que deja cada golpe.</summary>
        public const int TicksDeBuff = 120;

        private HazPorCapas _haz;
        private Vector2 _cola;
        private Vector2 _punta;
        private int _reloj;

        /// <summary>Cuántas veces el haz golpeó a algún enemigo (lo lee el arnés).</summary>
        public int VecesQueGolpeo { get; private set; }

        /// <summary>El largo real del haz en este tick (px; lo lee el arnés).</summary>
        public float LargoActual { get; private set; }

        /// <summary>El color de la variante (lo leen también los ítems).</summary>
        public static Color TinteDe(int variante)
            => variante == VarianteEscarcha ? new Color(120, 200, 255) : new Color(255, 170, 60);

        private int Variante => (int)Projectile.ai[0];

        private Color Tinte => TinteDe(Variante);

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;          // el daño es manual: el haz no muere al herir
            Projectile.tileCollide = false;
            Projectile.timeLeft = 2;            // vive mientras dure la canalización
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Player dueno = Main.player[Projectile.owner];
            if (dueno == null || !dueno.active || dueno.dead || !dueno.channel
                || dueno.noItems || dueno.CCed)
            {
                Projectile.Kill();
                return;
            }
            Projectile.timeLeft = 2;

            // LA PUNTERÍA: de la mano hacia el cursor.
            Vector2 mano = dueno.MountedCenter;
            Vector2 mira = Main.MouseWorld - mano;
            mira = mira.LengthSquared() < 1f ? Vector2.UnitX : mira.SafeNormalize(Vector2.UnitX);
            if (float.IsNaN(mira.X) || float.IsNaN(mira.Y)) mira = Vector2.UnitX;
            dueno.ChangeDir(mira.X >= 0f ? 1 : -1);
            dueno.heldProj = Projectile.whoAmI;   // el brazo apunta al haz
            Projectile.Center = mano + mira * 24f;
            Projectile.rotation = mira.ToRotation();

            // EL LARGO REAL: el haz muere en el primer bloque sólido.
            float largo = LargoDelHaz;
            for (float d = 32f; d <= LargoDelHaz; d += 16f)
            {
                if (Collision.SolidCollision(mano + mira * d, 2, 2))
                {
                    largo = d - 16f;
                    break;
                }
            }
            LargoActual = largo;
            _cola = mano + mira * 20f;
            _punta = mano + mira * largo;

            // EL HAZ DE LA LIBRERÍA (cinco capas, el mismo cuerpo del jefe).
            if (_haz == null)
            {
                _haz = Variante == VarianteEscarcha
                    ? Efectos.Recetas.HazDeEscarcha(Vector2.Zero, Vector2.Zero)
                    : Efectos.Recetas.HazSolar(Vector2.Zero, Vector2.Zero);
                _haz.Ancho = 58f;
            }
            _haz.Trazar(_cola, _punta, 16);

            // LA LUZ a lo largo del haz.
            Color tinte = Tinte;
            Lighting.AddLight(Projectile.Center, tinte.R / 255f * 0.5f, tinte.G / 255f * 0.5f, tinte.B / 255f * 0.5f);
            Lighting.AddLight(mano + mira * largo * 0.6f, tinte.R / 255f * 0.45f, tinte.G / 255f * 0.45f, tinte.B / 255f * 0.45f);

            // EL DAÑO: una vez cada 10 ticks, todos los enemigos que toca.
            if (++_reloj >= CadaCuantoGolpea)
            {
                _reloj = 0;
                GolpearElHaz(largo);
            }
        }

        /// <summary>El golpe del haz: distancia del centro del enemigo al segmento cola–punta.</summary>
        private void GolpearElHaz(float largo)
        {
            Vector2 eje = _punta - _cola;
            if (eje.LengthSquared() < 1f) return;
            Vector2 rumbo = eje.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                float aLoLargo = System.Math.Clamp(
                    Vector2.Dot(n.Center - _cola, rumbo) / largo, 0f, 1f);
                Vector2 punto = _cola + rumbo * (aLoLargo * largo);
                if (Vector2.Distance(n.Center, punto) > AnchoDeGolpe + System.Math.Max(n.width, n.height) * 0.5f)
                    continue;
                ProyectilDeLaLibreria.Golpear(n, Projectile.damage, 1.5f, _cola);
                n.AddBuff(Variante == VarianteEscarcha ? BuffID.Frostburn : BuffID.OnFire, TicksDeBuff);
                LibreriaDeImpactos.Golpe(punto, 0.35f, Tinte, suave: true, destello: false);
                VecesQueGolpeo++;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;

            // EL HAZ: cinco capas en su propio lote (queda el lote aditivo abierto).
            if (_haz != null && _punta != _cola)
                _haz.Dibujar(Main.screenPosition, Main.GameUpdateCount / 60f);

            // LA LENTE: el núcleo y su resplandor en la mano.
            Texture2D textura = Terraria.GameContent.TextureAssets.Projectile[Projectile.type].Value;
            Vector2 pantalla = Projectile.Center - Main.screenPosition;
            Vector2 eje = new Vector2(textura.Width, textura.Height) * 0.5f;
            Texture2D brillo = VFXCore.SoftGlow;
            if (brillo != null && !brillo.IsDisposed)
            {
                float lado = 76f;
                Main.spriteBatch.Draw(brillo, pantalla, null, VFXCore.TintAlfa(Tinte, 0.7f), 0f,
                    new Vector2(brillo.Width, brillo.Height) * 0.5f, lado / brillo.Width,
                    SpriteEffects.None, 0f);
            }
            Main.spriteBatch.Draw(textura, pantalla, null, Variante == VarianteEscarcha
                ? new Color(150, 215, 255) : Color.White, Projectile.rotation, eje, 1f,
                SpriteEffects.None, 0f);

            // EL CONTRATO: el lote de vanilla vuelve a quedar abierto.
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
        }
    }
}
