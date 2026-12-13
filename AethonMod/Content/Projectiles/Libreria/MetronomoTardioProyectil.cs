using System;
using System.Collections.Generic;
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
    ///       ticks, como el multi-hit del original). TRAS EL PRIMER GOLPE
    ///       la esfera queda colgada de la presa: late a su alrededor como
    ///       el péndulo de un metrónomo y no la suelta hasta el tercer golpe.
    ///   1 — EL CIERRE: a los 145 ticks de vuelo (o al tercer golpe), las 6
    ///       caras convergen sobre el núcleo con easing de la librería.
    ///       Dura 30 ticks y el cubo se detiene (la esfera queda suspendida).
    ///   2 — EL BRILLO: el cubo cerrado late con más luz cada tick y suelta
    ///       chispas tardías hacia dentro. Dura 18 ticks (~0,3 s del
    ///       original convertido al tick de Terraria).
    ///   3 — EL ESTALLIDO: la explosión de área con el golpe manual de la
    ///       casa, la onda expansiva de LibreriaDeImpactos, polvos de la
    ///       librería y el traqueteo de cámara. Nace en un solo tick.
    ///
    /// LA VÍA ÚNICA DEL DAÑO: el cubo hiere con el golpe manual de la casa
    /// (HerirPorRoce en la deriva, Estallar al final), en SP y en el
    /// servidor. El pipeline vanilla de colisión queda APAGADO (CanHitNPC
    /// devuelve false): nadie golpea dos veces, el compás de 22 ticks y el
    /// tope de tres golpes los lleva la IA, y el arma se comporta igual en
    /// el juego, en el servidor y en el sandbox del arnés (donde el dueño
    /// del proyectil no tiene cliente conectado).
    ///
    /// LA DECISIÓN 2D (documentada): tML no renderiza mallas 3D dentro del
    /// SpriteBatch del juego; el original es un efecto 2D sobre esfera 3D
    /// en un juego de peleas. Las «caras» del cubo son QUADS 2D: cada cara
    /// es una VENTANA al espacio — un recorte (sourceRect) de una textura
    /// de nebulosa y otro de estrellas que se desplazan contra el rumbo del
    /// cubo a distinta velocidad (las estrellas, más rápido: el paralaje),
    /// con su tinte propio (los cuadros multicolor del original), su
    /// rotación propia y un marco que marca el panel. Fiel al original,
    /// legible en el pixel art de Terraria, y sin mallas ni shaders nuevos.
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

        /// <summary>El tope de golpes de la deriva (el multi-hit del original).</summary>
        public const int GolpesMaximos = 3;

        /// <summary>El margen del roce (px alrededor de la caja del proyectil).</summary>
        public const float MargenDeRoce = 8f;

        /// <summary>El ritmo del compás del péndulo (fase por tick).</summary>
        public const float RitmoDelCompas = 0.055f;

        /// <summary>La amplitud del vaivén del rumbo (radianes por tick, al pico).</summary>
        public const float VaivenDelCompas = 0.016f;

        /// <summary>El lado (en px de textura) del recorte de espacio que mira cada cara.</summary>
        public const int LadoDeLaVentana = 30;

        /// <summary>El lado de la textura del espacio (96: el recorte se desplaza dentro).</summary>
        public const int LadoDeLaTextura = 96;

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

        /// <summary>
        /// Si un enemigo puede recibir el golpe manual: vivo, persiguible,
        /// ni inmortal ni dañable por el juego. Es el mismo espíritu de
        /// VFXCore.EsObjetivo, leído campo por campo (sin depender de lo
        /// que el motor esconda dentro de CanBeChasedBy).
        /// </summary>
        public static bool EsHerible(NPC n)
            => n != null && n.active && n.chaseable && !n.immortal && !n.dontTakeDamage
               && !n.friendly && n.lifeMax > 0;

        private int _golpes;
        private int _presa = -1;                                    // la casilla de la presa a la que late
        private readonly Dictionary<int, int> _enfriamiento = new Dictionary<int, int>(); // casilla → tick del último golpe

        /// <summary>Los golpes que ya dio en la deriva: la ventana del banco
        /// (el arnés cruza esta cuenta con la suya propia).</summary>
        public int Golpes => _golpes;

        /// <summary>La casilla de la presa a la que late (−1 si no hay).</summary>
        public int Presa => _presa;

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
            Projectile.width = 40;               // la hitbox abarca el núcleo del cubo
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;           // vive hasta su propio cierre: el tope de golpes lo lleva la IA
            Projectile.timeLeft = Deriva + Cierra + Brilla + 40;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;      // el cubo atraviesa los muros
        }

        /// <summary>
        /// LA VÍA ÚNICA: el pipeline vanilla de colisión queda apagado (el
        /// daño lo asesta HerirPorRoce con el golpe manual de la casa, con
        /// su compás y su tope). Sin esto, en el juego de verdad la esfera
        /// golpearía por las dos vías a la vez.
        /// </summary>
        public override bool? CanHitNPC(NPC target) => false;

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
            NPC presa = PresaViva();
            if (presa != null && _golpes < GolpesMaximos)
            {
                // EL LATE: tras el primer golpe la esfera cuelga de la presa.
                // Un muelle amortiguado la lleva al ancla (el centro de la
                // presa con un pequeño vaivén de dos compases) y ahí se
                // queda, solapándola, hasta el tercer golpe.
                Vector2 ancla = presa.Center + Lateo(reloj);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, (ancla - Projectile.Center) * 0.12f, 0.25f);
                if (Projectile.velocity.Length() > 6f) Projectile.velocity = Projectile.velocity.SafeNormalize(ancla - Projectile.Center) * 6f;
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
            else
            {
                // el vaivén del metrónomo: el rumbo se balancea como el
                // péndulo del arma (sin presa, la curva de la deriva es un
                // vaivén que no se va del todo)
                float compás = MathF.Sin(reloj * RitmoDelCompas) * VaivenDelCompas;
                Projectile.velocity = Projectile.velocity.RotatedBy(compás);
                // la deriva nunca se detiene del todo: el original avanza lento
                if (Projectile.velocity.Length() < 2.2f)
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 2.2f;
                Projectile.rotation += compás;
            }
            Iluminar(0.55f);
            if (Main.rand.NextBool(6)) Chispas(1, 0.7f);
            HerirPorRoce(presa);
            if (reloj >= Deriva) Cerrar();
        }

        /// <summary>La presa a la que la esfera late (o null si murió o si
        /// aún no hay ninguna: entonces retoma su deriva).</summary>
        private NPC PresaViva()
        {
            if (_presa < 0 || _presa >= Main.maxNPCs) return null;
            NPC n = Main.npc[_presa];
            if (!EsHerible(n))
            {
                _presa = -1;                      // la presa murió: la esfera la suelta
                return null;
            }
            return n;
        }

        /// <summary>El vaivén del péndulo colgado de la presa: un pequeño
        /// círculo de dos compases (44 ticks) alrededor de su centro.</summary>
        private static Vector2 Lateo(float reloj)
        {
            float angulo = reloj * (MathHelper.TwoPi / (CadaCuantoGolpea * 2));
            return new Vector2(MathF.Cos(angulo), MathF.Sin(angulo)) * 6f;
        }

        /// <summary>
        /// EL ROCE — la vía única de daño de la deriva: cada tick, el
        /// enemigo herible que toque la caja del cubo (margen incluido)
        /// recibe el golpe manual de la casa, si su compás de 22 ticks lo
        /// permite. La presa a la que la esfera late tiene prioridad; un
        /// golpe por tick y tres en total: el tercero dispara el cierre.
        /// </summary>
        private void HerirPorRoce(NPC presa)
        {
            if (_golpes >= GolpesMaximos || Main.netMode == NetmodeID.MultiplayerClient) return;
            Rectangle roce = new Rectangle(
                (int)Projectile.Center.X - Projectile.width / 2 - (int)MargenDeRoce,
                (int)Projectile.Center.Y - Projectile.height / 2 - (int)MargenDeRoce,
                Projectile.width + (int)MargenDeRoce * 2, Projectile.height + (int)MargenDeRoce * 2);
            int ahora = (int)Main.GameUpdateCount;

            // los enfriamientos vencidos no ocupan sitio
            if (_enfriamiento.Count > 0)
            {
                List<int> vencidos = null;
                foreach (KeyValuePair<int, int> par in _enfriamiento)
                    if (ahora - par.Value >= CadaCuantoGolpea) (vencidos ??= new List<int>()).Add(par.Key);
                if (vencidos != null) foreach (int casilla in vencidos) _enfriamiento.Remove(casilla);
            }

            NPC blanco = null;
            float mejor = float.MaxValue;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (!EsHerible(n) || !n.Hitbox.Intersects(roce)) continue;
                if (_enfriamiento.TryGetValue(n.whoAmI, out int cuando) && ahora - cuando < CadaCuantoGolpea) continue;
                if (presa != null && n.whoAmI == presa.whoAmI) { blanco = n; break; }   // la presa latida, primero
                float distancia = Vector2.DistanceSquared(n.Center, Projectile.Center);
                if (distancia < mejor) { mejor = distancia; blanco = n; }
            }
            if (blanco == null) return;

            Golpear(blanco, Projectile.damage, Projectile.knockBack, Projectile.Center);
            _golpes++;
            _enfriamiento[blanco.whoAmI] = ahora;
            _presa = blanco.whoAmI;                // desde aquí la esfera late hacia ella
            Projectile.velocity *= 0.35f;          // el golpe la frena: se queda «tardía» junto a la presa
            Chispas(6, 1.2f);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
            if (_golpes >= GolpesMaximos) Cerrar();
        }

        public override void OnKill(int timeLeft)
        {
            // la salida sin estallido (timeLeft agotado): las caras se
            // apagan sueltas, sin la onda expansiva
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
                    if (!EsHerible(n)) continue;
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

        /// <summary>Un recorte de la textura del espacio que envuelve: el
        /// cielo que mira cada cara se desplaza y vuelve a entrar por el
        /// otro lado (la textura es periódica: el salto no se nota).</summary>
        private static int Envolver(int valor)
        {
            int rango = LadoDeLaTextura - LadoDeLaVentana;
            return ((valor % rango) + rango) % rango;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            Texture2D nucleo = Terraria.GameContent.TextureAssets.Projectile[Projectile.type].Value;
            Texture2D espacio = ModContent.Request<Texture2D>(
                "AethonMod/Content/Projectiles/Libreria/EspacioTardio").Value;
            Texture2D estrellas = ModContent.Request<Texture2D>(
                "AethonMod/Content/Projectiles/Libreria/EstrellasTardias").Value;
            Texture2D marco = ModContent.Request<Texture2D>(
                "AethonMod/Content/Projectiles/Libreria/MarcoTardio").Value;
            Vector2 pantalla = Projectile.Center - Main.screenPosition;
            float reloj = Projectile.ai[1];
            float fase = Projectile.ai[0];
            float cierre = fase <= 0f ? 0f : (fase == 1f ? MathHelper.Clamp(Projectile.ai[2], 0f, 1f) : 1f);
            float latido = 1f + MathF.Sin(reloj * 0.22f) * 0.06f;       // la respiración del sol

            // EL RESPLANDOR DEL NÚCLEO (aditivo, como la casa manda): detrás de todo
            Texture2D brillo = VFXCore.SoftGlow;
            VFXCore.AbrirAdditive();
            if (brillo != null && !brillo.IsDisposed)
            {
                float ladoBrillo = nucleo.Width * (2.2f + cierre * 2.2f) * latido;
                Main.spriteBatch.Draw(brillo, pantalla, null,
                    VFXCore.TintAlfa(Tinte, 0.45f + cierre * 0.4f), 0f,
                    new Vector2(brillo.Width, brillo.Height) * 0.5f,
                    ladoBrillo / brillo.Width, SpriteEffects.None, 0f);
            }
            VFXCore.RestaurarLoteVanilla();

            // EL CUBO: seis caras alrededor del núcleo. Cada cara nace en
            // su punto cardinal, mira hacia su cuadrante y se mece como un
            // panel suelto; con el cierre, cada cara viaja al núcleo y se
            // encoge hasta cerrar el cubo. Se dibujan en el lote ALFA (son
            // paneles oscuros: en aditivo no se verían).
            float despegue = MathHelper.Lerp(34f, 9f, cierre);         // el brazo del panel
            float giroCara = MathHelper.Lerp(1f, 0.12f, cierre);        // cuán girada se ve
            float lado = MathHelper.Lerp(30f, 18f, cierre) * latido;     // el tamaño aparente
            float escala = lado / LadoDeLaVentana;
            Vector2 origenVentana = new Vector2(LadoDeLaVentana, LadoDeLaVentana) * 0.5f;
            Vector2 origenMarco = new Vector2(marco.Width, marco.Height) * 0.5f;
            float escalaMarco = lado / (marco.Width - 6f);              // el aro mide 30 px dentro del marco de 36
            float pulso = fase == 2f ? 0.5f + 0.5f * MathF.Sin(reloj * 0.6f) : 0f;
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (MathHelper.TwoPi / 6f) + Projectile.rotation * 0.5f;
                Vector2 sitio = pantalla + ang.ToRotationVector2() * despegue;
                float rot = ang + MathHelper.PiOver2 + MathF.Sin(reloj * 0.13f + i * 2.1f) * 0.4f * giroCara;
                Color tinte = Tintes[i];
                Color colorDelMarco = cierre > 0f ? Color.Lerp(tinte, Color.White, cierre * 0.8f) : tinte;

                // EL PARALAJE: el cielo que refleja cada cara se desplaza
                // CONTRA el rumbo del cubo, como el paisaje en la ventanilla
                // de un tren: la nebulosa (lejos) despacio, las estrellas
                // (cerca) más de dos veces más rápido, y un vaivén propio
                // que las mantiene vivas cuando el cubo se detiene.
                int andarX = (int)(Projectile.Center.X * 0.14f + MathF.Sin(reloj * 0.03f + i) * 3f);
                int andarY = (int)(Projectile.Center.Y * 0.14f + MathF.Cos(reloj * 0.025f + i * 1.3f) * 3f);
                Rectangle ventanaNebulosa = new Rectangle(
                    Envolver(andarX + i * 23), Envolver(andarY + i * 41), LadoDeLaVentana, LadoDeLaVentana);
                Rectangle ventanaEstrellas = new Rectangle(
                    Envolver(andarX * 2 + i * 29 + 11), Envolver(andarY * 2 + i * 17 + 7), LadoDeLaVentana, LadoDeLaVentana);

                // 1) la nebulosa (lejanía), con el tinte propio de la cara
                Main.spriteBatch.Draw(espacio, sitio, ventanaNebulosa, VFXCore.TintAlfa(tinte, 0.9f), rot,
                    origenVentana, escala, SpriteEffects.None, 0f);
                // 2) las estrellas (cercanía), blancas
                Main.spriteBatch.Draw(estrellas, sitio, ventanaEstrellas, Color.White, rot,
                    origenVentana, escala, SpriteEffects.None, 0f);
                // 3) el marco: el panel multicolor del original
                Main.spriteBatch.Draw(marco, sitio, null, colorDelMarco, rot, origenMarco, escalaMarco,
                    SpriteEffects.None, 0f);
            }

            // EL CIERRE Y EL BRILLO: los marcos se encienden (aditivo) y
            // laten hacia el estallido
            if (cierre > 0f)
            {
                VFXCore.AbrirAdditive();
                for (int i = 0; i < 6; i++)
                {
                    float ang = i * (MathHelper.TwoPi / 6f) + Projectile.rotation * 0.5f;
                    Vector2 sitio = pantalla + ang.ToRotationVector2() * despegue;
                    float rot = ang + MathHelper.PiOver2 + MathF.Sin(reloj * 0.13f + i * 2.1f) * 0.4f * giroCara;
                    Main.spriteBatch.Draw(marco, sitio, null,
                        VFXCore.TintAlfa(Color.White, cierre * 0.25f + pulso * 0.6f), rot, origenMarco,
                        escalaMarco, SpriteEffects.None, 0f);
                }
                VFXCore.RestaurarLoteVanilla();
            }

            // EL NÚCLEO SOLAR: el sprite radial blanco→ámbar, sobre las
            // caras (dentro del cubo cerrado sigue brillando), latiendo
            float escalaNucleo = (0.75f + 0.1f * MathF.Sin(reloj * 0.22f)) * (1f + cierre * 0.2f);
            Main.spriteBatch.Draw(nucleo, pantalla, null, Color.White, Projectile.rotation * 0.3f,
                new Vector2(nucleo.Width, nucleo.Height) * 0.5f, escalaNucleo, SpriteEffects.None, 0f);
            return false;
        }
    }
}
