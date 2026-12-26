using Microsoft.Xna.Framework;

namespace AethonModPrueba.Content.VFX
{
    // v6.56.0 — clase reconstruida del BINARIO verificado tras el wipe del sandbox:
    // la fuente original se perdió; este código viene del .tmod (md5 3b45a5fe…) y
    // se verificó idéntico al recompilar (ver CHANGES.md v6.56.0 y worklog Task 69).
    // Los comentarios de la fuente original no viajan dentro del .dll.
    public struct EstiloAlas
    {
        public Color[] Paleta;

        public Color ColorDia;

        public float FuerzaDia;

        public int Plumas;

        public float LargoInterior;

        public float LargoExterior;

        public float RaizSemiancho;

        public float PuntaSemianchoBase;

        public float PuntaSemianchoAbierto;

        public float PlegadoMin;

        public float PlegadoMax;

        public float AbiertoMin;

        public float AbiertoMax;

        public float Inclinacion;

        public float Barrido;

        public float Curva;

        public float AnclajeSep;

        public float Vientre;

        public float Afilada;

        public float Filosa;

        // v6.114 — LA MEMBRANA (la letra: «las alas runicas del vacio
        // siguen teniendo picos de sierra, debes arreglar eso»): el
        // abanico de plumas separadas ES la sierra (pico → valle → pico
        // — la v6.113 redondeó cada pluma pero el BORDE del ala seguía
        // siendo CINCO puntas separadas). La cura es geométrica: el VELLO
        // que une las plumas vecinas (los valles se RELLENAN) y el ARCO
        // exterior que pasa por las puntas curvándose hacia afuera — el
        // contorno queda siendo UNA curva continua y convexa, sin un
        // solo pico. 0 = el estilo clásico de plumas sueltas.
        public float Membrana;

        // v6.114 — LA PUNTA REDONDA: el perfil de la punta deja de ser
        // pow(1−t, y) (la aguja: 0.3 px en la última muestra) y pasa a
        // cos(t·π/2) — el hombro REDONDO del plectro. Mezclado por
        // Redonda (0 = aguja clásica · 1 = redondez completa).
        public float Redonda;

        public byte Runas;

        public float RunasInten;

        public float HueEntre;

        public float HueLargo;

        public float HueTiempo;

        public float FlapVel;

        public float Desgarre;

        public float NucleoInten;

        public float NucleoFrac;

        public float CuerpoInten;

        public float CuerpoFrac;

        public float HaloInten;

        public string Ruido;

        public float RuidoInten;

        public float RuidoEscala;

        public float RuidoFlujo;

        public float Luz;

        // v6.129 — EL ALA LISA (la letra: «las alas siguen con picos, diente
        // de sierra, supongo que esos dientes de sierra son supuestas
        // plumas, esas plumas las puedes eliminar»): LAS PLUMAS MUEREN COMO
        // TIRAS. Las cinco tiras radiales (las capas sólidas del núcleo,
        // el cuerpo y el halo, con su niebla) NO se emiten: el ala ES LA
        // VELA — una superficie continua que nace de la espalda y muere en
        // el BORDE MAESTRO (la curva C1 de punta a punta), con las runas
        // coronando las puntas y la niebla corriendo por dentro. Las
        // plumas viven SOLO como ARMADURA invisible (sus ejes alimentan la
        // vela y el borde). false = el camino de siempre (abanico con
        // plumas — Solares, Eclipse, Juicio, Corolas intactas).
        public bool Lisas;

        /// <summary>v6.139 — SOLO RUNAS (la letra: «las alas valquiria
        /// lisa solo muestra las runas, pero esas runas solas se ven
        /// bien… ahora las alas valquiria lisa deja las runas… las alas
        /// como tal quitalas y deja las runas que tiene como alas»):
        /// true = el CUERPO del ala NO se dibuja — la geometría vive
        /// igual (los ejes alimentan las runas), pero la vela, las
        /// tiras y la niebla mueren. EL ALA ES EL ENJAMBRE DE GLIFOS.
        public bool SoloRunas;

        /// <summary>v6.139 — EL ENJAMBRE (estilo 14 — las Alas
        /// Rúnicas): true = las runas no coronan el borde: DIBUJAN el
        /// ala — un ejército de glifos siguiendo el BORDE MAESTRO, la
        /// VELA y las PUNTAS de la geometría viva (más la runa MAYOR
        /// de cada punta). El ala hecha enteramente de escritura.</summary>
        public bool Enjambre;

        /// <summary>v6.135 — LA CORONA (el TERCER PAR del arcángel):
        /// la escala del par superior (0 = sin corona). Como Alitas,
        /// pero el abanico nace SOBRE la espalda, alzado y abierto —
        /// las alas del arcángel que no se pliegan jamás.</summary>
        public float Coronas;

        // v6.132 — LA ESCALA GLOBAL (la letra: «estan muy grandes, hagamosla
        // un 10% mas pequeñas»): multiplica TODO lo dimensional del ala —
        // los largos, los semianchos y la separación de anclas. 1 = como
        // siempre; 0,9 = el par entero al 90 %.
        public float EscalaGlobal;

