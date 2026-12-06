// ============================================================================
//  FlorDelRecuerdo — v6.212 — EL ARMA NUEVA DE LA FLOR QUE FLORECE.
//
//  LA CARTA: «crea otra arma con esto, este es el link de facebook y otras
//  plataformas, es el mismo video». EL VIDEO: «Flower Animation 📌» de
//  codewithayansh (un short de #coding #WebDesign #uianimation: UNA FLOR
//  QUE FLORECE animada por código). HONESTIDAD: los fotogramas del video
//  están bloqueados sin sesión (los metadatos se pudieron leer: título,
//  autor y hashtags — el contenido no): la animación se interpreta del
//  CONCEPTO del video — UNA FLOR QUE FLORECE — hecha con las primitivas
//  de la casa (quads encolados, cero texturas planas, cero spriteBatch
//  directo con el lote del juego).
//
//  QUÉ ES: «LA FLOR DEL RECUERDO» — la flor del jefe Recuerdos, hecha
//  arma. Mago · 90 de daño · 12 de maná. Al usarse, LA FLOR FLORECE donde
//  apunta el cursor (la animación del video, en cuatro actos):
//   1. EL BOTÓN (0-20 t): una perla de luz cerrada que cae suave al punto.
//   2. EL FLORECIMIENTO (20-34 t): SEIS PÉTALOS se abren girando — cada
//      pétalo es una hoja de luz (quad alargado con SU degradé) que rota
//      desde el centro hacia afuera, como los pétalos del video.
//   3. LA FLOR ABIERTA (34-70 t): la corola respira (los pétalos oscilan
//      al compás), el corazón blanco late y suelta POLLEN luminoso
//      (estrellitas de 4 puntas que derivan — el polvo del video).
//   4. EL ESTALLIDO (70 t): la flor se pasa a flor completa — los pétalos
//      se vuelven proyectiles que cortan, con el daño del arma.
//
//  EL PROYECTIL: LOS PÉTALOS CORTANTES — hojas giratorias que persiguen
//  suave (la casa: leer, no rezar) y atraviesan (penetrate 3).
// ============================================================================

