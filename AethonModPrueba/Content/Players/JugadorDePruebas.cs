using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Players
{
    /// <summary>
    /// JugadorDePruebas — VERSIÓN DE PRUEBA (AethonModPrueba).
    ///
    /// LA REGLA DE ESTA VERSIÓN: nada se entrega al empezar. Ni esencias, ni
    /// el cofre del arsenal con sus bolsas, ni armas de regalo, ni muñecos.
    /// CERO items del mod en el inventario del jugador nuevo: el único camino
    /// es el normal — en la primera noche llega la bruma con el grimorio
    /// dormido (La Llegada, LaCaidaSistema), el jugador lo toma y desde
    /// entonces las criaturas sueltan esencias (EsenciaCorruptaDrops), con las
    /// que se fabrican el muñeco negro y el altar de la Consagración.
    ///
    /// (En la versión real del repositorio este mismo archivo reparte un kit
    /// de pruebas. Las dos carpetas son proyectos independientes: lo que
    /// cambia aquí no afecta a la otra.)
    /// </summary>
    public class JugadorDePruebas : ModPlayer
    {
        public override void OnEnterWorld()
        {
            // LA VERSIÓN DE PRUEBA NO REGALA NADA: vacío a propósito.
        }
    }
}
