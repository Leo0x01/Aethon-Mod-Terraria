using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// v6.243 — LA LIMPIEZA ENTRE MUNDOS (hallazgo A12 de la
    /// auditoría): los estáticos de diagnóstico del cine de las
    /// brumas, de la familia del sello y del haz no se reiniciaban
    /// al salir de un mundo — cruzaban al siguiente. Este sistema
    /// los devuelve a cero.
    /// </summary>
    public class LimpiezaDeDiagnosticoSistema : ModSystem
    {
        public override void OnWorldUnload()
        {
            try
            {
                global::AethonModPrueba.Content.Projectiles.Jefes.BrumaDeLaMuerteProyectil.ReiniciarDiagnostico();
                global::AethonModPrueba.Content.Projectiles.Jefes.ProyectilDelSello.ReiniciarDiagnostico();
                global::AethonModPrueba.Content.Projectiles.Jefes.HazDelSelloProyectil.ReiniciarGolpes();
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("LimpiezaDeDiagnosticoSistema", exRegistro); }
        }
    }
}
