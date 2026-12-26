using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Effects.Bruma;

namespace AethonModPrueba.Content.NPCs
{
    // ======================================================================
    //  MunecoNegroNPC — v6.105 — EL MUÑECO DE PRUEBAS NEGRO DEL GRIMORIO.
    //
    //  LA LETRA DEL USUARIO: «ademas revisa si tocaste el codigo de los
    //  dummy en el pasado, pueden ser en commits muy viejos, recuerdo
    //  que lo tocamos, en caso de haberlos tocado intenta ponerlos
    //  justo como deben estar en el terraria normal, y crea un nuevo
    //  dummy con el mismo sprite que los de terraria normal pero
    //  teñido de negro y que estos dummy negros si puedan recibir
    //  todos los ataques del grimorio».
    //
    //  LA AUTOPSIA (los commits viejos): la v6.30 metió al Target
    //  Dummy en VFXCore.EsObjetivo a petición de la letra de aquella
    //  era («haz que todas las armas puedan dañar a los Dummy») — HOY
    //  la letra devuelve los dummies normales a TERRARIA NORMAL
    //  (EsObjetivo y BuscarPresa vuelven a CanBeChasedBy: el dummy
    //  NO es objetivo, como en el juego base).
    //
    //  Y NACE EL DUMMY NEGRO — EL BANCO DE PRUEBAS DEL GRIMORIO:
    //   · EL SPRITE DE LA CASA (v6.136 — la letra: «Genera las
    //     texturas con SForja»): el muñeco de paja NEGRO-VIOLETA nació
    //     en LA FORJA — cero texturas del juego base (la regla de la
    //     casa: todo el arte es 100% nuestro).
    //   · RECIBE TODOS LOS ATAQUES DEL GRIMORIO:
    //     NPCID.Sets.CanBeChasedBy[Type] = true — LA MISMA PUERTA que
    //     excluye a los dummies normales lo INCLUYE a él: las sombras
    //     lo CAZAN (BuscarPresa), los homing lo persiguen
    //     (EsObjetivo), las auras lo marcan, el tentáculo lo MUERDE y
    //     DRENA.
    //   · COMO EL DUMMY VANILLA: immortal (jamás muere — el banco de
    //     pruebas es eterno), muestra los números de daño, no se
    //     mueve, no ataca, no cuenta en el radar de enemigos.
    //   · LA VIDA ETERNA DEL BANCO: al 25% de vida se RESTAURA entera
    //     (con su puff violeta) — la devoración del festín JAMÁS se
    //     dispara sobre la herramienta: el dren de las sombras baja su
    //     vida… y el muñeco renace para la siguiente prueba.
    //   · EL BAMBOLEO: al recibir un golpe se inclina y vuelve — el
    //     gesto vivo del muñeco de entrenamiento.
    // ======================================================================
    public class MunecoNegroNPC : ModNPC
    {
        /// <summary>EL SPRITE DE LA CASA — el muñeco negro de la
        /// forja (MunecoNegroNPC.png junto a esta clase).</summary>

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;   // quieto: UN solo marco (el de la forja)
            // v6.153 — EL CANDADO DE ETERNIDAD (la letra: «el muñeco de
            // prueba negro tiende a desaparecer del mundo, eso esta
            // mal»): NPC.CheckActive apaga a cualquier hostil que pasa
            // 750 t fuera del rectángulo de pantalla de TODOS los
            // jugadores — el dummy RENOVABA timeLeft en su AI, pero
            // CheckActive corre FUERA de ella y con el muñeco lejos de
            // todos (un banco de pruebas en una cueva) vanilla lo
            // retiraba como fantasma. El GlobalNPC de abajo (la clase
            // MunecoNegroEterno) devuelve false: JAMÁS despawnea — vive
            // hasta que el jugador lo guarde (el ítem de retorno).
            // EL BESTIARIO NO (no es un monstruo — es una herramienta de
            // pruebas: como el dummy vanilla, no aparece en las cifras).
            NPCID.Sets.DontDoHardmodeScaling[Type] = true;
            // (LA AUTOPSIA DE LA v6.105 contra el tML 2026.09.3.1 REAL:
            // NPC.CanBeChasedBy() — 58 bytes de IL descompilados — lee el
            // campo de instancia NPC.chaseable Y EXCLUYE a los immortal:
            // chaseable=false + immortal=true es por lo que el Target
            // Dummy de vanilla JAMÁS es perseguido. NO EXISTE ningún
            // NPCID.Sets.CanBeChasedBy — el campo de instancia ES la
            // puerta. La llave del dummy negro vive en SetDefaults.)
        }

