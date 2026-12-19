using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.VFX
{
    // ======================================================================
    //  v6.234 — EL BARRIDO DEL UNIVERSO (el ataque definitivo de Aethon
    //  Sellado). La carta: «el cubo brilla en el centro y hace un barrido
    //  con un nuevo tipo de estela o haz cuyo fondo es igual a las caras
    //  del cubo (universo de fondo y paralaje)».
    //
    //  CUATRO CONDUCTAS, cada una con su número del catálogo (el perfil
    //  viaja con el número: por eso lo que cambia de un disparo a otro —
    //  la duración del láser — vive en conductas DISTINTAS, no en campos).
    //
    //   · ConductaBarridoDelUniverso    — la vuelta larga (360° horaria, 150 t)
    //   · ConductaVueltaCortaDelUniverso — el barrido corto al revés (90°, 45 t)
    //   · ConductaCercoDelUniverso      — los cuatro haces de los bordes
    //   · ConductaEstallidoDelUniverso  — los cuatro haces de la explosión
    //
    //  El fondo del haz lo pinta Efectos.Conducto.CapaUniverso (el espacio y
    //  las estrellas de las caras de las figuras, con SU paralaje).
    // ======================================================================

    /// <summary>LA BASE: el haz nace en el dios (el ancla, en ai[2]) y gira
    /// <see cref="Velocidad"/> radianes por tick desde que se enciende, en el
    /// <see cref="Sentido"/> dado (+1: horario; −1: al revés). Muere si el
    /// dios deja de estar en su definitivo.</summary>
    public abstract class ConductaDelUniverso : ConductaDeHaz
    {
        /// <summary>v6.235 — LA CARGA DE LA ESTELA (la carta: «la estela
        /// debe ser lanzada con una animación igual al ataque Ira de un Ser
        /// Exterior»): los ticks de carga que ahora preceden al encendido de
        /// los barridos. El dios la tiene en cuenta para nacer 40 t antes y
        /// que el barrido ENCIENDA donde encendía siempre.</summary>
        public const float CargaDelBarrido = 60f;

        public float Sentido = 1f;
        public float Velocidad;
        private float _rumbo0;
        private bool _nacio;
        private bool _encendida;
        private bool _apagada;

        public override bool SigueVivo => !_apagada;

        /// <summary>Los barridos nacen en el dios; el cerco, donde lo pusieron.</summary>
        protected virtual bool SigueAlDios => true;

        public override void AlNacer()
        {
            _rumbo0 = Rumbo;
            _nacio = true;
        }

        public override void CadaTick()
        {
            if (!_nacio) { _rumbo0 = Rumbo; _nacio = true; }
            int ancla = (int)Proyectil.ai[2];
            NPC dios = ancla >= 0 && ancla < Main.maxNPCs ? Main.npc[ancla] : null;
            global::AethonMod.Content.NPCs.AethonSellado sellado = dios != null && dios.active
                ? dios.ModNPC as global::AethonMod.Content.NPCs.AethonSellado : null;
            if (sellado == null || !sellado.DefinitivoActivo)
            {
                _apagada = true;
                return;
            }
            if (SigueAlDios) Boca = dios.Center;
            if (Carga > 0f && Tiempo < Carga)
            {
                // v6.235 — LA CARGA, IGUAL QUE LA IRA DE UN SER EXTERIOR:
                // mientras la luz crece, la estela SIGUE a su presa despacio
                // (lerp 0,05, apuntándole medio arco antes, como nacía) con
                // el TEMBLOR creciente y la CAMPANILLA cada 36 ticks — la
                // misma animación de carga de ConductaIraDelJefe.
                Player presa = Proyectil.owner >= 0 && Proyectil.owner < Main.maxPlayers
                    ? Main.player[Proyectil.owner] : null;
                if (presa != null && presa.active && !presa.dead)
                {
                    float objetivo = Boca.AngleTo(presa.Center) - Sentido * Velocidad * Laser * 0.5f;
                    Rumbo = Rumbo.AngleLerp(objetivo, 0.05f);
                }
                if (!Main.dedServ)
                {
                    float progreso = Utils.GetLerpValue(0f, Carga, Tiempo, true);
                    Pantalla.Sacudir(1.5f + progreso, 0.3f, "BarridoDelUniverso-carga");
                    if (Tiempo % 36f == 0f)
                        Sonar(SoundID.Item122.WithPitchOffset(-0.5f));
                }
                return;
            }
            // AL ENCENDER: el giro arranca desde donde quedó apuntando la carga.
            if (!_encendida)
            {
                _encendida = true;
                _rumbo0 = Rumbo;
            }
            Rumbo = _rumbo0 + Sentido * Velocidad * (Tiempo - Carga);
        }

        /// <summary>LA LÍNEA DEL RADAR de la carga (los barridos): la línea
        /// fina dorada del faro del Recuerdo, delante del encendido.</summary>
        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            if (Main.dedServ || Carga <= 0f || trazo.Tiempo >= Carga) return;
            Vector2 punta = trazo.Boca + trazo.Rumbo.ToRotationVector2() * 1500f;
            Vector2[] linea = { trazo.Boca, punta };
            try
            {
                Efectos.Cintas.Filamento(linea, 1.5f,
                    new Color(255, 232, 150) * 0.55f, new Color(255, 246, 214), 0.8f,
                    AfiladoDeTormenta.Center, 0, flick: 2);
            }
            catch (Exception ex)
            {
                global::AethonMod.Content.Systems.RegistroSistema.Fallo("BarridoDelUniverso.radar", ex);
            }
        }
    }

    /// <summary>LA VUELTA LARGA: el haz del universo nace en la figura y da
    /// una vuelta entera (el sentido y la velocidad los pone el disparo; el
    /// rumbo viaja sincronizado cada 2 ticks, como el faro del Recuerdo).</summary>
    public class ConductaBarridoDelUniverso : ConductaDelUniverso
    {
        public ConductaBarridoDelUniverso()
        {
            Perfil = PerfilDeHaz.Universo();
            Carga = CargaDelBarrido;   // v6.235 — la carga de la Ira antes de encender
            Laser = 150f;
            SincroniaCada = 2;
        }

        public override void AlHerirJugador(Player jugador)
        {
            // EL BARRIDO ARRASTRA: empuja en la tangente de su giro
            jugador.velocity += new Vector2(-MathF.Sin(Rumbo), MathF.Cos(Rumbo)) * (Sentido * 9f);
        }
    }

    /// <summary>EL BARRIDO CORTO, AL REVÉS: 90° en 45 ticks.</summary>
    public class ConductaVueltaCortaDelUniverso : ConductaDelUniverso
    {
        public ConductaVueltaCortaDelUniverso()
        {
            Perfil = PerfilDeHaz.Universo();
            Carga = CargaDelBarrido;   // v6.235 — la carga de la Ira antes de encender
            Laser = 45f;
            SincroniaCada = 2;
        }

        public override void AlHerirJugador(Player jugador)
        {
            jugador.velocity += new Vector2(-MathF.Sin(Rumbo), MathF.Cos(Rumbo)) * (Sentido * 9f);
        }
    }

    /// <summary>EL CERCO — v6.236, LA SALA DEL UNIVERSO: «en los bordes de la
    /// pantalla sale un haz que impide que el jugador escape». Cuatro muros
    /// con la ventana del universo tendidos sobre los lados del rectángulo.
    /// Cada muro nace EN UNA ESQUINA (allí queda su corona rúnica: el sello
    /// de la esquina) y corre ENTERO hasta la opuesta con su ancho pleno
    /// (PerfilDeHaz.SinPuntas). El largo no viaja en el número del catálogo:
    /// cada máquina lo rehace cada tick con los semilados del dios, que sí
    /// viajan por red.</summary>
    public class ConductaCercoDelUniverso : ConductaDelUniverso
    {
        /// <summary>El solape de cada muro con cada esquina: su PROPIO
        /// semiancho (3500 · 0,011 · 1,1 ≈ 42 px). El muro termina justo al
        /// ras del borde exterior del muro perpendicular: ni hueco ni
        /// saliente.</summary>
        public const float SolapeDelMuro = 43f;

        /// <summary>La vena del muro cuando la sala está tranquila y cuando
        /// alguien anda fuera (el muro ARDE para quien lo tiene delante).</summary>
        public const float AlfaDeLaVena = 0.70f, AlfaDeLaVenaArdiendo = 0.95f;

        public ConductaCercoDelUniverso()
        {
            Perfil = PerfilDeHaz.MuroDelUniverso();
            Carga = 0f;
            Laser = global::AethonMod.Content.NPCs.AethonSellado.DURACION_DEL_CERCO;
        }

        protected override bool SigueAlDios => false;

        public override void CadaTick()
        {
            base.CadaTick();
            if (!SigueVivo) return;
            int ancla = (int)Proyectil.ai[2];
            NPC dios = ancla >= 0 && ancla < Main.maxNPCs ? Main.npc[ancla] : null;
            if (!global::AethonMod.Content.NPCs.AethonSellado.CercoDelDefinitivo(dios, out _, out Vector2 mitad))
                return;
            // EL LARGO DEL LADO: dos semilados del dios más el solape de cada punta
            bool horizontal = MathF.Abs(MathF.Cos(Rumbo)) > 0.5f;
            Perfil.Largo = (horizontal ? mitad.X : mitad.Y) * 2f + SolapeDelMuro * 2f;
            // EL MURO ARDE SI ALGUIEN ESTÁ FUERA (la lección de las arenas
            // conocidas: su anillo brilla más cuantos más jugadores hay fuera)
            Perfil.AlfaNucleo = global::AethonMod.Content.Players.JugadorPresoDelDefinitivo.AlguienFueraDelCerco
                ? AlfaDeLaVenaArdiendo : AlfaDeLaVena;
        }

        public override void AlHerirJugador(Player jugador)
        {
            // EL MURO DEVUELVE: hacia el centro del cerco
            int ancla = (int)Proyectil.ai[2];
            NPC dios = ancla >= 0 && ancla < Main.maxNPCs ? Main.npc[ancla] : null;
            if (dios == null) return;
            Vector2 haciaDentro = dios.Center - jugador.Center;
            if (haciaDentro.LengthSquared() > 1f)
                jugador.velocity += Vector2.Normalize(haciaDentro) * 11f;
        }
    }

    /// <summary>LOS CUATRO HACES DE LA EXPLOSIÓN: «la implosión del icosaedro
    /// causa una explosión de 4 haces especiales que salen mientras este
    /// implosiona». Se abren despacio (apertura de 60 ticks) y derivan casi
    /// quietos hasta el estallido.</summary>
    public class ConductaEstallidoDelUniverso : ConductaDelUniverso
    {
        public ConductaEstallidoDelUniverso()
        {
            Perfil = PerfilDeHaz.Universo();
            Perfil.Nombre = "Estallido del Universo";
            Perfil.Ancho = 0.2f;
            Perfil.Largo = 2600f;
            Perfil.Apertura = 60f;
            Perfil.SacudidaSostenida = 4f;
            Perfil.SacudidaDeEncendido = 8f;
            Carga = 0f;
            Laser = 90f;
            SincroniaCada = 4;
        }

        public override void AlHerirJugador(Player jugador)
        {
            // EL HAZ RECHAZA: el jugador sale en la dirección del rayo
            jugador.velocity += Rumbo.ToRotationVector2() * 8f;
        }
    }
}
