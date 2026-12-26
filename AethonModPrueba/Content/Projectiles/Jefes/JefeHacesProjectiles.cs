using Microsoft.Xna.Framework;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    // =====================================================================
    //  v6.222 — LOS SEIS HACES VIEJOS DEL DIOS, RETIRADOS. La carta del
    //  usuario: «el tambien debe usar la Ira de un ser exterior» — el jefe
    //  Aethon Recuerdo dispara AHORA sus seis haces (los seis renglones, el
    //  rayo concentrado, la mirada, la rejilla del cielo, el rayo de
    //  prueba C y el faro del veredicto) con la librería única de haces
    //  (HazDeLaLibreria), con la luz de la Ira de un Ser Exterior y sus
    //  conductas nuevas (Content/VFX/Libreria/ConductasDelRecuerdo.cs).
    //  Sus clases viejas (JefeRenglonesProj, JefeRC2Proj, JefeMiradaProj,
    //  JefeMiradaCieloProj, JefePruebaCProj y JefeVeredictoProj) murieron
    //  aquí, con esta purga.
    // =====================================================================

    // =====================================================================
    //  v6.122 — LA LEY DE LA RAMPA DE VIDA (la letra del usuario: «sus
    //  hazes siempre terminan y empiezan en un corte brusco, sin
    //  efectos"): NINGÚN haz nace ni muere de golpe — el NACIMIENTO y la
    //  MUERTE son 20 ticks de respiración (smoothstep: la luz se enciende
    //  y se apaga como la luz de verdad), multiplicados en TODO el dibujo
    //  vía Efectos.Haces.IntensidadGlobal. La sigue usando el Tajo del
    //  Vacío (Content/Weapons/Definitivas/TajoDelVacio.cs).
    // =====================================================================
    internal static class HacesVida
    {
        /// <summary>La rampa 0→1→0 de la vida del haz: nace en [borde]
        /// ticks, muere en los últimos [borde] antes de [fin].</summary>
        internal static float Rampa(float t, float fin, float borde = 20f)
        {
            float nace = MathHelper.Clamp((t - 1f) / borde, 0f, 1f);
            float muere = MathHelper.Clamp((fin - t) / borde, 0f, 1f);
            nace = nace * nace * (3f - 2f * nace);
            muere = muere * muere * (3f - 2f * muere);
            return nace * muere;
        }
    }
}
