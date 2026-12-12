using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.VFX
{
    /// <summary>
    /// SistemaDeHaces — v6.222 — EL REGISTRO DE LAS CONDUCTAS DE LA LIBRERÍA
    /// ÚNICA DE HACES.
    ///
    /// Las conductas (<see cref="ConductaDeHaz"/>) viajan dentro del proyectil
    /// del haz como un número (ai[1]). Para que ese número signifique lo mismo
    /// en todas las máquinas de una partida, se registran AQUÍ, en el mismo
    /// orden, al cargar el mod: primero las tres de la Ira (grimorio, arma y
    /// jefe) y después las de las armas de la librería.
    ///
    /// Aquí vive también LA MÚSICA QUE BAJA: mientras un haz con perfil
    /// «baja la música» está vivo, la banda sonora se queda al 70 % (el
    /// contrato del rayo concentrado, ahora para cualquier haz de la casa).
    /// </summary>
    public class SistemaDeHaces : ModSystem
    {
        public override void OnModLoad()
        {
            // ── LA IRA DE UN SER EXTERIOR ───────────────────────────────────
            Efectos.Conducto.Registrar(new ConductaIraDelGrimorio());
            Efectos.Conducto.Registrar(new ConductaIraDelArma());
            Efectos.Conducto.Registrar(new ConductaIraDelJefe());

            // ── LAS TRES VERSIONES DE LA IRA (v6.222) ──────────────────────
            Efectos.Conducto.Registrar(new ConductaIraDelAlba());
            Efectos.Conducto.Registrar(new ConductaIraDelEclipse());
            Efectos.Conducto.Registrar(new ConductaIraDelMarea());

            // ── LAS DOCE ARMAS DE HAZ DE LA LIBRERÍA COMBINADA (v6.222) ───
            // El orden es fijo: el número de cada conducta viaja en ai[1].
            Efectos.Conducto.Registrar(new ConductaAgujaDelCometa());
            Efectos.Conducto.Registrar(new ConductaPrismaDeLosSieteAngulos());
            Efectos.Conducto.Registrar(new ConductaSerpienteDeTinta());
            Efectos.Conducto.Registrar(new ConductaLatigoDeCometa());
            Efectos.Conducto.Registrar(new ConductaOjoIzquierdoDelEspejo());
            Efectos.Conducto.Registrar(new ConductaOjoDerechoDelEspejo());
            Efectos.Conducto.Registrar(new ConductaColumnaDelCielo());
            Efectos.Conducto.Registrar(new ConductaVeredictoDelAlba());
            Efectos.Conducto.Registrar(new ConductaHiloQueCose());
            Efectos.Conducto.Registrar(new ConductaTruenoDelEco());
            Efectos.Conducto.Registrar(new ConductaPenduloEmpapado());
            Efectos.Conducto.Registrar(new ConductaBrujulaQueFija());
            Efectos.Conducto.Registrar(new ConductaRelojDeLasDosLunas());

            // ── EL JEFE AETHON RECUERDO TAMBIÉN DISPARA LA IRA (v6.222) ────
            // La carta: «el tambien debe usar la Ira de un ser exterior». Sus
            // seis haces viejos se retiran; estas son sus conductas, con los
            // tiempos y los daños de siempre. Al FINAL del catálogo: el
            // número de cada conducta viaja en ai[1] y las de arriba ya
            // tienen los suyos.
            Efectos.Conducto.Registrar(new ConductaIraConcentradaDelRecuerdo());
            Efectos.Conducto.Registrar(new ConductaIraDelSueno());
            Efectos.Conducto.Registrar(new ConductaIraDeLaRueda(0f, 230f, 0.015f));   // el modelo de la rueda: los renglones nacen con su ángulo en la rotación
            Efectos.Conducto.Registrar(new ConductaIraDeLaRejilla());   // el modelo de la rejilla: sus doce líneas nacen ya en su sitio (boca y rumbo en el proyectil)
            Efectos.Conducto.Registrar(new ConductaIraDelFaro());

            On_Main.UpdateAudio += BajarLaMusica;
        }

        /// <summary>Registra las conductas de las armas (lo llama el sistema
        /// de las armas de la librería al cargar el mod).</summary>
        public static void RegistrarConductas(IEnumerable<ConductaDeHaz> conductas)
        {
            foreach (ConductaDeHaz conducta in conductas)
                Efectos.Conducto.Registrar(conducta);
        }

        public override void OnModUnload()
        {
            On_Main.UpdateAudio -= BajarLaMusica;
            Efectos.Conducto.Vaciar();
        }

        /// <summary>LA MÚSICA −30 % MIENTRAS VIVE UN HAZ DE LA CASA: se mira
        /// el haz vivo con mayor envolvente y se aplica una sola vez.</summary>
        private void BajarLaMusica(On_Main.orig_UpdateAudio orig, Main self)
        {
            orig(self);

            float mayor = 0f;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.ModProjectile is not HazDeLaLibreria haz) continue;
                if (haz.BajaLaMusica && haz.EnvolventeDeMusica > mayor)
                    mayor = haz.EnvolventeDeMusica;
            }
            if (mayor <= 0f) return;

            for (int i = 0; i < Main.musicFade.Length; i++)
            {
                float vol = Main.musicFade[i] * Main.musicVolume * (1f - mayor * 0.3f);
                float tempFade = Main.musicFade[i];
                Main.audioSystem.UpdateCommonTrackTowardStopping(i, vol, ref tempFade, Main.musicFade[i] > 0.15f);
            }
        }
    }
}
