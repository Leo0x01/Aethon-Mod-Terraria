// ============================================================================
//  JuegoDelCazador.cs — v6.206 — EL JAJANKEN (Hunter × Hunter).
//
//  LA CARTA (v6.205, lo que quedó a medias): «El Juego del Cazador
//  (Jajanken) quedó DISEÑADO pero su item de 3 modos no llegó a
//  escribirse por tiempo» — ESTE es ese item.
//
//  EL DISEÑO (la investigación): el Jajanken de Gon es
//  Piedra/Papel/Tijera — Piedra (Gu): el puño potenciado con aura, corto
//  alcance; Tijera (Choki): la espada transmutada de los dedos, media
//  distancia; Papel (Pa): la bola de aura emitida, largo alcance.
//
//  CÓMO SE JUEGA: MANTÉN PULSADO — el aura dorada crece en la mano
//  (JuegoCazadorCarga, arcane/spell-charge en ORO, con channel honesto:
//  el jugador queda quieto concentrándose, como Gon). Al SOLTAR, el
//  tiempo cargado decide EL GESTO (y el daño crece con la carga):
//     < 45 t   → ¡PIEDRA!   el puño de corto alcance (sword-combo corto
//                + el estallido small-explosion contra el suelo)
//     45-89 t  → ¡TIJERA!   la espada de los dedos a media distancia
//                (double-slash perforante)
//     ≥ 90 t   → ¡PAPEL!    la bola de aura emitida a larga distancia
//                (magic-missile, la más potente)
//  TODO el arte nace de LA SFORJA (tools/jajanken_sforja_v6206.py): las
//  cinco tiras viajan en Content/Effects/ArmasSForja/ con SU Glow.
// ============================================================================

using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.ArmasSForja;

namespace AethonMod.Content.Weapons.ArmasSForja
{
    // ════════════════════════════════════════════════════════════════
    //  EL ITEM — canalizado: el channel del aura y la elección del gesto
    // ════════════════════════════════════════════════════════════════
    public class JuegoDelCazadorItem : ModItem
    {
        public override void SetDefaults()
        {
            Item.damage = 85;                     // la base: la carga multiplica
            Item.DamageType = DamageClass.Magic;
            Item.width = 30; Item.height = 30;
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.autoReuse = false;               // cada gesto se declara a mano
            Item.shoot = ModContent.ProjectileType<JuegoCazadorCargaProjectile>();
            Item.shootSpeed = 0f;                 // la carga nace en la mano
            Item.mana = 5;                        // el aura se paga al empezar
            Item.noMelee = true;
            Item.noUseGraphic = true;             // el dibujo lo lleva la CARGA
            Item.channel = true;                  // MANTENER PULSADO: el ritual
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(0, 15, 0, 0);
            Item.UseSound = SoundID.Item122;
        }

        public override bool CanUseItem(Player player)
            => player.ownedProjectileCounts[ModContent.ProjectileType<JuegoCazadorCargaProjectile>()] == 0;

        public override bool? UseItem(Player player)
        {
            // el gesto se declara con la VOZ del cazador (el pop del aura)
            return null;
        }

        public override void AddRecipes()
        {
            // la receta temática de la casa (v6.206: los fragmentos por
            // elemento — el aura del cazador se forja con las tres
            // disciplinas): la Piedra (solar), la Tijera (vortex) y el
            // Papel (nebula) sobre el yunque del momento lunar.
            CreateRecipe()
                .AddIngredient(ItemID.Wood, 10)
                .AddIngredient(ItemID.FallenStar, 20)
                .AddIngredient(ItemID.FragmentSolar, 8)     // PIEDRA: el puño
                .AddIngredient(ItemID.FragmentVortex, 8)    // TIJERA: el filo
                .AddIngredient(ItemID.FragmentNebula, 8)    // PAPEL: el aura
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  LA CARGA — el aura que crece en la mano mientras se mantiene
    //  pulsado; al soltar (channel = false) NACE EL GESTO
    // ════════════════════════════════════════════════════════════════
    public class JuegoCazadorCargaProjectile : ProyectilSForja
    {
        protected override string Asset => "JuegoCazadorCarga";
        protected override int Frames => 48;
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.8f, 0.4f);
        protected override float Escala => 0.6f + 0.5f * Progreso;   // el aura CRECE

        /// <summary>El progreso de la carga 0..1 (los 120 t del ritual).</summary>
        public float Progreso => MathHelper.Clamp((float)Projectile.ai[0] / 120f, 0f, 1f);

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 20; Projectile.height = 20;
            Projectile.timeLeft = 130;
            Projectile.friendly = false;       // la carga no muerde: el gesto sí
            Projectile.tileCollide = false;
        }

        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Player dueño = Main.player[Projectile.owner];
            // LA MANO: el aura vive junto al puño cerrado del cazador
            if (dueño != null && dueño.active && !dueño.dead)
                Projectile.Center = dueño.MountedCenter + new Vector2(18f * dueño.direction, -4f);
            // EL MOTOR DEL RITUAL: mientras el dueño mantiene el uso, la
            // carga vive; al soltar (o al tope), EL GESTO nace
            if (Projectile.owner == Main.myPlayer)
            {
                bool soltó = !dueño.channel || !dueño.active || dueño.dead;
                if (soltó || Projectile.ai[0] >= 120f)
                    SoltarElGesto(dueño, (int)Projectile.ai[0]);
            }
        }

