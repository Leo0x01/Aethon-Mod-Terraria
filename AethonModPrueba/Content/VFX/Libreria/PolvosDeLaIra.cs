using System;
using Microsoft.Xna.Framework;
using Terraria;
using AethonModPrueba.Content.Dusts;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// PolvosDeLaIra — v6.232 — LOS DOS POLVOS PEQUEÑOS DE LA IRA DE UN SER
    /// EXTERIOR (la carta: «a el ataque ira de un ser exterior del grimorio y
    /// los jefes dale tambien el polvo PolvoBrasaDeHaz.png y
    /// PolvoEstrellaVacio.png»).
    ///
    /// Mientras el conducto dispara suelta, a lo largo del haz y DENTRO de su
    /// cuerpo, dos polvos menudos: la BRASA de cuatro puntas teñida con el
    /// color del tramo donde nace (PolvoBrasaDeHaz) y la ESTRELLITA de siete
    /// puntas del vacío, en sus morados de siempre (PolvoEstrellaVacio). Los
    /// dos PEQUEÑOS: la brasa nace a 0,30-0,50 de escala (9-16 px) y la
    /// estrella a 0,50-0,80 (se dibuja a 0,3 de su escala: 5-8 px).
    ///
    /// Lo usan la Ira del grimorio (su proyectil propio,
    /// <see cref="Projectiles.Definitivas.HazDeLaIraDeUnSerExteriorProyectil"/>)
    /// y las de los jefes (sus conductas), cada una en su turno de
    /// actualización: el polvo nace en la IA, nunca en el dibujo. Las runas
    /// diminutas del conducto (v6.224) siguen a SU compás, aparte.
    /// </summary>
    public static class PolvosDeLaIra
    {
        /// <summary>Suelta «pares» pares de polvo (una brasa y una estrella
        /// por par) por el conducto de este frame. «empuje» es la velocidad
        /// lateral con la que nacen.</summary>
        public static void Sembrar(Efectos.Trazo trazo, int pares = 1, float empuje = 1f)
        {
            if (Main.dedServ || trazo == null || trazo.Perfil == null || pares <= 0) return;
            PerfilDeHaz perfil = trazo.Perfil;
            float fin = trazo.Carga + trazo.Laser;
            for (int i = 0; i < pares; i++)
            {
                // LA BRASA: por el cuerpo entero (hasta el 82 % del conducto,
                // como el polvo común de la librería), avivada hacia el blanco.
                float u = Main.rand.NextFloat() * 0.82f;
                PuntoDelConducto(trazo, u, 0.85f, out Vector2 pos, out Vector2 eje, out Vector2 perp);
                Color color = Color.Lerp(perfil.ColorEn(trazo.Reloj - u * perfil.Ciclo), new Color(255, 246, 255), 0.35f);
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(pos,
                    perp * Main.rand.NextFloat(-1f, 1f) * empuje - eje * 0.3f, color,
                    Main.rand.NextFloat(0.30f, 0.50f));

                // LA ESTRELLITA DEL VACÍO: más cerca de la boca (el vacío mana
                // del nacimiento), con sus morados.
                u = Main.rand.NextFloat() * 0.62f;
                PuntoDelConducto(trazo, u, 0.7f, out pos, out eje, out perp);
                PolvoDeLaLibreria.Soltar<PolvoEstrellaVacio>(pos,
                    perp * Main.rand.NextFloat(-0.6f, 0.6f) * empuje - eje * 0.2f,
                    PolvoEstrellaVacio.Tono(), Main.rand.NextFloat(0.50f, 0.80f));
            }
        }

        /// <summary>Un punto DENTRO del cuerpo del conducto en la fracción «u»
        /// (0 = boca, 1 = punta), con el eje y la perpendicular del haz en
        /// ese punto (el haz puede tener camino propio: el eje se mide ahí).</summary>
        private static void PuntoDelConducto(Efectos.Trazo trazo, float u, float dentro,
            out Vector2 pos, out Vector2 eje, out Vector2 perp)
        {
            pos = Efectos.Conducto.PuntoEn(trazo, u);
            Vector2 despues = Efectos.Conducto.PuntoEn(trazo, MathF.Min(1f, u + 0.01f));
            eje = despues != pos ? Vector2.Normalize(despues - pos) : trazo.Rumbo.ToRotationVector2();
            perp = eje.RotatedBy(MathHelper.PiOver2);
            float semi = MathF.Min(Efectos.Conducto.AnchoDe(trazo.Perfil, u, trazo.Tiempo,
                trazo.TamañoReal, trazo.Carga + trazo.Laser), 220f);
            pos += perp * (semi * Main.rand.NextFloat(-dentro, dentro));
        }
    }
}
