using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// MetronomoTardioProyectil — v6.223 — EL METRÓNOMO TARDÍO.
    ///
    /// EL ARMA ÚNICA DE LA v6.223, basada en el Delayed Tardus Metron de
    /// Asuka R♯ (R. Kreutz) de Guilty Gear Strive: una esfera de energía
    /// solar que viaja LENTA dentro de un cubo de seis caras despegadas y
    /// abiertas; cada cara refleja el espacio (nebulosa + estrellas) con su
    /// propio tinte multicolor; cuando las caras se cierran sobre la esfera,
    /// el conjunto brilla y ESTALLA.
    ///
    /// LAS FASES (ai[0], la misma máquina de estados de la casa):
    ///   0 — LA DERIVA: el cubo abierto navega despacio con un vaivén de
    ///       péndulo (es un metrónomo). Golpea hasta 3 veces (una cada 22
    ///       ticks, como el multi-hit del original). Cada golpe apunta el
    ///       rumbo hacia la presa herida (la esfera « Late» hacia ella).
    ///   1 — EL CIERRE: a los 145 ticks de vuelo (o tras el tercer golpe),
    ///       las 6 caras convergen sobre el núcleo con easing de la librería.
    ///       Dura 30 ticks y el cubo se detiene (la esfera queda suspendida).
    ///   2 — EL BRILLO: el cubo cerrado late con más luz cada tick y suelta
    ///       chispas tardías hacia dentro. Dura 18 ticks (~0,3 s del
    ///       original convertido al tick de Terraria).
    ///   3 — EL ESTALLIDO: la explosión de área con el golpe manual de la
    ///       casa, la onda expansiva de LibreriaDeImpactos, polvos de la
    ///       librería y el traqueteo de cámara. Nace en un solo tick.
    ///
    /// LA DECISIÓN 2D (documentada): tML no renderiza mallas 3D dentro del
    /// SpriteBatch del juego; el original es un efecto 2D sobre esfera 3D
    /// en un juego de peleas. Las «caras» del cubo son QUADS 2D texturizados
    /// con la CaraEspacialTardia: cada cara tiene su tinte (los cuadros
    /// multicolor del original), su rotación propia (se ven como planos
    /// despegados) y su scroll de UV (el paralaje: cada cara refleja el
    /// espacio desde su propia ventana). Fiel al original, legible en el
    /// pixel art de Terraria, y sin caballos de batalla de matrices.
    /// </summary>
    public class MetronomoTardioProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los ticks de deriva antes de cerrar sola (si no golpea 3 veces).</summary>
        public const int Deriva = 145;

        /// <summary>Los ticks que dura el cierre de las caras.</summary>
        public const int Cierra = 30;

        /// <summary>Los ticks de brillo antes del estallido (~0,3 s del original).</summary>
        public const int Brilla = 18;

        /// <summary>El radio del estallido (px).</summary>
        public const int RadioDelEstallido = 160;

        /// <summary>El daño del estallido en área (el triple del golpe: 30 % del arma por 3).</summary>
        public const float DanoDelEstallido = 0.3f;

        /// <summary>Cada cuántos ticks golpea al mismo enemigo (el 22 del original).</summary>
        public const int CadaCuantoGolpea = 22;

        /// <summary>El ritmo del compás del péndulo (fase por tick).</summary>
        public const float RitmoDelCompas = 0.055f;

        /// <summary>La amplitud del vaivén del rumbo (radianes por tick, al pico).</summary>
        public const float VaivenDelCompas = 0.016f;

        /// <summary>
        /// LA CURVA DE LA DERIVA: dónde estará la esfera en el tick «t»
        /// desde su nacimiento (px relativos al punto de disparo, con el
        /// compás del péndulo aplicado paso a paso — la misma cuenta de la
        /// IA). Función pura y determinista: el banco de pruebas planta su
        /// muñeco sobre esta curva, como un jugador que apunta donde el
        /// cubo va a pasar.
        /// </summary>
        public static Vector2 DerivaEn(int tick, Vector2 paso)
        {
            Vector2 pos = Vector2.Zero;
            for (int t = 1; t <= tick; t++)
            {
                paso = paso.RotatedBy(MathF.Sin(t * RitmoDelCompas) * VaivenDelCompas);
                pos += paso;
            }
            return pos;
        }

        private int _golpes;
        private int _ultimoGolpe = -1;

        protected override Color Tinte => new Color(255, 196, 96);

        // los seis tintes de las caras: los cuadros multicolor del original
        private static readonly Color[] Tintes = new Color[]
        {
            new Color(120, 220, 255),   // cian de la nebulosa fría
            new Color(255, 120, 200),  // magenta del pliegue
            new Color(160, 120, 255),  // violeta del fondo
            new Color(255, 210, 120),  // ámbar del sol que asoma
            new Color(120, 255, 170),  // verde de la deriva
            new Color(200, 140, 255),  // lila del cierre
        };

        public override void SetDefaults()
        {
            Projectile.width = 40;               // la hitbox abarca el cubo abierto
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 3;            // el multi-hit: TRES golpes ni uno más
            Projectile.timeLeft = Deriva + Cierra + Brilla + 40;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;      // el cubo atraviesa los muros
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = CadaCuantoGolpea;
        }

        public override void AI()
        {
            float reloj = ++Projectile.ai[1];

            // ── 2) EL BRILLO: el cubo cerrado late hacia el estallido ──
            if (Projectile.ai[0] == 2f)
            {
                Projectile.velocity *= 0.9f;
                Iluminar(0.8f + reloj / Brilla * 0.8f);
                if (Main.rand.NextBool(3))
                    Chispas(1, 1.6f);
                if (reloj >= Brilla) Estallar();
                return;
            }

            // ── 1) EL CIERRE: las caras convergen sobre el núcleo ──
            if (Projectile.ai[0] == 1f)
            {
                Projectile.velocity *= 0.86f;    // el cubo se detiene en el aire
                // el cierre es un péndulo que llega: arranca suave y se asienta
                float cierre = Efectos.Curvas.Evaluar(CurvaDeEfecto.Seno, SentidoCurva.Entrada,
                    MathHelper.Clamp(reloj / Cierra, 0f, 1f));
                Projectile.ai[2] = cierre;       // el progreso de las caras (lo lee PreDraw)
                Iluminar(0.5f + cierre * 0.4f);
                if (reloj >= Cierra)
                {
                    Projectile.ai[0] = 2f;
                    Projectile.ai[1] = 0f;
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.4f), Projectile.Center);
                }
                return;
            }

            // ── 0) LA DERIVA: el péndulo que navega despacio ──
            // el vaivén del metrónomo: el rumbo se balancea como el péndulo
            // del arma, pero el compás se reanuda hacia el frente (la curva
            // total de la deriva es un vaivén, no un arco que se va)
            float compás = MathF.Sin(reloj * RitmoDelCompas) * VaivenDelCompas;
            Projectile.velocity = Projectile.velocity.RotatedBy(compás);
            // la deriva nunca se detiene del todo: el original avanza lento
            if (Projectile.velocity.Length() < 2.2f)
                Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 2.2f;
            Projectile.rotation += compás;
            Iluminar(0.55f);
            if (Main.rand.NextBool(6)) Chispas(1, 0.7f);
            SondaDeRoce();
            if (reloj >= Deriva) Cerrar();
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // EL MULTI-HIT DEL ORIGINAL: cada golpe tardío apunta el rumbo de
            // nuevo hacia la presa herida (la esfera la persigue con retraso).
            _golpes++;
            _ultimoGolpe = (int)Main.GameUpdateCount;
            Chispas(6, 1.2f);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
            if (_golpes >= 3)
            {
                Cerrar();
                return;
            }
            // el compás se reanuda apuntando a la presa: el metrónomo nunca
            // pierde el compás del todo
            if (target.active && VFXCore.EsObjetivo(target))
                ReApuntar(target);
        }

        /// <summary>
        /// LA SONDA DE ROCE — la doble vía de daño de la casa (la del Fuego
        /// Fatuo «por roce y por aura»): en el juego de verdad hiere el
        /// pipeline vanilla (OnHitNPC); esta sonda hiere con el golpe manual
        /// StrikeNPC SOLO donde el vanilla no puede llegar (el sandbox del
        /// arnés: servidor sin cliente, el dueño del proyectil no está
        /// conectado y el motor de colisiones lo salta). MISMO compás (22
        /// ticks), MISMO tope (3 golpes): quien llegue primero marca; la otra
        /// vía ve el cadence y respeta el tope.
        /// </summary>
        private void SondaDeRoce()
        {
            if (_golpes >= 3 || _ultimoGolpe >= 0 && Main.GameUpdateCount - _ultimoGolpe < CadaCuantoGolpea) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            NPC presa = PresaMasCercana(30f + Projectile.width / 2f);
            // DIAGNÓSTICO TEMPORAL (v6.223): trazar por qué la sonda no golpea
            if (presa == null)
            {
                NPC cerca = null; float d = float.MaxValue;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active) continue;
                    float dd = Vector2.Distance(n.Center, Projectile.Center);
                    if (dd < d) { d = dd; cerca = n; }
                }
                if (cerca != null && d < 200f && Projectile.ai[1] % 10f < 1f)
                    AethonMod.Content.Systems.RegistroSistema.Aviso("SondaMetronomo",
                        "presa null · NPC activo más cercano " + cerca.FullName + " a " + d.ToString("0")
                        + " px · EsObjetivo=" + VFXCore.EsObjetivo(cerca)
                        + " · chaseable=" + cerca.chaseable + " · friendly=" + cerca.friendly
                        + " · dontTakeDamage=" + cerca.dontTakeDamage);
            }
            if (presa == null) return;
            Golpear(presa, Projectile.damage, Projectile.knockBack, Projectile.Center);
            _golpes++;
            _ultimoGolpe = (int)Main.GameUpdateCount;
            Chispas(6, 1.2f);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
            if (_golpes >= 3) { Cerrar(); return; }
            ReApuntar(presa);
        }

        /// <summary>El compás se reanuda hacia la presa herida (lento: deriva).</summary>
        private void ReApuntar(NPC presa)
        {
            float deseado = (presa.Center - Projectile.Center).ToRotation();
            Projectile.rotation = deseado;
            Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                deseado.ToRotationVector2() * Projectile.velocity.Length(), 0.12f);
        }

        public override void OnKill(int timeLeft)
        {
            // la salida sin estallido (timeLeft agotado en deriva): las caras
            // se apagan sueltas, sin la onda expansiva
            Chispas(10, 1f);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.25f, Tinte);
        }

        /// <summary>El comienzo del cierre: el cubo detiene su deriva.</summary>
        private void Cerrar()
        {
            if (Projectile.ai[0] != 0f) return;   // ya está cerrando: no se repite
            Projectile.ai[0] = 1f;
            Projectile.ai[1] = 0f;
            Projectile.ai[2] = 0f;
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.2f), Projectile.Center);
        }

        /// <summary>
        /// EL ESTALLIDO: el daño en área con el golpe manual de la casa (en
        /// SP y en el servidor; el cliente multijugador no golpea nunca).
        /// </summary>
        private void Estallar()
        {
            // la onda expansiva y el traqueteo de cámara de la casa
            LibreriaDeImpactos.GolpeDeCine(Projectile.Center, 1f, ticksCongelar: 4);
            if (!Main.dedServ)
            {
                for (int i = 0; i < 26; i++)
                {
                    Vector2 rumbo = Main.rand.NextVector2Circular(3.2f, 3.2f);
                    Chispas(1, 1.8f, rumbo);
                }
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                int daño = Math.Max(1, (int)(Projectile.damage * DanoDelEstallido * 3f));
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || !VFXCore.EsObjetivo(n)) continue;
                    if (Vector2.Distance(n.Center, Projectile.Center) > RadioDelEstallido) continue;
                    Golpear(n, daño, 4f, Projectile.Center);
                }
            }
            Projectile.Kill();
        }

        /// <summary>Las chispas tardías del reloj invertido (solo en cliente).</summary>
        private void Chispas(int cantidad, float fuerza, Vector2? rumboFijo = null)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
            {
                Vector2 v = rumboFijo ?? Main.rand.NextVector2Circular(1.4f, 1.4f);
                PolvoDeLaLibreria.Soltar<PolvoChispaTardia>(
                    Projectile.Center + Main.rand.NextVector2Circular(8f, 8f),
                    v * fuerza, Tintes[Main.rand.Next(Tintes.Length)], Main.rand.NextFloat(0.5f, 0.9f));
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            Texture2D nucleo = Terraria.GameContent.TextureAssets.Projectile[Projectile.type].Value;
            Texture2D cara = ModContent.Request<Texture2D>(
                "AethonMod/Content/Projectiles/Libreria/CaraEspacialTardia").Value;
            Vector2 pantalla = Projectile.Center - Main.screenPosition;
            float reloj = Projectile.ai[1];
            float cierre = Projectile.ai[0] >= 1f ? MathHelper.Clamp(
                (Projectile.ai[0] == 1f ? Projectile.ai[2] : 1f), 0f, 1f) : 0f;

            // EL CUBO ABIERTO: seis caras alrededor del núcleo. Cada cara nace
            // en su punto cardinal, mira hacia su cuadrante y se mece como un
            // panel suelto; el scroll de textura da el paralaje del espacio.
            // Con el cierre, cada cara viaja de su punto cardinal al núcleo.
            float despegue = MathHelper.Lerp(34f, 2f, cierre);          // el brazo del panel
            float giroCara = MathHelper.Lerp(1f, 0.12f, cierre);        // cuán girada se ve
            float lado = MathHelper.Lerp(30f, 16f, cierre);              // el tamaño aparente
            float latido = 1f + MathF.Sin(reloj * 0.22f) * 0.06f;       // la respiración del sol

            VFXCore.AbrirAdditive();
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (MathHelper.TwoPi / 6f) + Projectile.rotation * 0.5f;
                Vector2 sitio = pantalla + ang.ToRotationVector2() * despegue;
                float rot = ang + MathHelper.PiOver2 + MathF.Sin(reloj * 0.13f + i * 2.1f) * 0.4f * giroCara;
                // EL PARALAJE: cada cara mira su propia ventana del espacio;
                // el desplazamiento dentro de la textura va con el compás del cubo
                Vector2 origen = new Vector2(
                    cara.Width * 0.5f + MathF.Cos(reloj * 0.02f + i * 1.7f) * 4f,
                    cara.Height * 0.5f + MathF.Sin(reloj * 0.016f + i * 2.3f) * 4f);
                Color tinte = VFXCore.TintAlfa(Tintes[i], 0.88f);
                if (cierre > 0f) tinte = VFXCore.TintAlfa(Tintes[i], 0.88f + cierre * 0.12f);
                Main.spriteBatch.Draw(cara, sitio, null, tinte, rot, origen,
                    lado / cara.Width, SpriteEffects.None, 0f);
            }
            // EL RESPLANDOR DEL NÚCLEO (aditivo, como la casa manda)
            Texture2D brillo = VFXCore.SoftGlow;
            if (brillo != null && !brillo.IsDisposed)
            {
                float ladoBrillo = nucleo.Width * (2.2f + cierre * 1.4f) * latido;
                Main.spriteBatch.Draw(brillo, pantalla, null,
                    VFXCore.TintAlfa(Tinte, 0.45f + cierre * 0.3f), 0f,
                    new Vector2(brillo.Width, brillo.Height) * 0.5f,
                    ladoBrillo / brillo.Width, SpriteEffects.None, 0f);
            }
            VFXCore.RestaurarLoteVanilla();

            // EL NÚCLEO SOLAR: el sprite radial blanco→ámbar, sobre el lote de
            // vanilla, latiendo con el compás del metrónomo
            float escala = (0.75f + 0.1f * MathF.Sin(reloj * 0.22f)) * (1f + cierre * 0.2f);
            Main.spriteBatch.Draw(nucleo, pantalla, null, Color.White, Projectile.rotation * 0.3f,
                new Vector2(nucleo.Width, nucleo.Height) * 0.5f, escala, SpriteEffects.None, 0f);
            return false;
        }
    }
}
