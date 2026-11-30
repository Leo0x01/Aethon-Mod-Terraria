using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using ReLogic.Content;

namespace AethonMod.Content.Items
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
    //  es la tira yendo de arriba haciaabajo… además la estrella fugaz
    //  consagrada no debe tener anillo de sol rúnico: en el suelo tiene que
    //  verse igual que la estrella de Terraria con su mismo efecto, pero
    //  con el borde morado y con el BRILLO DE SOLES RÚNICOS, brillo no
    //  anillo»): el sprite REAL de Terraria (la wiki, 22×24 — su frame más
    //  encendido) con LA SILUETA dilatada 1 px en morado oscuro DETRÁS,
    //  centrados — UN frame, sin tira ni animación registrada. En el suelo:
    //  el brillo del Brillo de los Soles Rúnicos (las motas de
    //  BrilloSolarHalo) titilando lento alrededor de la estrella — sin
    //  anillo.
    //
    //  · SE COMPRA en El Cronista (10 esencias del Eterno cada una).
    //  · ES UNA OFRENDA: se ARROJA al suelo delante del grimorio y el libro
    //    come SOLO LAS QUE FALTAN del peldaño vivo. Nace consagrada: no pasa
    //    por el altar.
    //  · NO DESAPARECE POR EL DÍA: vanilla mata al FallenStar al alba por
    //    TIPO (Item.UpdateItem: type == 75) — esta es OTRO tipo de item.
    // ======================================================================
    public class EstrellaFugazConsagrada : ModItem
    {
        // v6.187 — SIN TIRA NI ANIMACIÓN REGISTRADA (la letra: «cuando la
        //  creaste usaste una tira de sprite y lo que se ve es la tira yendo
        //  de arriba hacia abajo»): el sprite es UN solo frame — la estrella
        //  fugaz real de Terraria con su borde morado — y el titilado vive
        //  en el suelo, por código.
        public override void SetDefaults()
        {
            // el tamaño de vanilla (Item 75: 22×24)
            Item.width = 22;
            Item.height = 24;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.Quest;
            Item.value = 0;
        }

        // EL BRILLO DE LOS SOLES RÚNICOS en el suelo (la letra: «en el suelo
        // tiene que verse igual que la estrella de Terraria con su mismo
        // efecto, pero con el borde morado y con el BRILLO DE SOLES RÚNICOS,
        // brillo no anillo»): la receta EXACTA del BrilloSolarHalo (El
        // Brillo de los Soles Rúnicos) — las motas cruzadas que nacen, arden
        // y mueren alrededor del centro, titilando LENTO — alrededor de la
        // estrella caída. Todo por el cauce de VFXCore (Quad → Flush → el
        // lote vanilla restaurado): ningún Draw directo sin Begin (el error
        // del client.log v6.186).
        public override void PostDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor,
            float rotation, float scale, int whoAmI)
        {
            if (Main.netMode == NetmodeID.Server || Main.dedServ) return;
            VFXCore.CerrarLoteSiAbierto();
            // ============================================================
            //  v6.188 — EL TITILADO DE LA ESTRELLA DE TERRARIA (la letra: «la
            //  estrella fugaz consagrada debe tener también el mismo brillo y
            //  efecto que la estrella fugaz junto a su efecto brillo»): vanilla
            //  anima su icono con 5 frames a 8 t en ping-pong (80 t ≈ 1,3 s):
            //  la estrella se ENCIENDE y se apaga. Sin tira de sprite (la
            //  v6.187 la retiró): el mismo titilado por código — la propia
            //  textura de la estrella dibujada ADITIVA con un alfa que sube y
            //  baja en ese mismo período (el brillo de la estrella caída).
            // ============================================================
            try
            {
                var texEstrella = Terraria.GameContent.TextureAssets.Item[Item.type].Value;
                Vector2 centroP = Item.Center - Main.screenPosition;
                float ciclo = Main.GlobalTimeWrappedHourly * 60f / 80f;   // 80 t como vanilla
                float brillo = 0.5f + 0.5f * MathF.Sin(ciclo * MathHelper.TwoPi);
                VFXCore.AbrirAdditive();
                spriteBatch.Draw(texEstrella, centroP, null,
                    new Color(255, 244, 200) * (0.55f * brillo), 0f,
                    texEstrella.Size() * 0.5f, scale * 1.04f, SpriteEffects.None, 0f);
                VFXCore.CerrarLoteSiAbierto();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("EstrellaFugaz.Titilado", exRegistro); }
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
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("EstrellaFugaz.Suelo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
        }
    }
}
