using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;   // entry.Info es una List<>
using Terraria.GameContent.Bestiary;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Bestiary
{
    public class ElementoFondoBestiarioInterior : IBestiaryInfoElement,
        IBestiaryBackgroundImagePathAndColorProvider
    {
        public Color? GetBackgroundColor() => new Color(198, 178, 236);
        public string GetBackgroundImagePath() => "AethonModPrueba/Content/UI/FondoBestiarioInterior";
        public ReLogic.Content.Asset<Microsoft.Xna.Framework.Graphics.Texture2D> GetBackgroundImage()
            => ModContent.Request<Microsoft.Xna.Framework.Graphics.Texture2D>("AethonModPrueba/Content/UI/FondoBestiarioInterior");
        public Terraria.UI.UIElement ProvideUIElement(BestiaryUICollectionInfo info) => null;
    }
}
