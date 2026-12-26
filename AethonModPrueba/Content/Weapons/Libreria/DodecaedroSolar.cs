using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.Weapons.Libreria
{
    /// <summary>
    /// DodecaedroSolar — v6.230 — EL DODECAEDRO SOLAR: la varita dorada que
    /// dispara el sol rúnico de la casa dentro de su dodecaedro de DOCE
    /// VENTANAS PENTAGONALES despegadas y abiertas, cada una mirando a un
    /// espacio cálido con su propio paralaje; al herir a alguien el conjunto
    /// queda colgado de su víctima y la golpea hasta tres veces (una cada 22
    /// ticks), luego las ventanas se cierran sobre el sol, el conjunto BRILLA
    /// y ESTALLA en área sobre ella.
    ///
    /// La regla de la casa: toda arma nueva llega al jugador (la bolsa de los
    /// efectos y el regalo al entrar al mundo).
    /// </summary>
    public class DodecaedroSolar : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<DodecaedroSolarProyectil>();
        protected override int Daño => 30;
        protected override int Uso => 20;               // el pulso del sol
        protected override float Retroceso => 3f;
        protected override float Velocidad => 5f;       // LENTA: la deriva del sol
        protected override int Mana => 10;
        /// <summary>Los sonidos de la casa (los sintetizó
        /// tools/gen_sonidos_dodecaedro_v6230.py): el latido del sol al
        /// lanzar el dodecaedro, con su gong.</summary>
        protected override SoundStyle Sonido => new SoundStyle("AethonModPrueba/Content/Sounds/DodecaedroSolar_Uso", SoundType.Sound)
        {
            Pitch = 0.05f,
            MaxInstances = 1,
        };

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.rare = ItemRarityID.Pink;          // la forma nueva del sol
            Item.value = Item.buyPrice(0, 2, 0, 0);
        }
    }
}
