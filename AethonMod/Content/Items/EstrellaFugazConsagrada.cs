using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Items
{
    // ======================================================================
    //  EstrellaFugazConsagrada — v6.185 — LA ESTRELLA FUGAZ CONSAGRADA (la
    //  letra del ataque básico del grimorio: «los requisitos de ese nivel
    //  de despertar deben incluir cierta cantidad de Estrellas Fugaces […]
    //  el grimorio solo comera las estrellas fugaces consagradas, y estas
    //  estrellas consagradas no desaparecen por el dia»).
    //
    //  v6.186 — EL SPRITE DE VERDAD (la letra: «la estrella fugaz consagrada
    //  solo es un circulo amarillo, el item debe verse en el inventario como
    //  la estrella fugaz normal, solo debe tener un pequeño resplandor
    //  morado negro en los bordes de la estrella, pero al soltarla y dejar
    //  que caiga fuera la estrella se debe ver igual que la del juego pero
    //  con el brillo de los soles runicos en su sprite titilando
    //  lentamente»): el sprite REAL de Terraria (la wiki: 22×24, 14 frames)
    //  reconstruido en la TIRA de vanilla — DrawAnimationVertical(5, 8) con
    //  PingPong, el mismo titilado del juego — y cada frame con LA SILUETA
    //  dilatada 1 px en morado oscuro DETRÁS del original, ambos centrados
    //  (tools/tc_sprite_estrella_v6186.py). En el mundo: el anillo rúnico
    //  del sol dorado (SigiloLib.AnilloRunico — el brillo de los soles
    //  rúnicos) girando despacio y titilando.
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
        public override void SetStaticDefaults()
        {
            // EL TITILADO DE VANILLA (decompile Main.InitializeItemAnimations:
            // RegisterItemAnimation(75, new DrawAnimationVertical(5, 8) {
            // PingPong = true }) — la estrella fugaz del juego anima su icono
            // con 5 frames a 8 t): la misma cadencia, el mismo ping-pong.
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(5, 8)
            {
                PingPong = true
            });
        }

        public override void SetDefaults()
        {
            // el tamaño de vanilla (Item 75: 22×24)
            Item.width = 22;
            Item.height = 24;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.Quest;
            Item.value = 0;
        }

        // EL BRILLO DE LOS SOLES RÚNICOS en el suelo (la letra: «con el
        // brillo de los soles runicos en su sprite titilando lentamente»):
        // un anillo rúnico dorado pequeño girando despacio alrededor de la
        // estrella caída, con SU latido lento (3,2 s por ciclo).
        public override void PostDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor,
            float rotation, float scale, int whoAmI)
        {
            if (Main.netMode == NetmodeID.Server || Main.dedServ) return;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float time = Main.GlobalTimeWrappedHourly;
                float late = 0.62f + 0.38f * (0.5f + 0.5f * MathF.Sin(time * 1.95f));   // titila lento
                Vector2 centro = Item.Center - Main.screenPosition;
                float r = 16f * scale;
                VFXCore.Begin();
                SigiloLib.AnilloRunico(centro, r, r * 0.36f, -0.55f,
                    time * 0.26f, 8, Math.Max(r / 52f, 0.22f) * 1.4f,
                    time, 0, SigiloLib.CuerpoOro, SigiloLib.PuntaOro, late);
                // el velo dorado que la abraza
                spriteBatch.Draw(VFXCore.SoftGlow, centro, null,
                    new Color(255, 205, 92) * (0.16f * late), 0f,
                    VFXCore.SoftGlow.Size() * 0.5f, new Vector2(0.55f, 0.55f) * scale,
                    SpriteEffects.None, 0f);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("EstrellaFugaz.Suelo", exRegistro); }
            VFXCore.ReabrirLoteVanilla();
        }
    }
}
