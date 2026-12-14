using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Definitivas;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.VFX
{
    /// <summary>
    /// ConductaIraDelGrimorio — v6.222 — LA IRA DE UN SER EXTERIOR DEL
    /// GRIMORIO DEL ETERNO, dentro de la librería única.
    ///
    /// Es EL ataque de referencia del mod: el que invoca el grimorio del
    /// eterno y, a partir de esta versión, el que dispara también el jefe
    /// Aethon Sellado (con <see cref="ConductaIraDelJefe"/>). Su conducta es
    /// la de siempre, intacta:
    ///
    ///   · NACE DISPARANDO (carga 0, láser de 800 ticks): la carga la pone el
    ///     ritual del grimorio antes de llamarla.
    ///   · LA BOCA VIAJA CON SU PORTADOR: sigue al libro (o al pecho del
    ///     dueño) con el mismo lerp de la ceremonia (0,18 por tick).
    ///   · EL RUMBO ES EL CURSOR, sin vaivén ni azar: persigue al ratón a
    ///     media vuelta por frame y se clava al llegar.
    ///   · NO MUERE CON SU PORTADOR: un hechizo empezado se cumple.
    ///   · SU BRUMA NACE EN EL CÍRCULO DEL ESCUADRÓN y cae a la boca.
    /// </summary>
    public class ConductaIraDelGrimorio : ConductaDeHaz
    {
        public ConductaIraDelGrimorio()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.BrumaDeBoca = true;
            // v6.224 — LAS RUNAS DEL HAZ (la carta: «me parece buena idea que
            // el ataque ira de un ser exterior del grimorio tenga pequeñas
            // partículas de polvo en su haz, pero que este polvo sean
            // diferentes runas muy pequeñas»): una runa cada 9 ticks mientras
            // el conjuro dispara — las doce láminas del abecedario, teñidas
            // con la paleta de la Ira del tramo donde nazcan.
            Perfil.RunasDelConducto = 1;
            Perfil.CadaCuantoRuna = 9;
            // v6.224 — EL CONO DEL GRIMORIO (la letra: «el daño está
            // distribuido en toda la pantalla en vez de centrarse solo en
            // el ataque […] dirijo el ataque hacia una dirección y hace
            // daño incluso a los enemigos de la otra dirección»). Hasta la
            // v6.223 este haz hería con la SILUETA COMPLETA del conducto:
            // la envolvente del plasma mide 1494 px de semiancho a 1000 px
            // de la boca y 2631 px a 3000 px (recalculado con AnchoDe y el
            // perfil de la Ira), así que herir «hacia allá» mataba también
            // al enemigo del lado contrario de la pantalla. El RC2 de
            // siempre (y el haz del jefe desde la v6.222) hiere con el CONO
            // de la casa: 0,20 rad de semiángulo, la media apertura del Rayo
            // Concentrado 2 original. El conducto SE DIBUJA entero — es un
            // conjuro que llena la pantalla — pero SOLO hiere donde el
            // jugador apunta: la carga se lee, el cono se esquiva en
            // perpendicular.
            Perfil.SemianguloDeColision = 0.20f;
            Carga = 0f;
            Laser = 800f;
            BrumaDelCirculo = true;
        }

        public override void CadaTick()
        {
            Player dueno = Dueño;
            if (dueno != null && dueno.active && !dueno.dead)
            {
                Vector2? libro = global::AethonMod.Content.Projectiles.SirvienteDeOjoEterno.PosicionDelLibro(dueno);
                Vector2 objetivo = libro is Vector2 c ? c : dueno.MountedCenter + new Vector2(0f, -100f);
                Boca = Vector2.Lerp(Boca, objetivo, 0.18f);
            }

            // EL RUMBO ES DEL JUGADOR: solo en la máquina del dueño (el cursor
            // es SU ratón; los demás ven el rumbo por la sincronización).
            if (Main.netMode != NetmodeID.Server && Main.myPlayer == Proyectil.owner)
            {
                Vector2 alCursor = Main.MouseWorld - Boca;
                if (alCursor.LengthSquared() > 100f)
                {
                    float objetivo = alCursor.ToRotation();
                    Rumbo = Rumbo.AngleLerp(objetivo, 0.55f);
                    if (Math.Abs(MathHelper.WrapAngle(objetivo - Rumbo)) < 0.02f)
                        Rumbo = objetivo;
                }
            }

            if (Main.netMode != NetmodeID.MultiplayerClient && Tiempo % 15f == 0f)
                Proyectil.netUpdate = true;

            // EL CÍRCULO DEL ESCUADRÓN: donde está el anillo que forman los
            // ojos del dueño (la bruma vive dentro de él).
            if (CeremoniaDeLaIraDelSerExteriorProyectil.CirculoDelEscuadron(Proyectil.owner,
                    out Vector2 centro, out float radio, out int vivos) && vivos > 0)
            {
                CentroDelCirculo = centro;
                RadioDelCirculo = radio;
            }
        }
    }

    /// <summary>
    /// ConductaIraDelArma — v6.222 — LA IRA DE UN SER EXTERIOR COMO ARMA DE
    /// REFERENCIA.
    ///
    /// La letra: «usa el ataque Ira de un Ser Exterior y crea una nueva arma
    /// con ese nombre para que sea usado siempre como referencia de ataque de
    /// haz del jefe y del grimorio del eterno». Es la misma luz, la misma
    /// pila de capas y la misma corona que la del grimorio, con la conducta
    /// de un arma de la mano: carga dos segundos delante del jugador
    /// (implosión de soles rúnicos), dispara diez y muere con su dueño.
    /// </summary>
    public class ConductaIraDelArma : ConductaDeHaz
    {
        public ConductaIraDelArma()
        {
            Perfil = PerfilDeHaz.Ira();
            // v6.224 — EL CONO DEL ARMA DE REFERENCIA: la letra («esto
            // pasa tanto en el grimorio del eterno como en sus armas»)
            // trae el mismo arreglo que el grimorio: el haz del arma hería
            // con la silueta completa del conducto (miles de píxeles de
            // semiancho) y ahora hiere con el cono estrecho de la casa
            // (0,20 rad), como el RC2 y el haz del jefe.
            Perfil.SemianguloDeColision = 0.20f;
            Carga = 120f;
            Laser = 600f;
        }

        public override bool SigueVivo
        {
            get
            {
                Player dueno = Dueño;
                return dueno != null && dueno.active && !dueno.dead;
            }
        }

        public override void CadaTick()
        {
            Player dueno = Dueño;
            if (dueno == null) return;

            // EL ARMA EN LA MANO: el dueño mira hacia donde apunta el haz y
            // sujeta el libro; el retroceso lo empuja hacia atrás, suave.
            Vector2 dir = Rumbo.ToRotationVector2();
            dueno.direction = dir.X >= 0f ? 1 : -1;
            dueno.itemLocation = dueno.MountedCenter;
            Boca = dueno.MountedCenter + new Vector2(13f * dueno.direction, -20f);
            dueno.velocity += dir * -0.1f;
            dueno.velocity *= 0.98f;

            // EL RUMBO ES EL CURSOR (la regla de la Ira: sin vaivén).
            if (Main.netMode != NetmodeID.Server && Main.myPlayer == Proyectil.owner)
            {
                Vector2 alCursor = Main.MouseWorld - Boca;
                if (alCursor.LengthSquared() > 100f)
                {
                    float objetivo = alCursor.ToRotation();
                    Rumbo = Rumbo.AngleLerp(objetivo, 0.55f);
                    if (Math.Abs(MathHelper.WrapAngle(objetivo - Rumbo)) < 0.02f)
                        Rumbo = objetivo;
                }
            }
        }
    }

    /// <summary>
    /// ConductaIraDelJefe — v6.222 — LA IRA DE UN SER EXTERIOR DEL JEFE
    /// AETHON SELLADO.
    ///
    /// La letra: «a partir de ahora el ataque de haz del grimorio del eterno
    /// Ira de un ser exterior será el ataque de haz del jefe Aethon
    /// Sellado». El jefe deja su rayo concentrado y dispara la Ira: misma
    /// luz, mismas capas, misma corona. Lo que cambia es la conducta, que es
    /// la que ya tenía el rayo del jefe, intacta:
    ///
    ///   · LA BOCA ES EL OJO DEL SELLO (el ancla, en ai[2]).
    ///   · Carga mientras persigue a su presa (lerp 0,05), con el temblor
    ///     creciente y su campanilla cada 36 ticks.
    ///   · Al disparar barre una vez (±1 rad en el primer 8 % del disparo,
    ///     de vuelta en el último 10 %) y luego persigue despacio (lerp
    ///     0,008).
    ///   · El conducto mide 6000 px (el del jugador, 3500) y empuja al
    ///     jugador que alcanza.
    ///   · Su presa es el objetivo del ojo; si el ojo muere, el dueño del
    ///     proyectil; sin presa viva, el haz se apaga.
    /// </summary>
    public class ConductaIraDelJefe : ConductaDeHaz
    {
        private float _rumboBase;
        private bool _apagada;

        public ConductaIraDelJefe()
        {
            Perfil = PerfilDeHaz.Ira();
            Perfil.Nombre = "Ira de un Ser Exterior";
            Perfil.Largo = 6000f;
            // EL CONO DEL JEFE, INTACTO: el 85 % del ancho y sin aguja (el
            // conducto del jugador sí se afila), y hiere solo hasta donde su
            // plasma se apaga (el 76 % de su largo).
            Perfil.Ancho = 0.85f;
            Perfil.Aguja = 1f;
            Perfil.AlcanceDeColision = 0.76f;
            // v6.222 — EL CONO ESTRECHO DE LA CASA (la lección del banco
            // densidad): el rayo del dios DIBUJA el conducto enorme de
            // siempre pero HIERE con el cono de 0,28 rad de la v6.221 — la
            // carga se lee, el cono se esquiva EN PERPENDICULAR.
            Perfil.SemianguloDeColision = 0.28f;
            Perfil.BajaLaMusica = false;
            Perfil.SacudidaSostenida = 6.5f;
            Perfil.SacudidaDeEncendido = 9f;
            Perfil.SonidoDeEncendido = "AethonMod/Content/Sounds/Sellado_Rayo";
            Carga = 180f;
            Laser = 360f;
        }

        public override void AlNacer()
        {
            _rumboBase = Rumbo;
        }

        public override bool SigueVivo => !_apagada;

        public override void CadaTick()
        {
            float tiempo = Tiempo;
            int ancla = (int)Proyectil.ai[2];
            NPC ojo = ancla >= 0 && ancla < Main.maxNPCs ? Main.npc[ancla] : null;
            bool ojoVivo = ojo != null && ojo.active;
            if (ojoVivo) Boca = ojo.Center;

            int presaIdx = ojoVivo ? ojo.target : Proyectil.owner;
            if (presaIdx < 0 || presaIdx >= Main.maxPlayers) presaIdx = Proyectil.owner;
            Player presa = presaIdx >= 0 && presaIdx < Main.maxPlayers ? Main.player[presaIdx] : null;
            if (presa == null || !presa.active || presa.dead)
            {
                _apagada = true;
                return;
            }

            float hacia = Boca.AngleTo(presa.Center);
            if (tiempo < Carga)
            {
                // LA CARGA: persigue y tiembla cada vez más.
                _rumboBase = _rumboBase.AngleLerp(hacia, 0.05f);
                Rumbo = _rumboBase;
                if (!Main.dedServ)
                {
                    float progreso = Utils.GetLerpValue(0f, Carga, tiempo, true);
                    Pantalla.Sacudir(1.5f + progreso, 0.3f, "IraDelJefe-carga");
                    if (tiempo % 36f == 0f)
                        Sonar(SoundID.Item122.WithPitchOffset(-0.5f));
                }
                return;
            }

            // EL BARRIDO: una pasada ancha al arrancar, y de vuelta al final.
            float dentro = (tiempo - Carga) / MathF.Max(1f, Laser);
            float barrido = MathF.Cos(dentro * MathHelper.Pi)
                * Utils.GetLerpValue(0f, 0.08f, dentro, true)
                * Utils.GetLerpValue(1f, 0.9f, dentro, true);
            _rumboBase = _rumboBase.AngleLerp(hacia, 0.008f);
            Rumbo = _rumboBase + barrido;
        }

        public override void AlHerirJugador(Player jugador)
        {
            // El golpe del jefe EMPUJA: el jugador sale despedido en la
            // dirección del haz.
            jugador.velocity += Rumbo.ToRotationVector2() * 6f;
        }
    }

    /// <summary>
    /// IraDelJefe — v6.222 — EL LANZAMIENTO de la Ira de un Ser Exterior del
    /// jefe Aethon Sellado: el único sitio donde el jefe firma su haz.
    ///
    /// El contrato es el que ya tenía el rayo del jefe: solo lo lanza el
    /// servidor o el jugador único (nunca el cliente de una partida en red),
    /// el encendido se ESTIRA o ACORTA hasta el golpe de percusión más
    /// cercano (±36 ticks) para que el dios dispare con la música, y la boca
    /// se ancla al ojo del sello.
    /// </summary>
    public static class IraDelJefe
    {
        /// <summary>La carga de referencia, en ticks.</summary>
        public const int CargaTicks = 180;

        /// <summary>Lo que dura el disparo, en ticks.</summary>
        public const int LaserTicks = 360;

        /// <summary>Lanza la Ira desde <paramref name="origen"/>. Devuelve el
        /// proyectil del haz, o null en el cliente de una partida en red.</summary>
        public static Projectile Disparar(NPC dios, NPC ojo, Vector2 origen, int daño,
            int relojDios, int tCarga = CargaTicks)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || ojo == null || dios == null) return null;

            // EL ENCUADRE MUSICAL: el láser enciende EN un golpe de la
            // percusión (±medio pulso).
            int golpe = global::AethonMod.Content.NPCs.PartituraSellado.ProximoGolpe(relojDios + tCarga);
            int cargaReal = (int)MathHelper.Clamp(golpe - relojDios, CargaTicks - 72, CargaTicks + 72);

            // La mirada inicial: la presa del dios.
            int presaIdx = dios.target >= 0 && dios.target < Main.maxPlayers ? dios.target : 0;
            Player presa = Main.player[presaIdx];
            float rumbo = presa != null && presa.active ? origen.AngleTo(presa.Center) : 0f;

            return HazDeLaLibreria.Nacer<HazHostilDeEfectosProyectil>(dios.GetSource_FromAI(), origen, rumbo,
                daño, 0f, dios.target, new ConductaIraDelJefe { Carga = cargaReal, Laser = LaserTicks },
                ojo.whoAmI);
        }
    }

    /// <summary>
    /// PaletaDeLaIra — v6.222 — el color del conjuro de la Ira, a mano de los
    /// proyectiles del jefe que lo pintan (los hilos, las runas y las
    /// cintas). Sin repartir memoria: el perfil se crea una sola vez.
    /// </summary>
    public static class PaletaDeLaIra
    {
        private static readonly PerfilDeHaz Perfil = PerfilDeHaz.Ira();

        /// <summary>El color de la Ira en el instante <paramref name="reloj"/>
        /// (la paleta morado/rojo del grimorio, en ciclo con fundido).</summary>
        public static Color En(float reloj) => Perfil.ColorEn(reloj);
    }
}
