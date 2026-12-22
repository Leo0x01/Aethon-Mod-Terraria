using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.NPCs
{
    // ======================================================================
    //  v6.246 — EL RECUERDO DEL DIOS: el minion de Aethon Sellado (la carta:
    //  «Aethon recuerdo será usado como minion de Aethon Sellado […] con menos
    //  vida, este estará ahí para lanzar aún más proyectiles al jugador»).
    //  NO ES UN JEFE: no lleva corona ni barra de jefe, no suelta botín, no
    //  cuenta para las puertas del despertar ni para el cazador de jefes y no
    //  tiene música. Es un NPC nuevo a propósito: los sistemas del JEFE Aethon
    //  Recuerdo (cielo, llegada, cazador, crónica, hambre) lo ignoran.
    //  ai[0] lleva al dios que lo convocó; ai[1] es el reloj de sus andanadas;
    //  ai[2] vale 1 cuando está en FRENESÍ (fase 3: más pernos, más seguidos y
    //  apuntando a donde la presa va a estar).
    // ======================================================================
    public class RecuerdoDelDios : ModNPC
    {
        /// <summary>La vida del recuerdo como fracción de la vida del dios (el 8 %).</summary>
        public const float FraccionDeVida = 0.08f;

        public bool Frenesi => NPC.ai[2] >= 1f;

        public override string Texture => "AethonMod/Content/NPCs/AethonRecuerdo";

        private NPC Dios => NPC.ai[0] >= 0 && NPC.ai[0] < Main.npc.Length ? Main.npc[(int)NPC.ai[0]] : null;

        private bool DiosVivo
        {
            get { NPC d = Dios; return d != null && d.active && d.type == ModContent.NPCType<AethonSellado>(); }
        }

        public override void SetStaticDefaults() { Main.npcFrameCount[Type] = 1; }

        public override void SetDefaults()
        {
            NPC.width = 120;
            NPC.height = 120;
            NPC.aiStyle = -1;
            NPC.lifeMax = 1;              // el dios la fija al nacer (el 8 % de la suya)
            NPC.damage = 0;               // el dios lo fija al nacer
            NPC.defense = 20;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.boss = false;             // la carta: es un minion, no un jefe
            NPC.npcSlots = 1f;
            NPC.value = 0f;               // sin botín
            NPC.HitSound = SoundID.NPCHit54;
            NPC.DeathSound = SoundID.NPCDeath52;
            NPC.scale = 2.4f;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                new FlavorTextBestiaryInfoElement("Mods.AethonMod.NPCs.RecuerdoDelDios.Bestiary"),
            });
            global::AethonMod.Content.Bestiary.FondoBestiarioInterior.PonerEn(bestiaryEntry);
        }

        public override void AI()
        {
            // SIN DIOS NO HAY RECUERDO: muere en silencio (sin botín ni crédito)
            if (!DiosVivo) { NPC.life = 0; NPC.active = false; return; }
            NPC dios = Dios;

            // LA ÓRBITA: da vueltas alrededor del dios, arriba de su cuerpo
            float ang = Main.GlobalTimeWrappedHourly * 0.9f;
            Vector2 cuna = dios.Center + new Vector2(System.MathF.Cos(ang) * 190f, -60f + System.MathF.Sin(ang) * 60f);
            NPC.Center = Vector2.Lerp(NPC.Center, cuna, 0.08f);
            NPC.velocity = Vector2.Zero;
            if (dios.target >= 0 && dios.target < Main.maxPlayers)
                NPC.spriteDirection = Main.player[dios.target].Center.X < NPC.Center.X ? 1 : -1;

            // LA ESTELA: polvo dorado que se deshace detrás
            if (!Main.dedServ && Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(50f, 50f), DustID.GoldFlame,
                    new Vector2(0f, -0.4f), 130, new Color(255, 200, 90), 0.7f);
                d.noGravity = true;
            }

            // LAS ANDANADAS: cada 150 t en calma, cada 90 t en frenesí
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.ai[1]++;
                int cada = Frenesi ? 90 : 150;
                if (NPC.ai[1] >= cada) { NPC.ai[1] = 0f; Andanada(dios); }
            }
        }

        /// <summary>Cinco pernos en abanico hacia la presa; en frenesí son siete y van por delante de su carrera.</summary>
        private void Andanada(NPC dios)
        {
            if (dios.target < 0 || dios.target >= Main.maxPlayers) return;
            Player presa = Main.player[dios.target];
            if (presa == null || !presa.active || presa.dead) return;
            int cuantos = Frenesi ? 7 : 5;
            float hueco = Frenesi ? 0.13f : 0.17f;
            Vector2 apuntado = presa.Center;
            if (Frenesi) apuntado += presa.velocity * 20f;   // donde va a estar, no donde está
            float angulo = (apuntado - NPC.Center).ToRotation();
            for (int i = 0; i < cuantos; i++)
            {
                float a = angulo + (i - (cuantos - 1) * 0.5f) * hueco;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, a.ToRotationVector2() * 9f,
                    ModContent.ProjectileType<Projectiles.PernoDeRecuerdoProyectil>(), (int)(NPC.damage * 0.8f), 0f,
                    Main.myPlayer, NPC.whoAmI, 0f, 0f);
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < 6; i++)
            {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(60f, 60f), DustID.GoldFlame,
                    Main.rand.NextVector2Circular(2f, 2f), 120, new Color(255, 210, 120), 0.8f);
                d.noGravity = true;
            }
        }

        public override void OnKill()
        {
            // El dios lo siente (abre el duelo)
            AethonSellado.AvisarPerdidaDelRecuerdo((int)NPC.ai[0]);
        }

        public override bool CheckActive() { return false; }
    }
}
