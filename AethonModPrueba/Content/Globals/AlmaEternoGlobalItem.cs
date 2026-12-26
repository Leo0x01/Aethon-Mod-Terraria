using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Globals
{
    // ======================================================================
    //  v6.51.6 — EL ALMA DEL ETERNO ES DEL LIBRO, NO DEL PORTADOR (la
    //  letra del usuario: «un problema que vea es que el despertar se
    //  comparte entre todos los grimorios, eso debe ser algo individual
    //  de cada grimorio del eterno, al igual que las estadisticas y su
    //  nivel, todos son caracteristicas exclusivas del grimorio del
    //  eterno»).
    //
    //  LO QUE VIVE AQUÍ (TODO per-ITEM, el patrón probado de
    //  FragmentoDeNivel — InstancePerEntity + SaveData/LoadData en el
    //  item + NetSend/NetReceive por el cable):
    //    · EL DESPERTAR (0..50) y su MASCOTA DEL NIVEL 20.
    //    · EL PODER DEVORADO (las esencias corruptas: +0,1% por esencia).
    //    · EL FESTÍN DE ARMAS (el EXP por rareza, los 5 stats por clase
    //      y las 6 almas únicas).
    //
    //  Cada Grimorio del Eterno es un libro con SU hambre, SU escalera
    //  y SU despertar: dos libros en la misma bolsa progresan SEPARADOS.
    //
    //  LA MIGRACIÓN (una sola vez): los guardados de la .51.0–.51.5
    //  traían todo esto en el JUGADOR (JugadorDeFragmentos) — al entrar al
    //  mundo, lo viejo camina AL PRIMER GRIMORIO del inventario y el
    //  jugador queda limpio (JugadorDeFragmentos.AlmaLegacyPendiente).
    // ======================================================================
    public class AlmaEternoGlobalItem : GlobalItem
    {
        public override bool InstancePerEntity => true;

        // === EL DESPERTAR ===
        /// <summary>El nivel de despertar de ESTE libro (0..50 — la letra:
        /// «siempre empieza desde nivel 0»).</summary>
        public int NivelDespertar = 0;

        /// <summary>v6.232 — EL ARSENAL DEL GRIMORIO (la mecánica del Trío
        /// del Eterno, transferida al libro): las tres ranuras de armas, su
        /// marca de disparo y su albedrío. Viaja con el alma (clon, disco y
        /// red) y abre sus ranuras al despertar 40, 80 y 120.</summary>
        public global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio Arsenal = new global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio();

        /// <summary>v6.189 — LA CUARENTENA DE LAS SOMBRAS DEL DESPERTAR que le
        /// queda a ESTE libro, en TICKS (0 = el disparador armado). La letra:
        /// «una vez que aparece la sombra de la página del despertar 119 y 120,
        /// no volverá a aparecer hasta dentro de 10 minutos» · «despues de
        /// activarla 1 vez […] no vuelve a salir». La v6.188 guardaba un
        /// GameUpdateCount ABSOLUTO en un static de proceso: no viajaba en el
        /// .plr. AHORA es un REMANENTE que GrimorioEterno.UpdateInventory
        /// descuenta tick a tick (clave «almaSombraCuarentena»: los saves
        /// viejos no la traen → 0, nada se rompe).</summary>
        public int SombraCuarentenaRestante = 0;

        /// <summary>v6.140 — ¿ESTE libro ya vivió LA MANIFESTACIÓN de la
        /// Forma Eterna (el estallido del nivel 1000)? Una por libro.</summary>
        public bool ManifestacionVivida;

        // === v6.150 — LA FORMA ETERNA ES DEL LIBRO (la letra: «esto no
        //     debe estar ligado a un jugador para saber si se completo,
        //     debe estar ligado a un grimorio para completarlo»): las
        //     partes construidas y LA CONVERSIÓN viajan con ESTE grimorio
        //     — cada libro construye SU forma y la escupe AL LLEGAR al
        //     120 de SU despertar. Migración: los saves v6.142-149
        //     guardaban fePartes/feConvertida en el JUGADOR — al cargar
        //     se copian al grimorio ACTIVO una sola vez. ===
        /// <summary>Las partes de LA FORMA ETERNA construidas por ESTE
        /// libro (0..12 — peldaños 101-112 del despertar).</summary>
        public int FormasPartes = 0;

        /// <summary>¿ESTE libro ya escupió LA FORMA ETERNA (el ítem
        /// cosmético nació al llegar al 120)? Una por libro.</summary>
        public bool FormaEscupida = false;

        /// <summary>¿Ya se mostró el aviso de los ANILLOS DE SOLES
        /// RÚNICOS creciendo (113-119)? Una por libro.</summary>
        public bool AnillosAvisoVivido = false;

        /// <summary>¿ESTE libro ya escupió a su mascota (nivel 20)? La
        /// ceremonia no se repite por libro.</summary>
        public bool PetDelDespertar = false;

        /// <summary>v6.153 → v6.156 — LAS SOMBRAS DE LA PÁGINA DEL GRIMORIO (la
        /// letra: «por cada 20 despertares este pueda usar una sombra de
        /// la pagina extra» + la aclaración de la v6.156: «no es asi, el
        /// ya debe tener 1 sombra de la pagina desde el nivel de despertar
        /// 0, asi cuando llega a nivel de despertar 20 tiene 2 sombra de
        /// la pagina y asi sucesivamente»): el CAP teórico es
        /// 1 + nivel/20 (la PRIMERA nace con el libro — nivel 0 ya tiene
        /// UNA; cada 20 despertares, una más); este contador son las YA
        /// GASTADAS (una sombra usada es una sombra gastada — VUELVE
        /// cuando su presa es absorbida). Con el nivel fijo, el
        /// disponible es (1 + nivel/20 − gastadas).</summary>
        public int SombrasGastadas = 0;

        /// <summary>v6.160 — EL CAP DE SOMBRAS NUEVO (la letra: «el
        /// grimorio del eterno como dije antes debe tener sombra de la
        /// pagina segun el calculo de 1 sombra cada 20 niveles del
        /// despertar y como nuevo añadido cada 100 niveles normales,
        /// ademas el grimorio del eterno siempre tiene 1 sombra de la
        /// pagina a nivel 1»): 1 (LA DEL NACIMIENTO — siempre) +
        /// despertar/20 (una por cada 20 despertares) + nivel/100 (LA
        /// NUEVA: una por cada 100 NIVELES NORMALES del grimorio — el
        /// grosor del libro, la otra escala del Códex). Un GlobalItem
        /// no guarda el ítem como campo: el nivel normal llega POR
        /// PARÁMETRO desde los lectores (que sí tienen el ítem).</summary>
        // v6.168 — EL TOPE DE DIEZ (la letra: «analiza si el problema
        // puede ser demasiadas sombras de la pagina y limitalas a
        // solo 10 como maximo pero que se sigan desbloqueando de la
        // misma manera, a travez del nivel de despertar y el nivel
        // normal»): LA FÓRMULA SIGUE VIVA (1 + despertar/20 + nivel/100)
        // — solo que ahora CHOCAN CONTRA EL TECHO de 10: la progresión
        // se desbloquea IGUAL (peldaño a peldaño, por despertar y
        // nivel) pero el libro JAMÁS sostiene más de DIEZ sombras a la
        // vez — cada una cuenta y ninguna se pierde en una nube.
        // v6.170 — SIN TECHO (la letra: «sobre el limite de sombras
        // hagamos algo, que el limite no sean 10, ahora son
        // ilimitadas asi que usemos el mismo calculo (1 + despertar/20
        // + nivel/100)»): EL MISMO cálculo de la v6.160 — sin el
        // Math.Min(10, …) de la v6.168. A despertar 120 y nivel 100:
        // 1 + 6 + 1 = 8… el cálculo de la letra, palabra por palabra.
        public int SombrasCap => 1 + NivelDespertar / 20 + _nivelLibroCap / 100;

        /// <summary>EL NIVEL NORMAL del grimorio (FragmentoDeNivel.Level)
        /// — lo fijan los lectores del cap (el ítem vive con ellos).</summary>
        private int _nivelLibroCap = 0;

        /// <summary>LA LECTURA DEL CAP COMPLETA: fija el nivel normal
        /// del libro (para la suma /100) y devuelve el cap. Los lectores
        /// con el ítem en la mano llaman AQUÍ.</summary>
        public int SombrasCapDe(Item libro)
        {
            try
            {
                if (libro != null && !libro.IsAir)
                {
                    var sl = libro.GetGlobalItem<FragmentoDeNivel>();
                    if (sl != null) _nivelLibroCap = sl.Level;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
            return SombrasCap;
        }

        /// <summary>v6.153 — LAS SOMBRAS LIBRES ahora mismo (cap −
        /// gastadas, jamás negativo).</summary>
        public int SombrasLibres
        {
            get { int libres = SombrasCap - SombrasGastadas; return libres < 0 ? 0 : libres; }
        }

        // === v6.51.11 — LA MESA DEL DESPERTAR (los contadores PARCIALES
        //     de la ofrenda del peldaño actual: la comida se sirve EN EL
        //     SUELO — el libro come SOLO lo que le falta; la letra:
        //     «necesita 70 lingotes de oro, y suelto 30… se come los 30…
        //     ahora necesita 40»). Persisten en el guardado y viajan por
        //     el cable: la lista del despertar los lee VIVA. ===

        /// <summary>Las esencias corruptas ya comidas de ESTE peldaño.</summary>
        public int OfrendaEsencias = 0;

        /// <summary>v6.185 — LAS ESTRELLAS FUGACES CONSAGRADAS ya comidas de
        /// ESTE peldaño (la letra: «el grimorio solo comera las estrellas
        /// fugaces consagradas» — el peldaño que viste a la estrella las
        /// exige: DespertarGrimorio.EstrellasPara).</summary>
        public int OfrendaEstrellas = 0;

        /// <summary>El dinero ya comido de ESTE peldaño (en cobre).</summary>
        public long OfrendaMonedas = 0L;

        /// <summary>Los lingotes ya comidos de ESTE peldaño (la ofrenda
        /// mineral — la alternativa de los peldaños de armas y LA
        /// ofrenda de la cima 45-50).</summary>
        public int OfrendaMineral = 0;

        /// <summary>¿Ya devoró EL ARMA CORRUPTA de ESTE peldaño? (con el
        /// arma O los lingotes basta — la regla de siempre).</summary>
        public bool OfrendaArma = false;

        // ================================================================
        //  v6.93 — EL BANCO DEL DEVORO (la letra: «las checklist son
        //  retroactivas y se pueden cumplir siempre incluso si los
        //  requisistos no aparecen… estoy en el nivel 1 de despertar,
        //  pero en el altar consagro 200 lingotes de oro y 100 monedas
        //  de platino, entonces cuando llegue el cheklist del despertar
        //  en el que pidan lingotes de oro, la cantidad se tomara de
        //  esos 200 que ya habia consumido, ejemplo piden 50 lingotes
        //  de oro y como consumi 200 esos 50 ya se cumplen hasta la
        //  siguiente ocacion que pida lingotes de oro, en un futuro
        //  llega en otro cheklist pero ahora piden 200 lingotes de oro,
        //  como ya se habian consumido 50, entoces la cheklist se queda
        //  con 150 lingotes de oro completo, faltanto 50 lingotes mas
        //  para completarla… en el caso de las monedas de platino, como
        //  estas se piden en todas las cheklist, al consumir 100 monedas
        //  de platino estas compeltarian todos los checklist que pidan
        //  dinero hasta llegar a consumir las 100»).
        //
        //  LA REGLA: TODO lo que el Eterno devora consagrado (armas,
        //  materiales y MONEDAS) cae al BANCO por su tipo; cada peldaño
        //  COBRA del banco lo que pide (y lo cobrado muere con la
        //  subida). Las ESENCIAS siguen con su mesa de siempre (la
        //  letra: «este apartado lo puedes dejar como esta actualmente
        //  en el mod, esta bien asi») — no entran al banco.
        // ================================================================

        /// <summary>El DINERO devorado acumulado (en cobre) — paga los
        /// peldaños que pidan dinero, hasta agotarse.</summary>
        public long BancoMonedas = 0L;

        /// <summary>El dinero ya COBRADO por los peldaños pasados.</summary>
        public long BancoMonedasCobrado = 0L;

        /// <summary>Lo devorado por TIPO de item (lingotes, gemas,
        /// armas… ): unidades acumuladas.</summary>
        public Dictionary<int, long> BancoItems = new Dictionary<int, long>();

        /// <summary>Lo ya COBRADO por tipo (los peldaños pasados).</summary>
        public Dictionary<int, long> BancoItemsCobrado = new Dictionary<int, long>();

        // ================================================================
        //  v6.116 — EL CLON DEL BANCO (la cura del aviso del cargador:
        //  «has reference fields (BancoItems, BancoItemsCobrado) that
        //  may not be safe to share between clones» — el tML lo gritaba
        //  desde la v6.51 en CADA carga). El banco es el ALMA del libro:
        //  al clonarse el ítem (duplicación, stacks, la red) cada copia
        //  carga con SU PROPIA mesa — los diccionarios se COPIAN, jamás
        //  se comparten por referencia entre clones.
        // ================================================================

        /// <summary>La copia del alma: el clon nace con fotocopias del
        /// banco (lo devorado y lo cobrado hasta el momento) — editar el
        /// banco de UNA copia jamás toca el de la otra.</summary>
        public override GlobalItem Clone(Item from, Item to)
        {
            AlmaEternoGlobalItem copia = (AlmaEternoGlobalItem)base.Clone(from, to);
            copia.BancoItems = new Dictionary<int, long>(BancoItems);
            copia.BancoItemsCobrado = new Dictionary<int, long>(BancoItemsCobrado);
            copia.Arsenal = Arsenal != null ? Arsenal.Clonar() : new global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio();   // v6.232 — el Arsenal del Grimorio se fotocopia
            return copia;
        }

        // ================================================================
        //  v6.93 — LOS OJOS DEL BANCO (los helpers que leen la mesa, la
        //  lista del despertar y la ventana del Cielo: DISPONIBLE =
        //  devorado − cobrado; lo cobrado nunca devuelve).
        // ================================================================

        /// <summary>El DINERO disponible del banco (lo devorado menos lo
        /// que los peldaños pasados ya cobraron).</summary>
        public static long BancoMonedasDisponibles(Item libro)
            => BancoMonedasDisponibles(De(libro));

        /// <summary>El DINERO disponible del banco (por el ALMA — la
        /// firma de la mesa y de la lista: la lee ServirLaMesa).</summary>
        public static long BancoMonedasDisponibles(AlmaEternoGlobalItem a)
        {
            if (a == null) return 0L;
            long disp = a.BancoMonedas - a.BancoMonedasCobrado;
            return Math.Max(0L, disp);
        }

        /// <summary>Lo disponible de UN tipo exacto en el banco.</summary>
        public static long BancoItemDisponible(Item libro, int tipo)
            => BancoItemDisponible(De(libro), tipo);

        /// <summary>Lo disponible de UN tipo exacto (por el ALMA).</summary>
        public static long BancoItemDisponible(AlmaEternoGlobalItem a, int tipo)
        {
            if (a == null) return 0L;
            a.BancoItems.TryGetValue(tipo, out long devorado);
            a.BancoItemsCobrado.TryGetValue(tipo, out long cobrado);
            return Math.Max(0L, devorado - cobrado);
        }

        /// <summary>Lo disponible de un GRUPO de alternativas (las
        /// opciones del peldaño son «una de estas»: el banco suma todas
        /// sus variantes — devorar 10 de oro y 10 de platino es tener
        /// 20 para «20 de oro o de platino»).</summary>
        public static long BancoGrupoDisponible(Item libro, int[] grupo)
            => BancoGrupoDisponible(De(libro), grupo);

        /// <summary>Lo disponible de un GRUPO de alternativas (por el ALMA).</summary>
        public static long BancoGrupoDisponible(AlmaEternoGlobalItem a, int[] grupo)
        {
            if (a == null || grupo == null || grupo.Length == 0) return 0L;
            long total = 0L;
            for (int i = 0; i < grupo.Length; i++)
                total += BancoItemDisponible(a, grupo[i]);
            return total;
        }

        /// <summary>EL DEPÓSITO: el Eterno devoró dinero consagrado — al
        /// banco (para los peldaños que pidan dinero, hoy o MAÑANA).</summary>
        public static void BancoGuardarMonedas(Item libro, long cobre)
        {
            var a = De(libro);
            if (a == null || cobre <= 0) return;
            a.BancoMonedas = Math.Min(9_999_999_999L, a.BancoMonedas + cobre);
        }

        /// <summary>EL DEPÓSITO de un tipo (armas: 1 unidad; materiales:
        /// su pila) — al banco por su tipo.</summary>
        public static void BancoGuardarItem(Item libro, int tipo, long unidades)
        {
            var a = De(libro);
            if (a == null || unidades <= 0) return;
            a.BancoItems.TryGetValue(tipo, out long ya);
            a.BancoItems[tipo] = Math.Min(9_999_999L, ya + unidades);
        }

        /// <summary>EL COBRO de dinero (SubirNivel): lo que el peldaño
        /// pagado pidió se descuenta del disponible para siempre.</summary>
        public static void BancoCobrarMonedas(Item libro, long cobre)
        {
            var a = De(libro);
            if (a == null || cobre <= 0) return;
            a.BancoMonedasCobrado = Math.Min(a.BancoMonedas, a.BancoMonedasCobrado + cobre);
        }

        /// <summary>EL COBRO de un tipo (SubirNivel: las opciones de
        /// Devorar que pagaron el peldaño).</summary>
        public static void BancoCobrarTipo(Item libro, int tipo, long unidades)
        {
            var a = De(libro);
            if (a == null || unidades <= 0) return;
            a.BancoItemsCobrado.TryGetValue(tipo, out long ya);
            a.BancoItemsCobrado[tipo] = Math.Min(
                a.BancoItems.TryGetValue(tipo, out long dev) ? dev : 0L, ya + unidades);
        }

        /// <summary>EL COBRO de un GRUPO (el material del peldaño):
        /// descuenta la cuota del disponible de sus tipos, en orden —
        /// primero del primero, y si no alcanza, del que sigue.</summary>
        public static void BancoCobrarGrupo(Item libro, int[] grupo, long cuota)
        {
            if (grupo == null || cuota <= 0) return;
            for (int i = 0; i < grupo.Length && cuota > 0; i++)
            {
                long disp = BancoItemDisponible(libro, grupo[i]);
                if (disp <= 0) continue;
                long toma = Math.Min(disp, cuota);
                BancoCobrarTipo(libro, grupo[i], toma);
                cuota -= toma;
            }
        }

        // ================================================================
        //  v6.86 — EL LIBRO CORRUPTO (la letra del peldaño 20): «una vez
        //  el libro este en el suelo el grimorio lo comera siempre que
        //  este por debajo del nivel 20 de despertar y con esto el
        //  requisito del despertar el nivel 20 sera marcado como valido
        //  sin importar en que nivel este su despertar actual» — el
        //  sello vive EN EL LIBRO (viaja con el item, como el despertar).
        // ================================================================

        /// <summary>¿ESTE grimorio ya devoró su LIBRO CORRUPTO? (la puerta
        /// del peldaño 20 — marcada válida PARA SIEMPRE, se haya comido el
        /// libro en el despertar 3 o en el 19).</summary>
        public bool LibroCorruptoConsumido = false;

        // ================================================================
        //  v6.86 — EL ALTAR DE OFRENDAS (la letra: «el tipo de altar que
        //  necesitamos para que el grimorio pueda consumir cosas que no
        //  sean las que necesita y no esten corruptas»): lo que el altar
        //  devora se vuelve PUNTOS en el alma del libro — y los puntos
        //  pagan hasta el 30 % de las ESENCIAS del peldaño (una vez por
        //  peldaño: el crédito muere con la subida, los puntos sobrantes
        /// viajan al siguiente).
        // ================================================================

        // ================================================================
        //  v6.88 — LA ECONOMÍA DE PUNTOS MUERE (la letra: «la funcion del
        //  altar que implementaste no debe estar ligada al grimorio, asi
        //  que quita ese requisito de ofrendas en el despertar»):
        //  ProgresoOfrendas y CreditoPuntosEsencias se extinguen con la
        //  v6.86. NACE el índice de la MEZCLA mineral (la ofrenda
        //  variada de la v6.88: «pedir varios al mismo tiempo»).
        // ================================================================

        /// <summary>v6.88 — EL GRUPO ACTUAL de la mezcla mineral del
        /// peldaño vivo (0 = el primero de GruposMineralDe): el índice
        /// del mineral que la mesa está comiendo AHORA. Completo el
        /// grupo, avanza al siguiente; length = mezcla entera paga.</summary>
        public int OfrendaMineralGrupo = 0;


        // === EL PODER DEVORADO (las esencias corruptas) ===
        /// <summary>Cada esencia corrupta tragada: +0,1 % de daño
        /// permanente (sin tope práctico).</summary>
        public int DevoracionPoder = 0;

        // === EL FESTÍN DE ARMAS ===
        /// <summary>EL EXP por rareza de las armas comidas.</summary>
        public long DevoracionExp = 0;

        /// <summary>LA FUERZA (armas melee: +0,35 % daño/punto).</summary>
        public int DevoracionFuerza = 0;

        /// <summary>LA PRISA (armas a distancia: +0,25 % velocidad/punto).</summary>
        public int DevoracionPrisa = 0;

        /// <summary>LA MIRADA (armas mágicas: +0,30 % crítico/punto).</summary>
        public int DevoracionMirada = 0;

        /// <summary>LA CORONA (armas de invocación: 1 ojo más cada 5).</summary>
        public int DevoracionCorona = 0;

        /// <summary>LA MORDIDA (las otras: +0,6 % empuje/punto).</summary>
        public int DevoracionMordida = 0;

        // === LAS ALMAS ÚNICAS (las armas especiales) ===
        public int AlmaIgnea = 0;        // +6 % prender/copia (tope 30 %)
        public int AlmaSalvaje = 0;      // +6 % envenenar/copia (tope 30 %)
        public int AlmaVampira = 0;      // +2 % robo de vida/copia (tope 8 %)
        public int CorazonEstelar = 0;   // +1,5 % crítico/copia (tope +7,5 %)
        public int AlmaVeloz = 0;        // +2 % velocidad/copia (tope +10 %)
        public int PunoTitan = 0;        // +12 % empuje/copia (tope +60 %)

        // ================================================================
        //  EL REGISTRO (solo el Grimorio del Eterno)
        // ================================================================
        public override bool AppliesToEntity(Item item, bool lateInstantiation)
        {
            try
            {
                return item.type == ModContent.ItemType
                    <global::AethonModPrueba.Content.Weapons.GrimorioEterno>();
            }
            catch { return false; }
        }

        // ================================================================
        //  v6.51.9 — EL PARÉNTESIS NACE CON EL LIBRO (la letra: «cuando
        //  agarre al grimorio dormido al llegar al inventario decia
        //  Grimorio del Eterno (Agil)»): dos curas de raíz —
        //  · EL LIBRO NUEVO ya viste su etiqueta de escalera al nacer al
        //    mundo («(Común)» — la peor: así empieza; el nombre la lleva
        //    puesta desde el primer instante, en el chat de recogida y en
        //    todas partes — GrimorioEterno la mantiene fresca por nivel).
        //  · EL YUNQUE SE LE NIEGA: el libro no se reforja — su paréntesis
        //    es SU escalera, no la lotería de vanilla (los prefijos
        //    naturales ya los mata GrimorioEterno.PrefixChance).
        // ================================================================

        public override void OnSpawn(Item item, Terraria.DataStructures.IEntitySource source)
        {
            try
            {
                if (item == null || item.IsAir) return;
                // El nivel REAL del item clonado (si venía de un clon con
                // sus globals) o el 1 del recién nacido.
                var sl = item.GetGlobalItem<FragmentoDeNivel>();
                int nivel = sl?.Level ?? 1;
                int idx = global::AethonModPrueba.Content.Weapons.GrimorioEterno
                    .IndiceEtiqueta(nivel);
                string nombreBase = Terraria.Lang.GetItemNameValue(item.type);
                item.SetNameOverride(nombreBase + " (" +
                    global::AethonModPrueba.Content.Weapons.GrimorioEterno.NombreEtiqueta(idx) + ")");
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
        }

        // ================================================================
        //  v6.51.10 — LA ESCENA DEL YUNQUE (la letra del usuario: «El
        //  Duende Chapucero no puede reforjar el grimorio, cuando
        //  intentas darselo el debe tener un dialogo en donde se asusta
        //  y no quiere ni tocarlo, le da miedo a un nivel
        //  indescriptible y el grimorio del eterno se burla de ello en
        //  ese momento y lo menosprecia jajajaja»): el click en
        //  REFORJAR con el Eterno en el yunque dispara EL PÁNICO — la
        //  línea de chat del duende cambia AHORA (Miedo1..4) y el libro
        //  SUENA A RISA (LaBurlaDelEterno). El Eterno NO se reforja
        //  JAMÁS: su paréntesis es SU REFORJA VIVA (la escalera de los
        //  modificadores mágicos cada 33 niveles — GrimorioEterno
        //  .LaReforja), no la lotería del yunque.
        // ================================================================
        public override bool CanReforge(Item item)
        {
            try
            {
                if (Main.InReforgeMenu && !Main.dedServ && Main.netMode != 2)
                {
                    // EL DUENDE SE ASUSTA (su línea de la ventana de
                    // diálogo cambia en el acto: no quiere NI tocarlo).
                    Main.npcChatText = Terraria.Localization.Language.GetTextValue(
                        "Mods.AethonModPrueba.Duende.Miedo" + Main.rand.Next(1, 5));
                    // Y EL ETERNO SE BURLA DE ÉL (en ese momento — lo menosprecia).
                    PuebloChismesNPC.LaBurlaDelEterno();
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
            return false;
        }

        // ================================================================
        //  v6.51.12 — LA PRESENCIA DEL LIBRO (la letra del usuario: «el
        //  daño aumentando por el festin… debe de tambien estar ligado
        //  al grimorio del eterno, aunque sea el jugador quien se coma
        //  1000 esencias corruptas solo con el grimorio se activa ese
        //  poder y es lo mismo con todas las stats que da el grimorio,
        //  solo mientras se use el grimorio o este en el inventario se
        //  activan para el jugador, si esta seleccionado el jugador
        //  tiene todo el poder del grimorio, si no esta seleccionado o
        //  esta guardado en el inventario el jugador solo obtiene 25%
        //  del poder del grimorio, si el grimorio esta guardado en
        //  cualquier tipo de cofre o este fue botado a la basura
        //  entonces el jugador no obtiene nada del poder del grimorio»).
        //  LA ÚNICA VERDAD de la presencia: EN LA MANO = 1,0 · EN EL
        //  INVENTARIO (cualquier slot, o al cursor) = 0,25 · NADA
        //  (cofre, hucha, vaulta, basura, suelo) = 0. TODAS las stats
        //  que el libro da al portador multiplican por aquí.
        // ================================================================

        /// <summary>EL FACTOR DE PRESENCIA del libro: 1,0 seleccionado ·
        /// 0,25 en el inventario · 0,0 en ningún sitio que cuente.</summary>
        public static float FactorDelLibro(Player p)
        {
            if (p == null || !p.active) return 0f;
            int eterno = ModContent.ItemType
                <global::AethonModPrueba.Content.Weapons.GrimorioEterno>();

            // 1) EN LA MANO (seleccionado): TODO el poder.
            Item mano = p.HeldItem;
            if (mano != null && !mano.IsAir && mano.type == eterno) return 1f;

            // 2) AL CURSOR (moverlo entre slots también es "tenerlo"):
            //    solo el libro del jugador LOCAL viaja por SU cursor.
            if (p == Main.LocalPlayer && Main.mouseItem != null &&
                !Main.mouseItem.IsAir && Main.mouseItem.type == eterno)
                return 0.25f;

            // 3) EN EL INVENTARIO (hotbar o bolsa profunda): 25 %.
            for (int k = 0; k < 58; k++)
            {
                Item it = p.inventory[k];
                if (it != null && !it.IsAir && it.type == eterno) return 0.25f;
            }

            // 4) COFRE · HUCHA · VAULTA · BASURA · SUELO: NADA.
            return 0f;
        }

        // ================================================================
        //  v6.51.12 — EL LAZO DE LA SOMBRA DE LA PÁGINA (la letra: «algo
        //  importante, el grimorio no se puede dejar caer tan facilmente,
        //  si el jugador deja caer el grimorio y se aleja a mas de 20px
        //  el grimorio usa la sombra de la pagina para pegarse al
        //  jugador y volver a entrar a su inventario, si el inventario
        //  esta lleno el grimorio deja caer un item aleatorio y entra
        //  el grimorio»). El Eterno caído al suelo JAMÁS se queda: al
        //  20 px de su portador la SOMBRA SE ESTIRA y lo ARRASTRA de
        //  vuelta — y si la bolsa está llena, expulsa un item al azar
        //  y entra él. (En el cofre y en la basura sí se queda: ahí el
        //  poder apaga — la letra lo permite a propósito.)
        // ================================================================

        /// <summary>El umbral de la letra: a 20 px la sombra ya agarra.</summary>
        private const float LazoUmbral = 20f;

        /// <summary>La velocidad del arrastre (px/t del vuelo de vuelta).</summary>
        private const float LazoVelocidad = 15f;

        /// <summary>v6.52.2 — LA PACIENCIA DE LA SOMBRA (la letra: «esto
        /// sucede muy rapido, deberia demorar al menos 5 segundos para
        /// que suceda»): el libro caído DESCANSA en el suelo CINCO
        /// SEGUNDOS enteros antes de que la sombra se estire — el
        /// jugador puede verlo ahí, tocarlo, recogerlo a mano; solo tras
        /// la paciencia la página vuelve a por él.</summary>
        private const int LazoPaciencia = 300;   // 5 s × 60 t

        public override void PostUpdate(Item item)
        {
            try
            {
                if (item == null || item.IsAir || Main.gameMenu) return;

                // v6.52.2 — LA PACIENCIA: el reloj nace con el item al
                // caer; mientras no cumpla los 5 segundos, la sombra NO
                // se estira (el libro yace — la letra cumplida).
                if (item.timeSinceItemSpawned < LazoPaciencia) return;

                // EL PORTADOR MÁS CERCANO (el que lo soltó, en la
                // práctica): el libro se pega a QUIEN lo tenga encima.
                Player cercano = null;
                float mejor = float.MaxValue;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player pl = Main.player[i];
                    if (pl == null || !pl.active || pl.dead) continue;
                    float d = Vector2.DistanceSquared(pl.Center, item.Center);
                    if (d < mejor) { mejor = d; cercano = pl; }
                }
                if (cercano == null) return;

                float dist = System.MathF.Sqrt(mejor);

                // (NI EL SHIMMER LO SUELTA: la sombra lo pesca hasta de
                // la piscina — el libro no sabe nadar, sabe volver.)
                if (dist <= LazoUmbral)
                {
                    // AÚN A LOS PIES (≤20 px): espera quieta — la sombra
                    // ya la sostiene (frena el rebote del drop).
                    item.velocity *= 0.90f;
                    return;
                }

                // > 20 PX: LA SOMBRA SE ESTIRA Y LO ARRASTRA (la velocidad
                // se REESCRIBE cada tick: la gravedad no opina).
                Vector2 hacia = cercano.Center - item.Center;
                if (hacia.LengthSquared() > 0.01f)
                {
                    hacia.Normalize();
                    item.velocity = Vector2.Lerp(item.velocity, hacia * LazoVelocidad, 0.28f);
                }

                // LA LLEGADA: entra al inventario (con expulsion si está lleno).
                // v6.241 — LA VUELTA A CASA ES DE LA AUTORIDAD: en un cliente
                //     el ítem del suelo pertenece al servidor (es SU copia del
                //     inventario la que recibe el libro) — allí PostUpdate
                //     sólo arrastra el efecto visual de la sombra y espera a
                //     que llegue la copia buena del servidor.
                if ((dist < 36f || item.Hitbox.Intersects(cercano.Hitbox)) &&
                    Main.netMode != NetmodeID.MultiplayerClient)
                    DevolverAlInventario(cercano, item);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
        }

        /// <summary>LA VUELTA A CASA: el libro ENTRA al inventario del
        /// portador — y si la bolsa está LLENA, deja caer un item
        /// aleatorio de la bolsa profunda y toma su sitio (la letra).</summary>
        private static void DevolverAlInventario(Player p, Item item)
        {
            // 1) Un slot libre (primero el hotbar — que esté a mano).
            int libre = -1;
            for (int k = 0; k < 50; k++)
            {
                if (p.inventory[k] == null || p.inventory[k].IsAir) { libre = k; break; }
            }

            // 2) ¿BOLSA LLENA? EL LIBRO EXPULSA UN ITEM AL AZAR (de la
            //    bolsa profunda 10..49 — jamás del hotbar ni de las
            //    monedas) y toma su lugar (la letra: «deja caer un item
            //    aleatorio y entra el grimorio»).
            if (libre < 0)
            {
                libre = 10 + Main.rand.Next(40);
                Item sacado = p.inventory[libre].Clone();
                // el expulsado cae al mundo a los pies del portador
                int caido = Item.NewItem(p.GetSource_Misc("LazoDelEterno"),
                    p.Center, sacado, noBroadcast: false);
                if (Main.netMode == NetmodeID.Server && caido >= 0)
                    NetMessage.SendData(MessageID.SyncItem, -1, -1, null, caido);
            }

            // 3) EL LIBRO ENTRA (con SU alma — el clon lleva los globals).
            p.inventory[libre] = item.Clone();

            // 4) El item del mundo MUERE (en todas las pantallas).
            int idx = System.Array.IndexOf(Main.item, item);
            item.TurnToAir();
            if (idx >= 0 && Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncItem, -1, -1, null, idx);

            // 5) EL TEATRO DE LA VUELTA: chispas de sombra + el trago.
            if (!Main.dedServ)
            {
                for (int k = 0; k < 16; k++)
                {
                    Dust d = Dust.NewDustPerfect(p.Center, DustID.Shadowflame,
                        new Vector2(Main.rand.NextFloat(-2.4f, 2.4f),
                            Main.rand.NextFloat(-3.4f, 0.4f)), 150,
                        new Color(140, 60, 210), 1f);
                    d.noGravity = true;
                }
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item113.WithPitchOffset(-0.35f), p.Center);
            }

            // 6) EL AVISO (el libro nunca se despide en silencio).
            if (p.whoAmI == Main.myPlayer && !Main.dedServ)
            {
                Main.NewText(Terraria.Localization.Language.GetTextValue(
                    "Mods.AethonModPrueba.Despertar.LazoDevuelto"),
                    new Color(196, 138, 255));
            }
        }

        // ================================================================
        //  v6.51.12 — EL DIBUJO DEL LAZO: mientras el libro caído vuelve
        //  (o espera a los pies), LA SOMBRA DE LA PÁGINA lo tiene
        //  agarrado — un tentáculo fino de tinta viva desde el portador
        //  hasta la tapa, con su bruma y sus ojos entornados.
        // ================================================================
        public override bool PreDrawInWorld(Item item, SpriteBatch spriteBatch,
            Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            try
            {
                if (Main.gameMenu) return true;
                // ¿Hay portador a la vista con el lazo activo (>0 px)?
                Player cercano = null;
                float mejor = float.MaxValue;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player pl = Main.player[i];
                    if (pl == null || !pl.active || pl.dead) continue;
                    float d = Vector2.DistanceSquared(pl.Center, item.Center);
                    if (d < mejor) { mejor = d; cercano = pl; }
                }
                if (cercano == null) return true;
                float dist = System.MathF.Sqrt(mejor);
                if (dist <= 0.5f || dist > 1200f) return true;  // muy lejos: el lazo no llega (y no se ve)

                VFXCore.CerrarLoteSiAbierto();
                try
                {
                    float tiempo = Main.GlobalTimeWrappedHourly;
                    int semilla = 9001 + (int)(dist * 0.5f);
                    Vector2 raiz = cercano.MountedCenter;

                    // LA SOMBRA FINA: columna viva del portador al libro
                    // v6.151 — LA SOMBRA DE PÁGINA LISA (la letra: «a la
                    //     sombra de la pagina del grimorio del eterno,
                    //     sacale los colmillos y los ojitos, el resto
                    //     dejalo tal cual esta, esto es solo un cambio
                    //     estetico»): el lazo del Eterno es TINTA PURA —
                    //     Masa en modo liso (sin espinas de hueso, sin
                    //     ventosas) y SIN los ojos entornados. Queda la
                    //     masa que fluye con SU bruma — el resto igual.
                    Vector2[] col = LibreriaDeSombras.ColumnaViva(raiz, item.Center,
                        tiempo, semilla, 10, 0.22f, gancho: 0.4f);
                    LibreriaDeSombras.Masa(col, 3f, 6f, 0.55f, semilla, tiempo,
                        grosorCentro: 12f, lisa: true);
                    LibreriaDeSombras.BrumaColumna(col, 18f, 0.30f, tiempo, semilla, 7);
                }
                catch { VFXCore.CerrarLoteSiAbierto(); }
                VFXCore.ReabrirLoteVanilla();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
            return true;   // el sprite del libro lo dibuja vanilla
        }

        // ================================================================
        //  EL GRIMORIO ACTIVO (el que manda: el de la MANO primero — si
        //  no, el primero del inventario). Los poderes, los ojos y el
        //  despertar leen SIEMPRE el libro ACTIVO del portador.
        // ================================================================
        public static Item Activo(Player p)
        {
            if (p == null || !p.active) return null;
            int eterno = ModContent.ItemType
                <global::AethonModPrueba.Content.Weapons.GrimorioEterno>();
            Item mano = p.HeldItem;
            if (mano != null && !mano.IsAir && mano.type == eterno) return mano;
            for (int k = 0; k < 58; k++)
            {
                Item it = p.inventory[k];
                if (it != null && !it.IsAir && it.type == eterno) return it;
            }
            return null;
        }

        /// <summary>El alma de ESTE item (o null si no es un Eterno).</summary>
        public static AlmaEternoGlobalItem De(Item item)
        {
            try
            {
                if (item == null || item.IsAir) return null;
                if (item.type != ModContent.ItemType
                    <global::AethonModPrueba.Content.Weapons.GrimorioEterno>())
                    return null;
                return item.GetGlobalItem<AlmaEternoGlobalItem>();
            }
            catch { return null; }
        }

        /// <summary>El nivel de despertar de ESTE item (0 si no es Eterno).</summary>
        public static int NivelDe(Item item)
        {
            var a = De(item);
            if (a == null) return 0;
            return System.Math.Clamp(a.NivelDespertar, 0,
                Content.Systems.DespertarGrimorio.NivelMax);
        }

        // ================================================================
        //  LOS BONUS DE ESTE LIBRO (los mismos números de siempre — ahora
        //  leídos del ITEM, no del jugador)
        // ================================================================

        /// <summary>EL BONUS DE DAÑO por las esencias devoradas (0,1 %
        /// por esencia, tope suave 500 %). v6.51.11 — MUERTO COMO BONUS
        /// DEL LIBRO (la letra: «las esencias consumidas por el grimorio
        /// no cuentan para el aumento general de daño, solo cuentan
        /// para su despertar»): el campo vive solo para la MIGRACIÓN de
        /// los libros viejos (DespertarGrimorioSistema.MigrarViejoPoder
        /// lo pasa al portador y lo deja en 0 para siempre) — este
        /// cálculo ya no lo lee nadie.</summary>
        public static float BonusDanoDevorado(Item eterno)
        {
            return 0f;
        }

        /// <summary>EL DAÑO DEL FESTÍN DE ARMAS: fuerza + EXP (tope +45 %).</summary>
        public static float BonusDanoArmasDevoradas(Item eterno)
        {
            var a = De(eterno);
            if (a == null) return 0f;
            return System.Math.Min(a.DevoracionFuerza * 0.0035f +
                System.Math.Min(a.DevoracionExp * 0.0002f, 0.40f), 0.45f);
        }

        /// <summary>LA VELOCIDAD DEL FESTÍN: prisa + alma veloz (tope +35 %).</summary>
        public static float BonusVelocidadArmasDevoradas(Item eterno)
        {
            var a = De(eterno);
            return a == null ? 0f
                : System.Math.Min(a.DevoracionPrisa * 0.0025f + a.AlmaVeloz * 0.02f, 0.35f);
        }

        /// <summary>EL CRÍTICO DEL FESTÍN: mirada + corazón estelar (tope +30 %).</summary>
        public static float BonusCritArmasDevoradas(Item eterno)
        {
            var a = De(eterno);
            return a == null ? 0f
                : System.Math.Min(a.DevoracionMirada * 0.0030f + a.CorazonEstelar * 0.015f, 0.30f);
        }

        /// <summary>EL EMPUJE DEL FESTÍN: mordida + puño titán (tope +75 %).</summary>
        public static float BonusEmpujeArmasDevoradas(Item eterno)
        {
            var a = De(eterno);
            return a == null ? 0f
                : System.Math.Min(a.DevoracionMordida * 0.006f + a.PunoTitan * 0.12f, 0.75f);
        }

        /// <summary>LOS OJOS DE LA CORONA del festín (1 por cada 5 armas de
        /// invocación comidas, tope +3).</summary>
        public static int OjosCoronaDevorados(Item eterno)
        {
            var a = De(eterno);
            return a == null ? 0 : System.Math.Min(a.DevoracionCorona / 5, 3);
        }

        /// <summary>LOS OJOS EXTRA por el poder devorado (+1 cada 75, tope
        /// +3). v6.51.11 — MUERTO con el poder devorado (la letra: lo que
        /// el libro come SOLO despierta): el método queda para la forma —
        /// ya no lo lee nadie.</summary>
        public static int OjosExtraDevorados(Item eterno)
        {
            return 0;
        }

        /// <summary>EL ROBO DE VIDA del alma vampírica (+2 %/copia, tope 8 %).</summary>
        public static float RoboVidaAlmas(Item eterno)
        {
            var a = De(eterno);
            return a == null ? 0f : System.Math.Min(a.AlmaVampira * 0.02f, 0.08f);
        }

        /// <summary>LA PROBABILIDAD DE PRENDER del alma ígnea (+6 %/copia, tope 30 %).</summary>
        public static float ProbIgnea(Item eterno)
        {
            var a = De(eterno);
            return a == null ? 0f : System.Math.Min(a.AlmaIgnea * 0.06f, 0.30f);
        }

        /// <summary>LA PROBABILIDAD DE ENVENENAR del alma salvaje (+6 %/copia, tope 30 %).</summary>
        public static float ProbSalvaje(Item eterno)
        {
            var a = De(eterno);
            return a == null ? 0f : System.Math.Min(a.AlmaSalvaje * 0.06f, 0.30f);
        }

        // ================================================================
        //  LA PERSISTENCIA (por ITEM — el .plr guarda el item con SU alma)
        // ================================================================
        public override void SaveData(Item item, TagCompound tag)
        {
            // ARMADURA (el patrón de FragmentoDeNivel.SaveData): ItemIO
            // llama sin try/catch y corre en la cadena del guardado.
            try
            {
                if (NivelDespertar > 0) tag["almaDespertar"] = NivelDespertar;
                tag["almaManifestacion"] = ManifestacionVivida;
                // v6.189 — la cuarentena de las sombras del despertar (remanente en ticks)
                if (SombraCuarentenaRestante > 0) tag["almaSombraCuarentena"] = SombraCuarentenaRestante;
                // v6.150 — LA FORMA ETERNA DEL LIBRO (partes + escupida).
                if (FormasPartes > 0) tag["almaFormasPartes"] = FormasPartes;
                tag["almaFormaEscupida"] = FormaEscupida;
                if (PetDelDespertar) tag["almaPet"] = true;
                // v6.153 — LAS SOMBRAS DE LA PÁGINA (las gastadas viajan
                // con el libro).
                if (SombrasGastadas > 0) tag["almaSombrasGastadas"] = SombrasGastadas;
                if (DevoracionPoder > 0) tag["almaPoder"] = DevoracionPoder;
                // v6.51.11 — LA MESA DEL DESPERTAR (los contadores
                // parciales del peldaño vivo: la comida se sirve en el
                // suelo y el libro come solo lo que le falta).
                if (OfrendaEsencias > 0) tag["almaOfrendaEsencias"] = OfrendaEsencias;
                // v6.185 — LAS ESTRELLAS FUGACES del peldaño (tope 1.000).
                if (OfrendaEstrellas > 0) tag["almaOfrendaEstrellas"] = OfrendaEstrellas;
                if (OfrendaMonedas > 0L) tag["almaOfrendaMonedas"] = OfrendaMonedas;
                if (OfrendaMineral > 0) tag["almaOfrendaMineral"] = OfrendaMineral;
                // v6.89 — LA MESA NUEVA: el grupo bloqueado (-1 = aún
                //     ninguno) viaja SIEMPRE con su clave v2 (los saves
                //     viejos sin v2 se migran al cargar).
                tag["almaOfrendaMineralGrupo2"] = OfrendaMineralGrupo;
                if (OfrendaArma) tag["almaOfrendaArma"] = true;
                // v6.86 — EL LIBRO CORRUPTO + EL ALTAR DE OFRENDAS.
                if (LibroCorruptoConsumido) tag["almaLibroCorrupto"] = true;
                if (DevoracionExp > 0) tag["almaExp"] = DevoracionExp;
                if (DevoracionFuerza > 0) tag["almaFuerza"] = DevoracionFuerza;
                if (DevoracionPrisa > 0) tag["almaPrisa"] = DevoracionPrisa;
                if (DevoracionMirada > 0) tag["almaMirada"] = DevoracionMirada;
                if (DevoracionCorona > 0) tag["almaCorona"] = DevoracionCorona;
                if (DevoracionMordida > 0) tag["almaMordida"] = DevoracionMordida;
                if (AlmaIgnea > 0) tag["almaIgnea"] = AlmaIgnea;
                if (AlmaSalvaje > 0) tag["almaSalvaje"] = AlmaSalvaje;
                if (AlmaVampira > 0) tag["almaVampira"] = AlmaVampira;
                if (CorazonEstelar > 0) tag["almaEstelar"] = CorazonEstelar;
                if (AlmaVeloz > 0) tag["almaVeloz"] = AlmaVeloz;
                if (PunoTitan > 0) tag["almaPuno"] = PunoTitan;
                // v6.93 — EL BANCO DEL DEVORO (retroactivo).
                if (BancoMonedas > 0) tag["bancoMonedas"] = BancoMonedas;
                if (BancoMonedasCobrado > 0) tag["bancoMonedasCobrado"] = BancoMonedasCobrado;
                if (BancoItems.Count > 0)
                {
                    var lista = new List<TagCompound>();
                    foreach (var kv in BancoItems)
                        lista.Add(new TagCompound { ["t"] = kv.Key, ["n"] = kv.Value });
                    tag["bancoItems"] = lista;
                }
                if (BancoItemsCobrado.Count > 0)
                {
                    var listaC = new List<TagCompound>();
                    foreach (var kv in BancoItemsCobrado)
                        listaC.Add(new TagCompound { ["t"] = kv.Key, ["n"] = kv.Value });
                    tag["bancoItemsCobrado"] = listaC;
                }
                Arsenal?.Guardar(tag);                            // v6.232 — el Arsenal del Grimorio viaja con el libro
                if (AnillosAvisoVivido) tag["almaAnillosAviso"] = true;   // v6.218 — se leía pero nunca se guardaba
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
        }

        public override void LoadData(Item item, TagCompound tag)
        {
            try
            {
                NivelDespertar = System.Math.Max(0, System.Math.Min(
                    Content.Systems.DespertarGrimorio.NivelMax,
                    tag.GetInt("almaDespertar")));
                ManifestacionVivida = tag.GetBool("almaManifestacion");
                (Arsenal ?? (Arsenal = new global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio())).Cargar(tag);   // v6.232 — el Arsenal del Grimorio
                // v6.189 — el remanente de la cuarentena de las sombras (saves viejos: 0)
                // v6.191 (N7) — RECORTADO AL PLAZO DE LA CASA: los .plr de la v6.190
                //     traen hasta 36.300 ticks (los 10 minutos viejos); sin este
                //     recorte el libro cargaba con 10 minutos de cerradura y las
                //     sombras del despertar «no aparecían» nada más entrar.
                SombraCuarentenaRestante = System.Math.Max(0, System.Math.Min(
                    Content.Weapons.GrimorioEterno.CuarentenaSombraTicks,
                    tag.GetInt("almaSombraCuarentena")));
                // v6.150 — LA FORMA ETERNA DEL LIBRO (saves viejos sin las
                // claves: el grimorio nace sin partes — la migración del
                // jugador la rellena una sola vez).
                FormasPartes = System.Math.Max(0, System.Math.Min(12, tag.GetInt("almaFormasPartes")));
                FormaEscupida = tag.GetBool("almaFormaEscupida");
                AnillosAvisoVivido = tag.GetBool("almaAnillosAviso");
                PetDelDespertar = tag.GetBool("almaPet");
                // v6.153 — LAS SOMBRAS DE LA PÁGINA.
                SombrasGastadas = System.Math.Max(0, System.Math.Min(999, tag.GetInt("almaSombrasGastadas")));
                DevoracionPoder = System.Math.Max(0, System.Math.Min(999999, tag.GetInt("almaPoder")));
                // v6.51.11 — LA MESA DEL DESPERTAR (contadores parciales).
                OfrendaEsencias = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaOfrendaEsencias")));
                // v6.185 — LAS ESTRELLAS FUGACES (ausente = 0: el guardado viejo
                //     estrena su peldaño sin estrellas comidas).
                OfrendaEstrellas = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaOfrendaEstrellas")));
                OfrendaMonedas = System.Math.Max(0L, System.Math.Min(9_999_999L, tag.GetLong("almaOfrendaMonedas")));
                OfrendaMineral = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaOfrendaMineral")));
                // v6.89 — LA MIGRACIÓN DE LA MESA: saves VIEJOS (sin la
                //     clave v2) traían el índice de la MEZCLA v6.88 (0..
                //     length: la ofrenda eran TODOS los grupos) — bajo el
                //     modelo nuevo (UNA opción bloqueada) esas cuentas no
                //     significan nada: el material del peldaño vivo
                //     renace limpio (el arma y las esencias/monedas
                //     siguen como estaban: su modelo no cambió).
                if (tag.ContainsKey("almaOfrendaMineralGrupo2"))
                {
                    int g2 = tag.GetInt("almaOfrendaMineralGrupo2");
                    OfrendaMineralGrupo = System.Math.Max(-1, System.Math.Min(9, g2));
                }
                else
                {
                    OfrendaMineralGrupo = -1;   // la mesa nueva nace sin bloqueo
                    if (OfrendaMineral > 0) OfrendaMineral = 0;   // y sin cuentas viejas
                }
                OfrendaArma = tag.GetBool("almaOfrendaArma");
                // v6.86 — EL LIBRO CORRUPTO + EL ALTAR DE OFRENDAS.
                LibroCorruptoConsumido = tag.GetBool("almaLibroCorrupto");
                DevoracionExp = System.Math.Max(0L, System.Math.Min(999999999L, tag.GetLong("almaExp")));
                DevoracionFuerza = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaFuerza")));
                DevoracionPrisa = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaPrisa")));
                DevoracionMirada = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaMirada")));
                DevoracionCorona = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaCorona")));
                DevoracionMordida = System.Math.Max(0, System.Math.Min(9999, tag.GetInt("almaMordida")));
                AlmaIgnea = System.Math.Max(0, System.Math.Min(99, tag.GetInt("almaIgnea")));
                AlmaSalvaje = System.Math.Max(0, System.Math.Min(99, tag.GetInt("almaSalvaje")));
                AlmaVampira = System.Math.Max(0, System.Math.Min(99, tag.GetInt("almaVampira")));
                CorazonEstelar = System.Math.Max(0, System.Math.Min(99, tag.GetInt("almaEstelar")));
                AlmaVeloz = System.Math.Max(0, System.Math.Min(99, tag.GetInt("almaVeloz")));
                PunoTitan = System.Math.Max(0, System.Math.Min(99, tag.GetInt("almaPuno")));
                // v6.93 — EL BANCO DEL DEVORO (los saves viejos no lo
                //     traen: nace vacío — el retroactivo cuenta desde
                //     HOY, lo devorado antes no queda registrado en
                //     ningún sitio y no se inventa).
                BancoMonedas = System.Math.Max(0L, System.Math.Min(9_999_999_999L, tag.GetLong("bancoMonedas")));
                BancoMonedasCobrado = System.Math.Max(0L, System.Math.Min(9_999_999_999L, tag.GetLong("bancoMonedasCobrado")));
                BancoItems.Clear();
                foreach (TagCompound tB in tag.GetList<TagCompound>("bancoItems"))
                {
                    int tT = tB.GetInt("t");
                    long tN = System.Math.Max(0L, System.Math.Min(9_999_999L, tB.GetLong("n")));
                    if (tT > 0 && tN > 0) BancoItems[tT] = tN;
                }
                BancoItemsCobrado.Clear();
                foreach (TagCompound tC in tag.GetList<TagCompound>("bancoItemsCobrado"))
                {
                    int cT = tC.GetInt("t");
                    long cN = System.Math.Max(0L, System.Math.Min(9_999_999L, tC.GetLong("n")));
                    if (cT > 0 && cN > 0) BancoItemsCobrado[cT] = cN;
                }
            }
            catch
            {
                NivelDespertar = 0;
                PetDelDespertar = false;
                DevoracionPoder = 0;
                OfrendaEsencias = 0;
                OfrendaEstrellas = 0;
                OfrendaMonedas = 0L;
                OfrendaMineral = 0;
                OfrendaArma = false;
                LibroCorruptoConsumido = false;
                DevoracionExp = 0;
                DevoracionFuerza = 0;
                DevoracionPrisa = 0;
                DevoracionMirada = 0;
                DevoracionCorona = 0;
                DevoracionMordida = 0;
                AlmaIgnea = 0;
                AlmaSalvaje = 0;
                AlmaVampira = 0;
                CorazonEstelar = 0;
                AlmaVeloz = 0;
                PunoTitan = 0;
                BancoMonedas = 0L;
                BancoMonedasCobrado = 0L;
                BancoItems.Clear();
                BancoItemsCobrado.Clear();
            }
        }

        // ================================================================
        //  EL CABLE (MP: el alma viaja con el item — los inventarios y el
        //  suelo sincronizan el item con SUS datos)
        // ================================================================
        public override void NetSend(Item item, BinaryWriter writer)
        {
            try
            {
                writer.Write((byte)8);                    // versión del alma (v6.218: el aviso de los anillos · v6.233: la inteligencia del ataque del libro)
                writer.Write(NivelDespertar);
                writer.Write(PetDelDespertar);
                // v6.150 — LA FORMA ETERNA DEL LIBRO (partes + escupida
                // viajan con el item por el cable).
                writer.Write(FormasPartes);
                writer.Write(FormaEscupida);
                writer.Write(DevoracionPoder);
                // v6.51.11 — LA MESA DEL DESPERTAR (contadores parciales
                // del peldaño vivo — los tooltips del portador los leen).
                writer.Write(OfrendaEsencias);
                writer.Write(OfrendaEstrellas);   // v6.185 — las estrellas del peldaño
                writer.Write(OfrendaMonedas);
                writer.Write(OfrendaMineral);
                writer.Write(OfrendaArma);
                // v6.86 — EL LIBRO CORRUPTO + EL ALTAR DE OFRENDAS.
                writer.Write(LibroCorruptoConsumido);
                writer.Write(DevoracionExp);
                writer.Write(DevoracionFuerza);
                writer.Write(DevoracionPrisa);
                writer.Write(DevoracionMirada);
                writer.Write(DevoracionCorona);
                writer.Write(DevoracionMordida);
                writer.Write(AlmaIgnea);
                writer.Write(AlmaSalvaje);
                writer.Write(AlmaVampira);
                writer.Write(CorazonEstelar);
                writer.Write(AlmaVeloz);
                writer.Write(PunoTitan);
                // v6.89 — la MESA NUEVA: 255 = sin grupo bloqueado (-1).
                writer.Write((byte)(OfrendaMineralGrupo < 0 ? 255 : OfrendaMineralGrupo));
                // v6.93 — EL BANCO DEL DEVORO (viaja con el item por el cable).
                writer.Write(BancoMonedas);
                writer.Write(BancoMonedasCobrado);
                writer.Write((byte)Math.Min(255, BancoItems.Count));
                foreach (var kv in BancoItems)
                {
                    writer.Write(kv.Key);
                    writer.Write(kv.Value);
                }
                writer.Write((byte)Math.Min(255, BancoItemsCobrado.Count));
                foreach (var kv in BancoItemsCobrado)
                {
                    writer.Write(kv.Key);
                    writer.Write(kv.Value);
                }
                writer.Write(AnillosAvisoVivido);   // v6.218 — el aviso de los anillos viaja con el libro
                Arsenal?.Enviar(writer);              // v6.232 — el Arsenal del Grimorio viaja con el libro (versión 7)
            }
            catch { writer.Write((byte)0); }
        }

        public override void NetReceive(Item item, BinaryReader reader)
        {
            try
            {
                byte ver = reader.ReadByte();
                if (ver < 1) return;
                NivelDespertar = System.Math.Max(0, System.Math.Min(
                    Content.Systems.DespertarGrimorio.NivelMax, reader.ReadInt32()));
                PetDelDespertar = reader.ReadBoolean();
                // v6.150 — LA FORMA ETERNA DEL LIBRO: viaja DESPUÉS del
                // pet en TODA versión ≥1 (los peers viejos no existen —
                // mismatches de versión de mod no se soportan).
                FormasPartes = System.Math.Max(0, System.Math.Min(12, reader.ReadInt32()));
                FormaEscupida = reader.ReadBoolean();
                DevoracionPoder = System.Math.Max(0, reader.ReadInt32());
                if (ver >= 2)
                {
                    // v6.51.11 — LA MESA DEL DESPERTAR.
                    OfrendaEsencias = System.Math.Max(0, reader.ReadInt32());
                    OfrendaEstrellas = System.Math.Max(0, reader.ReadInt32());   // v6.185
                    OfrendaMonedas = System.Math.Max(0L, reader.ReadInt64());
                    OfrendaMineral = System.Math.Max(0, reader.ReadInt32());
                    OfrendaArma = reader.ReadBoolean();
                }
                if (ver >= 3)
                {
                    // v6.86 — EL LIBRO CORRUPTO + EL ALTAR DE OFRENDAS.
                    LibroCorruptoConsumido = reader.ReadBoolean();
                }
                DevoracionExp = System.Math.Max(0L, reader.ReadInt64());
                DevoracionFuerza = System.Math.Max(0, reader.ReadInt32());
                DevoracionPrisa = System.Math.Max(0, reader.ReadInt32());
                DevoracionMirada = System.Math.Max(0, reader.ReadInt32());
                DevoracionCorona = System.Math.Max(0, reader.ReadInt32());
                DevoracionMordida = System.Math.Max(0, reader.ReadInt32());
                AlmaIgnea = System.Math.Max(0, reader.ReadInt32());
                AlmaSalvaje = System.Math.Max(0, reader.ReadInt32());
                AlmaVampira = System.Math.Max(0, reader.ReadInt32());
                CorazonEstelar = System.Math.Max(0, reader.ReadInt32());
                AlmaVeloz = System.Math.Max(0, reader.ReadInt32());
                PunoTitan = System.Math.Max(0, reader.ReadInt32());
                if (ver >= 4)
                {
                    // v6.89 — la MESA NUEVA: 255 = sin grupo bloqueado
                    //     (el índice de la mezcla v6.88 murió).
                    int g = reader.ReadByte();
                    OfrendaMineralGrupo = g >= 200 ? -1 : g;
                }
                if (ver >= 5)
                {
                    // v6.93 — EL BANCO DEL DEVORO.
                    BancoMonedas = System.Math.Max(0L, reader.ReadInt64());
                    BancoMonedasCobrado = System.Math.Max(0L, reader.ReadInt64());
                    int nI = reader.ReadByte();
                    BancoItems.Clear();
                    for (int k = 0; k < nI; k++)
                    {
                        int tT = reader.ReadInt32();
                        long tN = System.Math.Max(0L, reader.ReadInt64());
                        if (tT > 0 && tN > 0) BancoItems[tT] = tN;
                    }
                    int nC = reader.ReadByte();
                    BancoItemsCobrado.Clear();
                    for (int k = 0; k < nC; k++)
                    {
                        int cT = reader.ReadInt32();
                        long cN = System.Math.Max(0L, reader.ReadInt64());
                        if (cT > 0 && cN > 0) BancoItemsCobrado[cT] = cN;
                    }
                }
                if (ver >= 6)
                    AnillosAvisoVivido = reader.ReadBoolean();   // v6.218 — el aviso de los anillos
                if (ver >= 8)   // v6.233 — desde la versión 8 el Arsenal viaja con un byte más (la inteligencia del ataque del libro)
                    (Arsenal ?? (Arsenal = new global::AethonModPrueba.Content.Weapons.Investigaciones.ArsenalDelGrimorio())).Recibir(reader);   // v6.232 — el Arsenal del Grimorio
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
        }
    }

    // ==================================================================
    //  v6.161 — EL RECUENTO DE SEGURIDAD (la autopsia de las sombras
    //  que no volvían: con despertar 120 y nivel 332 el cap ES 10
    //  (1 + 120/20 + 332/100) pero el usuario VEÍA 3 — siete sombras
    //  fugadas por los caminos de muerte que no devolvían el
    //  contador, acumuladas a lo largo de sesiones). LA RED DE
    //  SEGURIDAD: cada minuto, para CADA jugador con un Eterno, el
    //  contador de gastadas se corrige contando las sombras VIVAS de
    //  verdad en el mundo — las que viven en Main.projectile son las
    //  ÚNICAS que pueden tener un contador legítimamente gastado. Si
    //  el libro dice 7 gastadas y solo 0 viven: las 7 vuelven. Cura
    //  los libros YA dañados sin tocar a los sanos.
    // ==================================================================
    public class SombrasRecuentoSistema : ModSystem
    {
        private int _tick;

        public override void PostUpdateWorld()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            if (++_tick < 3600) return;   // cada minuto de juego
            _tick = 0;
            try
            {
                int tipoActual = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Sombras.SombraPaginaProyectil>();
                int tipoReserva = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Nervioso.SombraPaginaEterno>();
                foreach (Player p in Main.ActivePlayers)
                {
                    Item libro = AlmaEternoGlobalItem.Activo(p);
                    var alma = AlmaEternoGlobalItem.De(libro);
                    if (alma == null) continue;
                    // LAS SOMBRAS VIVAS de este portador (las dos
                    // pintas cuentan: la actual y la de reserva)
                    int vivas = 0;
                    for (int i = 0; i < Main.maxProjectiles; i++)
                    {
                        Projectile sp = Main.projectile[i];
                        if (sp == null || !sp.active || sp.owner != p.whoAmI) continue;
                        if (sp.type == tipoActual || sp.type == tipoReserva) vivas++;
                    }
                    // EL GASTO LEGÍTIMO = las vivas (una sombra viva es
                    // una sombra gastada; una muerta YA devolvió). Si el
                    // contador dice más, EL EXCESO ES FUGA → vuelve.
                    if (alma.SombrasGastadas > vivas)
                        alma.SombrasGastadas = vivas;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
        }
    }
}