        // v6.132 — EL PAR DE ALITAS (la letra: «le falta algo abajo, como
        // otro pequeño par de alitas ya sabes como una mariposa»): el par
        // SECUNDARIO — un segundo abanico NACIDO BAJO el principal (más
        // abajo y ATRÁS, al ~55 % del tamaño, más abatido: el ala baja de
        // la mariposa). 0 = no hay par inferior (los otros estilos quedan
        // intactos); > 0 = la fracción de escala del par inferior.
        public float Alitas;
    }

    // v6.113 — LA PURGA DE LAS ALAS (la letra: «guardar las siguientes
    // alas: alas runicas del eclipse, corolas del alba, alas runicas del
    // vacio, alas runicas solares, alas runicas del juicio — el resto de
    // alas las puedes borrar»): el catálogo quedó en LAS CINCO DE LA CASA
    // (1 Solares · 2 Vacío · 3 Eclipse · 4 Juicio · 5 Corolas) — la Aurora
    // de Tinta original, LAS QUINCE del prisma (2-16), las Agujas del
    // Vacío y las Cuchillas del Eclipse MURIERON con sus ítems.
    //
    // LA 2 NUEVA — LAS RUNAS DEL VACÍO (la letra: «toma las alas runicas
    // del eclipse y has una copia llamada alas runicas del vacio, a esta
    // copia debes mejorar las alas, quitandole los picos y añadiendo
    // afectos, ademas de que las alas deben ser iguales tanto izquierda
    // como derecha o sea me refiero a no tener picos, su color debe ser
    // el color del vacio»): LA COPIA DEL ECLIPSE CURADA — el mismo abanico
    // de 5 plumas y el mismo tempo (0.95), pero SIN PICOS (afilada 0.5 +
    // puntas 20/14: el perfil redondeado, el taper suave), PERFECTAMENTE
    // SIMÉTRICA (filosa 0: los DOS bordes idénticos — el espejo de la
    // v6.56.4 hace el resto), CON EL COLOR DEL VACÍO de la casa (la rampa
    // del aura: 150,84,235 vivo · 122,78,188 hondo · 26,14,44 el fondo)
    // y CON SUS EFECTOS: el anillo de runas del vacío en las puntas
    // (Runas=2, las de LibreriaDeOrbitas en violeta) + LAS MIGAS DEL VACÍO (las
    // motas que caen de las alas — viven en AureolaAlasAurora.AI).
    public static class AlasCatalogo
    {
        public const byte Solares = 1;
        public const byte Vacio = 2;
        public const byte Eclipse = 3;
        public const byte Juicio = 4;
        public const byte Corolas = 5;
        public const byte Serafin = 6;
        public const byte Valquiria = 7;
        public const byte Quetzal = 8;
        public const byte Fenix = 9;
        public const byte Tengu = 10;
        public const byte Dragon = 11;
        // v6.137 — LAS DOS COPIAS DE LA VALQUIRIA (la letra: «hacer dos
        // copias, en una quita las plumas y no toques nada mas, en la
        // otra intenta darle una forma lisa a las plumas y no toques
        // nada mas»): el alma PLATA de la nórdica, dos cuerpos nuevos.
        public const byte ValquiriaSinPlumas = 12;
        public const byte ValquiriaLisa = 13;
        /// <summary>v6.139 — LAS ALAS RÚNICAS (la letra: «mejora esas
        /// runas añadiendo unas alas de solo runas… estas se llamaran
        /// alas runicas»): el enjambre — el ala hecha de escritura.</summary>
        public const byte AlasRunicas = 14;

        private const string PrefijoRuido = "AethonModPrueba/Content/Effects/Procedural/";

        public static readonly EstiloAlas[] Todos = Crear();

