using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.DataStructures;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.Globals;
using AethonModPrueba.Content.Mounts;

namespace AethonModPrueba.Content.Weapons
{
    /// <summary>
    /// GRIMORIO DEL ETERNO — v6.50.102 — EL NERVIOSO JUGABLE.
    ///
    /// La letra del usuario: «creo que me quedo con el Equinoccio […] usa
    /// el proyectil del Equinoccio para el grimorio del eterno, también es
    /// hora de cambiar el sprite del grimorio del eterno, usaremos el
    /// Grimorio hambriento nervioso y su nueva mecánica para el grimorio
    /// del eterno […] el grimorio del eterno tendrá las mecánicas del
    /// grimorio hambriento nervioso pero esta vez será jugable no de
    /// prueba, así que ese minuto que dura el grimorio hambriento
    /// nervioso…». EL MERGE COMPLETO, en una sola arma:
    ///
    /// · EL CUERPO: el sprite del Grimorio Hambriento Nervioso (la familia
    ///   del ojo — temblor, glitch en tiras, sobresaltos, iris rojo) con
    ///   todas sus capas y su dibujo vivo.
    /// · EL RELOJ JUGABLE: el hambre sube 0→100% en UNA HORA
    ///   (1/216000 por tick — el Nervioso de prueba corre su minuto de
    ///   demo; la letra de la .103: «el reloj de hambre debe durar una
    ///   hora en llegar a 100% si no se alimenta el libro» — los 15 min
    ///   de la .102 se leyeron MUY RÁPIDOS). Debajo del 25% EL CAZADOR
    ///   callado; del 25% sale a cazar
    ///   si el dueño está quieto 10 s (la demo usa 5) o lleva 30 s sin
    ///   darle uso; del 50% EL IMPACIENTE — ojo ansioso, voz, temblor,
    ///   glitch, sobresaltos y las OLEADAS probables (4%→20% cada 5 s).
    ///   CADA BAJA LO ALIMENTA POR RAREZA (v6.50.104, la letra: «el
    ///   hambre deberia bajar usando la rareza de las criaturas como
    ///   fuente… cada criatura de 1 estrella solo quita el 0.1% de
    ///   hambre los jefes quitan 10%… y el hambre se reduce de 0.1% a
    ///   5% dependiendo de la rareza del monstruo»): 1★ quita 0,1% …
    ///   5★ quita 5% (lineal) y un jefe entero 10%. El clic derecho ya
    ///   NO reinicia el apetito — se alimenta MATANDO (y su sombra
    ///   devora presas enteras: mismo valor, mismo bocado).
    /// · LA CAZA PROPIA: el espíritu (GrimorioNerviosoFlotante) sale con
    ///   el TIPO del Eterno en ai[2] — su Sombra de la Página devora
    ///   presas ENTERAS (sin loot, sin crédito) y el festín egoísta paga
    ///   LA XP DEL ETERNO: el libro que come es el libro que sube de
    ///   nivel (FragmentoDeNivel).
    /// · EL DISPARO: EL EQUINOCCIO con los parámetros del Eterno — cada
    ///   disparo abre LA FUENTE DIVIDIDA sobre el dueño (o sobre el libro
    ///   flotante, si el espíritu está fuera: la regla del Nervioso):
    ///   EL DORADO con luz de sol y sus ocho rayos + EL NEGRO, disco de
    ///   eclipse con rim violeta (la bruma murió con la .102). Cada
    ///   «bolt» del sistema de niveles es una pareja día/noche completa:
    ///   1 base + 1 extra cada 3 niveles, en abanico.
    /// · LO QUE YA ERA SUYO: los niveles infinitos comiendo XP REAL (la
    ///   rareza del bestiario mide el valor, jefes con fórmula fija), el
    ///   escalado (+2.2% daño mágico, −0.3% use time, +1 slot de minion
    ///   cada 10 niveles, lifesteal del 7 en 7…), LOS OJOS DEL ETERNO en
    ///   el clic derecho (v6.50.105: los minions son los OJOS del libro —
    ///   la letra: «el minion que use el grimorio será su propio ojo»:
    ///   v6.51.7 EL ARCO DEL BÁCULO SANGUINARIO: el abanico quieto
    ///   detrás del dueño (como los murciélagos del Sanguine Staff) que
    ///   GIRA alrededor del libro flotante cuando sale a cazar, el rayo
    ///   Perlin NEGRO de bordes morados
    ///   con bruma en la punta, el círculo mágico de los agujeros
    ///   negros, el retroceso al disparar y el parpadeo independiente)
    ///   y LOS TRES ESTADOS (sostenido/barra rápida/guardado).
    ///
    /// Sin maná (la regla de la casa — el hambre ES el coste).
    /// </summary>
    public class GrimorioEterno : GrimorioHambrientoNervioso
    {
        // === EL CUERPO DEL NERVIOSO (v6.50.102): mismo sprite que la
        //     familia del ojo — una sola fuente de verdad para el arte ===
        public override string Texture => "AethonModPrueba/Content/Weapons/GrimorioHambrientoNervioso";

        // === EL RELOJ JUGABLE: 0→100% en UNA HORA (216.000 ticks — la
        //     letra de la .103: una hora si no se alimenta el libro).
        //     El Nervioso de prueba corre su minuto de demo (1/3600) — el
        //     Eterno es para PARTIDA DE VERDAD: el hambre vuelve a ser una
        //     presión, no un espectáculo. Hitos del reloj: 25% (EL CAZADOR)
        //     a los 15 min, 50% (LA IMPACIENCIA) a los 30 min, 100% a la
        //     hora exacta. ===
        private static readonly EstadoGrimorio _estadoEterno = new EstadoGrimorio
        {
            Nervioso = true,
            // v6.142 — LA MÁQUINA DEL NERVIOSO A VELOCIDAD NORMAL (la
            // letra: «el indicador real es el que se usa en el Grimorio
            // Hambriento Nervioso… la diferencia es que en el grimorio
            // hambriento nervioso la mecanica esta acelerada por
            // motivos de prueba»): el Eterno ES el Nervioso jugable —
            // SU reloj de UNA HORA (1/216000; el minuto del Nervioso
            // de prueba es la demo acelerada), SU ojo rojo (la rampa
            // 20%→80%), SU inquietud (50%+), SU caza propia (25%+) y
            // SU festín (CambioHambrePorPresa: la criatura −1%, el jefe
            // −10%, la presa de estatua +1%…+5% — v6.195). EL OJO ROJO E
            // INQUIETO ES EL ÚNICO INDICADOR DE HAMBRE.
            TasaHambre = 1f / 216000f,
        };
        protected override EstadoGrimorio Estado => _estadoEterno;
        internal static EstadoGrimorio EstadoEterno => _estadoEterno;

        // === v6.195 (T8) — LA REGLA ÚNICA DEL HAMBRE. La letra del usuario
        //     (transcripción literal, sin tildes en el original): «todas
        //     las criaturas disminuyen el hambre del grimorio en 1% y los
        //     jefes en 10%, pero si la criatura sale de una estatua estas
        //     le dan hambre o sea vuelven al grimorio del eterno mas
        //     hambriento, cada criatura aumenta su hambre de 1% a 5%,
        //     dandole mas hambre al grimorio y de esa forma activando mas
        //     rapido las oleadas de hambre, es la forma que tiene el mod
        //     para farmear esencias del eterno».
        //     UNA sola función para TODOS los caminos que alimentan al libro
        //     — la baja acreditada del portador (GlobalNPCDeExperiencia.OnKill, con
        //     cualquier ataque del grimorio o de sus criaturas) y la presa
        //     que devora su propia sombra (GrimorioHambrientoNervioso.
        //     AbsorberPresa) —: la cifra ya no puede discrepar entre
        //     caminos (antes la sombra comía plano y la baja acreditada
        //     comía por rareza: 0,1%…5%).
        //     LA ESCALA DE LA ESTATUA: las ESTRELLAS del bestiario
        //     (SistemaDeNivelDeFragmentos.EstrellasDe, 1★…5★) — +1% la chusma de
        //     estatua (zombi, esqueleto, murciélago: 1★), +2%…+5% las
        //     criaturas más raras que salgan de una estatua. La letra no
        //     dice qué decide entre 1% y 5%: INTERPRETO que es la rareza de
        //     la criatura, medida con su rareza de bestiario (la misma
        //     fuente que ya usa la XP).
        //     UN JEFE, UN FESTÍN: las partes en cascada (cuerpo/cola de los
        //     gusanos, ojo del Muro, manos/cabeza del Señor de la Luna,
        //     cabeza del Golem — SistemaDeNivelDeFragmentos.EsParteDeJefe) y todo
        //     segmento encadenado cuyo principal es OTRO NPC no mueven el
        //     hambre: los −10% los cobra la pieza que mata al jefe (la
        //     misma regla que la XP desde la v6.46: una derrota, un cobro).
        //     Hasta la v6.194 cada segmento del Devorador cobraba su 10%
        //     (67 segmentos = 670% de un solo jefe).
        // v6.188 — LA CUARENTENA DE LAS SOMBRAS DEL DESPERTAR (la letra:
        //     «una vez que aparece la sombra de la página del despertar 119
        //     y 120, no volverá a aparecer hasta dentro de 10 minutos»).
        // v6.189 — EL RELOJ QUE SÍ TERMINA (la letra: «despues de activarla
        //     1 vez […] no vuelve a salir»): la v6.188 comparaba
        //     Main.GameUpdateCount con un static de proceso — un reloj
        //     ABSOLUTO que no viaja en el .plr y no era de ningún libro.
        //     AHORA el REMANENTE en ticks vive en el ALMA de ESTE libro
        //     (AlmaEternoGlobalItem.SombraCuarentenaRestante) y
        //     UpdateInventory lo descuenta tick a tick: a 0 el disparador
        //     vuelve a estar armado — en la misma sesión y tras guardar/cargar.
        /// <summary>Lo que arranca el remanente al nacer una aparición: los
        /// 300 ticks de vida de los brazos + 60 (un segundo de respiro).
        /// v6.191 (N7) — LA LETRA MANDA SOBRE LOS 10 MINUTOS («las Sombras de
        /// la página del despertar 119 y 120 no aparecen mejora sus
        /// probabilidades a 5% por cada ataque»): con la cuarentena de 36.300
        /// ticks de la v6.188, «un 5 % POR CADA ATAQUE» era mentira 10 minutos
        /// de cada 10 — tras la primera aparición NINGÚN ataque podía sacarlas.
        /// Era la causa principal del «no aparecen». Ahora la puerta vuelve a
        /// armarse un segundo después de que los brazos se apaguen: cada
        /// ataque vuelve a tener de verdad su 5 %.</summary>
        internal const int CuarentenaSombraTicks = 300 + 60;

        /// <summary>EL CAMBIO DE HAMBRE DE UNA PRESA, CON SIGNO (v6.195):
        /// negativo = el libro sacia su hambre, positivo = la presa le DA
        /// hambre, 0 = no mueve el medidor (partes en cascada de un jefe).
        /// La letra: criatura −1% · jefe −10% · criatura de estatua +1%…+5%
        /// según su rareza de bestiario. Se llama con el NPC ANTES de
        /// apagarlo o en OnKill. cadenaEntera = true sólo cuando la sombra
        /// del libro devora un jefe multi-segmento de UN bocado (su
        /// principal es el festín: nadie corona a nadie en esa muerte).</summary>
        internal static float CambioHambrePorPresa(NPC presa, bool cadenaEntera = false)
        {
            if (presa == null)
                return 0f;
            // LA LEY DE LAS ESTATUAS PRIMERO: la ilusión NO alimenta, da
            // hambre — aunque sea rara o (en otro mod) un jefe de estatua.
            // La marca es la de vanilla (NPC.SpawnedFromStatue: la enciende
            // Wiring.HitWireSingle al nacer de la estatua y la apaga sólo
            // SetDefaults/Transform/ReleaseNPC — leído en el IL de este tML).
            bool deEstatua = false;
            try { deEstatua = presa.SpawnedFromStatue; }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }
            if (deEstatua)
            {
                int estrellas = SistemaDeNivelDeFragmentos.EstrellasDe(presa);
                if (estrellas < 1) estrellas = 1;
                if (estrellas > 5) estrellas = 5;
                return 0.01f * estrellas;              // +1% (1★) … +5% (5★)
            }
            // ================================================================
            //  v6.195 — EL DEVORADOR DE MUNDOS MANDA APARTE (leído en el IL
            //  de este tML, no de memoria): en 1.4.4 NINGUNA de sus piezas
            //  nace con boss = true (NPC.SetDefaults: tipos 13, 14 y 15 no
            //  encienden la bandera), el gusano se PARTE pieza a pieza
            //  (cada una con SU vida) y vanilla corona con boss = true a LA
            //  ÚLTIMA PIEZA QUE MUERE, sea cabeza, cuerpo o cola
            //  (NPC.DropEoWLoot, justo antes de NPCLoot → OnKill). Así que
            //  «la cabeza es el jefe» era falso: la cabeza moría sin corona
            //  y pagaba como criatura, y la pieza coronada era un segmento
            //  que la regla de partes ponía a cero — el jefe entero bajaba
            //  1 % (o 50 % antes del primer parche de esta versión).
            //  LA REGLA: manda LA CORONA DE VANILLA — la pieza coronada es
            //  el festín (−10 %); las demás, nada. Y cuando la sombra del
            //  libro se traga LA CADENA ENTERA (AbsorberPresa apaga las
            //  piezas sin pasar por checkDead: nadie corona a nadie), el
            //  principal de la cadena ES el festín (cadenaEntera = true).
            // ================================================================
            bool delDevorador = presa.type == Terraria.ID.NPCID.EaterofWorldsHead
                || presa.type == Terraria.ID.NPCID.EaterofWorldsBody
                || presa.type == Terraria.ID.NPCID.EaterofWorldsTail;
            if (delDevorador)
            {
                if (cadenaEntera) return -0.10f;       // LA CADENA ENTERA: un solo festín
                return presa.boss ? -0.10f : 0f;       // sueltas: sólo la pieza coronada
            }
            // LOS ESLABONES DE CUALQUIER GUSANO (los de otros mods enlazan
            // sus segmentos con realLife apuntando a OTRO npc): una pieza
            // enlazada no es una criatura — es un trozo del jefe.
            if (presa.realLife >= 0 && presa.realLife != presa.whoAmI)
                return 0f;                              // EL ESLABÓN: nada
            // Las piezas en cascada de vanilla (cuerpo y cola del
            // Destructor, ojo del Muro, cabeza y manos del Señor de la
            // Luna, cabezas del Golem): una derrota, un festín.
            if (SistemaDeNivelDeFragmentos.EsParteDeJefe(presa))
                return 0f;                              // LA PARTE: nada
            // EL SELLO VERDADERO (v6.50.116): los jefes de oleada mueren
            //  AISLADOS de vanilla (tipo/netID en 0, boss = false — OleadaNPC.
            //  AislarJefeDeOleada) pero para el LIBRO siguen siendo jefes.
            //  LOS GEMELOS: vanilla les QUITA la corona al primero que cae
            //  (DoDeathEvents_BeforeLoot: boss = false si el otro sigue
            //  vivo — es para el botín, no para lo que SON). Cada gemelo es
            //  un jefe con vida propia y cobra SU festín.
            bool gemelo = presa.type == Terraria.ID.NPCID.Retinazer
                || presa.type == Terraria.ID.NPCID.Spazmatism;
            bool jefe = gemelo || presa.boss || Globals.OleadaNPC.JefeVerdadero(presa);
            if (jefe)
                return -0.10f;                          // EL JEFE: −10% entero
            return -0.01f;                              // LA CRIATURA: −1%
        }

        /// <summary>Aplica un cambio CON SIGNO al medidor de un libro,
        /// sin salirse de 0…1 (v6.195).</summary>
        internal static void SumarHambre(EstadoGrimorio libro, float cambio)
        {
            if (libro == null || cambio == 0f || float.IsNaN(cambio) || float.IsInfinity(cambio))
                return;
            libro.Hambre = Math.Clamp(libro.Hambre + cambio, 0f, 1f);
        }

