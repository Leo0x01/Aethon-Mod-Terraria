using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Buffs
{
    /// <summary>
    /// EstadoFragmentoSupernova — v6.41 — EL BUFF DEL FRAGMENTO.
    ///
    /// Aparece en la zona de buffs del jugador mientras la singularidad
    /// alada viva a su lado. El propio minion lo sostiene (el patrón de
    /// la cría estelar: su IA lo refresca cada tick).
    /// </summary>
    public class EstadoFragmentoSupernova : ModBuff
    {
        public override void SetStaticDefaults()
        {
            // DisplayName y Description se cargan desde Localization.
            Main.buffNoTimeDisplay[Type] = true;   // sin timer (como los minions)
            Main.buffNoSave[Type] = true;          // no se guarda (se recrea al invocar)
        }

        public override void Update(Player player, ref int buffIndex)
        {
            // El buff vive mientras haya fragmentos activos.
            if (player.ownedProjectileCounts[
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.SirvienteDeFragmentoSupernova>()] == 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
            }
            else
            {
                // El timer nunca se agota (el fragmento lo sostiene).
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
                    ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.SirvienteDeFragmentoSupernova>());
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EstadoFragmentoSupernova", exRegistro); }
            return true;   // y el buff se cancela (vanilla lo retira)
        }
    }
}
