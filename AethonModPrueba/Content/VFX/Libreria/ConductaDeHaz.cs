using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// ConductaDeHaz — v6.222 — LO QUE UN HAZ HACE.
    ///
    /// La librería única separa un haz en tres piezas que se pueden combinar
    /// sin límite:
    ///
    ///   · <see cref="PerfilDeHaz"/> — CÓMO LUCE: la paleta, el grosor de cada
    ///     capa, la forma del conducto y sus efectos (relámpagos, ondas,
    ///     soles, polvo).
    ///   · ESTA CLASE — QUÉ HACE: dónde vive su boca, a quién mira, cuánto
    ///     tarda en cargarse y cuánto dispara, qué hace al golpear.
    ///   · <see cref="HazDeLaLibreria"/> — el proyectil que las lleva: el
    ///     reloj, la colisión por silueta, el sonido en lazo y el dibujo por
    ///     <see cref="Efectos.Conducto"/>.
    ///
    /// UNA CONDUCTA, UN HAZ. La del grimorio persigue el cursor desde el
    /// libro; la del jefe persigue al jugador desde el ojo del sello; las de
    /// las armas hacen cada una lo suyo. Todas heredan de aquí y solo
    /// escriben lo que las hace distintas.
    ///
    /// LA CONDUCTA NACE DE LOS DATOS DEL PROYECTIL (ai[0] = reloj, ai[1] =
    /// número de conducta con los ticks de carga en los decimales, ai[2] =
    /// ancla), así que en multijugador cada máquina construye LA MISMA
    /// conducta sin enviar objetos: lo que la conducta calcula lo calcula
    /// igual en todas partes.
    /// </summary>
    public abstract class ConductaDeHaz
    {
        /// <summary>Cómo luce el haz.</summary>
        public PerfilDeHaz Perfil = PerfilDeHaz.Ira();

        /// <summary>Los ticks de carga (0 = nace disparando, como la del grimorio).</summary>
        public float Carga;

        /// <summary>Los ticks de láser.</summary>
        public float Laser = 600f;

        /// <summary>Cada cuántos ticks puede golpear al mismo enemigo (6 = la
        /// Ira: diez golpes por segundo; 20 = un haz pesado y lento).</summary>
        public int CadaCuantoGolpea = 6;

        /// <summary>Cada cuántos ticks el haz avisa a la red de su boca y su
        /// rumbo. La Ira, que persigue despacio, cada 15; un latigazo o un
        /// péndulo, que cambian de rumbo rápido, cada 2.</summary>
        public int SincroniaCada = 15;

        /// <summary>Hacia dónde mira el conducto (radianes).</summary>
        public float Rumbo;

        /// <summary>El punto donde nace el conducto (coordenadas de mundo).</summary>
        public Vector2 Boca;

        /// <summary>La envolvente de tamaño (0 al nacer, 1 en pleno disparo).</summary>
        public float TamañoReal;

        /// <summary>La envolvente a la que tiende el tamaño.</summary>
        public float TamañoObjetivo = 1f;

        /// <summary>El camino propio del haz (null = conducto recto). La
        /// conducta reutiliza SU matriz tick a tick: no aloca memoria.</summary>
        public Vector2[] Camino;

        /// <summary>Si la bruma de la boca nace en el círculo del escuadrón
        /// (la Ira del grimorio).</summary>
        public bool BrumaDelCirculo;

        /// <summary>El centro del círculo donde nace la bruma (mundo).</summary>
        public Vector2 CentroDelCirculo;

        /// <summary>El radio del círculo donde nace la bruma (0 = no hay).</summary>
        public float RadioDelCirculo;

        /// <summary>El proyectil que porta esta conducta.</summary>
        protected Projectile Proyectil { get; private set; }

        /// <summary>Los ticks de vida del haz (el reloj que viaja en ai[0]).</summary>
        protected float Tiempo => Proyectil.ai[0];

        /// <summary>El jugador dueño del proyectil (null si su casilla no es
        /// un jugador válido).</summary>
        protected Player Dueño
        {
            get
            {
                int quien = Proyectil.owner;
                return quien >= 0 && quien < Main.maxPlayers ? Main.player[quien] : null;
            }
        }

        /// <summary>Si este haz es del jefe (golpea jugadores) o del jugador.</summary>
        protected bool EsHostil => Proyectil.hostile;

        internal void Vincular(Projectile proyectil)
        {
            Proyectil = proyectil;
            // LA CADENCIA es de la conducta: un haz pesado golpea cada 20 ticks,
            // una aguja ráfaga cada 3.
            proyectil.localNPCHitCooldown = System.Math.Clamp(CadaCuantoGolpea, 1, 120);
            AlNacer();
        }

        /// <summary>El primer tick de la conducta: aquí se afina el perfil y
        /// se juega el sonido de la carga.</summary>
        public virtual void AlNacer()
        {
        }

        /// <summary>CADA TICK: mueve la boca, decide el rumbo y el camino.</summary>
        public virtual void CadaTick()
        {
        }

        /// <summary>ANTES DE CADA DIBUJO, en TODAS las máquinas (también en las
        /// que solo reciben el haz por red y no ejecutan <see cref="CadaTick"/>).
        /// Aquí la conducta rehace el estado que SOLO depende del reloj (qué
        /// perfil toca, qué ráfaga del programa suena), para que el haz se vea
        /// igual en todas partes. No debe tener efectos secundarios.</summary>
        public virtual void AlDibujarse()
        {
        }

        /// <summary>Si el haz sigue vivo. Falso = el haz se apaga en ese tick.</summary>
        public virtual bool SigueVivo => true;

        /// <summary>El tick en que el conducto se enciende.</summary>
        public virtual void AlEncender()
        {
        }

        /// <summary>El tick en que el conducto termina de disparar.</summary>
        public virtual void AlApagar()
        {
        }

        /// <summary>Cuando el conducto golpea a un enemigo.</summary>
        public virtual void AlGolpear(NPC objetivo)
        {
        }

        /// <summary>Cuando el conducto golpea al jugador (haces del jefe).</summary>
        public virtual void AlHerirJugador(Player jugador)
        {
        }

        /// <summary>El dibujo propio de la conducta, DESPUÉS del conducto
        /// (entra y sale con el lote de vanilla abierto).</summary>
        public virtual void DibujarExtra(Efectos.Trazo trazo)
        {
        }

        /// <summary>Suena un estilo en la boca del haz (solo con gráficos).</summary>
        protected void Sonar(Terraria.Audio.SoundStyle estilo)
        {
            if (!Main.dedServ) Efectos.Recursos.Sonar(estilo, Boca);
        }
    }
}
