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
    /// MetronomoTardioProyectil — v6.223, rehecho a fondo en la v6.224 — EL
    /// METRÓNOMO TARDÍO (el Delayed Tardus Metron de Asuka R. Kreutz de Guilty
    /// Gear Strive: el sol BLANCO-AZUL-MORADO (v6.229, la carta: «que sea uno
    /// blanco, azul, morado»), con su pulso y su luz, encerrado en un CUBO de
    /// seis caras separadas que enseñan el espacio; las caras se cierran, el
    /// sol se enciende y estalla).
    ///
    /// v6.224 — LA LETRA: «el ataque metronomo tardio esta mal no se parece en
    /// nada a lo que se supone que deberia ser ademas el proyectil es muy
    /// pequeño, y ademas tampoco forma un cubo». El cubo viejo era un abanico de
    /// hexágonos planos de 30 px. EL CUBO NUEVO ES DE VERDAD, EN 3D:
    /// · GeometriaDelCuboTardio hace la matemática: seis caras cuadradas de
    ///   46 px de lado (el cubo entero ≈ 170 px, CUATRO veces el jugador) en
    ///   las seis direcciones de un cubo, miradas por una cámara inclinada a
    ///   240 px con perspectiva real: se acercan y crecen, se alejan y
    ///   empequeñecen, y giran siguiendo el compás.
    /// · RenderizadorDelCuboTardio lo pinta: con una malla de vértices (las
    ///   caras y la ESFERA solar indexada, con su superficie girando) a través
    ///   de un BasicEffect; si el equipo la rechaza, la misma escena por
    ///   SpriteBatch.
    /// · Cada cara es una VENTANA al espacio: nebulosa y estrellas con paralaje
    ///   (el paisaje se desplaza según por dónde viaja el proyectil), con su
    ///   tinte multicolor y su marco; el sol del centro late con el compás.
    /// Sin librerías ni referencias externas: la geometría, la cámara y la
    /// esfera están escritas aquí mismo (la decisión de la casa).
    ///
    /// FASES (ai[0]): 0 LA DERIVA (145 t; hasta 3 golpes, uno cada 22 t) ·
    /// 1 EL CIERRE (30 t) · 2 EL BRILLO (18 t) · 3 EL ESTALLIDO (onda de 14 t
    /// y daño en área de 240 px). ai[1] es el reloj de la fase, ai[2] el
    /// avance del cierre y ai[3] la edad total (alimenta la deriva del
    /// paralaje). La vía del daño sigue siendo el golpe manual de la casa (SP
    /// y servidor); el conducto vanilla queda apagado (CanHitNPC false).
    /// </summary>
    public class MetronomoTardioProyectil : ProyectilDeLaLibreria
    {
        public const int Deriva = 145;
        public const int Cierra = 30;
        public const int Brilla = 18;
        public const int Onda = 14;

        /// <summary>v6.229 — la carta: «el proyectil es muy pequeño,
        /// deberías hacerlo al menos un 50 % más grande». El radio del
        /// estallido creció con el cubo (era 160): la onda vuelve a medir más
        /// que el cubo cerrado.</summary>
        public const int RadioDelEstallido = 240;
        public const float DanoDelEstallido = 0.3f;
        public const int CadaCuantoGolpea = 22;
        public const int GolpesMaximos = 3;

        /// <summary>El roce alcanza 18 px más allá de la caja del proyectil (las caras sobresalen de la caja: el cubo creció un 50 % en la v6.229 y el margen con él).</summary>
        public const float MargenDeRoce = 18f;

        public const float RitmoDelCompas = 0.055f;
        public const float VaivenDelCompas = 0.016f;

        /// <summary>EL LADO DE LA CAJA: v6.229 — 144 px (era 96): el cubo
        /// creció un 50 % con sus caras (las caras pasan de 70 a 105 px y el
        /// sol de 68 a 102 de diámetro) y su caja de choque con él.</summary>
        public const int LadoDeLaCaja = 144;

        /// <summary>El compás del cubo (el péndulo de sus paneles y el giro de su sol), abierto aquí para las pruebas de la casa.</summary>
        public const float RitmoDelPendulo = 0.035f;
        public const float VaivenDelPendulo = 0.454f;
        public const float GiroDelSol = 0.05f;

        /// <summary>v6.229 — LOS COLORES DEL SOL BLANCO-AZUL-MORADO (la
        /// carta: «que sea uno blanco, azul, morado»). Las runas del rastro y
        /// el estallido los mezclan.</summary>
        private static readonly Color[] RunasDelSol = new Color[]
        {
            new Color(255, 255, 255), new Color(170, 205, 255), new Color(190, 130, 255), new Color(150, 190, 255),
        };

        private int _golpes;
        private int _presa = -1;
        /// <summary>v6.224 — LA EDAD TOTAL en un campo de la instancia: la
        /// versión anterior la llevaba en ai[3], una ranura que este tML NO
        /// TIENE (Projectile.ai solo trae 3) — la AI reventaba con
        /// IndexOutOfRange en su primer tick y la esfera moría al nacer sin
        /// golpear, cerrar ni estallar jamás.</summary>
        private float _edad;
        private readonly Dictionary<int, int> _enfriamiento = new Dictionary<int, int>();

        private static EscenaDelCuboTardio _escena;
        private static TexturasDelCuboTardio _texturas;
        private static int _intentosDeCarga;

        public int Golpes => _golpes;
        public int Presa => _presa;

        protected override Color Tinte => new Color(185, 175, 255);

        /// <summary>v6.227 — ¿Ya se pueden pintar las texturas del cubo? Las
        /// cinco de la malla 3D y, además, el disco de la vía 2D. Lo consulta
        /// SondaDelCuboTardio para no medir antes de que haya algo que medir.</summary>
        public static bool TexturasListas()
        {
            return _texturas.Completas() && _texturas.Disco != null;
        }

        /// <summary>v6.227 — Las texturas del cubo tal como las carga el
        /// proyectil (la sonda las pinta en un lienzo aparte).</summary>
        public static TexturasDelCuboTardio TexturasDelCubo()
        {
            return _texturas;
        }

        /// <summary>La deriva del paralaje: dónde ha viajado el proyectil tras «tick» compases. La consulta también el arma para la vista previa.</summary>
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

        public static bool EsHerible(NPC n)
            => n != null && n.active && n.chaseable && !n.immortal && !n.dontTakeDamage
               && !n.friendly && n.lifeMax > 0;

        public override void SetDefaults()
        {
            Projectile.width = LadoDeLaCaja;          // LA CAJA: el cubo entero
            Projectile.height = LadoDeLaCaja;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Deriva + Cierra + Brilla + 40;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
        }

        public override bool? CanHitNPC(NPC target) => false;

        public override void AI()
        {
            float reloj = ++Projectile.ai[1];
            _edad += 1f;                       // LA EDAD: total de ticks, para la deriva del paralaje (campo propio: ai[3] no existe en este tML)

            if (Projectile.ai[0] == 3f)              // FASE 3 — LA ONDA DEL ESTALLIDO: se apaga y muere
            {
                Projectile.velocity *= 0.8f;
                Iluminar(1.6f * (1f - reloj / 15f));
                if (reloj >= Onda) Projectile.Kill();
                return;
            }

            if (Projectile.ai[0] == 2f)              // FASE 2 — EL BRILLO: el sol se enciende
            {
                Projectile.velocity *= 0.9f;
                Iluminar(0.8f + reloj / Brilla * 0.8f);
                if (Main.rand.NextBool(3)) Runas(1, 1.6f);
                if (reloj >= Brilla) Estallar();
                return;
            }

            if (Projectile.ai[0] == 1f)              // FASE 1 — EL CIERRE: las caras se pegan al sol
            {
                Projectile.velocity *= 0.86f;
                float cierre = Efectos.Curvas.Evaluar(CurvaDeEfecto.Seno, SentidoCurva.Entrada,
                    MathHelper.Clamp(reloj / Cierra, 0f, 1f));
                Projectile.ai[2] = cierre;
                Iluminar(0.5f + cierre * 0.4f);
                if (reloj >= Cierra)
                {
                    Projectile.ai[0] = 2f;
                    Projectile.ai[1] = 0f;
                    Terraria.Audio.SoundEngine.PlaySound(SonidoDe("MetronomoTardio_Enciende", -0.1f), Projectile.Center);
                }
                return;
            }

            // FASE 0 — LA DERIVA: persigue a su presa con un lateo de reloj, o va a su aire
            NPC presa = PresaViva();
            if (presa != null && _golpes < GolpesMaximos)
            {
                Vector2 ancla = presa.Center + Lateo(reloj);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, (ancla - Projectile.Center) * 0.12f, 0.25f);
                if (Projectile.velocity.Length() > 6f) Projectile.velocity = Projectile.velocity.SafeNormalize(ancla - Projectile.Center) * 6f;
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
            else
            {
                float compas = MathF.Sin(reloj * RitmoDelCompas) * VaivenDelCompas;
                Projectile.velocity = Projectile.velocity.RotatedBy(compas);
                if (Projectile.velocity.Length() < 2.2f)
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 2.2f;
                Projectile.rotation += compas;
            }
            Iluminar(0.55f);
            if (Main.rand.NextBool(6)) Runas(1, 0.7f);
            HerirPorRoce(presa);
            if (reloj >= Deriva) Cerrar();
        }

        /// <summary>La postura del cubo este fotograma, según la fase y el reloj (la llena la geometría).</summary>
        public PosturaDelCuboTardio PosturaActual()
        {
            return GeometriaDelCuboTardio.Postura(Projectile.ai[0], Projectile.ai[1], _edad, Projectile.ai[2], Projectile.Center);
        }

        private NPC PresaViva()
        {
            if (_presa < 0 || _presa >= Main.maxNPCs) return null;
            NPC n = Main.npc[_presa];
            if (!EsHerible(n)) { _presa = -1; return null; }
            return n;
        }

        private static Vector2 Lateo(float reloj)
        {
            float angulo = reloj * (MathHelper.TwoPi / (CadaCuantoGolpea * 2));
            return new Vector2(MathF.Cos(angulo), MathF.Sin(angulo)) * 6f;
        }

        private void HerirPorRoce(NPC presa)
        {
            if (_golpes >= GolpesMaximos || Main.netMode == NetmodeID.MultiplayerClient) return;
            Rectangle roce = new Rectangle(
                (int)Projectile.Center.X - Projectile.width / 2 - (int)MargenDeRoce,
                (int)Projectile.Center.Y - Projectile.height / 2 - (int)MargenDeRoce,
                Projectile.width + (int)MargenDeRoce * 2, Projectile.height + (int)MargenDeRoce * 2);
            int ahora = (int)Main.GameUpdateCount;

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
                if (presa != null && n.whoAmI == presa.whoAmI) { blanco = n; break; }
                float distancia = Vector2.DistanceSquared(n.Center, Projectile.Center);
                if (distancia < mejor) { mejor = distancia; blanco = n; }
            }
            if (blanco == null) return;

            Golpear(blanco, Projectile.damage, Projectile.knockBack, Projectile.Center);
            _golpes++;
            _enfriamiento[blanco.whoAmI] = ahora;
            _presa = blanco.whoAmI;
            Projectile.velocity *= 0.35f;
            Runas(6, 1.2f);
            Terraria.Audio.SoundEngine.PlaySound(SonidoDe("MetronomoTardio_Golpe", 0.15f), Projectile.Center);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
            if (_golpes >= GolpesMaximos) Cerrar();
        }

        public override void OnKill(int timeLeft)
        {
            Runas(10, 1f);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.25f, Tinte);
        }

        private void Cerrar()
        {
            if (Projectile.ai[0] != 0f) return;
            Projectile.ai[0] = 1f;
            Projectile.ai[1] = 0f;
            Projectile.ai[2] = 0f;
            Terraria.Audio.SoundEngine.PlaySound(SonidoDe("MetronomoTardio_Cierre", 0.1f), Projectile.Center);
        }

        /// <summary>
        /// EL ESTALLIDO: golpe de cine, campana grave del sol, 26 ráfagas de
        /// runas, tres anillos de onda y daño en área (el 30 % del daño, por
        /// tres) a todo enemigo en 240 px. Después pasa a la fase 3: ya no
        /// hace daño ni se mueve, y solo queda la onda mientras se apaga.
        /// </summary>
        private void Estallar()
        {
            LibreriaDeImpactos.GolpeDeCine(Projectile.Center, 1f, ticksCongelar: 4);
            Terraria.Audio.SoundEngine.PlaySound(SonidoDe("MetronomoTardio_Estalla", -0.15f), Projectile.Center);
            if (!Main.dedServ)
            {
                for (int i = 0; i < 26; i++)
                {
                    Vector2 rumbo = Main.rand.NextVector2Circular(3.2f, 3.2f);
                    Runas(1, 1.8f, rumbo);
                }
                // v6.229 — los anillos de onda de la casa abren el estallido.
                for (int a = 0; a < 3; a++)
                    PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(Projectile.Center, Vector2.Zero,
                        RunasDelSol[a % RunasDelSol.Length], 0.5f + a * 0.45f);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                int dano = Math.Max(1, (int)(Projectile.damage * DanoDelEstallido * 3f));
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
        /// EL RASTRO DEL CUBO — v6.229, la carta: «el rastro que deja de polvo
        /// está mal, debería usar runas como polvo, al menos 3 diferentes».
        /// Cuatro glifos de la casa, cada uno con su gesto: la runa menor
        /// (deriva en espiral), la del círculo (late), la doble (cae
        /// meciéndose) y la chispa rúnica (vuela recta), teñidos con el
        /// blanco-azul-morado del sol nuevo.
        /// </summary>
        private void Runas(int cantidad, float fuerza, Vector2? rumboFijo = null)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
            {
                Vector2 v = rumboFijo ?? Main.rand.NextVector2Circular(1.4f, 1.4f);
                Vector2 pos = Projectile.Center + Main.rand.NextVector2Circular(26f, 26f);
                Color color = RunasDelSol[Main.rand.Next(RunasDelSol.Length)];
                float escala = Main.rand.NextFloat(0.6f, 1.1f);
                switch (Main.rand.Next(4))
                {
                    case 0: PolvoDeLaLibreria.Soltar<PolvoRunaMenor>(pos, v * fuerza, color, escala); break;
                    case 1: PolvoDeLaLibreria.Soltar<PolvoRunaCirculo>(pos, v * fuerza, color, escala); break;
                    case 2: PolvoDeLaLibreria.Soltar<PolvoRunaDoble>(pos, v * fuerza, color, escala); break;
                    default: PolvoDeLaLibreria.Soltar<PolvoChispaRunica>(pos, v * fuerza, color, escala); break;
                }
            }
        }

        /// <summary>
        /// Las texturas del cubo se piden una vez por sesión de juego (y otra si
        /// el juego recargó los recursos y las viejas quedaron descartadas).
        /// El disco es el PNG del proyectil; el resplandor es el de la casa.
        /// Se piden en modo ImmediateLoad: el Request espera a que la textura
        /// esté cargada antes de devolverla. NO sirve AsyncLoad aquí: con ese
        /// modo .Value entrega, hasta que la carga de segundo plano termina,
        /// el marcador TRANSPARENTE de 1x1 de ReLogic.Content&lt;T&gt;.Value, y
        /// el cubo se quedaba sin caras (solo se veía el resplandor). Así
        /// pasó en la v6.226 y en la v6.227: «texturas=1x1/1x1/1x1/1x1».
        /// </summary>
        private void CargarTexturas()
        {
            // Completas() mira las cinco texturas de la malla; el disco va aparte.
            if (!_texturas.Completas() || _texturas.Disco == null || _texturas.Disco.IsDisposed)
            {
                // Tres intentos por sesión: si falta un archivo, que no lo
                // intente (ni lo escriba en el registro) en cada fotograma.
                if (_intentosDeCarga >= 3) return;
                _intentosDeCarga++;
                try
                {
                    _texturas.Espacio = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/EspacioTardio",
                        AssetRequestMode.ImmediateLoad).Value;
                    _texturas.Estrellas = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/EstrellasTardias",
                        AssetRequestMode.ImmediateLoad).Value;
                    _texturas.Marco = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/MarcoTardio",
                        AssetRequestMode.ImmediateLoad).Value;
                    _texturas.Sol = ModContent.Request<Texture2D>("AethonMod/Content/Projectiles/Libreria/SuperficieSolarTardia",
                        AssetRequestMode.ImmediateLoad).Value;
                }
                catch (Exception ex)
                {
                    // Sin ImmediateLoad este fallo era mudo (quedaba el marcador de 1x1);
                    // ahora se ve y no tira el juego: el cubo no se dibuja.
                    RegistroSistema.Fallo("MetronomoTardioProyectil: no se pudieron cargar las texturas del cubo", ex);
                    _texturas = default;
                    return;
                }
                _texturas.Disco = TextureAssets.Projectile[Projectile.type].Value;
                _texturas.Brillo = VFXCore.SoftGlow;
            }
        }

        /// <summary>v6.229 — el sonido del metrónomo por su nombre: los .wav
        /// de la casa (los sintetizó tools/gen_sonidos_metronomo_v6229.py).
        /// Una instancia a la vez: si hay varios cubos, el compás no ensucia.</summary>
        private static Terraria.Audio.SoundStyle SonidoDe(string nombre, float tono = 0f)
            => new Terraria.Audio.SoundStyle("AethonMod/Content/Sounds/" + nombre, Terraria.Audio.SoundType.Sound)
            {
                Pitch = tono,
                MaxInstances = 1,
            };

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            PosturaDelCuboTardio p = PosturaActual();
            Vector2 pantalla = Projectile.Center - Main.screenPosition;
            GraphicsDevice gd = Main.graphics.GraphicsDevice;

            // En la fase 3 no hay cubo: solo la onda del estallido.
            if (gd != null && !gd.IsDisposed && Projectile.ai[0] != 3f)
            {
                CargarTexturas();
                if (_escena == null) _escena = new EscenaDelCuboTardio();
                Matrix matriz = Main.GameViewMatrix.TransformationMatrix;
                int ancho = gd.Viewport.Width;
                GeometriaDelCuboTardio.Armar(in p, pantalla, matriz, ancho, gd.Viewport.Height, _escena);

                // La malla se pinta fuera del lote de sprites de Terraria (con su propio efecto):
                // se cierra el lote, se pinta el cubo y se reabre el lote tal como estaba.
                VFXCore.CerrarLoteSiAbierto();
                TexturasDelCuboTardio texturas = _texturas;
                RenderizadorDelCuboTardio.Dibujar(in p, _escena, in texturas, pantalla,
                    RenderizadorDelCuboTardio.FueraDePantalla(_escena, matriz, gd.Viewport.Width, gd.Viewport.Height));
                VFXCore.ReabrirLoteVanilla();

                // Por la malla el sol ya lleva sus halos; por la vía 2D se añade el resplandor a mano.
                if (!RenderizadorDelCuboTardio.UsoLaMalla && texturas.Brillo != null && !texturas.Brillo.IsDisposed)
                {
                    Texture2D brillo = texturas.Brillo;
                    float lado = p.Radio * (4.6f + p.Cierre * 2f + p.Brillo * 4f);
                    VFXCore.AbrirAdditive();
                    Main.spriteBatch.Draw(brillo, pantalla, null,
                        VFXCore.TintAlfa(GeometriaDelCuboTardio.SolMorado, 0.5f + p.Brillo * 0.4f), 0f,
                        new Vector2(brillo.Width, brillo.Height) * 0.5f,
                        lado / brillo.Width, SpriteEffects.None, 0f);
                    VFXCore.RestaurarLoteVanilla();
                }
            }
            DibujarOnda(pantalla);
            return false;
        }

        /// <summary>LA ONDA DEL ESTALLIDO: dos anillos que se abren de 24 a 160 px y un destello, todo aditivo, desvaneciéndose en 14 ticks.</summary>
        private void DibujarOnda(Vector2 pantalla)
        {
            if (Projectile.ai[0] != 3f) return;
            float t = MathHelper.Clamp(Projectile.ai[1] / Onda, 0f, 1f);
            float avance = 1f - (1f - t) * (1f - t);           // sale rápido, frena al final
            float radio = MathHelper.Lerp(24f, RadioDelEstallido, avance);
            float resto = 1f - t;
            VFXCore.AbrirAdditive();
            VFXCore.RingQuad(pantalla, radio, 0f, VFXCore.TintAlfa(GeometriaDelCuboTardio.SolBlanco, resto * 0.9f));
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
