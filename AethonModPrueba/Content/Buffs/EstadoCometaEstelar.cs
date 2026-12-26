using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Buffs
{
    /// <summary>
    /// v5.99 — Buff de EL COMETA ESTELAR (minion invocador).
    ///
    /// Patrón del arsenal (CosmicOrb/EstadoMedusaNebular): aparece mientras
    /// el cometa siga vivo; se elimina solo si ya no queda ninguno, y el
    /// propio cometa lo refresca cada tick.
    /// </summary>
    public class EstadoCometaEstelar : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.ownedProjectileCounts[
                    ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.SirvienteDeCometaEstelar>()] == 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
            }
            else
            {
                player.buffTime[buffIndex] = 18000;
            }
        }

        // ================================================================
        //  v6.51.12 — LA DESPEDIDA LEGÍTIMA (la letra del usuario: «solo
        //  se deben desactivar si el jugador los quita usando su buff de
        //  minion»): el CLIC DERECHO en ESTE icono despide al escuadrón
        //  entero (se disuelven en tinta). Es la ÚNICA despedida que
        //  queda — la barra de buffs llena ya NO los mata (ver
        //  EscuadronUtil: la cura de la desinvocación silenciosa).
        // ================================================================
        public override bool RightClick(int buffIndex)
        {
            try
            {
                global::AethonModPrueba.Content.Systems.EscuadronUtil.Despedir(
                    ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.SirvienteDeCometaEstelar>());
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EstadoCometaEstelar", exRegistro); }
            return true;   // y el buff se cancela (vanilla lo retira)
        }
    }
}