        private void SoltarElGesto(Player dueño, int carga)
        {
            // LA ELECCIÓN (el diseño): < 45 PIEDRA · 45-89 TIJERA · ≥ 90 PAPEL
            int tipo; float mult;
            string grito;
            if (carga < 45f)      { tipo = ModContent.ProjectileType<JuegoCazadorPiedraProjectile>(); mult = 1.0f;  grito = "¡PIEDRA!"; }
            else if (carga < 90f) { tipo = ModContent.ProjectileType<JuegoCazadorTijeraProjectile>(); mult = 1.6f;  grito = "¡TIJERA!"; }
            else                  { tipo = ModContent.ProjectileType<JuegoCazadorPapelProjectile>();  mult = 2.4f;  grito = "¡PAPEL!"; }

            int daño = (int)(Projectile.originalDamage * mult * (1f + Progreso * 0.5f));
            Vector2 rumbo = Main.MouseWorld - dueño.MountedCenter;
            if (rumbo.LengthSquared() < 1f) rumbo = Vector2.UnitX * dueño.direction;
            rumbo.Normalize();
            Vector2 cuna = dueño.MountedCenter + rumbo * 30f;

            Projectile.NewProjectile(Projectile.GetSource_FromThis(), cuna, rumbo * 14f,
                tipo, daño, 4f, Projectile.owner);

            // EL GRITO DEL CAZADOR (el combo de la casa: texto flotante + pop)
            Terraria.Audio.SoundEngine.PlaySound(
                mult >= 2f ? SoundID.Item122 : SoundID.Item70,
                dueño.MountedCenter);
            if (Projectile.owner == Main.myPlayer)
                CombatText.NewText(dueño.getRect(), new Color(255, 220, 130), grito);

            Projectile.Kill();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            // LA CARGA late más rápido cuanto más llena está
            return base.PreDraw(ref lightColor);
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  ¡PIEDRA! (Gu) — el puño potenciado de CORTO alcance: el combo de
    //  tres golpes que avanza (moves/sword-combo en ORO) + el estallido
    //  contra el suelo (small-explosion)
    // ════════════════════════════════════════════════════════════════
    public class JuegoCazadorPiedraProjectile : ProyectilSForja
    {
        protected override string Asset => "JuegoCazadorPiedra";
        protected override int Frames => 90;
        protected override int Fps => 60;        // el combo avanza rápido
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.75f, 0.35f);
        protected override float Escala => 0.55f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 60; Projectile.height = 60;
            Projectile.penetrate = 3;
            Projectile.timeLeft = 92;
            Projectile.localNPCHitCooldown = 18;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            // EL AVANCE DEL COMBO: el puño camina hacia delante y muere pronto
            // (corto alcance — la ley del Gu)
            Projectile.velocity *= 0.94f;
            if (Projectile.ai[0] == 55f && Projectile.owner == Main.myPlayer)
            {
                // EL CLEAVE FINAL contra el suelo: el estallido del impacto
                Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                    Projectile.Center + new Vector2(0f, 24f), Vector2.Zero,
                    ModContent.ProjectileType<JuegoCazadorGolpeProjectile>(),
                    (int)(Projectile.damage * 0.7f), 5f, Projectile.owner);
            }
        }
    }

    /// <summary>EL ESTALLIDO DE LA PIEDRA (small-explosion en ORO): el suelo que revienta.</summary>
    public class JuegoCazadorGolpeProjectile : ProyectilSForja
    {
        protected override string Asset => "JuegoCazadorGolpe";
        protected override int Frames => 163;
        protected override int Fps => 60;
        protected override Vector3 LuzMundo => new Vector3(1.1f, 0.8f, 0.4f);
        protected override float Escala => 0.6f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 70; Projectile.height = 70;
            Projectile.timeLeft = 163;
            Projectile.localNPCHitCooldown = 255;
        }
        public override void AI() { Projectile.ai[0] += 1f; Projectile.velocity = Vector2.Zero; }
    }

    // ════════════════════════════════════════════════════════════════
    //  ¡TIJERA! (Choki) — la espada transmutada de los dedos a MEDIA
    //  distancia: el doble tajo perforante (melee/double-slash en ORO)
    // ════════════════════════════════════════════════════════════════
    public class JuegoCazadorTijeraProjectile : ProyectilSForja
    {
        protected override string Asset => "JuegoCazadorTijera";
        protected override int Frames => 25;
        protected override int Fps => 30;
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.85f, 0.45f);
        protected override float Escala => 0.75f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 52; Projectile.height = 40;
            Projectile.penetrate = 6;           // el filo atraviesa la fila
            Projectile.timeLeft = 80;
            Projectile.localNPCHitCooldown = 10;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.velocity *= 0.985f;      // media distancia: llega y frena
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  ¡PAPEL! (Pa) — la bola de aura emitida a LARGA distancia: el
    //  proyectil mágico que persigue (projectiles/magic-missile en ORO)
    // ════════════════════════════════════════════════════════════════
    public class JuegoCazadorPapelProjectile : ProyectilSForja
    {
        protected override string Asset => "JuegoCazadorPapel";
        protected override int Frames => 58;
        protected override int Fps => 30;
        protected override Vector3 LuzMundo => new Vector3(1.0f, 0.9f, 0.5f);
        protected override float Escala => 0.65f;
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 40; Projectile.height = 40;
            Projectile.penetrate = 2;
            Projectile.timeLeft = 240;
        }
        public override void AI()
        {
            Projectile.ai[0] += 1f;
            Projectile.rotation += 0.12f;
            // LA BOLA DE AURA persigue SUAVE (el Pa de Gon no es perfecto:
            // se esquiva, pero corrige)
            NPC blanco = null; float dist = 700f;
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
                Projectile.velocity = Projectile.velocity.RotatedBy(Math.Clamp(delta, -0.06f, 0.06f));
            }
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // el estallido del aura al impactar
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center,
                    Vector2.Zero, ModContent.ProjectileType<JuegoCazadorGolpeProjectile>(),
                    (int)(Projectile.damage * 0.5f), 3f, Projectile.owner);
        }
    }
}
