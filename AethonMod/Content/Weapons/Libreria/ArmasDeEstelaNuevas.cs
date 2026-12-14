using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// El SET NUEVO de armas de estela — v6.224.
    ///
    /// LA LETRA: «las nuevas armas se ven horribles borralas todas […] y
    /// crea un nuevo set de armas, asegurate de usar texturas diferentes
    /// siempre usas las mismas y tenemos muchas texturas en el proyecto
    /// para elegir para nuevas armas».
    ///
    /// El set viejo (las veintisiete de la v6.221–v6.223) se retiró
    /// entero. Estas son las DIEZ nuevas, cada una con UNA TEXTURA DEL
    /// PROYECTO QUE NINGUNA CLASE HABÍA USADO (los dibujos de esta misma
    /// carpeta que estaban guardados sin que nadie los vistiera) y una
    /// conducta distinta:
    ///
    ///   1. EL VEREDICTO DEL ALBA          — VeredictoDelAlba: el anillo
    ///                                        solar que gira alrededor de
    ///                                        su presa mientras vive
    ///   2. EL TRUENO DEL ECO              — TruenoDelEco: el dardo que
    ///                                        atraviesa y vuelve a herir
    ///                                        doce ticks después
    ///   3. LA COLUMNA DEL CIELO           — ColumnaDelCielo: tres rayos
    ///                                        que caen y estallan en el suelo
    ///   4. LOS OJOS DEL ESPEJO            — OjosDelEspejo: el ojo que
    ///                                        renace detrás de quien lo recibió
    ///   5. LA VELA DEL ALBA               — VelaDelAlba: la llama que
    ///                                        persigue a su presa
    ///   6. EL CUERNO DE LA MAREA         — CuernoDeLaMarea: la onda que
    ///                                        empuja a los enemigos
    ///   7. EL RELOJ DE LAS DOS LUNAS     — RelojDeLasDosLunas: la pesa
    ///                                        que oscila y barre el suelo
    ///   8. EL ABANICO DE PLUMAS           — AbanicoDePlumas: la pluma
    ///                                        que marea en S
    ///   9. EL PRISMA DE LOS SIETE ÁNGULOS — PrismaDeLosSieteAngulos: la
    ///                                        nube que hiere por roce
    ///  10. EL ARPA DE ESTRELLAS           — ArpaDeEstrellas: la nota que
    ///                                        rebota en los muros
    ///
    /// Los proyectiles viven en Projectiles/Libreria/EstelasDeLasArmas.cs
    /// (las conductas están contadas en su cabecera).
    /// </summary>
    public class VeredictoDelAlba : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<VeredictoDelAlbaProyectil>();
        protected override int Daño => 26;
        protected override int Uso => 26;
        protected override float Retroceso => 2f;
        protected override float Velocidad => 12f;
        protected override int Mana => 6;
    }

    public class TruenoDelEco : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<TruenoDelEcoProyectil>();
        protected override int Daño => 30;
        protected override int Uso => 24;
        protected override float Retroceso => 3f;
        protected override float Velocidad => 14f;
        protected override int Mana => 6;
    }

    public class ColumnaDelCielo : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<ColumnaDelCieloProyectil>();
        protected override int Daño => 22;
        protected override int Uso => 34;
        protected override float Retroceso => 3f;
        protected override float Velocidad => 9f;
        protected override int Mana => 9;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockBack)
        {
            // LA COLUMNA: tres rayos escalonados — el arma apunta al cielo y el
            // cielo contesta donde estaba el cursor. El escalonado vive SOLO en
            // la ai[0] (i×9: el rayo se alza 16 px más por tick de espera y
            // llega 9 ticks después); recortar timeLeft aquí mataba al rayo
            // que aún volaba (llegaba «muerto» y sin estallar).
            for (int i = 0; i < 3; i++)
            {
                Projectile p = Projectile.NewProjectileDirect(source,
                    Main.MouseWorld + new Vector2(Main.rand.Next(-40, 41), 0f),
                    velocity, type, damage, knockBack, player.whoAmI, i * 9f);
                p.netUpdate = true;
            }
            return false;
        }
    }

    public class OjosDelEspejo : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<OjosDelEspejoProyectil>();
        protected override int Daño => 28;
        protected override int Uso => 24;
        protected override float Retroceso => 2.5f;
        protected override float Velocidad => 10f;
        protected override int Mana => 6;
    }

    public class VelaDelAlba : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<VelaDelAlbaProyectil>();
        protected override int Daño => 24;
        protected override int Uso => 18;
        protected override float Retroceso => 1.5f;
        protected override float Velocidad => 11f;
        protected override int Mana => 5;
    }

    public class CuernoDeLaMarea : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<CuernoDeLaMareaProyectil>();
        protected override int Daño => 22;
        protected override int Uso => 30;
        protected override float Retroceso => 5f;
        protected override float Velocidad => 5f;
        protected override int Mana => 7;
    }

    public class RelojDeLasDosLunas : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<RelojDeLasDosLunasProyectil>();
        protected override int Daño => 25;
        protected override int Uso => 28;
        protected override float Retroceso => 3f;
        protected override float Velocidad => 6f;
        protected override int Mana => 6;
    }

    public class AbanicoDePlumas : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<AbanicoDePlumasProyectil>();
        protected override int Daño => 27;
        protected override int Uso => 22;
        protected override float Retroceso => 2f;
        protected override float Velocidad => 13f;
        protected override int Mana => 5;
    }

    public class PrismaDeLosSieteAngulos : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<PrismaDeLosSieteAngulosProyectil>();
        protected override int Daño => 20;
        protected override int Uso => 36;
        protected override float Retroceso => 1f;
        protected override float Velocidad => 4f;
        protected override int Mana => 8;
    }

    public class ArpaDeEstrellas : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<ArpaDeEstrellasProyectil>();
        protected override int Daño => 23;
        protected override int Uso => 19;
        protected override float Retroceso => 2f;
        protected override float Velocidad => 12f;
        protected override int Mana => 5;
    }
}
