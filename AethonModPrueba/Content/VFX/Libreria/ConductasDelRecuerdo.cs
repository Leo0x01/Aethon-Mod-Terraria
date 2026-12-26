using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// LAS CONDUCTAS DEL JEFE AETHON RECUERDO — v6.222 — LA IRA DE UN SER
    /// EXTERIOR EN LAS MANOS DEL RECUEERDO.
    ///
    /// La carta del usuario: «cuando dices el dios Aethon te refieres a
    /// aethon recuerdo, de ser asi el tambien debe usar la Ira de un ser
    /// exterior, ademas de hacer un reework de todos sus ataques y
    /// convertirlos en runas luminosas». El Recuerdo dejaba sus seis haces
    /// viejos (el Rayo Concentrado del Dios, la Mirada, la rejilla del
    /// cielo, el rayo de prueba C, el faro del veredicto y la rueda de
    /// renglones) y dispara AHORA el mismo haz del grimorio y del Sello,
    /// por la librería única: MISMA LUZ, MISMAS CAPAS, MISMA CORONA.
    ///
    /// Cada conducta conserva el TIEMPO y el DAÑO del haz que reemplaza (el
    /// Recuerdo no puede volverse ni más fácil ni más difícil por el rework:
    /// «lo importante es que no se rompa nada de lo que actualmente
    /// funciona bien»). Lo que cambia es la luz: la Ira, y las runas que
    /// dejará caer al encender (el rework de runas luminosas).
    ///
    /// LA ANCLA: el Recuerdo no tiene ojo en el sello — su boca es SU
    /// PROPIO CENTRO (ai[2] = el NPC del jefe), como lo era en los haces
    /// viejos. LA PRESA: su target; si pierde la presa, el haz se apaga.
    /// </summary>
    public abstract class ConductaDelRecuerdo : ConductaDeHaz
    {
        /// <summary>El jefe que escribió el haz (null si ya no está).</summary>
        protected NPC Jefe
        {
            get
            {
                int ancla = (int)Proyectil.ai[2];
                NPC jefe = ancla >= 0 && ancla < Main.maxNPCs ? Main.npc[ancla] : null;
                return jefe != null && jefe.active ? jefe : null;
            }
        }

        /// <summary>La presa del Recuerdo (null si no hay una viva).</summary>
        protected Player Presa
        {
            get
            {
                NPC jefe = Jefe;
                int idx = jefe != null ? jefe.target : Proyectil.owner;
                if (idx < 0 || idx >= Main.maxPlayers) idx = Proyectil.owner;
                Player presa = idx >= 0 && idx < Main.maxPlayers ? Main.player[idx] : null;
                return presa != null && presa.active && !presa.dead ? presa : null;
            }
        }

        protected ConductaDelRecuerdo()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.Nombre = "Ira de un Ser Exterior";
            Perfil.BajaLaMusica = false;
            // v6.222 — EL POLVO DE RUNAS (la carta: el rework del Recuerdo en
            // runas luminosas): el conducto suelta la RUNA MENOR mientras
            // arde — la letra que cae girando de la palabra que hiere.
            Perfil.Polvo = ModContent.DustType<global::AethonModPrueba.Content.Dusts.PolvoRunaMenor>();
            Perfil.CadaCuantoPolvo = 2;
            // v6.232 — EL POLVO DE LA IRA (la carta: «a el ataque ira de un
            // ser exterior del grimorio y los jefes dale tambien el polvo
            // PolvoBrasaDeHaz.png y PolvoEstrellaVacio.png»): sus cinco haces
            // sueltan también la brasa pequeña y la estrellita del vacío.
            Perfil.PolvoDeLaIra = true;
        }
    }

    /// <summary>
    /// ConductaIraConcentradaDelRecuerdo — EL DEFINITIVO Y LA MIRADA: el rayo
    /// que carga 90 t persiguiendo con el giro limitado a 0,030 rad/t y
    /// dispara 300 t barriendo ±0,55 rad — la conducta del viejo
    /// Rayo Concentrado del Dios (JefeRC2Proj), ahora con la luz de la Ira.
    /// El Recuerdo SE DETIENE a canalizar: la carga se lee, el cono se
    /// esquiva corriendo EN PERPENDICULAR.
    /// </summary>
    public class ConductaIraConcentradaDelRecuerdo : ConductaDelRecuerdo
    {
        private float _rumboBase;
        private bool _apagada;

        public ConductaIraConcentradaDelRecuerdo()
        {
            Perfil.Largo = 2600f;
            Perfil.AlcanceDeColision = 1f;
            Perfil.SemianguloDeColision = 0.20f;   // el cono del definitivo: 0,20 rad, como el RC2 de siempre
            Perfil.SacudidaSostenida = 5.5f;
            Perfil.SacudidaDeEncendido = 8f;
            Carga = 90f;
            Laser = 300f;
            SincroniaCada = 2;   // el cono persigue: el rumbo viaja rápido
        }

        public override void AlNacer()
        {
            _rumboBase = Rumbo;
        }

        public override bool SigueVivo => !_apagada;

        public override void CadaTick()
        {
            NPC jefe = Jefe;
            if (jefe == null) { _apagada = true; return; }
            Boca = jefe.Center;
            Player presa = Presa;
            if (presa == null) { _apagada = true; return; }

            float hacia = Boca.AngleTo(presa.Center);
            if (Tiempo < Carga)
            {
                // LA CARGA: persigue con el giro limitado del definitivo.
                float giro = MathHelper.Clamp(MathHelper.WrapAngle(hacia - _rumboBase), -0.030f, 0.030f);
                _rumboBase += giro;
                Rumbo = _rumboBase;
                if (!Main.dedServ && Tiempo % 30f == 0f)
                    Sonar(SoundID.Item122.WithPitchOffset(-0.45f));
                return;
            }

            // EL BARRIDO DEL CONO: ±0,55 rad con la envolvente de siempre y
            // el persigue lento al final del láser (el viejo RC2).
            float dentro = (Tiempo - Carga) / MathF.Max(1f, Laser);
            float barrido = MathF.Sin(dentro * MathHelper.Pi)
                * 0.55f * Utils.GetLerpValue(0f, 30f, Tiempo - Carga, true);
            if (dentro < 0.7f)
            {
                float giro = MathHelper.Clamp(MathHelper.WrapAngle(hacia - _rumboBase), -0.030f, 0.030f);
                _rumboBase += giro;
            }
            Rumbo = _rumboBase + barrido;
        }
    }

    /// <summary>
    /// ConductaIraDelSueno — EL RAYO DE PRUEBA C: la carga onírica de 110 t
    /// con los SEIS SOLES cayendo a la boca y el conducto que persigue más
    /// rápido (0,035) y barre más ancho (±1,3 rad) — la conducta del viejo
    /// JefePruebaCProj con la luz de la Ira. Su ley (DOS ataques previos en
    /// fase 3) sigue viva en ElegirAtaque y no se toca.
    /// </summary>
    public class ConductaIraDelSueno : ConductaDelRecuerdo
    {
        private float _rumboBase;
        private bool _apagada;

        public ConductaIraDelSueno()
        {
            Perfil.Largo = 2800f;
            Perfil.SemianguloDeColision = 0.18f;   // el cono del sueño: 0,18 rad, como el Prueba C de siempre
            Perfil.SolesDeCarga = true;
            Perfil.RadioDeCarga = 160f;            // los soles nacen LEJOS y CAYENDO a la boca
            Perfil.SacudidaSostenida = 5f;
            Perfil.SacudidaDeEncendido = 7.5f;
            Carga = 110f;
            Laser = 300f;
            SincroniaCada = 2;
        }

        public override void AlNacer()
        {
            _rumboBase = Rumbo;
        }

        public override bool SigueVivo => !_apagada;

        public override void CadaTick()
        {
            NPC jefe = Jefe;
            if (jefe == null) { _apagada = true; return; }
            Boca = jefe.Center;
            Player presa = Presa;
            if (presa == null) { _apagada = true; return; }

            float hacia = Boca.AngleTo(presa.Center);
            if (Tiempo < Carga)
            {
                float giro = MathHelper.Clamp(MathHelper.WrapAngle(hacia - _rumboBase), -0.035f, 0.035f);
                _rumboBase += giro;
                Rumbo = _rumboBase;
                return;
            }

            float dentro = (Tiempo - Carga) / MathF.Max(1f, Laser);
            float barrido = MathF.Sin(dentro * MathHelper.Pi)
                * 1.3f * Utils.GetLerpValue(0f, 26f, Tiempo - Carga, true);
            if (dentro < 0.7f)
            {
                float giro = MathHelper.Clamp(MathHelper.WrapAngle(hacia - _rumboBase), -0.035f, 0.035f);
                _rumboBase += giro;
            }
            Rumbo = _rumboBase + barrido;
        }
    }

    /// <summary>
    /// ConductaIraDeLaRueda — UNO DE LOS SEIS RENGLONES: la rueda de tinta
    /// del Recuerdo (JefeRenglonesProj) convertida en SEIS Iras cortas que
    /// giran alrededor del jefe a la velocidad de la rueda de siempre
    /// (0,015 rad/t · 0,024 en furia). El séptimo renglón — la Mirada que
    /// giraba con la rueda cuando salían juntos — es otro de estos con la
    /// velocidad de giro en el constructor.
    /// </summary>
    public class ConductaIraDeLaRueda : ConductaDelRecuerdo
    {
        private float _angulo;
        private readonly float _radio;
        private readonly float _velocidad;
        private bool _apagada;

        /// <summary>La rueda: dónde nace este renglón y a qué gira.</summary>
        /// <param name="anguloInicial">Su sitio en la rueda (radianes).</param>
        /// <param name="radio">La distancia de la boca al jefe (230 px; 0 = el séptimo, nacido en el centro).</param>
        /// <param name="velocidad">El giro: 0,015 normal · 0,024 furia.</param>
        /// <param name="largo">El conducto: 700 = un renglón · 3000 = el séptimo (la vieja Mirada de la rueda).</param>
        public ConductaIraDeLaRueda(float anguloInicial, float radio, float velocidad, float largo = 700f)
        {
            _angulo = anguloInicial;
            _radio = radio;
            _velocidad = velocidad;
            Perfil.Largo = largo;
            Perfil.AlcanceDeColision = radio > 0f ? 0.97f : 1f;   // del radio 184 al 85 % del conducto, como el renglón viejo
            Perfil.Ancho = largo > 2000f ? 0.25f : 0.35f;   // un renglón es FINO: seis haces gruesos serían un muro sin huecos
            Perfil.Aguja = 0.4f;
            Perfil.SacudidaSostenida = 0f;
            Perfil.SacudidaDeEncendido = 0f;
            Carga = 10f;
            Laser = largo > 2000f ? 200f : 210f;   // la rueda de siempre vivía 220 t (fin 10 + 210); la mirada, un poco menos
            SincroniaCada = 2;
        }

        public override void AlNacer()
        {
            // EL ÁNGULO LLEGA POR LA RED: en las máquinas que solo reciben el
            // haz, el constructor es el MODELO registrado (ángulo 0) — el
            // ángulo de verdad viaja en la rotación del proyectil, así que
            // aquí se toma de ella.
            _angulo = Rumbo;
        }

        public override bool SigueVivo => !_apagada;

        public override void CadaTick()
        {
            NPC jefe = Jefe;
            if (jefe == null) { _apagada = true; return; }
            // EL GIRO DE LA RUEDA SEGÚN LA FASE (la reconstruye cada máquina:
            // el _velocidad del constructor solo vive en la que disparó; la
            // furia del jefe se mira aquí, en todas por igual).
            float velocidad = _velocidad;
            if (velocidad == 0.015f && jefe.life < jefe.lifeMax * 0.2f) velocidad = 0.024f;   // la furia de la fase 5
            _angulo += velocidad;
            Boca = jefe.Center + _angulo.ToRotationVector2() * _radio;
            Rumbo = _angulo;
        }
    }

    /// <summary>
    /// ConductaIraDeLaRejilla — UNA DE LAS DOCE LÍNEAS DEL CIELO: la rejilla
    /// del Recuerdo (JefeMiradaCieloProj) convertida en DOCE Iras — SEIS
    /// VERTICALES y SEIS HORIZONTALES — con los cinco actos de siempre: el
    /// AVISO (70 t, la línea no hiere), el FUEGO (60 t), la DIAGONAL (la
    /// rejilla gira 45° y se desliza, 90 t sin herir) y el SEGUNDO FUEGO
    /// (60 t), antes de disolverse. Nace donde estaba la presa: se LEE, no
    /// persigue.
    ///
    /// RED: cada línea nace YA EN SU SITIO (su boca es SU posición de
    /// nacimiento, que viaja) y con SU rumbo en la rotación — así las doce
    /// se reconstruyen igual en todas las máquinas, aunque el constructor de
    /// la que las recibe por red sea el modelo (todo ceros).
    /// </summary>
    public class ConductaIraDeLaRejilla : ConductaDelRecuerdo
    {
        private float _rumboNacido;
        private bool _apagada;

        public ConductaIraDeLaRejilla()
        {
            Perfil.Largo = 1600f;
            Perfil.Ancho = 0.30f;               // una línea de la rejilla: fina, que se pueda esquivar entre líneas
            Perfil.Aguja = 0.5f;
            Perfil.AlcanceDeColision = 0.95f;
            Perfil.SacudidaSostenida = 0f;
            Perfil.SacudidaDeEncendido = 0f;
            Carga = 70f;                          // EL AVISO: la línea nace APAGADA
            Laser = 60f;                          // EL PRIMER FUEGO: [70, 130)
            SincroniaCada = 2;
        }

        public override void AlNacer()
        {
            // EL RUMBO LLEGA POR LA RED: en las máquinas que solo reciben el
            // haz, el constructor es el MODELO registrado — el sitio de esta
            // línea (su boca y su rumbo) viaja en el proyectil.
            _rumboNacido = Rumbo;
        }

        public override bool SigueVivo => !_apagada;

        public override void CadaTick()
        {
            // LOS CINCO ACTOS DE LA REJILLA (los del viejo MiradaCielo):
            //   0–70     EL AVISO        (Carga 70 · láser 60): nace apagada.
            //   70–130   EL PRIMER FUEGO  (la ventana del constructor).
            //   130–220  LA DIAGONAL: la línea se apaga, GIRA 45° alrededor de
            //            su boca y deriva (la deriva del viejo:
            //            (1, 0,65)·sin(f·π)·1,6 por tick).
            //   220–280  EL SEGUNDO FUEGO (la ventana se REPROGRAMA aquí
            //            dentro: Carga 220 · láser 60 — el motor mata el haz
            //            50 ticks después de su fin, así que el segundo fuego
            //            hay que escribirlo ANTES de que el primero termine).
            //   280–320  LA DISOLUCIÓN.
            const float T_Fuego1 = 130f, T_Diagonal = 220f, T_Segundo = 280f, T_Fin = 320f;
            if (Tiempo >= T_Fuego1 && Tiempo < T_Diagonal)
            {
                // EL SEGUNDO FUEGO SE REPROGRAMA ya (el motor relee los
                // tiempos justo después de CadaTick) y LA DIAGONAL corre:
                // oscura, girada 45° y deslizándose.
                Carga = T_Diagonal;
                Laser = T_Segundo - T_Diagonal;
                float f = (Tiempo - T_Fuego1) / (T_Diagonal - T_Fuego1);
                Boca += new Vector2(1f, 0.65f) * MathF.Sin(f * MathHelper.Pi) * 1.6f;
                Rumbo = _rumboNacido + MathHelper.PiOver4;
                return;
            }
            if (Tiempo >= T_Diagonal) Rumbo = _rumboNacido;   // el segundo fuego, en su sitio de siempre
            if (Tiempo >= T_Fin) _apagada = true;
        }
    }

    /// <summary>
    /// ConductaIraDelFaro — EL HAZ DEL VEREDICTO: el faro del Recuerdo
    /// (JefeVeredictoProj) convertido en la Ira. La carga del radar (40 t)
    /// ESCRIBE en el aire el camino del barrido (la línea fina de
    /// <see cref="DibujarExtra"/>), y al encender gira los 2,7 rad de
    /// siempre en 135 t — lento y constante: se esquiva leyéndolo, no
    /// corriendo.
    /// </summary>
    public class ConductaIraDelFaro : ConductaDelRecuerdo
    {
        private float _rumboBase;
        private bool _apagada;

        public ConductaIraDelFaro()
        {
            Perfil.Largo = 2400f;
            Perfil.SemianguloDeColision = 0.021f;   // la media anchura del faro viejo: 46 px de semiancho en 2230 px de largo
            Perfil.Ancho = 0.55f;
            Perfil.SacudidaSostenida = 3.5f;
            Perfil.SacudidaDeEncendido = 5f;
            Carga = 40f;
            Laser = 135f;
            SincroniaCada = 2;
        }

        public override void AlNacer()
        {
            NPC jefe = Jefe;
            Player presa = Presa;
            if (jefe != null && presa != null)
                _rumboBase = Boca.AngleTo(presa.Center);
            else
                _rumboBase = Rumbo;
        }

        public override bool SigueVivo => !_apagada;

        public override void CadaTick()
        {
            NPC jefe = Jefe;
            if (jefe == null) { _apagada = true; return; }
            Boca = jefe.Center;

            if (Tiempo < Carga)
            {
                // EL RADAR: el rumbo del faro se clava al nacer (el faro no
                // persigue: ilumina); durante la carga la línea de DibujarExtra
                // recorre el camino completo del barrido, como el radar viejo.
                Rumbo = _rumboBase;
                return;
            }

            // EL BARRIDO: 2,7 rad en 135 t, lineal y constante.
            float dentro = (Tiempo - Carga) / MathF.Max(1f, Laser);
            if (dentro > 1f) { _apagada = true; return; }
            Rumbo = _rumboBase - 1.35f + 2.7f * dentro;
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            // LA LÍNEA DEL RADAR de la carga: la línea fina dorada del faro
            // viejo recorriendo el camino del barrido por delante del
            // encendido (un Filamento de dos nodos, dentro del lote).
            if (Main.dedServ || Tiempo >= Carga) return;
            float dentro = MathHelper.Clamp(Tiempo / Carga, 0f, 1f);
            float mira = _rumboBase - 1.35f + 2.7f * dentro;
            Vector2 punta = trazo.Boca + mira.ToRotationVector2() * trazo.Perfil.Largo * 0.93f;
            Vector2[] linea = { trazo.Boca, punta };
            try
            {
                Efectos.Cintas.Filamento(linea, 1.5f,
                    new Color(255, 232, 150) * 0.55f, new Color(255, 246, 214), 0.8f,
                    AfiladoDeTormenta.Center, 0, flick: 2);
            }
            catch (Exception ex)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("IraDelFaro.radar", ex);
            }
        }
    }

    /// <summary>
    /// IraDelRecuerdo — v6.222 — EL LANZAMIENTO de los haces del jefe Aethon
    /// Recuerdo: el único sitio donde el Recuerdo firma sus Iras. Lo llama
    /// su IA (solo el servidor o el jugador único, nunca el cliente).
    /// </summary>
    public static class IraDelRecuerdo
    {
        /// <summary>Lanza un haz de la Ira del Recuerdo con la conducta dada.
        /// Devuelve el proyectil del haz, o null en el cliente de red.</summary>
        public static Projectile Lanzar(NPC jefe, ConductaDelRecuerdo conducta, int daño)
            => Lanzar(jefe, conducta, daño, jefe.Center, float.NaN);

        /// <summary>Lo mismo, con la boca y el rumbo prefijados (la rejilla:
        /// cada línea nace ya en su sitio y lo lleva con el proyectil).</summary>
        public static Projectile Lanzar(NPC jefe, ConductaDelRecuerdo conducta, int daño,
            Vector2 boca, float rumbo)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || jefe == null) return null;
            Player presa = jefe.target >= 0 && jefe.target < Main.maxPlayers ? Main.player[jefe.target] : null;
            if (float.IsNaN(rumbo))
                rumbo = presa != null && presa.active ? jefe.Center.AngleTo(presa.Center) : 0f;
            conducta.Boca = boca;
            conducta.Rumbo = rumbo;
            return HazDeLaLibreria.Nacer<HazHostilDeEfectosProyectil>(jefe.GetSource_FromAI(),
                boca, rumbo, daño, 0f, Main.myPlayer, conducta, jefe.whoAmI);
        }
    }
}
