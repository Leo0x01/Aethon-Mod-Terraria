using System.Collections.Generic;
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
