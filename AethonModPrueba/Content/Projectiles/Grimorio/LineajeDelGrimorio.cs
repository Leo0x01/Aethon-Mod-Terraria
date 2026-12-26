using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.Projectiles.Grimorio
{
    /// <summary>
    /// Qué le impide al resguardo golpear (la tabla es pura: el arnés la
    /// recorre entera en el servidor).
    /// </summary>
    public enum MotorDelResguardo : byte
    {
        /// <summary>Nada: el proyectil está sobre el muñeco y nadie lo ha golpeado — el resguardo golpea.</summary>
        Golpear,
        /// <summary>Este proyectil ya golpeó al muñeco por su propio cauce: sus canales funcionan.</summary>
        YaGolpeo,
        /// <summary>La vida del muñeco bajó en este tic con el proyectil encima: un canal propio silencioso está trabajando.</summary>
        CanalPropio,
        /// <summary>El motor acaba de golpear con este proyectil (el tic pasado o este): se le deja el turno.</summary>
        MotorReciente,
    }

    /// <summary>
    /// LineajeDelGrimorio — v6.233 — EL LINAJE DE LOS PROYECTILES DEL GRIMORIO.
    ///
    /// LA LETRA: «todos los proyectiles lanzados por el grimorio incluyendo los
    /// nuevos que se agreguen con el trío del eterno deben golpear al muñeco de
    /// pruebas negro».
    ///
    /// QUÉ ES: cada proyectil lleva una marca que dice SI NACIÓ DEL GRIMORIO. La
    /// marca no cambia cómo ataca a los enemigos: solo alimenta EL RESGUARDO DEL
    /// MUÑECO (<see cref="LineajeDelMuñeco"/>), que garantiza la letra.
    ///
    /// CÓMO SE NACE DEL GRIMORIO (tres puertas, todas en <see cref="OnSpawn"/>):
    ///   1. EL LIBRO EN LA MANO — el nacimiento lleva el grimorio como ítem de
    ///      uso (`EntitySource_ItemUse`: el disparo del libro — el ojo, las
    ///      sombras y las estrellas nacen así);
    ///   2. LA CAPTURA — <see cref="AbrirCaptura"/>/<see cref="CerrarCaptura"/>
    ///      abren una ventana de nacimiento: todo lo que nazca dentro es del
    ///      grimorio (el Arsenal del Grimorio dispara las armas de sus ranuras
    ///      por el cañón de vanilla con EL ARMA en la mano, no el libro: por eso
    ///      se captura; y el ataque del libro también se captura, por si algún
    ///      día dispara desde otro gancho);
    ///   3. LA DESCENDENCIA — lo que nace DE un proyectil del grimorio
    ///      (`EntitySource_Parent`) lo es también, y las familias que nacen
    ///      sueltas con el contexto del libro (la Ira de un Ser Exterior y los
    ///      ataques combinados).
    ///
    /// Las armas que se agreguen al Arsenal del Grimorio entran solas: sus
    /// proyectiles nacen dentro de la captura de la ranura.
    /// </summary>
    public class LineajeDelGrimorio : GlobalProjectile
    {
        private static int _captura;

        /// <summary>True mientras hay una ventana de nacimiento abierta.</summary>
        internal static bool Capturando => _captura > 0;

        /// <summary>Abre una ventana de nacimiento (se puede anidar; cada abre se cierra).</summary>
        internal static void AbrirCaptura() => _captura++;

        /// <summary>Cierra una ventana de nacimiento (nunca por debajo de cero).</summary>
        internal static void CerrarCaptura()
        {
            if (_captura > 0) _captura--;
        }

        /// <summary>
        /// Rodea un nacimiento suelto con la ventana de captura: todo lo que nazca
        /// dentro de «nacimiento» es del grimorio. Devuelve lo que devuelva el
        /// nacimiento (la casilla del proyectil).
        /// </summary>
        public static int Nacer(Func<int> nacimiento)
        {
            AbrirCaptura();
            try { return nacimiento(); }
            finally { CerrarCaptura(); }
        }

        /// <summary>Marca un proyectil ya nacido como del grimorio.</summary>
        public static void Marcar(Projectile projectile)
        {
            if (projectile != null) projectile.GetGlobalProjectile<LineajeDelGrimorio>().EsDelGrimorio = true;
        }

        /// <summary>True si este proyectil nació del grimorio.</summary>
        public bool EsDelGrimorio { get; internal set; }

        /// <summary>
        /// True cuando este proyectil ya golpeó al muñeco negro por su propio
        /// cauce (el motor lo avisó, o la vida del muñeco bajó con él encima):
        /// desde entonces el resguardo lo deja en paz.
        /// </summary>
        public bool YaGolpeoAlMuñeco { get; internal set; }

        /// <summary>Cuántas veces decidió golpear al muñeco (las que el motor aceptó y las que no).</summary>
        public int DecisionesDeResguardo { get; internal set; }

        /// <summary>Cuántos golpes del resguardo entraron por el cauce del motor.</summary>
        public int GolpesDeResguardo { get; internal set; }

        /// <summary>El tic del último golpe de ESTE proyectil al muñeco negro que el motor avisó.</summary>
        internal uint UltimoGolpeAlMuñeco;

        /// <summary>True mientras dura un golpe del resguardo (para no confundirlo con un golpe del propio cauce).</summary>
        internal bool EnGolpeDeResguardo;

        public override bool InstancePerEntity => true;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            EsDelGrimorio = Capturando || NaceDelGrimorio(source);
        }

        public override void PostAI(Projectile projectile)
        {
            if (EsDelGrimorio) LineajeDelMuñeco.Resguardar(projectile, this);
        }

        /// <summary>
        /// LA TABLA DEL RESGUARDO (pura: el arnés la recorre en el servidor).
        /// Un proyectil del grimorio que está sobre el muñeco golpea si no lo ha
        /// hecho ya por su cuenta y el motor no acaba de hacerlo.
        /// </summary>
        /// <param name="yaGolpeo">El proyectil ya golpeó al muñeco por su propio cauce.</param>
        /// <param name="laVidaBajo">La vida del muñeco bajó en este tic.</param>
        /// <param name="ultimoGolpe">Tic del último golpe con este proyectil que el motor avisó.</param>
        /// <param name="tick">El tic que corre.</param>
        public static MotorDelResguardo Decidir(bool yaGolpeo, bool laVidaBajo, uint ultimoGolpe, uint tick)
        {
            if (yaGolpeo) return MotorDelResguardo.YaGolpeo;
            if (laVidaBajo) return MotorDelResguardo.CanalPropio;
            if (unchecked(tick - ultimoGolpe) <= 1u) return MotorDelResguardo.MotorReciente;
            return MotorDelResguardo.Golpear;
        }

        /// <summary>
        /// Las tres puertas del linaje para un nacimiento (sin contar la captura):
        /// el ítem de uso es el grimorio, el progenitor es un proyectil del
        /// grimorio, o el contexto es el de una familia que nace suelta.
        /// </summary>
        public static bool NaceDelGrimorio(IEntitySource source)
        {
            if (source == null) return false;
            if (source is EntitySource_Parent padre && padre.Entity is Projectile progenitor)
                return progenitor.GetGlobalProjectile<LineajeDelGrimorio>().EsDelGrimorio;
            if (source is EntitySource_ItemUse uso && EsElGrimorio(uso.Item)) return true;
            return EsContextoDelLibro(source.Context);
        }

        /// <summary>Los contextos con los que el libro nace sin el grimorio en la mano.</summary>
        private static readonly string[] ContextosDelLibro =
            { "IraSerExterior", "SolCombinado", "AgujeroCombinado", "SupremoCombinado" };

        internal static bool EsContextoDelLibro(string contexto)
        {
            if (string.IsNullOrEmpty(contexto)) return false;
            foreach (string conocido in ContextosDelLibro)
                if (conocido == contexto) return true;
            return false;
        }

        internal static bool EsElGrimorio(Item item)
            => item != null && !item.IsAir && item.type == ModContent.ItemType<global::AethonModPrueba.Content.Weapons.GrimorioEterno>();
    }

    /// <summary>
    /// LineajeDelMuñeco — v6.233 — EL RESGUARDO DEL MUÑECO NEGRO.
    ///
    /// La letra pide que TODO proyectil del grimorio golpee al muñeco de pruebas
    /// negro, también los que nazcan de las armas del Arsenal del Grimorio. Cada
    /// proyectil hiere como su arma decidió (el motor de vanilla, la silueta de
    /// un haz, el roce de una figura, el dren de una sombra); el resguardo cubre
    /// el hueco: si un proyectil del linaje TOCA al muñeco — según LA PREGUNTA
    /// DEL MOTOR, <see cref="Projectile.Colliding"/>: la silueta propia del
    /// proyectil o el cruce de las cajas — y nadie está golpeando, el propio
    /// proyectil lo golpea por el cauce del motor (<see cref="GolpeMotor.Golpear"/>,
    /// como ciudadano de inmunidad: respeta los diez tics de pausa del muñeco
    /// — nunca pega más rápido que un láser).
    ///
    /// CÓMO SABE QUE NO HAY QUE AYUDAR (para no sumar daño donde ya lo hay):
    ///   · si el motor acaba de golpear al muñeco con ESE proyectil
    ///     (<see cref="OnHitByProjectile"/> lo avisa), se le deja el turno;
    ///   · si la vida del muñeco bajó en el tic con el proyectil ALCANZÁNDOLO
    ///     (su caja a menos de <see cref="HolguraDeAlcance"/> px de la suya),
    ///     hay un canal propio trabajando (el roce de una figura, el dren de
    ///     una sombra): el proyectil queda marcado como «ya golpeó» y el
    ///     resguardo no vuelve a intervenir en su vida;
    ///   · lo mismo en cuanto el motor avisa un golpe propio.
    ///
    /// LA PREGUNTA DEL MOTOR también cuida lo que aún no dispara: el haz de la
    /// Ira cargando sobre el muñeco responde «no toco» hasta que suelta el
    /// disparo, y el resguardo respeta esa respuesta.
    ///
    /// Solo actúa el dueño del proyectil (el modelo del motor: el golpe se
    /// resuelve en la máquina del dueño y se difunde por la red). En un
    /// servidor dedicado nadie es dueño: ahí solo cuenta las decisiones, que es
    /// lo que el arnés comprueba. Los enemigos de verdad no se tocan: el
    /// resguardo solo mira al muñeco negro.
    /// </summary>
    public class LineajeDelMuñeco : GlobalNPC
    {
        // La vida del muñeco al empezar el tic (la toma PreAI, antes de que
        // los proyectiles ataquen) y el tic en que se tomó.
        private static readonly int[] _vidaAlEmpezar = new int[Main.maxNPCs];
        private static readonly uint[] _ticDeLaMuestra = new uint[Main.maxNPCs];

        /// <summary>True si el NPC es el muñeco de pruebas negro, vivo.</summary>
        public static bool EsMuñeco(NPC npc)
            => npc != null && npc.active && npc.type == ModContent.NPCType<global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>();

        /// <summary>Al empezar el tic del muñeco, ANTES de que los proyectiles ataquen: se apunta su vida.</summary>
        public override bool PreAI(NPC npc)
        {
            if (EsMuñeco(npc))
            {
                _vidaAlEmpezar[npc.whoAmI] = npc.life;
                _ticDeLaMuestra[npc.whoAmI] = Main.GameUpdateCount;
            }
            return true;
        }

        /// <summary>True si la vida del muñeco bajó desde el principio de este tic (la muestra de PreAI es de este tic).</summary>
        public static bool LaVidaBajo(NPC muñeco, uint tick)
        {
            if (muñeco == null) return false;
            int who = muñeco.whoAmI;
            return _ticDeLaMuestra[who] == tick && muñeco.life < _vidaAlEmpezar[who];
        }

        /// <summary>
        /// La holgura de la zona de alcance (px): un proyectil está ALCANZANDO
        /// al muñeco si su caja pasa a menos de esto de la suya. Las figuras
        /// solares hieren por roce más allá de su caja (hasta 115 px del
        /// centro): con la holgura ese roce se reconoce como golpe propio y el
        /// resguardo no les suma golpes que inflen la medición del muñeco.
        /// </summary>
        public const float HolguraDeAlcance = 40f;

        /// <summary>
        /// El primer muñeco negro que el proyectil está ALCANZANDO (su caja, con
        /// la holgura): donde un canal propio puede estar hiriendo sin llegar a
        /// tocar las cajas. Null si no alcanza ninguno.
        /// </summary>
        public static NPC MuñecoAlcanzado(Projectile proyectil)
        {
            if (proyectil == null || !proyectil.active) return null;
            Rectangle caja = proyectil.Hitbox;
            int holgura = (int)HolguraDeAlcance;
            caja = new Rectangle(caja.X - holgura, caja.Y - holgura, caja.Width + holgura * 2, caja.Height + holgura * 2);
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (EsMuñeco(n) && n.Hitbox.Intersects(caja)) return n;
            }
            return null;
        }

        /// <summary>
        /// El primer muñeco negro al que el proyectil TOCA según LA PREGUNTA
        /// DEL MOTOR (<see cref="Projectile.Colliding"/>): la silueta propia del
        /// proyectil — un haz que solo hiere dentro de su conducto y solo
        /// mientras dispara — o, sin silueta propia, el cruce de las cajas.
        /// Null si no toca ninguno.
        /// </summary>
        public static NPC MuñecoTocado(Projectile proyectil)
        {
            if (proyectil == null || !proyectil.active) return null;
            Rectangle caja = proyectil.Hitbox;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (EsMuñeco(n) && proyectil.Colliding(caja, n.Hitbox)) return n;
            }
            return null;
        }

        /// <summary>El motor avisa un golpe de proyectil: si es al muñeco y el proyectil es del grimorio, queda anotado en su linaje.</summary>
        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (!EsMuñeco(npc) || projectile == null) return;
            LineajeDelGrimorio linaje = projectile.GetGlobalProjectile<LineajeDelGrimorio>();
            if (!linaje.EsDelGrimorio) return;
            linaje.UltimoGolpeAlMuñeco = Main.GameUpdateCount;
            if (!linaje.EnGolpeDeResguardo) linaje.YaGolpeoAlMuñeco = true;
        }

        /// <summary>
        /// EL RESGUARDO, tic a tick: con el proyectil del linaje ya movido por
        /// su IA, decide si hace falta golpear al muñeco que tiene debajo.
        /// </summary>
        internal static void Resguardar(Projectile proyectil, LineajeDelGrimorio linaje)
        {
            if (proyectil == null || !proyectil.active) return;
            if (proyectil.damage <= 0 || !proyectil.friendly || proyectil.hostile) return;
            NPC muñeco = MuñecoAlcanzado(proyectil);
            if (muñeco == null) return;
            uint tick = Main.GameUpdateCount;
            switch (Decidir(proyectil, linaje, muñeco, tick))
            {
                case MotorDelResguardo.CanalPropio:
                    linaje.YaGolpeoAlMuñeco = true;
                    return;
                case MotorDelResguardo.YaGolpeo:
                case MotorDelResguardo.MotorReciente:
                    return;
            }
            // EL GOLPE DEL RESGUARDO pide además LA PREGUNTA DEL MOTOR: el
            // proyectil tiene que tocar al muñeco como lo tocaría el juego (la
            // silueta de un haz que está disparando, o el cruce de las cajas).
            // Un haz que todavía carga alcanza al muñeco sin tocarlo.
            if (!proyectil.Colliding(proyectil.Hitbox, muñeco.Hitbox)) return;
            linaje.DecisionesDeResguardo++;
            // SOLO EL DUEÑO RESUELVE EL GOLPE (el modelo del motor).
            if (proyectil.owner != Main.myPlayer) return;
            linaje.EnGolpeDeResguardo = true;
            try
            {
                if (GolpeMotor.Golpear(proyectil, muñeco, proyectil.damage, proyectil.knockBack, unico: false))
                    linaje.GolpesDeResguardo++;
            }
            finally
            {
                linaje.EnGolpeDeResguardo = false;
            }
        }

        /// <summary>La decisión del resguardo para un proyectil sobre un muñeco (pura: el arnés la comprueba con muñecos de verdad).</summary>
        public static MotorDelResguardo Decidir(Projectile proyectil, LineajeDelGrimorio linaje, NPC muñeco, uint tick)
            => LineajeDelGrimorio.Decidir(linaje.YaGolpeoAlMuñeco, LaVidaBajo(muñeco, tick), linaje.UltimoGolpeAlMuñeco, tick);
    }
}