        /// <summary>v6.241 — EL HAMBRE QUE MANDA PARA ESTE PORTADOR en esta
        /// máquina: en el servidor, el campo guardado del jugador (la
        /// autoridad lo hace avanzar); en SP, en el anfitrión y en el
        /// cliente, el estático del libro (es la máquina que anima SU
        /// libro). Sin portador válido: el estático.</summary>
        public static float HambreDelPortador(Player portador)
        {
            try
            {
                if (portador != null && Main.netMode == NetmodeID.Server)
                {
                    var sp = portador.GetModPlayer<Players.JugadorDeFragmentos>();
                    if (sp != null) return sp.HambreLibro;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }
            return EstadoEterno.Hambre;
        }

        /// <summary>
        /// v6.241 — SUMA EL HAMBRE AL PORTADOR (la baja acreditada, la presa
        /// que devora la sombra y la Esencia del Hambre). En SP el reloj es
        /// el estático del libro y se le suma, como siempre. En el servidor
        /// el reloj es el campo guardado de ESE portador (JugadorDeFragmentos.
        /// HambreLibro): al estático sólo se le suma cuando el portador es
        /// el propio anfitrión (su libro corre en esta máquina); en dedicado
        /// el estático pasa a ser el reflejo del campo, porque el espíritu
        /// de la caza lo lee. Sin portador válido: al estático.
        /// </summary>
        public static void SumarHambreAlPortador(Player portador, float cambio)
        {
            try
            {
                if (cambio == 0f || float.IsNaN(cambio) || float.IsInfinity(cambio)) return;
                if (portador == null || Main.netMode != NetmodeID.Server)
                {
                    SumarHambre(EstadoEterno, cambio);   // SP y cliente: el estático, como siempre
                    return;
                }
                var sp = portador.GetModPlayer<Players.JugadorDeFragmentos>();
                if (sp == null)
                {
                    SumarHambre(EstadoEterno, cambio);
                    return;
                }
                sp.HambreLibro = Math.Clamp(sp.HambreLibro + cambio, 0f, 1f);
                if (Main.dedServ)
                    EstadoEterno.Hambre = sp.HambreLibro;   // el reflejo que lee el espíritu
                else if (portador.whoAmI == Main.myPlayer)
                    SumarHambre(EstadoEterno, cambio);      // el libro del propio anfitrión
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }
        }

        // === LA IDENTIDAD EN EL REGISTRO DE LA FAMILIA: el espíritu y su
        //     sombra sirven al libro que LOS llamó (ai[2] = este tipo) ===
        protected override int TipoLibro => ModContent.ItemType<GrimorioEterno>();

        // === LA ESPERA JUGABLE: 10 s de quietud sacan al libro a cazar
        //     (la letra marcó los 5 s como valor de PRUEBA del Nervioso) ===
        protected override int TicksQuietudSalida => 600;

        // v5.10/v5.18: el anti-doble de la casa (mismo frame) — heredado
        // del TestStaff que funciona. Previene que Shoot se procese dos
        // veces en el mismo frame.
        private static uint _lastFireFrame = 0;
        private static uint _lastMinionFrame = 0;

        /// <summary>
        /// Obtiene el FragmentoDeNivel del arma. Defensivo: try/catch.
        /// </summary>
        private FragmentoDeNivel GetShard(Item item)
        {
            try { return item.GetGlobalItem<FragmentoDeNivel>(); }
            catch { return null; }
        }

        // ================================================================
        //  v6.51.10 — LA REFORJA VIVA: LA ESCALERA DE LOS MODIFICADORES
        //  MÁGICOS DE TERRARIA (la letra del usuario: «esta parte debes
        //  cambiarla, estos son los modificadores de Terraria y deben
        //  estar con sus modificadores de estadisticas correspondientes,
        //  ademas no debe empezar en (comun), debe empezar en (Ignorante)
        //  ya que es un arma magica y debe cambiar cada 33 niveles el
        //  modificador y tambien sus estadisticas, de esta forma el
        //  grimorio del eterno se reforja por si solo, asi que empieza en
        //  nivel 1 con (Ignorante) a nivel 33 mejora a (Transtornado) y
        //  asi ir mejorando hasta llegar a legendario… el legendario
        //  tendra las mismas estadisticas de Mítico pero con un 3% extra
        //  y luego el legendario supremo tendra las mismas estadisticas
        //  que Mítico pero con un 10% extra»).
        //
        //  LA ESCALERA — los 12 MODIFICADORES MÁGICOS de la wiki, del
        //  PEOR al MEJOR (columnas exactas de la tabla: Daño · Velocidad
        //  · % crítico · Costo de maná · Retroceso · Nivel · Valor), un
        //  peldaño CADA 33 NIVELES y el Supremo a los 100 del Legendario:
        //     1  → (Ignorante)     -10% daño · +20% maná · t-2 · -48,16%
        //    33  → (Transtornado)  -10% daño · -10% retroceso · t-1 · -34,39%
        //    66  → (Inepto)        +10% maná · t-1 · -19,00%
        //    99  → (Intenso)       +10% daño · +15% maná · t-1 · -12,58%
        //   132  → (Furioso)       +15% daño · +20% maná · +15% retro · +11,94%
        //   165  → (Maníaco)       -10% daño · +10% vel · -10% maná · +18,59%
        //   198  → (Prohibido)     +10% vel · +10% maná · +10% retro · +18,59%
        //   231  → (Experto)       -15% maná · t+1 · +32,25%
        //   264  → (Celeste)       +10% daño · -10% vel · -10% maná · +10% retro · +43,50%
        //   297  → (Místico)       +10% daño · -15% maná · t+2 · +60,02%
        //   330  → (Maestro)       +15% daño · -20% maná · +5% retro · +92,83%
        //   363  → (Mítico)        +15% daño · +10% vel · +5% crít · -10% maná · +15% retro · +209,85%
        //   400  → (Legendario)    EL NUESTRO: Mítico +3% en cada stat
        //   500  → (Legendario Supremo) LA EXCLUSIVA DEL MOD: Mítico +10%
        //         en cada stat — 100 niveles tras el Legendario: cuando el
        //         nombre consigue EL BRILLO característico (morado y negro
        //         con bordes dorados, negros y morados —
        //         NombreEternoGlobalItem).
        //
        //  LAS ESTADÍSTICAS SON DE VERDAD (la letra: «asegurate de que
        //  estas estadisticas de los modificadores de la reforja se
        //  apliquen correctamente»): Daño en ModifyWeaponDamage ·
        //  Velocidad en UseTime/UseAnimationMultiplier (positiva = más
        //  rápido) · Crítico en ModifyWeaponCrit · Maná en el coste de
        //  LOS OJOS (la invocación — el único maná que cobra el arma;
        //  positivo = más caro) · Retroceso en ModifyWeaponKnockback ·
        //  Valor en el precio del item (UpdateInventory). TODO suma UNA
        //  vez con las estadísticas de siempre (nivel/despertar/festín).
        // ================================================================

        /// <summary>UN PELDAÑO DE LA REFORJA VIVA: el modificador mágico
        /// de la wiki con SUS estadísticas exactas (las fracciones: +0.15
        /// = +15%; Velocidad positiva = más rápido; Maná positivo = MÁS
        /// caro; Valor = multiplicador del precio base del libro).</summary>
        public sealed class PeldanoReforja
        {
            public readonly string Nombre;
            public readonly int Nivel;         // nivel del libro que lo viste
            public readonly float Dano;        // +0.15 = +15% daño
            public readonly float Velocidad;   // +0.10 = +10% velocidad (− = lento)
            public readonly float Critico;     // +0.05 = +5% crítico
            public readonly float Mana;        // +0.20 = +20% coste de maná (− = rebaja)
            public readonly float Retroceso;   // +0.15 = +15% retroceso
            public readonly int Tier;          // el «Nivel» de la wiki (−2..+2)
            public readonly float Valor;       // +2.0985 = +209,85% de valor
            public PeldanoReforja(string nombre, int nivel, float dano,
                float velocidad, float critico, float mana, float retroceso,
                int tier, float valor)
            {
                Nombre = nombre; Nivel = nivel; Dano = dano;
                Velocidad = velocidad; Critico = critico; Mana = mana;
                Retroceso = retroceso; Tier = tier; Valor = valor;
            }
        }

        /// <summary>LA ESCALERA COMPLETA — los 12 modificadores mágicos de
        /// Terraria (de la tabla de la wiki, del peor al mejor por Valor)
        /// y las DOS cimas del mod: (Legendario) = Mítico con +3% extra
        /// en cada estadística (nivel 400) · (Legendario Supremo) = Mítico
        /// con +10% extra (nivel 500) — la exclusiva del libro.</summary>
        public static readonly PeldanoReforja[] LaReforja =
        {
            new PeldanoReforja("Ignorante",          1,   -0.10f, 0f,     0f,    +0.20f, 0f,     -2, -0.4816f),
            new PeldanoReforja("Transtornado",      33,   -0.10f, 0f,     0f,     0f,    -0.10f, -1, -0.3439f),
            new PeldanoReforja("Inepto",            66,    0f,    0f,     0f,    +0.10f, 0f,     -1, -0.1900f),
            new PeldanoReforja("Intenso",           99,   +0.10f, 0f,     0f,    +0.15f, 0f,     -1, -0.1258f),
            new PeldanoReforja("Furioso",          132,   +0.15f, 0f,     0f,    +0.20f, +0.15f, +1, +0.1194f),
            new PeldanoReforja("Maníaco",           165,  -0.10f, +0.10f, 0f,    -0.10f, 0f,     +1, +0.1859f),
            new PeldanoReforja("Prohibido",         198,   0f,    +0.10f, 0f,    +0.10f, +0.10f, +1, +0.1859f),
            new PeldanoReforja("Experto",           231,   0f,    0f,     0f,    -0.15f, 0f,     +1, +0.3225f),
            new PeldanoReforja("Celeste",           264,  +0.10f, -0.10f, 0f,    -0.10f, +0.10f, +1, +0.4350f),
            new PeldanoReforja("Místico",           297,  +0.10f, 0f,     0f,    -0.15f, 0f,     +2, +0.6002f),
            new PeldanoReforja("Maestro",           330,  +0.15f, 0f,     0f,    -0.20f, +0.05f, +2, +0.9283f),
            new PeldanoReforja("Mítico",            363,  +0.15f, +0.10f, +0.05f, -0.10f, +0.15f, +2, +2.0985f),
            // LAS CIMAS DEL MOD (la letra de la .51.11): Legendario no
            // existe para las armas mágicas de vanilla (el techo es
            // Mítico) — el NUESTRO son las MISMAS estadísticas de Mítico
            // con el extra prometido: nivel 400 y nivel 500.
            new PeldanoReforja("Legendario",        400,  +0.18f, +0.13f, +0.08f, -0.13f, +0.18f, +2, +2.4000f),
            new PeldanoReforja("Legendario Supremo", 500,  +0.25f, +0.20f, +0.15f, -0.20f, +0.25f, +2, +3.1000f),
        };

        /// <summary>El ÍNDICE del peldaño de la reforja por el nivel del
        /// libro: cada 33 niveles sube UN modificador (33 · 66 · 99 · …
        /// · 363)… (Legendario) en el nivel 400 y (Legendario Supremo)
        /// en el 500. Empieza en (Ignorante) — el peor modificador
        /// mágico: así nace el arma mágica.</summary>
        public static int IndiceEtiqueta(int nivel)
        {
            int idx = 0;
            for (int i = 0; i < LaReforja.Length; i++)
                if (nivel >= LaReforja[i].Nivel) idx = i;
            return idx;
        }

        /// <summary>EL PELDAÑO ACTUAL del libro (modificador + estadísticas).
        /// Null-safe: sin nivel, el (Ignorante) del nacimiento.</summary>
        public static PeldanoReforja PeldanoDe(int nivel)
            => LaReforja[IndiceEtiqueta(nivel)];

        /// <summary>EL TEXTO de la etiqueta (el paréntesis que SIEMPRE
        /// va AL FINAL del nombre).</summary>
        public static string NombreEtiqueta(int indice)
            => (indice >= 0 && indice < LaReforja.Length)
                ? LaReforja[indice].Nombre : LaReforja[0].Nombre;

        /// <summary>LA LÍNEA DE ESTADÍSTICAS del peldaño para el tooltip
        /// (los modificadores de la wiki, con sus colores: lo bueno
        /// verde, lo malo rojo — el maná al revés: caro = rojo).</summary>
        public static string StatsEtiqueta(PeldanoReforja p)
        {
            var partes = new System.Collections.Generic.List<string>();
            void Trozo(float valor, string clave, bool invertir)
            {
                if (MathF.Abs(valor) < 0.0005f) return;
                float v = invertir ? -valor : valor;   // el maná: -15% es BUENO
                string color = v > 0f ? "7FE89B" : "FF8C8C";
                string signo = valor > 0f ? "+" : "-";
                partes.Add("[c/" + color + ":" + signo +
                    MathF.Round(MathF.Abs(valor) * 100f) + "% " + clave + "]");
            }
            Trozo(p.Dano, "daño", false);
            Trozo(p.Velocidad, "velocidad", false);
            Trozo(p.Critico, "crítico", false);
            Trozo(p.Mana, "coste de maná", true);
            Trozo(p.Retroceso, "retroceso", false);
            return partes.Count > 0 ? string.Join("[c/78788C: · ]", partes) : "—";
        }

        /// <summary>EL COLOR del nombre por peldaño — la escalera
        /// cromática de la REFORJA (del gris roto del Ignorante al oro
        /// del Legendario, pasando por el violeta cósmico que respira
        /// del Mítico)… y el SUPREMO lo dibuja NombreEternoGlobalItem
        /// (morado y negro con bordes dorados, negros y morados + sus
        /// destellos — este color es solo el respaldo).</summary>
        public static Color ColorEtiqueta(int indice)
        {
            switch (indice)
            {
                case 0: return new Color(198, 198, 198);  // Ignorante — el gris pálido
                case 1: return new Color(176, 148, 158);  // Transtornado — gris roto
                case 2: return new Color(168, 178, 148);  // Inepto — verdoso apagado
                case 3: return new Color(216, 196, 150);  // Intenso — ámbar sucio
                case 4: return new Color(108, 212, 128);  // Furioso — el verde
                case 5: return new Color(140, 220, 120);  // Maníaco — verde vivo
                case 6: return new Color(120, 210, 190);  // Prohibido — turquesa
                case 7: return new Color(110, 190, 235);  // Experto — celeste
                case 8: return new Color(130, 175, 255);  // Celeste — azul cielo
                case 9: return new Color(255, 158, 66);   // Místico — el naranja épico
                case 10:
                    {
                        // el violeta cósmico que respira (LegendarioSupremo.cs)
                        float t = Main.GlobalTimeWrappedHourly;
                        float r = 0.62f + 0.20f * MathF.Sin(t * 0.9f);
                        float g = 0.22f + 0.14f * MathF.Sin(t * 0.53f + 2.1f);
                        float b = 0.95f + 0.05f * MathF.Sin(t * 1.7f + 0.6f);
                        return new Color(r, g, b);
                    }
                case 11: return new Color(255, 205, 92);  // Mítico — el oro clásico
                case 12: return new Color(255, 220, 110); // Legendario — oro brillante
                case 13:
                    {
                        // v6.104 — EL SUPREMO RESPIRA CON SU TRAJE: el color
                        // del peldaño ES EL RELLENO del traje supremo de
                        // NombreEternoGlobalItem (el morado-negro que late
                        // — la MISMA fórmula) — la barra rápida y el tooltip
                        // respiran JUNTOS, un solo corazón.
                        float tS = Main.GlobalTimeWrappedHourly;
                        float latido = 0.5f + 0.5f * MathF.Sin(tS * 1.35f);
                        Color morado = new Color(122, 44, 198);
                        Color negrura = new Color(16, 6, 34);
                        return Color.Lerp(negrura, morado, 0.35f + 0.65f * latido);
                    }
                default: return new Color(198, 198, 198);
            }
        }

        /// <summary>
        /// v6.45: ¿el minion NO cuesta maná? Bandera de pruebas en config
        /// (ManaGratisEnPruebas, ON por defecto). Null-safe: sin config
        /// cargada se asume modo pruebas (el mod entero lo es).
        /// </summary>
        private static bool ManaMinionGratis()
        {
            var config = ModContent.GetInstance<Content.ConfiguracionDeAethon>();
            return config == null || config.ManaGratisEnPruebas;
        }

        // ================================================================
        //  LOS PARÁMETROS DEL ETERNO (los de siempre — el Equinoccio
        //  hereda EL DAÑO y EL RITMO de aquí, no al revés)
        // ================================================================

        public override void SetDefaults()
        {
            // v6.76 — LA MEDIA DE LAS PRIMERAS ARMAS (la letra: «otra
            //     cosa, empezar con 1 de daño es muy poco, mejor
            //     empezar con 10 de daño, o mejor, investiga el daño
            //     de las primeras armas inciales y ponle la media de
            //     daño de las primeras armas de cada clase, ya sabes
            //     las primeras armas son aquellas con el daño mas bajo
            //     de cada clase»): LA INVESTIGACIÓN (el manual del juego, PC 1.4.4
            //     — las de daño MÁS BAJO de cada clase): espada corta
            //     de cobre 5 (melee) · arco de madera 4 (ranged) ·
            //     vara de chispas 14 (magic) · flor de Abigail 6
            //     (summon) — media (5+4+14+6)/4 = 7,25 ≈ 7. La base de
            //     AMBOS caminos (el mágico por ModifyWeaponDamage y el
            //     de invocación por DanoOjosDelEterno, que lee ESTE
            //     número) nace en 7: TODO el crecimiento sigue siendo
            //     del NIVEL del libro, el despertar, la reforja viva y
            //     los festines (los cálculos de siempre, SIN tocar) —
            //     el Eterno nace como UN ARMA INICIAL de Terraria y se
            //     vuelve Dios.
            Item.damage = 7;
            Item.DamageType = DamageClass.Magic;
            Item.width = 30;               // el cuerpo del Nervioso (textura 36×49)
            Item.height = 42;
            Item.useTime = 22;
            Item.useAnimation = 22;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.knockBack = 3f;
            Item.value = Item.buyPrice(0, 10, 0, 0);
            // v6.51.1 — LA RAREZA CÓSMICA (la letra: «una rareza más que
            // legendaria, más que mítica, más que única, una rareza cósmica
            // además con la etiqueta de legendario supremo»).
            Item.rare = ModContent.RarityType
                <global::AethonModPrueba.Content.Rarities.LegendarioSupremo>();
            // v6.152 — LA SATURACIÓN DEL AUDIO MUERE (la letra: «al
            //     lanzar el ataque basico y lo dejo sostenido, el audio
            //     comienza a subir su volumen esta subida de volumen
            //     afecta a todo el audio y sube hasta saturarse por
            //     completo»): el mezclador de FNA SATURA cuando viven
            //     demasiadas instancias a la vez — el UseSound por uso
            //     (autoReuse cada 22 t) + los zaps de los ojos del
            //     escuadrón sumaban decenas vivas. EL TOPE: máximo 2
            //     instancias del mismo estilo vivas (SoundMaxInstances
            //     — la propia SoundStyle de tML lo corta en la raíz).
            var usoBasico = SoundID.Item8.WithVolumeScale(0.85f);
            usoBasico.MaxInstances = 2;
            Item.UseSound = usoBasico;
            Item.autoReuse = true;         // v5.1: mantener click = disparo continuo
            // v6.167 — EL EQUINOCCIO VUELVE A CASA (la letra: «regresa al
            // ataque basico original del grimorio, el ataque ese que era
            // 931»): LA PALABRA CORTADA muere como básico — el disparo
            // es EL DE SIEMPRE, los discos día/noche del 931 con sus
            // marcas de FX, naciendo DEL LIBRO cuando está fuera (la
            // cura de «sigue saliendo del jugador»).
            // v6.185 — LA ESTRELLA DE LA SINFONÍA PRIMORDIAL es el básico
            //     (los discos 931 del Equinoccio se retiraron del clic izquierdo).
            Item.shoot = ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.EstrellaGrimorioProyectil>();
            Item.shootSpeed = 12f;
            Item.mana = 0;                 // la regla de la casa — el hambre ES el coste
            Item.noMelee = true;           // el tajo es el proyectil, no el sprite del libro
            // v6.51.12 — LA CORREA DE reuseDelay MURIÓ (el fix del
            // hotbar): vanilla CONVIERTE el reuseDelay en una SEGUNDA
            // animación (ApplyReuseDelay: itemAnimation = itemTime =
            // reuseDelay — verificado al IL de Player.cs)… y
            // ItemSlot.LeftClick REBOTA todo click mientras
            // itemAnimation != 0: cada disparo del Eterno dejaba la
            // barra de acceso rápido MEDIA MUERTA el doble de tiempo (y
            // con autoReuse, SIEMPRE). EL TOPE SIGUE INQUEBRANTABLE sin
            // la correa: FactorVelocidadTotal cuantiza a ticks ENTEROS
            // con tope duro MinTicksUso = 7 — NADA dispara doble (la
            // matemática de la .51.11, intacta y suficiente).
        }

        public override void AddRecipes()
        {
            // LA ADQUISICIÓN CANÓNICA DEL ETERNO (v6.50.117, LA CAÍDA):
            // una noche avanzada, un cometa de tinta negro-morado cae a
            // ~30 pantallas del spawn por cada jugador sin libro, excava
            // su cráter y deja al GRIMORIO DORMIDO flotando — el
            // destinatario extiende la mano y el libro habla por primera
            // vez (LaCaidaSistema + GrimorioDormido). El Eterno ya NO se
            // forja: nace. (La Bolsa de los Fundacionales sigue siendo la
            // vía de pruebas del kit; esta receta sigue vacía a propósito
            // — el arma raíz del mod no se clava con madera.)
        }

        // ================================================================
        //  v6.51.9 — EL NOMBRE DEL LIBRO ES SUYO (la letra: «cuando
        //  agarre al grimorio dormido al llegar al inventario decia
        //  Grimorio del Eterno (Agil)»): los PREFIJOS DE VANILLA MURIERON
        //  — QuickSpawnItem pasa Prefix(-1) y el 75 % de las veces el
        //  libro nacía con un prefijo universal (en la localización
        //  española se leen ENTRE PARÉNTESIS tras el nombre: «(Ágil)»).
        //  El paréntesis del Eterno es SU ETIQUETA DE ESCALERA y NADA
        //  MÁS — y el libro no se reforja: su poder es su nivel, su
        //  despertar y su festín (el yunque se le niega en
        //  AlmaEternoGlobalItem.CanReforge).
        // ================================================================

        public override bool? PrefixChance(int pre, Terraria.Utilities.UnifiedRandom rand)
            => false;   // NUNCA un prefijo: ni al nacer (-1) ni reforge (-3)

        /// <summary>EL PARÉNTESIS VIVE EN EL NOMBRE (y LA MIGRACIÓN):
        /// el libro en la bolsa lleva SIEMPRE su etiqueta puesta (el
        /// texto del nombre — se ve en el tooltip, en el chat de
        /// recogida, en todas partes), y los Eternos viejos que ya
        /// cargaban un prefijo de vanilla lo SUELTAN aquí al primer
        /// tick.</summary>
        public override void UpdateInventory(Player player)
        {
            // v6.232 — EL ARSENAL DEL GRIMORIO: al abrirse una ranura (despertar 40/80/120) el libro
            //     habla UNA vez y manda al altar a asentar un arma mágica.
            try { global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio.Del(player)?.AvisarDesbloqueos(player, Item); }
            catch (System.Exception exArsenal)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ArsenalDelGrimorio", exArsenal); }
            base.UpdateInventory(player);   // EL RELOJ DEL HAMBRE de la familia — INTACTO
            // v6.241 — EL HAMBRE GUARDADA ENCUENTRA SU RELOJ: una vez por
            //     carga del jugador el estático del arma adopta el valor que
            //     traía el .plr (el ojo rojo y la barra retoman donde se
            //     quedaron); en cada tick siguiente el estático devuelve el
            //     favor al campo, que es lo que se guardará. Sólo en la
            //     máquina que anima SU libro (SP, anfitrión y cliente): el
            //     servidor dedica el campo a la autoridad (JugadorDeFragmentos.
            //     PostUpdate) y se lo manda al portador por EcoRed.
            try
            {
                var spHambre = player.GetModPlayer<Players.JugadorDeFragmentos>();
                if (spHambre != null && player.whoAmI == Main.myPlayer &&
                    (Main.netMode != NetmodeID.Server || !Main.dedServ))
                {
                    if (!spHambre.HambreLibroAdoptada)
                    {
                        spHambre.HambreLibroAdoptada = true;
                        EstadoEterno.Hambre = Math.Clamp(spHambre.HambreLibro, 0f, 1f);
                    }
                    spHambre.HambreLibro = EstadoEterno.Hambre;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }
            try
            {
                if (Item == null || Item.IsAir) return;
                // v6.189 — EL RELOJ DE LA CUARENTENA DE LAS SOMBRAS: el remanente
                //     baja UNO por tick; a 0 el disparador del 119/120 vuelve a
                //     estar armado. Un remanente, no un reloj absoluto: sobrevive
                //     al guardar/cargar y a cualquier GameUpdateCount.
                // v6.191 (N7) — LOS SAVES DE LA v6.190 TRAÍAN 36.300: el libro
                //     cargaba con 10 minutos de cerradura vieja y el dueño veía
                //     «no aparecen» nada más entrar. El remanente se recorta aquí
                //     a la cuarentena de la casa (una sola vez, al primer tick).
                var almaCuarentena = global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem.De(Item);
                if (almaCuarentena != null && almaCuarentena.SombraCuarentenaRestante > CuarentenaSombraTicks)
                    almaCuarentena.SombraCuarentenaRestante = CuarentenaSombraTicks;
                if (almaCuarentena != null && almaCuarentena.SombraCuarentenaRestante > 0)
                    almaCuarentena.SombraCuarentenaRestante--;
                if (Item.prefix != 0)
                    Item.ResetPrefix();     // la migración: fuera «(Ágil)»
                var sl = GetShard(Item);
                int idxEtiqueta = IndiceEtiqueta(sl?.Level ?? 1);
                string nombreBase = Lang.GetItemNameValue(Item.type);
                Item.SetNameOverride(nombreBase + " (" + NombreEtiqueta(idxEtiqueta) + ")");
                // v6.51.10 — LA REFORJA VIVA TAMBIÉN PAGA EN TIENDA (la
                //     columna «Valor» de la wiki): el precio del libro
                //     escala con SU modificador (Mítico = +209,85% — el
                //     múltiplo exacto de la tabla). Siempre recalculado
                //     del precio base: idempotente, sin acumulación.
                Item.value = (int)(100000L * (1f + LaReforja[idxEtiqueta].Valor));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }
        }

        // ================================================================
        //  ESCALADO DE DAÑO (el sistema de niveles del Eterno, intacto)
        // ================================================================

        public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
        {
            var sl = GetShard(Item);

            // +2.2% daño mágico por nivel (Infinito) — local a ESTE arma.
            if (sl != null)
                damage *= EscalaDeArmas.MagicDamageMult(sl.Level);

            // BONUS POR MANA FALTANTE — la mitad mágica es por-golpe (aquí);
            // la mitad de invocación vive en JugadorDeFragmentos (v6.45).
            damage *= EscalaDeArmas.LowManaDamageMult(player.statMana, player.statManaMax2);

            // v6.50.129 — EL FESTÍN DE LAS ARMAS (la letra: «cualquier arma
            // corrompida se vuelve exp para el grimorio… cada arma debe
            // subir algun stats del grimorio»): la Fuerza (armas melee
            // comidas) + el EXP acumulado (la rareza de todo lo devorado).
            damage *= 1f + Players.JugadorDeFragmentos.BonusDanoArmasDevoradas(player);

            // v6.51.0 — EL DESPERTAR (la letra: «consumir la esencia
            // corrupta sigue aumentando un poquito el daño en %… ese
            // daño aumentado es de TODOS los tipos de daño que tiene el
            // grimorio, o sea mágico y de invocación»): +1 % por nivel
            // de despertar.
            damage *= 1f + Systems.DespertarGrimorio.BonusDano(
                Systems.DespertarGrimorio.NivelDe(player));

            // v6.51.10 — LA REFORJA VIVA (la letra: «estos son los
            //     modificadores de Terraria y deben estar con sus
            //     modificadores de estadisticas correspondientes»): la
            //     columna DAÑO del peldaño actual (Ignorante -10% …
            //     Mítico +15% … Supremo +25%) — multiplica UNA vez con
            //     todo lo de arriba (nivel/despertar/festín).
            damage *= 1f + PeldanoDe(sl?.Level ?? 1).Dano;

            // v6.185 — EL ATAQUE BASE DE LA ESTRELLA (la letra: «el ataque
            //     base final del proyectil se debe sumar al daño magico
            //     final total del grimorio del eterno»): Flat se suma DESPUÉS
            //     de todos los multiplicadores (StatModifier.ApplyTo =
            //     (base + Base) · Additive · Multiplicative + Flat — el
            //     FINAL de verdad). 0 en nivel 0, +1 por nivel, +20 % en los
            //     hitos 55/75/95/100/120 (DespertarGrimorio.AtaqueBaseEstrella).
            damage.Flat += Systems.DespertarGrimorio.AtaqueBaseEstrella(
                Systems.DespertarGrimorio.NivelDe(player));

            // v6.51.11 — EL PODER DEVORADO MURIÓ como bonus del libro (la
            //     letra: «las esencias consumidas por el grimorio no
            //     cuentan para el aumento general de daño, solo cuentan
            //     para su despertar»): el daño por esencias vive AHORA en
            //     el PORTADOR que las come (JugadorDeFragmentos.ModifyWeaponDamage:
            //     +0,1 % por esencia en TODO su daño, tope +100 % con
            //     1000 — al tope, cada esencia es 1 moneda de oro).
        }

        public override void ModifyWeaponKnockback(Player player, ref StatModifier knockback)
        {
            var sl = GetShard(Item);
            if (sl != null)
            {
                // +10% knockback cada 10 niveles (tope +100%)
                knockback *= EscalaDeArmas.KnockbackMult(sl.Level);
            }
            // v6.50.129 — LA MORDIDA Y EL PUÑO TITÁN del festín de armas
            // (las lanzables y los pesos comidos: +empuje permanente).
            knockback *= 1f + Players.JugadorDeFragmentos.BonusEmpujeArmasDevoradas(player);
            // v6.51.10 — LA REFORJA VIVA: la columna RETROCESO del
            //     peldaño (Transtornado -10% … Mítico +15% … Supremo
            //     +25%).
            knockback *= 1f + PeldanoDe(GetShard(Item)?.Level ?? 1).Retroceso;
        }

        /// <summary>v6.50.129 — LA MIRADA DEL FESTÍN: el crítico de las
        /// armas mágicas comidas (+ el Corazón Estelar de las armas de
        /// estrellas) — la tercera mejora del festín de la bruma.</summary>
        public override void ModifyWeaponCrit(Player player, ref float crit)
        {
            crit += Players.JugadorDeFragmentos.BonusCritArmasDevoradas(player) * 100f;
            // v6.51.10 — LA REFORJA VIVA: la columna % ATAQUE CRÍTICO del
            //     peldaño (solo Mítico/Legendario/Supremo la traen: +5 /
            //     +8 / +15).
            crit += PeldanoDe(GetShard(Item)?.Level ?? 1).Critico * 100f;
        }

        /// <summary>v6.224 — LA LETRA: «el aumento de daño que da el buff de
        /// Andar Estelar no se ve reflejado en el daño del grimorio del
        /// eterno». La línea de daño del grimorio se escribe aquí: el daño
        /// que dice la ventana es el de verdad (el del portador, con su
        /// equipo) por el factor de Andar Estelar (+10 % cuando anda, está
        /// presentado o va montado).</summary>
        private string LineaDeDano(float factor)
        {
            int daño = (int)(Main.LocalPlayer.GetWeaponDamage(Item, true) * factor);
            bool mod = Item.DamageType != null && !(Item.DamageType is VanillaDamageClass);
            string clase = Item.DamageType != null ? Item.DamageType.DisplayName.Value : Lang.tip[55].Value;
            return daño + (mod ? " " : "") + clase;
        }

        public override void ModifyManaCost(Player player, ref float reduce, ref float mult)
        {
            // la regla de la casa: SIN MANÁ — el nivel escala daño y
            // velocidad; el RECURSO de esta arma es el hambre.
            Item.mana = 0;
            reduce = 1f;
            mult = 0f;
        }

        // ================================================================
        //  v6.51.11 — EL TOPE MÁXIMO DE VELOCIDAD (la letra del usuario:
        //  «a la esta estadisticas de aqui, velocidad: Velocidad → el
        //  tiempo de uso (animación y disparo juntos: nunca dispara
        //  doble), ponle un tope para que nunca dispare el doble, un
        //  tope maximo de velocidad y que de ahi no suba, tambien cambia
        //  todas las estadisticas y sistema que afecten a la velocidad
        //  para que incluso todos juntos siempre se queden en el tope
        //  maximo y nada lo pueda romper»): TODAS las fuentes de
        //  velocidad del Eterno — el NIVEL (EscalaDeArmas.UseSpeedMult),
        //  el FESTÍN DE ARMAS (LA PRISA + EL ALMA VELOZ) y LA REFORJA
        //  VIVA (la columna Velocidad de la wiki) — se multiplican
        //  JUNTAS en UNA sola función… y el resultado NUNCA baja del
        //  TOPE: con los 22 ticks de base, 7 TICKS POR USO, JAMÁS 6 (ni
        //  el nivel infinito, ni el festín completo, ni la reforja
        //  suprema — TODOS JUNTOS se quedan en el tope). El useTime y
        //  la useAnimation comparten EL MISMO factor (la regla
        //  anti-doble-Shoot de la v5.26): la animación NUNCA queda por
        //  debajo del disparo. v6.51.12 — sin la correa del reuseDelay
        //  (murió con el fix del hotbar — ver SetDefaults): la
        //  cuantización entera + el tope duro SON el muro.
        // ================================================================

        /// <summary>EL TOPE DURO en ticks: el uso del Eterno JAMÁS baja
        /// de aquí (22 → 7 = ×3,14 de velocidad — nada lo rompe).</summary>
        public const int MinTicksUso = 7;

        /// <summary>EL FACTOR TOTAL de velocidad (useTime y useAnimation
        /// JUNTOS — una sola fuente de verdad): nivel × festín × reforja,
        /// topeado en ticks ENTEROS. NADA puede romper el tope.</summary>
        private float FactorVelocidadTotal(Player player, int baseTicks)
        {
            var sl = GetShard(Item);
            if (sl == null || baseTicks <= 0) return 1f;

            // 1) EL NIVEL (−0,3 %/nivel con tope interno del −25 % — y su
            //    redondeo a entero de la v5.25, la cura del doble-Shoot).
            float factor = EscalaDeArmas.UseSpeedMult(sl.Level, baseTicks);

            // 2) EL FESTÍN DE ARMAS (LA PRISA de las armas a distancia +
            //    EL ALMA VELOZ de las hojas rápidas — tope conjunto +35 %).
            factor *= 1f - Players.JugadorDeFragmentos.BonusVelocidadArmasDevoradas(player);

            // 3) LA REFORJA VIVA (la columna Velocidad de la wiki:
            //    Maníaco/Prohibido +10 % … Celeste −10 % … Supremo +20 %).
            //    v6.154 — EL CLAMP FALSO MUERE (la letra: «ese cambio
            //    que hiciste en los peldaños esta mal… la reduccion
            //    ocurrio cuando limitaste los proyectiles basicos a
            //    solo 10»): mi diagnóstico v6.153 (el Celeste restaba
            //    y por eso la cadencia caía) ERA FALSO — el culpable
            //    real era el TOPE DE BÁSICOS bloqueando disparos
            //    enteros (curado arriba, en Shoot). La columna de la
            //    reforja VUELVE A SER LA DE LA WIKI, con sus −10 % del
            //    Celeste: es el peso del peldaño, no un bug.
            factor *= 1f - PeldanoDe(sl.Level).Velocidad;

            // 4) LA CUANTIZACIÓN + EL TOPE: el uso efectivo SIEMPRE en
            //    ticks ENTEROS (animación y disparo JUNTOS — jamás
            //    fracciones que disparen doble)… y NUNCA por debajo del
            //    TOPE DURO: ni todo junto lo rompe (la letra).
            int ticks = (int)System.Math.Floor(baseTicks * factor);
            if (ticks < MinTicksUso) ticks = MinTicksUso;
            if (ticks > baseTicks * 2) ticks = baseTicks * 2;   // la lentitud del Celeste tampoco se desboca
            return (float)ticks / baseTicks;
        }

        public override float UseTimeMultiplier(Player player)
            => FactorVelocidadTotal(player, Item.useTime);

        /// <summary>
        /// v5.26: reduce useAnimation proporcionalmente al useTime para que
        /// NUNCA sea menor (si lo fuera, tModLoader dispararía Shoot 2 veces
        /// por ciclo de animación). v6.51.11 — EL MISMO FACTOR TOTAL del
        /// useTime (FactorVelocidadTotal: la única fuente de verdad):
        /// animación y disparo caminan JUNTOS, topeados JUNTOS.
        /// </summary>
        public override float UseAnimationMultiplier(Player player)
            => FactorVelocidadTotal(player, Item.useAnimation);

        // ================================================================
        //  USO DEL ARMA
        // ================================================================

        public override bool CanUseItem(Player player)
        {
            // v6.151 — EL GESTO DE LA IRA MANDA (la letra: «todos los
            // minions desaparecen» al activarla): mientras el portador
            // dispara la Ira (izq+der), el libro NO se usa — ni invoca
            // ni dispara. El escuadrón ES el círculo de la ceremonia.
            var shardIra = player.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
            if (shardIra != null && shardIra.IraSilenciaElLibro) return false;

            var sl = GetShard(Item);
            int level = sl?.Level ?? 1;

            // Click derecho (minion): permite Mana Flower (fix 48688dd);
            // v6.45: en modo pruebas NO se exige maná (bandera).
            if (player.altFunctionUse == 2)
            {
                // v6.142 — EL PAGO SHIFT MURIÓ: LA FORMA ETERNA se paga
                // en LA MESA DEL ALTAR (el camino de siempre — esencias
                // devoradas + monedas del banco), como todo el despertar.
                if (ManaMinionGratis()) return true;
                int minionCost = EscalaDeArmas.MinionManaCost(level);
                // v6.51.10 — LA REFORJA VIVA: la columna COSTO DE MANÁ del
                //     peldaño se cobra en EL OJO — el único maná que cobra
                //     esta arma (la regla de la casa: el clic izquierdo
                //     vive del hambre, no del maná). Ignorante +20% …
                //     Experto/Místico -15% … Supremo -20%.
                minionCost = (int)System.Math.Ceiling(
                    minionCost * (1f + PeldanoDe(level).Mana));
                return player.statMana >= minionCost || player.manaFlower;
            }
            // Click izquierdo (el Equinoccio): siempre.
            //
            // v6.71 — EL LIBRO REZA MURIÓ (la letra: «asi que este
            //     cambio que hiciste debes revertilo a como estaba
            //     anteriormente»): el bloqueo del clic izquierdo
            //     durante el ritual NO quitó los rayitos de la parte
            //     inferior derecha — no eran los discos del grimorio
            //     (la letra: «los pequeños rayos no son proyectiles
            //     del grimorio: son los discos día/noche del
            //     Equinoccio (el Nightglow de vanilla») — y el arma
            //     vuelve a disparar como SIEMPRE, ritual o no: la
            //     simetría de los ojos (v6.59) es de ELLOS, no del
            //     arma en la mano.
            return true;
        }

        public override bool AltFunctionUse(Player player) => true;

        /// <summary>v6.50.102 — LA DIFERENCIA CON EL NERVIOSO DE PRUEBA: el
        /// clic derecho NO reinicia el apetito — invoca a LOS OJOS DEL
        /// ETERNO (ver Shoot). El Eterno se alimenta CAZANDO (sus presas),
        /// no de gratis: el botellón de la demo murió con el minuto.</summary>
        public override bool? UseItem(Player player) => null;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // === v5.18: LÓGICA ANTI-DOBLE IDÉNTICA AL TESTSTAFF (que funciona) ===
            uint currentFrame = Main.GameUpdateCount;

            var sl = GetShard(Item);
            int level = sl?.Level ?? 1;

            // === CLICK DERECHO: invocar minion (la firma del Eterno) ===
            if (player.altFunctionUse == 2)
            {
                // Anti-doble específico para minions
                if (currentFrame == _lastMinionFrame)
                {
                    return false;
                }
                _lastMinionFrame = currentFrame;

                // v6.50.116 — EL ESCUADRÓN DE 11 Y EL FORTALECIMIENTO (la
                // letra: «en vez de 10 minion que sean 11, así se ve
                // mejor en la animación de cuando está el libro fuera»):
                // el tope son 11 OJOS DEL ETERNO (TechoOjosDe — PLANO,
                // ya sin equipo ni nivel; con 11 las órbitas del libro
                // cierran EXACTO: anillo interior de 5 + exterior de 6)
                // y SOLO se cuentan LOS OJOS (los minions vanilla no
                // ocupan el escuadrón del libro); con el escuadrón
                // LLENO, la invocación que sería la 12.ª NO invoca:
                // FORTALECE a un ojo vivo (+50% daño y un anillo por
                // mejora, 4 mejoras máximas — SirvienteDeOjoEterno).
                int maxMinions = Players.JugadorDeFragmentos.TechoOjosDe(player, level);
                int tipoOjo = ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>();

                // v6.51.0 — LA ESCALERA DE LA LETRA: «en nivel 5 puede
                // invocar su PRIMER minion» — antes del nivel 5 el
                // escuadrón está cerrado (cada ojo nuevo se ANUNCIA al
                // subir de nivel — FragmentoDeNivel.OnLevelUp).
                int despertar = Systems.DespertarGrimorio.NivelDe(player);
                int mejorasDesbloqueadas = Systems.DespertarGrimorio.MejorasDesbloqueadas(despertar);
                if (maxMinions <= 0)
                {
                    if (Main.myPlayer == player.whoAmI)
                        Main.NewText(Terraria.Localization.Language.GetTextValue(
                            "Mods.AethonModPrueba.Despertar.OjosCerrados", 5),
                            new Color(255, 130, 130));
                    return false;
                }
                int currentMinions = 0;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p != null && p.active && p.owner == player.whoAmI &&
                        p.type == tipoOjo)
                        currentMinions++;
                }

                if (currentMinions >= maxMinions)
                {
                    // ============================================================
                    //  v6.127 — LA ESCALERA DE LAS DAGAS MUERE (la letra: «las
                    //  dagas no van en el grimorio por ahora, es contenido
                    //  de prueba… crea un arma nueva»): las CINCO DAGAS
                    //  DEL ETERNO se fueron a SU PROPIA ARMA — el CETRO DE
                    //  LAS DAGAS DEL ETERNO (Weapons/Investigaciones — su
                    //  propio contador: 11 ojos + 5 dagas a la vez). Aquí,
                    // con el escuadrón de ojos LLENO, el clic derecho
                    // vuelve a LO DE SIEMPRE: FORTALECER al escuadrón
                    // (la mejora masiva de la v6.86 — intacta).
                    // ============================================================
                    // (las CINCO DAGAS ya no se invocan aquí — viven en
                    //  el CETRO DE LAS DAGAS DEL ETERNO, su propia arma)

                    // === v6.86 — LA MEJORA MASIVA (la letra: «al aplicar
                    //     la mejora a un minion esta se aplica a todos
                    //     los minions invocados a la vez, de esa forma no
                    //     tengo que estar dando 44 click para aplicar
                    //     todas las mejoras e invocar a todos los
                    //     minions»): la 12.ª invocación NO fortalece a UN
                    //     ojo — FORTALECE AL ESCUADRÓN ENTERO de una vez
                    //     (todos los que puedan llevar un anillo más:
                    //     por debajo de sus 4 y de lo que el despertar
                    //     presta). Un clic por PELDAÑO de mejora: 4
                    //     clics en toda la vida del escuadrón. ===
                    int fortalecidos = 0;
                    // v6.123 — EL PELDAÑO que el escuadrón acaba de ganar
                    // (1-4) — el mensaje de la mejora lo revela.
                    int mejoraAlcanzada = 0;
                    for (int i = 0; i < Main.maxProjectiles; i++)
                    {
                        Projectile p = Main.projectile[i];
                        if (p == null || !p.active || p.owner != player.whoAmI ||
                            p.type != tipoOjo) continue;
                        int m = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.MejorasDe(p);
                        if (m >= global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.MejorasMax)
                            continue;                       // ya lleva sus 4 mejoras
                        // v6.51.0 — LAS MEJORAS SON DEL DESPERTAR (la
                        // letra: «con la nueva mecánica las mejoras están
                        // sujetas a esa mecánica de corrupción»).
                        if (m >= mejorasDesbloqueadas)
                            continue;                       // el despertar aún no las presta
                        global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.Fortalecer(p);
                        if (m + 1 > mejoraAlcanzada) mejoraAlcanzada = m + 1;
                        fortalecidos++;
                    }

                    if (fortalecidos == 0)
                    {
                        // v6.51.0 — DOS CIERRES DISTINTOS: o todo el
                        // escuadrón llevó sus 4 mejoras (el final de
                        // verdad)… o el DESPERTAR aún no presta más.
                        if (Main.myPlayer == player.whoAmI)
                        {
                            if (mejorasDesbloqueadas >= global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno.MejorasMax)
                                Main.NewText(Terraria.Localization.Language.GetTextValue(
                                    "Mods.AethonModPrueba.Armas.OjosAlMaximo", currentMinions),
                                    new Color(255, 120, 120));
                            else
                                Main.NewText(Terraria.Localization.Language.GetTextValue(
                                    "Mods.AethonModPrueba.Despertar.MejorasSelladas", despertar),
                                    new Color(255, 130, 130));
                        }
                        return false;
                    }

                    // el coste del conjuro (fortalecer TAMBIÉN cuesta —
                    // es una invocación más)
                    if (!ManaMinionGratis())
                    {
                        int minionCost = EscalaDeArmas.MinionManaCost(level);
                        if (player.statMana < minionCost && !player.manaFlower) return false;
                        if (player.statMana >= minionCost)
                        {
                            player.statMana -= minionCost;
                            if (player.statMana < 0) player.statMana = 0;
                        }
                    }

                    if (Main.myPlayer == player.whoAmI)
                    {
                        // v6.123 — UN MENSAJE DISTINTO POR MEJORA (la
                        // letra: «el mensaje al aplicar las diferentes
                        // mejoras a los minions del grimorio es el mismo,
                        // deberia ser un mensaje diferente por mejora que
                        // revele la mejora que se aplica»): el escuadrón
                        // fortalece TODO a la vez y el mensaje cuenta EL
                        // PELDAÑO que acaba de ganar — el anillo dorado
                        // (1), el anillo violeta (2), el sol dorado (3)
                        // o el sol azul-estelar (4).
                        Main.NewText(Language.GetTextValue(
                            "Mods.AethonModPrueba.Armas.EscuadronMejora" + mejoraAlcanzada,
                            fortalecidos),
                            new Color(196, 138, 255));
                    }
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item113);
                    return false;
                }

