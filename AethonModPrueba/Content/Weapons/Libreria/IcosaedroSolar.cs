using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.Weapons.Libreria
{
    /// <summary>
    /// IcosaedroSolar — v6.231 — EL ICOSAEDRO SOLAR: la tercera figura de la
    /// familia (la carta: «crea una 3ra figura geometrica esta vez un
    /// icosaedro, el arma se llamara Icosaedro Solar, ya sabes mismo
    /// patron»). La varita dispara el sol rúnico de la casa dentro de su
    /// icosaedro de VEINTE VENTANAS TRIANGULARES despegadas y abiertas, cada
    /// una mirando el espacio con su propio paralaje, con dos anillos
    /// rúnicos abrazándolo por fuera; al herir a alguien el conjunto queda
    /// colgado de su víctima y la golpea hasta tres veces (una cada 22
    /// ticks), luego las ventanas se cierran sobre el sol, el conjunto
    /// BRILLA y ESTALLA en área sobre ella.
    ///
    /// La regla de la casa: toda arma nueva llega al jugador (la bolsa de
    /// los efectos y el regalo al entrar al mundo).
    /// </summary>
    public class IcosaedroSolar : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<IcosaedroSolarProyectil>();
        protected override int Daño => 34;
        protected override int Uso => 20;               // el pulso del sol rúnico
        protected override float Retroceso => 3f;
        protected override float Velocidad => 5f;       // LENTA: la deriva del sol
        protected override int Mana => 10;
        /// <summary>Los sonidos de la casa (los sintetizó
        /// tools/gen_sonidos_icosaedro_v6231.py): el campanilleo de cristal
        /// que lanza el icosaedro.</summary>
        protected override SoundStyle Sonido => new SoundStyle("AethonModPrueba/Content/Sounds/IcosaedroSolar_Uso", SoundType.Sound)
        {
            Pitch = 0.05f,
            MaxInstances = 1,
        };

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.rare = ItemRarityID.Pink;          // la tercera hermana
            Item.value = Item.buyPrice(0, 2, 0, 0);
        }
    }
}
