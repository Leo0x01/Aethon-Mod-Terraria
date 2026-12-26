using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  EL DESPERTAR DEL GRIMORIO (v6.51.0) — LA NUEVA PROGRESIÓN DEL
    //  ETERNO, DISEÑADA PARA NO ARRUINAR LA DE TERRARIA.
    //
    // LA LETRA DEL USUARIO: «esta nueva mecánica de corrupción funciona de
    // la siguiente forma… esta mecánica desbloquea los poderes del
    // grimorio» · «en vez de ser una mecánica llamada niveles de
    // corrupción… es mejor llamarlo niveles de despertar, así es esta es
    // la mecánica del despertar del grimorio» (el cambio de nombre a
    // último minuto: LORE — el grimorio DESPIERTA, no se corrompe).
    //
    // LA ESTRUCTURA (0..100 — v6.86):
    //  · SIEMPRE EMPIEZA EN NIVEL 0.
    //  · Para subir al nivel N se necesitan TRES ofrendas DEVORADAS
    //    (basta SOLTAR el arma corrupta con el Eterno SELECCIONADO):
    //      1. N Esencias Corruptas (más por nivel — el nivel 1 pide 1).
    //      2. DINERO creciente (10 de cobre en el nivel 1… hasta
    //         1 DE PLATINO en los niveles altos — la letra).
    //      3. UN ARMA CORRUPTA del peldaño de la progresión de Terraria
    //         de ese nivel — o su MINERAL ALTERNATIVO (el nivel 1:
    //         «1 espada corta de cobre corrupta o una espada larga de
    //         cobre» — minerales alternativos, los jefes, las armas
    //         que «a veces aparecen en un mundo sí y otro no»).
    //
    // LOS PODERES (los hitos de la letra — v6.86, redistribuidos en las
    //  CIEN puertas · histórico v6.51 entre paréntesis):
    //   10 (5) → MEJORA 1 de los ojos. 15 (7) → EL SOL RÚNICO COMBINADO
    //       (1 anillo, 2/min). 20 → EL GRIMORIO ESCUPE AL MINIGRIMORIO
    //       (la mascota, con cine — y v6.86: LA PUERTA DEL LIBRO
    //       CORRUPTO: el peldaño 20 exige además devorar 1 Libro
    //       Corrupto — el item raro de la mazmorra).
    //   30 (10) → LOS AGUJEROS NEGROS COMBINADOS (1/min).
    //   40 (15) → MEJORA 2. 50 (17) → el sol con 2 ANILLOS y 3/min.
    //   60 (25) → los agujeros ASCENDIDOS. 70 (30) → MEJORA 3.
    //   75 (35) → el sol de 3 ANILLOS y 4/min. 80 (40) → MEJORA 4.
    //   85 (45) → los agujeros 2/min. 90 (45) → EL SUPREMO/AURORA.
    //   100 (50) → LA IRA DE UN SER EXTERIOR (EL HAZ) — y con la letra
    //       nueva de la cima: Moon Lord vencido ≥ 5 veces y Aethon ≥ 1.
    //  Además CADA NIVEL: +1 % de daño a TODOS los tipos de daño del
    //  grimorio (mágico y de invocación — la letra: «consumir la esencia
    //  corrupta sigue aumentando un poquito el daño en %»).
    // ======================================================================
    public static class DespertarGrimorio
    {
        /// <summary>v6.86 — EL TOPE NUEVO: 100 (la letra: «creo que de
        /// ser necesario aumenta el nivel de Despertar a nivel 100 para
        /// un mejor progreso y reordena los requisitos necesarios para
        /// subir cada nivel de Despertar teniendo en cuenta la progresion
        /// natural de terraria con los items que se puedan obtener
        /// teniendo en cuenta el jefe en cuestion»: la escalera entera
        /// renació alineada — cada arma y cada lingote OBTENIBLE en la
        /// era de su jefe (nada de adamantita con el Rey Gelatina vivo).
        /// Historic: 50 (v6.51.0-v6.85).</summary>
        /// <summary>v6.142 — EL DESPERTAR A LOS CIENTO VEINTE (la letra:
        /// «entonces ahora el despertar tiene hasta 112 niveles, por lo
        /// tanto pero para no dejarlo en 112, demosle hasta nivel 120»):
        /// la cima de LA CAZA sigue en 100 (Aethon, la Ira) — y de 101 a
        /// 112 se construye LA FORMA ETERNA (una parte por nivel), y de
        /// 113 a 120 el PODER EXTRA (+10% de ataque por nivel, el coste
        /// sube 20% por nivel). NADA de puertas ni mesas de Devorar
        /// arriba del 100: SOLO esencias + monedas.</summary>
        public const int NivelMax = 120;

        /// <summary>La cima de LA CAZA (Aethon, la Ira — la Despertar 100):
        /// arriba de aquí el despertar ya no caza — solo CONSTRUYE.</summary>
        public const int NivelCaza = 100;

        /// <summary>El PRIMER peldaño de LA FORMA ETERNA (la letra:
        /// «cuando el despertar llegue a nivel 100, entonces comienza a
        /// desbloquear la forma del eterno»): 101-112, una parte por
        /// nivel.</summary>
        public const int NivelFormaInicio = 101;

        /// <summary>v6.144 — EL PELDAÑO DE LA MANIFESTACIÓN (la letra:
        /// «que el hito del nivel de despertar 120 sean las Alas Runicas
        /// y el Aura del Vacio, luego al llegar a nivel 120 de despertar
        /// es cuando ocurre la explosion de luz y debe ser aun mas grande
        /// que la anterior, por cierto al ser la explosion a nivel 120 la
        /// otra queda anulada, la correcta es a nivel 120, donde todos los
        /// requisitos se unen creando asi La Forma Eterna»): la 12ª parte
        /// — LAS ALAS RÚNICAS + EL AURA — nace al 120 y el ítem completo
        /// nace de la explosión de luz MÁS GRANDE. La explosión vieja del
        /// 112 queda ANULADA.</summary>
        public const int NivelManifestacion = 120;

        /// <summary>v6.241 — EL ÚLTIMO PELDAÑO DE LA FORMA ETERNA: la forma
        /// se construye de 101 a 112 (una parte por nivel, +4 % de ataque)
        /// y el PODER EXTRA corre de 113 a 120 (+10 % de ataque por nivel,
        /// coste ×1,20 por nivel). NivelManifestacion (120) es sólo el hito
        /// de la Manifestación: tomarlo como fin de la forma dejaba el daño
        /// y los costes planos desde el 113 (+180 % en total en vez del
        /// +228 % de la letra).</summary>
        public const int NivelFinDeLaForma = 112;

        /// <summary>v6.51.6 — EL DESPERTAR ES DEL LIBRO (la letra: «el
        /// despertar se comparte entre todos los grimorios, eso debe ser
        /// algo individual de cada grimorio del eterno»): el nivel vive
        /// EN EL ITEM (AlmaEternoGlobalItem) — esta lectura resuelve el
        /// GRIMORIO ACTIVO del portador (en la MANO primero; si no, el
        /// primero de su inventario).</summary>
        public static int NivelDe(Player p)
        {
            if (p == null || !p.active) return 0;
            return NivelDe(Globals.AlmaEternoGlobalItem.Activo(p));
        }

        /// <summary>v6.51.6 — El nivel de despertar de UN grimorio
        /// concreto (el item manda — cada libro es su propia escalera).</summary>
        public static int NivelDe(Item grimorio)
        {
            return Globals.AlmaEternoGlobalItem.NivelDe(grimorio);
        }

        /// <summary>El nivel SIGUIENTE (el de la ofrenda pendiente): si ya
        /// está en el tope, devuelve el tope (nadie ofrece al vacío).</summary>
        public static int NivelDespertarSiguiente(Player p)
        {
            int nivel = NivelDe(p);
            return nivel >= NivelMax ? NivelMax : nivel + 1;
        }

        /// <summary>v6.51.6 — El nivel siguiente de UN grimorio concreto.</summary>
        public static int NivelDespertarSiguiente(Item grimorio)
        {
            int nivel = NivelDe(grimorio);
            return nivel >= NivelMax ? NivelMax : nivel + 1;
        }

        /// <summary>El daño extra por nivel — A TODO el ataque del
        /// grimorio (mágico Y de invocación: la letra v6.142, «todos los
        /// aumentos del despertar siempre afectan a todo el ataque del
        /// grimorio del eterno»):
        ///   · 1-100: +1 % por nivel (la escalera de siempre);
        ///   · 101-112: +4 % por nivel (LA FORMA ETERNA se construye y
        ///     aprieta — la letra: «dando cada nivel un 4% de ataque»);
        ///   · 113-120: +10 % por nivel (EL PODER EXTRA).
        /// Acumulado a nivel 120: +100% +48% +80% = +228% en total.</summary>
        public static float BonusDano(int nivel)
        {
            int n = Math.Clamp(nivel, 0, NivelMax);
            float acumulado = 0f;
            if (n > NivelCaza) { acumulado += NivelCaza * 0.01f; }
            else return n * 0.01f;

            // v6.241 — la forma TERMINA en 112 (NivelFinDeLaForma): del 113
            // al 120 manda el poder extra de abajo.
            int forma = Math.Min(n, NivelFinDeLaForma) - NivelCaza;      // 101-112
            if (forma > 0) acumulado += forma * 0.04f;

            int extra = Math.Max(0, n - NivelFinDeLaForma);              // 113-120
            if (extra > 0) acumulado += extra * 0.10f;
            return acumulado;
        }

        // ================================================================
        //  v6.185 — LA ESTRELLA DEL GRIMORIO: EL ATAQUE BÁSICO POR NIVEL DE
        //  DESPERTAR (0-120). La letra entera vive en el proyectil
        //  (Projectiles/Grimorio/EstrellaGrimorioProyectil); AQUÍ viven
        //  las TABLAS puras — una sola fuente de verdad para el arma, la
        //  mesa, los textos y los gates.
        //
        //  BASE: el proyectil del Bastón de Sinfonía Primordial (la
        //  estrellita + los haces en cada punta + el anillo rúnico del
        //  agujero negro + los arcos entre runas + LA EXPLOSIÓN, que es
        //  INMUTABLE). El nivel de despertar lo VISTE pieza a pieza:
        //    0  → SOLO la estrella, NEGRA, SIN explosión (se esfuma al
        //         chocar con pared o enemigo)
        //    2  → seguimiento leve (10 %)
        //    5  → la estrella MULTICOLOR (negro · dorado · morado · rojo)
        //    10 → el anillo rúnico del agujero negro
        //    15 → el anillo cambia de color (misma paleta, otro orden)
        //    20 → los haces de luz en cada punta
        //    25 → los haces multicolor (otro orden)
        //    30 → EXPLOSA (la original, versión reducida ×0,55)
        //    35 → la explosión COMPLETA (la original, sin cambios)
        //    40/45/50 → seguimiento 20 % · 30 % · 40 %
        //    55 → +20 % ataque base · SEGUNDO anillo rúnico
        //    75 → los 2 anillos giran en sentidos opuestos · CADA ANILLO con su
        //         arco eléctrico (v6.186: la letra los trajo del 95 al 75) · +20 % · 60 %
        //    95 → +20 % · «más poder, más brillo» · seg 80 %
        //   100 → al explotar se vuelve CETRO DE TORMENTA NEBULAR (2 s) · +20 % · atraviesa paredes
        //   105 → los arcos atacan a los cercanos · +1 salto por cada 3 niveles
        //   110 → la Tormenta también ramifica sus arcos (el mismo sistema)
        //   115/116/117 → la Tormenta implosiona → MAGNETAR · ENANA BLANCA · ESTRELLA MUERTA (3 s)
        //   118 → TODO aplica QUEMADURA DEL VACÍO
        //   119 → 3 %: una SOMBRA DE LA PÁGINA (2 s) con el daño acumulado
        //   120 → 5 %: CINCO sombras (5 s, quemadura 10 s) · +20 %
        // ================================================================

        /// <summary>LOS NIVELES QUE VISTEN A LA ESTRELLA — cada uno exige
        /// sus Estrellas Fugaces consagradas en la mesa del despertar.</summary>
        public static readonly int[] NivelesDeLaEstrella =
        {
            2, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 75, 95, 100,
            105, 110, 115, 116, 117, 118, 119, 120,
        };

        /// <summary>v6.185 — ¿ESTE nivel viste a la estrella?</summary>
        public static bool EsNivelDeLaEstrella(int nivel)
            => System.Array.IndexOf(NivelesDeLaEstrella, nivel) >= 0;

        /// <summary>LA TABLA DE ESTRELLAS FUGACES por nivel (la letra: «la
        /// cantidad de estrellas fugaces que seran requerida iran de 1 a
        /// 1000, siendo 1000 las necesarias para el nivel 120»): curva
        /// geométrica suave sobre los 23 peldaños de la estrella — barata
        /// al principio, digna al final. Total del camino: 9.008 estrellas
        /// (90.080 esencias del Eterno — el precio de un arma que
        /// despierta hasta la cima).</summary>
        public static readonly int[] EstrellasPorPeldano =
        {
            1, 2, 4, 7, 12, 20, 32, 50, 75, 110, 160, 230, 330, 450, 560,
            660, 750, 830, 880, 920, 950, 975, 1000,
        };

        /// <summary>v6.185 — LAS ESTRELLAS FUGACES que exige el nivel N
        /// (0 si el nivel no viste a la estrella).</summary>
        /// <summary>El tipo del ítem Estrella Fugaz Consagrada (cacheado —
        /// la mesa y la tienda lo preguntan cada pulso).</summary>
        private static int _tipoEstrella = -1;

        public static int TipoEstrellaFugaz()
        {
            if (_tipoEstrella < 0)
                _tipoEstrella = ModContent.ItemType
                    <global::AethonModPrueba.Content.Items.EstrellaFugazConsagrada>();
            return _tipoEstrella;
        }

        public static int EstrellasPara(int nivel)
        {
            int i = System.Array.IndexOf(NivelesDeLaEstrella, nivel);
            return i >= 0 ? EstrellasPorPeldano[i] : 0;
        }

        /// <summary>El ATAQUE BASE de la estrella (la letra: «el ataque base
        /// del proyectil es 0 en nivel 0 de despertar, pero por cada nivel
        /// de despertar el ataque base del proyectil aumenta en 1 punto […]
        /// la suma de todos los aumentos de daño conseguidos mediante el
        /// despertar como los aumentos de 20 % en nivel de despertar 55,
        /// 75, 95, 100, y 120»): base = nivel · (1 + 0,20 × hitos
        /// alcanzados). A los 120: 120 × 2,0 = 240. Se SUMA al daño mágico
        /// final del grimorio (GrimorioEterno.ModifyWeaponDamage: Flat)
        /// y el 70 % al daño de invocación final (DanoOjosDelEterno).</summary>
        public static readonly int[] HitoMasVeinte = { 55, 75, 95, 100, 120 };

        public static int HitosDeVeinteAlcanzados(int despertar)
        {
            int k = 0;
            for (int i = 0; i < HitoMasVeinte.Length; i++)
                if (despertar >= HitoMasVeinte[i]) k++;
            return k;
        }

        public static int AtaqueBaseEstrella(int despertar)
        {
            int n = System.Math.Clamp(despertar, 0, NivelMax);
            float base_ = n * (1f + 0.20f * HitosDeVeinteAlcanzados(n));
            return (int)System.Math.Round(base_);
        }

        /// <summary>EL SEGUIMIENTO de la estrella (0..1): la fracción del
        /// giro máximo (0,08 rad/t) que la estrella corrige hacia su presa
        /// cada tick. Los peldaños de la letra (10/20/30/40/60/80 %) y
        /// las cimas intermedias: 55 → 50 % (entre el 40 del 50 y el 60
        /// del 75), 100 → 80 % (no baja al llegar a la cima).</summary>
        public static float SeguimientoEstrella(int despertar)
        {
            if (despertar >= 95) return 0.80f;
            if (despertar >= 75) return 0.60f;
            if (despertar >= 55) return 0.50f;
            if (despertar >= 50) return 0.40f;
            if (despertar >= 45) return 0.30f;
            if (despertar >= 40) return 0.20f;
            if (despertar >= 2) return 0.10f;
            return 0f;
        }

        /// <summary>LOS SALTOS de los arcos (105+): 1 objetivo al 105 y +1
        /// por cada 3 niveles (108 → 2 … 120 → 6). Antes del 105: 0 (los
        /// arcos no atacan).</summary>
        public static int SaltosDeLosArcos(int despertar)
        {
            if (despertar < 105) return 0;
            return 1 + (despertar - 105) / 3;
        }

        /// <summary>La TORMENTA NEBULAR (100+): ¿nace al explotar?</summary>
        public static bool TormentaAlExplotar(int despertar) => despertar >= 100;

        /// <summary>La Tormenta también ramifica sus arcos (110+).</summary>
        public static bool TormentaRamifica(int despertar) => despertar >= 110;

        /// <summary>LOS HIJOS DE LA IMPLOSIÓN (v6.186 — la letra: «la estrella
        /// muerta no aparece debes arreglar eso, la estrella debe aparecer en
        /// el despertar 117 y todas las estrellas deben tener las mismas
        /// posibilidades de aparecer un 10% cada estrella despues de que la
        /// tormenta implosiona, ademas agrega una nueva estrella al despertar
        /// 120, esta sera una gigante roja con una posibilidad de aparecer de
        /// 1%»): CADA estrella tira SU dado independiente — el Magnetar (10 %
        /// desde el 115), la Enana Blanca (10 % desde el 116), la Estrella
        /// Muerta (10 % desde el 117) y la GIGANTE ROJA (1 % desde el 120).
        /// El bug de la v6.185: el sorteo repartía UN 15 % entre las
        /// desbloqueadas y el clamp nunca dejaba caer la tercera — la Estrella
        /// Muerta jamás nacía. Devuelve un bool[4]: [0] Magnetar · [1] Enana
        /// Blanca · [2] Estrella Muerta · [3] Gigante Roja.</summary>
        public static bool[] ImplosionDeLaTormenta(int despertar, int semilla)
        {
            return ImplosionDeLaTormenta(despertar, semilla, 0);
        }

        /// <summary>v6.189 → v6.190 — LA PROBABILIDAD DE LA GIGANTE (la letra
        /// nueva: «recuerda que por cada sol que salga y no es la gigante roja
        /// su contador aumenta y con eso su probabilidad tambien cuando el
        /// contador llegue a 90, esta vez cambialo para que la probabilidad
        /// comience a aumentar cuando el contador llegue a 50 soles que
        /// aparecen y no es la gigante roja»).
        ///
        /// EL CAMBIO v6.190: el umbral de la tabla BAJA del 90 % al 50 % del
        /// contador (5 000 unidades de 0,01 %) con la MISMA pendiente de
        /// siempre: 50 % → 5 %, +5 % por cada punto pasado el 50 (51 % → 10 %,
        /// 52 % → 15 % … 68 % → 95 %), y del 69 % en adelante la fórmula
        /// satura → 100 % (sí o sí; antes el sí o sí solo existía al 100 %
        /// del contador). El contador ya no espera al 90 % para mover la
        /// probabilidad.
        ///
        /// EL CONTADOR son los soles del básico desde la última Gigante: cada
        /// SolesPorPunto soles sube 0,01 % (arranca en 1 %, tope 100 %). Un
        /// minuto SIN lanzar soles lo baja 1 punto (la letra v6.189: «se
        /// reduzca en 1 % cada minuto» — solo cuando el jugador no está
        /// alimentándolo: si bajara también luchando, con 0,01 % por cada
        /// 10 soles jamás llegaría al umbral y la tabla no serviría de nada;
        /// nunca baja de 1 %).</summary>
        /// <summary>Un punto del contador (1 %) son 100 unidades de 0,01 %: 10 soles
        /// cada una. Cada 10 soles del básico suben el contador 0,01 %.</summary>
        public const int SolesPorPunto = 10;
        /// <summary>El contador arranca en 1 % (100 unidades de 0,01 %).</summary>
        public const int UnidadesInicialGigante = 100;
        /// <summary>Tope del contador: 100 % (10 000 unidades de 0,01 %).</summary>
        public const int UnidadesTopeGigante = 10000;
        /// <summary>v6.191 — EL UMBRAL EN SOLES (la letra: «cada sol aumenta
        /// en 1 el contador y asi hasta 50 cuando la probabilidad de
        /// aparicion comienza a aumentar… por cada aparicion de ellas el
        /// contador sube 1» — el magnetar, la enana blanca y la estrella
        /// muerta). El contador ya NO son unidades de 0,01 %: son SOLES
        /// nacidos de la implosión, +1 cada uno, y la tabla abre sus puertas
        /// a los 50 soles. Este constante es el umbral en soles.</summary>
        public const int SolesUmbralGigante = 50;
        /// <summary>EL CONTADOR de la Gigante — v6.191: SON SOLES NACIDOS (la
        /// letra: «cada sol aumenta en 1 el contador» — el magnetar, la
        /// enana blanca y la estrella muerta de la implosión; +1 cada uno,
        /// tope de seguridad 100 000). Los disparos del básico YA NO alimentan
        /// el contador (la v6.188 los contaba de 10 en 10 — la letra nueva
        /// lo sustituye por los soles del ataque).</summary>
        public static int UnidadesGigante(int solesDesdeLaGigante)
        {
            return System.Math.Max(0, solesDesdeLaGigante);
        }

        /// <summary>El contador de la Gigante como fracción del umbral (0 = sin
        /// soles … 1 = umbral alcanzado: 50 soles — para las vitrinas que
        /// muestran el progreso hacia la puerta de la tabla).</summary>
        public static float ContadorGigante(int solesDesdeLaGigante)
            => System.Math.Min(1f, UnidadesGigante(solesDesdeLaGigante) / (float)SolesUmbralGigante);

        /// <summary>LA PROBABILIDAD de que la Gigante Roja nazca en la implosión
        /// de la Tormenta, según el contador de SOLES de la v6.191 (la letra:
        /// «cada sol aumenta en 1 el contador y asi hasta 50 cuando la
        /// probabilidad de aparicion comienza a aumentar»): por debajo de 50
        /// soles → 1 %; del sol 50 en adelante → 5 % + 5 % por cada sol pasado
        /// el umbral (50 → 5 %, 51 → 10 % … 68 → 95 %); del sol 69 la fórmula
        /// satura → 100 % (clamp — la garantía). Todo en enteros: el umbral
        /// no depende de redondeos de float.</summary>
        public static float ProbabilidadGigante(int solesDesdeLaGigante)
        {
            // v6.191 — EL CONTADOR SON SOLES (la letra): cada magnetar,
            // enana blanca o estrella muerta nacida suma 1; el umbral
            // abre la tabla a los 50 soles.
            if (solesDesdeLaGigante >= SolesUmbralGigante + 19) return 1f;
            if (solesDesdeLaGigante >= SolesUmbralGigante)
            {
                // 5 + 5·(soles pasados el umbral): 50 → 5 %, 51 → 10 % …
                // 68 → 95 %, 69+ → 100 % (clamp: nadie da más que todo).
                int pasados = solesDesdeLaGigante - SolesUmbralGigante;
                int pct = System.Math.Min(100, 5 + 5 * pasados);
                return pct / 100f;
            }
            return 0.01f;
        }

        public static bool[] ImplosionDeLaTormenta(int despertar, int semilla, int solesDesdeLaGigante)
        {
            bool[] nace = new bool[4];
            if (despertar < 115) return nace;
            float r1 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, 6186, 1);
            float r2 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, 6186, 2);
            float r3 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, 6186, 3);
            float r4 = global::AethonModPrueba.Content.VFX.VFXCore.Hash01(semilla, 6186, 4);
            nace[0] = r1 < 0.10f;                                   // Magnetar
            nace[1] = despertar >= 116 && r2 < 0.10f;               // Enana Blanca
            nace[2] = despertar >= 117 && r3 < 0.10f;               // Estrella Muerta
            nace[3] = despertar >= 120 && r4 < ProbabilidadGigante(solesDesdeLaGigante);   // Gigante Roja
            return nace;
        }

        /// <summary>v6.188 — LOS ANILLOS RÚNICOS DE SOL DE LAS ESTRELLAS HIJAS
        /// (la letra: «a todos… al magnetar, la enana blanca y el sol muerto…
        /// y a la gigante roja, a todos ponles 1 anillo rúnico de sol, con una
        /// probabilidad del 20 % de tener 2, un 10 % de 3; cada anillo aumenta
        /// su daño en un 10 %, con esto tenemos variedad»). El dado sale del
        /// identity del proyectil (determinista en TODAS las pantallas).</summary>
        public static int AnillosDeSolDe(int identity)
        {
            int anillos = 1;
            if (global::AethonModPrueba.Content.VFX.VFXCore.Hash01(identity, 6188, 1) < 0.20f) anillos++;
            if (global::AethonModPrueba.Content.VFX.VFXCore.Hash01(identity, 6188, 2) < 0.10f) anillos++;
            return anillos;
        }

        /// <summary>¿Es una estrella hija (lleva anillos de sol)?</summary>
        public static bool EsEstrellaHija(int tipo)
        {
            return tipo == ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.MagnetarProyectil>()
                || tipo == ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.EnanaBlancaProyectil>()
                || tipo == ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.EstrellaMuertaProyectil>()
                || tipo == ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.GiganteRojaProyectil>();
        }

        /// <summary>EL TIPO de la estrella hija índice 0..3 (el índice de
        /// ImplosionDeLaTormenta) y su velocidad de caza heredada.</summary>
        public static int TipoDeLaEstrellaHija(int indice)
        {
            return indice switch
            {
                0 => ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.MagnetarProyectil>(),
                1 => ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.EnanaBlancaProyectil>(),
                2 => ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.EstrellaMuertaProyectil>(),
                _ => ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.GiganteRojaProyectil>(),
            };
        }

        /// <summary>El daño del frenesí de la Gigante Roja (la letra: «la suma
        /// del daño de invocación final más el daño mágico final más 500»):
        /// el disparo ya lleva el mágico final; la invocación final vive en
        /// DanoOjosDelEterno del grimorio del portador (si no lo porta, el
        /// mágico cuenta por los dos).</summary>
        public static int DanoDelFrenesi(Player p, int danoDisparo)
        {
            int invocacion = 0;
            try
            {
                Item grimorio = Globals.AlmaEternoGlobalItem.Activo(p);
                if (grimorio != null && !grimorio.IsAir)
                {
                    var sl = grimorio.GetGlobalItem<global::AethonModPrueba.Content.Globals.FragmentoDeNivel>();
                    invocacion = EscalaDeArmas.DanoOjosDelEterno(grimorio.damage, sl?.Level ?? 1, p);
                }
            }
            catch { invocacion = 0; }
            return System.Math.Max(1, danoDisparo + invocacion + 500);
        }

        /// <summary>v6.185 — ¿Todo aplica QUEMADURA DEL VACÍO? (118+).</summary>
        public static bool QuemaduraDelVacio(int despertar) => despertar >= 118;

        // ================================================================
        //  v6.195 (T1) — EL CONTADOR INVISIBLE DE LAS SOMBRAS DEL PORTADOR
        //  (el espejo del contador de la Gigante Roja de la v6.190/v6.191:
        //  un contador que alimenta cada ataque, una probabilidad plana
        //  hasta el umbral, +1 % por punto pasado el umbral y la garantía
        //  en el tope).
        //  LA TABLA (en PUNTOS, 0…100; el contador se guarda en DÉCIMAS
        //  para que el +0,1 de cada ataque no pierda nada en un float):
        //    · 0…50 puntos  → 1 %  (la probabilidad plana de siempre)
        //    · 51…99 puntos → (puntos − 49) %  (51 → 2 %, 52 → 3 % … 99 → 50 %)
        //    · 100 puntos   → 100 % (salen seguro)
        //  Cada ataque básico del libro sin sombras suma 0,1 punto (10
        //  décimas): del 0 al 51 hay 510 ataques y al 100, 1 000. Cada 10 s
        //  (600 t) sin atacar se pierde 1 punto. Al salir las sombras el
        //  contador vuelve a 0.
        // ================================================================
        /// <summary>Tope del contador, en puntos.</summary>
        public const int SombraTopePuntos = 100;
        /// <summary>El umbral donde la probabilidad empieza a crecer.</summary>
        public const int SombraUmbralPuntos = 50;
        /// <summary>Lo que suma cada ataque básico sin sombras, en décimas de punto.</summary>
        public const int SombraDecimasPorAtaque = 1;
        /// <summary>Lo que se pierde cada 10 s sin atacar, en décimas de punto.</summary>
        public const int SombraDecimasPorOcioso = 10;
        /// <summary>El reloj del ocioso: 10 s.</summary>
        public const int SombraTicksDeOcioso = 600;
        /// <summary>Tope del contador, en décimas (para clamp al guardar).</summary>
        public const int SombraTopeDecimas = SombraTopePuntos * 10;

        /// <summary>LA PROBABILIDAD de que las sombras del portador salgan en
        /// un ataque básico, según el contador (v6.195). Recibe las DÉCIMAS
        /// de punto del contador (JugadorCazaJefes.DecimasSombra). Todo en
        /// enteros: el umbral no depende de redondeos de float.</summary>
        public static float ProbabilidadSombra(int decimasDelContador)
        {
            int puntos = System.Math.Max(0, decimasDelContador) / 10;
            if (puntos >= SombraTopePuntos) return 1f;                     // 100: salen seguro
            if (puntos > SombraUmbralPuntos)
            {
                // 51 → 2 %, 52 → 3 % … 99 → 50 % (un punto más por cada punto)
                int pct = System.Math.Min(100, puntos - SombraUmbralPuntos + 1);
                return pct / 100f;
            }
            return 0.01f;                                                  // 0…50: 1 %
        }

        /// <summary>v6.195 (T2) — CUÁNTAS SOMBRAS DE LA PÁGINA TIENE EL
        /// PORTADOR (la letra, parafraseada: en el despertar 120 el jugador
        /// tiene 5 sombras de página y en el 119 una sola): 119 → 1 ·
        /// 120 → 5. (La v6.189 daba 4 y 6 — los brazos del Doctor Octopus.)</summary>
        public static int SombrasDelDisparo(int despertar) => despertar >= 120 ? 5 : 1;

        /// <summary>¿El despertar tiene sombras del portador? (119+).</summary>
        public static bool TieneSombrasDelPortador(int despertar) => despertar >= 119;

        public static int VidaDeLasSombras(int despertar) => despertar >= 120 ? 300 : 120;

        // ================================================================
        //  LAS OFRENDAS DEL NIVEL N (esencias · dinero · arma del peldaño)
        // ================================================================



        /// <summary>v6.88 — EL DINERO que exige el nivel N (la letra
        /// nueva: «el requisito de monedas maximo que se pueden pedir son
        /// 100 monedas de platino para el nivel 100 y el minimo es 100
        /// monedas de cobre para el nivel 1 asi que entre el nivel 1 al
        /// 100 distribuye bien la cantidad de monedas» — la v6.86 TRUNCABA
        /// en 1 platino desde el ~43 y el requisito se ESTANCABA): escala
        /// exponencial SUAVE de 100 cobre → 100 platino. La base: el
        /// crecimiento exacto g = 10^(6/99) ≈ 1,1437 — así el nivel 100
        /// cae CLAVADO en 100.000.000 cobre (100 de platino, JAMÁS más) y
        /// cada nivel pide visiblemente más que el anterior (ningún
        /// tramo plano). Redondeo a múltiplos de 100 cobre (1 de plata):
        /// las cantidades se leen limpias en la mesa. El nivel 1: 100
        /// cobre (la letra); ~35: 5 de oro; ~70: 82 de oro; 100: 100 P.</summary>
        public static long MonedasPara(int nivel)
        {
            if (nivel <= 1) return 100L;                       // 100 monedas de cobre (la letra)
            if (nivel > NivelMax) nivel = NivelMax;

            // v6.142 — LOS PELDAÑOS DE LA FORMA (101-120): el coste de
            // la letra («10 de platino por cada nivel extra mas 1000 de
            // esencia del eterno, eso por cada nivel y va aumentando la
            // cantidad hasta un 10% por cada nivel»… y del 113 en
            // adelante, «el costo sea de 20% por nivel»).
            if (nivel > NivelCaza)
            {
                // 10P la primera parte (101), ×1,10 hasta la 12 (112),
                // ×1,20 desde el poder extra (113-120)
                // v6.241 — el corte es NivelFinDeLaForma (112), no el hito 120.
                double costoForma = 10_000_000d;
                for (int n = NivelCaza + 2; n <= nivel; n++)
                    costoForma *= n > NivelFinDeLaForma ? 1.20 : 1.10;
                return (long)Math.Min(1_000_000_000d, costoForma);
            }

            double g = Math.Pow(10.0, 6.0 / 99.0);            // 1,1437 — clava el 100 en 100 P
            long monedas = (long)(100.0 * Math.Pow(g, nivel - 1));
            monedas = (monedas / 100L) * 100L;                 // múltiplos de 1 plata
            if (monedas < 100L) monedas = 100L;
            return Math.Min(100_000_000L, monedas);            // 100 de platino, JAMÁS más
        }

        /// <summary>v6.142 — LAS ESENCIAS DE LA FORMA (101-120): 1000
        /// por parte, +10% por nivel (y +20% del 113 en adelante — el
        /// mismo ritmo de las monedas).</summary>
        public static int EsenciasPara(int nivel)
        {
            if (nivel > NivelCaza)
            {
                double esencias = 1000d;
                for (int n = NivelCaza + 2; n <= nivel; n++)
                    esencias *= n > NivelFinDeLaForma ? 1.20 : 1.10;   // v6.241 — el corte es el 112
                return (int)Math.Min(250_000d, esencias);
            }
            return Math.Max(1, Math.Min(NivelMax, nivel));
        }

        // ============================================================
        //  v6.144 — EL DEVORAR ARRIBA DEL CIEN (la letra: «despues del
        //  nivel 100 dice que devore armas o materiales para despertar,
        //  pero no hay nada para devorar, asi que pon materiales o armas
        //  para devorar como requisito y ademas agrega jefes tambien»):
        //  la Forma se paga con SUS ESencias y monedas COMO SIEMPRE —
        //  y ADEMÁS cada peldaño 101-120 exige devorar 2 de las OPCIONES
        //  NUEVAS (materiales del finalgame + armas de la casa) y pasa
        //  SU PUERTA de jefe (las últimas cacerías vanilla).
        // ============================================================

        /// <summary>v6.144 — LAS ARMAS DE LA FORMA (101-120): el
        /// peldaño pide TRES opciones de la casa (basta devorar 2, la
        /// regla de la mesa de siempre) — el arsenal que el Eterno
        /// escupió en el camino, devuelto al libro que lo soñó.</summary>
        public static int[] ArmasDeLaForma(int nivel)
        {
            if (nivel <= NivelCaza || nivel > NivelMax) return System.Array.Empty<int>();
            // v6.145 — ARMAS DEL JUEGO, NADA DE LA CASA (la letra:
            // «las armas de la casa no seran jugables… por lo tanto
            // debes usar armas del juego, armas finales de moon lord y
            // los pilares… de nivel 101-120 se deben tomar 3 de 5
            // opciones entre armas de terraria finales»): LAS CINCO
            // FINALES — las cuatro de los pilares + la del Señor de la
            // Luna. El peldaño pide devorar 3 de las 5.
            return new int[]
            {
                ItemID.NebulaBlaze,        // el pilar nebuloso
                ItemID.SolarEruption,       // el pilar solar
                ItemID.VortexBeater,        // el pilar del vórtice
                ItemID.StardustDragonStaff, // el pilar del polvo estelar
                ItemID.LastPrism,       // el Señor de la Luna (Lunar Flare)
            };
        }

        /// <summary>v6.144 — LOS MATERIALES DE LA FORMA (101-120): los
        /// lingotes y polvos del finalgame — grupos con alternativas
        /// (devorar 20 de luminita O 20 de escama de quimera cuenta
        /// como UNA opción pagada, la convención del banco de siempre).</summary>
        public static int[][] GruposMaterialesDeLaForma(int nivel)
        {
            if (nivel <= NivelCaza || nivel > NivelMax)
                return System.Array.Empty<int[]>();
            int paso = ((nivel - NivelCaza - 1) / 2) % 5;   // rota cada 2 peldaños
            int[] Opcion(params int[] xs) => xs;
            return new int[][] { paso switch
            {
                0 => Opcion(ItemID.LunarBar, ItemID.ChlorophyteBar),
                1 => Opcion(ItemID.ShroomiteBar, ItemID.SpectreBar),
                2 => Opcion(ItemID.BeetleHusk, ItemID.TurtleShell),
                3 => Opcion(ItemID.Ectoplasm, ItemID.SpookyWood),
                _ => Opcion(ItemID.FragmentNebula, ItemID.FragmentSolar,
                            ItemID.FragmentStardust, ItemID.FragmentVortex),
            } };
        }

        /// <summary>v6.144 — LA CUOTA de los materiales de la Forma
        /// (20 por grupo — un tributo digno de los peldaños del dios).</summary>
        public static int CantidadMaterialesDeLaForma(int nivel, int grupo)
            => 20;

        /// <summary>EL ACCESO SEGURO a la mesa de armas (la tabla clásica
        /// vive hasta 100; arriba del 100 mandan LAS ARMAS DE LA FORMA).</summary>
        public static int[] ArmasDe(int nivel)
        {
            if (nivel > NivelCaza) return ArmasDeLaForma(nivel);
            if (nivel < 1 || nivel > NivelCaza || nivel >= ArmasDelNivel.Length)
                return System.Array.Empty<int>();
            return ArmasDelNivel[nivel] ?? System.Array.Empty<int>();
        }

        /// <summary>v6.89 — LA ESCALERA DE ARMAS NUEVA (la letra: «el
        /// grimorio es magia pura, asi que las armas principales que debe
        /// pedir son armas magicas y de invocador con las invocaciones, no
        /// incluir latigos, una forma de saber como progresar con las
        /// armas seria calcular el daño del grimorio para cada nivel y
        /// usar el daño de las armas para igual al daño del grimorio»):
        /// CADA peldaño pide armas MÁGICAS o de INVOCADOR (miniones, SIN
        /// látigos, SIN melee/rango) cuya clase de daño iguala la del
        /// grimorio en ese nivel — el daño del peldaño marca el TIER y
        /// la era la marca la wiki (cada arma OBTENIBLE en la era de su
        /// jefe: los datos EXACTOS de 1.4.4 salen del propio juego —
        /// daños y recetas verificados contra el ensamblado de tML):
        /// bastones de gemas 15/16/18/19/21/23 (el RUBÍ de la letra:
        /// 8 rubíes + 10 lingotes de oro, daño 21 — el peldaño 4),
        /// Space Gun 17, Water Bolt 19… hasta el Prisma Final 100 y el
        /// Cristal Arcoíris 130 de la cima, repetidas por la era de las
        /// grandes ofrendas (60-100) como las puertas repiten su caza
        /// (ML×2..×9).
        /// v6.93 — LA LETRA NUEVA DE LAS OPCIONES: «la lista dará 4 o
        /// más opciones… el grimorio debe consumir al menos 2 de esas
        /// opciones para desbloquear el siguiente nivel de Despertar»:
        /// CADA peldaño ahora ofrece DOS o MÁS armas (la pareja de su
        /// era: el ancla de siempre + su compañera del mismo tier, o la
        /// ventana corrida del ciclo en la era de las grandes ofrendas)
        /// — junto con los grupos de materiales de siempre, la mesa
        /// ofrece 4+ opciones y la mesa cobra DOS (armas y/o
        /// materiales, en cualquier combinación — la letra: «las 2
        /// opciones pueden ser las 2 armas, los 2 materiales, 1 arma y
        /// un material, en fin lo importante es que devore 2»).</summary>
        public static readonly int[][] ArmasDelNivel =
        {
            // (índice 0 vacío — el nivel 1 vive en [1])
            new int[] { 0 },
            new int[] { ItemID.SlimeStaff, ItemID.WandofSparking },                                 // 1  la caída rara de las slimes (8) · la chispa del inicio (8, la magia de madera)
            new int[] { ItemID.AmethystStaff, ItemID.TopazStaff },                                  // 2  la era del cobre/estaño (15/16)
            new int[] { ItemID.SapphireStaff, ItemID.EmeraldStaff },                                // 3  PUERTA Rey Gelatina · la plata/tungsteno (18/19)
            new int[] { ItemID.RubyStaff, ItemID.DiamondStaff },                                    // 4  EL NIVEL DE LA LETRA: el bastón de rubí (21) — 8 rubíes + 10 de oro
            new int[] { ItemID.SpaceGun, ItemID.Vilethorn, ItemID.CrimsonRod },                     // 5  PUERTA Ojo de Cthulhu · el meteorito (17) y las esferas (10/12)
            new int[] { ItemID.AmberStaff, ItemID.DiamondStaff },                                   // 6  el desierto (21) + la era de las gemas (23)
            new int[] { ItemID.FlinxStaff, ItemID.SlimeStaff },                                     // 7  las pieles del frío (8) + la caída de las slimes (8)
            new int[] { ItemID.ImpStaff, ItemID.Flamelash },                                        // 8  PUERTA el Mal del Mundo · el infierno (17 de piedra infernal / 32 de sombra)
            new int[] { ItemID.Flamelash, ItemID.DemonScythe },                                     // 9  los cofres de sombra del infierno (32) + los demonios (35)
            new int[] { ItemID.HornetStaff, ItemID.BeeGun },                                        // 10 PUERTA Reina Abeja · la cera de la colmena (12) + el aguijón (9)
            new int[] { ItemID.BeeGun, ItemID.WaspGun },                                            // 11 el aguijón de la Reina (9) + la Abeja difícil (31)
            new int[] { ItemID.DemonScythe, ItemID.ImpStaff },                                      // 12 la guadaña de los demonios (35) + el infierno (17)
            new int[] { ItemID.WaterBolt, ItemID.BookofSkulls },                                    // 13 PUERTA Skeletron · la mazmorra (19/29)
            new int[] { ItemID.AquaScepter, ItemID.WaterBolt },                                     // 14 los cofres dorados de la mazmorra (27) + sus estantes (19)
            new int[] { ItemID.MagicMissile, ItemID.MagicDagger },                                  // 15 la mazmorra profunda (35/35)
            new int[] { ItemID.MagicDagger, ItemID.BookofSkulls },                                  // 16 la mazmorra profunda (35/29)
            new int[] { ItemID.Flamelash, ItemID.ImpStaff },                                        // 17 el infierno, la revancha (32/17)
            new int[] { ItemID.DemonScythe, ItemID.Flamelash },                                     // 18 el infierno, la revancha (35/32)
            new int[] { ItemID.ImpStaff, ItemID.DemonScythe },                                      // 19 la víspera de la Muralla (17/35)
            new int[] { ItemID.WaspGun, ItemID.BeeGun },                                            // 20 PUERTA la Muralla + LIBRO · la Abeja difícil (31/9)
            new int[] { ItemID.GoldenShower, ItemID.CursedFlames },                                 // 21 el mundo sí/no: carmesí (30) o corrompido (55)
            new int[] { ItemID.CrystalStorm, ItemID.GoldenShower },                                 // 22 el Hallow difícil (32) + el mundo sí/no (30)
            new int[] { ItemID.CrystalSerpent, ItemID.CrystalStorm },                               // 23 PUERTA Reina Gelatina DIFÍCIL · su drop (40) + el Hallow (32)
            new int[] { ItemID.NimbusRod, ItemID.GoldenShower },                                    // 24 la lluvia difícil (30) + el mundo sí/no (30)
            new int[] { ItemID.PoisonStaff, ItemID.SpiderStaff },                                   // 25 PUERTA los Gemelos · el nido difícil (43) + la araña (26)
            new int[] { ItemID.SpiderStaff, ItemID.PoisonStaff },                                   // 26 el nido de arañas (26/43)
            new int[] { ItemID.QueenSpiderStaff, ItemID.PoisonStaff },                              // 27 las colmillos de la reina (26) + el nido (43)
            new int[] { ItemID.SkyFracture, ItemID.MedusaHead },                                    // 28 PUERTA el Devorador · el desierto/mármol difícil (38/40)
            new int[] { ItemID.MedusaHead, ItemID.CrystalSerpent },                                 // 29 el mármol difícil (40) + el Hallow difícil (40)
            new int[] { ItemID.OpticStaff, ItemID.SpiderStaff },                                    // 30 PUERTA Skeletron Prime · sus lentes (24) + la araña (26)
            new int[] { ItemID.VenomStaff, ItemID.OpticStaff },                                     // 31 la clorofita (44) + la era mecánica (24)
            new int[] { ItemID.PygmyStaff, ItemID.LeafBlower },                                     // 32 PUERTA Plantera · SUS drops (40/48)
            new int[] { ItemID.LeafBlower, ItemID.PygmyStaff },                                     // 33 el soplador de hojas de Plantera (48/40)
            new int[] { ItemID.MagnetSphere, ItemID.BatScepter },                                   // 34 la mazmorra de después (48) + la Luna de Calabaza (45)
            new int[] { ItemID.HeatRay, ItemID.StaffofEarth },                                      // 35 PUERTA el Gólem · su rayo (90) + su báculo (125)
            new int[] { ItemID.StaffofEarth, ItemID.HeatRay },                                      // 36 el báculo de tierra del Gólem (125/90)
            new int[] { ItemID.BubbleGun, ItemID.TempestStaff },                                    // 37 PUERTA el Duque · SUS drops (70/50)
            new int[] { ItemID.FairyQueenMagicItem, ItemID.SparkleGuitar, ItemID.EmpressBlade },    // 38 PUERTA la Emperatriz · SUS drops (50/85/90)
            new int[] { ItemID.BatScepter, ItemID.Razorpine },                                      // 39 la Luna de Calabaza (45) + la de Escarcha (48)
            new int[] { ItemID.Razorpine, ItemID.BlizzardStaff, ItemID.StaffoftheFrostHydra },      // 40 la Luna de Escarcha (48/58/100)
            new int[] { ItemID.XenoStaff, ItemID.LaserMachinegun },                                 // 41 la Locura Marciana (36/60)
            new int[] { ItemID.ShadowbeamStaff, ItemID.InfernoFork },                               // 42 la mazmorra de después (80/70)
            new int[] { ItemID.InfernoFork, ItemID.BatScepter },                                    // 43 la mazmorra de después (70) + la Luna de Calabaza (45)
            new int[] { ItemID.SpectreStaff, ItemID.RavenStaff },                                   // 44 la mazmorra de después (65/55)
            new int[] { ItemID.ChargedBlasterCannon, ItemID.XenoStaff },                            // 45 PUERTA el Cultista · el cañón raro (100) + la Locura Marciana (36)
            new int[] { ItemID.NebulaArcanum, ItemID.StardustDragonStaff },                         // 46 la Torre de la Nebulosa (70) + la del Polvo Estelar (40)
            new int[] { ItemID.StardustDragonStaff, ItemID.StardustCellStaff },                     // 47 la Torre del Polvo Estelar (40/60)
            new int[] { ItemID.NebulaBlaze, ItemID.NebulaArcanum },                                 // 48 la Torre de la Nebulosa (130/70)
            new int[] { ItemID.StardustCellStaff, ItemID.NebulaBlaze },                             // 49 la Torre del Polvo Estelar (60) + la de la Nebulosa (130)
            new int[] { ItemID.LastPrism, ItemID.LunarFlareBook },                                  // 50 PUERTA el Señor de la Luna · SUS drops (100/100)
            new int[] { ItemID.RainbowCrystalStaff, ItemID.LastPrism },                             // 51 el cristal arcoíris (130) + el Prisma (100)
            new int[] { ItemID.MoonlordTurretStaff, ItemID.RainbowCrystalStaff },                   // 52 el portal lunar (100) + el cristal arcoíris (130)
            new int[] { ItemID.LastPrism, ItemID.LunarFlareBook },                                  // 53 la era del Señor, la revancha
            new int[] { ItemID.RainbowCrystalStaff, ItemID.MoonlordTurretStaff },                   // 54 la era del Señor, la revancha
            new int[] { ItemID.NebulaBlaze, ItemID.NebulaArcanum },                                 // 55 la era de las torres, la revancha (130/70)
            new int[] { ItemID.NebulaArcanum, ItemID.StardustDragonStaff },                         // 56 la era de las torres, la revancha (70/40)
            new int[] { ItemID.StardustDragonStaff, ItemID.StardustCellStaff },                     // 57 la era de las torres, la revancha (40/60)
            new int[] { ItemID.StardustCellStaff, ItemID.NebulaBlaze },                             // 58 la era de las torres, la revancha (60/130)
            new int[] { ItemID.LastPrism, ItemID.LunarFlareBook },                                  // 59 la víspera de Aethon (100)
            // 60-100 — LA ERA DE LAS GRANDES OFRENDAS: las armas de la cima
            // en ciclo (como las puertas repiten su caza: ML×2..×7,
            // Emperatriz×2..×5) — el daño del peldaño se queda en la cima
            // (100-130): lo que hay DESPUÉS del Señor de la Luna. La
            // v6.93 las empareja: cada peldaño ofrece la pareja corrida
            // del ciclo (el ancla de siempre + la que sigue).
            new int[] { ItemID.LastPrism, ItemID.LunarFlareBook },                                 // 60
            new int[] { ItemID.LunarFlareBook, ItemID.RainbowCrystalStaff },                        // 61
            new int[] { ItemID.RainbowCrystalStaff, ItemID.MoonlordTurretStaff },                   // 62
            new int[] { ItemID.MoonlordTurretStaff, ItemID.NebulaBlaze },                           // 63 PUERTA el Señor ×2
            new int[] { ItemID.NebulaBlaze, ItemID.NebulaArcanum },                                 // 64
            new int[] { ItemID.NebulaArcanum, ItemID.StardustDragonStaff },                         // 65
            new int[] { ItemID.StardustDragonStaff, ItemID.SparkleGuitar },                         // 66
            new int[] { ItemID.SparkleGuitar, ItemID.EmpressBlade },                                // 67 PUERTA la Emperatriz ×2 (85/90)
            new int[] { ItemID.EmpressBlade, ItemID.FairyQueenMagicItem },                          // 68 (90/50)
            new int[] { ItemID.FairyQueenMagicItem, ItemID.BubbleGun },                             // 69 (50/70)
            new int[] { ItemID.BubbleGun, ItemID.TempestStaff },                                    // 70 (70/50)
            new int[] { ItemID.TempestStaff, ItemID.RazorbladeTyphoon },                            // 71 PUERTA el Señor ×3 (50/85)
            new int[] { ItemID.RazorbladeTyphoon, ItemID.HeatRay },                                 // 72 (85/90)
            new int[] { ItemID.HeatRay, ItemID.StaffofEarth },                                      // 73 (90/125)
            new int[] { ItemID.StaffofEarth, ItemID.ChargedBlasterCannon },                         // 74 (125/100)
            new int[] { ItemID.ChargedBlasterCannon, ItemID.BlizzardStaff },                        // 75 PUERTA la Emperatriz ×3 (100/58)
            new int[] { ItemID.BlizzardStaff, ItemID.Razorpine },                                   // 76 (58/48)
            new int[] { ItemID.Razorpine, ItemID.StaffoftheFrostHydra },                            // 77 (48/100)
            new int[] { ItemID.StaffoftheFrostHydra, ItemID.BatScepter },                           // 78 (100/45)
            new int[] { ItemID.BatScepter, ItemID.ShadowbeamStaff },                               // 79 PUERTA el Señor ×4 (45/80)
            new int[] { ItemID.ShadowbeamStaff, ItemID.InfernoFork },                               // 80 (80/70)
            new int[] { ItemID.InfernoFork, ItemID.MagnetSphere },                                  // 81 (70/48)
            new int[] { ItemID.MagnetSphere, ItemID.SpectreStaff },                                 // 82 (48/65)
            new int[] { ItemID.SpectreStaff, ItemID.RavenStaff },                                   // 83 PUERTA la Emperatriz ×4 (65/55)
            new int[] { ItemID.RavenStaff, ItemID.LeafBlower },                                     // 84 (55/48)
            new int[] { ItemID.LeafBlower, ItemID.NebulaBlaze },                                    // 85 (48/130)
            new int[] { ItemID.NebulaBlaze, ItemID.LastPrism },                                     // 86 (130/100)
            new int[] { ItemID.LastPrism, ItemID.LaserMachinegun },                                 // 87 PUERTA el Señor ×5 (100/60)
            new int[] { ItemID.LaserMachinegun, ItemID.XenoStaff },                                 // 88 (60/36)
            new int[] { ItemID.XenoStaff, ItemID.PygmyStaff },                                      // 89 (36/40)
            new int[] { ItemID.PygmyStaff, ItemID.CrystalSerpent },                                 // 90 (40/40)
            new int[] { ItemID.CrystalSerpent, ItemID.TempestStaff },                               // 91 PUERTA la Emperatriz ×5 (40/50)
            new int[] { ItemID.TempestStaff, ItemID.EmpressBlade },                                 // 92 (50/90)
            new int[] { ItemID.EmpressBlade, ItemID.RazorbladeTyphoon },                            // 93 (90/85)
            new int[] { ItemID.RazorbladeTyphoon, ItemID.LastPrism },                               // 94 (85/100)
            new int[] { ItemID.LastPrism, ItemID.LunarFlareBook },                                  // 95 PUERTA el Señor ×6 · la pareja (100)
            new int[] { ItemID.RainbowCrystalStaff, ItemID.MoonlordTurretStaff },                   // 96 la pareja de la cima (130/100)
            new int[] { ItemID.NebulaBlaze, ItemID.NebulaArcanum },                                 // 97 la pareja de la nebulosa (130/70)
            new int[] { ItemID.StardustDragonStaff, ItemID.StardustCellStaff },                     // 98 la pareja del polvo (40/60)
            new int[] { ItemID.LastPrism, ItemID.LunarFlareBook, ItemID.RainbowCrystalStaff, ItemID.MoonlordTurretStaff }, // 99 PUERTA el Señor ×7 · los CUATRO de la cima
            new int[] { ItemID.LastPrism, ItemID.LunarFlareBook, ItemID.RainbowCrystalStaff, ItemID.MoonlordTurretStaff, ItemID.NebulaBlaze }, // 100 LA GRAN OFRENDA FINAL (donde nace LA IRA)
        };

        // ================================================================
        //  v6.89 — LOS MATERIALES DEL PELDAÑO (la letra: «en cuanto a los
        //  materiales podria pedir el lingote 20 de oro y 20 rubies,
        //  tambien seria obligatorio dar al menos uno de los materiales
        //  o das 20 lingotes de oro o das 20 rubies»): CADA peldaño pide
        //  UNA opción de material — los GRUPOS son las ALTERNATIVAS (das
        //  20 de oro O 20 de rubí) y la mesa se queda CON EL PRIMERO QUE
        //  EL JUGADOR ALIMENTE (completa SU cuota y el peldaño queda
        //  pago). La LEY DE LAS CANTIDADES: el DOBLE de la receta del
        //  arma, redondeado a decenas, mínimo 20 (8 rubíes → 20 rubíes ·
        //  10 lingotes → 20 lingotes · 14 cera → 30 · 17 piedra infernal
        //  → 30 · 24 colmillos → 50 · 18 fragmentos → 40) — para las
        //  armas DROPEADAS (sin receta), el material de SU ERA (la
        //  progresión de lingotes de la wiki: cobre/estaño → hierro/
        //  plomo → plata/tungsteno → oro/platino → meteorito → demonita/
        //  carmesí → piedra infernal → cobalto/paladio → mitril/
        //  oricalco → adamantita/titanio → sagrado → clorofita →
        //  hongonita/espectro → luminita).
        // ================================================================

        /// <summary>LOS GRUPOS DE MATERIALES del peldaño N: cada grupo es
        /// un int[] de ALTERNATIVAS (das CUALQUIERA del grupo — mundo sí,
        /// mundo no). El peldaño queda pago cuando UN grupo (el que la
        /// mesa tenga bloqueado) completa SU cuota.</summary>
        public static readonly int[][][] MaterialesDelNivel =
        {
            // (índice 0 vacío — el nivel 1 vive en [1])
            new int[][] { new int[] { 0 } },
            new int[][] { new int[] { ItemID.CopperBar, ItemID.TinBar } },                                     // 1  la era del cobre (20)
            new int[][] { new int[] { ItemID.CopperBar, ItemID.TinBar },
                            new int[] { ItemID.Amethyst, ItemID.Topaz } },                                     // 2  la receta del bastón (10+8): 20 lingotes O 20 gemas
            new int[][] { new int[] { ItemID.SilverBar, ItemID.TungstenBar },
                            new int[] { ItemID.Sapphire, ItemID.Emerald } },                                   // 3  la receta del bastón (10+8)
            new int[][] { new int[] { ItemID.GoldBar, ItemID.PlatinumBar },
                            new int[] { ItemID.Ruby, ItemID.Diamond } },                                       // 4  LA LETRA: 20 lingotes de oro O 20 rubíes
            new int[][] { new int[] { ItemID.MeteoriteBar } },                                                // 5  la receta del Space Gun (20 → 40)
            new int[][] { new int[] { ItemID.Amber },
                            new int[] { ItemID.FossilOre } },                                                  // 6  la receta del bastón de ámbar (8+15)
            new int[][] { new int[] { ItemID.FlinxFur },
                            new int[] { ItemID.GoldBar, ItemID.PlatinumBar } },                                // 7  la receta del bastón de flinx (6+10)
            new int[][] { new int[] { ItemID.HellstoneBar } },                                                // 8  la receta del bastón de diablos (17 → 30)
            new int[][] { new int[] { ItemID.HellstoneBar },
                            new int[] { ItemID.DemoniteBar, ItemID.CrimtaneBar } },                           // 9  la era del infierno
            new int[][] { new int[] { ItemID.BeeWax } },                                                       // 10 la receta del bastón de avispas (14 → 30)
            new int[][] { new int[] { ItemID.BeeWax } },                                                       // 11 la era de la Reina
            new int[][] { new int[] { ItemID.DemoniteBar, ItemID.CrimtaneBar },
                            new int[] { ItemID.HellstoneBar } },                                               // 12 la era del infierno
            new int[][] { new int[] { ItemID.HellstoneBar },
                            new int[] { ItemID.DemoniteBar, ItemID.CrimtaneBar } },                           // 13 la mazmorra abierta
            new int[][] { new int[] { ItemID.HellstoneBar } },                                                 // 14
            new int[][] { new int[] { ItemID.DemoniteBar, ItemID.CrimtaneBar } },                              // 15
            new int[][] { new int[] { ItemID.HellstoneBar } },                                                 // 16
            new int[][] { new int[] { ItemID.HellstoneBar } },                                                 // 17
            new int[][] { new int[] { ItemID.DemoniteBar, ItemID.CrimtaneBar } },                              // 18
            new int[][] { new int[] { ItemID.HellstoneBar } },                                                 // 19
            new int[][] { new int[] { ItemID.BeeWax } },                                                       // 20 la Abeja difícil
            new int[][] { new int[] { ItemID.Ichor },
                            new int[] { ItemID.CursedFlame },
                            new int[] { ItemID.SoulofNight } },                                                // 21 la receta del Grimorio (20+15 → 40/30)
            new int[][] { new int[] { ItemID.CrystalShard },
                            new int[] { ItemID.SoulofLight } },                                                // 22 la receta de la Tormenta (20+15 → 40/30)
            new int[][] { new int[] { ItemID.CrystalShard },
                            new int[] { ItemID.SoulofLight } },                                                // 23 la era del Hallow difícil
            new int[][] { new int[] { ItemID.SoulofNight },
                            new int[] { ItemID.SoulofLight } },                                                // 24 la lluvia difícil
            new int[][] { new int[] { ItemID.SoulofMight } },                                                  // 25 la era de los Gemelos (20)
            new int[][] { new int[] { ItemID.CobaltBar, ItemID.PalladiumBar } },                               // 26 el amanecer difícil (20)
            new int[][] { new int[] { ItemID.MythrilBar, ItemID.OrichalcumBar },
                            new int[] { ItemID.SpiderFang } },                                                 // 27 la receta de la reina araña (24 → 50)
            new int[][] { new int[] { ItemID.LightShard },
                            new int[] { ItemID.SoulofLight } },                                                // 28 la receta del Cielo Roto (2+16 → 20/30)
            new int[][] { new int[] { ItemID.AdamantiteBar, ItemID.TitaniumBar } },                            // 29 la era de la adamantita (20)
            new int[][] { new int[] { ItemID.HallowedBar },
                            new int[] { ItemID.SoulofSight } },                                                // 30 la receta del bastón óptico (12+20 → 20/40)
            new int[][] { new int[] { ItemID.ChlorophyteBar } },                                               // 31 la receta del bastón veneno (14 → 30)
            new int[][] { new int[] { ItemID.ChlorophyteBar },
                            new int[] { ItemID.HallowedBar } },                                                // 32 la era de Plantera
            new int[][] { new int[] { ItemID.ChlorophyteBar } },                                               // 33
            new int[][] { new int[] { ItemID.Ectoplasm } },                                                    // 34 la mazmorra de después (20)
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                 // 35 la era del Gólem (20)
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                 // 36
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                 // 37 la era del Duque
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                 // 38 la era de la Emperatriz
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.ShroomiteBar } },                                               // 39 la Luna de Calabaza
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                 // 40 la Luna de Escarcha
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                 // 41 la Locura Marciana
            new int[][] { new int[] { ItemID.SpectreBar } },                                                   // 42
            new int[][] { new int[] { ItemID.ShroomiteBar } },                                                 // 43
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.ShroomiteBar } },                                               // 44
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.ShroomiteBar } },                                               // 45 la víspera de las torres
            new int[][] { new int[] { ItemID.FragmentNebula } },                                               // 46 la receta de la nebulosa (18 → 40)
            new int[][] { new int[] { ItemID.FragmentStardust } },                                             // 47
            new int[][] { new int[] { ItemID.FragmentNebula } },                                               // 48
            new int[][] { new int[] { ItemID.FragmentStardust } },                                             // 49
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentNebula },
                            new int[] { ItemID.FragmentStardust } },                                           // 50 la era del Señor de la Luna
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentStardust } },                                           // 51
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentStardust } },                                           // 52
            new int[][] { new int[] { ItemID.LunarBar } },                                                     // 53
            new int[][] { new int[] { ItemID.LunarBar } },                                                     // 54
            new int[][] { new int[] { ItemID.FragmentNebula } },                                               // 55
            new int[][] { new int[] { ItemID.FragmentNebula } },                                               // 56
            new int[][] { new int[] { ItemID.FragmentStardust } },                                             // 57
            new int[][] { new int[] { ItemID.FragmentStardust } },                                             // 58
            new int[][] { new int[] { ItemID.LunarBar } },                                                     // 59
            // 60-100 — LA ERA DE LAS GRANDES OFRENDAS: luminita con los
            // fragmentos de las torres (60-66) · la Emperatriz y el Duque
            // con la hongonita y el espectro (67-94) · la despedida con
            // los CUATRO de la cima (95-99) · LA GRAN OFRENDA FINAL (100).
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentNebula } },                                              // 60
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentStardust } },                                            // 61
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentNebula } },                                              // 62
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentStardust } },                                            // 63
            new int[][] { new int[] { ItemID.FragmentNebula } },                                                // 64
            new int[][] { new int[] { ItemID.FragmentNebula } },                                                // 65
            new int[][] { new int[] { ItemID.FragmentStardust } },                                              // 66
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 67
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 68
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 69
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 70
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 71
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 72
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 73
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 74
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.ShroomiteBar } },                                                // 75
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 76
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 77
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 78
            new int[][] { new int[] { ItemID.SpectreBar } },                                                    // 79
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.LunarBar } },                                                    // 80
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.LunarBar } },                                                    // 81
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.LunarBar } },                                                    // 82
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.LunarBar } },                                                    // 83
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.LunarBar } },                                                    // 84
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.LunarBar } },                                                    // 85
            new int[][] { new int[] { ItemID.FragmentNebula } },                                                // 86
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentNebula } },                                              // 87
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 88
            new int[][] { new int[] { ItemID.SpectreBar },
                            new int[] { ItemID.LunarBar } },                                                    // 89
            new int[][] { new int[] { ItemID.ChlorophyteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 90
            new int[][] { new int[] { ItemID.ChlorophyteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 91
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 92
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 93
            new int[][] { new int[] { ItemID.ShroomiteBar },
                            new int[] { ItemID.SpectreBar } },                                                  // 94
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentNebula } },                                              // 95
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentStardust } },                                            // 96
            new int[][] { new int[] { ItemID.FragmentNebula } },                                                // 97
            new int[][] { new int[] { ItemID.FragmentStardust } },                                              // 98
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentNebula } },                                              // 99 PUERTA el Señor ×9 · la pareja de la cima
            new int[][] { new int[] { ItemID.LunarBar },
                            new int[] { ItemID.FragmentNebula },
                            new int[] { ItemID.FragmentStardust },
                            new int[] { ItemID.SpectreBar } },                                                  // 100 LA GRAN OFRENDA FINAL
        };

        /// <summary>LA CUOTA de cada grupo de materiales del peldaño N
        /// (paralela a MaterialesDelNivel): el DOBLE de la receta del
        /// arma redondeado a decenas, mínimo 20 — 8 rubíes → 20 · 10
        /// lingotes → 20 · 14 cera → 30 · 17 piedra infernal → 30 · 24
        /// colmillos → 50 · 18 fragmentos → 40.</summary>
        public static readonly int[][] CantidadesMateriales =
        {
            // (índice 0 vacío — el nivel 1 vive en [1])
            new int[] { 0 },
            new int[] { 20 },                                                                   // 1  cobre/estaño
            new int[] { 20, 20 },                                                               // 2  lingotes / gemas
            new int[] { 20, 20 },                                                               // 3
            new int[] { 20, 20 },                                                               // 4  20 de oro O 20 rubíes (la letra)
            new int[] { 40 },                                                                   // 5  2×20 del Space Gun
            new int[] { 20, 30 },                                                               // 6  2×8 ámbar / 2×15 fósil
            new int[] { 20, 20 },                                                               // 7  2×6 pieles / 2×10 lingotes
            new int[] { 30 },                                                                   // 8  2×17 piedra infernal
            new int[] { 30, 20 },                                                               // 9
            new int[] { 30 },                                                                   // 10 2×14 cera
            new int[] { 30 },                                                                   // 11
            new int[] { 20, 30 },                                                               // 12
            new int[] { 30, 20 },                                                               // 13
            new int[] { 30 },                                                                   // 14
            new int[] { 20 },                                                                   // 15
            new int[] { 30 },                                                                   // 16
            new int[] { 30 },                                                                   // 17
            new int[] { 20 },                                                                   // 18
            new int[] { 30 },                                                                   // 19
            new int[] { 30 },                                                                   // 20
            new int[] { 40, 40, 30 },                                                           // 21 2×20 ichor/maldito / 2×15 alma
            new int[] { 40, 30 },                                                               // 22 2×20 cristal / 2×15 alma
            new int[] { 40, 30 },                                                               // 23
            new int[] { 30, 30 },                                                               // 24
            new int[] { 20 },                                                                   // 25
            new int[] { 20 },                                                                   // 26
            new int[] { 20, 50 },                                                               // 27 2×24 colmillos
            new int[] { 20, 30 },                                                               // 28 2×2 astillas / 2×16 alma
            new int[] { 20 },                                                                   // 29
            new int[] { 20, 40 },                                                               // 30 2×12 sagrado / 2×20 vista
            new int[] { 30 },                                                                   // 31 2×14 clorofita
            new int[] { 30, 20 },                                                               // 32
            new int[] { 30 },                                                                   // 33
            new int[] { 20 },                                                                   // 34
            new int[] { 20, 20 },                                                               // 35
            new int[] { 20, 20 },                                                               // 36
            new int[] { 20, 20 },                                                               // 37
            new int[] { 20, 20 },                                                               // 38
            new int[] { 20, 20 },                                                               // 39
            new int[] { 20, 20 },                                                               // 40
            new int[] { 20, 20 },                                                               // 41
            new int[] { 20 },                                                                   // 42
            new int[] { 20 },                                                                   // 43
            new int[] { 20, 20 },                                                               // 44
            new int[] { 20, 20 },                                                               // 45
            new int[] { 40 },                                                                   // 46 2×18 fragmentos
            new int[] { 40 },                                                                   // 47
            new int[] { 40 },                                                                   // 48
            new int[] { 40 },                                                                   // 49
            new int[] { 20, 40, 40 },                                                           // 50
            new int[] { 20, 40 },                                                               // 51
            new int[] { 20, 40 },                                                               // 52
            new int[] { 20 },                                                                   // 53
            new int[] { 20 },                                                                   // 54
            new int[] { 40 },                                                                   // 55
            new int[] { 40 },                                                                   // 56
            new int[] { 40 },                                                                   // 57
            new int[] { 40 },                                                                   // 58
            new int[] { 20 },                                                                   // 59
            new int[] { 20, 40 },                                                               // 60
            new int[] { 20, 40 },                                                               // 61
            new int[] { 20, 40 },                                                               // 62
            new int[] { 20, 40 },                                                               // 63
            new int[] { 40 },                                                                   // 64
            new int[] { 40 },                                                                   // 65
            new int[] { 40 },                                                                   // 66
            new int[] { 20, 20 },                                                               // 67
            new int[] { 20, 20 },                                                               // 68
            new int[] { 20, 20 },                                                               // 69
            new int[] { 20, 20 },                                                               // 70
            new int[] { 20, 20 },                                                               // 71
            new int[] { 20, 20 },                                                               // 72
            new int[] { 20, 20 },                                                               // 73
            new int[] { 20, 20 },                                                               // 74
            new int[] { 20, 20 },                                                               // 75
            new int[] { 20, 20 },                                                               // 76
            new int[] { 20, 20 },                                                               // 77
            new int[] { 20, 20 },                                                               // 78
            new int[] { 20 },                                                                   // 79
            new int[] { 20, 20 },                                                               // 80
            new int[] { 20, 20 },                                                               // 81
            new int[] { 20, 20 },                                                               // 82
            new int[] { 20, 20 },                                                               // 83
            new int[] { 20, 20 },                                                               // 84
            new int[] { 20, 20 },                                                               // 85
            new int[] { 40 },                                                                   // 86
            new int[] { 20, 40 },                                                               // 87
            new int[] { 20, 20 },                                                               // 88
            new int[] { 20, 20 },                                                               // 89
            new int[] { 30, 20 },                                                               // 90
            new int[] { 30, 20 },                                                               // 91
            new int[] { 20, 20 },                                                               // 92
            new int[] { 20, 20 },                                                               // 93
            new int[] { 20, 20 },                                                               // 94
            new int[] { 20, 40 },                                                               // 95
            new int[] { 20, 40 },                                                               // 96
            new int[] { 40 },                                                                   // 97
            new int[] { 40 },                                                                   // 98
            new int[] { 20, 40 },                                                               // 99
            new int[] { 20, 40, 40, 20 },                                                       // 100 LA GRAN OFRENDA FINAL
        };

        /// <summary>v6.89 — LOS GRUPOS DE MATERIALES del peldaño N (la
        /// versión MÉTODO de la tabla — defensiva con la escalera).</summary>
        public static int[][] GruposMaterialesDe(int nivel)
        {
            // v6.144 — arriba del 100 mandan LOS MATERIALES DE LA FORMA
            if (nivel > NivelCaza) return GruposMaterialesDeLaForma(nivel);
            // v6.142 — arriba del 100 NO HAY Devorar (la Forma se paga
            // con esencias + monedas): la mesa vieja no aplica.
            if (nivel < 1 || nivel > NivelCaza || nivel >= MaterialesDelNivel.Length)
                return System.Array.Empty<int[]>();
            var grupos = MaterialesDelNivel[nivel];
            return grupos ?? System.Array.Empty<int[]>();
        }

        /// <summary>La CUOTA del grupo g del peldaño N (20 por defecto;
        /// arriba del 100 manda la cuota de la Forma — también 20).</summary>
        public static int CantidadMateriales(int nivel, int grupo)
        {
            if (nivel > NivelCaza) return CantidadMaterialesDeLaForma(nivel, grupo);
            if (nivel < 1 || nivel > NivelCaza || nivel >= CantidadesMateriales.Length)
                return 20;
            var cuotas = CantidadesMateriales[nivel];
            if (cuotas == null || grupo < 0 || grupo >= cuotas.Length) return 20;
            int c = cuotas[grupo];
            return c > 0 ? c : 20;
        }

        /// <summary>v6.89 — EL GRUPO BLOQUEADO de la mesa (el material que
        /// el jugador empezó a alimentar): -1 = todavía NINGUNO (la mesa
        /// se queda con el PRIMERO que caiga y lo cobra completo). Los
        /// valores VIEJOS (v6.88: 0..length, el índice de la mezcla) se
        /// normalizan AL CARGAR (AlmaEternoGlobalItem).</summary>
        public static int GrupoBloqueado(int nivel, int guardado)
        {
            var grupos = GruposMaterialesDe(nivel);
            if (guardado >= 0 && guardado < grupos.Length) return guardado;
            return -1;
        }

        // ================================================================
        //  v6.51.11 — LOS CONTADORES DE LA MESA: la comida se sirve EN
        //  EL SUELO y el libro come SOLO lo que le falta del peldaño —
        //  los contadores parciales viven en el ALMA DEL LIBRO
        //  (AlmaEternoGlobalItem.Ofrenda*) y NADIE vuelve a mirar el
        //  inventario (la mochila es sagrada — el bug de la cadena
        //  silenciosa de la .51.10 murió con ella).
        // ================================================================
        //  LOS PODERES (los umbrales de la letra)
        // ================================================================

        /// <summary>Las MEJORAS de los ojos desbloqueadas. v6.86 —
        /// redistribuidas a lo largo de las CIEN puertas (la letra de
        /// los 100 niveles: «así tenemos más margen»): 10 → la 1 ·
        /// 40 → la 2 · 70 → la 3 · 80 → la 4 (histórico v6.51: 5/15/
        /// 30/40).</summary>
        public static int MejorasDesbloqueadas(int despertar)
        {
            if (despertar >= 80) return 4;
            if (despertar >= 70) return 3;
            if (despertar >= 40) return 2;
            if (despertar >= 10) return 1;
            return 0;
        }

        /// <summary>¿El SOL RÚNICO COMBINADO ya vive? v6.86 — nace en
        /// el 15 (histórico: 7): «2 minions con la primera mejora
        /// combinan su ataque y crean un sol runico de 1 anillo».</summary>
        public static bool SolDisponible(int despertar) => despertar >= 15;

        /// <summary>Los ANILLOS del sol combinado. v6.86 — 1 → 15 ·
        /// 2 → 50 («el sol runico aumenta su ataque y sus anillos,
        /// antes 1 anillo ahora 2») · 3 → 75 (histórico: 7/17/35).</summary>
        public static int AnillosDelSol(int despertar)
        {
            if (despertar >= 75) return 3;
            if (despertar >= 50) return 2;
            return despertar >= 15 ? 1 : 0;
        }

        /// <summary>Los SOLES por minuto (2 base · 3 en el 50 · 4 en el
        /// 75 — «este ataque se puede hacer 2 veces por minuto»).</summary>
        public static int SolesPorMinuto(int despertar)
        {
            if (despertar >= 75) return 4;
            if (despertar >= 50) return 3;
            return despertar >= 15 ? 2 : 0;
        }

        /// <summary>¿Los AGUJEROS NEGROS COMBINADOS ya viven? v6.86 —
        /// nacen en el 30 (histórico: 10): «al tener 5 o más minion
        /// con la primera mejora, estos pueden combinar su ataque y
        /// lanzar un agujero negro aleatorio de 4 listados».</summary>
        public static bool AgujerosDisponibles(int despertar) => despertar >= 30;

        /// <summary>Los AGUJEROS por minuto (1 base · 2 en el 85:
        /// «antes solo podían lanzar 1 cada minuto, ahora se pueden
        /// lanzar 2 cada minuto» — histórico: 45).</summary>
        public static int AgujerosPorMinuto(int despertar)
            => despertar >= 85 ? 2 : (despertar >= 30 ? 1 : 0);

        /// <summary>¿La versión ASCENDIDA de los agujeros? v6.86 — en el
        /// 60 (histórico: 25): «se mejoran los ataques de los agujeros
        /// negros a su versión de Ascendido haciendo aún más daño».</summary>
        public static bool AgujerosAscendidos(int despertar) => despertar >= 60;

        /// <summary>¿El SUPREMO/AURORA ya vive? v6.86 — en el 90
        /// (histórico: 45): «se agrega un nuevo tipo de agujero negro
        /// runico independiente… Agujero Negro Supremo y Agujero
        /// Supremo Aurora… el ataque combinado de 8 minions o más en
        /// su mejora número 4».</summary>
        public static bool SupremoDisponible(int despertar) => despertar >= 90;

        /// <summary>v6.59 — ¿LA IRA DE UN SER EXTERIOR ya vive? (DESPERTAR
        /// 100 — el final del camino): LO que consigue el grimorio al
        /// completar su despertar — el ataque definitivo del escuadrón:
        /// el círculo que SE CIERRA girando sobre el jugador (elevándose)
        /// o alrededor del libro, los rayos de perlin de TODO el
        /// escuadrón clavados al centro, la bruma blanca y morada, los
        /// círculos rúnicos… y EL HAZ — el rayo concentrado definitivo —
        /// disparado al enemigo que cazan (jefes SIEMPRE primero). Daño:
        /// base 1000 + la cadena mágica del grimorio + el 50 % del daño
        /// total de invocación. v6.60 — el REQUISITO y el COMPÁS los
        /// pone AtaquesCombinadosSistema: ONCE ojos TODOS en su mejora
        /// máxima (la prueba: 5 haces/min; el final: 1 cada 30 min).
        /// v6.86 — LA LETRA NUEVA DE LA CIMA: «la Ira o sea el Haz,
        /// sera obtenible en el nivel 100 y venciendo a moon lord al
        /// menos 5 veces, y venciendo al fragmento de un recuerdo
        /// lejano Aethon 1 vez» — el despertar 100 YA NO BASTA: los
        /// CONTADORES DE CAZA tienen la última palabra (los lleva
        /// JugadorCazaJefes y los pagan los OnKill de
        /// CazaJefesGlobalNPC).
        /// v6.147 — LA CURA DE LA IRA PERDIDA (la letra del usuario:
        /// «la ira de un ser exterior no se desbloquea a nivel 100 y
        /// tampoco el icono de buff»): la v6.141 rompió la condición
        /// al reorganizar el despertar — cambió NivelIra por NivelMax
        /// (120) y la Ira + su buff pedían EL TOPE de la escalera.
        /// La letra de siempre manda: LA IRA NACE EN EL 100 (la cima
        /// de la caza, NivelCaza) — la Despertar 100 ya cobró la caza
        /// (v6.88), no se cobra dos veces.</summary>
        public static bool IraDisponible(int despertar) => despertar >= NivelCaza;

        /// <summary>v6.88 — LA IRA VIVE CON EL DESPERTAR 100 (la letra
        /// nueva de la cima: «Aethon debería estar como requisito para el
        /// nivel 100, junto con 10 señores de la luna y 5 emperatris de la
        /// luz, ya que en el nivel 100 es donde se consigue la habilidad
        /// definitiva del grimorio, o sea su ataque definitivo, obtiene
        /// Ira de un Ser Exterior»): la PUERTA 100 (JefeYaCaido) exige
        /// Aethon ≥ 1 Y Moon Lord ≥ 10 Y Emperatriz ≥ 5 ANTES DE SUBIR —
        /// llegar al 100 ya ES haber pagado la caza completa. La cura del
        /// bug «al llegar al nivel máximo del despertar el haz no se
        /// lanza»: la v6.86 volvía a pedir los contadores DESPUÉS de
        /// subir (si no los tenía, el haz NUNCA nacía); la v6.88 los
        /// cobra en la puerta y la Ira nace con el despertar 100. El
        /// escuadrón de 11 TODOS al máximo sigue siendo requisito del
        /// DISPARO (la letra v6.60, la pone
        /// AtaquesCombinadosSistema.Tick).
        /// v6.147 — la firma de Player sufre la MISMA cura (NivelCaza,
        /// no NivelMax — ver la otra sobrecarga).</summary>
        public static bool IraDisponible(Player p)
        {
            if (p == null || !p.active) return false;
            return NivelDe(p) >= NivelCaza;
        }

        /// <summary>Los CONTADORES DE LA CIMA en texto (para tooltips y
        /// la ventana del Cielo) — v6.88: «Moon Lord n/10 · Emperatriz
        /// n/5 · Aethon n/1» (la letra nueva de la cima).</summary>
        public static string IraContadoresTexto(Player p)
        {
            var cazador = p?.GetModPlayer<Players.JugadorCazaJefes>();
            int ml = cazador?.VecesMoonLord ?? 0;
            int eo = cazador?.VecesEmperatriz ?? 0;
            int ae = cazador?.VecesAethon ?? 0;
            return $"Moon Lord {Math.Min(ml, 10)}/10 · Emperatriz {Math.Min(eo, 5)}/5 · Aethon {Math.Min(ae, 1)}/1";
        }

        // ================================================================
        //  v6.88 — LOS HITOS DEL ESCUADRÓN (la letra: «hay una parte en
        //  las ventana de info que dice Despertar 50 todo el ataque del
        //  escuadron 1.25 y mas rapido, creo que deberia decirlo en
        //  porcentaje y deberia de haber un aumento cada 20 niveles
        //  ademas de que debe decirlo como hito»): EL HITO DEL ESCUADRÓN
        //  nace CADA 20 NIVELES, en PORCENTAJE, como HITO de la escalera
        //  (ClaveHito + ElCaminoDelDespertar + el tooltip del arma):
        ///    20 → TODO el daño de invocación del escuadrón +10 %
        ///    40 → +15 %  · 60 → +20 %   · 80 → +25 %   · 100 → +30 %
        //  La v6.51.9 lo cobraba UNA sola vez (×1,25 con el despertar 50,
        //  horneado al nacer); la v6.88 lo cobra VIVO por hitos — el
        //  escuadrón entero se fortalece con el despertar de su dueño.
        // ================================================================

        /// <summary>v6.90 — EL MULTIPLICADOR DE DAÑO DE INVOCACIÓN DEL
        /// ESCUADRÓN por los hitos del despertar (cada 20 niveles, en
        /// porcentaje — la letra: «la estadistica que aumenta el ataque
        /// del escuadron debe aumentar el ataque de invocacion ya que el
        /// ataque del escuadron se rige por el ataque de invocacion»):
        /// lo leen BonusHitoVivo (el daño del rayo de cada ojo — el
        /// reemplazo del ×1,25 del 50) y los conjuros combinados (sol,
        /// agujeros, supremo, LA IRA — AtaquesCombinadosSistema).</summary>
        public static float MultEscuadron(int despertar)
        {
            if (despertar >= 100) return 1.30f;
            if (despertar >= 80) return 1.25f;
            if (despertar >= 60) return 1.20f;
            if (despertar >= 40) return 1.15f;
            if (despertar >= 20) return 1.10f;
            return 1.00f;
        }

        /// <summary>El PORCENTAJE del hito en texto (para tooltips:
        /// «+25 %»).</summary>
        public static int PctEscuadron(int despertar)
            => (int)Math.Round((MultEscuadron(despertar) - 1f) * 100f);


        // ================================================================
        //  v6.88 — EL ALTAR SE DESLIGA DEL DESPERTAR (la letra: «la
        //  funcion del altar que implementaste no debe estar ligada al
        //  grimorio, asi que quita ese requisito de ofrendas en el
        //  despertar, el altar sirve para corromper las armas»): LA
        //  ECONOMÍA DE PUNTOS (PuntosPorEsencia, ValorMinimoRelleno,
        //  AceptaRelleno, ValorEnPuntos, RegistrarOfrenda) MUERE de
        //  raíz — el canje del 30 % de esencias (ServirLaMesa) muere con
        //  ella y los campos del alma (ProgresoOfrendas /
        //  CreditoPuntosEsencias) quedan huérfanos y se extinguen. El
        //  altar hoy es EL CORRUPTOR DE ARMAS (IUAltarDeOfrendas) y nada
        //  más. La vía de recetas de corrupción (RecetasCorrupcionSistema)
        //  SIGUE como alternativa de siempre.
        // ================================================================


        /// <summary>La CLAVE del anuncio del hito de este nivel (o null si
        /// el nivel no desbloquea nada — la lista pequeña de la letra).</summary>
        public static string ClaveHito(int nivel)
        {
            switch (nivel)
            {
                case 10: return "Mods.AethonModPrueba.Despertar.HitoMejora1";
                case 15: return "Mods.AethonModPrueba.Despertar.HitoSol";
                case 20: return "Mods.AethonModPrueba.Despertar.HitoMascota";
                case 30: return "Mods.AethonModPrueba.Despertar.HitoAgujeros";
                case 40: return "Mods.AethonModPrueba.Despertar.HitoMejora2";
                case 50: return "Mods.AethonModPrueba.Despertar.HitoSol2";
                case 60: return "Mods.AethonModPrueba.Despertar.HitoAscendidos";
                case 70: return "Mods.AethonModPrueba.Despertar.HitoMejora3";
                case 75: return "Mods.AethonModPrueba.Despertar.HitoSol3";
                case 80: return "Mods.AethonModPrueba.Despertar.HitoMejora4";
                case 85: return "Mods.AethonModPrueba.Despertar.HitoAgujeros2";
                case 90: return "Mods.AethonModPrueba.Despertar.HitoSupremo";
                case 100: return "Mods.AethonModPrueba.Despertar.HitoMaximo";
                // v6.219 — LAS PUERTAS DE LA FORMA ETERNA (101-120): antes
                //     devolvían null y ningún aviso salía al subirlas (los
                //     textos «por nivel» de la v6.142 eran de otra escalera
                //     que ya no existe). 101-111 construyen las partes
                //     1-11; 112 enciende los anillos de soles rúnicos
                //     (HitoAnillos — el detalle de cada anillo lo avisa el
                //     vestido); 120 es la 12ª parte + LA MANIFESTACIÓN
                //     (HitoManifestacion — el destello lo dibuja
                //     JugadorDeFormaEterna, este aviso es el del hito).
                case 101: return "Mods.AethonModPrueba.Despertar.HitoPieza1";
                case 102: return "Mods.AethonModPrueba.Despertar.HitoPieza2";
                case 103: return "Mods.AethonModPrueba.Despertar.HitoPieza3";
                case 104: return "Mods.AethonModPrueba.Despertar.HitoPieza4";
                case 105: return "Mods.AethonModPrueba.Despertar.HitoPieza5";
                case 106: return "Mods.AethonModPrueba.Despertar.HitoPieza6";
                case 107: return "Mods.AethonModPrueba.Despertar.HitoPieza7";
                case 108: return "Mods.AethonModPrueba.Despertar.HitoPieza8";
                case 109: return "Mods.AethonModPrueba.Despertar.HitoPieza9";
                case 110: return "Mods.AethonModPrueba.Despertar.HitoPieza10";
                case 111: return "Mods.AethonModPrueba.Despertar.HitoPieza11";
                case 112: return "Mods.AethonModPrueba.Despertar.HitoAnillos";
                case 120: return "Mods.AethonModPrueba.Despertar.HitoManifestacion";
                default: return null;
            }
        }

        // ================================================================
        //  v6.67 — LA CAZA DEL DESPERTAR: LOS JEFES DE TERRARIA EN LA
        //  ESCALERA (la letra del usuario: «quiero que para ciertos
        //  niveles se tomen en cuenta los bosses principales de terraria
        //  para la subida de nivel del despertar, algo importante debe
        //  haber un checklist de los jefes en caso de no tener el nivel
        //  necesario que lo pida y mates el jefe, este debe contar, por
        //  ejemplo, estamos en nivel 1 y matamos a plantera, es obvio que
        //  plantera no es un jefe de incio, seria un jefe que se pediria
        //  en niveles altos de despertar, pero como ya la matamos entonces
        //  cuando lleguemos al nivel de despertar que la pide entonces
        //  este ya estaria marcado»).
        //
        //  LA ESCALERA DE LA CAZA (17 puertas, siguiendo SIEMPRE la
        //  progresión de Terraria — el mismo camino que las armas del
        //  peldaño): cada puerta exige que SU jefe principal YA HAYA
        //  CAÍDO — y el crédito es RETROACTIVO DE VERDAD: mátalo hoy a
        //  nivel 1 de despertar (o lo mataste ANTES de que el mod
        //  existiera, en este mundo) y cuando llegues a su nivel YA
        //  ESTÁ MARCADO.
        //
        //  LAS DOS FUENTES DEL CRÉDITO (cualquiera de las dos basta):
        //   · LA BANDERA DEL MUNDO (NPC.downed* de vanilla — la lápida
        //     que Terraria planta al morir un jefe: SIEMPRE escrita al
        //     matarlo, incluso por otros jugadores o antes del mod).
        //   · EL REGISTRO DEL CAZADOR (JugadorCazaJefes: los jefes que
        //     ESTE portador tiró con el mod vivo — viaja con el
        //     personaje a otros mundos).
        // ================================================================

        /// <summary>UNA PUERTA DE LA CAZA: el nivel que la exige, la
        /// clave hjson de su nombre, el NPC de la miniatura (la ventana
        /// del Cielo pinta su retrato) — v6.88: LAS VECES que la puerta
        /// exige (1 = la de siempre; 2+ = el jefe caído DOS o más veces:
        /// «se puede pedir matar a un jefe varias veces seguidas») y EL
        /// CONTADOR que la paga: 0 = la lápida del mundo + el registro
        /// del cazador (la de siempre) · 1 = Moon Lord (VecesMoonLord)
        /// · 2 = la Emperatriz (VecesEmperatriz) · 3 = Aethon y SU cima
        /// compuesta (la Despertar 100).</summary>
        public readonly struct JefeDelCamino
        {
            public readonly int Nivel;
            public readonly string Clave;
            public readonly int Miniatura;
            public readonly int Veces;
            public readonly int Contador;
            public JefeDelCamino(int nivel, string clave, int miniatura,
                int veces = 1, int contador = 0)
            {
                Nivel = nivel;
                Clave = clave;
                Miniatura = miniatura;
                Veces = Math.Max(1, veces);
                Contador = contador;
            }
        }

        /// <summary>v6.88 — LA CAZA REPARTIDA DE LA UNO A LA CIEN (la
        /// letra: «el orden de los jefes como requisito del Despertar
        /// esta mal, usa la wiki para ver el orden correcto… recuerda
        /// que ahora son 100 niveles, y ubicaste a todos en los primeros
        /// 50 niveles» + «ya que como requisitos pides items del Duque
        /// Fishron entonces incluye a ese jefe entre los requisitos» +
        /// «el jefe Aethon no deberia estar como requisito para el nivel
        /// 59, Aethon deberia estar como requisito para el nivel 100,
        /// junto con 10 señores de la luna y 5 emperatris de la luz»):
        /// la escalera 1-50 queda como la v6.86 (VERIFICADA contra la
        /// progresión CANÓNICA de la wiki — cada puerta en la era de
        /// sus armas), el DUQUE FISHRON entra como puerta en el 37 (sus
        /// armas ya vivían ahí — ahora es puerta Y botín, el mismo
        /// latido), Aethon ABANDONA el 59 y custodia LA CIEN — y las
        /// REPETICIONES (Moon Lord y Emperatriz, la letra: «recuerda
        /// que se puede pedir matar a un jefe varias veces seguidas, asi
        /// que distribuye bien todos los requisistos de 1 a 100»)
        /// reparten la caza por la segunda mitad de la escalera: la
        /// cima de vanilla (Señor de la Luna, 50) sigue en su sitio con
        /// las armas de su drop detrás (51-58, OBTENIBLES en su era — la
        /// ley de la casa), y de la 63 a la 99 el cazador vuelve a
        /// tirar de los dos titanes hasta la cuenta completa: la puerta
        /// 100 — LA CIMA COMPUESTA: Aethon ×1 Y Moon Lord ×10 Y
        /// Emperatriz ×5 — y ahí nace LA IRA (la letra: «en el nivel 100
        /// es donde se consigue la habilidad definitiva del grimorio»).</summary>
        /// <summary>v6.145 — LA PUERTA DE JEFE OBLIGATORIA de la Forma
        /// (101-120 — la letra: «la puerta de jefe es obligatioria para
        /// estos niveles… debe usar jefes vanilla y el propio Aethon
        /// Sellado solo para el nivel despertar 120»): cada peldaño
        /// EXIGE su jefe — el Cultista y el Señor de la Luna van
        /// rotando la escalera final, y EL 120 cierra con AETHON
        /// (SELLADO), el dios del mundo interior. La condición la lee
        /// la mesa del altar (JugadorCazaJefes): sin jefe caído, el
        /// peldaño NO sube.</summary>
        public static int JefeDeLaForma(int nivel)
        {
            // v6.241 — NOTA HISTÓRICA (su plan se aplicó en v6.244, ver el
            // párrafo siguiente): este método no tiene llamador y contradice las filas
            // 101-119 de LosJefesDelDespertar (las cuatro bestias del
            // finalgame en ronda: Señor de la Luna, Emperatriz, Duque y
            // Gólem) y su rama final (Aethon Sellado en el 120) no tiene ni
            // contador ni lápida en el registro del cazador (JugadorCazaJefes:
            // el caso 3 de JefeYaCaido sólo mira VecesAethon >= 1, la muerte
            // que abre el 100). Plan cuando se decida: un contador
            // VecesAethonSellado en JugadorCazaJefes, sumado en
            // CazaJefesGlobalNPC.OnKill al morir el Aethon Sellado y leído
            // en el caso 3 de JefeYaCaido para el nivel 120 — con eso el
            // «Aethon ×2» de la fila 120 deja de ser decorativo.
            // v6.244 — APLICADO (A5): el contador VecesAethonSellado vive en
            // JugadorCazaJefes, lo paga CazaJefesGlobalNPC.OnKill al morir el
            // dios y lo lee el caso 6 de JefeYaCaido para el nivel 120. La
            // fila 120 cambió de clave (JefeAethonSellado) y de miniatura
            // (Aethon Sellado); las filas 101-119 siguen mandando para los
            // peldaños de la forma, así que este método sigue sin llamador.
            if (nivel < NivelFormaInicio || nivel > NivelMax) return -1;
            if (nivel >= NivelMax) return ModContent.NPCType<NPCs.AethonSellado>();
            int paso = (nivel - NivelFormaInicio) % 2;
            return paso == 0 ? NPCID.CultistBoss : NPCID.MoonLordCore;
        }

        public static readonly JefeDelCamino[] LosJefesDelDespertar =
        {
            new JefeDelCamino(3,  "Mods.AethonModPrueba.Despertar.JefeReyGelatina",     NPCID.KingSlime),
            new JefeDelCamino(5,  "Mods.AethonModPrueba.Despertar.JefeOjoDeCthulhu",    NPCID.EyeofCthulhu),
            new JefeDelCamino(8,  "Mods.AethonModPrueba.Despertar.JefeElMalDelMundo",   NPCID.EaterofWorldsHead),
            new JefeDelCamino(10, "Mods.AethonModPrueba.Despertar.JefeReinaAbeja",      NPCID.QueenBee),
            new JefeDelCamino(13, "Mods.AethonModPrueba.Despertar.JefeSkeletron",       NPCID.SkeletronHead),
            new JefeDelCamino(20, "Mods.AethonModPrueba.Despertar.JefeLaMuralla",       NPCID.WallofFlesh),
            new JefeDelCamino(23, "Mods.AethonModPrueba.Despertar.JefeReinaGelatina",   NPCID.QueenSlimeBoss),
            new JefeDelCamino(25, "Mods.AethonModPrueba.Despertar.JefeLosGemelos",      NPCID.Retinazer),
            new JefeDelCamino(28, "Mods.AethonModPrueba.Despertar.JefeElDevorador",     NPCID.TheDestroyer),
            new JefeDelCamino(30, "Mods.AethonModPrueba.Despertar.JefeSkeletronPrime",  NPCID.SkeletronPrime),
            new JefeDelCamino(32, "Mods.AethonModPrueba.Despertar.JefePlantera",        NPCID.Plantera),
            new JefeDelCamino(35, "Mods.AethonModPrueba.Despertar.JefeGolem",           NPCID.Golem),
            new JefeDelCamino(37, "Mods.AethonModPrueba.Despertar.JefeDuqueFishron",    NPCID.DukeFishron),
            new JefeDelCamino(38, "Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss),
            new JefeDelCamino(45, "Mods.AethonModPrueba.Despertar.JefeCultistaLunatico",NPCID.CultistBoss),
            new JefeDelCamino(50, "Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore),
            // v6.88 — LAS REPETICIONES (la caza repartida por la cima):
            new JefeDelCamino(63, "Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 2, 1),
            new JefeDelCamino(67, "Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss,   2, 2),
            new JefeDelCamino(71, "Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 3, 1),
            new JefeDelCamino(75, "Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss,   3, 2),
            new JefeDelCamino(79, "Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 4, 1),
            new JefeDelCamino(83, "Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss,   4, 2),
            new JefeDelCamino(87, "Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 5, 1),
            new JefeDelCamino(91, "Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss,   5, 2),
            // v6.90 — LA LETRA NUEVA DE LAS REPETICIONES: «si vas a
            // repetir jefes repetidos en el despertar, asegurate de que
            // tambien aumente la cantidad de veces que debes matarlo en
            // 1 por cada vez que se repita… al final tienes que matar 10
            // moon lord con el trascurso de la subida de nivel» — el
            // Señor de la Luna se repite en 63/71/79/87/95/99 (+1 POR
            // REPETICIÓN: ×2, ×3, ×4, ×5, ×6, ×7) y la CIMA (100) cobra
            // el total: ×10. Los CONTADORES son acumulativos (una muerte
            // cuenta para TODAS las puertas venideras de una vez).
            new JefeDelCamino(95, "Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 6, 1),
            new JefeDelCamino(99, "Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 7, 1),
            // LA CIMA COMPUESTA (la letra): Aethon ×1 + Moon Lord ×10 + Emperatriz ×5
            new JefeDelCamino(100,"Mods.AethonModPrueba.Despertar.JefeAethon",          MiniAethon(),       1, 3),
            // v6.144 — LAS CACERÍAS DE LA FORMA (101-120): cada peldaño
            // de la construcción exige SU jefe (la letra: «ademas agrega
            // jefes tambien») — las cuatro bestias del finalgame en ronda,
            // y la cima doble (119 el Señor de la Luna ×12, 120 Aethon ×2:
            // el sello del dios se paga con el dios).
            // v6.241 — LAS PUERTAS DEL DUQUE Y DEL GÓLEM (105/109/115) SE
            // PAGAN CON UNA SOLA MUERTE: su ×4/×3/×5 no tenía contador propio
            // (las puertas 37 y 35 del cazador son de UNA lápida) y eran
            // IMPAGABLES. Ahora leen esa lápida (contadores 4 y 5 de
            // JefeYaCaido); el multiplicador vuelve cuando exista el
            // contador de esas muertes.
            new JefeDelCamino(101,"Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 8, 1),
            new JefeDelCamino(103,"Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss,   6, 2),
            new JefeDelCamino(105,"Mods.AethonModPrueba.Despertar.JefeDuqueFishron",    NPCID.DukeFishron, 1, 4),
            new JefeDelCamino(107,"Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 9, 1),
            new JefeDelCamino(109,"Mods.AethonModPrueba.Despertar.JefeGolem",           NPCID.Golem,       1, 5),
            new JefeDelCamino(111,"Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss,   7, 2),
            new JefeDelCamino(113,"Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 10, 1),
            new JefeDelCamino(115,"Mods.AethonModPrueba.Despertar.JefeDuqueFishron",    NPCID.DukeFishron, 1, 4),
            new JefeDelCamino(117,"Mods.AethonModPrueba.Despertar.JefeEmperatrizDeLuz", NPCID.HallowBoss,   8, 2),
            new JefeDelCamino(119,"Mods.AethonModPrueba.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 12, 1),
            // v6.244 — LA CIMA ES DEL DIOS (A5): la fila 120 ya no repite la
            // puerta compuesta del 100 (Aethon Recuerdo ×1 + ML ×10 + EoL ×5):
            // exige AETHON SELLADO ×2, con SU contador (el 6 de JefeYaCaido).
            new JefeDelCamino(120,"Mods.AethonModPrueba.Despertar.JefeAethonSellado",   MiniAethonSellado(), 2, 6),
        };

        /// <summary>v6.86 — LA MINIATURA DE AETHON (la ventana del Cielo
        /// pinta su retrato): ModContent NO está listo durante la
        /// inicialización estática de un array — el helper try/catchea
        /// y cae al Rey Gelatina (la cara es cosmética; la PUERTA la
        /// pone el registro del cazador, no la miniatura).</summary>
        private static int MiniAethon()
        {
            try { return ModContent.NPCType<global::AethonModPrueba.Content.NPCs.AethonRecuerdo>(); }
            catch { return NPCID.KingSlime; }
        }

        /// <summary>v6.244 — LA MINIATURA DEL DIOS (la ventana del Cielo pinta
        /// el retrato de la puerta 120): AETHON SELLADO. Mismo resguardo que
        /// MiniAethon — ModContent no está listo durante la inicialización
        /// estática del array; la cara es cosmética, la PUERTA la pone el
        /// contador del cazador.</summary>
        private static int MiniAethonSellado()
        {
            try { return ModContent.NPCType<global::AethonModPrueba.Content.NPCs.AethonSellado>(); }
            catch { return NPCID.KingSlime; }
        }

        /// <summary>¿ESTE nivel exige un jefe? (la puerta de la caza — o
        /// null si el nivel no tiene puerta).</summary>
        public static JefeDelCamino? JefeDeNivel(int nivel)
        {
            for (int i = 0; i < LosJefesDelDespertar.Length; i++)
                if (LosJefesDelDespertar[i].Nivel == nivel)
                    return LosJefesDelDespertar[i];
            return null;
        }

        /// <summary>LA BANDERA DEL MUNDO de una puerta (la lápide de
        /// vanilla: la escribió Terraria al morir el jefe, en este
        /// mundo, por quien fuera — la fuente del crédito retroactivo
        /// de SIEMPRE). La Muralla no tiene bandera propia: su lápida
        /// ES el modo difícil (la única puerta al hardmode).
        /// v6.88 — el DUQUE FISHRON gana SU puerta (37) con su lápida
        /// de mundo; Aethon (100) sigue SIN lápida (es del mod): la paga
        /// el REGISTRO DEL CAZADOR — y las REPETICIONES (63-99) no leen
        /// la lápida (una lápida es UNA sola vez): leen los CONTADORES.</summary>
        public static bool BanderaDelMundo(int nivel)
        {
            return nivel switch
            {
                3  => NPC.downedSlimeKing,
                5  => NPC.downedBoss1,
                8  => NPC.downedBoss2,          // el Devorador O el Cerebro (el mal del mundo)
                10 => NPC.downedQueenBee,
                13 => NPC.downedBoss3,
                20 => Main.hardMode,            // la Muralla de Carne
                23 => NPC.downedQueenSlime,
                25 => NPC.downedMechBoss1,      // Los Gemelos
                28 => NPC.downedMechBoss2,      // El Devorador
                30 => NPC.downedMechBoss3,      // Skeletron Prime
                32 => NPC.downedPlantBoss,      // Plantera
                35 => NPC.downedGolemBoss,
                37 => NPC.downedFishron,        // v6.88 — EL DUQUE (la puerta nueva)
                38 => NPC.downedEmpressOfLight, // la Emperatriz de la Luz
                45 => NPC.downedAncientCultist, // la antesala de la cima
                50 => NPC.downedMoonlord,       // LA CIMA de vanilla: el Señor de la Luna
                // 63-99 — las REPETICIONES: sin lápida (la pagan los contadores)
                // 100 — Aethon: sin bandera de mundo (la paga el cazador)
                _  => false,
            };
        }

        /// <summary>¿EL JEFE DE ESTA PUERTA YA CAÍDO? (el crédito
        /// retroactivo de la letra: la bandera del mundo O el registro
        /// del cazador — mátalo cuando quieras, ANTES o DESPUÉS de
        /// llegar al nivel: cuenta igual). Sin puerta: siempre true.
        /// v6.88 — LAS REPETICIONES: las puertas de Moon Lord (63+) y
        /// la Emperatriz (67+) leen SUS CONTADORES (una lápide es UNA
        /// vez; el contador es para siempre); y LA CIMA COMPUESTA (100):
        /// Aethon ≥ 1 Y Moon Lord ≥ 10 Y Emperatriz ≥ 5 — la caza
        /// completa ANTES de subir a la cima donde nace LA IRA.</summary>
        public static bool JefeYaCaido(Player p, int nivel)
        {
            JefeDelCamino? j = JefeDeNivel(nivel);
            if (j == null) return true;
            if (BanderaDelMundo(nivel) && j.Value.Veces <= 1) return true;
            if (p != null && p.active)
            {
                var cazador = p.GetModPlayer<Players.JugadorCazaJefes>();
                if (cazador != null)
                {
                    switch (j.Value.Contador)
                    {
                        case 1:  // Moon Lord (las repetidas de la 63 a la 99)
                            return cazador.VecesMoonLord >= j.Value.Veces;
                        case 2:  // la Emperatriz (las repetidas de la 67 a la 91)
                            return cazador.VecesEmperatriz >= j.Value.Veces;
                        case 3:  // LA CIMA COMPUESTA (100): Aethon + ML×10 + EoL×5
                            return cazador.VecesAethon >= 1
                                && cazador.VecesMoonLord >= 10
                                && cazador.VecesEmperatriz >= 5;
                        // v6.241 — EL DUQUE Y EL GÓLEM de la forma (105/115 y
                        // 109): su puerta ya paga CazaJefesGlobalNPC al morir
                        // el jefe (37 el Duque, 35 el Gólem) — una muerte.
                        case 4:  return cazador.Caido(37);
                        case 5:  return cazador.Caido(35);
                        // v6.244 — LA CIMA DEL DIOS (120): Aethon Sellado ×2
                        //     (VecesAethonSellado, pagado por OnKill).
                        case 6:  return cazador.VecesAethonSellado >= j.Value.Veces;
                        default:
                            if (nivel == 100 && cazador.VecesAethon >= 1) return true;
                            if (cazador.Caido(nivel)) return true;
                            return false;
                    }
                }
            }
            return false;
        }

        // ================================================================
        //  v6.68 — LA VUELTA A CASA (la letra del usuario: «volvamos a
        //  esto donde todos los buff aumentaran solo con el nivel del
        //  libro, dejemos al despertar para habilidades y poderes como
        //  soles agujeros negros y el haz»): LA SEPARACIÓN de la v6.67
        //  MURIÓ — todo el poder del escuadrón (daño del rayo y del
        //  contacto, velocidad, rango, cadena, cadencia) vuelve al
        //  NIVEL DEL LIBRO (EscalaDeArmas: la casa de siempre) y el
        //  DESPERTAR queda para LO QUE ABRE: las mejoras de los ojos,
        //  el sol rúnico, los agujeros negros, los ascendidos, el
        //  supremo… y EL HAZ de la Ira. (Las funciones de la v6.67 —
        //  DanoEscuadronMult · ContactoEscuadronMult ·
        //  VelocidadEscuadronMult · RangoEscuadron · CadenaEscuadron —
        //  y LOS MICROPODERES murieron de raíz.)
        // ================================================================

        /// <summary>¿ES ESTE nivel un HITO (abre un poder de la letra)?</summary>
        public static bool EsNivelHito(int nivel) => ClaveHito(nivel) != null;

        /// <summary>¿ES ESTE nivel una PUERTA DE CAZA (exige un jefe)?</summary>
        public static bool EsNivelDeCaza(int nivel) => JefeDeNivel(nivel) != null;

        // ================================================================
        //  v6.51.8 — EL CAMINO DEL DESPERTAR (la letra: «en cada nivel del
        //  despertar solo dice % de aumento de daño, pero no dicen nada
        //  mas, deberian decir cuando es que aparecen las mejoras en sus
        //  respectivos niveles y no solo aumento de daño»): la escalera
        //  COMPLETA de los hitos — cada MEJORA con SU nivel. La lee la
        //  ventana de info del Eterno (los QUE FALTAN, con su número).
        // ================================================================

        /// <summary>UN PASO DEL CAMINO: el nivel que desbloquea y la
        /// clave hjson de su descripción corta.</summary>
        public readonly struct PasoDelCamino
        {
            public readonly int Nivel;
            public readonly string Clave;
            public PasoDelCamino(int nivel, string clave)
            {
                Nivel = nivel;
                Clave = clave;
            }
        }

        /// <summary>LA ESCALERA DE HITOS COMPLETA (10→100) — qué mejora
        /// aparece y EN QUÉ NIVEL (la letra: «cuando es que aparecen las
        /// mejoras en sus respectivos niveles»). v6.86 — redistribuida
        /// a lo largo de las CIEN puertas (histórico v6.51: 5→50).</summary>
        public static readonly PasoDelCamino[] ElCaminoDelDespertar =
        {
            new PasoDelCamino(10, "Mods.AethonModPrueba.Despertar.CaminoMejora1"),
            new PasoDelCamino(15, "Mods.AethonModPrueba.Despertar.CaminoSol"),
            new PasoDelCamino(20, "Mods.AethonModPrueba.Despertar.CaminoMascota"),
            new PasoDelCamino(30, "Mods.AethonModPrueba.Despertar.CaminoAgujeros"),
            new PasoDelCamino(40, "Mods.AethonModPrueba.Despertar.CaminoMejora2"),
            new PasoDelCamino(50, "Mods.AethonModPrueba.Despertar.CaminoSol2"),
            new PasoDelCamino(60, "Mods.AethonModPrueba.Despertar.CaminoAscendidos"),
            new PasoDelCamino(70, "Mods.AethonModPrueba.Despertar.CaminoMejora3"),
            new PasoDelCamino(75, "Mods.AethonModPrueba.Despertar.CaminoSol3"),
            new PasoDelCamino(80, "Mods.AethonModPrueba.Despertar.CaminoMejora4"),
            new PasoDelCamino(85, "Mods.AethonModPrueba.Despertar.CaminoAgujeros2"),
            new PasoDelCamino(90, "Mods.AethonModPrueba.Despertar.CaminoSupremo"),
            new PasoDelCamino(100,"Mods.AethonModPrueba.Despertar.CaminoMaximo"),
            // v6.142 — LA FORMA ETERNA DEL DESPERTAR (101-112: una parte
            // por peldaño; el 112 LA MANIFESTACIÓN) + EL PODER EXTRA
            // (113-120: +10% de ataque por nivel).
            new PasoDelCamino(101,"Mods.AethonModPrueba.Despertar.CaminoForma1"),
            new PasoDelCamino(102,"Mods.AethonModPrueba.Despertar.CaminoForma2"),
            new PasoDelCamino(103,"Mods.AethonModPrueba.Despertar.CaminoForma3"),
            new PasoDelCamino(104,"Mods.AethonModPrueba.Despertar.CaminoForma4"),
            new PasoDelCamino(105,"Mods.AethonModPrueba.Despertar.CaminoForma5"),
            new PasoDelCamino(106,"Mods.AethonModPrueba.Despertar.CaminoForma6"),
            new PasoDelCamino(107,"Mods.AethonModPrueba.Despertar.CaminoForma7"),
            new PasoDelCamino(108,"Mods.AethonModPrueba.Despertar.CaminoForma8"),
            new PasoDelCamino(109,"Mods.AethonModPrueba.Despertar.CaminoForma9"),
            new PasoDelCamino(110,"Mods.AethonModPrueba.Despertar.CaminoForma10"),
            new PasoDelCamino(111,"Mods.AethonModPrueba.Despertar.CaminoForma11"),
            new PasoDelCamino(112,"Mods.AethonModPrueba.Despertar.CaminoManifestacion"),
            new PasoDelCamino(113,"Mods.AethonModPrueba.Despertar.CaminoPoderExtra"),
        };
    }
}