                // v6.45: cobrar mana del minion SOLO con la bandera de coste
                // activa (ManaGratisEnPruebas = OFF).
                if (!ManaMinionGratis())
                {
                    int minionCost = EscalaDeArmas.MinionManaCost(level);
                    if (player.statMana < minionCost && !player.manaFlower) return false;
                    if (player.statMana >= minionCost)
                    {
                        player.statMana -= minionCost;
                        if (player.statMana < 0) player.statMana = 0;
                    }
                }

                // Invocar el OJO (EXACTAMENTE una vez) — el nivel viaja en
                // ai[2] desde el spawn (v6.50.2: el paquete 27 sí viaja).
                // v6.51.0 — EL DAÑO ES DEL GRIMORIO SOLAMENTE (la letra:
                // «sin importar la armadura o accesorios»): NO el damage
                // del disparo (que ya lleva las stats del jugador) sino
                // DanoOjosDelEterno — su base, su nivel, su despertar.
                int danoOjo = EscalaDeArmas.DanoOjosDelEterno(Item.damage, level, player);
                player.AddBuff(ModContent.BuffType<global::AethonModPrueba.Content.Buffs.EstadoOjoEterno>(), 18000);
                int ojoIdx = Projectile.NewProjectile(source, position, Vector2.Zero,
                    ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>(),
                    danoOjo, knockback, player.whoAmI, 0f, 0f, level);
                // v6.88 — EL HORNEADO DEL ×1,25 MURIÓ: el hito del
                // escuadrón ahora es VIVO (BonusHitoVivo lee el
                // despertar del dueño CADA tick — nada que marcar al
                // nacer: el ojo sube con su dueño, hito a hito).
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item113);
                return false;
            }

            // ============================================================
            //  v6.158 — CLICK IZQUIERDO: LA PALABRA CORTADA (la letra:
            //  «investiga un arma epica para que sea el ataque basico
            //  del grimorio, quiero tajos, pero los tajos no los haces
            //  bien, asi que investiga y crea un arma nueva»). EL
            //  EQUINOCCIO DE LOS DISCOS MUERE como básico: el ataque
            //  de siempre del libro es ahora EL TAJO — el libro abre
            //  una página y LA PALABRA (un glifo rúnico gigante) se
            //  materializa y BARRE el sector frente al jugador, de
            //  izquierda a derecha y de vuelta (el vaivén de una
            //  espada de verdad — el sentido ALTERNA con cada disparo).
            //  Escalado por nivel: +radio, +letras del filo (1→5) y a
            //  partir del nivel 100 LA PALABRA SE REPITE (dos tajos
            //  cruzados).
            // ============================================================
            // Anti-doble simple (mismo frame check).
            if (currentFrame == _lastFireFrame)
            {
                return false;
            }
            _lastFireFrame = currentFrame;
            // v6.232 — EL ARSENAL DEL GRIMORIO: el clic izquierdo dispara ADEMÁS
            //     las ranuras marcadas (la mecánica del Trío, intacta).
            try
            {
                if (global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio.RanurasDesbloqueadas(player) > 0)
                    global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio.Del(player)?.Disparar(player);
            }
            catch (System.Exception exArsenal)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ArsenalDelGrimorio", exArsenal); }

            // el dueño está cazando ÉL: el reloj del ausente se reinicia
            // (la caza solitaria es del ausente — la letra del Nervioso)
            Estado.TicksSinAtaqueLibro = 0;

            // ============================================================
            //  v6.185 — LA ESTRELLA DEL GRIMORIO: EL ATAQUE BÁSICO POR NIVEL
            //  DE DESPERTAR (la letra entera vive en DespertarGrimorio —
            //  las tablas puras — y en EstrellaGrimorioProyectil — el
            //  arte de la Sinfonía Primordial vestido por el nivel). Los
            //  discos 931 del Equinoccio (v6.51.3 · v6.167) se RETIRAN del
            //  clic izquierdo: el básico del libro ES la estrella.
            // ============================================================
            Vector2 pos = OrigenDelDisparo(player, position);
            Vector2 rumbo = velocity.LengthSquared() > 0.1f
                ? velocity : (Main.MouseWorld - pos).SafeNormalize(Vector2.UnitX) * 12f;
            int despertarBasico = Systems.DespertarGrimorio.NivelDe(player);
            int tipoEstrella = ModContent.ProjectileType
                <global::AethonModPrueba.Content.Projectiles.Grimorio.EstrellaGrimorioProyectil>();

            // === LA SOMBRA DE LA PÁGINA (119/120 — la letra: «una posibilidad
            //     del 3 % de que en vez del salir el proyectil […] lo que
            //     salga sea un Sombra de la pagina con todo el daño acumulado
            //     base del proyectil y su respectivo calculo con el daño del
            //     grimorio» · 120: «5 % de que salgan 5 sombras […] con el
            //     mismo calculo de daño anterior produciendo quemadura del
            //     vacio que durara 10 segundos mientras que estas sombras
            //     duran 5 segundos de vida») ===
            // v6.188 — LA CUARENTENA DE LAS SOMBRAS DEL DESPERTAR (la letra:
            //     «una vez que aparece la sombra de la página del despertar
            //     119 y 120, no volverá a aparecer hasta dentro de 10 minutos»).
            // v6.189 — LA CUARENTENA QUE SÍ TERMINA: el remanente en ticks
            //     vive en el ALMA de ESTE libro y baja en UpdateInventory;
            //     aquí SOLO se arma.
            // v6.191 (N7) — LA PUERTA SE ARMA SOLO SI LA MANADA NACIÓ (si el
            //     motor no tenía hueco — los 1000 slots de Main.projectile
            //     llenos — la puerta quedaba cerrada el plazo ENTERO sin que
            //     hubiera nacido UN brazo: un clic perdido). Ahora: se cuentan
            //     los brazos nacidos; con cero NO hay cuarentena y el disparo
            //     sigue con la estrella.
            // ================================================================
            //  v6.195 (T1) — EL CONTADOR INVISIBLE DE LAS SOMBRAS (la letra de
            //  la v6.195, parafraseada): un contador invisible de 0 a 100 que
            //  se llena 0,1 por cada ataque básico del Grimorio del Eterno en
            //  el que las sombras NO salen; con el contador entre 0 y 50 la
            //  probabilidad de que salgan es del 1 %; a partir de 51 sube
            //  (51 → 2 %, un punto más por cada punto del contador) hasta
            //  que a 100 salen seguro; al usarse, el contador vuelve a 0; y
            //  el jugador pierde 1 punto cada 10 segundos sin atacar con el
            //  básico — el mismo patrón que el contador de la Gigante Roja,
            //  y se guarda con el personaje. El 5 % fijo de la v6.191 muere:
            //  la probabilidad la manda el contador
            //  (DespertarGrimorio.ProbabilidadSombra) y el contador vive en
            //  el jugador (JugadorCazaJefes, viaja en el .plr).
            //  v6.195 (T2) — LAS SOMBRAS DEL PORTADOR (la letra de la v6.195,
            //  parafraseada): las sombras de la página del despertar 119 y
            //  120 salen del jugador; es algo especial, distinto de las
            //  sombras de página del grimorio; al despertar 120 el jugador
            //  deja de ser humano y se convierte en la entidad: en el 120
            //  tiene 5 sombras de página y en el 119 una sola. Nacen DEL
            //  CUERPO del portador (RaizDeSombra: su centro, nunca el ancla
            //  del disparo ni el libro flotante), 1 en el 119 y 5 en el 120
            //  (antes 4 y 6). El ARMA Sombra de la Página no se toca.
            // ================================================================
            var almaSombra = global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem.De(Item);
            int cuarentenaRestante = almaSombra != null ? almaSombra.SombraCuarentenaRestante : 0;
            var cazadorSombras = player.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorCazaJefes>();
            bool despiertaSombras = despertarBasico >= 119;
            // CADA básico del libro (119/120) reinicia el reloj del ocioso
            if (despiertaSombras && cazadorSombras != null) cazadorSombras.AtacarConElBasico();
            float probSombra = !despiertaSombras || cuarentenaRestante > 0 ? 0f
                : Systems.DespertarGrimorio.ProbabilidadSombra(cazadorSombras != null ? cazadorSombras.DecimasSombra : 0);
            bool salenLasSombras = probSombra > 0f && Main.rand.NextFloat() < probSombra;
            int nacidos = 0;
            if (salenLasSombras)
            {
                // El 119 → 1 sombra · el 120 → 5 (la letra de la v6.195; la
                // manada-octopus de 4 y 6 brazos de la v6.189 muere)
                int nSombras = Systems.DespertarGrimorio.SombrasDelDisparo(despertarBasico);
                int vidaSombras = 300;   // v6.188: 5 s de caza (la letra)
                int tipoSombra = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Sombras.SombraPaginaProyectil>();
                bool conQuemadura = Systems.DespertarGrimorio.QuemaduraDelVacio(despertarBasico);
                int semillaBrazos = Main.rand.Next(1, 999999);   // UN dado de la camada (viaja por SendExtraAI)
                // SALEN DEL JUGADOR: del centro de SU cuerpo (la entidad que
                // despierta), no del punto donde nace la estrella
                Vector2 cuerpo = player.MountedCenter;
                for (int i = 0; i < nSombras; i++)
                {
                    int idxS = Projectile.NewProjectile(source, cuerpo, Vector2.Zero, tipoSombra, damage, knockback,
                        player.whoAmI, 0, 0, 0);
                    if (idxS >= 0 && idxS < Main.maxProjectiles &&
                        Main.projectile[idxS].ModProjectile is
                            global::AethonModPrueba.Content.Projectiles.Sombras.SombraPaginaProyectil sombra)
                    {
                        Main.projectile[idxS].timeLeft = vidaSombras;
                        sombra.DanoHeredado = damage;             // todo el daño acumulado del disparo
                        sombra.QuemaduraHeredada = conQuemadura;
                        sombra.DeDespertar = true;                // la del despertar: nace, caza y muerde como el arma
                        sombra.AnclaSombra = Vector2.Zero;       // SIN ancla: la raíz es el CUERPO del portador
                        sombra.IndiceBrazo = i;
                        sombra.TotalBrazos = nSombras;
                        sombra.SemillaBrazos = semillaBrazos;
                        Main.projectile[idxS].netUpdate = true;
                        nacidos++;
                    }
                }
                if (nacidos > 0)
                {
                    // EL CONTADOR VUELVE A 0 al usarse (la letra)
                    if (cazadorSombras != null) cazadorSombras.GastarSombra();
                    // la cuarentena SOLO con la camada viva (los 300 t de vida + 60)
                    if (almaSombra != null) almaSombra.SombraCuarentenaRestante = CuarentenaSombraTicks;
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.2f), pos);
                    return false;
                }
                // (ninguna sombra nació: sin cuarentena, sin gasto y el
                //  disparo sigue abajo — el básico cuenta como «no salieron»)
            }
            if (despiertaSombras && cazadorSombras != null) cazadorSombras.AlimentarSombra();   // +0,1


            // === LA ESTRELLA (una por disparo — la letra habla de «el
            //     proyectil»): el nivel de despertar viaja en ai[0] y la
            //     semilla en ai[1] (el paquete 27 los lleva: cada pantalla
            //     viste lo mismo) ===
            // v6.233 — LA INTELIGENCIA DEL ATAQUE PROPIO (la carta: «una
            //     opción para modificar la inteligencia del ataque original
            //     del grimorio […] solo dos opciones, una será la original y
            //     la otra será seguir al cursor»): con «Seguir al cursor» la
            //     estrella nace bajo la captura del albedrío en modo CURSOR
            //     (vuela al puntero y lo orbita); en «Original» nada la toca.
            bool alCursor = global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio.AtaqueDelLibroAlCursor(player);
            if (alCursor)
            {
                global::AethonModPrueba.Content.Projectiles.Grimorio.TrioGuiado.Capturando = true;
                global::AethonModPrueba.Content.Projectiles.Grimorio.TrioGuiado.ModoCaptura = 2;
                global::AethonModPrueba.Content.Projectiles.Grimorio.TrioGuiado.Nacidos = 0;
            }
            try
            {
                Projectile.NewProjectile(source, pos, rumbo, tipoEstrella, damage, knockback,
                    player.whoAmI, despertarBasico, Main.rand.Next(1, 999999), 0f);
            }
            finally
            {
                if (alCursor) global::AethonModPrueba.Content.Projectiles.Grimorio.TrioGuiado.Capturando = false;
            }
            // (v6.191 — el básico YA NO alimenta el contador de la Gigante:
            //  la letra nueva lo cuenta en SOLES NACIDOS de la implosión —
            //  magnetar, enana blanca y estrella muerta, +1 cada uno — lo
            //  suma TormentaNebularProyectil al nacer ellas.)
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item9.WithPitchOffset(0.25f).WithVolumeScale(0.55f), pos);
            return false;   // el spawn es nuestro
        }

        // (v6.167 — _sentidoTajo murió con LA PALABRA CORTADA: el
        //  Equinoccio no tiene vaivén.)

        // (v6.185 — LANZARPAREJA MURIÓ con los discos 931 como básico del
        //  libro: la estrella de la Sinfonía Primordial ocupa su lugar. El
        //  arma Equinoccio y EfectoEmperatriz siguen vivos — nada de eso se tocó.)

        // ================================================================
        //  TOOLTIP — v6.50.108 — LA CAJA COMPACTA + LA SEGUNDA VENTANA.
        //
        //  La letra de la .107 (INTACTA): la caja básica es COMPACTA —
        //  daño mágico, daño de invocación, datos y buff propios del
        //  juego, el lore de 2 líneas y PROGRESIÓN (EXP + hambre). El
        //  DAÑO MÁGICO y los datos/buff los pone EL JUEGO (vanilla, sin
        //  tocarlos nunca); el LORE (2 líneas) vive en el hjson.
        //
        //  La letra de la .108: «ese texto [del estado del hambre] debe
        //  ir justo debajo del hambre, no encima» → la BARRA primero y
        //  el estado DEBAJO; «el grimorio necesita una segunda ventana
        //  de info para visualizar sus estadísticas» → la vista
        //  completa por el conmutador de siempre (clic der sobre el
        //  libro: ConmutadorDeConsejos); «en progresión quitaste las
        //  estadísticas del próximo nivel, vuelve a ponerlas» → el
        //  PRÓXIMO HITO y su escalera de mejoras, dentro de PROGRESIÓN.
        //
        //  La letra de la .110: «la segunda ventana de info del grimorio
        //  tiene demasiada informacion, crea una nueva ventana de
        //  informacion para repartir mejor la informacion» → la vista
        //  completa SE PARTE EN DOS.
        //  v6.51.9 — CUATRO VENTANAS (la letra: «poner en una nueva
        //  ventana de informacion todo el apartado de Progresion, y que
        //  la ventana de progresion sea la segunda ventana, primero la
        //  ventana normal, luego la de progresion, luego la de las
        //  estadisticas del arma y por ultimo la ventana de festin, la
        //  ventana de festin deberia tener otro nombre ya que lo que
        //  muestra es informacion del escuadron y sus ataques
        //  combinados») — el clic derecho cicla (ConmutadorDeConsejos):
        //    · 1 PROGRESIÓN   — EL NIVEL · EL DESPERTAR · SUS REQUISITOS
        //      · EL HAMBRE · LOS HITOS (el apartado entero, en SU ventana:
        //      la básica ya no lo lleva — y el camino solo enseña EL
        //      PRÓXIMO hito, no la escalera completa).
        //    · 2 EL ARMA      — DAÑO · RECURSOS · PROYECTIL · BONUS.
        //    · 3 EL ESCUADRÓN — LOS OJOS DEL ETERNO · LO DEVORADO · LOS
        //      ATAQUES COMBINADOS (antes «EL FESTÍN»: eso es lo que
        //      enseña — el escuadrón del libro, y así se llama).
        //  Y el análisis de la .110 («analisa si las estadisticas del
        //  grimorio eterno aplican realmente») dejó las etiquetas
        //  HONESTAS: el crítico y la penetración son MÁGICOS y exigen
        //  SOSTENER el libro (la nota al pie de EL ARMA lo dice);
        //  los ojos leen el nivel con el que fueron INVOCADOS (la nota
        //  al pie de EL FESTÍN también).
        // ================================================================

        /// <summary>v6.186 — LOS HITOS DE LA ESTRELLA (la letra: «en la
        /// ventana de información del grimorio en la parte de Progresión en
        /// el despertar, en donde dices los avances y mejoras del ataque
        /// básico con una estrellita, eso debe ir ubicado en el apartado de
        /// hitos […] debajo de Próximo Hito del Despertar […] solo se deben
        /// mostrar 2 hitos a la vez, el que tiene y el siguiente, o cuando
        /// lleguen a nivel de despertar 120, solo mostrar algo como ataque
        /// básico mejorado al máximo»): la forma ACTUAL («Estrella del
        /// Grimorio (Despertar N): …») y la PRÓXIMA («Proxima Forma (Despertar
        /// M): …»). A los 120 solo la cima. Los textos: los 24 de la letra,
        /// en los 3 hjson (Despertar.Estrella.N0…N120).</summary>
        private void AgregarHitosDeLaEstrella(List<TooltipLine> tooltips, int despertar)
        {
            try
            {
                int[] peldanos = Systems.DespertarGrimorio.NivelesDeLaEstrella;
                int actual = 0, proximo = -1;
                for (int i = 0; i < peldanos.Length; i++)
                {
                    if (despertar >= peldanos[i]) actual = peldanos[i];
                    else { proximo = peldanos[i]; break; }
                }
                // v6.187 — SIN EL HUECO (la letra: «entre los hitos del despertar
                //     y los hitos de la estrella hay un espacio, no debería
                //     estar»): la línea en blanco que separaba murió.
                string txtActual = Language.GetTextValue("Mods.AethonModPrueba.Despertar.Estrella.Actual",
                    actual, Language.GetTextValue("Mods.AethonModPrueba.Despertar.Estrella.N" + actual));
                tooltips.Add(new TooltipLine(Mod, "EstrellaHito", $"[c/FFD087:  {txtActual}]"));
                if (proximo > 0)
                    tooltips.Add(new TooltipLine(Mod, "EstrellaProxima", $"[c/9B6FE8:  {Language.GetTextValue("Mods.AethonModPrueba.Despertar.Estrella.Proxima", proximo, Language.GetTextValue("Mods.AethonModPrueba.Despertar.Estrella.N" + proximo))}]"));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno.Estrella", exRegistro); }
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            // === v6.51.3 — LA ETIQUETA SE MUDÓ AL BESTIARIO (la letra:
            //     «creo que la etiqueta ✦ LEGENDARIO SUPREMO ✦ deberia
            //     estar mejor en el bestiario en la info del grimorio, por
            //     lo tanto quita ✦ LEGENDARIO SUPREMO ✦ de la ventana de
            //     info del grimorio»): MUERE la primera línea del tooltip —
            //     la rareza suprema ahora vive en la FICHA DEL GRIMORIO
            //     DEL BESTIARIO (EtiquetaSupremaInfoElement: el rótulo
            //     NEGRO con los destellos de 4 puntas de los soles rúnicos
            //     de 3 anillos, justo encima de las diez estrellas negras).
            //     El COLOR del nombre del arma sigue respirando violeta
            //     (LegendarioSupremo — la rareza de siempre). ===

            // === LA HERENCIA DEL NERVIOSO: la barra de hambre viva + el
            //     estado — rescatados y REUBICADOS al final, dentro de
            //     PROGRESIÓN (la letra: el hambre sale en la progresión,
            //     junto a la de exp) ===
            base.ModifyTooltips(tooltips);

            TooltipLine barraHambre = null, estadoHambre = null;
            for (int i = tooltips.Count - 1; i >= 0; i--)
            {
                string n = tooltips[i].Name ?? "";
                string t = tooltips[i].Text ?? "";
                if (n == "HambreBarra") { barraHambre = tooltips[i]; tooltips.RemoveAt(i); }
                else if (n == "HambreEstado") { estadoHambre = tooltips[i]; tooltips.RemoveAt(i); }
                else if (n == "NivelNervioso" || n == "Level" || n == "ItemLevel" ||
                    t.StartsWith("Level:") || t.StartsWith("Level："))
                    tooltips.RemoveAt(i);
            }

            var sl = GetShard(Item);
            // v6.51.9 — LAS CUATRO VENTANAS: 0 básica · 1 PROGRESIÓN ·
            // 2 EL ARMA · 3 EL ESCUADRÓN (la vieja ventana del festín se
            // llama EL ESCUADRÓN — eso es lo que enseña: el escuadrón del
            // libro y sus ataques combinados).
            int vista = Globals.ConmutadorDeConsejos.VistaEstadisticas;
            bool completa = sl != null && vista != 0;
            bool ventanaProgresion = sl != null && vista == 1;
            bool ventanaArma = sl != null && vista == 2;
            bool ventanaFestin = sl != null && vista == 3;

            // === v6.51.9 — EL COLOR DE LA ETIQUETA DEL NOMBRE (la letra:
            //     «a medida que el grimorio suba de nivel esa etiqueta ()
            //     debe ir mejorando… hasta llegar a Legendario»): el
            //     paréntesis SIEMPRE AL FINAL del nombre es SU ETIQUETA DE
            //     ESCALERA — Común → Raro → Épico → Mítico → Legendario →
            //     y 50 niveles después LA EXCLUSIVA DEL MOD: Legendario
            //     Supremo (cada 11 niveles un peldaño). El TEXTO vive en
            //     el nombre del item (SetNameOverride en UpdateInventory y
            //     al nacer en AlmaEternoGlobalItem.OnSpawn — se ve en el
            //     tooltip, en el chat de recogida, en todas partes).
            //     v6.104 — EL COLOR ES DE LA RAREZA SOLA (la letra: «el
            //     color con los efectos a veces no coincide el de la
            //     barra de acceso rapido con el que se muestra en el
            //     inventario»): el OverrideColor de aquí era UNA FOTO del
            //     color tomada al construir el tooltip — mientras la
            //     barra rápida dibuja con la RAREZA que respira EN VIVO
            //     (los peldaños Místico y Supremo LATE): dos colores
            //     desincronizados. MUERE el OverrideColor — el nombre del
            //     tooltip se pinta con LA RAREZA (LegendarioSupremo:
            //     EL COLOR DE SU PELDAÑO en vivo, la MISMA fuente de la
            //     barra) y los colores vivos quedan sincronizados por
            //     construcción. (El TRAJE SUPREMO de
            //     NombreEternoGlobalItem sigue siendo el premio del
            //     peldaño final — y SU relleno ahora ES el color del
            //     peldaño.) ===
            try
            {
                int idxEtiqueta = IndiceEtiqueta(sl?.Level ?? 1);
                string etiquetaTxt = "(" + NombreEtiqueta(idxEtiqueta) + ")";
                for (int i = 0; i < tooltips.Count; i++)
                {
                    if (tooltips[i].Mod != "Terraria" || tooltips[i].Name != "ItemName")
                        continue;
                    // (por si el libro se mira desde un cofre — sin
                    // UpdateInventory que haya puesto el nombre: el
                    // paréntesis se pone aquí, SIN duplicarlo)
                    if (!tooltips[i].Text.EndsWith(etiquetaTxt))
                        tooltips[i].Text = tooltips[i].Text + " " + etiquetaTxt;
                    break;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }

            // === v6.50.108 — LA SEGUNDA VENTANA: en vista COMPLETA se
            //     ocultan las líneas vanilla básicas (el hueco lo llenan
            //     las secciones de estadísticas) ===
            if (completa)
            {
                for (int i = tooltips.Count - 1; i >= 0; i--)
                {
                    string name = tooltips[i].Name ?? "";
                    if (name == "Damage" || name == "CritChance" || name == "Speed" ||
                        name == "Knockback" || name == "UseMana" || name == "ManaCost" ||
                        name == "BestiaryNotes" || name == "ItemLevel" ||
                        name.StartsWith("Tooltip") ||     // Tooltip0, Tooltip1… (el lore vive en la básica)
                        name.StartsWith("Prefix"))
                    {
                        tooltips.RemoveAt(i);
                    }
                }
            }

            if (sl == null) return;

            // === EL DAÑO DE INVOCACIÓN — pegado al daño mágico del juego
            //     (la línea vanilla "Damage" ya dice «XX daño mágico»).
            //     En la COMPLETA no: allí va por la sección DAÑO.
            //     v6.51.12 — EL NÚMERO DE VERDAD (la letra: «el cálculo
            //     para el daño de invocación debe ser el mismo que se
            //     usa para el daño mágico»): DanoOjosDelEterno AHORA es
            //     la MISMA fórmula del clic izquierdo (nivel +2,2 %,
            //     reforja, festín con presencia) — el tooltip cuenta lo
            //     mismo que pegará el ojo al nacer (el equipo de
            //     invocación del portador se suma vivo en el pipeline
            //     de vanilla, como al mágico el suyo). ===
            //     v6.224 — EL FACTOR DE ANDAR ESTELAR: la letra decía que el
            //     +10 % del buff no se veía «reflejado en el daño del
            //     grimorio». Aquí se ve: la línea de daño se reescribe con
            //     el daño real del portador por el factor, y el daño de
            //     invocación cuenta lo mismo.
            float factorEstelar = JugadorAndarEstelar.FactorEstelar(Main.LocalPlayer);
            if (!completa)
            {
                int summonDmg = (int)(EscalaDeArmas.DanoOjosDelEterno(
                    Item.damage, sl.Level, Main.LocalPlayer) * factorEstelar);
                int ancla = -1;
                for (int i = 0; i < tooltips.Count; i++)
                {
                    if (!(tooltips[i].Name != "Damage"))
                    {
                        if (factorEstelar != 1f) tooltips[i].Text = LineaDeDano(factorEstelar);
                        ancla = i + 1; break;
                    }
                }
                var summonLine = new TooltipLine(Mod, "SummonDamage",
                    $"[c/BE78FD:{summonDmg} daño de invocación]");
                if (ancla >= 0 && ancla < tooltips.Count)
                    tooltips.Insert(ancla, summonLine);
                else
                    tooltips.Add(summonLine);

                // === v6.97 — LA REFORJA Y EL HAMBRE, AL FINAL DE LA
                //     VENTANA BÁSICA (la letra: «tenemos que mover de la
                //     ventana de Progresion lo que dice Reforja y su
                //     contenido y ponerlo en la ventana de informacion
                //     basica que es la primera ventana, se debe poner al
                //     final de la ventana donde quedaria Reforja y la
                //     reforja actual mas la siguiente y el nivel de cuando
                //     se consigue, y justo debajo se debe poner las
                //     bonificaciones que da el nivel actual de reforja» +
                //     «de la ventana de progresion debemos mover el
                //     apartado de Hambre y su barra de progreso y el
                //     estado del grimorio debajo del hambre a la ventana
                //     de informacion basica»). ===
                {
                    // LA REFORJA: actual → siguiente (y su nivel).
                    var rungB = PeldanoDe(sl.Level);
                    int idxB = IndiceEtiqueta(sl.Level);
                    if (idxB + 1 < LaReforja.Length)
                    {
                        var proxB = LaReforja[idxB + 1];
                        tooltips.Add(new TooltipLine(Mod, "ReforjaViva",
                            $"[c/78788C:Reforja: ][c/E8D8FF:({rungB.Nombre})]" +
                            $"[c/78788C: → ][c/9B6FE8:({proxB.Nombre})]" +
                            $"[c/78788C: en el nivel {proxB.Nivel}]"));
                    }
                    else
                    {
                        tooltips.Add(new TooltipLine(Mod, "ReforjaViva",
                            $"[c/78788C:Reforja: ][c/E8D8FF:({rungB.Nombre})]" +
                            "[c/78788C: — la cima del mod]"));
                    }
                    // JUSTO DEBAJO: las bonificaciones del nivel actual.
                    tooltips.Add(new TooltipLine(Mod, "ReforjaBonos",
                        StatsEtiqueta(rungB)));

                    // EL HAMBRE: la barra primero y el estado JUSTO
                    //     DEBAJO (la pareja de siempre, su nueva casa).
                    if (barraHambre != null) tooltips.Add(barraHambre);
                    if (estadoHambre != null) tooltips.Add(estadoHambre);
                }
            }

            // === v6.51.11 — EL FESTÍN DEL PORTADOR (la letra: «sobre las
            //     esencia corrupta estas si las consume el jugador
            //     aumentan su ataque siguen aumentando hasta un maximo
            //     de 100 %… cuando el jugador cumpla con el limite de
            //     esencias consumida y llegue al tope que es 100% de daño
            //     o sea que el jugador consuma 1000 esencias corruptas,
            //     entonces las esencias se convierten en monedas de oro,
            //     1 esencia 1 de oro»): el contador de lo que EL JUGADOR
            //     comió — lo que el LIBRO come solo despierta y NO sube
            //     este número (el viejo poder devorado migró aquí). Solo
            //     si el portador ya probó una (el nuevo calla). ===
            Player portadorTip = Main.LocalPlayer;
            var spDevorado = Item != null && !Item.IsAir
                ? Item.GetGlobalItem<Globals.AlmaEternoGlobalItem>()
                : null;
            var spPortador = portadorTip != null
                ? portadorTip.GetModPlayer<Players.JugadorDeFragmentos>() : null;
            int esenciasDelPortador = spPortador?.EsenciasConsumidas ?? 0;
            // v6.51.1 — LO DEVORADO solo en SU ventana (la letra: la
            // ventana del escuadrón es SOLO estadísticas del escuadrón y
            // su festín — nada de progresión ni descripciones; v6.51.9:
            // ahora es la CUARTA ventana, EL ESCUADRÓN).
            if (ventanaFestin && esenciasDelPortador > 0)
            {
                int vistos = System.Math.Min(esenciasDelPortador,
                    Players.JugadorDeFragmentos.EsenciasTope);
                string pctDanoTxt = (vistos * 0.1f).ToString("0.#",
                    System.Globalization.CultureInfo.InvariantCulture);
                tooltips.Add(new TooltipLine(Mod, "DevoradoAltar",
                    Language.GetTextValue("Mods.AethonModPrueba.Caida.DevoradoTooltip",
                        vistos, pctDanoTxt)));
            }

            // === v6.50.129 — EL FESTÍN DE LAS ARMAS (la letra: «cualquier
            //     arma corrompida se vuelve exp para el grimorio a mayor la
            //     rareza del arma mayor los exp. ademas cada arma debe
            //     subir algun stats del grimorio»): el contador del EXP +
            //     los stats por clase + las almas únicas despiertas —
            //     solo si el libro ya probó un arma (el nuevo calla). ===
            if (ventanaFestin && spDevorado != null && (spDevorado.DevoracionExp > 0 ||
                spDevorado.DevoracionFuerza > 0 || spDevorado.DevoracionPrisa > 0 ||
                spDevorado.DevoracionMirada > 0 || spDevorado.DevoracionCorona > 0 ||
                spDevorado.DevoracionMordida > 0 || spDevorado.AlmaIgnea > 0 ||
                spDevorado.AlmaSalvaje > 0 || spDevorado.AlmaVampira > 0 ||
                spDevorado.CorazonEstelar > 0 || spDevorado.AlmaVeloz > 0 ||
                spDevorado.PunoTitan > 0))
            {
                string pctArmas = (Globals.AlmaEternoGlobalItem.BonusDanoArmasDevoradas(Item) * 100f)
                    .ToString("0.##");
                tooltips.Add(new TooltipLine(Mod, "FestinArmas",
                    $"[c/B26EEC:El festín de las armas:] " +
                    $"[c/E8D8FF:{spDevorado.DevoracionExp} EXP] " +
                    $"[c/B26EEC:(+{pctArmas}% daño)]"));

                // LOS STATS POR CLASE (solo los que existen).
                var partes = new System.Collections.Generic.List<string>();
                if (spDevorado.DevoracionFuerza > 0)
                    partes.Add($"[c/E8D8FF:Fuerza +{(spDevorado.DevoracionFuerza * 0.35f):0.##}%]");
                if (spDevorado.DevoracionPrisa > 0 || spDevorado.AlmaVeloz > 0)
                    partes.Add($"[c/E8D8FF:Prisa +{(Globals.AlmaEternoGlobalItem.BonusVelocidadArmasDevoradas(Item) * 100f):0.##}%]");
                if (spDevorado.DevoracionMirada > 0 || spDevorado.CorazonEstelar > 0)
                    partes.Add($"[c/E8D8FF:Mirada +{(Globals.AlmaEternoGlobalItem.BonusCritArmasDevoradas(Item) * 100f):0.##}%]");
                int ojosCorona = Globals.AlmaEternoGlobalItem.OjosCoronaDevorados(Item);
                if (ojosCorona > 0)
                    partes.Add($"[c/E8D8FF:Corona +{ojosCorona} ojos]");
                if (spDevorado.DevoracionMordida > 0 || spDevorado.PunoTitan > 0)
                    partes.Add($"[c/E8D8FF:Mordida +{(Globals.AlmaEternoGlobalItem.BonusEmpujeArmasDevoradas(Item) * 100f):0.##}%]");
                if (partes.Count > 0)
                    tooltips.Add(new TooltipLine(Mod, "FestinArmasStats",
                        string.Join("[c/9B6EC8: · ]", partes)));

                // LAS ALMAS ÚNICAS DESPIERTAS (las armas especiales).
                var almas = new System.Collections.Generic.List<string>();
                if (spDevorado.AlmaIgnea > 0)
                    almas.Add($"[c/FF9A4D:Alma ígnea ×{spDevorado.AlmaIgnea}]");
                if (spDevorado.AlmaSalvaje > 0)
                    almas.Add($"[c/A8E063:Alma salvaje ×{spDevorado.AlmaSalvaje}]");
                if (spDevorado.AlmaVampira > 0)
                    almas.Add($"[c/E8638D:Alma vampírica ×{spDevorado.AlmaVampira}]");
                if (spDevorado.CorazonEstelar > 0)
                    almas.Add($"[c/F7D774:Corazón estelar ×{spDevorado.CorazonEstelar}]");
                if (spDevorado.AlmaVeloz > 0)
                    almas.Add($"[c/9BD4FF:Alma veloz ×{spDevorado.AlmaVeloz}]");
                if (spDevorado.PunoTitan > 0)
                    almas.Add($"[c/D9A066:Puño titán ×{spDevorado.PunoTitan}]");
                if (almas.Count > 0)
                    tooltips.Add(new TooltipLine(Mod, "FestinAlmas",
                        string.Join(" ", almas)));
            }

            // === v6.50.110 — LA VENTANA DEL ARMA (v6.51.9: la TERCERA de
            //     las cuatro — tras la progresión): el poder del libro
            //     (DAÑO / RECURSOS / PROYECTIL / BONUS). El repertorio de
            //     la .106/.107 con las etiquetas HONESTAS del análisis:
            //     el crítico y la penetración son MÁGICOS y viven
            //     SOSTENIENDO el libro (la nota al pie lo aclara) ===
            if (ventanaArma)
            {
                // === v6.51.10 — LA REFORJA VIVA (la letra: «de esta forma
                //     el grimorio del eterno se reforja por si solo»):
                //     el modificador mágico ACTUAL con SUS estadísticas
                //     de la wiki (aplicadas de verdad — ver los hooks) y
                //     el próximo peldaño de la escalera. ===
                {
                    var rungA = PeldanoDe(sl.Level);
                    int idxA = IndiceEtiqueta(sl.Level);
                    tooltips.Add(new TooltipLine(Mod, "SectionReforja",
                        "[c/C49CFF:═══ LA REFORJA ═══]"));
                    tooltips.Add(new TooltipLine(Mod, "ReforjaActual",
                        $"[c/E8D8FF:({rungA.Nombre})]  " +
                        $"[c/78788C:(viste en el nivel {rungA.Nivel})]"));
                    tooltips.Add(new TooltipLine(Mod, "ReforjaStats",
                        StatsEtiqueta(rungA)));
                    if (idxA + 1 < LaReforja.Length)
                    {
                        var prox = LaReforja[idxA + 1];
                        tooltips.Add(new TooltipLine(Mod, "ReforjaProxima",
                            $"[c/78788C:Próxima reforja: ][c/9B6FE8:({prox.Nombre})]" +
                            $"[c/78788C: en el nivel {prox.Nivel}]"));
                    }
                }

                int magicDmgPct = (int)(sl.Level * EscalaDeArmas.MagicDamagePerLevel * 100);
                int summonDmgPct = (int)(sl.Level * EscalaDeArmas.SummonDamagePerLevel * 100);
                float critPct = EscalaDeArmas.CritBonus(sl.Level);
                float armorPenPct = EscalaDeArmas.ArmorPenBonus(sl.Level);
                int bonusMana = EscalaDeArmas.BonusMana(sl.Level);
                int bonusLife = EscalaDeArmas.BonusLife(sl.Level);
                int manaRegen = EscalaDeArmas.ManaRegen(sl.Level);
                float lifeRegen = EscalaDeArmas.LifeRegen(sl.Level);
                float dmgRed = EscalaDeArmas.DamageReduction(sl.Level) * 100f;
                float kbBonus = (EscalaDeArmas.KnockbackMult(sl.Level) - 1f) * 100f;
                int areaDmg = EscalaDeArmas.BoltAreaDamage(sl.Level);
                float lowManaBonus = (EscalaDeArmas.LowManaDamageMult(Main.LocalPlayer.statMana, Main.LocalPlayer.statManaMax2) - 1f) * 100f;

                tooltips.Add(new TooltipLine(Mod, "SectionDamage", "[c/FFD700:═══ DAÑO ═══]"));
                tooltips.Add(new TooltipLine(Mod, "MagicDamage",
                    $"[c/FF5555:+{magicDmgPct}% daño mágico (este libro)]"));
                tooltips.Add(new TooltipLine(Mod, "SummonDamageScale",
                    // v6.53 — «(este libro)» como el mágico (la letra:
                    // «que el daño de invocación también diga lo mismo
                    // (este libro) ya que esos potenciadores solo deben
                    // afectar al propio grimorio pues es su poder»).
                    $"[c/BE78FD:+{summonDmgPct}% daño de invocación (este libro)]"));
                tooltips.Add(new TooltipLine(Mod, "Crit",
                    $"[c/FFAA55:+{critPct:F1}% probabilidad de crítico mágico]"));
                tooltips.Add(new TooltipLine(Mod, "ArmorPen",
                    $"[c/55FFFF:+{armorPenPct:F0}% penetración de armadura mágica]"));
                tooltips.Add(new TooltipLine(Mod, "Knockback",
                    $"[c/FFAA55:+{kbBonus:F0}% retroceso]"));

                tooltips.Add(new TooltipLine(Mod, "SectionResources", "[c/55AAFF:═══ RECURSOS ═══]"));
                tooltips.Add(new TooltipLine(Mod, "ManaMax",
                    $"[c/55AAFF:+{bonusMana} mana máximo (tope +100 sin sostener)]"));
                tooltips.Add(new TooltipLine(Mod, "LifeMax",
                    $"[c/55AAFF:+{bonusLife} vida máxima (tope +100 sin sostener)]"));
                tooltips.Add(new TooltipLine(Mod, "ManaRegen",
                    $"[c/55AAFF:+{manaRegen} mana/seg regeneración]"));
                tooltips.Add(new TooltipLine(Mod, "LifeRegen",
                    $"[c/FF5566:+{lifeRegen:F1} vida/seg regeneración]"));
                tooltips.Add(new TooltipLine(Mod, "DamageRed",
                    $"[c/FFAA55:-{dmgRed:F0}% daño recibido]"));

                tooltips.Add(new TooltipLine(Mod, "SectionProjectile", "[c/FFD700:═══ PROYECTIL ═══]"));
                // v6.241 — FUERA LA LÍNEA «PAREJAS DÍA/NOCHE»: describía un
                //     disparo múltiple que el libro no hace (Shoot crea UNA
                //     estrella por disparo — «el proyectil» de la letra).
                tooltips.Add(new TooltipLine(Mod, "AreaDmg",
                    $"[c/55AAFF:+{areaDmg}px daño en área]"));
                tooltips.Add(new TooltipLine(Mod, "OrigenLibro",
                    "[c/BE78FD:Con el espíritu fuera, dispara el LIBRO]"));

                tooltips.Add(new TooltipLine(Mod, "SectionBonus", "[c/FF5566:═══ BONUS ═══]"));
                tooltips.Add(new TooltipLine(Mod, "LowMana",
                    $"[c/FF5555:★ Mana bajo: +{lowManaBonus:F0}% daño (máximo +50%)]"));

                if (EscalaDeArmas.HasLifesteal(sl.Level))
                {
                    float lsPct = EscalaDeArmas.LifestealPercent(sl.Level) * 100f;
                    int nextLs = ((sl.Level / 7) + 1) * 7;
                    tooltips.Add(new TooltipLine(Mod, "Lifesteal",
                        $"[c/FF5566:♥ Robo de vida: +{lsPct:F2}% (próximo nivel {nextLs})]"));
                }
                else
                {
                    tooltips.Add(new TooltipLine(Mod, "LifestealLocked",
                        $"[c/78788C:♥ Robo de vida se desbloquea en nivel 7]"));
                }

                // LA NOTA AL PIE DEL ANÁLISIS (la .110): el poder de
                // combate del libro tiene PRECIO DE POSTURA — sostenerlo
                tooltips.Add(new TooltipLine(Mod, "NotaPostura",
                    "[c/78788C:Sostenido: crítico · penetración · regeneración · reducción]"));
                tooltips.Add(new TooltipLine(Mod, "NotaPostura2",
                    "[c/78788C:Barra rápida: vida/maná (tope +100) · slots de minion]"));
            }

            // === v6.50.110 — LA VENTANA DEL ESCUADRÓN (v6.51.9 — LA
            //     CUARTA Y ÚLTIMA: antes «EL FESTÍN», pero lo que enseña
            //     es el escuadrón del libro y sus ataques combinados — la
            //     letra le puso SU NOMBRE VERDADERO): LOS OJOS DEL ETERNO
            //     + LO DEVORADO + LOS ATAQUES COMBINADOS ===
            if (ventanaFestin)
            {
                int minionCost = EscalaDeArmas.MinionManaCost(sl.Level);
                float contactDmg = (EscalaDeArmas.MinionContactDamageMult(sl.Level) - 1f) * 100f;
                float minionSpd = (EscalaDeArmas.MinionSpeedMult(sl.Level) - 1f) * 100f;
                float detectRange = EscalaDeArmas.MinionDetectionRange(sl.Level);
                float ritmoOjos = (1f + 0.5f * System.Math.Min(sl.Level - 1, 99) / 99f - 1f) * 100f;
                int cadenaOjos = EscalaDeArmas.MinionChainCount(sl.Level);

                // v6.51.1 — LOS NÚMEROS REALES DEL PORTADOR (la letra:
                // «solo estadísticas de los minions… además de las
                // estadísticas que ya están»).
                // v6.51.6 — el despertar de ESTE libro (el item señalado).
                int despertar = Systems.DespertarGrimorio.NivelDe(Item);
                int techoOjos = Players.JugadorDeFragmentos.TechoOjosDe(portadorTip, sl.Level);
                int ojosVivos = 0;
                int tipoOjoTip = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr != null && pr.active && pr.type == tipoOjoTip &&
                        pr.owner == portadorTip.whoAmI) ojosVivos++;
                }
                int mejorasDesbloqueadas = Systems.DespertarGrimorio.MejorasDesbloqueadas(despertar);
                float multMejoras = 1f + 0.5f * mejorasDesbloqueadas;

                // v6.124 → v6.127 — LA LÍNEA DE LAS DAGAS SE VA DEL LIBRO (la
                // letra: «las dagas no van en el grimorio por ahora»): las
                // dagas viven ahora en EL CETRO DE LAS DAGAS DEL ETERNO — el
                // grimorio solo cuenta SUS ojos.

                tooltips.Add(new TooltipLine(Mod, "SectionMinion", "[c/BE78FD:═══ EL ESCUADRÓN ═══]"));
                tooltips.Add(new TooltipLine(Mod, "MinionSlots",
                    $"[c/E8D8FF:Ojos: {ojosVivos}/{techoOjos}]  " +
                    $"[c/78788C:(+1 ojo cada 10 niveles — las dagas viven en el Cetro de las Dagas)]"));
                tooltips.Add(new TooltipLine(Mod, "MinionMejoras",
                    $"[c/E8D8FF:Mejoras desbloqueadas: {mejorasDesbloqueadas}/4]"));
                tooltips.Add(new TooltipLine(Mod, "MinionMejoras2",
                    $"[c/BE78FD:(+50% daño por mejora · ×{multMejoras:0.##} con las mejoras — +200% con las 4)]"));
                tooltips.Add(new TooltipLine(Mod, "MinionContactDmg",
                    $"[c/BE78FD:+{contactDmg:F0}% daño del rayo]"));
                tooltips.Add(new TooltipLine(Mod, "MinionRitmo",
                    $"[c/BE78FD:+{ritmoOjos:F0}% velocidad de ataque (tope +50% en nivel 100)]"));
                tooltips.Add(new TooltipLine(Mod, "MinionCadena",
                    $"[c/BE78FD:Rayo en cadena: {cadenaOjos} enemigos (base 2, +1 cada 20 niveles)]"));
                tooltips.Add(new TooltipLine(Mod, "MinionSpeed",
                    $"[c/BE78FD:+{minionSpd:F0}% velocidad]"));
                tooltips.Add(new TooltipLine(Mod, "MinionRange",
                    $"[c/BE78FD:{detectRange:F0}px rango de detección]"));
                if (!ManaMinionGratis())
                {
                    tooltips.Add(new TooltipLine(Mod, "ManaMinion",
                        $"[c/55AAFF:Costo: {minionCost} mana por invocación]"));
                }

                // === LOS ATAQUES COMBINADOS (la letra: «si son capaces de
                //     lanzar soles runicos y agujeros negros runicos,
                //     cuanto pueden lanzar y eso») ===
                tooltips.Add(new TooltipLine(Mod, "SectionCombinados",
                    "[c/C49CFF:═══ ATAQUES COMBINADOS ═══]"));
                if (Systems.DespertarGrimorio.SolDisponible(despertar))
                {
                    // v6.51.9 — EL DAÑO POR ANILLO (la letra: «con cada
                    //     anillo runico extra del sol runico este aumenta
                    //     su daño tambien»): +50% por anillo de más.
                    tooltips.Add(new TooltipLine(Mod, "WSol",
                        $"[c/E8D8FF:Sol Rúnico: {Systems.DespertarGrimorio.AnillosDelSol(despertar)} anillo(s) · " +
                        $"{Systems.DespertarGrimorio.SolesPorMinuto(despertar)}/min]"));
                    tooltips.Add(new TooltipLine(Mod, "WSol2",
                        "[c/78788C:(2+ ojos mejorados, al azar · +50% daño por anillo extra)]"));
                }
                else
                {
                    tooltips.Add(new TooltipLine(Mod, "WSol",
                        "[c/78788C:Sol Rúnico: bloqueado — Despertar 15]"));
                }
                if (Systems.DespertarGrimorio.AgujerosDisponibles(despertar))
                {
                    string asc = Systems.DespertarGrimorio.AgujerosAscendidos(despertar)
                        ? " · ASCENDIDOS" : "";
                    tooltips.Add(new TooltipLine(Mod, "WAgujeros",
                        $"[c/E8D8FF:Agujeros Negros Rúnicos: 4 al azar{asc} · " +
                        $"{Systems.DespertarGrimorio.AgujerosPorMinuto(despertar)}/min]"));
                    tooltips.Add(new TooltipLine(Mod, "WAgujeros2",
                        "[c/78788C:(5+ ojos mejorados)]"));
                }
                else
                {
                    tooltips.Add(new TooltipLine(Mod, "WAgujeros",
                        "[c/78788C:Agujeros Negros Rúnicos: bloqueado — Despertar 30]"));
                }
                if (Systems.DespertarGrimorio.SupremoDisponible(despertar))
                {
                    tooltips.Add(new TooltipLine(Mod, "WSupremo",
                        "[c/E8D8FF:Supremo / Supremo Aurora: 1/min]  " +
                        "[c/78788C:(8+ ojos con la mejora 4)]"));
                }
                else
                {
                    tooltips.Add(new TooltipLine(Mod, "WSupremo",
                        "[c/78788C:Supremo / Supremo Aurora: bloqueado — Despertar 90]"));
                }
                // v6.59 — LA IRA DE UN SER EXTERIOR (el ataque del
                //     DESPERTAR 50 — LO que consigue el grimorio al final
                //     del camino): el escuadrón entero cierra el círculo,
                //     reza sus rayos de perlin al centro y de la bruma
                //     blanco-morada nace EL HAZ (daño 1000 + mágico + 50 %
                //     invocación — ver AtaquesCombinadosSistema.DanoDeLaIra).
                if (Systems.DespertarGrimorio.IraDisponible(despertar))
                {
                    // v6.60 — EL REQUISITO NUEVO Y EL COMPÁS REAL (la
                    //     letra: «la cantidad de minions necesarios para
                    //     lanzar el ataque es de 11 y con todas las
                    //     mejoras… si hay menos de 11 minions o no están
                    //     mejorados al máximo entonces no pueden lanzar
                    //     la ira del ser exterior» + «por ahora y como
                    //     prueba se debe lanzar 5 haces por minuto,
                    //     cuando termine la prueba pasará a 1 cada 30
                    //     minutos»): el texto lee EL MISMO reloj del
                    //     sistema — la prueba y el final dicen cada uno
                    //     su verdad, sin editar este tooltip jamás.
                    tooltips.Add(new TooltipLine(Mod, "WIra",
                        $"[c/E8D8FF:Ira de un Ser Exterior: EL HAZ · {Systems.AtaquesCombinadosSistema.IraRitmoTexto()}]"));
                    // v6.153 — LAS SOMBRAS DE LA PÁGINA (la letra: «por
                    // cada 20 despertares este pueda usar una sombra de
                    // la pagina extra»): el grimorio CUENTA sus sombras
                    // libres — el portador sabe cuántas páginas puede
                    // desatar.
                    try
                    {
                        var almaS = Item.GetGlobalItem
                            <global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem>();
                        int capS = almaS != null ? almaS.SombrasCapDe(Item) : 0;
                        if (almaS != null && capS > 0)
                            tooltips.Add(new TooltipLine(Mod, "WSombras",
                                $"[c/96A8C8:Sombras de la página: {almaS.SombrasLibres}/{capS} — la primera nace con el libro · una por cada 20 despertares · una por cada 100 niveles del grimorio · el modo caza las reparte, el arma las concentra]"));
                    }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }
                    tooltips.Add(new TooltipLine(Mod, "WIra2",
                        "[c/78788C:(el escuadrón de 11, TODOS al máximo, cierra el círculo · daño 1000 + mágico + 50% invocación)]"));
                }
                else
                {
                    tooltips.Add(new TooltipLine(Mod, "WIra",
                        "[c/78788C:Ira de un Ser Exterior: bloqueado — Despertar 100]"));
                }
                // v6.93 — EL HITO DEL ESCUADRÓN MUDÓ DE CASA: la línea del
                //     porcentaje vive AHORA en su sitio de la letra (LA
                //     PROGRESIÓN, «Próximo hito del Despertar» — la letra
                //     nueva de la lista: «X% de daño a Todo el Grimorio…
                //     es solo cambiarlo de lugar»). Esta ventana se queda
                //     con lo suyo: el escuadrón, sus ataques combinados.
            }

            // === LA PROGRESIÓN: la barra de EXP y la pareja del HAMBRE.
            //     v6.51.9 — EN SU PROPIA VENTANA, LA SEGUNDA (la letra:
            //     «poner en una nueva ventana de informacion todo el
            //     apartado de Progresion, y que la ventana de progresion
            //     sea la segunda ventana» — la básica ya no la lleva).
            //     v6.50.108 — EL ORDEN DE LA LETRA: la BARRA de hambre
            //     primero y el estado JUSTO DEBAJO. ===
            if (ventanaProgresion)
            {
                int xpNeeded = sl.XPForNextLevel();
                float pct = xpNeeded > 0 ? (float)sl.XP / xpNeeded : 0f;
                pct = System.Math.Clamp(pct, 0f, 1f);
                int barLen = 20;
                int filled = (int)(barLen * pct);
                string bar = "";
                for (int i = 0; i < barLen; i++)
                    bar += i < filled ? "█" : "░";

                tooltips.Add(new TooltipLine(Mod, "SectionProgress",
                    "[c/78FF96:═══ PROGRESIÓN ═══]"));
                tooltips.Add(new TooltipLine(Mod, "Level",
                    $"[c/FFD700:Nivel {sl.Level}]  [c/B388FF:{bar} {sl.XP}/{xpNeeded} XP]"));

                // v6.97 — LA REFORJA SE MUDÓ A LA VENTANA BÁSICA (la letra:
                //     «mover de la ventana de Progresion lo que dice Reforja
                //     y su contenido y ponerlo en la ventana de informacion
                //     basica, al final de la ventana») — aquí ya no vive.

                // === v6.51.0 — LA BARRA DEL DESPERTAR (la letra:
                //     «la barra de progresion de Despertar en la ventana de
                //     Progresion debe ir ubicada debajo de los requisitos»
                //     — v6.97: la barra BAJA al final de TODOS los
                //     requisitos del peldaño, su sitio nuevo de la letra)
                //     + la LISTA PEQUEÑA de lo que necesita el próximo
                //     nivel («para subirla de nivel se presentará una
                //     lista pequeña de lo que necesita»). ===
                try
                {
                    // v6.51.6 — LA ESCALERA ES DE ESTE LIBRO (la letra: el
                    // despertar es individual de cada grimorio): se lee el
                    // ALMA DEL ITEM señalizado — dos Eternos en la misma
                    // bolsa muestran DOS escaleras distintas.
                    int despertar = Systems.DespertarGrimorio.NivelDe(Item);
                    int siguiente = Systems.DespertarGrimorio.NivelDespertarSiguiente(Item);

                    // LA BARRA (el nivel de despertar es la propia barra:
                    // v6.89 — EL LÍMITE ES LA CONSTANTE (la letra: «justo
                    //     donde está la barra de progresión de despertar
                    //     el limite de esa barra es 50 niveles cuando
                    //     ahora la progresion de despertar llega a 100»):
                    //     "/{NivelMax}" — 100 de 100, JAMÁS más un /50
                    //     duro de la era del 50).
                    // LA BARRA y el daño MUDARON de sitio (v6.93 — la letra
                    //     nueva de la lista): la barra vive ahora entre el
                    //     DINERO y DEVORAR (su sitio de la letra) y el daño
                    //     en PRÓXIMO HITO DEL DESPERTAR.

                    // v6.93 — LA LISTA NUEVA DE LA LETRA: la forma
                    //     pedida, línea por línea — Esencia del Eterno ·
                    //     el dinero · DESPERTAR X/100 (barra) · Devorar
                    //     Armas o Materiales (UNA LÍNEA POR OPCIÓN, con
                    //     SU sprite y SU nombre) · el Jefe que debe ser
                    //     Devorado (J o J0/X, vivo o devorado) · Próximo
                    //     hito del Despertar (el daño a Todo el Grimorio
                    //     + el nivel del hito) · y la nota pequeña del
                    //     altar. LA TINTA DE LA LETRA: verde = cumplido
                    //     · rojo = falta · gris oscuro = bloqueado (las
                    //     otras opciones tras devorar las 2 que exige la
                    //     mesa) — el patrón vale para TODOS los
                    //     requisitos del checklist del Despertar.
                    if (despertar < Systems.DespertarGrimorio.NivelMax)
                    {
                        int esencias = Systems.DespertarGrimorio.EsenciasPara(siguiente);
                        long monedas = Systems.DespertarGrimorio.MonedasPara(siguiente);

                        var almaLista = Globals.AlmaEternoGlobalItem.De(Item);
                        int comidasEsencias = almaLista?.OfrendaEsencias ?? 0;

                        // v6.93 — LAS TRES TINTAS (la letra: «cuando la
                        //     opcion fue cumplida las letras estaran
                        //     verdes, cuando la opcion todavia falta la
                        //     letra es roja» y las demás «bloquearse con
                        //     las letras en color gris oscuro»).
                        string colOK = "7FE89B", colNo = "FF7B7B", colBloq = "4A4A55";

                        // === EL REQUISITO 1 — LAS ESENCIAS (la letra: «este
                        //     apartado lo puedes dejar como está
                        //     actualmente en el mod, está bien así»). ===
                        bool esenciasOK = comidasEsencias >= esencias;
                        tooltips.Add(new TooltipLine(Mod, "DespertarReq1",
                            $"[c/78788C:  Para Despertar {siguiente}:]"));
                        tooltips.Add(new TooltipLine(Mod, "DespertarReq2",
                            $"[c/{(esenciasOK ? colOK : colNo)}:  • Esencia del Eterno: {Math.Min(comidasEsencias, esencias)}/{esencias}{(esenciasOK ? "  ✓" : "")}]"));

                        // === EL REQUISITO 2 — EL DINERO (la letra: «este
                        //     apartado lo puedes dejar como está
                        //     actualmente» — el banco retroactivo:
                        //     disponible = devorado − cobrado). ===
                        long disponibleMon = almaLista == null ? 0L
                            : Globals.AlmaEternoGlobalItem.BancoMonedasDisponibles(almaLista);
                        bool monedasOK = disponibleMon >= monedas;
                        string textoMonedas = Systems.DespertarGrimorioSistema.ItemToText(monedas);
                        if (!monedasOK)
                            textoMonedas += $" — faltan {Systems.DespertarGrimorioSistema.ItemToText(monedas - disponibleMon)}";
                        tooltips.Add(new TooltipLine(Mod, "DespertarReq3",
                            $"[c/{(monedasOK ? colOK : colNo)}:  • {textoMonedas}{(monedasOK ? "  ✓" : "")}]"));

                        // === v6.185 — EL REQUISITO DE LAS ESTRELLAS FUGACES (la
                        //     letra del ataque básico: «los requisitos de ese
                        //     nivel de despertar deben incluir cierta cantidad
                        //     de Estrellas Fugaces») — SOLO en los peldaños que
                        //     visten a la estrella (1 → 1.000). ===
                        int estrellasNecesarias = Systems.DespertarGrimorio.EstrellasPara(siguiente);
                        if (estrellasNecesarias > 0)
                        {
                            int comidasEstrellas = almaLista?.OfrendaEstrellas ?? 0;
                            bool estrellasOK = comidasEstrellas >= estrellasNecesarias;
                            // v6.186 — EL SPRITE (la letra: «cuando el grimorio pida
                            //     estrellas fugaces consagradas debe mostrar también el
                            //     sprite en la ventana de información, al igual que hace
                            //     con armas y materiales»): la misma etiqueta [i:] de las
                            //     armas del peldaño.
                            int tipoEstrellaSprite = Systems.DespertarGrimorio.TipoEstrellaFugaz();
                            tooltips.Add(new TooltipLine(Mod, "DespertarReq3b",
                                $"[i:{tipoEstrellaSprite}][c/{(estrellasOK ? colOK : colNo)}:  • Estrellas Fugaces Consagradas: {System.Math.Min(comidasEstrellas, estrellasNecesarias)}/{estrellasNecesarias}{(estrellasOK ? "  ✓" : "")}]"));
                        }
                        // v6.97 — LA BARRA DEL DESPERTAR SE MUDÓ AL FINAL
                        //     (la letra: «debajo de los requisitos») — su
                        //     viejo sitio entre el dinero y DEVORAR murió.

                        // === EL REQUISITO 3 — DEVORAR ARMAS O MATERIALES
                        //     (la letra: «la lista dará 4 o más opciones
                        //     de la forma en la que las muestro, siempre
                        //     mostrando su nombre y su icono
                        //     correspondiente […]»). v6.96 — LOS
                        //     PARÉNTESIS (A)/(M) MURIERON (la letra: «el
                        //     entreparentisis de armas (A) y el de
                        //     materiales (M) no era lo que tenia que ver,
                        //     eran ejemplo para que implementaras
                        //     correctamente el despertar»): UNA LÍNEA POR
                        //     OPCIÓN, SOLO el sprite y SU nombre — el pago
                        //     es RETROACTIVO (el banco): devorado en OTRO
                        //     peldaño cuenta para ESTE. ===
                        {
                            int[] armasOpciones = Systems.DespertarGrimorio.ArmasDe(siguiente);
                            int[][] gruposMat = Systems.DespertarGrimorio.GruposMaterialesDe(siguiente);

                            // ¿cuántas hay pagas? (la mesa cobra 2)
                            int pagas = Systems.DespertarGrimorioSistema
                                .ContarOpcionesPagadas(almaLista, siguiente);
                            bool dosPagas = pagas >= 2;

                            tooltips.Add(new TooltipLine(Mod, "DespertarDevorarTit",
                                $"[c/{(dosPagas ? colOK : "FFD787")}:  Devorar Armas o Materiales Consagrados ({System.Math.Min(pagas, 2)}/2):]"));

                            // LAS ARMAS — una línea por arma (su sprite
                            // y su nombre con SU etiqueta de consagrado:
                            // la letra nueva — «todas las armas, materiales
                            // o cualquier item que se pida de requisito
                            // debe aparecer en los requisitos con su
                            // etiqueta de (Consagrado)»).
                            if (armasOpciones != null)
                            {
                                for (int pa = 0; pa < armasOpciones.Length; pa++)
                                {
                                    int tipoArma = armasOpciones[pa];
                                    bool pagaA = almaLista != null && Globals.AlmaEternoGlobalItem
                                        .BancoItemDisponible(almaLista, tipoArma) >= 1;
                                    string tintaA = pagaA ? colOK : (dosPagas ? colBloq : colNo);
                                    string nombreArma = Lang.GetItemNameValue(tipoArma);
                                    string cuentaA = pagaA ? "  ✓ Devorada" : "";
                                    tooltips.Add(new TooltipLine(Mod, "DespertarDevorarA" + pa,
                                        $"[i:{tipoArma}][c/{tintaA}: {nombreArma} (Consagrado){cuentaA}]"));
                                }
                            }

                            // LOS MATERIALES — una línea por grupo (las
                            // alternativas del grupo juntas: sus sprites,
                            // su cuota — el banco del grupo suma sus
                            // variantes: devorar 10 de oro y 10 de platino
                            // es 20 para «20 de oro o de platino»).
                            if (gruposMat != null)
                            {
                                for (int g = 0; g < gruposMat.Length; g++)
                                {
                                    int[] grupo = gruposMat[g];
                                    if (grupo == null || grupo.Length == 0) continue;
                                    int cuota = Systems.DespertarGrimorio.CantidadMateriales(siguiente, g);
                                    long dispG = almaLista == null ? 0L
                                        : Globals.AlmaEternoGlobalItem.BancoGrupoDisponible(almaLista, grupo);
                                    bool pagaG = dispG >= cuota;
                                    string tintaG = pagaG ? colOK : (dosPagas ? colBloq : colNo);
                                    var trozos = new System.Collections.Generic.List<string>();
                                    trozos.Add($"[c/{tintaG}: {cuota} × ]");
                                    for (int ti = 0; ti < grupo.Length && ti < 3; ti++)
                                        trozos.Add($"[i:{grupo[ti]}]");
                                    string nombres = "";
                                    for (int ni = 0; ni < grupo.Length; ni++)
                                        nombres += (ni > 0 ? " o " : "") + Lang.GetItemNameValue(grupo[ni]);
                                    string colaG = pagaG ? "  ✓ Devorado"
                                        : (dispG > 0 && !dosPagas ? $" ({System.Math.Min(dispG, cuota)}/{cuota})" : "");
                                    trozos.Add($"[c/{tintaG}:{nombres} (Consagrado){colaG}]");
                                    tooltips.Add(new TooltipLine(Mod, "DespertarDevorarM" + g,
                                        string.Join(" ", trozos)));
                                }
                            }
                        }

                        // === EL REQUISITO 4 — EL JEFE (la letra: «El
                        //     siguiente Jefe debe ser Devorado: J o J0/X …
                        //     recuerda que si el jefe todavía no está
                        //     muerto debes colocar que el jefe todavía
                        //     está vivo, en caso de que ya se haya
                        //     devorado debes colocar que el jefe fue
                        //     Devorado» + «en caso de que solo se deba
                        //     matar al jefe 1 sola vez solo aparecerá el
                        //     nombre del jefe» — esto aparece cuando
                        //     corresponda (la puerta de caza del
                        //     peldaño); la CIMA COMPUESTA son sus tres
                        //     presas, cada una con SU cuenta) ===
                        if (Systems.DespertarGrimorio.EsNivelDeCaza(siguiente))
                        {
                            var jefePeldaño = Systems.DespertarGrimorio.JefeDeNivel(siguiente);
                            if (jefePeldaño != null)
                            {
                                tooltips.Add(new TooltipLine(Mod, "DespertarReqJefeTit",
                                    "[c/78788C:  El siguiente Jefe debe ser Devorado:]"));
                                var cazadorJ = Main.LocalPlayer.GetModPlayer
                                    <global::AethonModPrueba.Content.Players.JugadorCazaJefes>();
                                string nombreJefe = Language.GetTextValue(jefePeldaño.Value.Clave);

                                if (jefePeldaño.Value.Contador == 3)
                                {
                                    // LA CIMA COMPUESTA: las tres presas con SU cuenta.
                                    int mlVeces = cazadorJ?.VecesMoonLord ?? 0;
                                    int eoVeces = cazadorJ?.VecesEmperatriz ?? 0;
                                    int aeVeces = cazadorJ?.VecesAethon ?? 0;
                                    string tintaML = mlVeces >= 10 ? colOK : colNo;
                                    string estadoML = mlVeces >= 10 ? " — Devorado ✓" : " — todavía está vivo";
                                    tooltips.Add(new TooltipLine(Mod, "DespertarReqJefeML",
                                        $"[c/{tintaML}:  • Moon Lord {System.Math.Min(mlVeces, 10)}/10{estadoML}]"));
                                    string tintaEoL = eoVeces >= 5 ? colOK : colNo;
                                    string estadoEoL = eoVeces >= 5 ? " — Devorado ✓" : " — todavía está vivo";
                                    tooltips.Add(new TooltipLine(Mod, "DespertarReqJefeEoL",
                                        $"[c/{tintaEoL}:  • Emperatriz de Luz {System.Math.Min(eoVeces, 5)}/5{estadoEoL}]"));
                                    string tintaAe = aeVeces >= 1 ? colOK : colNo;
                                    string estadoAe = aeVeces >= 1 ? " — Devorado ✓" : " — todavía está vivo";
                                    tooltips.Add(new TooltipLine(Mod, "DespertarReqJefeAethon",
                                        $"[c/{tintaAe}:  • Aethon{estadoAe}]"));
                                }
                                else if (jefePeldaño.Value.Veces > 1)
                                {
                                    // LAS REPETICIONES: el jefe con SU cuenta (J0/X).
                                    int lleva = jefePeldaño.Value.Contador == 1
                                        ? (cazadorJ?.VecesMoonLord ?? 0)
                                        : jefePeldaño.Value.Contador == 2
                                            ? (cazadorJ?.VecesEmperatriz ?? 0) : 0;
                                    int exige = jefePeldaño.Value.Veces;
                                    bool jefePaga = lleva >= exige;
                                    string tintaJefeR = jefePaga ? colOK : colNo;
                                    string estadoJefeR = jefePaga ? " — Devorado ✓" : " — todavía está vivo";
                                    tooltips.Add(new TooltipLine(Mod, "DespertarReqJefe",
                                        $"[c/{tintaJefeR}:  • {nombreJefe} {System.Math.Min(lleva, exige)}/{exige}{estadoJefeR}]"));
                                }
                                else
                                {
                                    // LA DE SIEMPRE: SOLO el nombre (la letra).
                                    bool presaCaida = Systems.DespertarGrimorio
                                        .JefeYaCaido(Main.LocalPlayer, siguiente);
                                    string lineaJefe = presaCaida
                                        ? Language.GetTextValue("Mods.AethonModPrueba.Despertar.ReqJefeCaido", nombreJefe)
                                        : Language.GetTextValue("Mods.AethonModPrueba.Despertar.ReqJefeViva", nombreJefe);
                                    tooltips.Add(new TooltipLine(Mod, "DespertarReqJefe",
                                        $"[c/{(presaCaida ? colOK : colNo)}:  • {lineaJefe}{(presaCaida ? "  ✓" : "")}]"));
                                }
                            }
                        }

                        // === LA PUERTA DEL LIBRO (solo el 20 la tiene — la
                        //     de siempre, la de la v6.86). ===
                        if (siguiente == 20)
                        {
                            bool libroComido = almaLista != null && almaLista.LibroCorruptoConsumido;
                            string colLibro = libroComido ? colOK : colNo;
                            string lineaLibro = libroComido
                                ? Language.GetTextValue("Mods.AethonModPrueba.Despertar.ReqLibroDevorado")
                                : Language.GetTextValue("Mods.AethonModPrueba.Despertar.ReqLibroPendiente");
                            tooltips.Add(new TooltipLine(Mod, "DespertarReqLibro",
                                $"[c/{colLibro}:  • {lineaLibro}{(libroComido ? "  ✓" : "")}]"));
                        }

                        // === v6.97 — LA BARRA DEL DESPERTAR, DEBAJO DE
                        //     LOS REQUISITOS (la letra: «la barra de
                        //     progresion de Despertar en la ventana de
                        //     Progresion debe ir ubicada debajo de los
                        //     requisitos»): TODOS los requisitos del
                        //     peldaño ya fueron listados — esencias, dinero,
                        //     devorar, jefe y libro — y AHORA, debajo de
                        //     todos, la barra del camino. ===
                        {
                            // v6.144 — LA BARRA DINÁMICA (la letra:
                            // «deberia llegar a 120 y actualizarse
                            // siempre en caso de que el nivel maximo de
                            // despertar sea aumentado en un futuro»): el
                            // tope vive en LA CONSTANTE — hoy 120, mañana
                            // lo que sea, la barra JAMÁS vuelve a mentir.
                            int barD = 20;
                            float frac = despertar / (float)Systems.DespertarGrimorio.NivelMax;
                            int llenos = (int)Math.Clamp(barD * frac, 0f, barD);
                            string barra = "";
                            for (int bi = 0; bi < barD; bi++)
                                barra += bi < llenos ? "█" : "░";
                            tooltips.Add(new TooltipLine(Mod, "DespertarBarra",
                                "[c/78788C:  • Despertar ]" +
                                $"[c/{(despertar >= Systems.DespertarGrimorio.NivelMax ? "FFD787" : "C49CFF")}:{barra} {despertar}/{Systems.DespertarGrimorio.NivelMax}]"));
                        }


                        // === PRÓXIMO HITO DEL DESPERTAR (la letra: «X% de
                        //     daño a Todo el Grimorio… Nivel X: (H hito)»
                        //     — SIEMPRE el siguiente hito a completar).
                        //     v6.96 — EL DAÑO QUE CRECE CADA NIVEL (la
                        //     letra: «al parecer el daño total del
                        //     grimorio no sube con cada nivel del
                        //     Despertar, se supone que debe aumentar un
                        //     1% por cada nivel pero dice esto: 0% de
                        //     daño a Todo el grimorio (Despertar 20
                        //     +10%)»): la línea muestra EL ACUMULADO VIVO
                        //     — +1% por CADA nivel de Despertar
                        //     (BonusDano: lo MISMO que el pipeline de
                        //     daño cobra en el clic y en los ojos).
                        //     v6.97 — LOS PARÉNTESIS FALSOS MURIERON (la
                        //     letra: «esa bonificacion de (despertar 40:
                        //     +15%), debes eliminarla ya la bonificacion
                        //     correcta es el porcentaje de daño a TODO el
                        //     grimorio, y no solo es (despertar 40: +15%),
                        //     cada ciertos niveles hay una de esas
                        //     bonificaciones que nunca pedi»): NINGÚN
                        //     «(Despertar X: +Y%)» vive aquí — SOLO el %
                        //     acumulado real, que es la única bonificación
                        //     que existe. ===
                        {
                            tooltips.Add(new TooltipLine(Mod, "DespertarHitoTit",
                                "[c/78788C:  Próximo hito del Despertar:]"));
                            int pctAcumulado = (int)Math.Round(
                                Systems.DespertarGrimorio.BonusDano(despertar) * 100f);
                            string lineaDano = pctAcumulado > 0
                                ? $"[c/C49CFF:+{pctAcumulado}% de daño a Todo el Grimorio]"
                                : "[c/78788C:+0% de daño a Todo el Grimorio]";
                            if (despertar >= Systems.DespertarGrimorio.NivelMax)
                                lineaDano += "[c/C49CFF:  — la cima del Despertar]";
                            tooltips.Add(new TooltipLine(Mod, "DespertarHitoDano", lineaDano));

                            foreach (var paso in Systems.DespertarGrimorio.ElCaminoDelDespertar)
                            {
                                if (paso.Nivel <= despertar) continue;
                                tooltips.Add(new TooltipLine(Mod, "DespertarHitoNivel",
                                    $"[c/9B6FE8:Nivel {paso.Nivel}:] " +
                                    $"[c/C4A2FF:{Language.GetTextValue(paso.Clave)}]"));
                                break;   // SOLO el próximo (la letra)
                            }
                        }

                        // v6.186 — LOS HITOS DE LA ESTRELLA, DEBAJO del Próximo
                        //     Hito del Despertar (la letra: «todo esto debe ir
                        //     debajo de Proximo Hito del Despertar»).
                        AgregarHitosDeLaEstrella(tooltips, despertar);

                        // v6.97 — LA NOTA LARGA SE FUE DE LA VENTANA (la
                        //     letra: «la oracion esa super larga en la
                        //     ventana de progresion es demasiado larga hay
                        //     que ponerla mas corta o simplemente sacarla de
                        //     ahi, dejemos que sea algo que lo diga el
                        //     grimorio»): el cómo se consagra ya NO vive
                        //     aquí — lo dice el Eterno al ser recogido (LA
                        //     LLEGADA le entrega el mandato del altar) y el
                        //     altar mismo lo enseña en su panel.

                        // v6.88 — LOS PUNTOS DEL ALTAR MURIERON (la letra:
                        //     «quita ese requisito de ofrendas en el
                        //     despertar»): ya no hay línea de puntos — el
                        //     altar corrompe armas y esta mesa no lo lee.
                    }
                    else
                    {
                        tooltips.Add(new TooltipLine(Mod, "DespertarMax",
                            $"[c/C49CFF:  EL GRIMORIO DESPERTÓ DEL TODO — {Systems.DespertarGrimorio.NivelMax} de {Systems.DespertarGrimorio.NivelMax}]"));
                        // v6.186 — a los 120 solo la cima de la estrella
                        AgregarHitosDeLaEstrella(tooltips, despertar);
                    }
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("GrimorioEterno", exRegistro); }

                // v6.97 — EL HAMBRE SE MUDÓ A LA VENTANA BÁSICA (la
                //     letra: «de la ventana de progresion debemos mover el
                //     apartado de Hambre y su barra de progreso y el estado
                //     del grimorio debajo del hambre a la ventana de
                //     informacion basica que es la primera ventana») — aquí
                //     ya no vive.

                int nextMilestoneLevel = ((sl.Level / 5) + 1) * 5;
                int nextMilestoneNum = nextMilestoneLevel / 5;
                var nextRewards = EscalaDeArmas.MilestoneRewards(nextMilestoneNum);
                tooltips.Add(new TooltipLine(Mod, "NextMilestone",
                    $"[c/78788C:Próximo hito: Nivel {nextMilestoneLevel}]"));
                foreach (var reward in nextRewards)
                {
                    tooltips.Add(new TooltipLine(Mod, "MS_" + reward.GetHashCode(),
                        $"[c/78FF96:  • {reward}]"));
                }
            }

            // === EL CONMUTADOR (.110→.51.9): el clic derecho cicla las
            //     CUATRO ventanas — la línea dice SIEMPRE a cuál vas ===
            tooltips.Add(new TooltipLine(Mod, "ModeIndicator", vista switch
            {
                0 => "[c/78788C:═══ Click der para ver PROGRESIÓN ═══]",
                1 => "[c/78788C:═══ Click der para ver EL ARMA ═══]",
                2 => "[c/78788C:═══ Click der para ver EL ESCUADRÓN ═══]",
                _ => "[c/78788C:═══ Click der para vista básica ═══]",
            }));
        }
    }
}
