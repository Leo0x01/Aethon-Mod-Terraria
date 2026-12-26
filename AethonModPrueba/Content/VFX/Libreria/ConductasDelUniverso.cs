using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.VFX
{
    // ======================================================================
    //  v6.234 — LOS HACES DEL UNIVERSO (el ataque definitivo de Aethon
    //  Sellado). La carta: «el cubo brilla en el centro y hace un barrido
    //  con un nuevo tipo de estela o haz cuyo fondo es igual a las caras
    //  del cubo (universo de fondo y paralaje)».
    //
    //  v6.237 — UNA SOLA IRA CON SHADER DE UNIVERSO. La carta: «el ataque
    //  de ira … se lanza junto con la estela que tiene el shader pero no
    //  estan centrados correctamente … deben nacer en el mismo lugar y
    //  ademas el shader de universo debe estar aplicado sobre el ataque de
    //  ira no que sean dos ataques». En la v6.236 convivían DOS perfiles
    //  distintos: la Ira clásica (ancho 1,00 · alcance 3500 px) y una
    //  estela fina del universo (ancho 0,16 · alcance 2200 px) pintada al
    //  lado, cuya boca seguía al cuerpo del dios y no al centro de la
    //  geometría. Ahora todos los haces del definitivo son UNA SOLA IRA
    //  ENTERA (PerfilDeHaz.IraDelUniverso: las capas de la Ira y, SOLO en
    //  su contorno, el universo) que nace del ANCLA — el centro exacto de
    //  la geometría — y llega a 4560 px: más allá del aro de 2000.
    //
    //  v6.249 — EL UNIVERSO EN TODO EL CONO, SIN COLOR (la carta: «el shader
    //  de universo debe cubrir todo el cono del ataque, y el ataque debe usar
    //  ese shader como textura; quita el color del ataque y deja su
    //  contorno»). La ventana ya no son dos bandas al borde: cubre el cono
    //  entero y la ciñen los dos filos de la Ira, con su rampa y su velo.
    //
    //  TRES CONDUCTAS, cada una con su número del catálogo (el perfil viaja
    //  con el número: por eso lo que cambia de un disparo a otro — la
    //  duración del láser — vive en conductas DISTINTAS, no en campos).
    //
    //   · ConductaBarridoDelUniverso    — la vuelta larga (360° horaria, 300 t)
    //   · ConductaVueltaCortaDelUniverso — el barrido corto al revés (90°, 90 t)
    //   · ConductaEstallidoDelUniverso  — los cuatro haces de la explosión
    //
    //  El contorno lo pinta Efectos.Conducto.CapaUniverso (el espacio y las
    //  estrellas de las caras de las figuras, con SU paralaje).
    //
    //  v6.238 — EL GIRO, A LA MITAD (la carta: «el ataque de ira hace un giro
    //  muy rápido, debe ser más lento, así le da tiempo al jugador de
    //  esquivar»): la vuelta larga tarda 300 t (360° en 5 s: 1,2° por tick)
    //  y el barrido corto 90 t (90° en 1,5 s). El arco no cambia, solo el
    //  reloj; por eso las figuras del definitivo viven más (el cubo 565 t,
    //  el dodecaedro 235 y el icosaedro 445) y la coreografía entera mide
    //  2220 t. El contorno, además, nace ahora pegado al filo del plasma.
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

        // v6.252 — LA BRUMA DEL NACIMIENTO (la carta: «al lanzar siempre su
        // ataque de ira este ataque en su lugar de nacimiento debe tener
        // bruma»): el sitio exacto donde nació el haz se guarda al nacer y
        // su nube respira ahí los primeros dos segundos del ataque.
        private Vector2 _nacioEn;
        private bool _guardoElNacimiento;
        internal const float BRUMA_DEL_NACIMIENTO_T = 120f;

        public override bool SigueVivo => !_apagada;

        public override void AlNacer()
        {
            _rumbo0 = Rumbo;
            _nacio = true;
            // v6.252 — EL LUGAR DE NACIMIENTO queda marcado con su bruma.
            _nacioEn = Proyectil.Center;
            _guardoElNacimiento = true;
        }

        public override void CadaTick()
        {
            if (!_nacio) { _rumbo0 = Rumbo; _nacio = true; }
            int ancla = (int)Proyectil.ai[2];
            NPC dios = ancla >= 0 && ancla < Main.maxNPCs ? Main.npc[ancla] : null;
            global::AethonModPrueba.Content.NPCs.AethonSellado sellado = dios != null && dios.active
                ? dios.ModNPC as global::AethonModPrueba.Content.NPCs.AethonSellado : null;
            if (sellado == null || !sellado.DefinitivoActivo)
            {
                _apagada = true;
                return;
            }
            // v6.237 — LA BOCA ES EL ANCLA: el centro exacto de la geometría
            // (la misma cuenta en todas las máquinas: el ancla viaja por red).
            // Allí convergen los rayos de los ojos mientras el haz carga.
            Boca = sellado.DefinitivoAncla;
            if (Carga > 0f && Tiempo < Carga)
            {
                // v6.235 — LA CARGA, IGUAL QUE LA IRA DE UN SER EXTERIOR:
                // mientras la luz crece, la estela SIGUE a su presa despacio
                // (lerp 0,05, apuntándole medio arco antes, como nacía) con
                // la CAMPANILLA cada 36 ticks — la misma animación de carga
                // de ConductaIraDelJefe. v6.249: SIN temblor (la carta: «el
                // temblor de la pantalla con la pelea del jefe quítalo»).
                Player presa = Proyectil.owner >= 0 && Proyectil.owner < Main.maxPlayers
                    ? Main.player[Proyectil.owner] : null;
                if (presa != null && presa.active && !presa.dead)
                {
                    float objetivo = Boca.AngleTo(presa.Center) - Sentido * Velocidad * Laser * 0.5f;
                    Rumbo = Rumbo.AngleLerp(objetivo, 0.05f);
                }
                if (!Main.dedServ && Tiempo % 36f == 0f)
                    Sonar(SoundID.Item122.WithPitchOffset(-0.5f));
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
            // v6.252 — LA BRUMA DEL NACIMIENTO (la carta: «al lanzar siempre
            // su ataque de ira este ataque en su lugar de nacimiento debe
            // tener bruma»): la nube violeta y negra que nace con el haz,
            // respira en SU sitio de nacimiento y se deshace en dos segundos
            // (la marca del lugar de donde salió la ira).
            if (!Main.dedServ && _guardoElNacimiento && trazo.Tiempo < BRUMA_DEL_NACIMIENTO_T)
            {
                float f = 1f - trazo.Tiempo / BRUMA_DEL_NACIMIENTO_T;
                try
                {
                    global::AethonModPrueba.Content.Effects.Bruma.EfectoDeBruma.Bocanilla(_nacioEn,
                        58f + 40f * (1f - f), new Color(96, 62, 158), 4711,
                        trazo.Tiempo * 0.020f, alpha: 0.50f * f, quality: 0.6f);
                    global::AethonModPrueba.Content.Effects.Bruma.EfectoDeBruma.Bocanilla(
                        _nacioEn + new Vector2(20f, -14f), 40f, new Color(20, 10, 34), 8231,
                        trazo.Tiempo * 0.017f, alpha: 0.40f * f, quality: 0.5f);
                }
                catch (Exception ex)
                {
                    global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("IraDelUniverso.BrumaDelNacimiento", ex);
                }
            }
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
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("BarridoDelUniverso.radar", ex);
            }
        }
    }

    /// <summary>LA VUELTA LARGA: la Ira con shader de universo nace en la
    /// figura y da una vuelta entera (el sentido y la velocidad los pone el
    /// disparo; el rumbo viaja sincronizado cada 2 ticks, como el faro del
    /// Recuerdo).</summary>
    public class ConductaBarridoDelUniverso : ConductaDelUniverso
    {
        public ConductaBarridoDelUniverso()
        {
            Perfil = PerfilDeHaz.IraDelUniverso();
            Carga = CargaDelBarrido;   // v6.235 — la carga de la Ira antes de encender
            Laser = 300f;   // v6.238 — el giro a la mitad: 360° en 5 s
            SincroniaCada = 2;
        }

        public override void AlHerirJugador(Player jugador)
        {
            // EL BARRIDO ARRASTRA: empuja en la tangente de su giro
            jugador.velocity += new Vector2(-MathF.Sin(Rumbo), MathF.Cos(Rumbo)) * (Sentido * 9f);
        }
    }

    /// <summary>EL BARRIDO CORTO, AL REVÉS: 90° en 90 ticks (v6.238: el giro
    /// a la mitad).</summary>
    public class ConductaVueltaCortaDelUniverso : ConductaDelUniverso
    {
        public ConductaVueltaCortaDelUniverso()
        {
            Perfil = PerfilDeHaz.IraDelUniverso();
            Carga = CargaDelBarrido;   // v6.235 — la carga de la Ira antes de encender
            Laser = 90f;    // v6.238 — el giro a la mitad: 90° en 1,5 s
            SincroniaCada = 2;
        }

        public override void AlHerirJugador(Player jugador)
        {
            jugador.velocity += new Vector2(-MathF.Sin(Rumbo), MathF.Cos(Rumbo)) * (Sentido * 9f);
        }
    }

    /// <summary>LOS CUATRO HACES DE LA EXPLOSIÓN: «la implosión del icosaedro
    /// causa una explosión de 4 haces especiales que salen mientras este
    /// implosiona». Se abren despacio (apertura de 60 ticks) y derivan casi
    /// quietos hasta el estallido. También son la Ira con shader de universo,
    /// algo más fina.</summary>
    public class ConductaEstallidoDelUniverso : ConductaDelUniverso
    {
        public ConductaEstallidoDelUniverso()
        {
            Perfil = PerfilDeHaz.IraDelUniverso();
            Perfil.Nombre = "Estallido del Universo";
            Perfil.Ancho = 0.30f;
            Perfil.Apertura = 60f;
            Perfil.SacudidaSostenida = 0f;     // v6.249: la pelea no tiembla
            Perfil.SacudidaDeEncendido = 0f;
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

    // ======================================================================
    //  v6.251 — LOS DOS HACES DE FUERA DEL DEFINITIVO (la carta de hoy).
    //  Ninguno de los dos pide el definitivo del dios: el JUICIO vive en su
    //  pelea normal y la TOMA, en el grimorio del jugador.
    // ======================================================================

    /// <summary>v6.251 — EL JUICIO DEL EXTERIOR: la Ira con shader de
    /// universo con la que Aethon Sellado castiga a la criatura que pelea
    /// contra él sin ser jugador (otro jefe traído por otro mod, cualquier
    /// bestia). Nace del DIOS (buscado por su tipo: en la pelea sólo hay
    /// uno), carga APUNTANDO a la criatura —el ancla, en ai[2], es SU
    /// whoAmI— y arde SOBRE ella mientras el Juez cobra su 11 % de vida
    /// por tick. El haz es PURA ESCENA (nace con daño 0): la cuenta la
    /// firma el dios con su golpe verdadero, sin crédito para jugador
    /// alguno.</summary>
    public class ConductaJuicioExterior : ConductaDeHaz
    {
        public ConductaJuicioExterior()
        {
            Perfil = PerfilDeHaz.IraDelUniverso();
            Perfil.Nombre = "Juicio del Exterior";
            Perfil.SacudidaSostenida = 0f;      // v6.249: la pelea no tiembla
            Perfil.SacudidaDeEncendido = 0f;
            Carga = 20f;
            Laser = 120f;
            SincroniaCada = 2;
        }

        // v6.252 — LA BRUMA DEL NACIMIENTO (la carta: «al lanzar siempre su
        // ataque de ira este ataque en su lugar de nacimiento debe tener
        // bruma»): igual que los barridos del definitivo, la ira del juez
        // deja su nube violeta y negra en el sitio exacto de donde salió.
        private Vector2 _nacioEn;
        private bool _guardoElNacimiento;

        public override void AlNacer()
        {
            base.AlNacer();
            _nacioEn = Proyectil.Center;
            _guardoElNacimiento = true;
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            if (Main.dedServ || !_guardoElNacimiento
                || trazo.Tiempo >= ConductaDelUniverso.BRUMA_DEL_NACIMIENTO_T) return;
            float f = 1f - trazo.Tiempo / ConductaDelUniverso.BRUMA_DEL_NACIMIENTO_T;
            try
            {
                global::AethonModPrueba.Content.Effects.Bruma.EfectoDeBruma.Bocanilla(_nacioEn,
                    58f + 40f * (1f - f), new Color(96, 62, 158), 4711,
                    trazo.Tiempo * 0.020f, alpha: 0.50f * f, quality: 0.6f);
                global::AethonModPrueba.Content.Effects.Bruma.EfectoDeBruma.Bocanilla(
                    _nacioEn + new Vector2(20f, -14f), 40f, new Color(20, 10, 34), 8231,
                    trazo.Tiempo * 0.017f, alpha: 0.40f * f, quality: 0.5f);
            }
            catch (Exception ex)
            {
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JuicioExterior.BrumaDelNacimiento", ex);
            }
        }

        private NPC Dios()
        {
            int tipo = ModContent.NPCType<global::AethonModPrueba.Content.NPCs.AethonSellado>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == tipo) return n;
            }
            return null;
        }

        private NPC Criatura()
        {
            int quien = (int)Proyectil.ai[2];
            NPC n = quien >= 0 && quien < Main.maxNPCs ? Main.npc[quien] : null;
            return n != null && n.active ? n : null;
        }

        public override bool SigueVivo => Dios() != null && Criatura() != null;

        public override void CadaTick()
        {
            NPC dios = Dios();
            NPC criatura = Criatura();
            if (dios == null || criatura == null) return;
            Boca = dios.Center;
            float objetivo = Boca.AngleTo(criatura.Center);
            if (Carga > 0f && Tiempo < Carga)
            {
                // LA CARGA, IGUAL QUE LA IRA DEL DIOS: persigue despacio con
                // su campanilla cada 36 ticks
                Rumbo = Rumbo.AngleLerp(objetivo, 0.08f);
                if (!Main.dedServ && Tiempo % 36f == 0f)
                    Sonar(SoundID.Item122.WithPitchOffset(-0.5f));
                return;
            }
            // ARDIENDO: clavada sobre la criatura
            Rumbo = Rumbo.AngleLerp(objetivo, 0.30f);
        }
    }

    /// <summary>v6.251 — LA TOMA DEL GRIMORIO (la carta: «un 1 % de que
    /// Aethon tome el control del grimorio del eterno en una lucha contra
    /// un jefe y lance su ataque de ira de un ser exterior que usa siendo
    /// Aethon Sellado, sería ese ataque de ira con shader de universo»):
    /// la MISMA Ira de universo del dios, disparada DESDE EL GRIMORIO del
    /// portador — la boca viaja con su libro (o su pecho) y la carga
    /// persigue al JEFE (el ancla, en ai[2], es su whoAmI). Es AMISTOSA:
    /// el haz es del jugador, y el jefe cae con SU botín.
    /// v6.252 — GUARDADA SIN USO (la carta de hoy: «Aethon Sellado
    /// aparezca enfrente de un jefe y lo elimine con su ataque de ira con
    /// shader de universo haciendo 11% de daño por cada tick»): quien
    /// aparece ahora es EL DIOS EN PERSONA (la visita del juez —
    /// AethonSelladoVisitaDelJuez.cs, con el juez del exterior cobrando el
    /// 11 % por tick), y este haz del libro ya no nace de ningún camino.
    /// La clase queda completa y registrada: es la munición lista para
    /// cualquier futuro que vuelva a querer la ira desde el grimorio.</summary>
    public class ConductaTomaDelGrimorio : ConductaDeHaz
    {
        public ConductaTomaDelGrimorio()
        {
            Perfil = PerfilDeHaz.IraDelUniverso();
            Perfil.Nombre = "La Toma del Grimorio";
            Perfil.SacudidaSostenida = 0f;      // v6.249: la pelea no tiembla
            Perfil.SacudidaDeEncendido = 0f;
            Carga = 60f;      // la carga de la Ira del dios: el aviso honesto
            Laser = 150f;
            SincroniaCada = 2;
        }

        private NPC Jefe()
        {
            int quien = (int)Proyectil.ai[2];
            NPC n = quien >= 0 && quien < Main.maxNPCs ? Main.npc[quien] : null;
            return n != null && n.active ? n : null;
        }

        public override bool SigueVivo
        {
            get
            {
                Player dueno = Dueño;
                return dueno != null && dueno.active && !dueno.dead && Jefe() != null;
            }
        }

        public override void CadaTick()
        {
            // LA BOCA VIAJA CON EL LIBRO del portador (como la Ira del
            // grimorio de siempre)
            Player dueno = Dueño;
            if (dueno != null && dueno.active && !dueno.dead)
            {
                Vector2? libro = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.PosicionDelLibro(dueno);
                Boca = Vector2.Lerp(Boca, libro is Vector2 c ? c : dueno.MountedCenter + new Vector2(0f, -100f), 0.18f);
            }
            NPC jefe = Jefe();
            if (jefe == null) return;
            float objetivo = Boca.AngleTo(jefe.Center);
            if (Carga > 0f && Tiempo < Carga)
            {
                // LA CARGA DE LA IRA DEL DIOS: persigue despacio con su
                // campanilla cada 36 ticks
                Rumbo = Rumbo.AngleLerp(objetivo, 0.05f);
                if (!Main.dedServ && Tiempo % 36f == 0f)
                    Sonar(SoundID.Item122.WithPitchOffset(-0.5f));
                return;
            }
            // ARDIENDO: clavada sobre el jefe
            Rumbo = Rumbo.AngleLerp(objetivo, 0.30f);
        }

        public override void DibujarExtra(Efectos.Trazo trazo)
        {
            // LA LÍNEA DEL RADAR de la carga (la misma de los barridos del
            // dios: el faro dorado delante del encendido)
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
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("TomaDelGrimorio.radar", ex);
            }
        }
    }
}