        private static EstiloAlas[] Crear()
        {
            //IL_002b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0030: Unknown result type (might be due to invalid IL or missing references)
            //IL_01e1: Unknown result type (might be due to invalid IL or missing references)
            //IL_01e6: Unknown result type (might be due to invalid IL or missing references)
            //IL_01f9: Unknown result type (might be due to invalid IL or missing references)
            //IL_01fe: Unknown result type (might be due to invalid IL or missing references)
            //IL_020b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0210: Unknown result type (might be due to invalid IL or missing references)
            //IL_0224: Unknown result type (might be due to invalid IL or missing references)
            //IL_02f0: Unknown result type (might be due to invalid IL or missing references)
            //IL_02f5: Unknown result type (might be due to invalid IL or missing references)
            //IL_0302: Unknown result type (might be due to invalid IL or missing references)
            //IL_0307: Unknown result type (might be due to invalid IL or missing references)
            //IL_0313: Unknown result type (might be due to invalid IL or missing references)
            //IL_0318: Unknown result type (might be due to invalid IL or missing references)
            //IL_0329: Unknown result type (might be due to invalid IL or missing references)
            //IL_03f5: Unknown result type (might be due to invalid IL or missing references)
            //IL_03fa: Unknown result type (might be due to invalid IL or missing references)
            //IL_040d: Unknown result type (might be due to invalid IL or missing references)
            //IL_0412: Unknown result type (might be due to invalid IL or missing references)
            //IL_0422: Unknown result type (might be due to invalid IL or missing references)
            //IL_0427: Unknown result type (might be due to invalid IL or missing references)
            //IL_043b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0507: Unknown result type (might be due to invalid IL or missing references)
            //IL_050c: Unknown result type (might be due to invalid IL or missing references)
            //IL_051f: Unknown result type (might be due to invalid IL or missing references)
            //IL_0524: Unknown result type (might be due to invalid IL or missing references)
            //IL_0534: Unknown result type (might be due to invalid IL or missing references)
            //IL_0539: Unknown result type (might be due to invalid IL or missing references)
            //IL_054d: Unknown result type (might be due to invalid IL or missing references)
            //IL_061c: Unknown result type (might be due to invalid IL or missing references)
            //IL_0621: Unknown result type (might be due to invalid IL or missing references)
            //IL_0634: Unknown result type (might be due to invalid IL or missing references)
            //IL_0639: Unknown result type (might be due to invalid IL or missing references)
            //IL_0649: Unknown result type (might be due to invalid IL or missing references)
            //IL_064e: Unknown result type (might be due to invalid IL or missing references)
            //IL_0662: Unknown result type (might be due to invalid IL or missing references)
            //IL_0731: Unknown result type (might be due to invalid IL or missing references)
            //IL_0736: Unknown result type (might be due to invalid IL or missing references)
            //IL_0743: Unknown result type (might be due to invalid IL or missing references)
            //IL_0748: Unknown result type (might be due to invalid IL or missing references)
            //IL_0754: Unknown result type (might be due to invalid IL or missing references)
            //IL_0759: Unknown result type (might be due to invalid IL or missing references)
            //IL_0767: Unknown result type (might be due to invalid IL or missing references)
            //IL_0833: Unknown result type (might be due to invalid IL or missing references)
            //IL_0838: Unknown result type (might be due to invalid IL or missing references)
            //IL_084b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0850: Unknown result type (might be due to invalid IL or missing references)
            //IL_0863: Unknown result type (might be due to invalid IL or missing references)
            //IL_0868: Unknown result type (might be due to invalid IL or missing references)
            //IL_087b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0880: Unknown result type (might be due to invalid IL or missing references)
            //IL_0893: Unknown result type (might be due to invalid IL or missing references)
            //IL_0898: Unknown result type (might be due to invalid IL or missing references)
            //IL_08ac: Unknown result type (might be due to invalid IL or missing references)
            //IL_097c: Unknown result type (might be due to invalid IL or missing references)
            //IL_0981: Unknown result type (might be due to invalid IL or missing references)
            //IL_0997: Unknown result type (might be due to invalid IL or missing references)
            //IL_099c: Unknown result type (might be due to invalid IL or missing references)
            //IL_09af: Unknown result type (might be due to invalid IL or missing references)
            //IL_09b4: Unknown result type (might be due to invalid IL or missing references)
            //IL_09c8: Unknown result type (might be due to invalid IL or missing references)
            //IL_0a98: Unknown result type (might be due to invalid IL or missing references)
            //IL_0a9d: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ab0: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ab5: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ac2: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ac7: Unknown result type (might be due to invalid IL or missing references)
            //IL_0adb: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ba8: Unknown result type (might be due to invalid IL or missing references)
            //IL_0bad: Unknown result type (might be due to invalid IL or missing references)
            //IL_0bbd: Unknown result type (might be due to invalid IL or missing references)
            //IL_0bc2: Unknown result type (might be due to invalid IL or missing references)
            //IL_0bcf: Unknown result type (might be due to invalid IL or missing references)
            //IL_0bd4: Unknown result type (might be due to invalid IL or missing references)
            //IL_0be8: Unknown result type (might be due to invalid IL or missing references)
            //IL_0cb5: Unknown result type (might be due to invalid IL or missing references)
            //IL_0cba: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ccd: Unknown result type (might be due to invalid IL or missing references)
            //IL_0cd2: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ce8: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ced: Unknown result type (might be due to invalid IL or missing references)
            //IL_0d01: Unknown result type (might be due to invalid IL or missing references)
            //IL_0dd1: Unknown result type (might be due to invalid IL or missing references)
            //IL_0dd6: Unknown result type (might be due to invalid IL or missing references)
            //IL_0de9: Unknown result type (might be due to invalid IL or missing references)
            //IL_0dee: Unknown result type (might be due to invalid IL or missing references)
            //IL_0e01: Unknown result type (might be due to invalid IL or missing references)
            //IL_0e06: Unknown result type (might be due to invalid IL or missing references)
            //IL_0e1a: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ee4: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ee9: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ef6: Unknown result type (might be due to invalid IL or missing references)
            //IL_0efb: Unknown result type (might be due to invalid IL or missing references)
            //IL_0f06: Unknown result type (might be due to invalid IL or missing references)
            //IL_0f0b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0f16: Unknown result type (might be due to invalid IL or missing references)
            //IL_0fe6: Unknown result type (might be due to invalid IL or missing references)
            //IL_0feb: Unknown result type (might be due to invalid IL or missing references)
            //IL_0ffe: Unknown result type (might be due to invalid IL or missing references)
            //IL_1003: Unknown result type (might be due to invalid IL or missing references)
            //IL_1019: Unknown result type (might be due to invalid IL or missing references)
            //IL_101e: Unknown result type (might be due to invalid IL or missing references)
            //IL_1032: Unknown result type (might be due to invalid IL or missing references)
            //IL_10ff: Unknown result type (might be due to invalid IL or missing references)
            //IL_1104: Unknown result type (might be due to invalid IL or missing references)
            //IL_1111: Unknown result type (might be due to invalid IL or missing references)
            //IL_1116: Unknown result type (might be due to invalid IL or missing references)
            //IL_1122: Unknown result type (might be due to invalid IL or missing references)
            //IL_1127: Unknown result type (might be due to invalid IL or missing references)
            //IL_113b: Unknown result type (might be due to invalid IL or missing references)
            //IL_11fc: Unknown result type (might be due to invalid IL or missing references)
            //IL_1201: Unknown result type (might be due to invalid IL or missing references)
            //IL_1217: Unknown result type (might be due to invalid IL or missing references)
            //IL_121c: Unknown result type (might be due to invalid IL or missing references)
            //IL_1223: Unknown result type (might be due to invalid IL or missing references)
            //IL_1228: Unknown result type (might be due to invalid IL or missing references)
            //IL_122d: Unknown result type (might be due to invalid IL or missing references)
            //IL_12fa: Unknown result type (might be due to invalid IL or missing references)
            //IL_12ff: Unknown result type (might be due to invalid IL or missing references)
            //IL_130f: Unknown result type (might be due to invalid IL or missing references)
            //IL_1314: Unknown result type (might be due to invalid IL or missing references)
            //IL_1327: Unknown result type (might be due to invalid IL or missing references)
            //IL_132c: Unknown result type (might be due to invalid IL or missing references)
            //IL_1340: Unknown result type (might be due to invalid IL or missing references)
            //IL_1401: Unknown result type (might be due to invalid IL or missing references)
            //IL_1406: Unknown result type (might be due to invalid IL or missing references)
            //IL_1416: Unknown result type (might be due to invalid IL or missing references)
            //IL_141b: Unknown result type (might be due to invalid IL or missing references)
            //IL_1428: Unknown result type (might be due to invalid IL or missing references)
            //IL_142d: Unknown result type (might be due to invalid IL or missing references)
            //IL_143b: Unknown result type (might be due to invalid IL or missing references)
            //IL_14fc: Unknown result type (might be due to invalid IL or missing references)
            //IL_1501: Unknown result type (might be due to invalid IL or missing references)
            //IL_1508: Unknown result type (might be due to invalid IL or missing references)
            //IL_150d: Unknown result type (might be due to invalid IL or missing references)
            //IL_1514: Unknown result type (might be due to invalid IL or missing references)
            //IL_1519: Unknown result type (might be due to invalid IL or missing references)
            //IL_1520: Unknown result type (might be due to invalid IL or missing references)
            //IL_1525: Unknown result type (might be due to invalid IL or missing references)
            //IL_152c: Unknown result type (might be due to invalid IL or missing references)
            //IL_1531: Unknown result type (might be due to invalid IL or missing references)
            //IL_1536: Unknown result type (might be due to invalid IL or missing references)
            //IL_1603: Unknown result type (might be due to invalid IL or missing references)
            //IL_1608: Unknown result type (might be due to invalid IL or missing references)
            //IL_1618: Unknown result type (might be due to invalid IL or missing references)
            //IL_161d: Unknown result type (might be due to invalid IL or missing references)
            //IL_1630: Unknown result type (might be due to invalid IL or missing references)
            //IL_1635: Unknown result type (might be due to invalid IL or missing references)
            //IL_1646: Unknown result type (might be due to invalid IL or missing references)
            //IL_1713: Unknown result type (might be due to invalid IL or missing references)
            //IL_1718: Unknown result type (might be due to invalid IL or missing references)
            //IL_171f: Unknown result type (might be due to invalid IL or missing references)
            //IL_1724: Unknown result type (might be due to invalid IL or missing references)
            //IL_1730: Unknown result type (might be due to invalid IL or missing references)
            //IL_1735: Unknown result type (might be due to invalid IL or missing references)
            //IL_1746: Unknown result type (might be due to invalid IL or missing references)
            //IL_1807: Unknown result type (might be due to invalid IL or missing references)
            //IL_180c: Unknown result type (might be due to invalid IL or missing references)
            //IL_1813: Unknown result type (might be due to invalid IL or missing references)
            //IL_1818: Unknown result type (might be due to invalid IL or missing references)
            //IL_182e: Unknown result type (might be due to invalid IL or missing references)
            //IL_1833: Unknown result type (might be due to invalid IL or missing references)
            //IL_1847: Unknown result type (might be due to invalid IL or missing references)
            // v6.113 — EL CATÁLOGO COMPACTO: [0] default · [1] Runas
            // Solares · [2] Runas del Vacío (LA COPIA MEJORADA DEL ECLIPSE)
            // · [3] Runas del Eclipse · [4] Runas del Juicio · [5] Corolas
            // del Alba. Las QUINCE del prisma, la Aurora de Tinta, las
            // Agujas y las Cuchillas cayeron con sus ítems (la purga).
            // v6.135 — LAS SEIS MITOLÓGICAS: [6] Serafín · [7] Valquiria ·
            // [8] Quetzal · [9] Fénix · [10] Tengu · [11] Dragón.
            return new EstiloAlas[15]
            {
                default(EstiloAlas),
                Ala("Runas Solares", (Color[])(object)new Color[3]
                {
                    Efectos.Recursos.Oro,
                    new Color(255, 214, 130),
                    Efectos.Recursos.BlancoCalido
                }, Efectos.Recursos.BlancoCalido, "Ruido_13", 5, 92f, 50f, 3.5f, 14f, 8f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0.34f, 5f, 0.3f, 1f, 0.35f, 0.05f, 0.1f, 0.018f, 0.85f, 1f, 0.95f, 0.3f, 0.34f, 0.62f, 0.16f, 1f, 1f, 1f, 1.2f, 1, 1f),
                // v6.133 — LA COPIA EXACTA DEL ECLIPSE (la letra:
                // «las alas se ven horrible por algun motivo no me
                // gusta su forma, intenta copiar el codigo exacto de
                // las alas runicas del eclipse y luego aplica la
                // correccion para convertirlas en unas nuevas alas
                // runicas de vacio»). LA AUTOPSIA: la «forma épica»
                // v6.132 (largos 96/58, curva 0,30, puntas 22/15) le
                // rompió la silueta al vacío — el usuario la vio
                // horrible. LA CURA ES LA LETRA MISMA: la entrada
                // completa de RUNAS DEL ECLIPSE, parámetro por
                // parámetro (largos 90/52 · raíz 3,5 · puntas 19/12 ·
                // plegado 0,5/0,92 · abierto 0,22/1,54 · inclinación
                // 0,12 · barrido 0,14 · curva 0,18 · vientre 0,55 ·
                // filosa 0,05 · el balance núcleo 0,88/cuerpo 0,36 —
                // LA FORMA QUE SÍ GUSTA), y SOLO las correcciones para
                // hacerla DEL VACÍO: la paleta violeta de la casa
                // (150,84,235 · 122,78,188 · 26,14,44 con el día
                // 90,60,140), SU ruido Ruido_6, SUS runas del vacío
                // (el alfabeto RunasVacio del Supremo, estilo 2), la
                // EscalaGlobal 0,9 y las alitas 0,55 de la v6.132 (el
                // −10 % y la mariposa que SÍ gustaron). El Eclipse
                // mismo queda INTACTO en su slot.
                // v6.134 — LAS PLUMAS MUEREN (la letra: «ahora quitale
                // las plumas a las alas»): la copia del Eclipse trajo
                // de vuelta las CINCO TIRAS radiales del abanico (las
                // capas sólidas y su niebla — las «plumas» a la vista)
                // y, peor, al caer la membrana a 0 las ALITAS quedaron
                // mudas (la vela del par inferior no se emitía). LA
                // CURA es la receta probada del ala lisa de la casa
                // (v6.129-131): membrana 1f + redonda 1f + lisas true
                // — las tiras MUEREN (no se emiten), las cinco plumas
                // quedan como la ARMADURA INVISIBLE de UNA hoja
                // continua por lado (la RAMPA RADIAL: el violeta vivo
                // en la raíz → el hondo puro → el bordillo blanco de
                // la curva C1), el borde es EL CAMINO u sin Catmull y
                // las alitas REVIVEN (su vela vive tras Membrana > 0).
                // La geometría del Eclipse (la copia exacta v6.133)
                // NO SE TOCA: solo los tres flags de las plumas.
                Ala("Runas del Vacío", (Color[])(object)new Color[3]
                {
                    new Color(150, 84, 235),
                    new Color(122, 78, 188),
                    new Color(26, 14, 44)
                }, new Color(90, 60, 140), "Ruido_6", 5, 90f, 52f, 3.5f, 19f, 12f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0.18f, 5f, 0.45f, 0.55f, 0.05f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 2, 1.05f, 1f, 1f, lisas: true, escalaGlobal: 0.9f, alitas: 0.55f, coronas: 0.72f),
                Ala("Runas del Eclipse", (Color[])(object)new Color[3]
                {
                    Efectos.Recursos.Ambar,
                    new Color(158, 78, 22),
                    new Color(64, 28, 10)
                }, new Color(180, 120, 70), "Ruido_14", 5, 90f, 52f, 3.5f, 19f, 12f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0.18f, 5f, 0.45f, 0.55f, 0.05f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 3, 1f),
                Ala("Runas del Juicio", (Color[])(object)new Color[5]
                {
                    Efectos.Recursos.Oro,
                    Efectos.Recursos.Ambar,
                    Efectos.Recursos.BlancoCalido,
                    Efectos.Recursos.Violeta,
                    Efectos.Recursos.Cian
                }, Efectos.Recursos.BlancoCalido, "Ruido_16", 5, 94f, 50f, 3.5f, 14f, 8f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0.26f, 5f, 0.32f, 1.2f, 0.55f, 0.16f, 0.2f, 0.024f, 1.1f, 1f, 0.95f, 0.3f, 0.36f, 0.62f, 0.16f, 1f, 1f, 1f, 1.25f, 4, 1.1f),
                Ala("Corolas del Alba", (Color[])(object)new Color[3]
                {
                    Efectos.Recursos.BlancoCalido,
                    Efectos.Recursos.Oro,
                    new Color(255, 226, 160)
                }, new Color(255, 250, 240), "Ruido_6", 7, 86f, 54f, 3.5f, 16f, 11f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0.14f, 9f, 0.4f, 0.5f, 0f, 0.085f, 0.16f, 0.018f, 0.7f, 0.6f, 0.9f, 0.3f, 0.34f, 0.62f, 0.17f, 1f, 1f, 1f, 1.1f, 0),
                // ==============================================================
                //  v6.135 — LAS SEIS MITOLÓGICAS (la letra: «teniendo en
                //  cuenta las alas de arcangeles superiores que tiene 3
                //  pares de alas o sea 6 alas y hacer otras versiones de
                //  las alas runicas del vacio basandote en otras
                //  mitologias o creaciones y tipos de alas»). EL NUEVO
                //  EJE: el campo Coronas — el TERCER PAR que nace SOBRE
                //  la espalda (alzado y abierto, escala clamped 0.25-0.8
                //  como las alitas). TODAS nacen del Vacío v6.134 (la
                //  geometría exacta del Eclipse que SÍ gustó + lisas +
                //  membrana + redonda): cada una solo cambia PALETA ·
                //  RUNAS · RUIDO · PLUMAS(nº) · CURVA · ESCALA ·
                //  ALITAS/CORONAS. El ALMA DE CADA MITO:
                //    [6] SERAFÍN — la hebrea: TRES PARES (coronas 0.78,
                //        alitas 0.55), la paleta del fuego violeta que
                //        NO quema (vivo 235,120,255 · hondo 158,66,214 ·
                //        ceniza 44,16,64), curva 0.34 (la llama se
                //        encorva), runas 2 (el alfabeto del vacío: el
                //        trono arde en glifos violetas).
                //    [7] VALQUIRIA — la nórdica: plumas 7 (el abanico
                //        de guerra MÁS DENSO), redonda 0 (las plumas
                //        filosas de lanza), runas 1 (el futhark solar de
                //        la casa), paleta del cielo de batalla (plata
                //        218,232,255 · acero 130,150,190 · noche
                //        22,28,48), curva 0 y filosa 0.3 (las alas de
                //        lanza rectas), sin corona (2 pares: el par de
                //        las valquirias no es serafín).
                //    [8] QUETZAL — la azteca-serpiente: plumas 7, curva
                //        0.42 (la serpiente ONDEA — la mayor de todas),
                //        barrido 0.22, paleta jade-pluma (turquesa
                //        94,222,198 · jade 46,168,146 · selva 10,44,40),
                //        runas 2, alitas 0.5 y coronas 0.66 (la serpiente
                //        emplumada trepa en tres niveles).
                //    [9] FÉNIX — la del renacimiento: paleta de llama
                //        viva (núcleo blanco 255,244,214 · fuego
                //        255,150,64 · brasa 150,40,20), curva 0.3,
                //        hueLargo 0.22 (el tono ARDE a lo largo), runas
                //        1, alitas 0.55 + coronas 0.7 (el fénix de tres
                //        llamas), flap 1.15 (aletea más vivo).
                //    [10] TENGU — la del cuervo: plumas 7, filosa 0.55
                //        (las plumas PRIMARIAS del cuervo — puntas
                //        separadas y negras), redonda 0.15, paleta
                //        cuervo-tinta (azul-negro 92,110,158 · tinta
                //        38,46,76 · negro 8,10,20), runas 3 (el alfabeto
                //        ámbar del abismo), curva 0.2, sin corona.
                //    [11] DRAGÓN — la de la membrana: la única SIN
                //        plumas del catálogo (Plumas=2: el ala de
                //        membrana de dos dedos), raíz 4.5 y punta 24
                //        (la vela gorda del murciélago), vientre 0.62,
                //        paleta escamas (rojo-vino 200,64,72 · escama
                //        108,28,40 · cueva 20,6,10), runas 3, curva
                //        0.24, coronas 0.62 + alitas 0.5 (el dragón de
                //        seis velas).
                // ==============================================================
                Ala("Serafín del Vacío", (Color[])(object)new Color[3]
                {
                    new Color(235, 120, 255),
                    new Color(158, 66, 214),
                    new Color(44, 16, 64)
                }, new Color(120, 70, 170), "Ruido_9", 5, 90f, 52f, 3.5f, 19f, 12f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0.34f, 5f, 0.45f, 0.55f, 0.05f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 2, 1.05f, 1f, 1f, lisas: true, escalaGlobal: 0.9f, alitas: 0.55f, coronas: 0.78f),
                Ala("Valquiria Rúnica", (Color[])(object)new Color[3]
                {
                    new Color(218, 232, 255),
                    new Color(130, 150, 190),
                    new Color(22, 28, 48)
                }, new Color(150, 170, 210), "Ruido_13", 7, 92f, 54f, 3.5f, 17f, 11f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0f, 5f, 0.45f, 0.5f, 0.3f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 1, 1f),
                Ala("Quetzal Emplumado", (Color[])(object)new Color[3]
                {
                    new Color(94, 222, 198),
                    new Color(46, 168, 146),
                    new Color(10, 44, 40)
                }, new Color(70, 160, 150), "Ruido_6", 7, 92f, 56f, 3.5f, 18f, 12f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.22f, 0.42f, 5f, 0.45f, 0.5f, 0.05f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 2, 1.05f, 1f, 1f, lisas: true, escalaGlobal: 0.92f, alitas: 0.5f, coronas: 0.66f),
                Ala("Fénix del Renacer", (Color[])(object)new Color[3]
                {
                    new Color(255, 244, 214),
                    new Color(255, 150, 64),
                    new Color(150, 40, 20)
                }, new Color(230, 140, 90), "Ruido_14", 5, 90f, 52f, 3.5f, 19f, 12f, 0.045f, 0.9f, 0.22f, 1.54f, 0.12f, 0.14f, 0.3f, 5f, 0.45f, 0.5f, 0.05f, 0.085f, 0.22f, 0.018f, 1.15f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 1, 1.05f, 1f, 1f, lisas: true, escalaGlobal: 0.9f, alitas: 0.55f, coronas: 0.7f),
                Ala("Tengu del Crepúsculo", (Color[])(object)new Color[3]
                {
                    new Color(92, 110, 158),
                    new Color(38, 46, 76),
                    new Color(8, 10, 20)
                }, new Color(70, 84, 120), "Ruido_6", 7, 90f, 52f, 3.5f, 17f, 11f, 0.5f, 0.045f, 0.22f, 1.54f, 0.12f, 0.14f, 0.2f, 5f, 0.45f, 0.5f, 0.55f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.8f, 0.3f, 0.36f, 2f, 0.15f, 1f, 1f, 1f, 1.05f, 3, 1.05f),
                Ala("Dragón del Vacío", (Color[])(object)new Color[3]
                {
                    new Color(200, 64, 72),
                    new Color(108, 28, 40),
                    new Color(20, 6, 10)
                }, new Color(150, 60, 70), "Ruido_6", 2, 96f, 60f, 4.5f, 24f, 16f, 0.5f, 0.92f, 0.22f, 1.6f, 0.12f, 0.14f, 0.18f, 5f, 0.62f, 0.5f, 0.05f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.9f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 3, 1.05f, 1f, 1f, lisas: true, escalaGlobal: 0.95f, alitas: 0.5f, coronas: 0.62f),
                // ==============================================================
                //  v6.137 — LAS DOS COPIAS DE LA VALQUIRIA RÚNICA (la
                //  letra: «hacer dos copias, en una quita las plumas y
                //  no toques nada mas, en la otra intenta darle una
                //  forma lisa a las plumas y no toques nada mas»). EL
                //  ALMA PLATA INTACTA (misma paleta, mismo Ruido_13,
                //  mismo tempo): SOLO el cuerpo cambia.
                // ==============================================================
                //  12 — SIN PLUMAS: el abanico de SIETE plumas de lanza
                //  se va; quedan las DOS plumas estructurales (el mínimo
                //  que la librería teje como vela — nada más se toca).
                Ala("Valquiria Sin Plumas", (Color[])(object)new Color[3]
                {
                    new Color(218, 232, 255),
                    new Color(130, 150, 190),
                    new Color(22, 28, 48)
                }, new Color(150, 170, 210), "Ruido_13", 2, 92f, 54f, 3.5f, 17f, 11f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0f, 5f, 0.45f, 0.5f, 0.3f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 1, 1f),
                //  13 — LISA: la MISMA receta lisa de la casa (v6.129:
                //  las plumas dejan de ser TIRAS — la vela continua del
                //  borde maestro; las siete plumas viven como armadura
                //  invisible que alimenta la superficie).
                Ala("Valquiria Lisa", (Color[])(object)new Color[3]
                {
                    new Color(218, 232, 255),
                    new Color(130, 150, 190),
                    new Color(22, 28, 48)
                }, new Color(150, 170, 210), "Ruido_13", 7, 92f, 54f, 3.5f, 17f, 11f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0f, 5f, 0.45f, 0.5f, 0.3f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 1, 1f, lisas: true, soloRunas: true),
                // ==============================================================
                //  v6.139 — 14 — LAS ALAS RÚNICAS (la letra: «mejora
                //  esas runas añadiendo unas alas de solo runas
                //  basandote en como se ve las alas valquiria lisa,
                //  estas se llamaran alas runicas, usa el mismo sistema
                //  de runas que usaste para valquiria lisa y mejoralo»):
                //  la MISMA alma plata de la valquiria (la paleta del
                //  cielo de batalla, el futhark dorado, el Ruido_13) —
                //  pero el ala YA NO ES VELA: es ESCRITURA. El enjambre
                //  de glifos dibuja el BORDE MAESTRO (la curva de la
                //  vela lisa), la VELA interior y las PUNTAS — con la
                //  runa MAYOR coronando cada punta. (El cuerpo muere
                //  igual que en la Lisa: SoloRunas — pero aquí el
                //  enjambre es DENSO: el ala entera vive en glifos.)
                // ==============================================================
                Ala("Alas Rúnicas", (Color[])(object)new Color[3]
                {
                    new Color(218, 232, 255),
                    new Color(130, 150, 190),
                    new Color(22, 28, 48)
                }, new Color(150, 170, 210), "Ruido_13", 7, 92f, 54f, 3.5f, 17f, 11f, 0.5f, 0.92f, 0.22f, 1.54f, 0.12f, 0.14f, 0f, 5f, 0.45f, 0.5f, 0.3f, 0.085f, 0.16f, 0.018f, 0.95f, 1f, 0.88f, 0.3f, 0.36f, 0.62f, 0.15f, 1f, 1f, 1f, 1.05f, 1, 1.35f, lisas: true, soloRunas: true, enjambre: true)
            };
        }

