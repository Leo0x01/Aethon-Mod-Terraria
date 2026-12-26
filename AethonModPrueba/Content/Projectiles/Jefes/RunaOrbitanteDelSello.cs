using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Registro = AethonModPrueba.Content.Systems.RegistroSistema;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    /// <summary>
    /// RunaOrbitanteDelSelloProyectil — v6.234 — LA LLUVIA DEL ATAQUE
    /// DEFINITIVO. La carta: «Aethon se oculta detrás del cubo y lanza
    /// proyectiles en grandes cantidades; giran en sentido de las agujas del
    /// reloj, durante toda la animación, obligando al jugador a volar dando
    /// vueltas alrededor del cubo».
    ///
    /// Es LA LETRA de la familia (RunaDelSelloProyectil: el mismo glifo, la
    /// misma estela y el mismo lote) con otro vuelo: no va recta, ORBITA al
    /// dios. El ángulo crece (en pantalla, con el eje Y hacia abajo, un
    /// ángulo creciente gira en sentido horario) y el radio se abre desde
    /// junto a la figura hasta el borde del cerco: tres brazos en espiral
    /// que el jugador esquiva volando entre ellos.
    ///
    /// La órbita la manda el servidor (la posición viaja cada 6 ticks); los
    /// parámetros de cada runa viajan en SendExtraAI.
    /// </summary>
    public class RunaOrbitanteDelSelloProyectil : RunaDelSelloProyectil
    {
        /// <summary>El ángulo de nacimiento (radianes).</summary>
        public float Angulo0;

        /// <summary>Los radianes por tick (positivo: horario).</summary>
        public float Vueltas = 0.022f;

        /// <summary>El radio al nacer y al acabar su vida (píxeles).</summary>
        public float Radio0 = 130f, Radio1 = 760f;

        /// <summary>Los ticks de vida.</summary>
        public int Vida = 150;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 22;
            Projectile.height = 22;
            Projectile.timeLeft = 400;
        }

        public override void AI()
        {
            try
            {
                if (!LlevaElReloj) return;
                Latir(6);
                float reloj = Projectile.ai[0];
                NPC dios = Dios;
                if (dios == null || !dios.active) { Projectile.Kill(); return; }

                float f = MathHelper.Clamp(reloj / MathF.Max(1f, Vida), 0f, 1f);
                float radio = MathHelper.Lerp(Radio0, Radio1, f);
                float ang = Angulo0 + Vueltas * reloj;
                Vector2 destino = dios.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.8f) * radio;
                // El paso de ESTE tick: el motor del juego lo suma a la posición
                // y la estela de la letra lo lee como su rumbo.
                Projectile.velocity = destino - Projectile.Center;

                // Al acabar su vida se apaga en 20 ticks (Apagado de la familia)
                if (reloj >= Vida - 20 && Projectile.timeLeft > 20) Projectile.timeLeft = 20;
            }
            catch (Exception exRegistro)
            { Registro.Fallo("RunaOrbitanteDelSello", exRegistro); }
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            base.SendExtraAI(writer);
            writer.Write(Angulo0);
            writer.Write(Vueltas);
            writer.Write(Radio0);
            writer.Write(Radio1);
            writer.Write(Vida);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            base.ReceiveExtraAI(reader);
            Angulo0 = reader.ReadSingle();
            Vueltas = reader.ReadSingle();
            Radio0 = reader.ReadSingle();
            Radio1 = reader.ReadSingle();
            Vida = reader.ReadInt32();
        }
    }
}
