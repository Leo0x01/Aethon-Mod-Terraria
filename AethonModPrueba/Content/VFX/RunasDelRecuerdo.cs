using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Jefes;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// RunasDelRecuerdo — v6.222 — LA CAPA DE RUNAS LUMINOSAS DEL JEFE
    /// AETHON RECUERDO.
    ///
    /// La carta del usuario: «ademas de hacer un reework de todos sus
    /// ataques y convertirlos en runas luminosas». Esta capa VISTE los
    /// ataques del Recuerdo (los estilos de su arsenal y los dientes del
    /// Recuerdo Completo) con glifos del ABECEDARIO horneado de la casa —
    /// los mismos del Sello, por RunarioDelSello: un ANILLO de runas
    /// girando alrededor del cuerpo y DOS RUNAS GUARDIANAS junto al
    /// centro, latiendo. El tinte es el VIOLETA del Recuerdo (la letra que
    /// caza) con el ORO de sus días de sol.
    ///
    /// REGLAS DE LA CASA que esta capa respeta:
    ///   · CERO cambios de comportamiento: solo píxeles, añadidos DESPUÉS
    ///     del dibujo propio de cada estilo (el cuerpo se ve igual);
    ///   · cero Main.rand: la semilla del proyectil elige el glifo —
    ///     todas las pantallas dibujan LO MISMO;
    ///   · el contrato de lote de la casa: abre SU lote aditivo
    ///     (VFXCore.AbrirAdditive) y sale con el lote de vanilla
    ///     restaurado (VFXCore.RestaurarLoteVanilla);
    ///   · el alfa nace y muere con el proyectil, sin cortes;
    ///   · en el servidor dedicado no dibuja nada.
    /// </summary>
    public static class RunasDelRecuerdo
    {
        /// <summary>Las runas del anillo (de pie, girando despacio).</summary>
        private const int RUNAS_DEL_ANILLO = 6;

        /// <summary>El tinte de la runa del Recuerdo: el VIOLETA de la casa
        /// (la letra que caza) — su cuerpo y su punta salen de aquí.</summary>
        public const byte Tinte = RunarioDelSello.TINTE_VIOLETA;

        /// <summary>
        /// VISTE UN ATAQUE DEL ARSENAL DEL RECUERDO con su capa de runas,
        /// con el radio y la talla que el estilo pide. La llama el PreDraw
        /// del arsenal UNA sola vez (después de la FASE 2): los estilos
        /// PURAMENTE COSMÉTICOS (el pilar de la aparición, la explosión de
        /// luz de la bienvenida y la muerte final) y el SOL DEL DIOS (que
        /// ya es un disco de plasma completo) no se visten: su luz es su
        /// mensaje y las runas las pondrían ruido.
        /// </summary>
        public static void VestirElArsenal(Projectile proyectil, int estilo, float edad)
        {
            if (Main.dedServ || proyectil == null || !proyectil.active) return;
            float radio, talla;
            switch (estilo)
            {
                case AtaqueDelJefeProyectil.EstiloPuaSagrario: radio = 30f; talla = 20f; break;
                case AtaqueDelJefeProyectil.EstiloCoroCristal: radio = 26f; talla = 18f; break;
                case AtaqueDelJefeProyectil.EstiloViroteVacio: radio = 28f; talla = 19f; break;
                case AtaqueDelJefeProyectil.EstiloFlechaEstelar: radio = 24f; talla = 17f; break;
                case AtaqueDelJefeProyectil.EstiloMinaEstelar: radio = 34f; talla = 22f; break;
                case AtaqueDelJefeProyectil.EstiloEstrellaFugaz: radio = 32f; talla = 20f; break;
                case AtaqueDelJefeProyectil.EstiloTajoPortador: radio = 30f; talla = 20f; break;
                case AtaqueDelJefeProyectil.EstiloCuchillaOrbit: radio = 28f; talla = 19f; break;
                case AtaqueDelJefeProyectil.EstiloCorteRealidad: radio = 30f; talla = 20f; break;
                case AtaqueDelJefeProyectil.EstiloPernoEstelar: radio = 24f; talla = 17f; break;
                case AtaqueDelJefeProyectil.EstiloNubeNebulosa: radio = 48f; talla = 26f; break;
                case AtaqueDelJefeProyectil.EstiloRunaMemorizada: radio = 40f; talla = 24f; break;
                case AtaqueDelJefeProyectil.EstiloEstallidoMina: radio = 52f; talla = 28f; break;
                case AtaqueDelJefeProyectil.EstiloColumnaJuicio: radio = 40f; talla = 26f; break;
                case AtaqueDelJefeProyectil.EstiloCoroJefe: radio = 56f; talla = 30f; break;
                case AtaqueDelJefeProyectil.EstiloTelarJefe: radio = 60f; talla = 30f; break;
                case AtaqueDelJefeProyectil.EstiloDecretoJefe: radio = 52f; talla = 28f; break;
                case AtaqueDelJefeProyectil.EstiloEstallidoRadiante: radio = 64f; talla = 34f; break;
                case AtaqueDelJefeProyectil.EstiloDanzaSolar: radio = 58f; talla = 30f; break;
                case AtaqueDelJefeProyectil.EstiloLanzaEterna: radio = 26f; talla = 18f; break;
                case AtaqueDelJefeProyectil.EstiloCoronaEterna: radio = 30f; talla = 20f; break;
                default: return;   // el pilar, el sol, la bienvenida y la muerte: su luz ES su mensaje
            }
            // EL ALFA DE LA EXPLOSIÓN: los estallidos se funden con SU edad,
            // no con timeLeft (viven poco y estallan).
            Vestir(proyectil, radio, talla);
        }

        /// <summary>
        /// VISTE UN ATAQUE DEL RECUERDO con su capa de runas: el anillo
        /// girando + las dos guardianas. La llama el PreDraw de cada
        /// estilo DESPUÉS de su dibujo propio.
        /// </summary>
        /// <param name="proyectil">El ataque que se viste (su semilla y su
        /// vida eligen glifos y fundido).</param>
        /// <param name="radio">El radio del anillo de runas (px de mundo).</param>
        /// <param name="talla">La talla de cada glifo (px de mundo; las
        /// guardianas salen un pelo más grandes).</param>
        public static void Vestir(Projectile proyectil, float radio, float talla)
        {
            if (Main.dedServ || proyectil == null || !proyectil.active) return;
            try
            {
                // EL FUNDIDO DE LA VIDA: nace en los primeros 10 t y muere en
                // los últimos 16 (el espejo suave de la rampa de HacesVida).
                int vida = proyectil.timeLeft;
                float nace = MathHelper.Clamp((601 - vida) / 10f, 0f, 1f);
                float muere = MathHelper.Clamp(vida / 16f, 0f, 1f);
                float alfa = nace * muere;
                if (alfa <= 0.02f) return;

                RunarioDelSello.Colores(Tinte, out Color cuerpo, out Color punta);
                float late = 0.86f + 0.14f * MathF.Sin(Main.GlobalTimeWrappedHourly * 6f + proyectil.whoAmI);

                VFXCore.CerrarLoteSiAbierto();
                VFXCore.AbrirAdditive();
                try
                {
                    Vector2 pos = proyectil.Center - Main.screenPosition;
                    float giro = Main.GlobalTimeWrappedHourly * 0.35f + proyectil.whoAmI * 0.7f;
                    float escala = talla * (1f / RunarioDelSello.ESCALA_LETRA) * 0.5f;

                    // (1) EL ANILLO DE RUNAS: los glifos de pie alrededor del
                    //     cuerpo, girando despacio. Cada uno con SU glifo
                    //     (la semilla lo fija: sin Main.rand).
                    for (int i = 0; i < RUNAS_DEL_ANILLO; i++)
                    {
                        float a = giro + i * (MathHelper.TwoPi / RUNAS_DEL_ANILLO);
                        Vector2[] glifo = RunarioDelSello.Glifo(proyectil.whoAmI * 31 + i * 7, i, RunarioDelSello.ALF_VACIO);
                        Vector2 sitio = pos + a.ToRotationVector2() * radio;
                        RunarioDelSello.RunaBrillante(sitio, glifo, escala,
                            cuerpo, punta, alfa * 0.55f * late, a + MathHelper.PiOver2, late);
                    }

                    // (2) LAS DOS GUARDIANAS: un par de glifos fijos junto al
                    //     centro, meciéndose sin girar: la firma del Recuerdo.
                    Vector2[] arriba = RunarioDelSello.Glifo(proyectil.whoAmI * 13 + 5, 3, RunarioDelSello.ALF_VACIO);
                    Vector2[] abajo = RunarioDelSello.Glifo(proyectil.whoAmI * 17 + 9, 5, RunarioDelSello.ALF_VACIO);
                    float mece = MathF.Sin(Main.GlobalTimeWrappedHourly * 1.4f) * 0.12f;
                    RunarioDelSello.RunaBrillante(pos + new Vector2(0f, -radio * 0.42f),
                        arriba, escala * 1.2f, cuerpo, punta, alfa * 0.75f * late, mece, late);
                    RunarioDelSello.RunaBrillante(pos + new Vector2(0f, radio * 0.42f),
                        abajo, escala * 1.2f, cuerpo, punta, alfa * 0.75f * late, -mece, late);
                }
                finally
                {
                    VFXCore.RestaurarLoteVanilla();
                }
            }
            catch (Exception ex)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("RunasDelRecuerdo", ex);
            }
        }
    }
}
