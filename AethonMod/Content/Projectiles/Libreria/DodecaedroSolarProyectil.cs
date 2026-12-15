using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// DodecaedroSolarProyectil — v6.230 — EL DODECAEDRO SOLAR: un sol
    /// blanco-oro-ámbar encerrado en un DODECAEDRO de doce ventanas
    /// pentagonales que enseñan un espacio cálido, cada una con su paralaje.
    /// La deriva persigue a su víctima y la golpea hasta tres veces (una cada
    /// 22 ticks); luego las ventanas se cierran sobre el sol, el conjunto
    /// BRILLA y ESTALLA en área sobre ella. El sol vive DENTRO del
    /// dodecaedro: detrás de las ventanas que están frente al jugador y
    /// delante de las que quedan detrás.
    ///
    /// FASES (ai[0]): 0 LA DERIVA (145 t; hasta 3 golpes, uno cada 22 t) ·
    /// 1 EL CIERRE (30 t) · 2 EL BRILLO (18 t) · 3 EL ESTALLIDO (onda de 14 t
    /// y daño en área de 240 px). ai[1] es el reloj de la fase, ai[2] el
    /// avance del cierre y la edad total va en un campo propio. La vía del
    /// daño es el golpe manual de la casa (SP y servidor); el conducto
    /// vanilla queda apagado (CanHitNPC false).
    /// </summary>
    public class DodecaedroSolarProyectil : ProyectilDeLaLibreria
    {
        public const int LaDeriva = 145;
        public const int SeCierra = 30;
        public const int Brilla = 18;
        public const int LaOnda = 14;
        public const int RadioDelEstallido = 240;

        /// <summary>El estallido hiere con el 30 % del arma por cada uno de los tres golpes de área.</summary>
        public const float PorCientoDeDano = 0.3f;

        public const int EntreGolpes = 22;
        public const int GolpesMaximos = 3;

        /// <summary>El roce alcanza 20 px más allá de la caja del proyectil (las ventanas sobresalen de la caja).</summary>
        public const float MargenDeRoce = 20f;

        /// <summary>EL LADO DE LA CAJA: 144 px — el dodecaedro entero, no un puntito.</summary>
        public const int LadoDeLaCaja = 144;

        /// <summary>El vaivén de la deriva: el rumbo gira poquito a poco.</summary>
        public const float RitmoDelRumbo = 0.048f;

        public const float VaivenDelRumbo = 0.014f;

        /// <summary>LOS COLORES DEL SOL DORADO, para las brasas del rastro y del estallido.</summary>
        private static readonly Color[] BrasasDelSol = new Color[]
        {
            new Color(255, 252, 244), new Color(255, 218, 130), new Color(255, 166, 64), new Color(255, 236, 180),
        };

        private static TexturasDelDodecaedro _texturas;
        private static EscenaDelDodecaedro _escena;
        private static int _intentosDeCarga;

        private float _edad;
        private int _impactos;
        private readonly Dictionary<int, int> _espera = new Dictionary<int, int>();
        private int _victima = -1;

        protected override Color Tinte => new Color(255, 214, 140);

        /// <summary>v6.230 — el sonido del dodecaedro por su nombre: los .wav
        /// de la casa (los sintetizó tools/gen_sonidos_dodecaedro_v6230.py).
        /// Una instancia a la vez: si hay varios, el coro no ensucia.</summary>
        private static Terraria.Audio.SoundStyle SonidoDe(string nombre, float tono = 0f)
            => new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/" + nombre, Terraria.Audio.SoundType.Sound)
            {
                Pitch = tono,
                MaxInstances = 1,
            };

        public static bool EsHerible(NPC n)
            => n != null && n.active && n.chaseable && !n.immortal && !n.dontTakeDamage
               && !n.friendly && n.lifeMax > 0;

        /// <summary>El rumbo de la deriva tras «tick» compases de vuelo: dónde
        /// queda el proyectil. La consulta el banco del arnés para plantar a
        /// sus muñecos justo en la curva.</summary>
        public static Vector2 RumboDe(int tick, Vector2 paso)
        {
            Vector2 pos = Vector2.Zero;
            for (int t = 1; t <= tick; t++)
            {
                paso = paso.RotatedBy(MathF.Sin(t * RitmoDelRumbo) * VaivenDelRumbo);
                pos += paso;
            }
            return pos;
        }

        public override void SetDefaults()
        {
            Projectile.width = LadoDeLaCaja;          // LA CAJA: el dodecaedro entero
            Projectile.height = LadoDeLaCaja;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = LaDeriva + SeCierra + Brilla + 40;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
        }

        public override bool? CanHitNPC(NPC target) => false;

        public override void AI()
        {
            float reloj = ++Projectile.ai[1];
            _edad += 1f;                       // LA EDAD: total de ticks, para el paralaje

            if (Projectile.ai[0] == 3f)              // FASE 3 — LA ONDA DEL ESTALLIDO: se apaga y muere
            {
                Projectile.velocity *= 0.8f;
                Iluminar(1.6f * (1f - reloj / 15f));
                if (reloj >= LaOnda) Projectile.Kill();
                return;
            }

            if (Projectile.ai[0] == 2f)              // FASE 2 — EL BRILLO: el sol se enciende
            {
                Projectile.velocity *= 0.9f;
                Iluminar(0.8f + reloj / Brilla * 0.8f);
                if (Main.rand.NextBool(3)) Brasas(1, 1.6f);
                if (reloj >= Brilla) Estallar();
                return;
            }

            if (Projectile.ai[0] == 1f)              // FASE 1 — EL CIERRE: las ventanas se pegan al sol
            {
                Projectile.velocity *= 0.86f;
                float cierre = Efectos.Curvas.Evaluar(CurvaDeEfecto.Seno, SentidoCurva.Entrada,
                    MathHelper.Clamp(reloj / SeCierra, 0f, 1f));
                Projectile.ai[2] = cierre;
                Iluminar(0.5f + cierre * 0.4f);
                if (reloj >= SeCierra)
                {
                    Projectile.ai[0] = 2f;
                    Projectile.ai[1] = 0f;
                    Terraria.Audio.SoundEngine.PlaySound(SonidoDe("DodecaedroSolar_Enciende", -0.1f), Projectile.Center);
                }
                return;
            }

            // FASE 0 — LA DERIVA: orbita a su víctima, o va a su aire
            NPC victima = VictimaViva();
            if (victima != null && _impactos < GolpesMaximos)
            {
                Vector2 ancla = victima.Center + ElOrbe(reloj);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, (ancla - Projectile.Center) * 0.12f, 0.25f);
                if (Projectile.velocity.Length() > 6f) Projectile.velocity = Projectile.velocity.SafeNormalize(ancla - Projectile.Center) * 6f;
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
            else
            {
                float vaiven = MathF.Sin(reloj * RitmoDelRumbo) * VaivenDelRumbo;
                Projectile.velocity = Projectile.velocity.RotatedBy(vaiven);
                if (Projectile.velocity.Length() < 2.2f)
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 2.2f;
                Projectile.rotation += vaiven;
            }
            Iluminar(0.55f);
            if (Main.rand.NextBool(6)) Brasas(1, 0.7f);
            HerirPorRoce(victima);
            if (reloj >= LaDeriva) Cerrar();
        }

        /// <summary>El orbitar alrededor de la víctima entre golpe y golpe.</summary>
        private Vector2 ElOrbe(float reloj)
            => new Vector2(MathF.Sin(reloj * 0.35f), MathF.Cos(reloj * 0.28f)) * 6f;

        private NPC VictimaViva()
        {
            if (_victima < 0 || _victima >= Main.maxNPCs) return null;
            NPC n = Main.npc[_victima];
            if (!EsHerible(n)) { _victima = -1; return null; }
            return n;
        }

        /// <summary>
        /// EL ROCE: la caja del proyectil más el margen, contra todo lo herible.
        /// Si la víctima marcada está entre los tocados, la prefiere; si no,
        /// al más cercano. Cada uno solo recibe un golpe nuevo tras su espera
        /// de 22 ticks.
        /// </summary>
        private void HerirPorRoce(NPC victima)
        {
            Rectangle roce = new Rectangle((int)(Projectile.Center.X - Projectile.width / 2 - MargenDeRoce),
                (int)(Projectile.Center.Y - Projectile.height / 2 - MargenDeRoce),
                Projectile.width + (int)(MargenDeRoce * 2), Projectile.height + (int)(MargenDeRoce * 2));
            int ahora = (int)_edad;
            NPC blanco = null;
            float mejor = float.MaxValue;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (!EsHerible(n) || !n.Hitbox.Intersects(roce)) continue;
                if (_espera.TryGetValue(n.whoAmI, out int cuando) && ahora - cuando < EntreGolpes) continue;
                if (victima != null && n.whoAmI == victima.whoAmI) { blanco = n; break; }
                float distancia = Vector2.DistanceSquared(n.Center, Projectile.Center);
                if (distancia < mejor) { mejor = distancia; blanco = n; }
            }
            if (blanco == null) return;

            Golpear(blanco, Projectile.damage, Projectile.knockBack, Projectile.Center);
            _impactos++;
            _espera[blanco.whoAmI] = ahora;
            _victima = blanco.whoAmI;
            Projectile.velocity *= 0.35f;
            Brasas(6, 1.2f);
            Terraria.Audio.SoundEngine.PlaySound(SonidoDe("DodecaedroSolar_Golpe", 0.15f), Projectile.Center);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
            if (_impactos >= GolpesMaximos) Cerrar();
        }

        public override void OnKill(int timeLeft)
        {
            Brasas(10, 1f);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.25f, Tinte);
        }

        private void Cerrar()
        {
            if (Projectile.ai[0] != 0f) return;
            Projectile.ai[0] = 1f;
            Projectile.ai[1] = 0f;
            Projectile.ai[2] = 0f;
            Terraria.Audio.SoundEngine.PlaySound(SonidoDe("DodecaedroSolar_Cierre", 0.1f), Projectile.Center);
        }

        /// <summary>
        /// EL ESTALLIDO: golpe de cine, el bombo del sol, 26 ráfagas de brasas,
        /// tres anillos de onda y daño en área (el 30 % del daño, por tres) a
        /// todo enemigo en 240 px. Después pasa a la fase 3: ya no hace daño
        /// ni se mueve, y solo queda la onda mientras se apaga.
        /// </summary>
        private void Estallar()
        {
            LibreriaDeImpactos.GolpeDeCine(Projectile.Center, 1f, ticksCongelar: 4);
            Terraria.Audio.SoundEngine.PlaySound(SonidoDe("DodecaedroSolar_Estalla", -0.15f), Projectile.Center);
            if (!Main.dedServ)
            {
                for (int i = 0; i < 26; i++)
                {
                    Vector2 rumbo = Main.rand.NextVector2Circular(3.2f, 3.2f);
                    Brasas(1, 1.8f, rumbo);
                }
                // los anillos de onda de la casa abren el estallido
                for (int a = 0; a < 3; a++)
                    PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(Projectile.Center, Vector2.Zero,
                        BrasasDelSol[a % BrasasDelSol.Length], 0.5f + a * 0.45f);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                int dano = Math.Max(1, (int)(Projectile.damage * PorCientoDeDano * 3f));
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (!EsHerible(n)) continue;
                    if (Vector2.Distance(n.Center, Projectile.Center) > RadioDelEstallido) continue;
                    Golpear(n, dano, 4f, Projectile.Center);
                }
            }
            Projectile.ai[0] = 3f;
            Projectile.ai[1] = 0f;
            Projectile.velocity = Vector2.Zero;
            Projectile.damage = 0;
            Projectile.timeLeft = 15;
        }

        /// <summary>
        /// EL RASTRO — las brasas del sol: chispas doradas de cuatro puntas
        /// que se quedan en el aire donde el dodecaedro pasa.
        /// </summary>
        private void Brasas(int cantidad, float fuerza, Vector2? rumboFijo = null)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
            {
                Vector2 v = rumboFijo ?? Main.rand.NextVector2Circular(1.4f, 1.4f);
                Vector2 pos = Projectile.Center + Main.rand.NextVector2Circular(26f, 26f);
                Color color = BrasasDelSol[Main.rand.Next(BrasasDelSol.Length)];
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(pos, v * fuerza, color, Main.rand.NextFloat(0.6f, 1.1f));
            }
        }

        /// <summary>La postura del dodecaedro este fotograma, según la fase y el reloj.</summary>
        public PosturaDelDodecaedro PosturaActual()
        {
            return GeometriaDelDodecaedro.Postura(Projectile.ai[0], Projectile.ai[1], _edad, Projectile.ai[2], Projectile.Center);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            PosturaDelDodecaedro p = PosturaActual();
            Vector2 pantalla = Projectile.Center - Main.screenPosition;
            GraphicsDevice gd = Main.graphics.GraphicsDevice;

            // En la fase 3 no hay dodecaedro: solo la onda del estallido.
            if (gd != null && !gd.IsDisposed && Projectile.ai[0] != 3f)
            {
                CargarTexturas();
                if (_escena == null) _escena = new EscenaDelDodecaedro();
                Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
                GeometriaDelDodecaedro.Armar(in p, pantalla, matriz, gd.Viewport.Width, gd.Viewport.Height, _escena);

                // La malla se pinta fuera del lote de sprites de Terraria (con
                // su propio efecto): se cierra el lote, se pinta el dodecaedro
                // y se reabre el lote tal como estaba.
                VFXCore.CerrarLoteSiAbierto();
                TexturasDelDodecaedro texturas = _texturas;
                PintorDelDodecaedro.Dibujar(in p, _escena, in texturas, pantalla,
                    PintorDelDodecaedro.FueraDePantalla(_escena, matriz, gd.Viewport.Width, gd.Viewport.Height));
                VFXCore.ReabrirLoteVanilla();

                // Por la malla el sol ya lleva sus halos; por la vía 2D se añade el resplandor a mano.
                if (!PintorDelDodecaedro.UsoLaMalla && texturas.Brillo != null && !texturas.Brillo.IsDisposed)
                {
                    Texture2D brillo = texturas.Brillo;
                    float lado = p.Radio * (4.6f + p.Cierre * 2f + p.Brillo * 4f);
                    VFXCore.AbrirAdditive();
                    Main.spriteBatch.Draw(brillo, pantalla, null, VFXCore.TintAlfa(GeometriaDelDodecaedro.SolAmbar, 0.5f + p.Brillo * 0.4f), 0f,
                        new Vector2(brillo.Width, brillo.Height) * 0.5f, lado / brillo.Width, SpriteEffects.None, 0f);
                    VFXCore.RestaurarLoteVanilla();
                }
            }

            DibujarOnda(pantalla);
            return false;
        }

        private void CargarTexturas()
        {
            // Completas() mira las cinco texturas de la malla; el disco y el píxel van aparte.
            if (!_texturas.Completas() || _texturas.Disco == null || _texturas.Disco.IsDisposed || _texturas.Pixel == null)
            {
                // Tres intentos por sesión: si falta un archivo, que no lo
                // intente (ni lo escriba en el registro) en cada fotograma.
                if (_intentosDeCarga >= 3) return;
                _intentosDeCarga++;
                try
                {
                    _texturas.Espacio = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/EspacioDodecaedro",
                        AssetRequestMode.ImmediateLoad).Value;
                    _texturas.Estrellas = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/EstrellasDodecaedro",
                        AssetRequestMode.ImmediateLoad).Value;
                    _texturas.Arista = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/AristaDodecaedro",
                        AssetRequestMode.ImmediateLoad).Value;
                    _texturas.Sol = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/SuperficieDodecaedro",
                        AssetRequestMode.ImmediateLoad).Value;
                    _texturas.Pixel = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/PixelDorado",
                        AssetRequestMode.ImmediateLoad).Value;
                }
                catch (Exception ex)
                {
                    // Sin ImmediateLoad este fallo era mudo (quedaba el marcador
                    // de 1x1); ahora se ve y no tira el juego.
                    RegistroSistema.Fallo("DodecaedroSolarProyectil: no se pudieron cargar las texturas del dodecaedro", ex);
                    _texturas = default;
                    return;
                }
                _texturas.Disco = TextureAssets.Projectile[Projectile.type].Value;
                _texturas.Brillo = VFXCore.SoftGlow;
            }
        }

        /// <summary>LA ONDA DEL ESTALLIDO: dos aros y un resplandor que se abren y se apagan.</summary>
        private void DibujarOnda(Vector2 pantalla)
        {
            if (Projectile.ai[0] != 3f) return;
            float t = MathHelper.Clamp(Projectile.ai[1] / LaOnda, 0f, 1f);
            float avance = 1f - (1f - t) * (1f - t);           // sale rápido, frena al final
            float radio = MathHelper.Lerp(24f, RadioDelEstallido, avance);
            float resto = 1f - t;
            VFXCore.AbrirAdditive();
            VFXCore.RingQuad(pantalla, radio, 0f, VFXCore.TintAlfa(GeometriaDelDodecaedro.SolBlanco, resto * 0.9f));
            VFXCore.RingQuad(pantalla, radio * 0.8f, 0.35f, VFXCore.TintAlfa(Tinte, resto * 0.6f));
            Texture2D brillo = VFXCore.SoftGlow;
            if (brillo != null && !brillo.IsDisposed)
            {
                Main.spriteBatch.Draw(brillo, pantalla, null, VFXCore.TintAlfa(Tinte, resto * 0.9f), 0f,
                    new Vector2(brillo.Width, brillo.Height) * 0.5f, radio * 3f / brillo.Width, SpriteEffects.None, 0f);
            }
            VFXCore.RestaurarLoteVanilla();
        }
    }
}
