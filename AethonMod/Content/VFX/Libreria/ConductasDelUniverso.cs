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
        public float Sentido = 1f;
        public float Velocidad;
        private float _rumbo0;
        private bool _nacio;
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
            Rumbo = _rumbo0 + Sentido * Velocidad * MathF.Max(0f, Tiempo - Carga);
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
            Carga = 20f;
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
            Carga = 20f;
            Laser = 45f;
            SincroniaCada = 2;
        }

        public override void AlHerirJugador(Player jugador)
        {
            jugador.velocity += new Vector2(-MathF.Sin(Rumbo), MathF.Cos(Rumbo)) * (Sentido * 9f);
        }
    }

    /// <summary>EL CERCO: «en los bordes de la pantalla sale un haz que impide
    /// que el jugador escape». Conductos tendidos y quietos sobre los lados
    /// del rectángulo; el jugador que los toca sale empujado hacia dentro.</summary>
    public class ConductaCercoDelUniverso : ConductaDelUniverso
    {
        public ConductaCercoDelUniverso()
        {
            Perfil = PerfilDeHaz.Universo();
            Perfil.Nombre = "Cerco del Universo";
            Perfil.Ancho = 0.05f;      // un muro fino
            Perfil.Largo = 4800f;      // cubre el lado más largo del cerco
            Perfil.GrosorAlma = 0.7f;
            Perfil.AlfaAlma = 0.5f;
            Perfil.SacudidaSostenida = 0.6f;
            Perfil.SacudidaDeEncendido = 0f;
            Carga = 0f;
            Laser = global::AethonMod.Content.NPCs.AethonSellado.DURACION_DEL_CERCO;
        }

        protected override bool SigueAlDios => false;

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