        public override void SetDefaults()
        {
            // v6.199 — EL MUÑECO INDESTRUCTIBLE (la letra: «debes
            // darle 9999999 hp y una regeneracion de 50% por segundo»):
            // la v6.197 puso 2.000.000.000 arriba pero las líneas viejas
            // del banco (lifeMax=5000) quedaron DESPUÉS y la pisaban —
            // el muñeco vivía con 5000 y los golpes masivos lo tumbaban
            // una y otra vez (CheckDead eterno + netUpdate = el
            // «desaparece»). LA CURA: UN solo valor, 9.999.999 (la letra
            // exacta) y la regeneración masiva en el AI.
            NPC.lifeMax = 9_999_999;
            NPC.life = NPC.lifeMax;
            // COMO EL DUMMY VANILLA: quieto, neutral, eterno.
            NPC.width = 20;
            NPC.height = 44;
            NPC.damage = 0;
            NPC.defense = 0;            // números limpios: el daño tal cual
            // ==============================================================
            //  LA LLAVE DE LA LETRA — «que estos dummy negros si puedan
            //  recibir todos los ataques del grimorio»: NPC.chaseable =
            //  true (el campo que lee CanBeChasedBy — medido contra el
            //  IL del tML real). POR ESO el immortal MUERE aquí: el
            //  chequeo del motor EXCLUYE a los immortal… y este muñeco
            //  necesita ser perseguido. La eternidad la garantiza
            //  CheckDead (abajo): NUNCA muere de verdad.
            //  TODO el grimorio lo ve: las sombras lo cazan (BuscarPresa),
            //  los homing lo persiguen (EsObjetivo), las auras lo marcan.
            // ==============================================================
            NPC.chaseable = true;
            NPC.immortal = false;
            NPC.dontTakeDamage = false; // SÍ muestra los números (y SÍ recibe)
            NPC.friendly = false;       // NEUTRAL (como el vanilla: los proyectiles le pegan)
            NPC.townNPC = false;
            NPC.npcSlots = 0f;          // no ocupa cupo de spawn
            NPC.dontCountMe = true;     // no cuenta en el radar de enemigos
            NPC.knockBackResist = 0f;   // clavado: el muñeco no se deja mover
            NPC.aiStyle = -1;           // sin IA vanilla (yo me encargo)
            NPC.netAlways = true;       // que todos lo vean igual
            NPC.HitSound = SoundID.NPCHit1;
            // v6.146 — ETERNO DE VERDAD (la letra: «al parecer el
            // muñeco de prueba negro desaparece con el tiempo, eso no
            // deberia suceder»): la causa — el motor despawnea NPCs
            // no-townNPC cuando su vida cae (el vanilla espera que
            // mueran). LAS DOS CERROJOS: life SIEMPRE al pleno cada
            // tick (la AI lo clava — nunca llega a la línea de
            // despawn) y timeLeft renovado (el contador que el motor
            // usa para retirar 'fantasmas' — aquí jamás caduca).
            NPC.timeLeft = int.MaxValue;   // v6.199: sin condicional — directo (el de la AI renueva cada tick)
        }

