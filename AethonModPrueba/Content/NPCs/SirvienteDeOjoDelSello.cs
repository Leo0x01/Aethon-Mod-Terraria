using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.NPCs
{
    /// <summary>
    /// SirvienteDeOjoDelSello — v6.193 (T6) — LA IRA DEL SELLO (el colosal) (la letra:
    /// «si ataca con un ojo siempre debe ser un minion, si ataca con un
    /// rayo siempre debe ser un rayo concentrado […] ya veo, el ojo se
    /// llama, Ojo del Sello»).
    ///
    /// LA REGLA DE LA CASA desde la v6.191: ningún ataque del dios es un
    /// proyectil-ojo. La vieja IraSelladoProjectile era un OJO PROYECTIL
    /// que ceremoniaba, perseguía y disparaba su propia LÍNEA de 860 px
    /// bajo la pupila — exactamente lo que la letra prohibe («solo es una
    /// linea»). MUERE (v6.193): su lugar lo toma ESTE minion de verdad.
    ///
    /// QUÉ ES: un NPC hostil (un soldado del sello, como SirvienteDeOjoSellado
    /// pero COLOSAL), con:
    ///  · LA CEREMONIA del ser exterior: nace sobre el dios, se HINCHA
    ///    (0,35 → 1 en 2,5 s) envuelto en la CORONA DE CONJURO (la triple
    ///    corona dorada/violeta/blanca de los agujeros negros de la casa).
    ///  · EL PARPADEO CASI HUMANO (abierto → medio → cerrado, a SU compás)
    ///    y EL IRIS CLAVADO en la presa (viaja por la almendra: la firma
    ///    del escuadrón, la letra: «el iris es importante»).
    ///  · LA SENTENCIA ES EL RC2: a los 150 t (y solo si el dios vive) el
    ///    ojo dispara EL RAYO CONCENTRADO DEL DIOS — el RC2 real,
    ///    hostil, encuadrado al golpe de la percusión — y el haz-línea
    ///    propio MUERE con la Ira.
    ///  · Se mata a golpes (260 de vida ×3 de escala) o expira a los 11 s;
    ///    al morir deja bruma del sello y NADA persigue al jugador.
    ///  · Todo determinista (Hash01 — R5/R22), cero Main.rand en el dibujo.
    /// </summary>
    public class SirvienteDeOjoDelSello : ModNPC   // el NOMBRE es «Ira del Sello» (el pequeño ya es el Ojo del Sello)
    {
        public override string Texture => "AethonModPrueba/Content/Projectiles/OjoEterno_Abierto";   // el guardián de texturas (R38)

        private const float RADIO = 54f;              // el coloso de la vieja Ira
        private const int T_CEREMONIA = 150;          // 2,5 s hinchándose sobre el dios
        private const int T_VIDA = 660;               // 11 s: expira (no persigue para siempre)
        private const float LENTITUD = 2.3f;          // la persecución LENTA de la vieja Ira
        private const float ESCALA_BASE = RADIO * 2f / 56f;   // la textura mide 56 px

        private NPC Dios => NPC.ai[0] >= 0 && NPC.ai[0] < Main.npc.Length
            ? Main.npc[(int)NPC.ai[0]] : null;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
            NPCID.Sets.CantTakeLunchMoney[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = (int)(RADIO * 2f);
            NPC.height = (int)(RADIO * 2f);
            NPC.aiStyle = -1;
            NPC.damage = 0;               // el daño lo firma EL RC2 (nunca el contacto)
            NPC.defense = 30;
            NPC.lifeMax = 780;            // 3× el soldado: el sello es un COLOSAL
            NPC.life = 780;
            NPC.knockBackResist = 0f;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.friendly = false;
            NPC.netAlways = true;
        }

        public override bool? CanBeHitByProjectile(Projectile projectile)
            => projectile.friendly ? true : base.CanBeHitByProjectile(projectile);

        public override void AI()
        {
            try
            {
                NPC.ai[2]++;
                float t = NPC.ai[2];
                Player presa = Main.player[NPC.target >= 0 && NPC.target < Main.maxPlayers ? NPC.target : 0];
                if (presa == null || !presa.active || presa.dead) { NPC.active = false; return; }

                // ══ LA CEREMONIA: nace sobre el dios y SE HINCHA ══
                if (t < T_CEREMONIA)
                {
                    NPC dios = Dios;
                    if (dios != null && dios.active)
                        NPC.Center = Vector2.Lerp(NPC.Center,
                            dios.Center + new Vector2(0f, -90f), 0.22f);
                    else NPC.velocity *= 0.9f;
                    NPC.Opacity = Math.Min(1f, t / 50f);
                    if (t % 30f == 0f && !Main.dedServ)
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.6f), NPC.Center);
                    return;
                }
                NPC.Opacity = 1f;

                // LA SENTENCIA: al primer tick tras la ceremonia dispara EL
                // RAYO CONCENTRADO DEL DIOS (el RC2 real — nunca una línea)
                if (t == T_CEREMONIA)
                {
                    NPC dios = Dios;
                    if (dios != null && dios.active && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        // v6.217 — LA LEY DEL RAYO CONCENTRADO (un disparo por
                        // ciclo): si el dios acaba de firmar SU sentencia (el
                        // umbral de fase), la ceremonia del ojo ya está
                        // cumplida y no nace un segundo rayo pegado al primero.
                        global::AethonModPrueba.Content.NPCs.AethonSellado sellado =
                            dios.ModNPC as global::AethonModPrueba.Content.NPCs.AethonSellado;
                        if (sellado == null || !sellado.RC2RecienNacido)
                        {
                            VFX.IraDelJefe.Disparar(
                                dios, NPC, NPC.Center, (int)(dios.damage * 1.30f),
                                (int)dios.ai[1]);   // el reloj del dios viaja en ai[1] (RelojCoreo)
                            if (sellado != null) sellado.AnotarRC2();
                            Terraria.Audio.SoundEngine.PlaySound(
                                SoundID.Item122.WithPitchOffset(-0.9f).WithVolumeScale(0.9f), NPC.Center);
                        }
                        else sellado.AnotarRC2Cumplido();   // la ley: el rayo de este ciclo ya nació
                        NPC.netUpdate = true;
                    }
                }

                // LA PERSECUCIÓN LENTA (la vieja Ira, intacta: se esquiva,
                // no se abandona — pero SIN haz propio: el daño es del RC2)
                Vector2 hacia = presa.Center - NPC.Center;
                float dist = hacia.Length();
                if (dist > 26f)
                    NPC.velocity = Vector2.Lerp(NPC.velocity,
                        hacia.SafeNormalize(Vector2.UnitY) * LENTITUD, 0.018f);
                else NPC.velocity *= 0.94f;

                // v6.201: la respiración de bruma se dibuja en el PreDraw (antes desde la lógica)

                // EXPIRA: el sello no mantiene ojos para siempre
                if (t >= T_VIDA) { NPC.life = 0; NPC.checkDead(); }
            }
            catch (System.Exception exRegistro)
            { RegistroSistema.Fallo("OjoDelSello", exRegistro); }
        }

        public override void OnKill()
        {
            // v6.201: la bruma se dibuja desde el PreDraw; OnKill ya no abre lotes en la lógica.
        }

        public override bool PreDraw(SpriteBatch sb, Vector2 screenPos, Color drawColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            try
            {
                float t = NPC.ai[2];
                Vector2 po = NPC.Center - screenPos;
                float nacer = Math.Min(1f, t / 50f);
                float hinchazon = t < T_CEREMONIA
                    ? MathHelper.Lerp(0.35f, 1f, t / T_CEREMONIA)
                    : 1f;

                // v6.201 — LA RESPIRACIÓN del sello (bruma violeta, determinista):
                // se dibuja AQUÍ; desde la lógica dejaba el lote abierto. VA
                // PRIMERO: la bruma cierra el lote de vanilla al salir, y
                // después la corona lo reabre (el orden del jefe).
                {
                    int sem = NPC.whoAmI * 31 + 7;
                    float ang = VFXCore.Hash01(sem, (int)t, 3) * MathHelper.TwoPi;
                    Vector2 p = NPC.Center + ang.ToRotationVector2() * (RADIO * 0.9f);
                    LibreriaDeSombras.Bruma(p, 16f, 0.30f * NPC.Opacity, Main.GlobalTimeWrappedHourly, sem);
                }

                // ══ LA CORONA DE CONJURO (la triple de los agujeros negros
                //    de la casa — la vieja Ira la llevaba: el coloso también) ══
                VFXCore.CerrarLoteSiAbierto();
                sb.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                { LibreriaDeOrbitas.CoronaConjuro(po, RADIO * 1.5f * hinchazon, Main.GlobalTimeWrappedHourly, 0.95f * nacer * NPC.Opacity, 1.30f); }
                finally { sb.End(); }
                VFXCore.ReabrirLoteVanilla();

                // ══ EL PARPADEO CASI HUMANO (a SU compás — whoAmI) ══
                int fase = ((int)(Main.GlobalTimeWrappedHourly * 60f) + NPC.whoAmI * 41) % 170;
                Texture2D texOjo = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/OjoEterno_Abierto").Value;
                if (fase > 158) texOjo = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/OjoEterno_Cerrado").Value;
                else if (fase > 150) texOjo = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Projectiles/OjoEterno_Medio").Value;

                float esc = ESCALA_BASE * hinchazon * (1f + 0.05f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2.6f + NPC.whoAmI));
                sb.Draw(texOjo, po, null, Color.White * NPC.Opacity * nacer, 0f,
                    texOjo.Size() * 0.5f, esc, SpriteEffects.None, 0f);

                // ══ EL IRIS CLAVADO (la firma del escuadrón — la letra:
                //    «el iris es importante»): viaja por la almendra
                //    ±7,5 · ±2,5 y MIRA a la presa de verdad ══
                Player presa = Main.player[NPC.target];
                if (presa != null && presa.active && fase <= 150)
                {
                    Texture2D iris = ModContent.Request<Texture2D>(
                        "AethonModPrueba/Content/Weapons/GrimorioHambriento_Iris").Value;
                    float ang = (presa.Center - screenPos - po).ToRotation();
                    Vector2 mirada = new(MathF.Cos(ang) * 7.5f, MathF.Sin(ang) * 2.5f);
                    Vector2 posIris = po + (new Vector2(0.7f, 2.3f) + mirada) * (esc * 0.9f);
                    sb.Draw(iris, posIris, null, Color.White * NPC.Opacity * nacer, 0f,
                        iris.Size() * 0.5f, 0.41f * esc, SpriteEffects.None, 0f);
                }
            }
            catch (System.Exception exRegistro)
            { RegistroSistema.Fallo("OjoDelSello.Dibujo", exRegistro); VFXCore.ReabrirLoteVanilla(); }
            return false;   // R21/R49: el dibujo es TODO nuestro
        }

        public override void SetBestiary(Terraria.GameContent.Bestiary.BestiaryDatabase database,
            Terraria.GameContent.Bestiary.BestiaryEntry entry)
        {
            entry.Info.AddRange(new Terraria.GameContent.Bestiary.IBestiaryInfoElement[] {
                new Terraria.GameContent.Bestiary.FlavorTextBestiaryInfoElement("Mods.AethonModPrueba.NPCs.SirvienteDeOjoDelSello.Bestiario"),
            });
            // v6.193 (T8) — EL FONDO DEL MUNDO INTERIOR (la letra: para TODOS los monstruos y NPC del mod)
            entry.Info.Add(new global::AethonModPrueba.Content.Bestiary.ElementoFondoBestiarioInterior());
        }

        public override bool CheckActive() => false;   // solo expira por su reloj
    }
}
