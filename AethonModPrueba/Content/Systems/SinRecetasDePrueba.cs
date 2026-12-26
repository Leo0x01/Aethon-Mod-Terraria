using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  SinRecetasDePrueba — VERSIÓN DE PRUEBA: TODAS las recetas del mod
    //  mueren menos las DOS del camino de verdad:
    //
    //   · EL MUÑECO NEGRO (5 maderas + 5 esencias del Eterno): el muñeco de
    //     entrenamiento que recibe los ataques del grimorio.
    //   · EL ALTAR DE LA CONSAGRACIÓN (20 piedra + 2 estrellas caídas + 1
    //     diamante): en el altar se consagra el Tomo de hechizos (el que
    //     vende el Mago) pagando sus esencias, y nace EL LIBRO CONSAGRADO
    //     (la consagración es el sistema propio del altar,
    //     IUAltarDeOfrendas.ConsagrarElTomo — no es una receta, así que
    //     queda intacta).
    //
    //  Todo lo demás (las bolsas, las armas, las alas, las investigaciones…)
    //  ya no se fabrica en esta versión.
    // ======================================================================
    public class SinRecetasDePrueba : ModSystem
    {
        public override void PostAddRecipes()
        {
            int muñeco = ModContent.ItemType<global::AethonModPrueba.Content.Items.Llamados.MunecoNegro>();
            int altar = ModContent.ItemType<global::AethonModPrueba.Content.Items.Altar.AltarDeOfrendas>();
            for (int i = 0; i < Recipe.maxRecipes; i++)
            {
                Recipe r = Main.recipe[i];
                if (r?.Mod?.Name != "AethonModPrueba") continue;   // sólo las recetas DE ESTE mod
                if (r.createItem.type == muñeco || r.createItem.type == altar) continue;
                if (!r.Disabled) r.DisableRecipe();
            }
        }
    }
}