        public override bool CheckDead()
        {
            // ==============================================================
            //  LA ETERNIDAD DEL BANCO — el golpe MÁS masivo del grimorio
            //  puede tumbarlo… y el muñeco RENACE: la vida vuelve al
            //  pleno (con su puff violeta) y CheckDead devuelve FALSE —
            //  el motor NO lo mata (sin gore, sin drops, sin nada: el
            //  banco de pruebas es ETERNO, como el dummy vanilla).
            // ==============================================================
            NPC.life = NPC.lifeMax;
            NPC.netUpdate = true;
            if (Main.netMode != NetmodeID.Server && !Main.dedServ && !Main.gameMenu)
            {
                for (int i = 0; i < 16; i++)
                {
                    Dust d = Dust.NewDustPerfect(
                        NPC.Center + new Vector2(
                            Main.rand.NextFloat(-NPC.width, NPC.width) * 0.8f,
                            Main.rand.NextFloat(-NPC.height, NPC.height) * 0.7f),
                        Terraria.ModLoader.ModContent.DustType
                            <global::AethonModPrueba.Content.Dusts.PolvoVacioInvertido>(),
                        new Vector2(Main.rand.NextFloat(-0.8f, 0.8f),
                            -Main.rand.NextFloat(0.5f, 1.5f)),
                        0, new Color(224, 176, 255), Main.rand.NextFloat(0.6f, 1.1f));
                    d.noGravity = true;
                }
            }
            return false;   // NUNCA muere de verdad
        }

