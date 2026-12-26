using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Localization;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Projectiles.Definitivas;
using AethonModPrueba.Content.Projectiles.Libreria;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  LOS ATAQUES COMBINADOS DE LOS OJOS (v6.51.0) — LOS PODERES DEL
    //  DESPERTAR, LA LETRA COMPLETA:
    //
    //  · EL SOL RÚNICO (nivel 7+): «2 minions con la primera mejora
    //    lanzan su ataque en un punto cercano encima del jugador, los 2
    //    rayos de perlin que lanzan convergen en un punto y de ahí crece
    //    un sol runico de 1 anillo, los minions que están creando el sol
    //    hacen una animación y lanzan con fuerza el sol runico al
    //    enemigo haciendo daño de área, quemando… este ataque se puede
    //    hacer 2 veces por minuto y de forma aleatoria» — nivel 17: DOS
    //    ANILLOS y 3/min; nivel 35: TRES ANILLOS y 4/min.
    //
    //  · LOS AGUJEROS NEGROS (nivel 10+): «al tener 5 o más minion con
    //    la primera mejora, estos pueden combinar su ataque y lanzar un
    //    agujero negro aleatorio de 4 listados: Agujero del Olvido,
    //    Agujero Cósmico, Agujero del Umbral y el Agujero de la Bruma…
    //    solo lanzarán uno de esos 4 aleatoriamente cada minuto» — nivel
    //    25: la versión ASCENDIDA; nivel 45: 2/min Y EL SUPREMO
    //    independiente («Agujero Negro Supremo y Agujero Supremo Aurora…
    //    el ataque combinado de 8 minions o más en su mejora número 4,
    //    siempre se puede lanzar uno de esos cada minuto»).
    //
    //  LA MÁQUINA: cada jugador corre SU coordinador en SU pantalla (el
    //  dueño de los ojos es la autoridad de sus propios proyectiles — el
    //  patrón del Disparar de SirvienteDeOjoEterno: owner == Main.myPlayer);
    //  los relojes viven aquí y se limpian con el mundo.
    // ======================================================================
    public class AtaquesCombinadosSistema : ModSystem
    {
        /// <summary>EL RELOJ del sol de cada jugador (GameUpdateCount en
        /// que podrá volver a nacer).</summary>
        private static readonly Dictionary<int, ulong> _solHasta = new();

        /// <summary>EL RELOJ de los agujeros de cada jugador.</summary>
        private static readonly Dictionary<int, ulong> _agujeroHasta = new();

        /// <summary>EL RELOJ del supremo de cada jugador (independiente).</summary>
        private static readonly Dictionary<int, ulong> _supremoHasta = new();

        /// <summary>v6.59 — EL RELOJ de la IRA de cada jugador (el ataque
        /// del despertar 50 — EL FINAL DEL CAMINO). v6.60 — el ritmo lo
        /// pone IRA_MODO_PRUEBA: la PRUEBA 5 haces/min, el FINAL 1 cada
        /// 30 minutos.</summary>
        private static readonly Dictionary<int, ulong> _iraHasta = new();

        /// <summary>v6.62 — LA COLA DEL SILENCIO (la letra: «debes hacer
        /// que en el momento en el que el haz comienza la carga ya no
        /// pueden lanzarse ni agujeros negros runicos ni soles runicos
        /// hasta que el haz se acabe y hayan pasado al menos 5 segundos
        /// de acabado el haz»): mientras la ira VIVE (ceremonia o haz)
        /// el reloj se empuja SIEMPRE ADELANTE; muerto el haz, la llave
        /// expira 300 ticks (5 s) después de su ÚLTIMO tick vivo — el
        /// silencio cubre la creación, el disparo Y la cola.</summary>
        private static readonly Dictionary<int, ulong> _iraColaHasta = new();

        /// <summary>LA COLA en ticks: 5 segundos POST-HAZ (+15 de colchón
        /// de red — «al menos 5 segundos», nunca menos).</summary>
        private const ulong IRA_COLA_TICKS = 300ul + 15ul;

        /// <summary>v6.63 — LA LEY DE UNO A LA VEZ (la letra: «cuando se
        /// esta formando un agujero negro runico, o un sol runico no se
        /// puede formar nada mas, siempre se debe formar 1 cosa a la vez
        /// y luego de que esta se forme necesita 2 segundo de gracia»):
        /// mientras UN ritual del escuadrón vive (el RayoConvergente que
        /// gesta un sol, un agujero o un supremo — CUALQUIERA de los
        /// tres: es UNA cosa formándose) NADA más puede empezar, ni
        /// otro conjuro NI LA IRA — y al cumplir (la criatura nace), la
        /// llave guarda 135 ticks (2 s + 15 de colchón de red — «al
        /// menos 2 segundos», nunca menos): la ley cubre la gestación Y
        /// su resaca. El patrón es el de _iraColaHasta: mientras vive,
        /// el reloj se empuja SIEMPRE adelante.</summary>
        private static readonly Dictionary<int, ulong> _ritualColaHasta = new();

        /// <summary>LA GRACIA en ticks: 2 segundos POST-NACIMIENTO (+15 de
        /// colchón de red).</summary>
        private const ulong RITUAL_GRACIA_TICKS = 120ul + 15ul;

        /// <summary>v6.63 — ¿SE ESTÁ FORMANDO ALGO? El RayoConvergente
        /// vivo del jugador (el ritual que gesta un sol, un agujero o
        /// un supremo). Lo lee LA LEY DE UNO A LA VEZ del Tick — un
        /// escaneo barato sobre la lista de siempre.</summary>
        private static bool RitualVivoDe(int jugador)
        {
            int tipoRitual = ModContent.ProjectileType
                <global::AethonModPrueba.Content.Projectiles.Cosmic.RayoConvergenteProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != tipoRitual) continue;
                if (pr.owner != jugador) continue;
                return true;
            }
            return false;
        }

        // ================================================================
        //  v6.60 — LA LETRA NUEVA DE LA IRA, COMPLETA: «la cantidad de
        //  minions necesarios para lanzar el ataque es de 11 y con
        //  todas las mejoras, ese es el requisito, si hay menos de 11
        //  minions o no están mejorados al máximo entonces no pueden
        //  lanzar la ira del ser exterior» — EL ESCUADRÓN ENTERO (el
        //  tope del Eterno ES 11: v6.50.116, «así se ve mejor en la
        //  animación» — anillo interior de 5 + exterior de 6) y CADA
        //  ojo con sus 4 MEJORAS (la última se desbloquea en el
        //  despertar 40): el círculo solo se cierra con el escuadrón
        //  en su máximo absoluto. Y «por ahora y como prueba se debe
        //  lanzar 5 haces por minuto, cuando termine la prueba pasará
        //  a 1 cada 30 minutos» — el MODO PRUEBA marca el compás; al
        //  terminar la prueba SOLO hay que pasar IRA_MODO_PRUEBA a
        //  false (nada más cambia: el tooltip lo lee solo).
        // ================================================================

        /// <summary>EL REQUISITO DE LA IRA: el escuadrón entero — ONCE
        /// ojos (el tope exacto del Eterno) TODOS en su mejora final.
        /// </summary>
        private const int IRA_OJOS_MINIMOS = 11;

        /// <summary>EL MODO PRUEBA de la ira (la letra: «por ahora y
        /// como prueba»): true = el compás de la PRUEBA (5 haces por
        /// minuto); AL TERMINAR LA PRUEBA se pasa a false y sola cae a
        /// 1 cada 30 minutos — NADA MÁS cambia. (static readonly y no
        /// const: con const el compilador hornea la rama muerta del
        /// modo final y escupe el CS0162 de código inalcanzable — el
        /// oráculo de la casa vive en el 0/0.)</summary>
        // v6.145 — EL MODO PRUEBA MUERE (la letra: «ya es momento de
        // cambiar su frecuencia, ahora debe estar solo disponible cada
        // 10 minutos»): la ira sale del ciclo de pruebas — es EL
        // arma definitiva con su reloj de diez minutos.
        private static readonly bool IRA_MODO_PRUEBA = false;

        /// <summary>EL COMPÁS DE PRUEBA: 5 haces por minuto (3600/5 =
        /// cada 720 ticks — 12 s).</summary>
        private const ulong IRA_ENFRIAMIENTO_PRUEBA = 3600ul / 5ul;

        /// <summary>EL COMPÁS FINAL (cuando la prueba termine): 1 haz
        /// cada 30 minutos (3600 × 30 = 108.000 ticks).</summary>
        // v6.145 — DIEZ MINUTOS (la letra de la frecuencia nueva).
        private const ulong IRA_ENFRIAMIENTO_FINAL = 3600ul * 10ul;

        /// <summary>EL RITMO DE LA IRA EN TEXTO — lo lee el tooltip del
        /// grimorio (GrimorioEterno): SIEMPRE dice la verdad de los
        /// const de arriba, el de la prueba y el del final.</summary>
        // v6.146 — EL RITMO DICE LA VERDAD (la letra: «en la info del
        // grimorio del eterno dice que es cada 30 minutos cuando
        // realmente es cada 10»): el texto sale del CONST real — 600 s
        // = 10 min — jamás vuelve a desincronizarse.
        public static string IraRitmoTexto() => IRA_MODO_PRUEBA
            ? "prueba: 5 haces/min"
            : $"1 cada {IRA_ENFRIAMIENTO_FINAL / 3600ul} min";

        /// <summary>El ruido de la moneda aleatoria (por tick, cuando el
        /// reloj ya está listo: 1 de cada ~75 t dispara).</summary>
        private const int DADO = 75;

        /// <summary>El radio de caza del enemigo blanco.</summary>
        private const float RADIO_CAZA = 1400f;

        public override void OnWorldUnload()
        {
            _solHasta.Clear();
            _agujeroHasta.Clear();
            _supremoHasta.Clear();
            _iraHasta.Clear();
            _iraColaHasta.Clear();
            _ritualColaHasta.Clear();
            // v6.241 — el aviso de la Ira también es del mundo: sin esto
            // sobrevivía al cambio de mundo.
            _iraAvisoTick.Clear();
        }

        // ================================================================
        //  v6.150 — EL HOOK DEL CONTADOR MURIÓ (la letra: «no se muestra
        // el contador… que el buff este gris y que se vaya iluminando de
        // abajo hacia arriba»): el contador por rejilla (PostDrawMenu
        // midiendo celdas a ojo) NUNCA fue fiable — ahora TODO vive en
        // el PreDraw del propio buff (EstadoDeRecargaDeLaIraDelSerExterior): el
        // icono gris encendiéndose de abajo hacia arriba + el
        // resplandor morado al 100 % + el reloj mm:ss debajo del icono,
        // con la posición REAL que vanilla le da al dibujarlo.
        // ================================================================

        /// <summary>UN TICK DEL COORDINADOR (lo llama JugadorDeFragmentos.PostUpdate
        /// — SOLO en la pantalla del dueño de los ojos).</summary>
        public static void Tick(Player p)
        {
            try
            {
                if (p == null || !p.active || p.dead) return;
                if (Main.gameMenu) return;
                // LA PANTALLA DEL DUEÑO (SP: myPlayer; MP: cada cliente
                // con SUS ojos; el host con los suyos).
                if (p.whoAmI != Main.myPlayer || Main.dedServ) return;

                int despertar = DespertarGrimorio.NivelDe(p);
                if (despertar < 7) return;   // (histórico v6.51: el primer poder nacía en el 7; hoy: el 15)

                // === EL ESCUADRÓN: cuántos ojos, cuántos con mejora, ===
                // === cuántos en su mejora FINAL                    ===
                int tipoOjo = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>();
                var mejorados = new List<Projectile>();
                int mejoras4 = 0;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || pr.type != tipoOjo) continue;
                    if (pr.owner != p.whoAmI) continue;
                    int m = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.MejorasDe(pr);
                    if (m >= 1) mejorados.Add(pr);
                    if (m >= 4) mejoras4++;
                }
                if (mejorados.Count == 0) return;

                // === EL ENEMIGO BLANCO (el más cercano y de verdad) ===
                NPC blanco = null;
                float mejorD = RADIO_CAZA * RADIO_CAZA;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    // v6.51.1 — LA CURA (la letra: «no son lanzados por los
                    // minions cuando deben ser lanzados»): el filtro viejo
                    // tenía el AMISTOSO invertido — SALTABA A LOS ENEMIGOS y
                    // solo dejaba pasar a los vecinos del pueblo (que
                    // EsObjetivo rechaza): el blanco era SIEMPRE null y los
                    // ataques combinados JAMÁS disparaban. Ahora: solo vivos
                    // — EsObjetivo hace el resto (ni amistosos ni intocables).
                    if (n == null || !n.active) continue;
                    if (!VFXCore.EsObjetivo(n)) continue;
                    float d = n.Center.DistanceSQ(p.Center);
                    if (d < mejorD) { mejorD = d; blanco = n; }
                }
                if (blanco == null) return;

                ulong ahora = Main.GameUpdateCount;

                // === v6.61/v6.62 — EL SILENCIO DE LA IRA Y SU COLA (la
                //     letra v6.61: «mientras se esta creando el haz o
                //     mientras el haz se esta disparando no pueden
                //     crearce ni agujeros negros runicos, ni soles
                //     runicos» + la letra v6.62: «hasta que el haz se
                //     acabe y hayan pasado al menos 5 segundos de
                //     acabado el haz»): mientras la ceremonia vive (la
                //     creación) o el haz de la ira dispara, los OTROS
                //     conjuros del escuadrón ESPERAN — y sus relojes NO
                //     se consumen (cada uno retoma SU turno cuando la
                //     ira termina). RitualDe encuentra EXACTAMENTE eso:
                //     la ceremonia viva… o el haz de
                //     la ira disparando (v6.60.2 — el ancla del círculo).
                //     Y mientras vive, LA COLA se empuja siempre adelante:
                //     muerto el haz, la llave guarda 315 ticks más — el
                //     silencio cubre TODO el ciclo y su resaca. ===
                bool iraViva = CeremoniaDeLaIraDelSerExteriorProyectil.RitualDe(p.whoAmI) != null;
                if (iraViva)
                    _iraColaHasta[p.whoAmI] = ahora + IRA_COLA_TICKS;
                bool iraEnCola = _iraColaHasta.TryGetValue(p.whoAmI, out ulong hastaCola)
                    && ahora < hastaCola;

                // === v6.63 — LA LEY DE UNO A LA VEZ (la letra: «cuando
                //     se esta formando un agujero negro runico, o un sol
                //     runico no se puede formar nada mas, siempre se
                //     debe formar 1 cosa a la vez y luego de que esta se
                //     forme necesita 2 segundo de gracia»): mientras UN
                //     ritual del escuadrón se está FORMANDO, NADA más
                //     abre — y al nacer la criatura, la GRACIA de 2
                //     segundos. El reloj se empuja mientras vive (el
                //     patrón de la ira): cumplido el ritual, la llave
                //     expira 135 ticks después de su ÚLTIMO tick vivo.
                //     ===
                bool ritualFormandose = RitualVivoDe(p.whoAmI);
                if (ritualFormandose)
                    _ritualColaHasta[p.whoAmI] = ahora + RITUAL_GRACIA_TICKS;
                bool ritualEnGracia = _ritualColaHasta.TryGetValue(p.whoAmI, out ulong hastaRitual)
                    && ahora < hastaRitual;
                bool circuloLibre = !ritualFormandose && !ritualEnGracia;

                if (!iraViva && !iraEnCola && circuloLibre)
                {
                    // === EL SOL RÚNICO (2+ ojos mejorados, nivel 7+) ===
                    int solesMin = DespertarGrimorio.SolesPorMinuto(despertar);
                    if (solesMin > 0 && mejorados.Count >= 2)
                    {
                        ulong hasta = _solHasta.TryGetValue(p.whoAmI, out ulong v) ? v : 0ul;
                        if (ahora >= hasta && Main.rand.Next(DADO) == 0)
                        {
                            // v6.63 — el reloj SOLO se consume si el ritual
                            //     NACIÓ de verdad — y al nacer, la ley de
                            //     uno a la vez cierra el resto del tick
                            //     (nadie más se forma en este frame).
                            if (DispararElSol(p, blanco, mejorados, despertar))
                            {
                                _solHasta[p.whoAmI] = ahora + 3600ul / (ulong)solesMin;
                                circuloLibre = false;   // YA se está formando UNA cosa
                            }
                        }
                    }

                    if (circuloLibre)
                    {
                        // === LOS AGUJEROS NEGROS (5+ ojos mejorados, nivel 10+) ===
                        int agujerosMin = DespertarGrimorio.AgujerosPorMinuto(despertar);
                        if (agujerosMin > 0 && mejorados.Count >= 5)
                        {
                            ulong hasta = _agujeroHasta.TryGetValue(p.whoAmI, out ulong v) ? v : 0ul;
                            if (ahora >= hasta && Main.rand.Next(DADO) == 0)
                            {
                                if (LanzarElAgujero(p, blanco, mejorados, despertar))
                                {
                                    _agujeroHasta[p.whoAmI] = ahora + 3600ul / (ulong)agujerosMin;
                                    circuloLibre = false;
                                }
                            }
                        }
                    }

                    if (circuloLibre)
                    {
                        // === EL SUPREMO (8+ ojos en su MEJORA 4, nivel 45+) ===
                        if (DespertarGrimorio.SupremoDisponible(despertar) && mejoras4 >= 8)
                        {
                            ulong hasta = _supremoHasta.TryGetValue(p.whoAmI, out ulong v) ? v : 0ul;
                            if (ahora >= hasta && Main.rand.Next(DADO) == 0)
                            {
                                if (LanzarElSupremo(p, blanco, mejorados, despertar))
                                {
                                    _supremoHasta[p.whoAmI] = ahora + 3600ul;   // 1/min SIEMPRE
                                    circuloLibre = false;
                                }
                            }
                        }
                    }
                }

                // === v6.59 — LA IRA DE UN SER EXTERIOR (DESPERTAR 50: el
                //     ataque que consigue el grimorio al final del camino)
                //     — EL ESCUADRÓN ENTERO cierra el círculo, reza sus
                //     rayos de perlin al centro, y de la bruma blanco-morada
                //     y los círculos rúnicos nace EL HAZ (el rayo C — EL
                //     SUEÑO) apuntando AL CURSOR del dueño y siguiéndolo
                //     TODO el lanzamiento (v6.60.2 — la letra nueva).
                //     Daño: base 1000 + la cadena mágica del grimorio +
                //     el 50 % del daño total de invocación.
                //     v6.60 — LA LETRA NUEVA: ONCE ojos y TODOS en su
                //     MEJORA MÁXIMA (el requisito), y el compás lo marca
                //     el MODO PRUEBA (5 haces/min) hasta que la prueba
                //     termine (1 cada 30 min).
                //     v6.86 — LA LETRA DE LA CIMA: el despertar 100 YA NO
                //     BASTA — además el Señor de la Luna vencido ≥ 5 veces
                //     y Aethon ≥ 1 (IraDisponible(p): los contadores los
                //     lleva JugadorCazaJefes y los pagan los OnKill). ===
                if (DespertarGrimorio.IraDisponible(p))
                {
                    // v6.146 — el buff del reloj LO LLEVA EL JUGADOR
                    // (JugadorDeFragmentos.MantenerBuffDeLaIra — nace con el
                    // nivel 100 y no se va nunca; aquí ya no se
                    // administra).

                    ulong hasta = _iraHasta.TryGetValue(p.whoAmI, out ulong v) ? v : 0ul;
                    // v6.60 — SIN DADO: la ira es EL ATAQUE AGENDADO del
                    // libro — su reloj ES el compás (el dado era el eco
                    // del patrón aleatorio del sol y los agujeros; con el
                    // compás de 5/min desfasaba el conteo a ~4,6/min).
                    // v6.63 — Y LA IRA RESPETA LA LEY DE UNO A LA VEZ
                    //     (la letra: «no se puede formar nada mas»): si
                    //     un sol o un agujero se está formando (o vive su
                    //     gracia de 2 s), la ceremonia de la ira NO
                    //     abre — su reloj queda LISTO y arranca en
                    //     cuanto el círculo se libera.
                    // v6.145 — SOLO SHIFT+CLICK IZQUIERDO (la letra:
                    // «este no se dispara automaticamente, solo se
                    // dispara si el jugador toca el Shift+click
                    // izquierdo»): el disparo automático MURIÓ — la
                    // ceremonia espera el gesto del portador. El reloj
                    // de los 10 minutos corre igual (IraLista(p) lo lee
                    // el HUD y el contador tipo buff), pero NADA
                    // estalla solo.
                    if (false && ahora >= hasta && circuloLibre)
                    {
                        // NADA DE HACES SOLAPADOS (el RC2/C del portador —
                        // SU arma): en EL COMPÁS FINAL la ira ESPERA el
                        // próximo reloj si un haz vive; EN LA PRUEBA la
                        // regla se suspende — el ciclo completo (450 de
                        // ceremonia + 800 de haz = 1.250 ticks) sería un
                        // cuello de botella de ~2,9/min y la letra pide
                        // 5/min: la ceremonia nueva arranca mientras el
                        // haz viejo vive sus últimos 80 ticks (dos haces
                        // 80 ticks, sí — el dibujado los lleva TODOS:
                        // HazSobreElMundoSistema escanea la lista entera).
                        bool hazVivo = false;
                        if (!IRA_MODO_PRUEBA)
                        {
                            for (int i = 0; i < Main.maxProjectiles; i++)
                            {
                                Projectile ph = Main.projectile[i];
                                if (ph != null && ph.active && ph.owner == p.whoAmI
                                    && ph.ModProjectile is HazDeLaLibreria)
                                {
                                    hazVivo = true;
                                    break;
                                }
                            }
                        }
                        // v6.60 — EL ESCUADRÓN DE LA IRA (la letra nueva,
                        //     exacta): ONCE ojos vivos — el escuadrón
                        //     ENTERO, el tope del Eterno ES 11 — y TODOS
                        //     en su MEJORA MÁXIMA: «si hay menos de 11
                        //     minions o no están mejorados al máximo
                        //     entonces no pueden lanzar la ira del ser
                        //     exterior» — un solo ojo sin su última
                        //     mejora y el círculo NO se cierra.
                        int ojosVivos = 0;
                        int ojosAlMax = 0;
                        if (!hazVivo)
                        {
                            for (int i = 0; i < Main.maxProjectiles; i++)
                            {
                                Projectile pr = Main.projectile[i];
                                if (pr == null || !pr.active || pr.type != tipoOjo) continue;
                                if (pr.owner != p.whoAmI) continue;
                                ojosVivos++;
                                if (global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                                        .MejorasDe(pr) >= global::AethonModPrueba.Content.Projectiles
                                        .SirvienteDeOjoEterno.MejorasMax)
                                    ojosAlMax++;
                            }
                        }
                        if (!hazVivo && ojosVivos >= IRA_OJOS_MINIMOS &&
                            ojosVivos == ojosAlMax)
                        {
                            _iraHasta[p.whoAmI] = ahora + (IRA_MODO_PRUEBA
                                ? IRA_ENFRIAMIENTO_PRUEBA : IRA_ENFRIAMIENTO_FINAL);
                            DispararLaIra(p, mejorados, despertar);
                        }
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AtaquesCombinadosSistema", exRegistro); }
        }

        // ================================================================
        //  v6.51.8 — LOS CELEBRANTES DEL NACIMIENTO (la letra: «en el
        //  nacimiento de ambos [el sol y los agujeros] los ojos
        //  correspondientes y de forma aleatoria, deben disparar su rayo
        //  de perlin al punto central del nacimiento siendo de ahi donde
        //  nace el sol runico y los agujeros negros runicos, siempre
        //  teniendo en cuenta el numero de minion necesario para el
        //  nacimiento de cada uno»): EL SOL pide 2 ojos mejorados · EL
        //  AGUJERO 5 · EL SUPREMO 8 (en su mejora 4) — elegidos AL AZAR
        //  entre los elegibles, y cada uno dispara SU RAYO DE PERLIN al
        //  PUNTO CENTRAL del ritual (el rayo sostenido del modo ritual
        //  del TruenoPerlin — de ahí nace todo).
        // ================================================================

        /// <summary>EL MÁS DESPIERTO del escuadrón (quien mide el daño
        /// del conjuro — el azar elige quiénes REZAN, no cuánto pega).</summary>
        private static Projectile ElMasDespierto(List<Projectile> ojos)
        {
            Projectile mejor = null;
            int mejorM = -1;
            foreach (Projectile ojo in ojos)
            {
                if (ojo == null || !ojo.active) continue;
                int m = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.MejorasDe(ojo);
                if (m > mejorM) { mejorM = m; mejor = ojo; }
            }
            return mejor;
        }

        /// <summary>CUÁNTOS ojos AL AZAR (Fisher-Yates sobre una copia —
        /// la letra: «de forma aleatoria»).</summary>
        private static List<Projectile> ElegirAlAzar(List<Projectile> piscina, int cuantos)
        {
            var copia = new List<Projectile>(piscina);
            for (int i = copia.Count - 1; i > 0; i--)
            {
                int j = Main.rand.Next(i + 1);
                Projectile tmp = copia[i]; copia[i] = copia[j]; copia[j] = tmp;
            }
            int n = Math.Min(cuantos, copia.Count);
            return copia.GetRange(0, n);
        }

        /// <summary>LOS CELEBRANTES REZAN: cada ojo elegido dispara SU
        /// RAYO DE PERLIN al PUNTO CENTRAL del ritual (el MODO RITUAL del
        /// TruenoPerlin: sostenido TODO el parto, de la córnea del ojo al
        /// punto donde el sol o el agujero nacerá — sin golpe: es la
        /// reverencia del nacimiento, no un ataque).</summary>
        private static void LosCelebrantesRezan(List<Projectile> celebrantes, Projectile ritual)
        {
            if (ritual == null || !ritual.active) return;
            foreach (Projectile ojo in celebrantes)
            {
                if (ojo == null || !ojo.active) continue;
                Projectile.NewProjectile(ojo.GetSource_FromAI(),
                    ritual.Center, Vector2.Zero,
                    ModContent.ProjectileType
                        <global::AethonModPrueba.Content.Projectiles.Cosmic.TruenoPerlinProyectil>(),
                    0, 0f, ritual.owner,
                    2f,                  // EL MODO: RITUAL (sostenido, sin golpe)
                    ojo.whoAmI * 1f,     // la boca: ESTE ojo
                    ritual.whoAmI * 1f); // el ancla: EL PUNTO CENTRAL del ritual
            }
        }

        // ================================================================
        //  EL SOL RÚNICO COMBINADO
        // ================================================================

        /// <summary>LA CEREMONIA DEL SOL (v6.51.2 — LA LETRA: «para
        /// los soles rúnicos el rayo convergente tome 2 SEGUNDOS en
        /// crearlo y lanzarlo al enemigo… deben aparecer encima del
        /// jugador»): DOS ojos mejorados — AL AZAR entre el escuadrón
        /// (v6.51.8: la letra de los celebrantes) — disparan SUS RAYOS
        /// DE PERLIN al PUNTO CENTRAL del ritual y ENCIMA DEL JUGADOR
        /// nace EL RAYO CONVERGENTE — 2 segundos de rayos que convergen
        /// y CREAN el sol — y al cumplir, el sol sale DISPARADO al
        /// enemigo (su homing hace el resto: daño de área, quemadura y
        /// la nova final).
        /// v6.63 — devuelve SI EL RITUAL NACIÓ (la ley de uno a la vez
        /// del Tick solo consume el reloj cuando de verdad se abrió).</summary>
        private static bool DispararElSol(Player p, NPC blanco,
            List<Projectile> mejorados, int despertar)
        {
            try
            {
                // v6.51.8 — LOS DOS CELEBRANTES, AL AZAR (la letra: «los
                // ojos correspondientes y de forma aleatoria… siempre
                // teniendo en cuenta el numero de minion necesario para
                // el nacimiento de cada uno»: el sol pide DOS).
                var celebrantes = ElegirAlAzar(mejorados, 2);

                // EL DAÑO LO MIDE EL MÁS DESPIERTO (el azar elige quiénes
                // rezan, no cuánto pega el conjuro — el patrón de siempre).
                Projectile lider = ElMasDespierto(mejorados);
                if (lider == null) return false;
                int nivelOjo = (int)MathF.Floor(lider.ai[2]);
                float multMejoras = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                    .MultMejoras(lider);
                int danoRayo = Math.Max(1, (int)(lider.damage *
                    EscalaDeArmas.MinionContactDamageMult(nivelOjo) * multMejoras));

                // EL DAÑO DEL SOL QUE NACERÁ (viaja en ai[2] del ritual):
                // la combinación ×3… y CADA ANILLO EXTRA LO AUMENTA (la
                // letra de la .51.9: «con cada anillo runico extra del sol
                // runico este aumenta su daño tambien» — +50 % por anillo
                // de más: ×3 con 1 · ×4,5 con 2 · ×6 con 3). El DESPERTAR
                // ya viaja DENTRO del daño del ojo líder (se hornea al
                // invocarlo — DanoOjosDelEterno: cuenta UNA vez), y el
                // v6.88: el HITO del escuadrón (cada 20 niveles) se cobra UNA vez vía BonusHitoVivo (la
                // auditoría de la .51.9: antes el despertar se multiplicaba
                // DOS veces aquí).
                int anillos = DespertarGrimorio.AnillosDelSol(despertar);
                int danoSol = Math.Max(1, (int)(danoRayo * 3f *
                    (1f + 0.5f * (anillos - 1)) *
                    global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.BonusHitoVivo(lider)));

                // EL RAYO CONVERGENTE: 2 SEGUNDOS de ceremonia ENCIMA DEL
                // JUGADOR — al cumplir, EL SOL nace EN SU PUNTO CENTRAL
                // (donde los celebrantes clavaron sus rayos) y sale al
                // enemigo.
                Projectile ritual = Projectile.NewProjectileDirect(
                    p.GetSource_Misc("SolCombinado"),
                    p.Center + new Vector2(0f, -150f), Vector2.Zero,
                    ModContent.ProjectileType
                        <global::AethonModPrueba.Content.Projectiles.Cosmic.RayoConvergenteProyectil>(),
                    0, 0f, p.whoAmI,
                    1f,                          // EL MODO: SOL
                    blanco.whoAmI * 1f,          // el blanco elegido
                    danoSol * 1f);               // el daño combinado

                // LOS CELEBRANTES REZAN AL CENTRO (la letra de la .51.8):
                // sus rayos de perlin SOSTENIDOS todo el ritual — de sus
                // córneas al punto donde el sol nacerá.
                LosCelebrantesRezan(celebrantes, ritual);

                // EL BRILLO DE LOS ELEGIDOS (la reverencia los marca).
                foreach (Projectile ojo in celebrantes)
                {
                    if (ojo == null || !ojo.active) continue;
                    for (int k = 0; k < 10; k++)
                    {
                        Dust d = Dust.NewDustPerfect(ojo.Center, DustID.GoldFlame,
                            Main.rand.NextVector2Circular(3.5f, 3.5f), 128, default, 1.2f);
                        d.noGravity = true;
                    }
                }

                // v6.63 — LA VOZ YA NO VIVE AQUÍ (la letra: «mejora los
                //     sonidos de CUANDO APARECEN los agujeros negros
                //     runicos y los soles runicos»): el sonido del sol
                //     suena EN EL NACIMIENTO — RayoConvergente.Lanzar
                //     dispara RunaNaceSol en el tick exacto en que el
                //     sol APARECE. Al abrir el ritual queda el cine de
                //     los ojos, su brillo y LA CARGA RÚNICA (RunaCarga,
                //     v6.64 — el rugido que sube, ya sin campana).
                return true;
            }
            catch { return false; }
        }

        // ================================================================
        //  LOS AGUJEROS NEGROS COMBINADOS
        // ================================================================

        /// <summary>EL RITUAL DEL AGUJERO (v6.51.2 — LA LETRA: «para
        /// los agujeros negros rúnicos tome 3 SEGUNDOS»): con 5+ ojos
        /// mejorados, CINCO de ellos — AL AZAR (v6.51.8: la letra de los
        /// celebrantes) — disparan SUS RAYOS DE PERLIN al PUNTO CENTRAL
        /// del ritual y ENCIMA DEL JUGADOR nace EL RAYO CONVERGENTE de 3
        /// segundos — y al cumplir, uno de los CUATRO RÚNICOS al azar
        /// (nivel 25+: su versión ASCENDIDA) nace EN ESE PUNTO CENTRAL.
        /// EL DAÑO nace de los ojos combinados.
        /// v6.63 — devuelve SI EL RITUAL NACIÓ (la ley de uno a la vez
        /// del Tick solo consume el reloj cuando de verdad se abrió).</summary>
        private static bool LanzarElAgujero(Player p, NPC blanco,
            List<Projectile> mejorados, int despertar)
        {
            try
            {
                bool ascendidos = DespertarGrimorio.AgujerosAscendidos(despertar);

                // v6.51.8 — LOS CINCO CELEBRANTES, AL AZAR (la letra: el
                // agujero pide CINCO ojos mejorados — los que el azar
                // elija del escuadrón).
                var celebrantes = ElegirAlAzar(mejorados, 5);

                // EL DAÑO COMBINADO: el rayo del ojo más despierto × los
                // celebrantes que abren la puerta (×1,45 en ascendidos).
                // v6.51.9 — LA AUDITORÍA: el DESPERTAR ya vive dentro del
                // daño del ojo líder (horneado al invocarlo — DanoOjos
                // DelEterno) y NO se vuelve a multiplicar aquí; v6.88: el
                // HITO del escuadrón (cada 20 niveles) se cobra UNA vez vía BonusHitoVivo.
                Projectile lider = ElMasDespierto(mejorados);
                if (lider == null) return false;
                // v6.68 — LA VUELTA A CASA: el daño del conjuro vuelve a
                //     leer el NIVEL DEL LIBRO del ojo líder (la letra:
                //     «todos los buff aumentaran solo con el nivel del
                //     libro, dejemos al despertar para habilidades y
                //     poderes como soles agujeros negros y el haz»).
                int nivelOjo = (int)MathF.Floor(lider.ai[2]);
                float multMejoras = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                    .MultMejoras(lider);
                int danoRayo = Math.Max(1, (int)(lider.damage *
                    EscalaDeArmas.MinionContactDamageMult(nivelOjo) * multMejoras));
                int dano = Math.Max(1, (int)(danoRayo * (ascendidos ? 4.5f : 3.2f) *
                    global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.BonusHitoVivo(lider)));

                // EL RAYO CONVERGENTE: 3 SEGUNDOS de ceremonia — al
                // cumplir, la puerta (el agujero rúnico al azar — los
                // ascendidos si el despertar los trajo) se abre EN EL
                // PUNTO CENTRAL donde los celebrantes clavaron sus rayos
                // (la elección del tipo la hace el ritual al cumplir: es
                // UN AZAR de cada lanzamiento, como manda la letra).
                Projectile ritual = Projectile.NewProjectileDirect(
                    p.GetSource_Misc("AgujeroCombinado"),
                    p.Center + new Vector2(0f, -150f), Vector2.Zero,
                    ModContent.ProjectileType
                        <global::AethonModPrueba.Content.Projectiles.Cosmic.RayoConvergenteProyectil>(),
                    0, 0f, p.whoAmI,
                    2f,                          // EL MODO: AGUJERO
                    blanco.whoAmI * 1f,
                    dano * 1f);

                // LOS CELEBRANTES REZAN AL CENTRO (la letra de la .51.8).
                LosCelebrantesRezan(celebrantes, ritual);

                // EL TEATRO DE LA APERTURA (las chispas de los elegidos).
                foreach (Projectile ojo in celebrantes)
                {
                    if (ojo == null || !ojo.active) continue;
                    Dust d = Dust.NewDustPerfect(ojo.Center, DustID.Shadowflame,
                        Main.rand.NextVector2Circular(2.5f, 2.5f), 140,
                        new Color(140, 60, 210), 1f);
                    d.noGravity = true;
                }
                // v6.63 — LA VOZ YA NO VIVE AQUÍ: RunaNaceVacio suena
                //     EN EL NACIMIENTO (RayoConvergente.Lanzar, el tick
                //     exacto en que la puerta SE ABRE — ver el comentario
                //     de DispararElSol).
                return true;
            }
            catch { return false; }
        }

        /// <summary>EL SUPREMO (nivel 45+): «un nuevo tipo de agujero negro
        /// runico independiente… Agujero Negro Supremo y Agujero Supremo
        /// Aurora… su daño es aún mayor que el de los agujeros negros
        /// ascendidos y se necesitan el ataque combinado de 8 minions o
        /// más en su mejora número 4» — uno por minuto, al azar entre los
        /// DOS. v6.51.2: SU RITUAL TAMBIÉN (el rayo convergente de 3
        /// segundos — la carta fuerte se anuncia). v6.51.8: OCHO ojos en
        /// su mejora 4 — AL AZAR — disparan SUS RAYOS al PUNTO CENTRAL
        /// (la letra de los celebrantes) y el SUPREMO/AURORA nace ahí.
        /// v6.63 — devuelve SI EL RITUAL NACIÓ (la ley de uno a la vez
        /// del Tick solo consume el reloj cuando de verdad se abrió).</summary>
        private static bool LanzarElSupremo(Player p, NPC blanco,
            List<Projectile> mejorados, int despertar)
        {
            try
            {
                // v6.51.8 — LA PISCINA DEL SUPREMO: solo los ojos en SU
                // MEJORA 4 (la letra: «el ataque combinado de 8 minions
                // o más en su mejora número 4») — y OCHO de ellos, AL
                // AZAR, son los celebrantes.
                var enLaCuarta = new List<Projectile>();
                foreach (Projectile ojo in mejorados)
                {
                    if (ojo == null || !ojo.active) continue;
                    if (global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                            .MejorasDe(ojo) >= 4)
                        enLaCuarta.Add(ojo);
                }
                var celebrantes = ElegirAlAzar(enLaCuarta, 8);

                Projectile lider = ElMasDespierto(enLaCuarta);
                if (lider == null) return false;
                // v6.68 — LA VUELTA A CASA (igual que el sol y los agujeros):
                //     el NIVEL DEL LIBRO del líder, no el despertar.
                int nivelOjo = (int)MathF.Floor(lider.ai[2]);
                float multMejoras = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                    .MultMejoras(lider);
                int danoRayo = Math.Max(1, (int)(lider.damage *
                    EscalaDeArmas.MinionContactDamageMult(nivelOjo) * multMejoras));
                // v6.51.9 — LA AUDITORÍA: igual que el sol y los agujeros —
                // el despertar vive DENTRO del daño del líder (horneado) y
                // el v6.88: el HITO del escuadrón (cada 20 niveles) se cobra UNA vez vía BonusHitoVivo.
                int dano = Math.Max(1, (int)(danoRayo * 6.5f *
                    global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.BonusHitoVivo(lider)));

                // EL RAYO CONVERGENTE DEL SUPREMO: 3 segundos — al cumplir,
                // el SUPREMO o el AURORA (al azar) se abre EN EL PUNTO
                // CENTRAL donde los ocho clavaron sus rayos.
                Projectile ritual = Projectile.NewProjectileDirect(
                    p.GetSource_Misc("SupremoCombinado"),
                    p.Center + new Vector2(0f, -150f), Vector2.Zero,
                    ModContent.ProjectileType
                        <global::AethonModPrueba.Content.Projectiles.Cosmic.RayoConvergenteProyectil>(),
                    0, 0f, p.whoAmI,
                    3f,                          // EL MODO: SUPREMO
                    blanco.whoAmI * 1f,
                    dano * 1f);

                // LOS OCHO REZAN AL CENTRO (la letra de la .51.8).
                LosCelebrantesRezan(celebrantes, ritual);

                // LA SOLEMNIDAD: los elegidos estallan (la carta fuerte
                // del grimorio despierto).
                foreach (Projectile ojo in celebrantes)
                {
                    if (ojo == null || !ojo.active) continue;
                    for (int k = 0; k < 6; k++)
                    {
                        Dust d = Dust.NewDustPerfect(ojo.Center, DustID.PurpleTorch,
                            Main.rand.NextVector2Circular(3.5f, 3.5f), 150,
                            new Color(190, 130, 255), 1.2f);
                        d.noGravity = true;
                    }
                }
                // v6.63 — LA VOZ YA NO VIVE AQUÍ: el supremo también
                //     recibe SU RunaNaceVacio en el nacimiento (una
                //     octava más abajo — RayoConvergente.Lanzar, el tick
                //     exacto en que la puerta más honda SE ABRE).
                // v6.51.8 — EL RUGIDO MURIÓ (la letra: «al parecer los 2
                //     agujeros negros runicos supremos hace ruido de jefes
                //     al aparecer, bueno no deben hacer ningun ruido, deben
                //     ser como los otros»): el SoundID.Roar de la apertura
                //     del ritual supremo MUERE — silenciosos como los otros.
                return true;
            }
            catch { return false; }
        }

        // ================================================================
        //  v6.59 — LA IRA DE UN SER EXTERIOR (el despertar 50)
        // ================================================================

        /// <summary>LA CEREMONIA DE LA IRA: nace el ritual (el proyectil
        /// que cierra el círculo del escuadrón, recibe los rayos de perlin
        /// y gesta la bruma blanco-morada + los círculos rúnicos) con el
        /// blanco elegido y EL DAÑO DEL HAZ calculado AQUÍ — al cumplir
        /// sus 450 ticks, EL engendra EL HAZ (el rayo C — EL SUEÑO) ya
        /// disparando. La letra: «el daño base del rayo que es 1000, mas
        /// el calculo correspondiente para el aumento de daño magico, mas
        /// el 50% del total del daño de invocacion».</summary>
        /// <summary>v6.145 — ¿ESTÁ LISTA LA IRA? El reloj de los 10
        /// minutos (lo lee el HUD y el contador tipo buff): true si el
        /// cooldown se cumplió.</summary>
        public static bool IraLista(Player p)
        {
            if (p == null || !p.active) return false;
            ulong ahora = Main.GameUpdateCount;
            ulong hasta = _iraHasta.TryGetValue(p.whoAmI, out ulong v) ? v : 0ul;
            return ahora >= hasta;
        }

        /// <summary>v6.145 — LOS TICKS QUE FALTAN (el contador tipo
        /// buff): lo que queda del reloj, en ticks de juego.</summary>
        public static ulong IraRestante(Player p)
        {
            if (p == null || !p.active) return 0ul;
            ulong ahora = Main.GameUpdateCount;
            ulong hasta = _iraHasta.TryGetValue(p.whoAmI, out ulong v) ? v : 0ul;
            return ahora >= hasta ? 0ul : hasta - ahora;
        }

        /// <summary>v6.145 — EL GESTO DEL PORTADOR (la letra: «solo se
        /// dispara si el jugador toca el Shift+click izquierdo»): el
        /// Shift+click nuevo de la ira. Cobra el reloj de los 10 min y
        /// dispara LA CEREMONIA — nada automático, TODO gesto.</summary>
        public static void ShiftClickDeLaIra(Player p)
        {
            try
            {
                if (p == null || !p.active || p.dead) return;
                if (!DespertarGrimorio.IraDisponible(p))
                {
                    // v6.153 — LA VOZ DEL CANDADO (la letra: «la ira no
                    // se activa»): el gesto sostenido con el despertar
                    // bajo NO puede ser un silencio — el libro DICE por
                    // qué no nace la Ira.
                    AvisarIra(p, "Mods.AethonModPrueba.Ira.AvisoDespertar");
                    return;
                }
                if (!IraLista(p))
                {
                    // v6.153 — EL RELOJ TAMBIÉN HABLA: la Ira recarga —
                    // el portador lo sabe en voz, no en vacío.
                    AvisarIra(p, "Mods.AethonModPrueba.Ira.AvisoRecarga");
                    return;
                }

                // el escuadrón de siempre — v6.153: YA NO se exige que
                // TODO esté al máximo (ese silencio extra mataba el
                // gesto tras cualquier mejora pendiente)
                int tipoOjo = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>();
                var mejorados = new List<Projectile>();
                int ojosVivos = 0;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || pr.type != tipoOjo) continue;
                    if (pr.owner != p.whoAmI) continue;
                    mejorados.Add(pr);
                    ojosVivos++;
                }
                if (ojosVivos < IRA_OJOS_MINIMOS)
                {
                    // v6.153 — LA VOZ DEL ESCUADRÓN: faltan ojos y el
                    // libro lo dice con la cifra exacta.
                    if (p.whoAmI == Main.myPlayer && !Main.dedServ)
                        Main.NewText(Language.GetTextValue(
                                "Mods.AethonModPrueba.Ira.AvisoOjos", IRA_OJOS_MINIMOS, ojosVivos),
                            new Color(196, 138, 255));
                    return;
                }

                // v6.153 — EL RELOJ SE COBRA SOLO SI LA CEREMONIA NACE:
                // el portador NO paga 10 minutos por una Ira sin
                // nacimiento (la causa silenciosa más cruel de la v6.152).
                if (DispararLaIra(p, mejorados, DespertarGrimorio.NivelDe(p)))
                    _iraHasta[p.whoAmI] = Main.GameUpdateCount + IRA_ENFRIAMIENTO_FINAL;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AtaquesCombinadosSistema", exRegistro); }
        }

        /// <summary>v6.153 — LA VOZ DE LA IRA BLOQUEADA (la letra: «la
        /// ira no se activa»): cada candado del gesto HABLA — un texto
        /// morado en la pantalla del portador (una voz cada 2 s: el hold
        /// no ametralla el chat). Sin esto el gesto era un pozo: contabas
        /// los 2 s y no pasaba NADA.</summary>
        private static void AvisarIra(Player p, string clave)
        {
            try
            {
                if (p == null || p.whoAmI != Main.myPlayer || Main.dedServ) return;
                if (_iraAvisoTick.TryGetValue(p.whoAmI, out ulong t) &&
                    Main.GameUpdateCount - t < 120ul) return;
                _iraAvisoTick[p.whoAmI] = Main.GameUpdateCount;
                Main.NewText(Language.GetTextValue(clave), new Color(196, 138, 255));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AtaquesCombinadosSistema", exRegistro); }
        }

        private static readonly System.Collections.Generic.Dictionary<int, ulong> _iraAvisoTick =
            new System.Collections.Generic.Dictionary<int, ulong>();

        /// <summary>v6.153 — LA IRA NACE SIEMPRE QUE EL GESTO SE CUMPLA:
        /// devuelve false SOLO si no hay escuadrón. EL BLANCO PROPIO
        /// MURIÓ como requisito — el haz se apunta con el cursor desde
        /// la v6.60; exigir un enemigo a 2400 px mataba el gesto en
        /// arenas vacías y el usuario leía «la ira no se activa». El
        /// reloj de los 10 min (lo cobra el llamador) solo corre con
        /// true: sin ceremonia no hay pago.</summary>
        private static bool DispararLaIra(Player p, List<Projectile> mejorados, int despertar)
        {
            try
            {
                // EL DAÑO (la letra, exacta): base 1000 + cadena mágica +
                // 50 % del daño total de invocación.
                Projectile lider = ElMasDespierto(mejorados);
                if (lider == null) return false;
                int nivel = (int)MathF.Floor(lider.ai[2]);
                int dano = DanoDeLaIra(p, nivel, lider, despertar);

                // v6.67 — LA CEREMONIA NACE EN EL PUNTO DE NACIMIENTO
                //     (la letra del usuario: «para centrar los pequeños
                //     rayos electricos, toma como pocision el lugar de
                //     nacimiento del haz, tambien puedes tomar como posicion
                //     las mismas brumas del lugar de nacimiento»): la
                //     ceremonia YA NO nace a los pies del jugador para
                //     «subir» flotando 20 ticks hasta su altura — nace
                //     DIRECTAMENTE dondel haz nacerá (el libro si está
                //     fuera cazando · −100 px sobre el dueño si está en
                //     casa). LA FUGA que esto mata: durante la subida vieja
                //     el ancla VIAJABA, los puestos del círculo viajaban
                //     con ella y los ojos llegaban TARDE — la bola de
                //     rayitos (clavada al ancla) quedaba DESCENTRADA del
                //     anillo VISIBLE unos 15-20 px TODO el arranque. AHORA
                //     el ancla es UN PUNTO FIJO desde el tick 0: rayitos ·
                //     brumas · puestos del círculo · el haz que nacerá —
                //     TODO lo que el jugador ve vive en EL MISMO punto.
                Vector2? libroNace = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                    .PosicionDelLibro(p);
                Vector2 nacimiento = libroNace is Vector2 lc
                    ? lc
                    : p.MountedCenter + new Vector2(0f, -100f);

                Projectile.NewProjectile(p.GetSource_Misc("IraSerExterior"),
                    nacimiento, Vector2.Zero,
                    ModContent.ProjectileType<CeremoniaDeLaIraDelSerExteriorProyectil>(),
                    0, 0f, p.whoAmI,
                    0f,                   // ai[0]: LIBRE (v6.60.2: el rumbo es del cursor — el blanco murió con la mira)
                    dano * 1f,            // ai[1]: EL DAÑO DEL HAZ
                    0f);                  // ai[2]: la edad (la llena su IA)

                // LA SOLEMNIDAD: el escuadrón entero estalla en polvo
                // blanco-morado — el círculo empieza.
                int tipoOjoIra = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || pr.type != tipoOjoIra) continue;
                    if (pr.owner != p.whoAmI) continue;
                    for (int k = 0; k < 5; k++)
                    {
                        bool blanca = Main.rand.NextBool(2);
                        Dust d = Dust.NewDustPerfect(pr.Center,
                            blanca ? DustID.PurpleTorch : DustID.Shadowflame,
                            Main.rand.NextVector2Circular(3.5f, 3.5f), 150,
                            blanca ? new Color(235, 225, 255) : new Color(150, 90, 220), 1.1f);
                        d.noGravity = true;
                    }
                }

                // v6.61 — LA VOZ DEL EXTERIOR MURIÓ (la letra: «la
                //     creacion del haz no necesita sonidos de terraria,
                //     ya tiene su propio sonido»): el Item122 de
                //     Terraria calla — la ira YA tiene su voz (la carga
                //     del RC2 a los 150 ticks de la ceremonia y su bucle
                //     de disparo). El nacimiento del ritual es MUDO:
                //     solo el cine de los ojos y el polvo blanco-morado.
                return true;    // v6.153 — la ceremonia nació: el reloj se cobra
            }
            catch { return false; }   // v6.153 — sin ceremonia no hay pago
        }

        /// <summary>EL DAÑO DE LA IRA (la letra, EXACTA): «el daño base
        /// del rayo que es 1000, mas el calculo correspondiente para el
        /// aumento de daño magico, mas el 50% del total del daño de
        /// invocacion, ese total es lo que se obtiene al terminar todos
        /// los calculos».
        ///
        /// (1) LA PARTE MÁGICA — la cadena EXACTA del clic izquierdo del
        ///     Eterno (GrimorioEterno.ModifyWeaponDamage, multiplicador
        ///     por multiplicador) aplicada sobre la BASE 1000: el nivel
        ///     (+2,2 %/nivel — MagicDamageMult), el bonus de maná bajo
        ///     (LowManaDamageMult), el festín de armas
        ///     (BonusDanoArmasDevoradas), el despertar (+1 %/nivel —
        ///     BonusDano), la reforja viva (la columna Daño del peldaño)
        ///     y las esencias del portador vestidas por la presencia del
        ///     libro (BonusDanoEsencias × FactorDelLibro — como DanoOjos
        ///     DelEterno).
        /// (2) LA PARTE DE INVOACIÓN — el 50 % del daño TOTAL del
        ///     escuadrón: el rayo del ojo MÁS DESPIERTO (el patrón de la
        ///     casa — lider.damage YA trae SU cadena horneada: la suya
        ///     propia de invocación +1,5 %/nivel, el despertar, lo
        ///     devorado, la reforja, las esencias) escalado por
        ///     MinionContactDamageMult, SUS mejoras y EL HITO VIVO del
        ///     escuadrón (v6.90: cada 20 niveles de despertar — como el
        ///     rayo y los conjuros) — el daño completo del ataque de
        ///     invocación, al 50 %.</summary>
        private static int DanoDeLaIra(Player p, int nivel, Projectile lider, int despertar)
        {
            // (1) LA CADENA MÁGICA DEL GRIMORIO sobre la base 1000.
            float magica = 1000f
                * EscalaDeArmas.MagicDamageMult(Math.Max(0, nivel))
                * EscalaDeArmas.LowManaDamageMult(p.statMana, p.statManaMax2)
                * (1f + Players.JugadorDeFragmentos.BonusDanoArmasDevoradas(p))
                * (1f + DespertarGrimorio.BonusDano(despertar))
                * (1f + Content.Weapons.GrimorioEterno.PeldanoDe(Math.Max(1, nivel)).Dano)
                * (1f + Players.JugadorDeFragmentos.BonusDanoEsencias(p)
                    * Content.Globals.AlmaEternoGlobalItem.FactorDelLibro(p));

            // (2) EL 50 % DEL DAÑO TOTAL DE INVOACIÓN (el rayo del ojo más
            //     despierto — el ataque del escuadrón, completo).
            //     v6.68 — LA VUELTA A CASA: de vuelta con el NIVEL DEL
            //     LIBRO (MinionContactDamageMult — la cadena de siempre).
            //     v6.90 — EL HITO VIVO TAMBIÉN (la auditoría: el «daño
            //     TOTAL de invocación» del escuadrón incluye sus hitos
            //     cada 20 niveles — BonusHitoVivo, como el rayo y los
            //     conjuros: una sola vez, en todas partes).
            float multMejoras = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                .MultMejoras(lider);
            float hitoVivo = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                .BonusHitoVivo(lider);
            float danoOjo = lider.damage
                * EscalaDeArmas.MinionContactDamageMult(nivel) * multMejoras * hitoVivo;

            // (3) v6.224 — EL +10 % DEL ANDAR ESTELAR YA NO SE HORNEA AQUÍ.
            //     La primera idea (multiplicar el daño del haz al nacer) se
            //     retiró: el haz hiere con proyectiles DE VERDAD, que pasan
            //     por el pipeline de vanilla, y el pipeline ya aplica el
            //     bono en el instante del golpe (ModifyHitNPCWithProj →
            //     FactorEstelar). Horneado aquí, el bono entraba DOS VECES
            //     (al nacer y al golpear: +21 % en vez de +10 %) y quedaba
            //     congelado: si el jinete se bajaba del destello antes de
            //     que el haz llegara, el golpe seguía con él (y al revés).
            //     Aquí el haz vuelve a nacer con su daño limpio.
            return Math.Max(1, (int)(magica + danoOjo * 0.5f));
        }
    }
}