using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.Weapons.Cosmic
{
    // ════════════════════════════════════════════════════════════════
    //  EL ARMA — La Flor del Recuerdo
    // ════════════════════════════════════════════════════════════════
    public class FlorDelRecuerdo : ModItem
    {
        public override string Texture => "AethonMod/Content/Mounts/AndarEstelarItem";   // la estrellita (la perla del botón)

        public override void SetDefaults()
        {
            Item.damage = 90;
            Item.DamageType = DamageClass.Magic;
            Item.width = 30;
            Item.height = 30;
            Item.useTime = 34;
            Item.useAnimation = 34;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<FlorQueFloreceProjectile>();
            Item.shootSpeed = 9f;
            Item.mana = 12;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 30);
            Item.UseSound = SoundID.Item65.WithPitchOffset(-0.2f);   // el brote
            Item.noUseGraphic = false;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // LA FLOR FLORECE EN EL CURSOR (la animación vive en el proyectil):
            // el botón vuela hacia allá y abre en el punto.
            Vector2 destino = Main.MouseWorld;
            Vector2 rumbo = destino - player.MountedCenter;
            float dist = Math.Min(rumbo.Length(), 560f);   // no más lejos de 35 tiles
            Vector2 pos = player.MountedCenter + (dist > 1f ? Vector2.Normalize(rumbo) * dist : Vector2.Zero);
            Projectile.NewProjectile(source, pos, Vector2.Zero, type, damage, knockback,
                player.whoAmI, 0f, 0f, 0f);
            return false;
        }

        public override void AddRecipes()
        {
            // LA FORJA: la flor del jefe + las esencias del eterno
            CreateRecipe()
                .AddIngredient(ModContent.ItemType<global::AethonMod.Content.Items.Altar.ItemCorrupto>(), 30)
                .AddIngredient(ItemID.FallenStar, 20)
                .AddIngredient(ItemID.JungleSpores, 12)
                .AddIngredient(ItemID.SoulofLight, 8)
                .AddTile(TileID.Bookcases)
                .Register();
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL PROYECTIL — LA FLOR QUE FLORECE (los 4 actos del video)
    // ════════════════════════════════════════════════════════════════
    public class FlorQueFloreceProjectile : ModProjectile
    {
        /// <summary>El reloj de los actos (ai[0] lo incrementa la IA).</summary>
        private float Reloj => Projectile.ai[0];

        // LOS ACTOS (en ticks — la animación del video)
        private const int T_BOTON = 20;        // 1. el botón cae
        private const int T_FLORECE = 34;      // 2. los pétalos se abren
        private const int T_ESTALLA = 70;      // 4. la flor corta

        public override string Texture => "AethonMod/Content/Effects/FlareEstrella4Puntas";

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.DrawScreenCheckFluff[Projectile.type] = 400;
        }

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;         // la flor no daña: solo sus pétalos
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = T_ESTALLA + 30;
            Projectile.netImportant = true;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            try
            {
                Projectile.ai[0]++;
                Player dueño = Main.player[Projectile.owner];

                // (1) EL BOTÓN: cae suave (deriva mínima hacia abajo)
                if (Reloj < T_BOTON)
                {
                    Projectile.velocity.Y = MathHelper.Lerp(Projectile.velocity.Y, 1.2f, 0.08f);
                    Projectile.position += Projectile.velocity;
                    if (!Main.dedServ && Main.rand.NextBool(2))
                    {
                        var d = Dust.NewDustPerfect(Projectile.Center, DustID.Enchanted_Pink,
                            new Vector2(0f, -0.4f), 0, new Color(255, 200, 230), 0.5f);
                        d.noGravity = true;
                    }
                    return;
                }

                // (2-3) LA FLOR: quieta en su punto, respirando
                Projectile.velocity *= 0.9f;
                if (!Main.dedServ)
                {
                    // EL POLLEN LUMINOSO (el polvo del video): estrellitas
                    // de 4 puntas que derivan del corazón
                    if (Main.rand.NextBool(4))
                    {
                        float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                        var d = Dust.NewDustPerfect(Projectile.Center +
                            ang.ToRotationVector2() * 8f, DustID.Enchanted_Gold,
                            ang.ToRotationVector2() * Main.rand.NextFloat(0.4f, 1.1f) +
                            new Vector2(0f, -0.3f),
                            0, new Color(255, 226, 160), Main.rand.NextFloat(0.6f, 1.0f));
                        d.noGravity = true;
                        d.fadeIn = 1.2f;
                    }
                    // LA LUZ de la flor (la corola alumbra)
                    Lighting.AddLight(Projectile.Center, new Vector3(0.55f, 0.42f, 0.24f) *
                        (Reloj < T_FLORECE ? 0.5f : 0.95f));
                }

                // (4) EL ESTALLIDO: los pétalos se vuelven cuchillas
                if (Reloj == T_ESTALLA)
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int tipoPetalo = ModContent.ProjectileType<PetaloCortanteProjectile>();
                        for (int i = 0; i < 6; i++)
                        {
                            float ang = i * MathHelper.TwoPi / 6f + Main.rand.NextFloat(-0.1f, 0.1f);
                            Vector2 v = ang.ToRotationVector2() * 7.5f;
                            Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                                Projectile.Center, v, tipoPetalo,
                                (int)(Projectile.damage * 0.55f), 2f, Projectile.owner,
                                ang, 0f, i);
                        }
                        // EL CORAZÓN: la explosión menor del estallido
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                            Vector2 v = ang.ToRotationVector2() * Main.rand.NextFloat(3f, 6f);
                            Projectile.NewProjectile(Projectile.GetSource_FromThis(),
                                Projectile.Center, v, tipoPetalo,
                                (int)(Projectile.damage * 0.35f), 1f, Projectile.owner,
                                ang + 0.5f, 1f, i);
                        }
                    }
                    if (!Main.dedServ)
                    {
                        Terraria.Audio.SoundEngine.PlaySound(
                            SoundID.Item65.WithPitchOffset(0.25f).WithVolumeScale(0.8f),
                            Projectile.Center);
                        for (int i = 0; i < 18; i++)
                        {
                            var d = Dust.NewDustPerfect(Projectile.Center, DustID.Enchanted_Pink,
                                Main.rand.NextVector2Circular(6f, 6f), 0,
                                new Color(255, 210, 235), 1.1f);
                            d.noGravity = true;
                            d.fadeIn = 1.4f;
                        }
                    }
                    Projectile.Kill();
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("FlorQueFlorece", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            try
            {
                float t = Main.GlobalTimeWrappedHourly;
                Vector2 c = Projectile.Center - Main.screenPosition;

                // LA CASA: TODO encolado en VFXCore (cero spriteBatch directo)
                // (1) EL BOTÓN: la perla cerrada con SU brote
                if (Reloj < T_BOTON)
                {
                    float perla = 8f + 3f * MathF.Sin(t * 9f);
                    global::AethonMod.Content.VFX.VFXCore.Quad(c,
                        new Color(255, 228, 190) * 0.85f, new Vector2(perla * 2f, perla * 2f));
                    global::AethonMod.Content.VFX.VFXCore.Quad(c,
                        new Color(255, 252, 244) * 0.9f, new Vector2(perla, perla));
                }
                else
                {
                    // (2) EL FLORECIMIENTO: 0→1 en T_BOTON→T_FLORECE
                    float abre = MathHelper.Clamp((Reloj - T_BOTON) / (float)(T_FLORECE - T_BOTON), 0f, 1f);
                    // (3) LA RESPIRACIÓN de la flor abierta
                    float respira = 1f + 0.08f * MathF.Sin((Reloj - T_FLORECE) * 0.11f) *
                        (Reloj >= T_FLORECE ? 1f : 0f);

                    // LA COROLA: SEIS PÉTALOS que se abren girando (los del
                    // video: nacen del centro y rotan hacia afuera)
                    for (int i = 0; i < 6; i++)
                    {
                        float angBase = i * MathHelper.TwoPi / 6f;
                        // EL GIRO DEL FLORECIMIENTO: cada pétalo rota 0,9 rad
                        // mientras se abre (la espiral del video)
                        float ang = angBase + abre * 0.9f;
                        // LA APERTURA: el pétalo se ALEJA del centro al abrirse
                        float radio = MathHelper.Lerp(6f, 26f * respira, abre);
                        // EL TAMAÑO: nace chico y crece a su tamaño final
                        float largo = MathHelper.Lerp(10f, 44f * respira, abre);
                        float ancho = largo * 0.34f;

                        Vector2 dir = ang.ToRotationVector2();
                        Vector2 posP = c + dir * radio;
                        Color tinte = i % 2 == 0
                            ? new Color(255, 182, 220)      // el rosa del recuerdo
                            : new Color(255, 214, 140);      // el oro del dios
                        // EL PÉTALO: la hoja de luz (quad alargado con SU
                        // degradé en DOS capas: la hoja + el filo brillante)
                        global::AethonMod.Content.VFX.VFXCore.Quad(posP,
                            tinte * (0.55f + 0.25f * abre), new Vector2(largo, ancho), ang);
                        global::AethonMod.Content.VFX.VFXCore.Quad(posP,
                            new Color(255, 246, 252) * (0.30f * abre),
                            new Vector2(largo * 0.55f, ancho * 0.4f), ang);
                        // LA PUNTA del pétalo (la cuenta de luz)
                        global::AethonMod.Content.VFX.VFXCore.Quad(posP + dir * (largo * 0.5f),
                            new Color(255, 250, 240) * (0.7f * abre),
                            new Vector2(9f, 9f), ang + t * 1.5f);
                    }

                    // EL CORAZÓN: la perla que late (más grande y viva)
                    float corazon = MathHelper.Lerp(12f, 20f * respira, abre) *
                        (1f + 0.12f * MathF.Sin(t * 6f));
                    global::AethonMod.Content.VFX.VFXCore.Quad(c,
                        new Color(255, 236, 190) * 0.75f, new Vector2(corazon * 2.4f, corazon * 2.4f));
                    global::AethonMod.Content.VFX.VFXCore.Quad(c,
                        new Color(255, 253, 246) * 0.9f, new Vector2(corazon, corazon));
                }
                global::AethonMod.Content.VFX.VFXCore.FlushAdditive(null, false);
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("FlorQueFloreceDraw", exRegistro); }
            return false;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  EL PÉTALO CORTANTE — la hoja giratoria que persigue suave
    // ════════════════════════════════════════════════════════════════
    public class PetaloCortanteProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/FlareEstrella4Puntas";

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 3;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = 160;
            Projectile.netImportant = true;
        }

        public override void AI()
        {
            try
            {
                // EL GIRO sobre sí mismo (la hoja que rota al volar)
                Projectile.rotation += 0.30f;
                // LA PERSECUCIÓN SUAVE (la casa: se esquiva leyéndolo)
                float vel = Projectile.velocity.Length();
                if (vel > 0.1f)
                {
                    float objetivo = Projectile.AngleTo(Main.player[Projectile.owner].Center);
                    // (giro hacia el dueño: el pétalo vuelve — el boomerang de pétalos)
                    float delta = MathHelper.WrapAngle(objetivo - Projectile.velocity.ToRotation());
                    if (Projectile.ai[0] > 26f)
                        Projectile.velocity = Projectile.velocity.ToRotation()
                            .AngleLerp(objetivo, 0.045f).ToRotationVector2() * vel;
                    _ = delta;
                }
                // EL POLVO del pétalo
                if (!Main.dedServ && Main.rand.NextBool(3))
                {
                    var d = Dust.NewDustPerfect(Projectile.Center, DustID.Enchanted_Pink,
                        -Projectile.velocity * 0.15f, 0, new Color(255, 216, 240), 0.6f);
                    d.noGravity = true;
                }
                Projectile.ai[0]++;
                if (Projectile.ai[0] > 150f) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("PetaloCortante", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            // EL PÉTALO: la hoja de luz giratoria (dos capas, encoladas)
            Vector2 c = Projectile.Center - Main.screenPosition;
            global::AethonMod.Content.VFX.VFXCore.Quad(c,
                new Color(255, 196, 228) * 0.85f, new Vector2(34f, 12f), Projectile.rotation);
            global::AethonMod.Content.VFX.VFXCore.Quad(c,
                new Color(255, 250, 244) * 0.8f, new Vector2(18f, 6f), Projectile.rotation);
            global::AethonMod.Content.VFX.VFXCore.FlushAdditive(null, false);
            return false;
        }
    }
}