        public override void AI()
        {
            // v6.199 — LA REGENERACIÓN MASIVA (la letra: «una regeneracion
            // de 50% por segundo»): el 50 % de su vida MÁXIMA por segundo
            // (cada 60 t suma la mitad entera de una vez — con 9.999.999
            // de vida son ~5.000.000 por segundo: golpearlo
            // INDEFINIDAMENTE jamás lo mata).
            if (NPC.life < NPC.lifeMax && Main.GameUpdateCount % 60f == 0f)
                NPC.life = Math.Min(NPC.lifeMax, NPC.life + NPC.lifeMax / 2);
            if (NPC.life <= 0) NPC.life = NPC.lifeMax;   // cerrojo jamás-negativo
            // v6.146 — EL CERROJO CONTRA EL DESPAWN: el motor mata a
            // los NPC de vida baja tras un rato — el muñeco RENUEVA su
            // boleto cada tick (timeLeft alto) y su vida jamás cae
            // bajo la cuarta parte (el restaurador de abajo). El banco
            // de pruebas NO se va de la partida jamás.
            NPC.timeLeft = 3600;
            NPC.netOffset = default;

            // EL BAMBOLEO decae (nace en HitEffect: 24 → 0).
            if (NPC.ai[0] > 0f)
                NPC.ai[0]--;

            // LA VIDA DEL BANCO — al 25% se RESTAURA entera (con su puff
            // violeta): el dren directo de las sombras jamás verá la vida
            // llegar a 1, el usuario prueba TODO el arsenal una y otra
            // vez, y la devoración jamás se le dispara (además del guard
            // de FaucesGlobalNPC: la herramienta NO es comida).
            if (NPC.life < NPC.lifeMax / 4)
            {
                NPC.life = NPC.lifeMax;
                NPC.netUpdate = true;
                if (Main.netMode != NetmodeID.Server && !Main.dedServ && !Main.gameMenu)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        Dust d = Dust.NewDustPerfect(
                            NPC.Center + new Vector2(
                                Main.rand.NextFloat(-NPC.width, NPC.width) * 0.7f,
                                Main.rand.NextFloat(-NPC.height, NPC.height) * 0.6f),
                            Terraria.ModLoader.ModContent.DustType
                                <global::AethonModPrueba.Content.Dusts.PolvoVacioInvertido>(),
                            new Vector2(Main.rand.NextFloat(-0.6f, 0.6f),
                                -Main.rand.NextFloat(0.4f, 1.2f)),
                            0, new Color(150, 84, 235), Main.rand.NextFloat(0.5f, 0.9f));
                        d.noGravity = true;
                    }
                }
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            // EL BAMBOLEO NACE — el muñeco se inclina hacia el golpe y
            // vuelve (la dirección: de dónde vino el empujón).
            NPC.ai[0] = 24f;
            NPC.ai[1] = hit.Knockback >= 0f ? 1f : -1f;
            if (hit.Damage > 0 && Main.netMode != NetmodeID.Server && !Main.dedServ)
            {
                int polvos = Math.Min(10, 2 + (int)(hit.Damage / 40f));
                for (int i = 0; i < polvos; i++)
                {
                    Dust d = Dust.NewDustPerfect(
                        NPC.Center + new Vector2(
                            Main.rand.NextFloat(-NPC.width, NPC.width) * 0.6f,
                            Main.rand.NextFloat(-NPC.height, NPC.height) * 0.5f),
                        Terraria.ModLoader.ModContent.DustType
                            <global::AethonModPrueba.Content.Dusts.PolvoVacioInvertido>(),
                        new Vector2(Main.rand.NextFloat(-1.2f, 1.2f),
                            -Main.rand.NextFloat(0.5f, 1.6f)),
                        0, new Color(224, 176, 255), Main.rand.NextFloat(0.4f, 0.8f));
                    d.noGravity = true;
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // ==============================================================
            //  EL MISMO SPRITE DE TERRARIA NORMAL, TEÑIDO DE NEGRO — el
            //  frame 0 del Target Dummy vanilla dibujado a mano con el
            //  negro-violeta de la casa (morado y negro), con su
            //  resplandor morado detrás (la lectura nocturna) y el
            //  BAMBOLEO del golpe (se inclina desde la base y vuelve).
            // ==============================================================
            try
            {
                Texture2D tex = TextureAssets.Npc[Type].Value;
                if (tex == null || tex.IsDisposed)
                    return false;

                // EL SPRITE DE LA CASA — un solo marco: el muñeco
                // negro de la forja (ya nació negro-violeta).
                var marco = new Rectangle(0, 0, tex.Width, tex.Height);

                // EL BAMBOLEO — la inclinación que nace al golpe y muere
                // sola (oscilación amortiguada desde la base).
                float balanceo = 0f;
                if (NPC.ai[0] > 0f)
                {
                    float k = NPC.ai[0] / 24f;
                    balanceo = (float)Math.Sin((1f - k) * Math.PI * 1.6f) * 0.17f * k
                        * (NPC.ai[1] < 0f ? -1f : 1f);
                }

                // LA POSICIÓN — la base del muñeco clavada al suelo.
                Vector2 pos = NPC.Bottom - screenPos;
                Vector2 origen = new Vector2(marco.Width * 0.5f, marco.Height);

                // (1) LA BRUMA DEL GRIMORIO (v6.137 — la letra: «tiene
                //     algo asi como un circulo plano, acaso ese circulo
                //     es bruma, de ser asi usar la libreria
                //     correspondiente, recuerda la regla de la casa,
                //     nada de geometria plana»): el SoftGlow estirado
                //     MURIÓ — era geometría plana. La bruma de verdad es
                //     EfectoDeBruma.Bocanilla (LA biblioteca de la casa) latiendo
                //     alrededor del cuerpo: el banco de pruebas respira
                //     envuelto en la niebla violeta del vacío.
                //     (En el lote del NPC: EfectoDeBruma cierra y reabre sus
                //     propios lotes — el contrato de la casa.)
                try
                {
                    // v6.139 — EL LOTE DE MASA EXPLÍCITO (la autopsia del
                    // client.log: «Draw was called, but Begin has not yet
                    // been called» en PuffBody desde ESTE PreDraw): el
                    // contrato de EfectoDeBruma.Bocanilla es que el LLAMADOR abre el
                    // lote (BeginMass — el patrón de toda la casa,
                    // LibreriaDeSombras:956); este PreDraw cerraba el lote del
                    // pase de NPCs y llamaba Bocanilla con el lote MUERTO →
                    // excepción silenciosa cada frame (deduplicada a una
                    // línea en el log, pero el muñeco quedaba SIN su
                    // bruma). AHORA: se cierra el lote del pase, se abre
                    // EL LOTE DE MASA (AlphaBlend — el humo que oculta),
                    // se pinta el puff y se devuelve el lote de vanilla.
                    VFXCore.CerrarLoteSiAbierto();
                    EfectoDeBruma.BeginMass();
                    EfectoDeBruma.Bocanilla(
                        NPC.Center - new Vector2(0f, marco.Height * 0.42f),
                        34f + (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 0.9f) * 4f,
                        new Color(96, 58, 148), NPC.whoAmI * 97 + 13,
                        Main.GlobalTimeWrappedHourly, 0.42f, 0.85f);
                    // (RestaurarLoteVanilla — NO Reabrir: el lote de masa
                    // sigue ABIERTO tras el Bocanilla y Reabrir lo respeta sin
                    // cerrarlo; Restaurar CIERRA el lote de masa y reabre
                    // el del pase de NPCs — la salida correcta de todo
                    // PreDraw que abrió su propio lote, el contrato
                    // v6.56.1 de la casa.)
                    VFXCore.RestaurarLoteVanilla();
                }
                catch { try { VFXCore.RestaurarLoteVanilla(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("MunecoNegroNPC", exRegistro); } }

                // (2) EL MUÑECO — el sprite de la casa tal cual (ya
                //     nació negro-violeta en la forja), bañado por la
                //     luz del mundo (drawColor).
                spriteBatch.Draw(tex, pos, marco, drawColor, balanceo, origen,
                    1f, SpriteEffects.None, 0f);

                // (3) LA VENA VIOLETA — un segundo pase ADITIVO muy
                //     tenue con el mismo sprite: las luces del original
                //     (los ojos del muñeco, los bordes) PRENDEN en
                //     violeta sobre el negro — el guiño del grimorio.
                try
                {
                    VFXCore.CerrarLoteSiAbierto();
                    Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive,
                        SamplerState.LinearClamp, DepthStencilState.None,
                        RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                    Main.spriteBatch.Draw(tex, pos, marco,
                        new Color(120, 70, 190) * 0.20f, balanceo, origen,
                        1f, SpriteEffects.None, 0f);
                    Main.spriteBatch.End();
                }
                catch
                {
                    try { VFXCore.CerrarLoteSiAbierto(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("MunecoNegroNPC", exRegistro); }
                }
            }
            catch
            {
                // el dibujo JAMÁS tumba el frame — si algo falla, el
                // sprite crudo sale por el return true. v6.196 (T5b): y
                // el lote de vanilla SIEMPRE vuelve (antes esta salida
                // dejaba el lote cerrado y el dibujador siguiente
                // reventaba).
                VFXCore.ReabrirLoteVanilla();
                return true;
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }
    }

    // ==================================================================
    //  v6.153 — EL CANDADO DE ETERNIDAD DEL BANCO DE PRUEBAS (la letra:
    //  «el muñeco de prueba negro tiende a desaparecer del mundo, eso
    //  esta mal, porque desaparece no debe hacerlo»): NPC.CheckActive
    //  apaga a los hostiles que dejan caducar su boleto lejos de las
    //  pantallas — el dummy NO es excepción para vanilla (no es town
    //  NPC, no tiene sello de festín). ESTE GlobalNPC lo es: mientras
    //  VIVA un DummyNegro en el mundo, CheckActive devuelve false — el
    //  muñeco queda hasta que lo guarden. (Los demás NPC ni se enteran:
    //  el hook solo mira ESTE tipo.)
    // ==================================================================
    public class MunecoNegroEterno : GlobalNPC
    {
        public override bool CheckActive(NPC npc)
        {
            if (npc != null && npc.type == ModContent.NPCType<MunecoNegroNPC>())
                return false;   // el banco de pruebas NO se va del mundo
            return true;
        }
    }
}