        private static EstiloAlas Ala(string _, Color[] paleta, Color dia, string ruido, int plumas = 5, float largoInt = 88f, float largoExt = 48f, float raiz = 3.5f, float punta = 14f, float puntaAbierta = 8f, float plegadoMin = 0.5f, float plegadoMax = 0.92f, float abiertoMin = 0.22f, float abiertoMax = 1.54f, float inclinacion = 0.12f, float barrido = 0.14f, float curva = 0f, float anclajeSep = 5f, float vientre = 0.35f, float afilada = 1f, float filosa = 0.3f, float hueEntre = 0.085f, float hueLargo = 0.16f, float hueTiempo = 0.018f, float flap = 1f, float desgarre = 1f, float nucleo = 0.92f, float nucleoFrac = 0.3f, float cuerpo = 0.34f, float cuerpoFrac = 0.62f, float halo = 0.13f, float ruidoInten = 1f, float ruidoEscala = 1f, float ruidoFlujo = 1f, float luz = 1f, byte runas = 0, float runasInten = 0f, float membrana = 0f, float redonda = 0f, bool lisas = false, float escalaGlobal = 1f, float alitas = 0f, float coronas = 0f, bool soloRunas = false, bool enjambre = false)
        {
            //IL_0012: Unknown result type (might be due to invalid IL or missing references)
            //IL_0013: Unknown result type (might be due to invalid IL or missing references)
            return new EstiloAlas
            {
                Membrana = membrana,
                Redonda = redonda,
                Paleta = paleta,
                ColorDia = dia,
                FuerzaDia = 0.62f,
                Plumas = plumas,
                LargoInterior = largoInt,
                LargoExterior = largoExt,
                RaizSemiancho = raiz,
                PuntaSemianchoBase = punta,
                PuntaSemianchoAbierto = puntaAbierta,
                PlegadoMin = plegadoMin,
                PlegadoMax = plegadoMax,
                AbiertoMin = abiertoMin,
                AbiertoMax = abiertoMax,
                Inclinacion = inclinacion,
                Barrido = barrido,
                Curva = curva,
                AnclajeSep = anclajeSep,
                Vientre = vientre,
                Afilada = afilada,
                Filosa = filosa,
                HueEntre = hueEntre,
                HueLargo = hueLargo,
                HueTiempo = hueTiempo,
                FlapVel = flap,
                Desgarre = desgarre,
                NucleoInten = nucleo,
                NucleoFrac = nucleoFrac,
                CuerpoInten = cuerpo,
                CuerpoFrac = cuerpoFrac,
                HaloInten = halo,
                Ruido = "AethonModPrueba/Content/Effects/Procedural/" + ruido,
                RuidoInten = ruidoInten,
                RuidoEscala = ruidoEscala,
                RuidoFlujo = ruidoFlujo,
                Luz = luz,
                Runas = runas,
                RunasInten = runasInten,
                Lisas = lisas,
                EscalaGlobal = escalaGlobal,
                Alitas = alitas,
                SoloRunas = soloRunas,
                Enjambre = enjambre
            };
        }

        public static ref readonly EstiloAlas De(byte indice)
        {
            if (indice <= 0 || indice >= Todos.Length)
            {
                return ref Todos[1];
            }
            return ref Todos[indice];
        }
    }
}
