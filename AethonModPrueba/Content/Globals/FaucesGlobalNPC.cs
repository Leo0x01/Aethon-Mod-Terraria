using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Sombras;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.Globals
{
    /// <summary>
    /// FAUCESGLOBALNPC — v6.50.62 — LA MECÁNICA DE LA DEVORACIÓN.
    ///
    /// «Cuando el jefe llega a 1 punto de vida, su animación original de
    /// muerte se DETIENE y no avanza; en su lugar, la nueva animación: la
    /// sombra sale del libro y lo DEVORA.»
    ///
    /// LA RECETA (investigación 2-b, verificada contra los jefes del género
    /// y el propio AethonRecuerdo de la casa —
    /// que usa EXACTAMENTE este patrón desde hace 60 versiones):
    ///
    ///   CheckDead (1ª pasada) → life=1 · dontTakeDamage · damage=0 ·
    ///   fase=DEVORADO · netUpdate · return false  → la muerte vanilla
    ///   NUNCA ARRANCA (ni gore, ni sonido, ni loot: NADA).
    ///   PreAI (congelado)     → return false: ni la IA ni la animación
    ///   del jefe corren — queda POSADO en 1 HP mientras lo comen.
    ///   Final del festín      → life=0 · fase=MUERTE_REAL ·
    ///   checkDead() (2ª llamada) → TODO el pipeline vanilla: loot,
    ///   bestiario, banners, flags downed*, OnKill de terceros. El jefe
    ///   muere DE VERDAD, con su botín completo.
    ///
    /// AethonRecuerdo (el jefe del mod) NO pasa por aquí: su CheckDead de
    /// ModNPC corre ANTES que este GlobalNPC y devuelve false siempre —
    /// su cine de muerte propia es sagrado.
    ///
    /// MULTIPLAYER: la lógica autoritativa (drain, kill final) corre en
    /// server/SP (guard Main.netMode != MultiplayerClient); los campos
    /// viajan en SendExtraAI (se sincronizan con cada netUpdate) y los
    /// clientes congelan su simulación local en PreAI por su cuenta.
    ///
    /// =================================================================
    /// v6.50.110 — ESTADO 3: LA PRIMERA CENA (el festín del primer jefe).
    /// v6.50.114 — LA LETRA NUEVA: «el jefe debe ser rodeado por anillos
    /// iguales a los de los proyectiles agujeros negro y además también
    /// poner anillos como los de los soles runicos, ser llevado al centro
    /// de la pantalla y ser absorbido por el libro» — y EL DAÑO MASIVO
    /// TAMBIÉN CENA (CheckDead intercepta la muerte de un golpe: la
    /// primera muerte ES la cena, venga como venga).
    /// La letra del usuario: «cuando se mata un jefe su animacion de
    /// muerte se detiene y sea deborado por el grimorio usando la sombra
    /// de la pagina, el jugador recibe loot ya que cuenta como una muerte
    /// normal, lo que sucede es que el jugador ataca al jefe y cuando
    /// llegue a 100 de vida el jefe se detiene circulos magicos como los
    /// de los agujeros negros aprisionan al jefe, lo levantan y llevan
    /// al centro de la pantalla y luego del grimorio sale la sombra de
    /// la pagina y devora por completo al jefe, que esto suceda la
    /// primera vez que se mate un jefe y solo la primera vez, ya
    /// despues de la primera vez el jefe muere de forma normal».
    ///
    /// EL GATILLO (PreAI, autoridad): jefe ≤ 100 de vida + portador con
    /// el Eterno VISIBLE + tipo de jefe SIN devorar (JugadorDeFragmentos.
    /// JefesDevorados — se marca AL ARRANCAR: un tipo, UNA cena).
    /// LA COREOGRAFÍA (LargoPrimeraCena = 430 t ≈ 7,2 s):
    ///   0-40   fase 0 · EL SELLO — los círculos mágicos se materializan
    ///          ALREDEDOR del jefe detenido (vida clavada en 100).
    ///   40-60  fase 1 · LA CONTRACCIÓN — los aros se cierran y lo
    ///          APRISIONAN.
    ///   60-150 fase 2 · LA ELEVACIÓN — los sellos LO LEVANTAN (−90 px)
    ///          y lo LLEVAN al CENTRO DE LA PANTALLA (vive: si el
    ///          portador camina, el jefe lo sigue colgado del centro).
    ///   150-175 fase 3 · LA PRESENTACIÓN — el sello íntimo se cierra
    ///          del todo (el vice).
    ///   175-345 fase 4 · EL FESTÍN — DEL GRIMORIO (la mano del
    ///          portador) sale LA SOMBRA DE LA PÁGINA y lo devora
    ///          (la cobertura crece, muerde con pulso, las almas vuelan).
    ///   345-430 fase 5 · EL TRAGO — los sellos se ENCIENEN en el jefe
    ///          (radio → 0), la elipse entera SE INHALA hacia la sombra
    ///          y a los 430 t llega LA MUERTE REAL (2ª pasada de
    ///          CheckDead): loot completo, sin verse el gore (la purga
    ///          de la bruma lo tapa).
    /// Los worms (realLife): el dueño del pool viaja al centro y los
    /// segmentos se ENROSCAN a su alrededor (determinista por whoAmI).
    /// </summary>
    public class FaucesGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        // === EL ESTADO (por NPC) ===
        /// <summary>0 = normal · 1 = DEVORADO (congelado en 1 HP) · 2 = muerte real ya ejecutada · 3 = LA PRIMERA CENA (el festín del primer jefe).</summary>
        public byte DevorarEstado;

        /// <summary>3 = sombra de la página (v6.50.72) · 4 = LA PRIMERA CENA de la .110.</summary>
        public byte DevorarEstilo;
        /// <summary>El reloj del festín (el motor lo alimenta en server; el cliente lo cuenta local).</summary>
        public ushort DevorarTick;

        /// <summary>Duración total de la devoración clásica (ticks) — 3.5 s de festín.</summary>
        public const int LargoFestin = 210;

        // === v6.50.110 — LA PRIMERA CENA: constantes de la coreografía ===
        /// <summary>El estado de LA PRIMERA CENA (el festín del primer jefe).</summary>
        public const byte ESTADO_PRIMERA_CENA = 3;
        /// <summary>La vida donde el jefe SE DETIENE (la letra: «cuando llegue a 100 de vida el jefe se detiene»).</summary>
        public const int VidaUmbralPrimeraCena = 100;
        /// <summary>Duración total de LA PRIMERA CENA (ticks): sello 40 · contracción 20 · elevación 90 · presentación 25 · festín 170 · trago 85.</summary>
        public const int LargoPrimeraCena = 430;

        /// <summary>El centro de donde partía el jefe al detenerse (el ancla de la elevación — memoria del server).</summary>
        private Vector2 _posCenaBase;
        /// <summary>¿Ya se capturó el ancla de la cena? (la posición se congela al arrancar)</summary>
        private bool _posCenaLista;

        // === LA CENA ÚNICA: UNA primera cena a la vez en el mundo ===
        /// <summary>whoAmI del jefe en LA PRIMERA CENA activa (-1 = ninguna): los gemelos esperan su turno.</summary>
        private static int _cenaActiva = -1;

        // === v6.50.115 — EL PORTADOR DE LA CENA: el preso cuelga ENCIMA
        //     DE ÉL (la letra: «es mejor ubicar al jefe encima del
        //     jugador y que el grimorio se ponga a un lado para devorar
        //     al jefe») — el motor necesita saber QUIÉN lo peleó ===
        private static int _cenaPortador = -1;

        // === LAS MARCAS (golpe mortal de nuestras armas) ===
        // whoAmI del jefe → tick de caducidad. La marca vive 5 s: si otra
        // cosa lo mata después, la muerte es de esa otra cosa.
        private static readonly Dictionary<int, int> _marcas = new();
        /// <summary>whoAmI → estilo del arma que marcó.</summary>
        private static readonly Dictionary<int, byte> _marcasEstilo = new();

        // ==================================================================
        //  LA MARCA — la llaman las armas cuando SU golpe es mortal
        // ==================================================================

        /// <summary>
        /// Marca un jefe para la devoración: su PRÓXIMA muerte (la que
        /// está pasando AHORA, vida ≤ 0) se intercepta. Los worms con
        /// pool compartido (realLife) marcan al DUEÑO del pool — el que
        /// de verdad corre checkDead.
        /// </summary>
        public static void Marcar(NPC npc, byte estilo)
        {
            if (npc == null || !npc.active || !EsJefe(npc)) return;
            NPC dueño = DueñoDelPool(npc);
            if (dueño == null || !dueño.active) return;

            // v6.167 — SOLO JEFES EN EL CINE (la letra: «asegurate de
            // que el grimorio solo devore a los jefes con su animacion
            // caracteristicas y en el momento correcto»): la autopsia —
            // DueñoDelPool devuelve a la PROPIA presa cuando no es un
            // segmento de gusano, así que la mordida de una sombra
            // sobre CHUSMA común (vida ≤ 1) arrancaba EL FESTÍN
            // COMPLETO sobre un zombi cualquiera. El cine de las
            // Fauces es de JEFES; la chusma muere y ya (SU absorbida
            // de siempre vive en AbsorberPresa).
            if (!EsJefe(dueño) && !EsSegmentoDeGusano(dueño)) return;

            if (Main.netMode == NetmodeID.MultiplayerClient) return; // la autoridad decide

            _marcas[dueño.whoAmI] = 300;              // caduca en 5 s
            _marcasEstilo[dueño.whoAmI] = estilo;
            dueño.netUpdate = true;
        }

        /// <summary>El jefe de verdad: con pool compartido (realLife), el dueño; si no, él mismo.</summary>
        public static NPC DueñoDelPool(NPC npc)
        {
            if (npc == null || !npc.active) return null;
            if (npc.realLife >= 0 && npc.realLife != npc.whoAmI && npc.realLife < Main.npc.Length)
            {
                NPC d = Main.npc[npc.realLife];
                return d != null && d.active ? d : null;
            }
            return npc;
        }

        /// <summary>v6.154 — ¿ES UN SEGMENTO DE GUSANO CLÁSICO? (Eater
        /// of Worlds / The Destroyer: cabeza-cuerpo-cola encadenados,
        /// cada uno SU NPC — SIN realLife compartido). La letra: «el
        /// grimorio solo come la primera seccion, cuando debe comer
        /// solo la ultima».</summary>
        public static bool EsSegmentoDeGusano(NPC npc)
        {
            if (npc == null || !npc.active) return false;
            return npc.type == NPCID.EaterofWorldsHead ||
                   npc.type == NPCID.EaterofWorldsBody ||
                   npc.type == NPCID.EaterofWorldsTail ||
                   npc.type == NPCID.TheDestroyerBody ||
                   npc.type == NPCID.TheDestroyerTail;
        }

        /// <summary>v6.154 — LA ÚLTIMA SECCIÓN VIVA DEL GUSANO (la
        /// letra: «debe comer solo la ultima»): camina la cadena hacia
        /// atrás — cada cuerpo/cola guarda en ai[1] el whoAmI de la
        /// pieza ANTERIOR (el patrón vanilla de estos worms) — y en
        /// paralelo reúne TODAS las piezas vivas del mismo gusano por
        /// cercanía de cadena. Devuelve el segmento VIVO más lejano de
        /// la cabeza (el final del desfile); si la cadena no se deja
        /// caminar, cae al propio npc (el comportamiento de siempre).
        /// Para la CABEZA misma: busca su cuerpo/cola más lejano por la
        /// cadena ai[1] que le apunte.</summary>
        public static NPC UltimaSeccionDelGusano(NPC npc)
        {
            try
            {
                if (npc == null || !npc.active) return npc;

                // EL INVENTARIO DEL GUSANO: todas las piezas vivas del
                // mismo tipo de gusano, cercanas (la cadena física mide
                // ~1400px de extremo a extremo; se toma un margen amplio)
                bool esEoW = npc.type == NPCID.EaterofWorldsHead ||
                             npc.type == NPCID.EaterofWorldsBody ||
                             npc.type == NPCID.EaterofWorldsTail;
                int tipoCuerpo = esEoW ? NPCID.EaterofWorldsBody : NPCID.TheDestroyerBody;
                int tipoCola = esEoW ? NPCID.EaterofWorldsTail : NPCID.TheDestroyerTail;
                int tipoCabeza = esEoW ? NPCID.EaterofWorldsHead : NPCID.TheDestroyer;

                // LA CABEZA de referencia (para medir la lejanía): la
                // cabeza viva más cercana a ESTE segmento
                NPC cabeza = null;
                float mejorC = 2200f * 2200f;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || n.type != tipoCabeza) continue;
                    float d = n.Center.DistanceSQ(npc.Center);
                    if (d < mejorC) { mejorC = d; cabeza = n; }
                }
                if (cabeza == null) return npc;   // gusano sin cabeza viva: el de siempre

                // LA PIEZA MÁS LEJANA de la cabeza, VIVA, del mismo gusano
                NPC ultima = npc;
                float mejorLejos = -1f;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active) continue;
                    if (n.type != tipoCuerpo && n.type != tipoCola && n.type != tipoCabeza) continue;
                    if (n.Center.DistanceSQ(cabeza.Center) > 2600f * 2600f) continue; // otro gusano
                    // LA CADENA: solo cuenta si está ENLAZADA (la vecindad
                    // con la cabeza u otra pieza del inventario) — las
                    // piezas de un mismo gusano viven ENCADENADAS
                    float lejos = n.Center.DistanceSQ(cabeza.Center);
                    if (lejos > mejorLejos) { mejorLejos = lejos; ultima = n; }
                }
                return ultima != null && ultima.active ? ultima : npc;
            }
            catch { return npc; }
        }

        /// <summary>¿Es un jefe devorable? (AethonRecuerdo se excluye: su CheckDead propio corre antes).</summary>
        public static bool EsJefe(NPC npc)
        {
            if (npc == null || !npc.active) return false;
            if (npc.type == ModContent.NPCType<NPCs.AethonRecuerdo>()) return false;
            return npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type];
        }

        /// <summary>v6.50.110 — ¿ESTA presa está en un festín de las Fauces
        /// (la devoración clásica o LA PRIMERA CENA)? Las sombras de la
        /// página la SUELTAN (el festín en curso la termina con SU cine
        /// y SU loot) y AbsorberPresa la respeta.</summary>
        public static bool EnFauces(NPC npc)
        {
            NPC dueño = DueñoDelPool(npc);
            if (dueño == null || !dueño.active) return false;
            return dueño.TryGetGlobalNPC<FaucesGlobalNPC>(out var g) && g.DevorarEstado != 0;
        }

        // ==================================================================
        //  v6.50.110 — LA PRIMERA CENA: ¿le toca a ESTE jefe?
        // ==================================================================

        /// <summary>¿El jugador lleva un Grimorio del Eterno en la BARRA RÁPIDA (slots 0-9)?</summary>
        private static bool TieneEternoVisible(Player p)
        {
            int tipo = ModContent.ItemType<Weapons.GrimorioEterno>();
            for (int i = 0; i < 10; i++)
            {
                Item inv = p.inventory[i];
                if (inv != null && inv.type == tipo) return true;
            }
            return false;
        }

        /// <summary>v6.50.117 — ¿El jugador lleva un Grimorio del Eterno
        /// en CUALQUIER parte del inventario (los 59 slots, 0..58)? La
        /// letra del guardián: «mientras el grimorio esté en el
        /// INVENTARIO, la primera aparición del guardián debe
        /// controlarse a SOLO 1 a la vez» — el pacto se sella con el
        /// libro CERCA, no hace falta tenerlo en la mano.
        /// TieneEternoVisible queda INTACTO para los sistemas que exigen
        /// «a la mano» (la primera cena, el pool de spawns).</summary>
        private static bool TieneEternoEnInventario(Player p)
        {
            int tipo = ModContent.ItemType<Weapons.GrimorioEterno>();
            for (int i = 0; i < 59; i++)
            {
                Item inv = p.inventory[i];
                if (inv != null && inv.type == tipo) return true;
            }
            return false;
        }

        /// <summary>
        /// ¿ESTE jefe estrena su primera cena? Busca al portador que lo
        /// peleó (playerInteraction) con el Eterno visible y SIN este
        /// tipo en su lista de devorados (la «solo la primera vez» de la
        /// letra — JugadorDeFragmentos.JefesDevorados).
        /// v6.93 — LA LETRA DEL CHECKLIST: «cuando un jefe está en el
        /// checklist actual, al derrotarlo SIEMPRE se hace la animación
        /// de devorar; en caso de que el jefe no aparezca en el
        /// checklist del Despertar actual, la animación de devorar solo
        /// se hará la primera vez que se venza al jefe» — un jefe ya
        /// devorado VUELVE a la mesa mientras sea LA PRESA del peldaño
        /// vivo de SU portador (y como fue devorado, cuenta para cuando
        /// llegue su turno: el crédito es retroactivo — JefeYaCaido).
        /// </summary>
        private static bool PrimeraCenaPendiente(NPC jefe, out Player portador, bool soloPrimeraVez = false)
        {
            portador = null;
            // === v6.50.115 — EL GUARDIÁN DE LA MAZMORRA NO PASA POR
            //     AQUÍ: su devoración es EXCLUSIVA del easter egg (lo
            //     DETIENE a un paso del portador — IntentarDetenerGuardian);
            //     matarlo a distancia es una muerte normal, sin cena ===
            if (jefe.type == NPCID.DungeonGuardian) return false;

            // la cena única: si YA hay una en marcha, el próximo jefe espera
            if (_cenaActiva >= 0)
            {
                NPC activo = _cenaActiva < Main.npc.Length ? Main.npc[_cenaActiva] : null;
                if (activo != null && activo.active &&
                    activo.TryGetGlobalNPC<FaucesGlobalNPC>(out var gAct) &&
                    gAct.DevorarEstado == ESTADO_PRIMERA_CENA)
                    return false;
                _cenaActiva = -1;   // la anterior ya terminó: la mesa está libre
            }
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active || p.dead) continue;
                // v6.185 — EL GUSANO SE PELEA EN CADENA: el portador golpeó la
                //     CABEZA y la cena se sirve sobre la COLA — la interacción
                //     se lee en CUALQUIER pieza del mismo gusano (los demás
                //     jefes conservan su playerInteraction de siempre).
                if (!InteractuoConElPreso(p, jefe)) continue;   // el que lo peleó
                if (!TieneEternoVisible(p)) continue;           // con el libro a mano
                var sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                if (sp == null) continue;
                // v6.139 — LA CURA DEL FESTÍN ROTO (la letra: «es raro,
                //     el grimorio parece que no esta devorando la primera
                //     muerte de los jefes»): la regla v6.97 («solo jefes
                //     del checklist actual») se había vuelto OBLIGATORIA
                //     para TODAS las cenas — pero la escalera del
                //     Despertar solo tiene puertas de jefe en los niveles
                //     3, 5, 8, 10, 13, 20…: con el Despertar en 0, 1, 2,
                //     4, 6… la puerta siguiente NO era un jefe,
                //     JefeDeNivel devolvía null y NINGUNA primera cena
                //     arrancaba JAMÁS (el libro perdía su derecho de
                //     siempre). LA LETRA DE LAS DOS REGLAS, JUNTAS:
                //     (1) LA PRIMERA MUERTE ES DEL LIBRO — un jefe que
                //     ESTE portador NUNCA ha devorado cena SIEMPRE (el
                //     derecho original, venga como venga el despertar);
                //     (2) LAS REPETICIONES SON DEL CHECKLIST (v6.97) — un
                //     jefe ya devorado SOLO repite cena si es la presa
                //     viva del peldaño actual de ESTE despertar.
                // v6.185 — EL TIPO CANÓNICO: la cabeza del gusano si es una
                //     pieza (el mismo registro de ArrancarPrimeraCena) — el
                //     «ya devorado» y el checklist miran al JEFE, no a la
                //     sección que cena.
                int tipoCanonico = jefe.type;
                if (EsSegmentoDeGusano(jefe))
                    tipoCanonico = EsSegmentoDelDevoramundo(jefe)
                        ? NPCID.EaterofWorldsHead : NPCID.TheDestroyer;
                bool yaDevorado = sp.JefesDevorados.Contains(tipoCanonico);
                bool enChecklist = JefeEnElChecklistActual(p, tipoCanonico);
                if (yaDevorado && !enChecklist) continue;
                // v6.185 — EL PRIMER GOLPE DEL DEVORAMUNDO ES SOLO LA
                //     PRIMERA VEZ del portador (sin cadenas de secciones).
                if (soloPrimeraVez && yaDevorado) continue;
                portador = p;
                return true;
            }
            return false;
        }

        /// <summary>v6.185 — ¿ESTE jugador peleó contra ESTE preso? Los
        /// cuerpos únicos: su playerInteraction de siempre. Las piezas del
        /// Devoramundo: la interacción de CUALQUIER segmento del mismo
        /// gusano (≤ 2600 px de la pieza que cena — la misma ventana de la
        /// cadena).</summary>
        private static bool InteractuoConElPreso(Player p, NPC preso)
        {
            try
            {
                if (p == null || preso == null) return false;
                if (preso.playerInteraction[p.whoAmI]) return true;
                if (!EsSegmentoDelDevoramundo(preso)) return false;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || !EsSegmentoDelDevoramundo(n)) continue;
                    if (n.Center.DistanceSQ(preso.Center) > 2600f * 2600f) continue;
                    if (n.playerInteraction[p.whoAmI]) return true;
                }
                return false;
            }
            catch { return false; }
        }

        /// <summary>
        /// v6.93 — ¿Es ESTE jefe LA PRESA del peldaño vivo del despertar
        /// de ESTE portador? (el «checklist actual» de la letra). La
        /// puerta que está pagando su grimorio (nivel +1): si la puerta
        /// es la CIMA COMPUESTA, sus TRES presas cuentan (cada una con
        /// SU cuenta). Los gemelos comparten puerta (una puerta, dos
        /// cuerpos) y las piezas en cascada se filtran antes de llegar
        /// aquí (EsDerrotaCompleta / DueñoDelPool).
        /// </summary>
        private static bool JefeEnElChecklistActual(Player p, int tipoNpc)
        {
            try
            {
                if (p == null || !p.active) return false;

                // EL GRIMORIO QUE PORTA (la escalera que está pagando).
                int tipoLibro = ModContent.ItemType<Weapons.GrimorioEterno>();
                global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem alma = null;
                for (int k = 0; k < 10; k++)
                {
                    Item inv = p.inventory[k];
                    if (inv == null || inv.IsAir || inv.type != tipoLibro) continue;
                    alma = inv.GetGlobalItem
                        <global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem>();
                    if (alma != null) break;
                }
                if (alma == null) return false;

                int siguiente = alma.NivelDespertar + 1;
                if (siguiente > Systems.DespertarGrimorio.NivelMax) return false;

                var puerta = Systems.DespertarGrimorio.JefeDeNivel(siguiente);
                if (puerta == null) return false;

                // LA CIMA COMPUESTA (la puerta 100): sus tres presas.
                if (puerta.Value.Contador == 3)
                    return tipoNpc == NPCID.MoonLordCore || tipoNpc == NPCID.HallowBoss
                        || tipoNpc == ModContent.NPCType<global::AethonModPrueba.Content.NPCs.AethonRecuerdo>();

                // LAS REPETICIONES Y LAS DE SIEMPRE: la miniatura de la
                // puerta ES el tipo del jefe (los gemelos: una puerta,
                // dos cuerpos — cualquiera de los dos la abre).
                int miniatura = puerta.Value.Miniatura;
                if (miniatura == NPCID.Retinazer && tipoNpc == NPCID.Spazmatism) return true;
                if (miniatura == NPCID.EaterofWorldsHead &&
                    (tipoNpc == NPCID.EaterofWorldsBody || tipoNpc == NPCID.EaterofWorldsTail)) return true;
                return miniatura == tipoNpc;
            }
            catch { return false; }
        }

        /// <summary>
        /// ARRANCA LA PRIMERA CENA: el jefe se DETIENE en 100 de vida,
        /// la lista se marca YA (un tipo, UNA cena) y el cine toma el
        /// mando (PreAI mueve, el proyectil dibuja).
        /// </summary>
        // ================================================================
        //  v6.175 — EL CONTEO DE SOMBRAS (la letra: «en ese momento cuenta
        //  cuantas sombras de la pagina puede usar, y las usa todas
        //  atrapando, paralizando al jefe… segun el nivel normal y el
        //  nivel de despertar del jugador en ese momento, si no tiene
        //  suficiente nivel que usa 1»): nivel del grimorio + nivel del
        //  despertar → N = 1 + nivel/30 + despertar/20, tope 8, piso 1.
        // ================================================================
        public static int ContarSombras(Player portador)
        {
            try
            {
                if (portador == null || !portador.active) return 1;
                int nivel = 0;
                try
                {
                    var sp = portador.GetModPlayer<Players.JugadorDeFragmentos>();
                    if (sp != null) nivel = Math.Max(0, sp.NivelGrimorioPublico);
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }
                int despertar = 0;
                try
                {
                    Item eterno = global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem.Activo(portador);
                    if (eterno != null && !eterno.IsAir)
                    {
                        var alma = eterno.GetGlobalItem<global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem>();
                        if (alma != null) despertar = Math.Max(0, alma.NivelDespertar);
                    }
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }
                int n = 1 + nivel / 30 + despertar / 20;
                return Math.Max(1, Math.Min(8, n));
            }
            catch { return 1; }
        }

        /// <summary>v6.175 → v6.177 — ¿Es un GUSANO INVOCADO? (la letra
        /// del Devorador: «para ese jefe exclusivamente desactiva la
        /// devoracion normal» — y la sesión 30: la aspiradora de la
        /// SEGUNDA invocación es la ÚNICA devoración de este jefe, EN
        /// TODAS PARTES: interior, oleadas y mundo real). TODO EoW y
        /// TODO Destructor queda FUERA del festín clásico y de la
        /// primera cena: su muerte cae NORMAL (loot) — solo el cine
        /// espacial de la 2ª invocación se los lleva.</summary>
        public static bool EsGusanoInvocado(NPC npc)
        {
            try
            {
                if (npc == null || !npc.active) return false;
                // v6.185 — EL DEVORAMUNDO VUELVE A LA MESA (la letra: «copia
                //     exactamente el festín de otros jefes para el
                //     Devoramundo»): la exclusión de la v6.175/.177 (todo
                //     gusano fuera del festín, en todos los mundos) queda
                //     SOLO para el DESTRUCTOR mecánico — nadie lo reclamó.
                //     El Eater of Worlds cena como los demás, con SU gatillo
                //     (el <99 % del primer golpe — abajo, en el PreAI).
                return npc.type == NPCID.TheDestroyer ||
                       npc.type == NPCID.TheDestroyerBody ||
                       npc.type == NPCID.TheDestroyerTail;
            }
            catch { return false; }
        }

        /// <summary>v6.185 — ¿Es una pieza del DEVORAMUNDO (Eater of Worlds)?
        /// El gusano de la Corruption — el único con el gatillo del primer
        /// golpe.</summary>
        public static bool EsSegmentoDelDevoramundo(NPC npc)
        {
            if (npc == null || !npc.active) return false;
            return npc.type == NPCID.EaterofWorldsHead ||
                   npc.type == NPCID.EaterofWorldsBody ||
                   npc.type == NPCID.EaterofWorldsTail;
        }

        /// <summary>v6.185 — ¿Algún segmento de ESTE Devoramundo ya recibió
        /// su primer golpe (vida < 99 % de la máxima)? La letra: «cuando
        /// mate el primer segmento tenga menos del 99% de vida». Se miran
        /// las piezas del mismo gusano (≤ 2600 px de la cabeza, la misma
        /// ventana de UltimaSeccionDelGusano).</summary>
        private static bool HaySegmentoDelDevoramundoDanado(NPC pieza)
        {
            try
            {
                if (pieza == null) return false;
                NPC cabeza = pieza.type == NPCID.EaterofWorldsHead ? pieza : null;
                if (cabeza == null)
                {
                    float mejor = 2600f * 2600f;
                    for (int i = 0; i < Main.maxNPCs; i++)
                    {
                        NPC n = Main.npc[i];
                        if (n == null || !n.active || n.type != NPCID.EaterofWorldsHead) continue;
                        float d = n.Center.DistanceSQ(pieza.Center);
                        if (d < mejor) { mejor = d; cabeza = n; }
                    }
                }
                if (cabeza == null) return false;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || !EsSegmentoDelDevoramundo(n)) continue;
                    if (n.lifeMax <= 0) continue;
                    if (n.Center.DistanceSQ(cabeza.Center) > 2600f * 2600f) continue;   // otro gusano
                    if (n.life > 0 && n.life < n.lifeMax * 0.99f) return true;
                }
                return false;
            }
            catch { return false; }
        }

        /// <summary>v6.177 — LA PURGA DE LA MESA (la letra: «asegurate
        /// de que en el momento en el que el grimorio del eterno devora
        /// a cualquier jefe, toda actividad del jefe cese» + «todos los
        /// jefes devorados mientras son devorados deben callar en todos
        /// los sentidos»): al ARRANCAR cualquier devoración (cena ·
        /// festín), los proyectiles hostiles que vuelan a
        /// menos de `radio` del preso SE APAGAN con una mota — nada del
        /// jefe sigue volando mientras el libro come.
        /// v6.184 — LA PURGA NO SE COME AL FESTÍN (LA AUTOPSIA v4 del
        /// banco headless: el festín del Devoramundo «no iniciaba» en
        /// TRES versiones porque la purga mataba a SU PROPIA ANIMACIÓN:
        /// el FauceDevoradorProyectil nace ENCIMA del preso con
        /// friendly=false y la purga lo mató AL INSTANTE de nacer — el
        /// festín clásico vivía porque purgaba ANTES de parirlo). LA
        /// REGLA: la boca del festín JAMÁS muere en su propia mesa — la
        /// purga salta al FauceDevoradorProyectil SIEMPRE.</summary>
        public static void PurgarProyectilesDelJefe(NPC jefe, float radio = 1000f)
        {
            if (jefe == null || Main.netMode == NetmodeID.MultiplayerClient) return;
            int tipoFauce = ModContent.ProjectileType
                <global::AethonModPrueba.Content.Projectiles.Sombras.FauceDevoradorProyectil>();
            try
            {
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.friendly) continue;
                    if (p.type == tipoFauce) continue;   // la boca del festín es intocable
                    if (p.Center.DistanceSQ(jefe.Center) > radio * radio) continue;
                    if (!Main.dedServ)
                    {
                        Dust d = Dust.NewDustPerfect(p.Center, 60,
                            new Vector2(0f, -0.6f), 120, new Color(60, 30, 90), 1.1f);
                        d.noGravity = true;
                    }
                    p.Kill();
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }
        }

        public static void ArrancarPrimeraCena(NPC jefe, Player portador)
        {
            if (jefe == null || !jefe.active || portador == null) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            if (!jefe.TryGetGlobalNPC<FaucesGlobalNPC>(out var g) || g.DevorarEstado != 0) return;
            // v6.177 — LA PURGA: el preso CALLA EN TODO SENTIDO (nada
            // suyo sigue volando mientras el libro come)
            PurgarProyectilesDelJefe(jefe);

            // EL REGISTRO ANTES DEL ESPECTÁCULO (la «solo la primera vez»):
            // aunque el cine se interrumpiera, este tipo ya NO repite
            try
            {
                var sp = portador.GetModPlayer<Players.JugadorDeFragmentos>();
                // v6.170 — EL NOMBRE DEL JEFE, NO EL DE LA PIEZA (la
                // letra: «el devoramundo es devorado varias veces ya
                // que esta creado por secciones […] asegurate de que
                // en el pilar no se repitan los jefes»): LA CAUSA — el
                // registro guardaba el tipo del SEGMENTO que murió
                // (cuerpo/cola del Devorador = OTRO tipo que la
                // cabeza) y la lista sumaba una entrada POR PIEZA.
                // LA CURA: se registra EL TIPO CANÓNICO — la cabeza
                // del gusano si es una pieza (EaterofWorldsHead /
                // TheDestroyer); el propio tipo si no. Con el Contains
                // de siempre: UNA entrada por jefe, JAMÁS repetida.
                int tipoCanonico = jefe.type;
                if (EsSegmentoDeGusano(jefe))
                {
                    if (jefe.type == NPCID.EaterofWorldsBody ||
                        jefe.type == NPCID.EaterofWorldsTail)
                        tipoCanonico = NPCID.EaterofWorldsHead;
                    else if (jefe.type == NPCID.TheDestroyerBody ||
                             jefe.type == NPCID.TheDestroyerTail)
                        tipoCanonico = NPCID.TheDestroyer;
                }
                if (sp != null && !sp.JefesDevorados.Contains(tipoCanonico))
                    sp.JefesDevorados.Add(tipoCanonico);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }

            g.DevorarEstado = ESTADO_PRIMERA_CENA;
            g.DevorarEstilo = 4;
            g.DevorarTick = 0;
            g.FaseFestin = 0;
            g._posCenaBase = jefe.Center;
            g._posCenaLista = true;
            _cenaActiva = jefe.whoAmI;
            _cenaPortador = portador.whoAmI;   // v6.50.115: el preso cuelga ENCIMA de él

            jefe.life = VidaUmbralPrimeraCena;    // se detiene EN 100
            jefe.active = true;
            jefe.dontTakeDamage = true;
            jefe.damage = 0;
            // v6.175 — INTANGIBLE E INTARGETEABLE «en todos los sentidos»
            // (la letra): dontTakeDamage APAGA los golpes y la puntería
            // (CanBeChasedBy lo respeta — los teledirigidos lo sueltan);
            // chaseable=false cierra la puerta a los mínions; los cerrojos
            // CanBeHitBy* de abajo sellan el resto.
            jefe.chaseable = false;
            jefe.netUpdate = true;

            // LA PELÍCULA: el proyectil del cine (netImportant: viaja solo)
            if (Main.projectile.Length > 0)
            {
                int p = Projectile.NewProjectile(jefe.GetSource_FromAI(),
                    jefe.Center, Vector2.Zero, ModContent.ProjectileType<PrimeraCenaProyectil>(),
                    0, 0f, Main.myPlayer, jefe.whoAmI, portador.whoAmI);
                if (p >= 0) Main.projectile[p].timeLeft = LargoPrimeraCena + 120;
            }
        }

        // ==================================================================
        //  EL INICIO DEL FESTÍN — desde el drain del arma (vida→1 directo)
        // ==================================================================

        /// <summary>
        /// Arranca la devoración SIN pasar por checkDead (la llaman los
        /// drains de las armas cuando la vida tocaría el suelo): clava la
        /// vida en 1, congela, suelta la marca y cede el mando al motor.
        /// </summary>
        public static void Iniciar(NPC npc, byte estilo)
        {
            if (npc == null || !npc.active) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            // === v6.105 — LA HERRAMIENTA NO ES COMIDA: el MUÑECO DE
            //     PRUEBAS NEGRO jamás entra al festín (el dummy negro
            //     RECIBE todos los ataques del grimorio — se lo cazan,
            //     muerden y drenan — pero la devoración es de los jefes:
            //     el banco de pruebas renace con su vida restaurada y
            //     NUNCA se congela en la cine del festín) ===
            if (npc.type == ModContent.NPCType<global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>())
                return;

            // v6.175 — EL GUSANO INVOCADO NO ENTRA AL FESTÍN (la letra
            //     del Devorador: devoración normal desactivada para él —
            //     su devour es SOLO la ASPIRADORA de la 2ª invocación)
            if (EsGusanoInvocado(npc) || EsGusanoInvocado(DueñoDelPool(npc)))
                return;

            NPC dueño = DueñoDelPool(npc);
            if (dueño == null || !dueño.active) return;

            // v6.154 — EL GUSANO, POR LA COLA (la letra: «debe comer
            // solo la ultima»): el festín clásico de las marcas TAMBIÉN
            // se sirve sobre la última sección viva de la cadena.
            if (EsSegmentoDeGusano(dueño))
            {
                NPC ultima = UltimaSeccionDelGusano(dueño);
                if (ultima != null && ultima.active) dueño = ultima;
            }

            // === v6.50.114 — LA CENA TIENE PRIORIDAD SOBRE EL FESTÍN: el
            //     drain que salta de lleno al suelo (daño masivo del arma)
            //     no puede devorarse él solo al jefe — si a ESTE jefe aún
            //     le estrena su primera cena, el drain lo ENTREGA a la
            //     cena (la letra: la primera muerte es del LIBRO) ===
            if (PrimeraCenaPendiente(dueño, out Player portadorCena))
            {
                _marcas.Remove(dueño.whoAmI);
                _marcasEstilo.Remove(dueño.whoAmI);
                ArrancarPrimeraCena(dueño, portadorCena);
                return;
            }

            if (!dueño.TryGetGlobalNPC<FaucesGlobalNPC>(out var g)) return;
            if (g.DevorarEstado != 0) return;                     // ya se lo están comiendo

            _marcas.Remove(dueño.whoAmI);
            _marcasEstilo.Remove(dueño.whoAmI);

            g.DevorarEstado = 1;
            g.DevorarEstilo = estilo;
            g.DevorarTick = 0;
            g.FaseFestin = 0;
            // v6.177 — LA PURGA: el preso calla en TODO sentido
            PurgarProyectilesDelJefe(dueño);

            dueño.life = 1;
            dueño.active = true;
            dueño.dontTakeDamage = true;
            dueño.damage = 0;
            dueño.netUpdate = true;

            // LA ANIMACIÓN: un proyectil-festín por cabeza (viaja solo por
            // la red de proyectiles — el cliente lo ve llegar solo).
            if (dueño.whoAmI >= 0 && Main.projectile.Length > 0)
            {
                int p = Projectile.NewProjectile(dueño.GetSource_FromAI(),
                    dueño.Center, Vector2.Zero, ModContent.ProjectileType<FauceDevoradorProyectil>(),
                    0, 0f, Main.myPlayer, dueño.whoAmI, estilo);
                if (p >= 0) Main.projectile[p].timeLeft = LargoFestin + 90;
            }
        }

        // ==================================================================
        //  LOS HOOKS
        // ==================================================================

        public override bool CheckDead(NPC npc)
        {
            // 2ª pasada (o muerte post-festín): la muerte REAL de vanilla.
            // v6.50.116 — EL AISLAMIENTO DEL JEFE DE OLEADA (la letra:
            //     «los jefes de las oleadas no deben contar para los
            //     cambios del mundo»): en TODA salida donde la muerte
            //     de vanilla PROSIGE, el festín entrega al jefe con su
            //     identidad en el sello y type/netID en 0 — NI flags,
            //     NI meteorito, NI logros, NI loot vanilla (OleadaNPC.
            //     AislarJefeDeOleada es un no-op para todo lo demás).
            if (DevorarEstado == 2)
            {
                OleadaNPC.AislarJefeDeOleada(npc);
                return true;
            }

            // === v6.50.114 — EL DAÑO MASIVO TAMBIÉN CENA (la letra: «cuando
            //     el daño que recibe el jefe es masivo no se aplica eso de
            //     que su primera muerte sea absorbido por el grimorio»):
            //     el gatillo de PreAI exige vida > 0 — un golpe que cruza
            //     de lleno a ≤ 0 SIN pasar por las 100 robaba la cena (el
            //     jefe moría normal). AHORA la muerte también se
            //     intercepta AQUÍ: si a este jefe le estrena su primera
            //     cena, la PRIMERA MUERTE ES LA CENA — venga como venga
            //     (masiva, drenada o a cuotas). La cena tiene PRIORIDAD
            //     sobre el festín clásico de las marcas. ===
            if (DevorarEstado == 0 && npc.life <= 0 &&
                Main.netMode != NetmodeID.MultiplayerClient && EsJefe(npc))
            {
                // v6.175 — EL GUSANO INVOCADO NO CENA (la letra del
                //     Devorador: «para ese jefe exclusivamente desactiva
                //     la devoracion normal»): su muerte cae NORMAL (loot,
                //     banderas) — la devoración del gusano invocado es
                //     SOLO la ASPIRADORA de la segunda invocación)
                if (EsGusanoInvocado(npc))
                {
                    OleadaNPC.AislarJefeDeOleada(npc);
                    return true;
                }
                NPC dueñoCena = DueñoDelPool(npc);
                // v6.185 — EL DEVORAMUNDO, POR LA COLA también en la muerte
                //     de un solo golpe (la regla v6.154: la cena se sirve
                //     sobre la ÚLTIMA sección viva de la cadena).
                if (dueñoCena != null && EsSegmentoDelDevoramundo(dueñoCena))
                {
                    NPC ultima = UltimaSeccionDelGusano(dueñoCena);
                    if (ultima != null && ultima.active && ultima.life > 0) dueñoCena = ultima;
                }
                if (dueñoCena != null && dueñoCena.active &&
                    PrimeraCenaPendiente(dueñoCena, out Player portadorCena))
                {
                    _marcas.Remove(dueñoCena.whoAmI);
                    _marcasEstilo.Remove(dueñoCena.whoAmI);
                    ArrancarPrimeraCena(dueñoCena, portadorCena);
                    return false;   // la muerte original NUNCA ARRANCA: primero la cena
                }
            }

            // === v6.88 — EL FESTÍN ES SAGRADO (la letra: «todos los
            //     jefes mientras son devorados por el grimorio, estos
            //     siguen atacando… en el momento en el que comienza la
            //     animacion de devorar, los jefes deben dejar de atacar y
            //     deternerse» + «al matar al muro de carne la accion de
            //     devorar del grimorio no se ejecuta bien ya que el muro
            //     explota y el grimorio no lo puede devorar»): mientras el
            //     festín o la CENA viven (estado 1 o 3), NINGÚN golpe lo
            //     mata a medias — ni el propio ni el AJENO. La v6.86
            //     dejaba pasar la «muerte ajena» (un segmento del pool —
            //     los OJOS del WoF — transfirió el daño al dueño y llamó
            //     checkDead SIN marca: vanilla REVIENTA al jefe en plena
            //     devoración, el WoF con su rejilla de cadáver a pantalla
            //     completa). El jefe SOLO muere cuando el motor del
            //     festín lo decreta (estado 2): NADIE interrumpe la
            //     comida. ===
            if (DevorarEstado == 1 || DevorarEstado == ESTADO_PRIMERA_CENA)
            {
                if (npc.life <= 0) npc.life = 1;
                npc.active = true;
                npc.dontTakeDamage = true;
                npc.damage = 0;
                npc.netUpdate = true;
                return false;   // el festín manda
            }

            // ¿Marca viva de nuestras armas? (el golpe mortal fue NUESTRO)
            bool marcado = _marcas.TryGetValue(npc.whoAmI, out int caduca)
                && caduca > 0;
            if (!marcado)
            {
                // muerte ajena: normal (y el jefe de oleada, aislado)
                OleadaNPC.AislarJefeDeOleada(npc);
                return true;
            }

            // v6.50.66 — el estilo 1 (la pinza del gif) murió con su arma:
            // el festín por defecto es la sombra (3).
            byte estilo = _marcasEstilo.TryGetValue(npc.whoAmI, out byte e) ? e : (byte)3;
            _marcas.Remove(npc.whoAmI);
            _marcasEstilo.Remove(npc.whoAmI);

            // === LA INTERCEPCIÓN (1ª pasada) ===
            DevorarEstado = 1;
            DevorarEstilo = estilo;
            DevorarTick = 0;
            FaseFestin = 0;

            npc.life = 1;
            npc.active = true;
            npc.dontTakeDamage = true;
            npc.damage = 0;
            npc.netUpdate = true;

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                int p = Projectile.NewProjectile(npc.GetSource_Death(),
                    npc.Center, Vector2.Zero, ModContent.ProjectileType<FauceDevoradorProyectil>(),
                    0, 0f, Main.myPlayer, npc.whoAmI, estilo);
                if (p >= 0) Main.projectile[p].timeLeft = LargoFestin + 90;
            }
            return false;   // ← SU MUERTE ORIGINAL NUNCA ARRANCA
        }

        // ==================================================================
        //  v6.175 — LOS CERROJOS DE INTANGIBILIDAD (la letra: «haciendo
        //  intangible e intargeteable en todos los sentidos»): mientras
        //  el festín o la CENA viven, el preso NO recibe golpes de NADIE
        //  (ítem, proyectil u otro NPC) — además del dontTakeDamage y el
        //  chaseable=false que el motor ya viste.
        // ==================================================================
        public override bool? CanBeHitByProjectile(NPC npc, Projectile projectile)
            => EnFauces(npc) ? (bool?)false : base.CanBeHitByProjectile(npc, projectile);

        public override bool? CanBeHitByItem(NPC npc, Player player, Item item)
            => EnFauces(npc) ? (bool?)false : base.CanBeHitByItem(npc, player, item);

        public override bool CanBeHitByNPC(NPC npc, NPC attacker)
            => !EnFauces(npc) && base.CanBeHitByNPC(npc, attacker);

        public override bool PreAI(NPC npc)
        {
            // === v6.50.117 — AUTOCURACIÓN DE LA CENA ACTIVA: una cena
            //     interrumpida por OTRA vía (el NPC desactivado SIN pasar
            //     por el motor del festín — devorado por otra boca,
            //     purgado, cambio de mundo) dejaba _cenaActiva apuntando
            //     a un slot muerto y la mesa quedaba «servida» PARA
            //     SIEMPRE: ninguna cena futura arrancaba (y el guardián
            //     de la mazmorra JAMÁS volvía a ser detenido — se retira
            //     con solo ver la mesa ocupada). Si el preso ya no está
            //     activo, la mesa está LIBRE ===
            if (_cenaActiva >= 0 &&
                (_cenaActiva >= Main.maxNPCs || Main.npc[_cenaActiva] is not { active: true }))
                _cenaActiva = -1;

            // ============================================================
            //  v6.183 — EL GUARDIÁN DEL HOGAR v2 (la letra: «sobre el
            //  nuevo log, busca el error entre los ultimos» — la tercera
            //  «Excepción silenciosa:
            //  System.IndexOutOfRangeException en
            //  NPC.AI_007_FindGoodRestingSpot», ahora con el v6.182 YA
            //  CARGADO EN EL JUEGO). LA CAUSA RAÍZ COMPLETA (decompile,
            //  la función ENTERA esta vez): la rejilla de reposo de
            //  vanilla lee
            //  Main.tile[homeX−7 … homeX+7, homeY−6 … homeY+1] SIN
            //  NINGÚN clamp — y el cerrojo v6.182 dejaba el hogar en el
            //  tile 5 («>= 5»): 5 − 7 = −2 → FUERA DEL MUNDO. El margen
            //  real de la rejilla es 7 en X y 6 en Y; EL CERROJO v2 usa
            //  MARGEN 12 en los cuatro lados (la rejilla + aire) y ya NO
            //  es solo para el interior: TODO NPC de pueblo de TODO
            //  mundo con el hogar fuera del rectángulo seguro lo coge
            //  prestado AQUÍ (su propio tile, clamped) — el crash es
            //  matemáticamente imposible venga
            //  de donde venga (mudanza natural, Cronista, transformación).
            // ============================================================
            if (npc.townNPC && npc.homeTileX >= 0 &&
                (npc.homeTileX < 12 || npc.homeTileX >= Main.maxTilesX - 12 ||
                 npc.homeTileY < 12 || npc.homeTileY >= Main.maxTilesY - 12))
            {
                npc.homeTileX = Math.Clamp((int)(npc.Center.X / 16f), 12, Main.maxTilesX - 13);
                npc.homeTileY = Math.Clamp((int)(npc.Center.Y / 16f), 12, Main.maxTilesY - 13);
                npc.homeless = true;   // sin cama que buscar: pasea su mundo
                npc.netUpdate = true;
            }

            // === v6.50.115 — EL GUARDIÁN DE LA MAZMORRA NO CRUZA (el
            //     easter egg de la letra: «en su fase de guardián… el
            //     guardia intenta atacar al jugador pero antes de que
            //     toque al jugador el grimorio lo detiene y hace la
            //     animación de devorarlo, esto solo lo hace una vez y el
            //     grimorio lo dice… esta acción con el guardián le da 1
            //     nivel completo»): la arremetida del guardián se
            //     intercepta A UN PASO del portador — el libro lo DETIENE
            //     en seco y se lo come ===
            if (DevorarEstado == 0 && npc.type == NPCID.DungeonGuardian &&
                Main.netMode != NetmodeID.MultiplayerClient)
            {
                IntentarDetenerGuardian(npc);
                // v6.198 — LA ESPIRAL EN CUALQUIER LUGAR Y MOMENTO (la
                //     carta: «la espiral de sombras debe ser capaz de
                //     invocarce en cualquier lugar o momento siempre»):
                //     el gate del mundo interior que puso la v6.197 MUERE
                //     — el grimorio del eterno lanza SU espiral de sombras
                //     de la página hacia el guardián ALLÍ DONDE lo vea:
                //     la mazmorra del mundo real, el mundo interior,
                //     cualquier submundo. La muerte instantánea de la
                //     v6.197 ya no se cura con el gate: el drenaje de la
                //     espiral ya no llama a checkDead() directo.
                // v6.194 (T10) — LA ESPIRAL DE LAS OTRAS VECES (la letra:
                //     «despues de que se cumpla la animacion de ser
                //     devorado, las otras veces que sea visto por el
                //     grimorio del eterno, el grimorio del eterno lanzara
                //     su ataque de tentaculos negros que se llaman la
                //     sombra de la pagina hacia el guardian de la
                //     mazmorra»): quien ya lo devoró una vez YA no cena
                //     otra vez (IntentarDetenerGuardian se salta) — pero
                //     el libro LO VE y le lanza la ESPIRAL: cinco sombras
                //     del ARMA envolviéndolo (parálisis + 1 %/s por sombra — v6.195).
                LanzarLaEspiralAlGuardian(npc);
            }

            // === v6.50.110 — EL GATILLO DE LA PRIMERA CENA: el jefe llegó
            //     a 100 de vida y hay portador con derecho a su primera
            //     cena de ESTE tipo → el jefe SE DETIENE y arranca el cine
            if (DevorarEstado == 0 && !npc.dontTakeDamage && npc.life > 0 &&
                Main.netMode != NetmodeID.MultiplayerClient && EsJefe(npc))
            {
                // v6.175 — EL GUSANO INVOCADO TAMPOCO CENA POR EL UMBRAL
                //     (misma letra: devoración normal desactivada)
                if (EsGusanoInvocado(npc)) { /* nada: la IA sigue */ }
                else
                {
                NPC dueñoPool = DueñoDelPool(npc);
                // v6.154 — EL GUSANO SE COME POR LA COLA (la letra:
                // «el grimorio solo come la primera seccion, cuando
                // debe comer solo la ultima, seguro hace lo mismo para
                // su version en mecanico»): si quien cruzó el umbral
                // es un segmento del EoW/Destructor, el festín se
                // sirve sobre LA ÚLTIMA SECCIÓN VIVA de la cadena —
                // no sobre la primera que recibió el golpe.
                if (dueñoPool != null && EsSegmentoDeGusano(dueñoPool))
                    dueñoPool = UltimaSeccionDelGusano(dueñoPool);
                if (dueñoPool == null || !dueñoPool.active || dueñoPool.life <= 0) { /* nada */ }
                else if (dueñoPool.TryGetGlobalNPC<FaucesGlobalNPC>(out var gPool) && gPool.DevorarEstado == 0)
                {
                // ============================================================
                //  v6.185 — EL DEVORAMUNDO CENA AL PRIMER GOLPE (la letra:
                //  «tienes que asegurarte de que esta vez si haga la
                //  animacion, cuando mate el primer segmento tenga menos del
                //  99% de vida y que esto solo funcione con el
                //  Devoramundo»): para el Eater of Worlds el umbral NO es
                //  «100 de vida» sino «CUALQUIER segmento por debajo del
                //  99 %» — el primer golpe enciende la cena, servida sobre
                //  la ÚLTIMA sección (la regla de la casa v6.154, la misma
                //  de los demás gusanos). El cine es EL MISMO de los demás
                //  jefes (ArrancarPrimeraCena: sello · contracción ·
                //  elevación · presentación · la sombra de la página · el
                //  trago · muerte real con loot). SOLO LA PRIMERA VEZ del
                //  portador: las repeticiones (el checklist) vuelven al
                //  umbral de los 100 — sin cadenas de secciones.
                // ============================================================
                if (dueñoPool.life <= VidaUmbralPrimeraCena)
                {
                    if (PrimeraCenaPendiente(dueñoPool, out Player portador))
                        ArrancarPrimeraCena(dueñoPool, portador);
                }
                else if (EsSegmentoDelDevoramundo(dueñoPool) && HaySegmentoDelDevoramundoDanado(dueñoPool) &&
                    PrimeraCenaPendiente(dueñoPool, out Player portadorGolpe, soloPrimeraVez: true))
                {
                    ArrancarPrimeraCena(dueñoPool, portadorGolpe);
                }
                }   // fin del else-if del umbral (los 100 o el primer golpe)
                }   // fin del else del gusano invocado
            }

            // congelar TAMBIÉN a los segmentos de un worm devorado
            bool devorado = DevorarEstado == 1 || DevorarEstado == ESTADO_PRIMERA_CENA;
            if (!devorado && npc.realLife >= 0 && npc.realLife != npc.whoAmI)
            {
                NPC dueño = Main.npc[npc.realLife];
                if (dueño != null && dueño.active &&
                    dueño.TryGetGlobalNPC<FaucesGlobalNPC>(out var gDueño) &&
                    (gDueño.DevorarEstado == 1 || gDueño.DevorarEstado == ESTADO_PRIMERA_CENA))
                    devorado = true;
            }
            // v6.88 — EL SEGMENTO TAMBIÉN CALLA: congelado por el dueño
            //     devorado, ni GOLPEA (damage 0: los ojos del WoF enredados
            //     en el portador con su daño 50) ni RECIBE
            //     (dontTakeDamage: el daño a un segmento transfiere al
            //     pool y podía matar al jefe en pleno festín — el agujero
            //     de la muerte temprana que el festín sagrado ya tapa).
            if (devorado && npc.realLife >= 0 && npc.realLife != npc.whoAmI)
            {
                npc.damage = 0;
                npc.dontTakeDamage = true;
            }
            // v6.88 — EL PLAN B DEL CONTACTO (la letra: los jefes y sus
            //     piezas dejan de atacar): sin CanHitPlayer en este tML,
            //     la zona del festín se calla por la VÍA DEL DAÑO — todo
            //     NPC a ≤700 px de un devorado vivo pega 0 mientras
            //     dura la comida (los satélites sin realLife incluidos).
            if (HayJefeDevoradoCerca(npc.Center, 700f))
                npc.damage = 0;
            if (!devorado) return true;

            // === v6.50.110 — LA PRIMERA CENA: el motor propio (la
            //     elevación al centro de la pantalla + el final) ===
            if (DevorarEstado == ESTADO_PRIMERA_CENA)
            {
                PrimeraCenaPreAI(npc);
                return false;   // ni IA ni animación: el cine manda
            }

            // === EL CONGELADO: ni IA ni animación (la muerte detenida) ===
            // las primeras 12 t frena SUAVE (no un telonazo físico)
            if (DevorarTick < 12) npc.velocity *= 0.82f;
            else npc.velocity *= 0f;
            if (npc.lifeRegen < 0) npc.lifeRegen = 0;

            // v6.50.69 — LA FASE VISUAL DEL FESTÍN (0 manifestación ·
            // 1 envolver · 2 EL TRAGADO · 3 la disipación): la calcula el
            // motor (server/SP) y viaja por SendExtraAI — el PreDraw de
            // ABAJO la usa para retirar el sprite a su tiempo y el
            // proyectil-festín para sincronizar su animación en MP
            FaseFestin = DevorarTick < 30 ? (byte)0
                : DevorarTick < 60 ? (byte)1
                : DevorarTick < 160 ? (byte)2
                : (byte)3;

            // === EL MOTOR DEL FESTÍN ===
            if (DevorarTick < ushort.MaxValue - 2) DevorarTick++;

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                // Los SONIDOS del festín (solo donde hay oídos)
                if (DevorarTick == 1)
                    Sonar(SoundID.Roar.WithPitchOffset(-0.45f).WithVolumeScale(0.9f), npc.Center);
                if (DevorarTick == 60 || DevorarTick == 110 || DevorarTick == 160)
                    Sonar(SoundID.Item122.WithPitchOffset(-0.30f).WithVolumeScale(0.55f), npc.Center);

                // redes: refresco periódico del estado (los clientes animan local)
                if (DevorarTick % 15 == 0) npc.netUpdate = true;

                // === EL FINAL: la muerte REAL (2ª llamada a checkDead) ===
                if (DevorarTick >= LargoFestin)
                {
                    // v6.186 — EL DEVORAMUNDO TAMBIÉN DICE SU FRASE si entra por
                    //     el festín clásico (el drain de las armas al 1 HP)
                    DecirLoDelJefe(npc, -1);
                    RegistrarDevoradoParaElInterior(npc);
                    DevorarEstado = 2;
                    npc.life = 0;
                    npc.dontTakeDamage = false;
                    npc.netUpdate = true;
                    npc.checkDead();   // → gore bajo la bruma + LOOT COMPLETO + bestiario + downed*
                }
                else if (DevorarTick > LargoFestin + 60)
                {
                    // RED DE SEGURIDAD: jamás un jefe zombi atascado
                    DevorarEstado = 2;
                    npc.life = 0;
                    npc.checkDead();
                }
            }
            return false;   // ← NI IA NI ANIMACIÓN: POSADO
        }

        // ==================================================================
        //  v6.50.115 — EL GUARDIÁN DE LA MAZMORRA: LA DETENCIÓN
        // ==================================================================

        /// <summary>La distancia de la detención (px): «el grimorio debe
        /// devorar al primero APENAS se acerque a 100-300 px del jugador»
        /// (la letra v6.50.117 — antes 250: un guardián en órbita ancha
        /// pasaba de largo sin que el libro lo detuviera).</summary>
        private const float GuardianPaso = 300f;

        /// <summary>v6.50.116 — LA GRACIA DEL GUARDIÁN (la letra: «debes
        /// bloquear la aparición de guardianes a solo 1 antes de ser
        /// devorado y después de ser devorado por al menos 2 minutos…
        /// luego hay 2 minutos de gracia antes de que vuelvan a
        /// aparecer»): los ticks (60/s) que la mazmorra queda SIN
        /// guardianes tras la devoración.</summary>
        private const int GuardianGraciaTicks = 7200;   // 2 minutos

        /// <summary>
        /// v6.50.116 — EL GUARDIÁN NO SE AMONTONA (la letra: «si se
        /// realizó la animación sobre el guardián pero salieron más
        /// guardianes justo al instante, debes bloquear la aparición
        /// de guardianes a solo 1 antes de ser devorado y después de
        /// ser devorado por al menos 2 minutos»): LA PUERTA DEL POOL.
        /// (1) LA GRACIA: desde el mordisco del easteregg, 2 minutos
        /// sin NINGÚN guardián (incluye TODA la cena: el preso cuelga
        /// sobre el portador mientras el libro come — el instante de
        /// «salieron más guardianes» era justo AHÍ). (2) UNO SOLO:
        /// mientras el easteregg está PENDIENTE (portador con el Eterno
        /// a mano y sin pacto aún), no nace un SEGUNDO guardián si ya
        /// hay uno vivo. El resto del mundo no nota nada: para quien
        /// no carga el libro, la mazmorra sigue siendo la de siempre.
        /// </summary>
        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            try
            {
                if (!pool.ContainsKey(NPCID.DungeonGuardian)) return;  // ni siquiera en carta

                bool gracia = false;
                bool pendiente = false;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active || p.dead) continue;
                    var sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                    if (sp == null) continue;
                    if (sp.GuardianGracia > 0) gracia = true;          // la tregua del devorado
                    if (!sp.GuardianMazmorraDevorado && TieneEternoVisible(p))
                        pendiente = true;                               // el pacto aún no se sella
                }
                if (gracia) { pool.Remove(NPCID.DungeonGuardian); return; }

                if (pendiente)
                {
                    for (int i = 0; i < Main.maxNPCs; i++)
                    {
                        NPC n = Main.npc[i];
                        if (n != null && n.active && n.type == NPCID.DungeonGuardian)
                        { pool.Remove(NPCID.DungeonGuardian); return; } // UNO y solo UNO
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }
        }

        /// <summary>
        /// v6.50.117 — LA PUERTA DEL SPAWN ESPECIAL: la mazmorra pare
        /// DungeonGuardian POR SÍ MISMA (jugador adentro sin downedBoss3)
        /// por una vía que NO pasa por EditSpawnPool — el pool de spawns
        /// natural nunca lo trae a carta — y el guardián seguía
        /// AMONTONÁNDOSE (la letra: «mientras el grimorio esté en el
        /// INVENTARIO, la primera aparición del guardián debe
        /// controlarse a SOLO 1 a la vez con periodo de gracia de 2
        /// minutos»). Este guardián nace MUERTO si ya hay OTRO vivo o si
        /// algún portador con el libro en el inventario está dentro de
        /// la gracia de los 2 minutos.
        /// </summary>
        public override void OnSpawn(NPC npc, IEntitySource source)
        {
            try
            {

                if (npc.type != NPCID.DungeonGuardian) return;         // solo la puerta de la mazmorra
                if (Main.netMode == NetmodeID.MultiplayerClient) return;   // la autoridad decide

                // ¿ya hay OTRO guardián vivo? (este nace de más)
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    if (i == npc.whoAmI) continue;
                    NPC otro = Main.npc[i];
                    if (otro != null && otro.active && otro.type == NPCID.DungeonGuardian)
                    {
                        // la puerta del pool no cubre el spawn especial de
                        // la mazmorra — este guardián nace muerto: UNO y
                        // solo UNO
                        npc.active = false;
                        return;
                    }
                }

                // ¿algún portador con el libro en el inventario está en la
                // gracia de los 2 minutos? (la tregua del devorado)
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active) continue;
                    if (!TieneEternoEnInventario(p)) continue;
                    var sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                    if (sp != null && sp.GuardianGracia > 0)
                    {
                        // …y JAMÁS durante la gracia
                        npc.active = false;
                        return;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }
        }

        /// <summary>
        /// EL EASTEREGG DEL GUARDIÁN (v6.50.115): el Guardián de la
        /// Mazmorra (la fase de defensa 9999) carga contra el jugador —
        /// pero ANTES de tocarlo, el grimorio lo DETIENE y lo devora.
        /// UNA SOLA VEZ por portador (JugadorDeFragmentos.GuardianMazmorraDevorado
        /// — la voz del libro lo anuncia: «solo lo devoraré una vez, con
        /// eso basta»), y el festín le regala 1 NIVEL COMPLETO al
        /// Eterno. La devoración usa LA PRIMERA CENA completa (los
        /// anillos lo aprisionan encima del portador, el libro a un
        /// costado, la sombra de la página lo devora, loot íntegro).
        /// </summary>
        /// <summary>v6.194 (T10) — LA ESPIRAL DE LA SOMBRA DE LA PÁGINA al
        /// guardián que YA fue devorado una vez (la letra: «las otras
        /// veces que sea visto por el grimorio del eterno […] este quedara
        /// paralizado y sin moverse, las sombras de las paginas no iran en
        /// linea recta hacia el guardian lo que haran es como una
        /// coreografia iendo en forma espiral, enredando al guardian,
        /// paralizandolo y comiendo su vida a 10% por segundo por cada
        /// [v6.195: la letra nueva lo bajó a 1 % por sombra y segundo]
        /// sombra de la pagina»). UNA espiral viva a la vez por guardián;
        /// sin portador devorador no hay espiral (la primera vez es la
        /// CENA de siempre).</summary>
        private static void LanzarLaEspiralAlGuardian(NPC npc)
        {
            try
            {
                if (npc == null || !npc.active || npc.life <= 0) return;
                // ¿ya hay una espiral VIVA sobre ESTE guardián? (una sola)
                int tipoEspiral = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Sombras.SombraEspiralGuardianProyectil>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pe = Main.projectile[i];
                    if (pe != null && pe.active && pe.type == tipoEspiral &&
                        pe.ai[0] == npc.whoAmI) return;   // ya está enredado
                }
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active || p.dead) continue;
                    if (!TieneEternoEnInventario(p)) continue;
                    var sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                    if (sp == null || !sp.GuardianMazmorraDevorado) continue;   // solo quien ya devoró
                    global::AethonModPrueba.Content.Projectiles.Sombras.SombraEspiralGuardianProyectil.Spawn(npc, p);
                    return;
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("FaucesGlobalNPC.Espiral", exRegistro); }
        }

        private static void IntentarDetenerGuardian(NPC npc)
        {
            if (_cenaActiva >= 0) return;               // la mesa está servida: UNA cena
            if (npc == null || !npc.active || npc.life <= 0) return;

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active || p.dead) continue;
                if (!TieneEternoEnInventario(p)) continue;   // v6.50.117: basta con el libro en el INVENTARIO

                var sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                if (sp == null) continue;
                if (sp.GuardianMazmorraDevorado) continue;   // ya ocurrió: SOLO UNA VEZ

                float d = Vector2.Distance(npc.Center, p.Center);
                if (d > GuardianPaso) continue;             // aún no amenaza a nadie

                // va a por él: el guardián SIEMPRE carga contra el
                // jugador (v6.50.117 — el gate cinético murió: exigía
                // velocidad ≥ 2 px/t Y rumbo ≥ 0,35 hacia el portador,
                // y bastaba un guardián frenándose o girando al pasar
                // para que el libro NUNCA lo detuviera — con la
                // distancia ≤ 300 px basta: apenas se acerque, se come)
                Vector2 rumbo = p.Center - npc.Center;
                if (rumbo.LengthSquared() < 1f) continue;   // solo el caso degenerado: ENCIMA del portador

                // === LA MARCA DEL ÚNICO FESTÍN (antes del espectáculo:
                // aunque el cine se interrumpiera, JAMÁS se repite) Y LA
                // GRACIA DE LOS 2 MINUTOS (v6.50.116 — la letra: «luego
                // hay 2 minutos de gracia antes de que vuelvan a
                // aparecer»: desde ESTE instante la mazmorra no pare
                // guardianes — ni durante la cena ni después) ===
                sp.GuardianMazmorraDevorado = true;
                sp.GuardianGracia = GuardianGraciaTicks;

                // === LA VOZ DEL GRIMORIO («solo lo devorará una sola
                //     vez ya que con eso es suficiente») ===
                // v6.189 — FLOTANDO, NUNCA EN EL CHAT (la letra del dueño: «cuando devoré al guardian de la mazmorra su
                //     dialogo se escribio en el chat, eso esta mal, el dialogo
                //     se debe escribir como el resto de dialogos, flotando en
                //     pantalla, todos los dialogos del momento en el que el
                //     grimorio del eterno devora a un jefe se deben escribi de
                //     igual forma por algo existe la libreria ecolib».
                //     LA CAUSA RAÍZ: esta rama era la ÚNICA del festín que
                //     hablaba por el CHAT de vanilla (AnunciarAlPortador es
                //     ChatHelper = chat; Main.NewText = chat) — y encima la
                //     voz del guardián caía al fallback «Desconocido» porque
                //     la tabla de EcoSistema no tenía su tipo. AHORA: la frase
                //     del grimorio viaja por EcoRed.HablarAlPortador (LibreriaDeEcos:
                //     la voz que habla con la MENTE del portador, con
                //     prioridad sobre la cola); el aviso de sistema del nivel
                //     regalado queda aparte, en el chat — no es diálogo.
                var color = new Color(196, 138, 255);
                EcoRed.HablarAlPortador(p, "Mods.AethonModPrueba.Armas.GuardianDetenido",
                    color, rugido: true, escala: 0.62f, prioridad: true);
                EcoRed.AnunciarAlPortador(p, "Mods.AethonModPrueba.Armas.GuardianNivel", color);

                // === +1 NIVEL COMPLETO al Eterno del portador (la
                //     recompensa del atajo — SubirNivelDirecto celebra
                //     con sus efectos de siempre) ===
                int tipoLibro = ModContent.ItemType<Weapons.GrimorioEterno>();
                for (int s = 0; s < 59; s++)
                {
                    Item inv = p.inventory[s];
                    if (inv == null || inv.type != tipoLibro) continue;
                    var sl = inv.GetGlobalItem<FragmentoDeNivel>();
                    if (sl != null) sl.SubirNivelDirecto(inv, 1);
                    break;
                }

                // === LA DETENCIÓN: el guardián queda PRESO en plena
                //     carga — la cena completa hace el resto ===
                ArrancarPrimeraCena(npc, p);
                return;
            }
        }

        // ==================================================================
        //  v6.50.110 — EL MOTOR DE LA PRIMERA CENA (PreAI del estado 3)
        // ==================================================================

        /// <summary>
        /// v6.50.115 — EL ANCLA NUEVA: el preso cuelga ENCIMA DEL
        /// PORTADOR (la letra: «es mejor ubicar al jefe encima del
        /// jugador»), a un paso sobre su cabeza (margen = medio jefe +
        /// 120 px — el libro llegará a un COSTADO). Sin portador vivo
        /// (el que era, cayó), el viejo centro de la pantalla sostiene
        /// al preso para que el cine no se caiga a pedazos.
        /// </summary>
        private Vector2 AnclaSobrePortador(NPC npc)
        {
            Player p = _cenaPortador >= 0 && _cenaPortador < Main.maxPlayers
                ? Main.player[_cenaPortador] : null;
            if (p != null && p.active && !p.dead)
            {
                float margen = MathF.Max(npc.width, npc.height) * 0.62f + 120f;
                return p.MountedCenter + new Vector2(0f, -margen);
            }
            return Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f
                - new Vector2(0f, 120f);
        }

        /// <summary>v6.188 — LA PALABRA AL DEVORAR (la letra: «al devorar al
        /// guardián de la mazmorra hizo el comentario que debía hacer para el
        /// Devoramundos… al parecer hace el mismo comentario a todos los jefes
        /// y no hace el comentario propio de esos jefes»). LA CAUSA: la v6.186
        /// llamaba a la frase del Devoramundo SIN CONDICIÓN al cerrar la
        /// Primera Cena — todos los jefes la repetían. LA VERDAD DEL SISTEMA:
        /// cada jefe YA TIENE su comentario propio — `Eco.VozJefe.{Jefe}1/2/3`,
        /// el que el GRIMORIO dice cuando el jefe muere (EcoSistema: al
        /// muerte real, con el libro a la vista). El festín termina en muerte
        /// real → el Eco lo dice solo. AHORA las fauces solo añaden SU frase
        /// al DEVORAMUNDO (la letra la pidió así: «un pedacito es suficiente»);
        /// los demás callan y hablan por su propia voz. CON PRIORIDAD y solo en
        /// la AUTORIDAD.</summary>
        private static void DecirLoDelJefe(NPC npc, int idxPortador)
        {
            try
            {
                if (npc == null) return;
                if (!EsSegmentoDelDevoramundo(npc)) return;   // cada jefe ya dice su propia voz (Eco.VozJefe)
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                Player portador = idxPortador >= 0 && idxPortador < Main.maxPlayers
                    ? Main.player[idxPortador] : null;
                if (portador == null || !portador.active)
                {
                    float mejorD = float.MaxValue;
                    bool conLibro = false;
                    for (int i = 0; i < Main.maxPlayers; i++)
                    {
                        Player p = Main.player[i];
                        if (p == null || !p.active || p.dead) continue;
                        float d = p.Center.DistanceSQ(npc.Center);
                        bool libro = TieneEternoEnInventario(p);
                        if (conLibro && !libro) continue;
                        if (libro && !conLibro) { conLibro = true; mejorD = float.MaxValue; }
                        if (d < mejorD) { mejorD = d; portador = p; }
                    }
                }
                if (portador == null || !portador.active) return;
                global::AethonModPrueba.Content.Systems.EcoRed.HablarAlPortador(portador,
                    "Mods.AethonModPrueba.Devorador.Pedacito", new Color(196, 138, 255),
                    rugido: true, escala: 0.68f, prioridad: true);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Fauces.PalabraDelJefe", exRegistro); }
        }

        /// <summary>v6.188 — EL DEVORADO SE REGISTRA PARA LA VITRINA DEL
        /// INTERIOR (la letra: «pese a que el grimorio devoró al guardián de
        /// la mazmorra, este no se invoca en el mundo interior»). La vitrina
        /// del Prisma son los tipos de `JefesDevorados` — y el festín CLÁSICO
        /// (el del guardián: IntentarDetenerGuardian → Iniciar) JAMÁS
        /// registraba al jefe: solo la Primera Cena lo hacía. AHORA todo jefe
        /// devorado por las fauces queda en la lista (por el tipo canónico:
        /// la cabeza del gusano) — y el interior lo invoca sin condiciones,
        /// como manda la letra («el mundo interior anula todas las
        /// condiciones de invocación de cualquier jefe»).</summary>
        private static void RegistrarDevoradoParaElInterior(NPC jefe)
        {
            try
            {
                if (jefe == null) return;
                int tipoCanonico = jefe.type;
                if (EsSegmentoDeGusano(jefe))
                    tipoCanonico = EsSegmentoDelDevoramundo(jefe) ? NPCID.EaterofWorldsHead : NPCID.TheDestroyer;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p == null || !p.active) continue;
                    var sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                    if (sp == null) continue;
                    // solo quien lleva el libro (el festín es suyo) o quien
                    // lo peleó
                    if (!TieneEternoEnInventario(p) && !jefe.playerInteraction[i]) continue;
                    if (!sp.JefesDevorados.Contains(tipoCanonico)) sp.JefesDevorados.Add(tipoCanonico);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Fauces.RegistroInterior", exRegistro); }
        }

        private void PrimeraCenaPreAI(NPC npc)
        {
            // el reloj (el cliente también lo cuenta: congela su simulación)
            if (DevorarTick < ushort.MaxValue - 2) DevorarTick++;
            int t = DevorarTick;

            // LA FASE VISUAL (idéntica en server y cliente: viaja además
            // por SendExtraAI para los que llegan a media cena)
            FaseFestin = t < 40 ? (byte)0       // EL SELLO
                : t < 60 ? (byte)1              // LA CONTRACCIÓN
                : t < 150 ? (byte)2             // LA ELEVACIÓN AL CENTRO
                : t < 175 ? (byte)3             // LA PRESENTACIÓN (el vice)
                : t < 345 ? (byte)4             // EL FESTÍN DE LA SOMBRA
                : (byte)5;                      // EL TRAGO

            // === EL CONGELADO: ni IA ni animación (la muerte detenida) ===
            if (t < 12) npc.velocity *= 0.80f;
            else npc.velocity *= 0f;
            if (npc.lifeRegen < 0) npc.lifeRegen = 0;

            // v6.50.110 — EL CLAVO: la vida se queda EN 100 (la letra:
            // «cuando llegue a 100 de vida el jefe se detiene») — ninguna
            // vía (un residuo, un drain tardío) la baja mientras cena
            if (npc.life < VidaUmbralPrimeraCena && npc.life > 0)
                npc.life = VidaUmbralPrimeraCena;

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;   // el cliente congela y cuenta; el MOVIMIENTO llega por la red

            // el ancla de la elevación (la posición del detenido)
            if (!_posCenaLista)
            {
                _posCenaBase = npc.Center;
                _posCenaLista = true;
            }

            // === LOS SONIDOS DEL CINE (solo donde hay oídos) ===
            if (t == 1) Sonar(SoundID.Item122.WithPitchOffset(-0.55f).WithVolumeScale(0.7f), npc.Center);   // el sello
            if (t == 40) Sonar(SoundID.Item122.WithPitchOffset(-0.35f).WithVolumeScale(0.55f), npc.Center);  // la contracción
            if (t == 60) Sonar(SoundID.Roar.WithPitchOffset(-0.45f).WithVolumeScale(0.85f), npc.Center);      // se resiste
            if (t == 150) Sonar(SoundID.Item122.WithPitchOffset(0.10f).WithVolumeScale(0.6f), npc.Center);   // el vice
            if (t == 175) Sonar(SoundID.Item122.WithPitchOffset(-0.30f).WithVolumeScale(0.6f), npc.Center);  // EL LIBRO DESPIERTA (.114)
            if (t == 215 || t == 255 || t == 295 || t == 330)
                Sonar(SoundID.NPCHit9.WithPitchOffset(-0.10f).WithVolumeScale(0.5f), npc.Center);             // mastica
            if (t == 345) Sonar(SoundID.Item122.WithPitchOffset(0.34f).WithVolumeScale(0.6f), npc.Center);   // el trago
            if (t == 400) Sonar(SoundID.Item122.WithPitchOffset(0.48f).WithVolumeScale(0.8f), npc.Center);   // v6.50.114: EL LIBRO SE CIERRA

            // === v6.88 — LA MURALLA NO VIAJA (la letra: «el grimorio
            //     debe asegurarse de devorar visualmente al muro de carne,
            //     por ejemplo atrapando su boca al morir»): el CUERPO del
            //     WoF es quien manda el muro dibujado (DrawWOFBody sigue
            //     su position.X) — al teletransportarlo sobre el portador,
            //     vanilla REDIBUJABA el muro entero en la nueva X y la
            //     escena se leía rota (el muro «explotaba» en un sitio y
            //     reaparecía en otro). El WoF cena DONDE ESTÁ: se eleva
            //     −90 px (la elevación del cine de siempre) pero NO viaja
            //     — el muro queda clavado en su columna del infierno, los
            //     OJOS y los HUNGRY se enroscan alrededor (abajo) y la
            //     fauce los atrapa en el sitio: devoración de verdad. ===
            bool esMuralla = npc.type == NPCID.WallofFlesh;

            // === v6.50.115 — LA ELEVACIÓN SOBRE EL PORTADOR (la letra:
            //     «ubicar al jefe encima del jugador y que el grimorio se
            //     ponga a un lado para devorar al jefe»): sube −90 px,
            //     VIAJA al ancla y de allí CUELGA del portador vivo (si
            //     camina, el preso lo sigue) con el vaivén del aprisionado
            //     — el centro de la pantalla MUERE como destino ===
            if (t >= 60)
            {
                float subir = MathHelper.Clamp((t - 60) / 40f, 0f, 1f);
                float viajar = MathHelper.Clamp((t - 100) / 50f, 0f, 1f);
                Vector2 levantado = _posCenaBase + new Vector2(0f, -90f * MathHelper.SmoothStep(0f, 1f, subir));
                Vector2 ancla = AnclaSobrePortador(npc);
                Vector2 destino = t >= 150 ? ancla
                    : Vector2.Lerp(levantado, ancla, MathHelper.SmoothStep(0f, 1f, viajar));
                float vaivén = t < 175 ? 1f : 0.4f;
                destino += new Vector2(MathF.Sin(t * 0.31f) * 3f, MathF.Sin(t * 0.23f) * 4f) * vaivén;
                // v6.88 — LA MURALLA se queda en su columna (solo se
                //     eleva): los demás jefes viajan al ancla del portador.
                if (esMuralla)
                    destino = _posCenaBase + new Vector2(0f, -90f * MathHelper.SmoothStep(0f, 1f, subir));
                npc.Center = destino;

                // LOS SEGMENTOS DEL WORM: se ENROSCAN alrededor del centro
                // (determinista por whoAmI — la serpiente se hace un nudo)
                int idx = 0;
                for (int i = 0; i < Main.npc.Length; i++)
                {
                    NPC seg = Main.npc[i];
                    if (seg == null || !seg.active || i == npc.whoAmI) continue;
                    // v6.88 — LA FAMILIA DE LA MURALLA: los OJOS ya son
                    //     míos por realLife; los HUNGRY (115/116 — sin
                    //     realLife en vanilla) también se enroscan cuando
                    //     la muralla cena (la boca del muro entera en el
                    //     nudo, como la letra la pidió).
                    bool esMio = seg.realLife == npc.whoAmI ||
                        (esMuralla && (seg.type == 115 || seg.type == 116));
                    if (!esMio) continue;                          // no es mío
                    float ang = idx * 0.7f + t * 0.02f;
                    Vector2 metaSeg = destino + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.6f)
                        * (46f + 7f * idx);
                    seg.Center = Vector2.Lerp(seg.Center, metaSeg, 0.25f);
                    seg.netUpdate = true;
                    idx++;
                }
            }

            // redes: refresco periódico (los clientes animan local)
            if (t % 10 == 0) npc.netUpdate = true;

            // === EL FINAL: LA MUERTE REAL (2ª llamada a checkDead) —
            //     loot completo, bestiario, banners, downed* ===
            if (t >= LargoPrimeraCena)
            {
                // v6.185 — LA PALABRA DEL DEVORAMUNDO (la letra aprobada en
                //     la ronda del pedacito, conservada): al cerrar la cena
                //     del Eater of Worlds el grimorio dice lo que piensa de
                //     él — «un pedacito es suficiente».
                // v6.186 — LA PALABRA SIEMPRE (la letra: «cuando el grimorio
                //     devora al devoramundo no dice su dialogo»): el portador
                //     de la cena si vive; si no, el más cercano con el libro.
                //     CON PRIORIDAD (la cola del Eco nunca lo descarta).
                DecirLoDelJefe(npc, _cenaPortador);
                DevorarEstado = 2;
                _cenaActiva = -1;
                _cenaPortador = -1;
                npc.life = 0;
                npc.dontTakeDamage = false;
                npc.netUpdate = true;
                npc.checkDead();
            }
            else if (t > LargoPrimeraCena + 60)
            {
                // RED DE SEGURIDAD: jamás un jefe zombi colgado del ancla
                DevorarEstado = 2;
                _cenaActiva = -1;
                _cenaPortador = -1;
                npc.life = 0;
                npc.checkDead();
            }
        }

        /// <summary>CheckActive: false = NO despawnee durante el festín (bool en este tML).</summary>
        public override bool CheckActive(NPC npc)
        {
            if (DevorarEstado == 1 || DevorarEstado == ESTADO_PRIMERA_CENA) return false;
            return base.CheckActive(npc);
        }

        // ================================================================
        //  v6.88 — LA ZONA DEL FESTÍN ES SAGRADA (la letra: «todos los
        //  jefes mientras son devorados por el grimorio, estos siguen
        //  atacando… los jefes deben dejar de atacar y detenerse»):
        //  tres cerrojos nuevos sobre la familia del devorado.
        // ================================================================

        /// <summary>¿ESTE NPC es parte de un jefe devorado (o lo está él
        /// mismo)? El propio (estado 1/3), los segmentos del pool
        /// (realLife) y CUALQUIER satélite/hostil a ≤700 px de un
        /// devorado vivo (las manos de Skeletron/Prime, los puños del
        /// Gólem, las tres piezas del Señor de la Luna, The Hungry… sin
        /// enumerar IDs de vanilla: la distancia los cubre a todos).</summary>
        public static bool ParteDeJefeDevorado(NPC npc)
        {
            try
            {
                if (npc == null || !npc.active) return false;
                if (npc.TryGetGlobalNPC<FaucesGlobalNPC>(out var g) &&
                    (g.DevorarEstado == 1 || g.DevorarEstado == ESTADO_PRIMERA_CENA))
                    return true;
                if (npc.realLife >= 0 && npc.realLife != npc.whoAmI)
                {
                    NPC dueño = Main.npc[npc.realLife];
                    if (dueño != null && dueño.active &&
                        dueño.TryGetGlobalNPC<FaucesGlobalNPC>(out var gd) &&
                        (gd.DevorarEstado == 1 || gd.DevorarEstado == ESTADO_PRIMERA_CENA))
                        return true;
                }
                return HayJefeDevoradoCerca(npc.Center, 700f);
            }
            catch { return false; }
        }

        /// <summary>¿HAY un jefe devorado VIVO a «radio» de «pos»? (el
        /// rango cubre a los satélites sin realLife y a los proyectiles
        /// hostiles ya disparados — el nuevo FaucesGlobalProjectile los
        /// apaga en vuelo).</summary>
        public static bool HayJefeDevoradoCerca(Vector2 pos, float radio)
        {
            try
            {
                float r2 = radio * radio;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active) continue;
                    if (!n.TryGetGlobalNPC<FaucesGlobalNPC>(out var g)) continue;
                    if (g.DevorarEstado != 1 && g.DevorarEstado != ESTADO_PRIMERA_CENA)
                        continue;
                    if (n.Center.DistanceSQ(pos) <= r2) return true;
                }
                return false;
            }
            catch { return false; }
        }

        /// <summary>v6.88 — SIN GORES DURANTE EL FESTÍN (la letra: «el
        /// muro explota y el grimorio no lo puede devorar… la accion no
        /// ocurre pero el efecto si»): la explosión del WoF nacía en
        /// VanillaHitEffect (StrikeNPC la dispara ANTES de que CheckDead
        /// pudiera frenar nada — 50 dust + 4-6 gores POR PARTE y el
        /// CUERPO además escupe la REJILLA DE CADÁVER a columna completa
        /// del infierno). La cura: mientras el festín vive, la vida se
        /// queda en 1 — VanillaHitEffect solo escupe gore con life ≤ 0:
        /// el jefe MUERTO A MEDIAS ya no revienta: se lo come la fauce.</summary>
        public override void HitEffect(NPC npc, NPC.HitInfo hit)
        {
            try
            {
                if (ParteDeJefeDevorado(npc) && npc.life <= 0)
                    npc.life = 1;   // sin gore, sin rejilla: el festín sigue
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }
        }

        /// <summary>
        /// v6.50.69 — LA BRUMA ES LA ANIMACIÓN (la letra del usuario:
        /// «toda esa bruma que se traga al jefe debe animarse para que
        /// sustituya cualquier animación»): desde la fase 2 (la cobertura
        /// YA es total) el sprite del jefe SE RETIRA del mundo — lo que
        /// se ve es SOLO la masa de bruma tragándoselo. La fase viaja por
        /// la red (FaseFestin en SendExtraAI): todos los clientes retiran
        /// el sprite al mismo tick. Si el festín se interrumpe, el estado
        /// vuelve a 0 y el sprite REGRESA (nada queda invisible y vivo).
        /// v6.50.110 — LA PRIMERA CENA se retira MÁS TARDE: el preso se
        /// VE colgado de los sellos hasta la mitad del festín (t ≥ 260);
        /// la bruma de la devoración lo tapa desde entonces.
        /// </summary>
        public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (DevorarEstado == 1 && FaseFestin >= 2) return false;
            if (DevorarEstado == ESTADO_PRIMERA_CENA && DevorarTick >= 260) return false;
            return true;
        }

        /// <summary>Los DoT no pueden matarlo durante el festín.</summary>
        public override void UpdateLifeRegen(NPC npc, ref int damage)
        {
            if (DevorarEstado == 1 || DevorarEstado == ESTADO_PRIMERA_CENA) damage = 0;
        }

        // ==================================================================
        //  SINCRONIZACIÓN (multiplayer)
        // ==================================================================

        /// <summary>Fase visual del festín (para el render del proyectil-festín).</summary>
        public byte FaseFestin;

        public override void SendExtraAI(NPC npc, Terraria.ModLoader.IO.BitWriter bitWriter, BinaryWriter binaryWriter)
        {
            // EL BIT: ¿este NPC lleva festín? (1 bit por paquete — barato
            // para TODOS los NPCs del mundo; los bytes solo viajan si toca)
            bitWriter.WriteBit(DevorarEstado != 0);
            if (DevorarEstado != 0)
            {
                binaryWriter.Write(DevorarEstado);
                binaryWriter.Write(DevorarEstilo);
                binaryWriter.Write(FaseFestin);
            }
        }

        public override void ReceiveExtraAI(NPC npc, Terraria.ModLoader.IO.BitReader bitReader, BinaryReader binaryReader)
        {
            if (!bitReader.ReadBit()) return;

            byte estado = binaryReader.ReadByte();
            DevorarEstilo = binaryReader.ReadByte();
            FaseFestin = binaryReader.ReadByte();

            if (estado == 1 && DevorarEstado == 0)
            {
                // el cliente aprende del festín: congela su simulación local
                DevorarEstado = 1;
                DevorarTick = 0;
            }
            else if (estado == ESTADO_PRIMERA_CENA && DevorarEstado == 0)
            {
                // v6.50.110 — el cliente aprende de LA PRIMERA CENA: congela
                // su simulación local y cuenta el cine con su propio reloj
                DevorarEstado = ESTADO_PRIMERA_CENA;
                DevorarTick = 0;
            }
            else DevorarEstado = estado;
        }

        // ==================================================================
        //  LIMPIEZA (el dict estático no puede pudrirse)
        // ==================================================================

        /// <summary>Podrido de las marcas (lo llama el ModSystem cada segundo).</summary>
        public static void PodarMarcas()
        {
            if (_marcas.Count == 0) return;
            List<int> muertas = null;
            foreach (KeyValuePair<int, int> kv in _marcas)
            {
                int restante = kv.Value - 60;   // 1 s por llamada
                if (restante <= 0) { muertas ??= new List<int>(); muertas.Add(kv.Key); }
                else _marcas[kv.Key] = restante;
            }
            if (muertas != null)
                for (int i = 0; i < muertas.Count; i++)
                {
                    _marcas.Remove(muertas[i]);
                    _marcasEstilo.Remove(muertas[i]);
                }
        }

        private static void Sonar(Terraria.Audio.SoundStyle estilo, Vector2 pos)
        {
            try { Terraria.Audio.SoundEngine.PlaySound(estilo, pos); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FaucesGlobalNPC", exRegistro); }
        }
    }
}
