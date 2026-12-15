// AethonArnes/V6222.cs — EL BANCO DE LA v6.222 (solo sandbox; NUNCA se publica).
//
// LA LETRA: «crea nuevas armas al menos 20 con esta nueva libreria combinada
// y asegurate de que cada arma se comporte diferente e incluye la mayor
// cantidad de efectos posibles» · «todas las nuevas armas ponlas en la misma
// bolsa y daselas al jugador» · «analiza los mensajes de muerte causadas por
// el mod y arreglalos».
//
// Un modo, de servidor (este sandbox no tiene gráficos: el SpriteBatch de FNA
// no se crea, así que no hay fotogramas):
//   armas222 — sin jefe. (1) Lo estático: la referencia (la Ira de un Ser
//              Exterior del arma, del grimorio y del jefe), los textos de
//              muerte YA COMPUESTOS por el juego en español y en inglés, las
//              recetas, la bolsa de 34 (las 33 de la v6.222 más el Cubo Solar
//              Tardío de la v6.223) y las 30 estelas. (2) La entrega real
//              al entrar al mundo. (3) La bolsa al abrirse. (4) Las 26 armas
//              una a una: nacen por el Shoot de su propio ítem y corren su IA
//              de verdad contra muñecos sujetos, con el daño resuelto por el
//              propio juego (la puerta del dueño: véase DanarComoDueno221).
//
// LO QUE ESTE BANCO NO PUEDE VER: en un servidor dedicado la conducta del
// haz no lee el cursor (MandaElCursor exige la máquina del dueño), así que
// las armas que persiguen al ratón corren aquí con el rumbo del nacimiento;
// el polvo, las luces, el sonido y el dibujo solo existen en el cliente.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Weapons.Libreria;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static readonly List<int> _v222Muñecos = new List<int>();

        private static readonly int[] _v222Golpes = new int[8];          // golpes que recibió cada muñeco (todo StrikeNPC)

        private static readonly HashSet<PerfilDeHaz> _v222Perfiles = new HashSet<PerfilDeHaz>();

        internal static void AnotarGolpe222(NPC npc)
        {
            if (npc == null) return;
            int k = _v222Muñecos.IndexOf(npc.whoAmI);
            if (k >= 0 && k < _v222Golpes.Length) _v222Golpes[k]++;
        }

        private static bool CambiarIdioma222(GameCulture.CultureName nombre)
        {
            try
            {
                LanguageManager.Instance.SetLanguage(GameCulture.FromCultureName(nombre));
                return Language.ActiveCulture.Name == GameCulture.FromCultureName(nombre).Name;
            }
            catch (Exception ex)
            {
                AvisoUnaVez("idioma222", "v6.222: el juego no cambió de idioma: " + ex.Message);
                return false;
            }
        }

        private static readonly Regex Tecnico222 = new Regex("[a-z][A-Z]|Projectile|Proj\\b|^NPC", RegexOptions.Compiled);

        private static void Quitar222(Player p, int tipo)
        {
            for (int i = 0; i < 58; i++)
                if (p.inventory[i] != null && p.inventory[i].type == tipo) p.inventory[i].TurnToAir();
            for (int i = 0; i < Main.maxItems; i++)
                if (Main.item[i] != null && Main.item[i].active && Main.item[i].type == tipo) Main.item[i].active = false;
        }

        private static int Total222(Player p, int tipo) => CuentaEnInventario221(p, tipo) + CuentaEnElSuelo221(tipo);

    }

    /// <summary>
    /// EL CONTADOR DE GOLPES DEL BANCO DE LA v6.222: cuenta los golpes de
    /// choque que el juego resuelve sobre un muñeco (proyectil o ítem). El
    /// golpe manual de las estelas no pasa por aquí: ese se ve por la vida
    /// que pierde el muñeco (PerdioVida222).
    /// </summary>
    public class GolpesDelArnes6222 : GlobalNPC
    {
        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone) => ArnesSistema.AnotarGolpe222(npc);

        public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone) => ArnesSistema.AnotarGolpe222(npc);

    }
}
