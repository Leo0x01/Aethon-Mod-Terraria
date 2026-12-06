// ============================================================================
//  ArmasSForja.cs — v6.205 — LAS TRECE ARMAS DE LA GALERÍA PIXELFX.
//
//  LA CARTA: «usando la nueva SForja crea un nuevo proyectil para el arma
//  Sol Coronado (un sol con corona solar); crea una nueva arma que lance
//  rayos de energía (un rayo corto que viaja a gran velocidad y al chocar
//  explota en una explosión de energía); crea otra arma: una bola de
//  energía con un centro brillante que expulsa arcos eléctricos con una
//  esfera que los contiene; y 10 armas más investigando ataques de magos
//  de animes, ángeles y ataques divinos».
//
//  TODO el arte nace de LA SFORJA con la galería pixelfx (tools/
//  armas_sforja_v6205.py): cada arma tiene SU tira (Content/Effects/
//  ArmasSForja/<Arma>.png) + SU máscara de glow (<Arma>_Glow.png) + SU
//  manifiesto (tools/armas_sforja_v6205.json: frames · fps · pivote) —
//  los 244 efectos de patch-gg/pixelfx vestidos con LAS PALETAS DE LA
//  CASA (oro · hielo · vacío · bruma · fuego · carmín).
//
//  LA CLASE BASE: ProyectilSForja dibuja la tira con Main.projFrames,
//  sincroniza el frame por el reloj del proyectil (ai[0]), añade el GLOW
//  a brillo completo (la convención tML: <Nombre>_Glow.png) y la LUZ de
//  mundo del color del arma. Cada arma declara SU comportamiento en AI().
// ============================================================================

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.ArmasSForja
{
    // ════════════════════════════════════════════════════════════════
    //  LA BASE — la tira SForja + el Glow + la luz, todo por manifiesto
    // ════════════════════════════════════════════════════════════════
    public abstract class ProyectilSForja : ModProjectile
    {
        /// <summary>El nombre del asset (sin extensión): la tira y el Glow.</summary>
        protected abstract string Asset { get; }
        /// <summary>Los frames de la tira (Main.projFrames[Type] = esto).</summary>
        protected abstract int Frames { get; }
        /// <summary>El fps del manifiesto (la velocidad de la animación).</summary>
        protected virtual int Fps => 30;
        /// <summary>La luz de mundo que deja (por segundo de frame).</summary>
        protected virtual Vector3 LuzMundo => new Vector3(0.7f, 0.5f, 0.9f);
        /// <summary>El multiplicador de escala del dibujo (1 = tamaño nativo pixelfx).</summary>
        protected virtual float Escala => 1f;

        public override string Texture => RaizArmas + Asset;
        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = Frames;
            // v6.209 — las hojas se piden AQUÍ, en diferido: la pantalla de
            // carga las trae y el primer disparo no se queda esperando.
            if (!Main.dedServ) Libro(Asset, Frames);
        }

        // ════════════════════════════════════════════════════════════════
        //  v6.209 — EL LIBRO DE HOJAS (el arreglo del client.log)
        //
        //  Las tiras de más de 8192 px de alto viajan REBANADAS en hojas
        //  (tools/assets_v6209.py): la hoja 0 conserva el nombre de siempre
        //  (<Asset>.png — el que tML carga solo por Texture; si faltara, el
        //  mod entero dejaría de cargarse) y las demás son <Asset>_1.png,
        //  <Asset>_2.png… (el glow igual: <Asset>_Glow.png, _Glow_1.png…).
        //  Antes llegaban a 39120 px de alto y la GPU las rechazaba
        //  («Texture2D creation failed 0x80070057», 45 excepciones).
        //
        //  Todas las hojas menos la última van LLENAS (POR_HOJA frames) y el
        //  número de hojas es el mínimo que cabe en 8192 px, así que
        //  POR_HOJA = techo(frames / nº de hojas) se deduce sin tabla alguna.
        //  Los frames NO son cuadrados (300×240, 192×232…): el alto de un
        //  frame sale de la hoja 0, nunca del ancho.
        // ════════════════════════════════════════════════════════════════
        private const string RaizArmas = "AethonMod/Content/Effects/ArmasSForja/";
        private static readonly Dictionary<string, Hojas> _libros = new Dictionary<string, Hojas>();

        /// <summary>Las hojas de un asset: la tira y su glow, frame a frame.</summary>
        private sealed class Hojas
        {
            public Asset<Texture2D>[] Tira = Array.Empty<Asset<Texture2D>>();
            public Asset<Texture2D>[] Glow = Array.Empty<Asset<Texture2D>>();
            /// <summary>Los frames que trae cada hoja llena.</summary>
            public int PorHoja;
        }

        /// <summary>El libro del asset, pedido UNA sola vez por nombre.</summary>
        private static Hojas Libro(string asset, int frames)
        {
            lock (_libros)
            {
                if (_libros.TryGetValue(asset, out var ya)) return ya;
                var tira = new List<Asset<Texture2D>> { ModContent.Request<Texture2D>(RaizArmas + asset) };
                var glow = new List<Asset<Texture2D>>();
                if (ModContent.RequestIfExists<Texture2D>(RaizArmas + asset + "_Glow", out var g0))
                    glow.Add(g0);
                for (int i = 1; i < 64; i++)
                {
                    bool hayTira = ModContent.RequestIfExists<Texture2D>(RaizArmas + asset + "_" + i, out var ti);
                    if (!hayTira) break;
                    tira.Add(ti);
                    // el glow acompaña a la tira hoja a hoja (si falta, se dibuja sin él)
                    if (glow.Count == i && ModContent.RequestIfExists<Texture2D>(RaizArmas + asset + "_Glow_" + i, out var gi))
                        glow.Add(gi);
                }
                if (glow.Count != tira.Count) glow.Clear();
                var libro = new Hojas
                {
                    Tira = tira.ToArray(),
                    Glow = glow.ToArray(),
                    PorHoja = (Math.Max(1, frames) + tira.Count - 1) / tira.Count
                };
                _libros[asset] = libro;
                return libro;
            }
        }

        /// <summary>El libro vive en un campo estático: se suelta con el mod (el barrendero de AethonMod.Unload no alcanza a esta clase anidada).</summary>
        public override void Unload()
        {
            lock (_libros) _libros.Clear();
        }

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.tileCollide = false;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = 600;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        /// <summary>EL RELOJ: ai[0] avanza y el frame nace de él (determinista).</summary>
        protected float Reloj
        {
            get => Projectile.ai[0];
        }

        protected int FrameActual => (int)(Projectile.ai[0] * Fps / 60f) % Math.Max(1, Frames);

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            try
            {
                var libro = Libro(Asset, Frames);
                Texture2D hoja0 = libro.Tira.Length > 0 ? libro.Tira[0].Value : null;
                if (hoja0 == null) return false;
                int frames = Math.Max(1, Frames);
                int frame = FrameActual;
                // EL ALTO DE UN FRAME: de las hojas de verdad. Si la cuenta no
                // cuadra (una tira vieja de una sola pieza), la regla de antes.
                int porHoja = libro.PorHoja;
                if (porHoja < 1 || hoja0.Height % porHoja != 0) porHoja = frames;
                int alto = hoja0.Height / porHoja;
                int idx = Math.Min(frame / porHoja, libro.Tira.Length - 1);
                int enHoja = frame - idx * porHoja;
                var tira = libro.Tira[idx].Value;
                if (alto < 1 || enHoja * alto + alto > tira.Height) return false;
                var src = new Rectangle(0, enHoja * alto, tira.Width, alto);
                var pos = Projectile.Center - Main.screenPosition;
                // EL CENTRO: el pivote del manifiesto (tML dibuja desde el centro del frame)
                var origen = new Vector2(tira.Width * 0.5f, alto * 0.5f);
                float rot = Projectile.velocity.LengthSquared() > 0.04f
                    ? Projectile.velocity.ToRotation() : 0f;
                Main.spriteBatch.Draw(tira, pos, src, Color.White, rot, origen, Escala,
                    SpriteEffects.None, 0f);
                // EL GLOW: la misma hoja y el mismo frame, a BRILLO COMPLETO
                if (libro.Glow.Length == libro.Tira.Length)
                {
                    var g = libro.Glow[idx].Value;
                    if (enHoja * alto + alto <= g.Height)
                    {
                        var gsrc = new Rectangle(0, enHoja * alto, g.Width, alto);
                        Main.spriteBatch.Draw(g, pos, gsrc, Color.White, rot,
                            new Vector2(g.Width * 0.5f, alto * 0.5f), Escala,
                            SpriteEffects.None, 0f);
                    }
                }
            }
            catch { /* la tira jamás tira abajo el juego */ }
            return false;
        }

        public override void PostDraw(Color lightColor)
        {
            if (Main.dedServ) return;
            Lighting.AddLight(Projectile.Center, LuzMundo);
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  1 · EL SOL CORONADO (el proyectil nuevo del arma de la casa — la
    //  carta: «un sol correcto con corona solar y todo eso»): holy/
    //  sunburst en ORO. Flota DONDE se dispara (el arma lo clava en la
    //  mira), daña en aura mientras vive y su corona gira sola.
    // ════════════════════════════════════════════════════════════════
    public class SolCoronadoSForjaProjectile : ProyectilSForja
    {
        protected override string Asset => "SolCoronado";
        protected override int Frames => 120;
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.75f, 0.35f);
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 44; Projectile.height = 44;
            Projectile.timeLeft = 300;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Projectile.velocity *= 0.90f;   // se clava donde nace
            if (Projectile.ai[0] > 20f && Projectile.ai[0] % 6f == 0f)
            {
                // EL ALIENTO DEL SOL: chispas doradas alrededor
                int d = Dust.NewDust(Projectile.Center + new Vector2(-40f, -40f), 80, 80,
                    DustID.SolarFlare, 0f, -1.2f, 120, default, 1.1f);
                Main.dust[d].noGravity = true;
            }
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  2 · EL RAYO VELOZ (la carta: «un rayo corto que viaja a gran
    //  velocidad y al chocar con un enemigo explota en una explosión de
    //  energía»): projectiles/laser-bolt en HIELO. Corto, rapidísimo,
    //  y al golpear deja la ExplosiónRayo (el estallido de la SForja).
    // ════════════════════════════════════════════════════════════════
    public class RayoVelozProjectile : ProyectilSForja
    {
        protected override string Asset => "RayoVeloz";
        protected override int Frames => 15;
        protected override Vector3 LuzMundo => new Vector3(0.4f, 0.7f, 1.0f);
        protected override float Escala => 0.55f;   // el rayo ES corto: 128×32 nativo
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 34; Projectile.height = 14;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 90;
            Projectile.tileCollide = true;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Projectile.rotation = Projectile.velocity.ToRotation();
            // el rastro eléctrico
            if (Main.rand.NextBool(2))
            {
                int d = Dust.NewDust(Projectile.Center - Projectile.velocity * 0.5f, 4, 4,
                    DustID.Electric, 0f, 0f, 100, default, 0.8f);
                Main.dust[d].noGravity = true;
                Main.dust[d].velocity *= 0.3f;
            }
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // LA EXPLOSIÓN DE ENERGÍA (la de la SForja) al chocar
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                    ModContent.ProjectileType<ExplosionRayoProjectile>(), (int)(Projectile.damage * 0.8f),
                    2f, Projectile.owner);
        }
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                    ModContent.ProjectileType<ExplosionRayoProjectile>(), (int)(Projectile.damage * 0.8f),
                    2f, Projectile.owner);
            return true;
        }
    }

    /// <summary>LA EXPLOSIÓN DE ENERGÍA (explosions/small-explosion en hielo): la onda al chocar.</summary>
    public class ExplosionRayoProjectile : ProyectilSForja
    {
        protected override string Asset => "ExplosionRayo";
        protected override int Frames => 163;
        protected override int Fps => 60;        // el estallido es rápido
        protected override Vector3 LuzMundo => new Vector3(0.5f, 0.8f, 1.2f);
        protected override float Escala => 0.75f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 60; Projectile.height = 60;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 163;           // la tira entera, una vez
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 255;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Projectile.velocity = Vector2.Zero;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  3 · LA BOLA DE TORMENTA (la carta: «una bola de energía con un
    //  centro brillante que expulsa arcos eléctricos y a su alrededor
    //  una esfera que contiene esos arcos»): lightning/ball-lightning.
    //  Vuela lenta, ZIGZAGUEA (los arcos tiran del rumbo) y suelta
    //  chispas que saltan a los enemigos cercanos.
    // ════════════════════════════════════════════════════════════════
    public class BolaTormentaProjectile : ProyectilSForja
    {
        protected override string Asset => "BolaTormenta";
        protected override int Frames => 120;
        protected override Vector3 LuzMundo => new Vector3(0.45f, 0.75f, 1.1f);
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 40; Projectile.height = 40;
            Projectile.timeLeft = 420;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            // EL ZIGZAGUEO de los arcos: el rumbo respira ±0,09 rad
            Projectile.velocity = Projectile.velocity.RotatedBy(
                Math.Sin(Projectile.ai[0] * 0.31f) * 0.09f);
            // LOS ARCOS: chispas eléctricas que saltan a los enemigos cercanos
            if (Projectile.ai[0] % 9f == 0f)
            {
                NPC cerca = null; float dist = 260f;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || !n.CanBeChasedBy()) continue;
                    float d = Vector2.Distance(n.Center, Projectile.Center);
                    if (d < dist) { dist = d; cerca = n; }
                }
                if (cerca != null)
                {
                    Vector2 rumbo = (cerca.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                        Projectile.Center, rumbo * 9f,
                        ModContent.ProjectileType<RayoVelozProjectile>(),
                        (int)(Projectile.damage * 0.5f), 1f, Projectile.owner);
                }
            }
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  LAS DIEZ DE LA INVESTIGACIÓN — proyectiles (el comportamiento
    //  vive en su AI; el ARTE es la tira SForja de cada una)
    // ════════════════════════════════════════════════════════════════

    /// <summary>4 · LA ONDA DEL ALBA (el Kamehameha): el haz que perfora en línea.</summary>
    public class OndaDelAlbaProjectile : ProyectilSForja
    {
        protected override string Asset => "OndaDelAlba";
        protected override int Frames => 36;
        protected override Vector3 LuzMundo => new Vector3(0.7f, 0.5f, 1.0f);
        protected override float Escala => 0.8f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 60; Projectile.height = 30;
            Projectile.penetrate = 8; Projectile.timeLeft = 120;
        }
        public override void AI() { Projectile.ai[0] += 1f; Projectile.rotation = Projectile.velocity.ToRotation(); }
    }

    /// <summary>5 · EL CLAMOR DEL SÉPTIMO SELLO (las Trompetas): la montaña ardiente que llueve.</summary>
    public class ClamorSeptimoProjectile : ProyectilSForja
    {
        protected override string Asset => "ClamorSeptimo";
        protected override int Frames => 157;
        protected override int Fps => 60;
        protected override Vector3 LuzMundo => new Vector3(1.1f, 0.55f, 0.2f);
        protected override float Escala => 0.8f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 70; Projectile.height = 70;
            Projectile.timeLeft = 157;
            Projectile.localNPCHitCooldown = 30;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            // EL GRANIZO DE FUEGO: la lluvia de la trompeta
            if (Projectile.ai[0] % 12f == 0f && Projectile.owner == Main.myPlayer)
            {
                Vector2 vel = new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), Main.rand.NextFloat(3f, 7f));
                int d = Dust.NewDust(Projectile.Center - new Vector2(60f, 60f), 120, 120,
                    DustID.Torch, vel.X, vel.Y, 120, default, 1.4f);
                Main.dust[d].noGravity = true;
            }
        }
    }

    /// <summary>6 · EL SELLO DEL ESCRIBA (el Cubo de Metatrón): el orbe que orbita al dueño.</summary>
    public class SelloDelEscribaProjectile : ProyectilSForja
    {
        protected override string Asset => "SelloDelEscriba";
        protected override int Frames => 72;
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.8f, 0.4f);
        protected override float Escala => 0.9f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 46; Projectile.height = 46;
            Projectile.timeLeft = 600;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            // LA ÓRBITA: gira alrededor del dueño (el anillo de nodos)
            Player dueño = Main.player[Projectile.owner];
            if (dueño != null && dueño.active && !dueño.dead)
            {
                float ang = Projectile.ai[0] * 0.06f;
                Vector2 anillo = dueño.MountedCenter + ang.ToRotationVector2() * 90f;
                Projectile.velocity = (anillo - Projectile.Center) * 0.2f;
            }
        }
    }

    /// <summary>7 · EL FILO DE LOS TREINTA SOLES (Excalibur): la media luna que perfora.</summary>
    public class FiloTreintaSolesProjectile : ProyectilSForja
    {
        protected override string Asset => "FiloTreintaSoles";
        protected override int Frames => 58;
        protected override int Fps => 40;
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.9f, 0.5f);
        protected override float Escala => 0.85f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 70; Projectile.height = 46;
            Projectile.penetrate = 12; Projectile.timeLeft = 100;
        }
        public override void AI() { Projectile.ai[0] += 1f; Projectile.rotation = Projectile.velocity.ToRotation(); }
    }

    /// <summary>8 · LA BÓVEDA DEL REY DORADO (la Puerta de Babilonia): el portal que llueve espadas.</summary>
    public class BovedaDelReyProjectile : ProyectilSForja
    {
        protected override string Asset => "BovedaDelRey";
        protected override int Frames => 72;
        protected override Vector3 LuzMundo => new Vector3(0.7f, 0.4f, 1.2f);
        protected override float Escala => 1.2f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 30; Projectile.height = 30;
            Projectile.timeLeft = 300;
            Projectile.damage = 0;      // el portal NO muerde: sus espadas sí
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            // LA LLUVIA DE ESPADAS: cada 14 t el portal escupe un rayo veloz violeta
            if (Projectile.ai[0] % 14f == 0f && Projectile.ai[0] < 200f && Projectile.owner == Main.myPlayer)
            {
                NPC blanco = null; float dist = 640f;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || !n.CanBeChasedBy()) continue;
                    float d = Vector2.Distance(n.Center, Projectile.Center);
                    if (d < dist) { dist = d; blanco = n; }
                }
                Vector2 rumbo = blanco != null
                    ? (blanco.Center - Projectile.Center).SafeNormalize(Vector2.UnitY)
                    : Vector2.UnitY;
                int idx = Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                    Projectile.Center, rumbo * 16f,
                    ModContent.ProjectileType<RayoVelozProjectile>(),
                    Projectile.originalDamage, 1f, Projectile.owner);
                if (idx >= 0)
                {
                    Main.projectile[idx].DamageType = DamageClass.Magic;
                    // la espada de la bóveda viaja recta (sin el zigzag de la tormenta)
                }
            }
        }
    }

    /// <summary>9 · LA ESCALERA DE BETHEL (la Escalera de Jacob): la columna de luz que dura.</summary>
    public class EscaleraBethelProjectile : ProyectilSForja
    {
        protected override string Asset => "EscaleraBethel";
        protected override int Frames => 106;
        protected override int Fps => 45;
        protected override Vector3 LuzMundo => new Vector3(0.8f, 0.6f, 1.1f);
        protected override float Escala => 1.1f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 50; Projectile.height = 110;
            Projectile.timeLeft = 106;
            Projectile.localNPCHitCooldown = 20;
        }
        public override void AI() { Projectile.ai[0] += 1f; Projectile.velocity = Vector2.Zero; }
    }

    /// <summary>10 · LA LANZA DEL DOLOR MORTAL (Gáe Bolg): homing perfecto y detonación en púas.</summary>
    public class LanzaDolorProjectile : ProyectilSForja
    {
        protected override string Asset => "LanzaDolor";
        protected override int Frames => 115;
        protected override int Fps => 40;
        protected override Vector3 LuzMundo => new Vector3(1.2f, 0.3f, 0.4f);
        protected override float Escala => 0.6f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 26; Projectile.height = 26;
            Projectile.penetrate = 1; Projectile.timeLeft = 240;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Projectile.rotation = Projectile.velocity.ToRotation();
            // EL HOMING PERFECTO: la lanza YA sabe dónde está el corazón
            NPC blanco = null; float dist = 900f;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || !n.CanBeChasedBy()) continue;
                float d = Vector2.Distance(n.Center, Projectile.Center);
                if (d < dist) { dist = d; blanco = n; }
            }
            if (blanco != null)
            {
                float deseado = (blanco.Center - Projectile.Center).ToRotation();
                float delta = MathHelper.WrapAngle(deseado - Projectile.velocity.ToRotation());
                Projectile.velocity = Projectile.velocity.RotatedBy(Math.Clamp(delta, -0.14f, 0.14f));
            }
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // LAS TREINTA PÚAS: el estallido de Gáe Bolg
            if (Projectile.owner == Main.myPlayer)
                for (int k = 0; k < 8; k++)
                {
                    Vector2 dir = (k * MathHelper.TwoPi / 8f).ToRotationVector2();
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                        Projectile.Center, dir * 8f,
                        ModContent.ProjectileType<RayoVelozProjectile>(),
                        (int)(Projectile.damage * 0.4f), 1f, Projectile.owner);
                }
        }
    }

    /// <summary>11 · LA PÚRPURA IMPOSIBLE (Gojo): implosión que atrae y estalla.</summary>
    public class PurpuraImposibleProjectile : ProyectilSForja
    {
        protected override string Asset => "PurpuraImposible";
        protected override int Frames => 120;
        protected override Vector3 LuzMundo => new Vector3(0.6f, 0.3f, 1.0f);
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 44; Projectile.height = 44;
            Projectile.timeLeft = 200;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Projectile.velocity *= 0.96f;
            // LA IMPLOSIÓN: atrae a los enemigos hacia el núcleo
            if (Projectile.ai[0] < 130f)
            {
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || !n.CanBeChasedBy()) continue;
                    Vector2 hacia = Projectile.Center - n.Center;
                    float d = hacia.Length();
                    if (d < 300f && d > 8f)
                        n.velocity += hacia / d * 0.14f;
                }
            }
            // EL ESTALLIDO: la repulsión al final
            if (Projectile.ai[0] == 160f && Projectile.owner == Main.myPlayer)
            {
                for (int k = 0; k < 10; k++)
                {
                    Vector2 dir = (k * MathHelper.TwoPi / 10f).ToRotationVector2();
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                        Projectile.Center, dir * 10f,
                        ModContent.ProjectileType<RayoVelozProjectile>(),
                        (int)(Projectile.damage * 0.5f), 3f, Projectile.owner);
                }
            }
        }
    }

    /// <summary>12 · LA BALANZA DEL ARCÁNGEL (Miguel): la bendición que orbita y protege.</summary>
    public class BalanzaArcangelProjectile : ProyectilSForja
    {
        protected override string Asset => "BalanzaArcangel";
        protected override int Frames => 90;
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.9f, 0.6f);
        protected override float Escala => 0.9f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 36; Projectile.height = 36;
            Projectile.timeLeft = 480;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Player dueño = Main.player[Projectile.owner];
            if (dueño != null && dueño.active && !dueño.dead)
            {
                float ang = -Projectile.ai[0] * 0.045f;
                Vector2 anillo = dueño.MountedCenter + ang.ToRotationVector2() * 70f;
                Projectile.velocity = (anillo - Projectile.Center) * 0.22f;
            }
        }
    }
}
