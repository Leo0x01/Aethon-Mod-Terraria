using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Items
{
    // ======================================================================
    //  EstrellaFugazConsagrada — v6.185 — LA ESTRELLA FUGAZ CONSAGRADA (la
    //  letra del ataque básico del grimorio: «los requisitos de ese nivel
    //  de despertar deben incluir cierta cantidad de Estrellas Fugaces […]
    //  el grimorio solo comera las estrellas fugaces consagradas, y estas
    //  estrellas consagradas no desaparecen por el dia»).
    //
    //  v6.187 — EL SPRITE DE UN SOLO FRAME (la letra: «la estrella fugaz
    //  está mal: cuando la creaste usaste una tira de sprite y lo que se ve
    //  es la tira yendo de arriba haciaabajo…): UN frame, sin tira ni
    //  animación registrada (el banco E0 lo vigila).
    //
    //  v6.189 — LA ESTRELLA DE VANILLA, EXACTA (la letra: «la estrella fugaz
    //  consagrada en el suelo debe ser exactamente igual que la estrella
    //  fugas normal de terraria incluso con su misma animacion, solo debes
    //  añadir una capa extra de efeceto con el brillo de los soles runicos
    //  ademas»). LOS NÚMEROS DE VANILLA (decompile del tML 2026.09.3.1):
    //   · Main registra la animación del 75: DrawAnimationVertical(5, 8)
    //     { PingPong = true }) — 8 frames, 5 t por frame, ping-pong.
    //   · Main.DrawItem_GetBasics case 75: el reloj del MUNDO es el contador
    //     POR SLOT (DrawItem_AnimateSlot(slot, 5, 8*2-1) → 75 t por ciclo:
    //     0→7→1) y el frame sale de GetFrame(textura, itemFrameCounter[slot]).
    //   · Main.DrawItem case 75: SIETE copias de la estrella orbitando — 4 a
    //     8 px cada 0.25 de vuelta, color (50,50,255,50); 3 a 4 px cada
    //     0.34, color (120,120,255,127) — con un pulso triangular de 5 s
    //     (0.5→1.0) y la fase timeSinceItemSpawned/240 + GlobalTime*0.04;
    //     después la estrella, con Item.GetAlpha case 75 = BLANCO PURO (es
    //     LUZ: ignora la oscuridad) e ItemSlot.GetItemLight SIN pulso.
    //   · Sonda por reflexión (scripts/vanilla_probe_v6189): el 75 NO está
    //     en ItemIconPulse ni en AnimatesAsSoul — su «pulso» ES la tira.
    //   · Item.SetDefaults1 case 75: hitbox 18×18 (la casa usaba 22×24).
    //  Por eso el dibujo usa el ASSET de vanilla y SU animación — es la
    //  misma por construcción — y la ÚNICA capa extra es el brillo de los
    //  soles rúnicos (PostDrawInWorld, el de la v6.187, intacto). El PNG
    //  propio sigue siendo de UN frame (sin tira registrada: el banco E0).
    //
    //  · SE COMPRA en El Cronista (10 esencias del Eterno cada una — la
    //    letra v6.189: «no es necesario que se vendan paquetes de 10 o 100»).
    //  · ES UNA OFRENDA: se ARROJA al suelo delante del grimorio y el libro
    //    come SOLO LAS QUE FALTAN del peldaño vivo. Nace consagrada.
    //  · NO DESAPARECE POR EL DÍA: vanilla mata al FallenStar al alba por
    //    TIPO (Item.UpdateItem: type == 75) — esta es OTRO tipo de item.
    // ======================================================================
    public class EstrellaFugazConsagrada : ModItem
    {
        public override void SetDefaults()
        {
            // v6.189 — LA HITBOX DE VANILLA (decompile Item.SetDefaults1 case
            // 75: width = 18; height = 18): con la misma caja, el sprite se
            // apoya en el suelo EXACTAMENTE donde la estrella de Terraria.
            Item.width = 18;
            Item.height = 18;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.Quest;
            Item.value = 0;
        }

        /// <summary>v6.189 — LA ESTRELLA DE VANILLA EN EL SUELO: dibuja el
        /// asset de vanilla (Item_75) con SU reloj por slot, SUS siete copias
        /// orbitando y SU luz blanca — el case 75 de Main.DrawItem, línea por
        /// línea — y devuelve false (vanilla no dibuja nuestro PNG). Se dibuja
        /// en el lote de vanilla, que está ABIERTO aquí (vanilla dibuja justo
        /// después en su PreDrawInWorld): ningún End antes, ningún Begin a
        /// mano — R21 se cumple por construcción.</summary>
        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor,
            ref float rotation, ref float scale, int whoAmI)
        {
            if (Main.netMode == NetmodeID.Server || Main.dedServ) return false;
            try
            {
                DrawAnimation animacion = Main.itemAnimations[ItemID.FallenStar];
                if (animacion == null) return true;   // sin la animación de vanilla: que vanilla dibuje nuestro PNG
                // R29: el asset de vanilla es LAZY — GetItemDrawFrame lo carga.
                Main.GetItemDrawFrame(ItemID.FallenStar, out Texture2D tex, out _);

                // EL RELOJ DE VANILLA (DrawItem_AnimateSlot(slot, TicksPerFrame,
                // FrameCount*2-1) sobre el contador POR SLOT): 5 × 15 = 75 t.
                if (++Main.itemFrameCounter[whoAmI] >= animacion.TicksPerFrame * (animacion.FrameCount * 2 - 1))
                    Main.itemFrameCounter[whoAmI] = 0;
                Rectangle frame = animacion.GetFrame(tex, Main.itemFrameCounter[whoAmI]);

                // LA GEOMETRÍA DE Main.DrawItem (mismo origen, mismo apoyo)
                Vector2 origen = frame.Size() / 2f;
                Vector2 pos = Item.position - Main.screenPosition + origen
                    + new Vector2(Item.width / 2 - origen.X, Item.height - frame.Height);

                // LA LUZ: Item.GetAlpha case 75 = blanco puro + GetItemLight(75)
                Color color = new Color(255, 255, 255, 255);
                float esc = 1f;
                ItemSlot.GetItemLight(ref color, ref esc, ItemID.FallenStar);

                // LAS SIETE COPIAS ORBITANDO (Main.DrawItem case 75)
                float fase = Item.timeSinceItemSpawned / 240f + Main.GlobalTimeWrappedHourly * 0.04f;
                float pulso = Main.GlobalTimeWrappedHourly % 5f / 2.5f;
                if (pulso >= 1f) pulso = 2f - pulso;
                pulso = pulso * 0.5f + 0.5f;
                for (float k = 0f; k < 1f; k += 0.25f)
                    spriteBatch.Draw(tex, pos + new Vector2(0f, 8f).RotatedBy((k + fase) * MathHelper.TwoPi) * pulso,
                        frame, new Color(50, 50, 255, 50), rotation, origen, scale, SpriteEffects.None, 0f);
                for (float k = 0f; k < 1f; k += 0.34f)
                    spriteBatch.Draw(tex, pos + new Vector2(0f, 4f).RotatedBy((k + fase) * MathHelper.TwoPi) * pulso,
                        frame, new Color(120, 120, 255, 127), rotation, origen, scale, SpriteEffects.None, 0f);

                // LA ESTRELLA — el frame animado de vanilla
                spriteBatch.Draw(tex, pos, frame, color, rotation, origen, scale, SpriteEffects.None, 0f);
            }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EstrellaFugaz.Vanilla", exRegistro);
                return true;
            }
            return false;
        }

        /// <summary>v6.189 — LA ESTRELLA DE VANILLA EN EL INVENTARIO: el mismo
        /// frame animado de vanilla (el reloj del UI, GetItemDrawFrame) en
        /// lugar de nuestro PNG estático — «el inventario debe verse también
        /// como la estrella vanilla, salvo su etiqueta» (el tooltip dice
        /// CONSAGRADA). El lote del UI está abierto aquí (vanilla dibuja justo
        /// después en ItemSlot.Draw).</summary>
        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
            Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            if (Main.netMode == NetmodeID.Server || Main.dedServ) return true;
            try
            {
                if (Main.itemAnimations[ItemID.FallenStar] == null) return true;
                Main.GetItemDrawFrame(ItemID.FallenStar, out Texture2D tex, out Rectangle frameVanilla);
                spriteBatch.Draw(tex, position, frameVanilla, drawColor, 0f, frameVanilla.Size() / 2f, scale,
                    SpriteEffects.None, 0f);
                return false;
            }
            catch (System.Exception exRegistro)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EstrellaFugaz.Inventario", exRegistro);
                return true;
            }
        }

        // EL BRILLO DE LOS SOLES RÚNICOS en el suelo (la letra v6.187: «en el
        // suelo tiene que verse igual que la estrella de Terraria con su mismo
        // efecto, pero … con el BRILLO DE SOLES RÚNICOS, brillo no anillo»):
        // la receta EXACTA del AureolaBrilloSolar — las motas cruzadas que nacen,
        // arden y mueren alrededor del centro, titilando LENTO. v6.189: es LA
        // ÚNICA capa extra (la letra: «solo debes añadir una capa extra de
        // efeceto con el brillo de los soles runicos») — el titilado por código
        // de la v6.188 murió: el titileo vive en los 8 frames de vanilla.
        // Todo por el cauce de VFXCore (Quad → Flush → el lote vanilla
        // restaurado): ningún Draw directo sin Begin (R21/R49).
        public override void PostDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor,
            float rotation, float scale, int whoAmI)
        {
            if (Main.netMode == NetmodeID.Server || Main.dedServ) return;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float t = Main.GlobalTimeWrappedHourly * 0.55f;      // titila lento
                Vector2 centro = Item.Center;
                int semilla = (int)(Item.position.X / 16f) * 7 + (int)(Item.position.Y / 16f) * 13 + 3;
                const int count = 9;
                for (int i = 0; i < count; i++)
                {
                    float h = VFXCore.Hash01(semilla, 300 + i, 7);
                    float vida = (t * 0.5f + h * 3f) % 1f;
                    float arde = MathF.Sin(vida * MathHelper.Pi);
                    if (arde < 0.05f) continue;
                    float ang = VFXCore.Hash01(semilla, 310 + i, 11) * MathHelper.TwoPi + t * 0.07f;
                    float dist = (1.25f + 1.55f * VFXCore.Hash01(semilla, 320 + i, 13)) * 20f * scale;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang) * dist, MathF.Sin(ang) * dist * 0.72f);
                    float size = (0.30f + 0.25f * VFXCore.Hash01(semilla, 330 + i, 17)) * 20f * arde * scale;
                    VFXCore.Quad(pos, new Color(255, 248, 225) * (0.55f * arde),
                        new Vector2(size * 2.2f, Math.Max(1.6f, 0.7f) * arde));
                    VFXCore.Quad(pos, new Color(255, 248, 225) * (0.55f * arde),
                        new Vector2(Math.Max(1.6f, 0.7f) * arde, size * 2.2f));
                    VFXCore.Quad(pos, new Color(255, 214, 120) * (0.50f * arde),
                        new Vector2(size * 1.5f, size * 1.5f));
                }
                // el resplandor tibio que la abraza (la estrella de Terraria
                // ilumina): un velo suave, NO un anillo
                VFXCore.Quad(centro, new Color(255, 214, 120) * (0.14f + 0.06f * MathF.Sin(t * 2.2f)),
                    new Vector2(0.9f, 0.9f) * scale);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EstrellaFugaz.Suelo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
        }
    }
}
