using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Weapons;
using AethonMod.Content.Weapons.V20;
using AethonMod.Content.Weapons.Cosmic;
using AethonMod.Content.Items.Cosmetics;
using AethonMod.Content.Items.Alas;
using AethonMod.Content.Weapons.Definitivas;

namespace AethonMod.Content.Items.Bolsas
{
    // ======================================================================
    //  v6.29 — LAS BOLSAS POR CATEGORÍA (v6.55.0: son VEINTICUATRO)
    //
    //  Petición del usuario: "crea varias bolsas para todas las armas que me
    //  tienes que dar no solo una y separalas por categorías, una categoría
    //  por bolsa". La bolsa única del Arsenal (v6.27) se retira y el kit de
    //  pruebas entrega UNA BOLSA POR CATEGORÍA — cada una con la semántica
    //  de garantía de la casa (solo lo que falte, permanente, reabrible).
    //
    //  Las 99 Dummies de prueba se entregan APARTE (directo al inventario,
    //  garantizadas en cada entrada al mundo).
    // ======================================================================

    /// <summary>1 — EL KIT DEL PROBADOR: las herramientas de prueba del mod.</summary>
    public class BolsaProbador : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa del Probador";
        protected override string NombreCorto => "Bolsa del Probador";
        protected override Color ColorFiesta => new(255, 216, 107);
        protected override string Nota => "Las herramientas de pruebas de Aethon";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // v6.50.117 — LA PURGA DEL GÉNESIS: el Fragmento Génesis salió
            // de la bolsa del probador (murió con el fragmento — LA CAÍDA
            // es la única vía del libro).
            l.Add((ItemID.GoldBar, 100));
            l.Add((ModContent.ItemType<LevelUpTester>(), 1));
            l.Add((ModContent.ItemType<BossSummonBag>(), 1));
            // v6.67 — EL OJO DEL CIELO: la ventana de misiones del
            // despertar (el checklist de la caza y de los peldaños —
            // para ver el camino entero sin salir del mundo).
            l.Add((ModContent.ItemType<Llamados.OjoDelCieloItem>(), 1));
            l.Add((ModContent.ItemType<Items.SeerOrb>(), 1));
            l.Add((ModContent.ItemType<Weapons.TestMagicRing>(), 1));
            l.Add((ModContent.ItemType<Weapons.TestSparkle>(), 1));
            l.Add((ModContent.ItemType<Weapons.ProjBeam>(), 1));
            l.Add((ModContent.ItemType<Weapons.TestMagicRingV2>(), 1));
            // v6.50.76 — EL PRISMA DE PAISAJES FUE RETIRADO: era el tester
            // de CieloLib (la librería del fondo eliminada — la que rompía
            // el fondo de las cuevas).
            // v6.50.117 — LA PURGA DEL GÉNESIS: el Altar Antiguo
            // colocable salió de la bolsa (murió con el altar — su flujo
            // ya no existe: LA CAÍDA lo sustituye).
            // v6.47 — LA CARNADA DEL GRIMORIO: el probador del evento de las
            // oleadas del hambre (clic der prepara 1..10 oleadas, clic izq
            // desata la furia). Sin esperas: el festín a la carta.
            l.Add((ModContent.ItemType<Items.CarnadaDelGrimorio>(), 1));
            // v6.50.110 — LA ESENCIA DE HAMBRE: el probador del reloj
            // nervioso del Eterno (+5% de hambre por uso, no consumible —
            // la letra: «para comprobar si funciona»).
            l.Add((ModContent.ItemType<Items.EsenciaHambre>(), 1));
            // v6.50.112 — LA PÁGINA EN BLANCO: el probador de LA PRIMERA
            // CENA (borra la lista de jefes devorados del portador — cada
            // tipo de jefe vuelve a estrenar su cena, no consumible — la
            // letra: «un item que reinicie el contador de los jefes para
            // verificar como devora los jefes»).
            l.Add((ModContent.ItemType<Items.PaginaEnBlanco>(), 1));
            // v6.50.75 — EL RELOJ DE ARENA DEL ESCRIBA: el probador del
            // cielo («un clic y es de día, otro clic y es de noche») —
            // para ver el ambiente de la oleada en sus dos caras (el
            // eclipse morado de día / la luna carmesí de noche) sin
            // esperar al atardecer real del mundo.
            l.Add((ModContent.ItemType<Items.RelojDeArenaDelEscriba>(), 1));
            // v6.47 — LOS LLAMADOS (v6.50.61 — LA PURGA: solo queda el
            // llamado del FINAL — el grimorio mismo responde a su nombre).
            l.Add((ModContent.ItemType<Items.Llamados.NombreDeAethon>(), 1));
            // v6.50.91 — EL CÓDICE VIVO FUE BORRADO por completo (la letra
            // del usuario: «El Codice Vivo lo puedes borrar por completo ya
            // no es necesario»): su levitación vive en el espíritu flotante
            // del Grimorio Nervioso.
            // v6.50.83 — EL GRIMORIO HAMBRIENTO: la DEMO del hambre (v6.50.82
            // nació con receta de 5 madera pero SIN entrega — la lección
            // v6.50.63 otra vez: "te olvidaste darle las armas al jugador").
            // El ciclo completo en UN MINUTO: parpadeo 10-20 s → 2 s, el iris
            // persigue el cursor cada vez más rápido y vira de dorado a rojo;
            // clic derecho reinicia el apetito.
            l.Add((ModContent.ItemType<GrimorioHambriento>(), 1));
            // v6.50.92 — LA FAMILIA SE ENCOGE A DOS (la letra del usuario:
            // «borra al grimorio hambriento inestable y al erratico, deja
            // el original y al nervioso»): el Errático (.87) y el Inestable
            // (.89) quedan BORRADOS — viven el original SERENO y el Nervioso
            // HAMBRIENTO (caza, impaciencia y fuga — v6.50.91).
            l.Add((ModContent.ItemType<GrimorioHambrientoNervioso>(), 1));
            // v6.50.102 — EL GRIMORIO SELLADO MURIÓ (la letra del usuario:
            // «también borra el grimorio sellado»): su sistema
            // Observado/Desborde y sus proyectiles (Fragmento/Apertura de
            // Aethon) fueron con él — el arsenal de pruebas no lo extraña.
            // v6.50.49 — EL INVOCADOR NUMERO 2 MURIÓ con su jefe («borra
            // al segundo jefe, se ve horrible, dejemos al primero, es
            // mucho mejor») — la bolsa solo sirve al primero.
            return l;
        }
    }

    /// <summary>2 — LOS BASTONES FUNDACIONALES: los que empezaron todo
    /// (v6.41: EL GRIMORIO ETERNO entra en la bolsa — el arma raíz del
    /// mod no estaba en NINGUNA y no había forma de probarla sin
    /// fabricarla; ahora los cinco del alba). </summary>
    public class BolsaFundacionales : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Bastones Fundacionales";
        protected override string NombreCorto => "Bolsa de los Fundacionales";
        protected override Color ColorFiesta => new(90, 220, 255);
        protected override string Nota => "El grimorio raíz, su suspiro y los cuatro bastones del alba";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.GrimoireEternal>(), 1));
            // v6.189 — EL SUSPIRO DEL CRISTAL (T9, la letra: «crea una nueva arma simple
            // que dispare el mismo proyectil basico que el grimorio del eterno…»): dispara
            // la estrella básica del Grimorio, así que nace en SU bolsa, a su lado
            // (R8: toda arma nueva se registra en dos sitios: aquí y el TestingPlayer).
            l.Add((ModContent.ItemType<Weapons.Suspiro.SuspiroDelCristal>(), 1));
            l.Add((ModContent.ItemType<Weapons.V20.SupernovaStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.V20.PlasmaStormStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.V20.PhoenixNovaStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.V20.QuantumSplitStaff>(), 1));
            return l;
        }
    }

    /// <summary>3 — LOS CLÁSICOS CÓSMICOS: el sol y las criaturas vivas.</summary>
    public class BolsaClasicosCosmicos : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Clásicos Cósmicos";
        protected override string NombreCorto => "Bolsa de los Clásicos Cósmicos";
        protected override Color ColorFiesta => new(255, 200, 90);
        protected override string Nota => "El sol primordial y sus criaturas";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.SunStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.MedusaNebularStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.LivingCometStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.LivingPulsarStaff>(), 1));
            // v6.85 — EL RÉQUIEM DEL PÚLSAR (v6.82: las cinco técnicas
            // cósmicas premium — faro rotante + estela Catmull-Rom +
            // overbright ×1.4 + pulsos + colapso con aberración R/G/B)
            // nació con receta de 5 maderas pero SIN bolsa (la lección de
            // siempre: «te olvidaste darle… al jugador»). Su familia es la
            // de los púlsares: aquí vive.
            return l;
        }
    }

    /// <summary>4 — LOS AGUJEROS NEGROS: los once definitivos (doc-rot v6.50.3).</summary>
    public class BolsaAgujerosNegros : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Agujeros Negros";
        protected override string NombreCorto => "Bolsa de los Agujeros Negros";
        protected override Color ColorFiesta => new(170, 90, 255);
        // v6.51.0 — EL AGUJERO NEGRO NORMAL MURIÓ (la letra: «quiero
        // que borres al agujero negro normal del paquete, solo deben
        // estar los agujeros negros runicos»): DIEZ formas, todas
        // rúnicas.
        protected override string Nota => "Diez formas rúnicas de devorar la luz";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.OlvidoBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.CosmicBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.UmbralBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.BrumaBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SupremoBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SupremoAuroraBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.UmbralAscendidoBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.BrumaAscendidoBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.CosmicAscendidoBlackHoleStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.OlvidoAscendidoBlackHoleStaff>(), 1));
            // v6.85 — LA LECCIÓN v6.82 OTRA VEZ (la letra: «te olvidaste de
            // darle el nuevo agujero negro rúnico al jugador y de meterlo
            // en la bolsa de agujeros negros»): EL AGUJERO ABSOLUTO — el
            // bastón de las CUATRO CORONAS (v6.82 lo creó con su receta de
            // 5 maderas pero NUNCA entró en la bolsa: el jugador tenía que
            // fabricarlo). La bolsa es la vía del kit — la receta es el
            // respaldo. Once formas rúnicas: la cima del catálogo.
            // v6.147 — EL PURO ENTRA A LA BOLSA (la letra del usuario:
            // «el Agujero Rúnico Puro debes darselo al jugador en forma
            // de arma no lo veo» + «metelo en la bolsa de agujeros
            // negros runicos»): el agujero PURO de la v6.146 vivía solo
            // dentro del Rayo Convergente (la ruleta) — ahora tiene SU
            // BASTÓN y viaja con la familia. Doce formas rúnicas.
            l.Add((ModContent.ItemType<Weapons.Cosmic.AgujeroRunicoPuroStaff>(), 1));
            return l;
        }
    }

    /// <summary>5 — LOS SOLES RÚNICOS: la veintena completa.</summary>
    public class BolsaSolesRunicos : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Soles Rúnicos";
        protected override string NombreCorto => "Bolsa de los Soles Rúnicos";
        protected override Color ColorFiesta => new(255, 150, 60);
        protected override string Nota => "Del sol de un anillo al Gran Sellado";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico1Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico2Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico3Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico4Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico5Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico6Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico7Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico8Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico9Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico10Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico11Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico12Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico13Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico14Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico15Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico16Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico17Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico18Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico19Staff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolRunico20Staff>(), 1));
            // v6.189 — EL SOL CORONADO entra a la bolsa de los soles rúnicos (R8: su archivo + el kit de bolsas)
            l.Add((ModContent.ItemType<Weapons.Cosmic.SolCoronado>(), 1));
            return l;
        }
    }

    /// <summary>6 — LAS ESTRELLAS REALES: las que existen de verdad.</summary>
    public class BolsaEstrellasReales : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Estrellas Reales";
        protected override string NombreCorto => "Bolsa de las Estrellas Reales";
        protected override Color ColorFiesta => new(150, 190, 255);
        protected override string Nota => "Física de verdad convertida en armas";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.NeutronStarStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.PulsarStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.WhiteDwarfStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.DeadStarStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.RedSupergiantStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.MagnetarStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.CicloEstelarStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.SembradorCementeralStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.ColapsoMagnetarStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.LagrimasSolMoribundoStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.DecretoEclipseStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.CometaErranteStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.NovaEncadenadaStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.TelarConstelacionesStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.LluviaMeteorosStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.AbrazoNebulosaStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.FiloHorizonteStaff>(), 1));
            return l;
        }
    }

    /// <summary>7 — LAS ARMAS DE LAS LIBRERÍAS: las que usan nuestras VFX
    /// (v6.50.18 — EL CETRO DEL TRUENO PERLIN entra en la bolsa: el arma
    /// de rayos por ruido de v6.50.17 nació SOLO con receta de 5 maderas y
    /// el usuario la pidió en mano — petición: «la nueva arma, Cetro del
    /// Trueno Perlin tienes que dársela al jugador». Va junto a su
    /// hermano de rayos, el Cetro del Trueno Rúnico, que ya vive aquí.)
    /// </summary>
    public class BolsaArmasLibrerias : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Armas de las Librerías";
        protected override string NombreCorto => "Bolsa de las Librerías";
        protected override Color ColorFiesta => new(190, 120, 255);
        protected override string Nota => "Cada una es un concierto de nuestras librerías VFX";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.SinfoniaPrimordialStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.TormentaNebularStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.LanzaAlbaStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.EclipsePrimordialStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.StormRuneStaff>(), 1));
            // v6.50.18 — EL CETRO DEL TRUENO PERLIN: el séptimo concierto
            // (la librería nueva de rayos por ruido de Perlin).
            l.Add((ModContent.ItemType<Weapons.Cosmic.TruenoPerlinStaff>(), 1));
            return l;
        }
    }

    /// <summary>8 — LOS BASTONES CREATIVOS: los experimentos de la casa.</summary>
    public class BolsaBastonesCreativos : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Bastones Creativos";
        protected override string NombreCorto => "Bolsa de los Creativos";
        protected override Color ColorFiesta => new(90, 230, 200);
        protected override string Nota => "El gauge, el péndulo, el coro y demás rarezas";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.RelojArenaStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.MareaGravitatoriaStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.EnjambrePrismaticoStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.PenduloJuicioStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.CoroEspectralStaff>(), 1));
            return l;
        }
    }

    /// <summary>9 — LOS EXHUMADOS: las formas nuevas de v6.29.</summary>
    public class BolsaExhumados : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Exhumados";
        protected override string NombreCorto => "Bolsa de los Exhumados";
        protected override Color ColorFiesta => new(255, 90, 110);
        protected override string Nota => "Las formas exhumadas: el rencor y la eminencia";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.RencorPrimordialStaff>(), 1));
            l.Add((ModContent.ItemType<Weapons.Cosmic.EminenciaAtrozStaff>(), 1));
            return l;
        }
    }

    /// <summary>10 — LOS COSMÉTICOS: las coronas de la casa + LOS TRES
    /// ACCESORIOS DE LAS LIBRERÍAS DE SIGNOS MÁGICOS (v6.35: los sellos y
    /// anillos que rodean al jugador) + EL ANILLO RÚNICO DORSAL (v6.36:
    /// la firma del vacío en la espalda) + LA CORONA RÚNICA DE AURA y LA
    /// FORMA ASCENDIDA (v6.48: las DOS auras de AURALIB por el PORTADOR
    /// aditivo — el pentágono violeta-oro y la luz primordial de Aethon).
    /// </summary>
    public class BolsaCosmeticos : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Cosméticos";
        protected override string NombreCorto => "Bolsa de los Cosméticos";
        protected override Color ColorFiesta => new(255, 140, 220);
        protected override string Nota => "Coronas, sellos y anillos que se ciñen a tu personaje";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Cosmetics.VoidCrownItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.RuneCrownItem>(), 1));
            l.Add((ModContent.ItemType<Accessories.SelloGenesisItem>(), 1));
            l.Add((ModContent.ItemType<Accessories.AnillosSolRunicoItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.AnilloRunicoDorsalItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaItem>(), 1));
            // v6.50.48 — LA FORMA ASCENDIDA 2: la apoteosis absoluta.
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaDosItem>(), 1));
            // v6.50.49 — LA FORMA ASCENDIDA 3: EL TRONO (la divinidad
            // celestial canonica) + EL AETHON MENOR (la mascota de luz).
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaTresItem>(), 1));
            // v6.50.53 — LA FORMA ASCENDIDA 4: EL SERAFÍN (la cuarta luz —
            // el que arde: seis alas, halo triple, corona, bruma y rayos).
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaCuatroItem>(), 1));
            // v6.112 — LAS LUCES 5, 6, 7, 9 Y 10 MURIERON por la letra del
            // usuario («las otras formas 5, 6, 7, 9, 10 pueden ser borradas»)
            // — su lugar en la bolsa murió con ellas.
            // v6.110/v6.111 — LA FORMA ASCENDIDA 8 (LAS OFANIM — las
            // ruedas dentro de ruedas de Ezequiel: la octava luz que el
            // usuario conservó en la v6.112).
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaOchoItem>(), 1));
            // v6.103 — EL ESTANDARTE DEL JUICIO murió en la v6.109 (la
            // letra: «ya puedes borrar los otros 2 estandarte») — su
            // lugar en la bolsa lo hereda EL AURA DEL VACÍO (abajo, en
            // la Bolsa de las Auras, que es SU casa).
            l.Add((ModContent.ItemType<Items.Llamados.AethonMenorItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.BrasaDelEclipseItem>(), 1));
            // v6.51.4 — EL BRILLO DE LOS SOLES RÚNICOS también viaja en la
            // bolsa (la letra: «este item añadelo a la bolsa de comsetico»).
            l.Add((ModContent.ItemType<Cosmetics.BrilloSolarItem>(), 1));
            // v6.53 → v6.113 — LA AURORA DE TINTA MURIÓ en la purga de las
            // alas (la letra: «el resto de alas las puedes borrar»): el
            // accesorio de vuelo de la casa son ahora LAS CINCO RÚNICAS de
            // la Bolsa de las Alas.
            return l;
        }
    }

    /// <summary>11 — LAS DOS FORMAS (v6.33): LAS 4 ARMAS QUE NACIERON DE LAS
    /// DOS FORMAS DE USO de las armas investigadas — su propia bolsa para que
    /// sean IMPOSIBLES de perder de vista (la queja del usuario: "no veo las
    /// 4 armas nuevas de las dos formas").</summary>
    public class BolsaDosFormas : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Dos Formas";
        protected override string NombreCorto => "Bolsa de las Dos Formas";
        protected override Color ColorFiesta => new(120, 230, 180);
        protected override string Nota => "Cada arma nació de una forma de uso distinta";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<SembradorCementeralStaff>(), 1));
            l.Add((ModContent.ItemType<ColapsoMagnetarStaff>(), 1));
            l.Add((ModContent.ItemType<LagrimasSolMoribundoStaff>(), 1));
            l.Add((ModContent.ItemType<DecretoEclipseStaff>(), 1));
            return l;
        }
    }

    /// <summary>12 — LOS DESGARROS (v6.33 + v6.35): el clásico + LOS 4
    /// de la primera tanda + LOS 4 NUEVOS de la segunda (el corazón, la
    /// garganta, el umbral y el leviatán).</summary>
    public class BolsaDesgarros : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Desgarros de Realidad";
        protected override string NombreCorto => "Bolsa de los Desgarros";
        protected override Color ColorFiesta => new(0, 229, 255);
        protected override string Nota => "Nueve formas de romper el tejido del mundo";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<SuturaCuanticaStaff>(), 1));
            l.Add((ModContent.ItemType<PortalDimensionalStaff>(), 1));
            l.Add((ModContent.ItemType<PliegueEspacioStaff>(), 1));
            l.Add((ModContent.ItemType<HeridaElectricaStaff>(), 1));
            l.Add((ModContent.ItemType<CorazonColapsoStaff>(), 1));
            l.Add((ModContent.ItemType<GargantaVacioStaff>(), 1));
            l.Add((ModContent.ItemType<UmbralRotoStaff>(), 1));
            l.Add((ModContent.ItemType<LeviatanEspectralStaff>(), 1));
            return l;
        }
    }

    /// <summary>13 — LOS CÓDIGOS VIVOS (v6.36): LAS 4 ARMAS QUE NACIERON
    /// DE LOS CÓDIGOS DE LAS IMÁGENES DEL USUARIO — cada una es la
    /// traducción C# de una demo web hecha arma (la cadena follow, el
    /// agujero negro con lente, el sol que late y la sierpe de 16
    /// segmentos). Su propia bolsa: códigos ajenos que aprendieron a
    /// vivir aquí.</summary>
    public class BolsaCodigosVivos : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Códigos Vivos";
        protected override string NombreCorto => "Bolsa de los Códigos Vivos";
        protected override Color ColorFiesta => new(120, 255, 190);
        protected override string Nota => "Cuatro códigos ajenos que aprendieron a vivir aquí";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<DanzaOrbesStaff>(), 1));
            l.Add((ModContent.ItemType<LenteAbismoStaff>(), 1));
            l.Add((ModContent.ItemType<SolVivoStaff>(), 1));
            l.Add((ModContent.ItemType<SierpeEstelarStaff>(), 1));
            return l;
        }
    }

    /// <summary>14 — LAS SIERPES (v6.38): LA FAMILIA COMPLETA — la sierpe
    /// estelar original (INTACTA) y sus once descendientes: diez formas
    /// nuevas de mover la misma cadena (el anillo, la caravana, la
    /// anguila, el ciempiés, el látigo, la víbora, la boa, el farol, la
    /// cinta y la manada — cada una nacida de un patrón distinto del
    /// informe de locomoción) y LA CRÍA: la sierpe hecha minion.</summary>
    public class BolsaSierpes : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Sierpes";
        protected override string NombreCorto => "Bolsa de las Sierpes";
        protected override Color ColorFiesta => new(170, 240, 255);
        protected override string Nota => "La sierpe estelar y sus once descendientes: cada una nada distinto";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<SierpeEstelarStaff>(), 1));       // LA MADRE (intacta)
            l.Add((ModContent.ItemType<OuroborosAstralStaff>(), 1));      // el anillo que se persigue
            l.Add((ModContent.ItemType<CaravanaEspectralStaff>(), 1));    // el tren del camino-memoria
            l.Add((ModContent.ItemType<AnguilaSolarStaff>(), 1));         // la fórmula ondulante
            l.Add((ModContent.ItemType<CienpiesRunicoStaff>(), 1));       // la marcha metacronal
            l.Add((ModContent.ItemType<FlageloEstelarStaff>(), 1));       // el látigo que chasquea
            l.Add((ModContent.ItemType<ViboraGenesiacaStaff>(), 1));      // la doble hélice
            l.Add((ModContent.ItemType<BoaEclipseStaff>(), 1));           // la que abraza
            l.Add((ModContent.ItemType<FarolGuardianStaff>(), 1));        // la que alcanza
            l.Add((ModContent.ItemType<CintaAuroraStaff>(), 1));          // la que ondea
            l.Add((ModContent.ItemType<ManadaAstralStaff>(), 1));         // la manada elástica
            l.Add((ModContent.ItemType<CriaEstelarStaff>(), 1));          // LA CRÍA (minion)
            return l;
        }
    }

    /// <summary>15 — LOS HUÉSPEDES (v6.41): LAS ARMAS DE PRUEBAS NACIDAS
    /// DE RÉPLICAS — el tentáculo del vacío (el tomo de la apatía nula)
    /// y el fragmento de supernova (la singularidad alada hecha minion),
    /// más el bastón de los tajos astrales (v6.40, que se quedó sin
    /// bolsa). Su propia bolsa: son armas de PRUEBAS fieles a su fuente
    /// de estudio — visitantes en el arsenal.</summary>
    public class BolsaHuespedes : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Huéspedes";
        protected override string NombreCorto => "Bolsa de los Huéspedes";
        protected override Color ColorFiesta => new(140, 255, 160);
        protected override string Nota => "Réplicas de prueba: el tentáculo, el fragmento y los tajos astrales";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<TomoApatiaNula>(), 1));            // el tentáculo del vacío
            l.Add((ModContent.ItemType<FragmentoSupernovaStaff>(), 1));   // la singularidad alada (minion)
            l.Add((ModContent.ItemType<TajosAstralesStaff>(), 1));        // v6.40: los tajos del anime
            return l;
        }
    }

    /// <summary>16 — LAS APUESTAS (v6.42): LAS CINCO ARMAS EN LAS QUE LA
    /// CASA APOSTÓ — cinco mecánicas distintas de juego (el ritmo, la
    /// cadencia creciente, la zona melee, el parry defensivo y el eco
    /// encadenado) más EL VERBO PRIMORDIAL: la palabra que las une a
    /// todas, el arma que habla con TODAS las bibliotecas de la casa
    /// en sus siete movimientos.</summary>
    public class BolsaApuestas : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Apuestas";
        protected override string NombreCorto => "Bolsa de las Apuestas";
        protected override Color ColorFiesta => new(255, 230, 140);
        protected override string Nota => "Cinco apuestas de la casa y la palabra que las une";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<MetronomoPulsar>(), 1));       // APUESTA 1: el ritmo
            l.Add((ModContent.ItemType<VelaSolar>(), 1));             // APUESTA 2: la cadencia
            l.Add((ModContent.ItemType<GuadanaDesgarro>(), 1));       // APUESTA 3: la zona melee
            l.Add((ModContent.ItemType<EgidaNova>(), 1));             // APUESTA 4: el parry
            l.Add((ModContent.ItemType<EcoCuantico>(), 1));           // APUESTA 5: el eco
            l.Add((ModContent.ItemType<VerboPrimordialStaff>(), 1));  // EL VERBO (todas las librerías)
            return l;
        }
    }

    /// <summary>17 — LAS IDEAS DEL GRIMORIO (v6.50.19): LOS SEIS CONCEPTOS
    /// de lo que será EL PROYECTIL DEL GRIMORIO (hoy dispara el Nightglow
    /// vanilla — el proyectil del arma de la Emperatriz de la Luz). Cada
    /// arma es una IDEA completa que EVOLUCIONA con el nivel del Grimorio
    /// del Eterno que lleves encima: empieza simple y sube su escalera
    /// (nivel 6 · 12 · 20). Petición del usuario: "si tienes ideas sobre
    /// tipos de proyectiles para el grimorio, crea varias armas con esas
    /// ideas y ponlas en una nueva bolsa de ideas de proyectiles".</summary>
    public class BolsaIdeasGrimorio : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Ideas del Grimorio";
        protected override string NombreCorto => "Bolsa de las Ideas del Grimorio";
        protected override Color ColorFiesta => new(196, 150, 255);
        protected override string Nota => "Seis futuros del proyectil del grimorio: evolucionan con su nivel";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.IdeasFolioErrante>(), 1));      // la página rebaño
            l.Add((ModContent.ItemType<Weapons.Cosmic.IdeasPlumaPrimordial>(), 1));   // la pluma que escribe
            l.Add((ModContent.ItemType<Weapons.Cosmic.IdeasSelloErrante>(), 1));      // el sello que encadena
            l.Add((ModContent.ItemType<Weapons.Cosmic.IdeasLenguaTinta>(), 1));       // la sierpe de tinta
            l.Add((ModContent.ItemType<Weapons.Cosmic.IdeasOjoTexto>(), 1));          // el ojo que lee
            l.Add((ModContent.ItemType<Weapons.Cosmic.IdeasVersoVivo>(), 1));         // la palabra viva
            return l;
        }
    }

    /// <summary>22 — LOS PROYECTILES DIGNOS (v6.51.4 → v6.51.5): LA
    /// SEGUNDA AUDICIÓN. La letra de la .51.5: «están feas no me
    /// gustan y no tienen estilo, ni efectos, ni brillos, ni glow, ni
    /// nada, las puedes borrar, en cambio deja el El Equinoccio
    /// Binario y modificalo… y crea otras armas en consecuencia que
    /// creas que se sean buenas ideas, recuerda meterle tantos efectos
    /// chulos como puedas, tienes todas las librerias a tu
    /// disposicion». LAS CINCO que quedan (todas con las librerías de
    /// la casa a tope): EL EQUINOCCIO BINARIO re-hecho (la pareja 931
    /// de El Equinoccio con el efecto binario: día = mini eclipse en
    /// área · noche = perfora y drena), EL ÍNDICE DEL GRIMORIO (el dedo
    /// que planta la cita y la valla de rayos de Perlin), LA LLUVIA DE
    /// VERSOS (la grieta que llueve versos y el capítulo que se cierra
    /// con tapas y dientes de garra), EL OJO QUE JUZGA (el ojo colosal
    /// con velo de cine y su veredicto: el rayo de la mirada) y EL
    /// CORAZÓN DEL MAGNETAR (la mezcla pedida: la órbita del Bastón +
    /// el Colapso del padre). (La 21ª bolsa es La Bolsa de la Cría —
    /// vive en Llamados.)</summary>
    public class BolsaProyectilesDignos : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de los Proyectiles Dignos";
        protected override string NombreCorto => "Bolsa de los Proyectiles Dignos";
        protected override Color ColorFiesta => new(255, 196, 110);
        protected override string Nota => "El arma digna del Grimorio: la binaria re-hecha (la pareja 931 con el reloj del mundo)";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<Weapons.Cosmic.DignosEquinoccioBinario>(), 1));  // LA BINARÍA re-hecha (la pareja 931 + el efecto binario)
            // v6.51.6 — LA SEGUNDA PURGA (la letra: «las nuevas armas
            //     creadas no sirven, asi que las puedes borrar»): el
            //     ÍNDICE, LA LLUVIA DE VERSOS, EL OJO QUE JUZGA y EL
            //     CORAZÓN DEL MAGNETAR murieron — la binaria queda sola.
            return l;
        }
    }

    /// <summary>18 — LOS RAYOS (v6.50.18): LA BOLSA EXCLUSIVA DE LAS ARMAS
    /// DE RAYO — la petición con nombre y apellidos: "pon las nuevas armas
    /// de rayos más las viejas en una bolsa exclusiva para armas de rayo".
    /// Las TRES NUEVAS (el Rayo Primordial — el rayo del clima de Terraria
    /// 1.4.5 portado 1:1 con LA OLA de energizado; el Arco de Sobretensión
    /// — el Arc Surge de vanilla: arcos carmesí mano→cursor enganchados a
    /// la mano; y v6.50.24 el Colmillo de Vena Trueno — la caída del
    /// dragón de la referencia: el trío parpadeante) MÁS las VIEJAS (el Cetro del
    /// Trueno Rúnico y el Cetro del Trueno Perlin).</summary>
    public class BolsaArmasRayo : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Armas de Rayo";
        protected override string NombreCorto => "Bolsa de los Rayos";
        protected override Color ColorFiesta => new(150, 225, 255);
        protected override string Nota => "El rayo de Terraria de verdad y todo el arsenal eléctrico";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // LAS NUEVAS (v6.50.18 — el puerto del sistema de vanilla 1.4.5)
            l.Add((ModContent.ItemType<Weapons.Cosmic.RayoPrimordialStaff>(), 1));   // el rayo del clima, de 1000 px
            l.Add((ModContent.ItemType<Weapons.Cosmic.ArcoSobretensionStaff>(), 1)); // el Arc Surge: arcos carmesí mano→cursor
            // v6.50.24 — EL COLMILLO DE VENA TRUENO (la petición: "para los
            // rayos crea una nueva arma basada en un dragón de venas de
            // trueno"): la caída del dragón — trío
            // parpadeante 1 naranja + 2 amarillos que cae del cielo,
            // telegrafiada, con cadena de 3.
            l.Add((ModContent.ItemType<Weapons.Cosmic.VenaTruenoStaff>(), 1));       // el dragón de venas: el trío de la caída
            // LAS VIEJAS
            l.Add((ModContent.ItemType<Weapons.Cosmic.StormRuneStaff>(), 1));        // el trueno rúnico del cielo
            l.Add((ModContent.ItemType<Weapons.Cosmic.TruenoPerlinStaff>(), 1));     // el arco de ruido Perlin
            // v6.53 — EL PRIMER TRAZO (la purga del Escriba: el arma del
            // rayo masivo muda a SU bolsa natural — la de las armas de
            // rayo; su render ahora vive la técnica del haz de plasma
            // de la investigación).
            l.Add((ModContent.ItemType<Weapons.PrimerTrazo>(), 1));             // el rayo masivo de fusión
            return l;
        }
    }

    /// <summary>19 — LAS FAUCES DEL GRIMORIO (v6.50.63): LAS CUATRO ARMAS DE
    /// LAS SOMBRAS DEVORADORAS (el homenaje al homúnculo de las sombras del
    /// anime de referencia). La
    /// lección anti-recurrencia de la v6.14.2 (cada arma nueva debe
    /// registrarse en el kit de entrega — el jugador NUNCA vuelve a
    /// quedarse sin sus armas). v6.50.71 — LOS ÚTILES DEL ESCRIBA (la
    /// letra del usuario: «las 3 nuevas armas se ven mal… volver a
    /// rediseñar las 3 armas nuevas»): LA SOMBRA DE LA PÁGINA (la base,
    /// INTACTA — el tentáculo fusiforme de carne que nace del jugador y
    /// devora con bruma), LA MANO DEL ESCRIBA (la garra colosal que
    /// CAMINA sobre sus dedos, agarra y hunde), LAS TIJERAS DE LA PÁGINA
    /// (las hojas curvas de filo de hueso que tijeretean) y LA PÁGINA
    /// ARRANCADA (el marco de cuaderno que ciñe, tiembla y arranca).
    /// Las cuatro disparan LA DEVORACIÓN: jefe a 1 de vida → su muerte
    /// se DETIENE → la sombra se lo come, CADA UNA con su firma de
    /// festín (3/11/12/13). TODAS exhalan BRUMA NEGRA. Las recetas de 5
    /// madera siguen como vía alternativa (protocolo v6.14.2).</summary>
    public class BolsaSombras : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Sombras";
        protected override string NombreCorto => "Bolsa de las Sombras";
        protected override Color ColorFiesta => new(196, 90, 255);
        protected override string Nota => "Las páginas de la sombra — donde hay sombra, la página mira (y la tinta vuela)";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // v6.50.72 — LA SOMBRA SOLA: el usuario jubiló a los ÚTILES DEL
            // ESCRIBA de la .71 («las 3 armas nuevas ya no son necesarias,
            // solo nos quedamos con La Sombra de la Página») — la familia
            // vuelve a ser UNA: la fauce tentacular aprobada.
            l.Add((ModContent.ItemType<Weapons.Sombras.SombraDeLaPagina>(), 1));  // LA ÚNICA: la aprobada por el usuario
            // v6.153 — LA PURGA DE LOS TOMOS (la letra: «borra todas las
            // sombras de la pagina extra, deja solo la sombra de la
            // pagina original»): los tomos 2-5 y la Sombra de Tinta
            // MURIERON — la familia es UNA (la original, lisa y negra).
            // v6.50.102 — LA TINTA VIVA MURIÓ (la letra del usuario:
            // «borra también tinta viva»): su Grieta de Tinta sigue viva
            // en el grimorio que la abrió — el disparo pertenece al libro.
            return l;
        }
    }
    /// <summary>20 — LA EMPERATRIZ (v6.50.99): LA ELEGIDA DEL ESTUDIO DEL
    /// PROYECTIL DE LA EMPERATRIZ DE LA LUZ. Las cuatro pruebas nacieron
    /// en la .99 (A: el clon cósmico con Observado/Desborde; B: el vanilla
    /// con el hue arreglado; C: el 873 friendly; y LA DUAL) — y la letra
    /// del usuario de la .102 sentenció: «creo que me quedo con el
    /// Equinoccio, puedes borrar las otras». VIVE EL EQUINOCCIO: el día y
    /// la noche en un libro (orbe DORADO CON LUZ de sol + orbe NEGRO de
    /// eclipse con rim violeta, SIN bruma desde la .102) — el disparo que
    /// además heredó EL GRIMORIO DEL ETERNO.</summary>
    public class BolsaEmperatriz : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de la Emperatriz";
        protected override string NombreCorto => "Bolsa de la Emperatriz";
        protected override Color ColorFiesta => new(255, 110, 180);
        protected override string Nota => "La elegida: el Equinoccio — el día y la noche en un libro";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // v6.50.102 — LA ELEGIDA (la letra: «creo que me quedo con el
            // Equinoccio, puedes borrar las otras»): las pruebas A/B/C
            // murieron — vive LA DUAL, ahora sin bruma.
            l.Add((ModContent.ItemType<Weapons.Emperatriz.Equinoccio>(), 1));
            return l;
        }
    }

    // v6.54.2 — LA BOLSA DE LAS ARMAS COPIADAS SE RETIRÓ COMPLETA: era
    // el arsenal de las 5 armas nacidas del video de referencia
    // (v6.52.2); con la purga final del material ajeno, las armas, sus
    // proyectiles, la bolsa y su icono se fueron juntos (las versiones
    // 100 % casa vivían en la bolsa de la investigación — también
    // retirada en la v6.55.0).

    // ======================================================================
    //  v6.55.0 — LA BOLSA DE LAS ALAS VIVE POR SU CUENTA (la letra:
    //  «borra la bolsa de investigación con todas sus armas que ninguna
    //  sirve, deja la bolsa de definitiva y la bolsa de alas»): las
    //  quince alas procedurales se entregan APARTE en el kit de pruebas
    //  y viajan DENTRO del Cofre del Arsenal (la maestra).
    // ======================================================================

    // v6.56.0 — clase reconstruida del BINARIO verificado tras el wipe del sandbox:
    // la fuente original se perdió; este código viene del .tmod (md5 3b45a5fe…) y
    // se verificó idéntico al recompilar (ver CHANGES.md v6.56.0 y worklog Task 69).
    // Los comentarios de la fuente original no viajan dentro del .dll.
    public class BolsaDeAlasPrisma : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Alas";

        protected override string NombreCorto => "Bolsa de las Alas";

        protected override Color ColorFiesta => new Color(201, 166, 255);

        // v6.113 — LA PURGA DE LAS ALAS (la letra: «guardar las siguientes
        // alas: alas runicas del eclipse, corolas del alba, alas runicas del
        // vacio, alas runicas solares, alas runicas del juicio — el resto de
        // alas las puedes borrar»): LAS QUINCE del prisma, la Aurora de Tinta,
        // las Agujas del Vacío y las Cuchillas del Eclipse MURIERON — la bolsa
        // queda con LAS CINCO DE LA CASA.
        protected override string Nota => "Once alas de código — las rúnicas de la casa, las corolas y las seis mitológicas";

        protected override List<(int tipo, int pila)> Contenido()
        {
            return new List<(int, int)>
            {
                (ModContent.ItemType<AlasRunicasSolares>(), 1),
                (ModContent.ItemType<AlasRunicasDelVacio>(), 1),
                (ModContent.ItemType<AlasRunicasDelEclipse>(), 1),
                (ModContent.ItemType<AlasRunicasDelJuicio>(), 1),
                (ModContent.ItemType<CorolasDelAlba>(), 1),
                // v6.135 — LAS SEIS MITOLÓGICAS (la letra: «hacer otras
                // versiones de las alas runicas del vacio basandote en
                // otras mitologias o creaciones y tipos de alas»).
                (ModContent.ItemType<AlasSerafinDelVacio>(), 1),
                (ModContent.ItemType<AlasValquiriaRunica>(), 1),
                // v6.137 — LAS DOS COPIAS DE LA VALQUIRIA (sin plumas ·
                // lisa): viajan con las mitológicas.
                (ModContent.ItemType<AlasValquiriaSinPlumas>(), 1),
                (ModContent.ItemType<AlasValquiriaLisa>(), 1),
                (ModContent.ItemType<AlasRunicas>(), 1),
                (ModContent.ItemType<AlasQuetzalEmplumado>(), 1),
                (ModContent.ItemType<AlasFenixDelRenacer>(), 1),
                (ModContent.ItemType<AlasTenguDelCrepusculo>(), 1),
                (ModContent.ItemType<AlasDragonDelVacio>(), 1)
            };
        }
    }

    // ======================================================================
    //  v6.55.0 — LA BOLSA DE LA INVESTIGACIÓN FUE RETIRADA (la letra:
    //  «borra la bolsa de investigación con todas sus armas que ninguna
    //  sirve, deja la bolsa de definitiva y la bolsa de alas»). Sus armas
    //  (Rayos Concentrados, Trueno del Prisma, Lodo de Esencia, Cetro de
    //  Constelaciones) y sus cosméticos (Estela del Cosmos, Tinta Viva)
    //  se retiraron COMPLETOS del mod. LA BOLSA DE LAS ALAS vive ahora
    //  por su cuenta: entrega directa del kit + dentro del Cofre del
    //  Arsenal (la maestra).
    // ======================================================================

    /// <summary>v6.54.0 — LA BOLSA MAESTRA: TODAS las bolsas anteriores
    /// del mod guardadas DENTRO de una sola (la letra: «respecto a las
    /// bolsas anteriores, guardalas todas en otra bolsa y de esa forma
    /// solo se entregara esta bolsa con mas bolsas de las viejas,
    /// mientras que la nueva bolsa aparece aparte») — el kit de pruebas
    /// entrega ESTA maestra (con TODAS dentro, la de las Alas incluida
    /// desde la v6.55.0) + la Bolsa de las Alas y la de las Definitivas
    /// aparte.</summary>
    // ==================================================================
    // ==================================================================
    //  v6.168 — LA BOLSA DE LOS CLICKERS MURIÓ (la letra: «borra la
    //  bolsa de clicker, al final todos son iguales nada es diferente,
    //  todas las armas son tecnicamente el mismo ataque, es super
    //  aburrido»): los veinte clickers de la v6.167 (y los dos
    //  originales) MUEREN — en su lugar vive UNO SOLO: EL CLICKER
    //  DEL UMBRAL (Armas/ClickerDelUmbral.cs — la entrega es por el
    //  kit de pruebas de la casa).
    // ==================================================================

    // ======================================================================
    //  v6.183 — EL AJUAR DEL PORTADOR (la letra: «a partir de ahora ya
    //  no es necesario que el jugador reciba lo siguiente en vez de eso
    //  ponlo en una bolsa y esa bolsa ponla dentro de la Bolsa Maestra
    //  junto con todas las demas bolsas»): los TRECE REGALOS de la
    //  casa — las cuatro LUCES del portador (Forma Ascendida 2/3/4/8),
    //  su PEQUEÑO RECUERDO y los OCHO TESOROS del oficio — mueren como
    //  entrega directa al entrar al mundo y viven aquí, cosidos en
    //  oro, DENTRO del Cofre del Arsenal.
    // ======================================================================
    public class BolsaAjuarPortador : BolsaCategoria
    {
        protected override string Titulo => "El Ajuar del Portador — Los Regalos de la Casa";
        protected override string NombreCorto => "El Ajuar del Portador";
        protected override Color ColorFiesta => new(255, 214, 130);
        protected override string Nota => "Los trece regalos que la casa cosió en oro para su portador";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // LAS CUATRO LUCES (Forma Ascendida 2 · 3 · 4 · 8)
            l.Add((ModContent.ItemType<Items.Cosmetics.FormaAscendidaDosItem>(), 1));
            l.Add((ModContent.ItemType<Items.Cosmetics.FormaAscendidaTresItem>(), 1));
            l.Add((ModContent.ItemType<Items.Cosmetics.FormaAscendidaCuatroItem>(), 1));
            l.Add((ModContent.ItemType<Items.Cosmetics.FormaAscendidaOchoItem>(), 1));
            // EL PEQUEÑO RECUERDO DE AETHON
            l.Add((ModContent.ItemType<Items.Llamados.AethonMenorItem>(), 1));
            // LOS ADORNOS (el arcoíris de la Forma 3 · los soles rúnicos)
            l.Add((ModContent.ItemType<Items.Cosmetics.HaloArcoirisItem>(), 1));
            l.Add((ModContent.ItemType<Items.Cosmetics.BrilloSolarItem>(), 1));
            // LOS TESOROS DEL OFICIO
            l.Add((ModContent.ItemType<Weapons.TresCasas.CoroDeLosProfundos>(), 1));
            l.Add((ModContent.ItemType<Weapons.TresCasas.PlumaDelEscribaSanto>(), 1));
            l.Add((ModContent.ItemType<Weapons.Regla.LaReglaDelCielo>(), 1));
            l.Add((ModContent.ItemType<Weapons.Auras.CoronaDePlumas>(), 1));
            l.Add((ModContent.ItemType<Weapons.Auras.DerrameDeTinta>(), 1));
            l.Add((ModContent.ItemType<Weapons.Definitivas.LaUltimaPalabra>(), 1));
            return l;
        }
    }

    public class BolsaMaestra : BolsaCategoria
    {
        protected override string Titulo => "El Cofre del Arsenal — Todas las Bolsas";
        protected override string NombreCorto => "El Cofre del Arsenal";
        protected override Color ColorFiesta => new(255, 196, 107);
        protected override string Nota => "Las veinticinco bolsas del arsenal, una dentro de la otra";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            l.Add((ModContent.ItemType<BolsaProbador>(), 1));
            l.Add((ModContent.ItemType<BolsaFundacionales>(), 1));
            l.Add((ModContent.ItemType<BolsaClasicosCosmicos>(), 1));
            l.Add((ModContent.ItemType<BolsaAgujerosNegros>(), 1));
            l.Add((ModContent.ItemType<BolsaSolesRunicos>(), 1));
            l.Add((ModContent.ItemType<BolsaEstrellasReales>(), 1));
            l.Add((ModContent.ItemType<BolsaArmasLibrerias>(), 1));
            l.Add((ModContent.ItemType<BolsaBastonesCreativos>(), 1));
            l.Add((ModContent.ItemType<BolsaExhumados>(), 1));
            l.Add((ModContent.ItemType<BolsaCosmeticos>(), 1));
            l.Add((ModContent.ItemType<BolsaDosFormas>(), 1));
            l.Add((ModContent.ItemType<BolsaDesgarros>(), 1));
            l.Add((ModContent.ItemType<BolsaCodigosVivos>(), 1));
            l.Add((ModContent.ItemType<BolsaSierpes>(), 1));
            l.Add((ModContent.ItemType<BolsaHuespedes>(), 1));
            l.Add((ModContent.ItemType<BolsaApuestas>(), 1));
            l.Add((ModContent.ItemType<BolsaIdeasGrimorio>(), 1));
            l.Add((ModContent.ItemType<BolsaProyectilesDignos>(), 1));
            l.Add((ModContent.ItemType<BolsaArmasRayo>(), 1));
            l.Add((ModContent.ItemType<BolsaSombras>(), 1));
            l.Add((ModContent.ItemType<BolsaEmperatriz>(), 1));
            l.Add((ModContent.ItemType<Items.Llamados.BolsaDeLaCria>(), 1));
            // v6.55.0 — LA BOLSA DE LAS ALAS entra a la maestra (vivía
            // dentro de la investigación retirada — ahora vive por su
            // cuenta: aquí y en la entrega directa del kit)
            l.Add((ModContent.ItemType<BolsaDeAlasPrisma>(), 1));
            // v6.54.6 — EL VEREDICTO DE AETHON REFORMADO (la bolsa 24 del cofre:
            // ahora LAS SENTENCIAS con sus siete capas — v6.56.3: EL TESTAMENTO
            // RETIRADO por la letra del usuario: «la puedes borrar, no es
            // necesaria» — era la corona que rotaba las 4 sentencias ×1.3;
            // las 4 viven por sí mismas, sin dictador.)
            l.Add((ModContent.ItemType<BolsaDefinitivas>(), 1));
            // v6.85 — LA BOLSA DE LAS INVESTIGACIONES (bolsa 26 del cofre):
            // lo que nace de ESTUDIAR a los grandes — la letra de la sesión:
            // «todos los items creados con estas investigaciones ponlos en
            // una nueva bolsa y dáselas al jugador».
            l.Add((ModContent.ItemType<BolsaInvestigaciones>(), 1));
            // v6.104 — LA BOLSA DE LAS AURAS (bolsa 27 del cofre): el
            // material de investigación de auras de la letra nueva.
            l.Add((ModContent.ItemType<BolsaAuras>(), 1));
            // v6.123 — LA BOLSA DE LA SUPERFORJA (bolsa 28 del cofre): las
            // TRES ARMAS DEFINITIVAS de la superforja (la letra: «debes
            // darselas al jugador en una bolsa») — también DIRECTO en el
            // regalo de pruebas.
            l.Add((ModContent.ItemType<BolsaSuperforja>(), 1));
            // v6.183 — EL AJUAR DEL PORTADOR (bolsa 29 del cofre): los
            // trece regalos que antes caían DIRECTO al entrar al mundo
            // (la letra: «ponlo en una bolsa y esa bolsa ponla dentro de
            // la Bolsa Maestra junto con todas las demas bolsas»).
            l.Add((ModContent.ItemType<BolsaAjuarPortador>(), 1));
            // v6.100 — LA BOLSA DEL TALLER MURIÓ con el taller entero (la
            // letra: las armas de la bolsa del taller y las de las tres
            // casas SE BORRAN). Sus dos favoritos (Coro y Pluma) y la
            // mascota del taller viven ahora en la ENTREGA DIRECTA del
            // kit (ShardPlayer.EntregarSiNoTiene) — la regla permanente.
            // v6.97 — LA BOLSA DE LAS POCIONES MURIÓ (la letra: «puedes
            // borrar la bolsa con todas las pociones») — fuera del kit.
            return l;
        }
    }

    // ======================================================================
    //  v6.54.6 — LA BOLSA DE LAS ARMAS DEFINITIVAS (bolsa 24): «El
    //  Veredicto de Aethon», LA REFORMA. v6.56.6 — LA PURGA (la letra del
    //  usuario: «borra todas las nuevas armas y solo deja al rayo
    //  concentrado 2»): la escalera, el Prisma, el Partidor, el Réquiem,
    //  la Ira, el Índice, la Pluma y el Ojo MUEREN — la bolsa entrega
    //  EL RAYO CONCENTRADO 2. v6.56.7 — LAS NUEVE VARIANTES TAMBIÉN
    //  MUEREN (la letra: «primero borrar las variantes de rayo
    //  concentrado 2»): el ataque definitivo vuelve a ser UNO.
    //  v6.56.9 — LAS COPIAS DE PRUEBA (la letra: «copia ese rc2 en
    //  varias armas con los cambios diseñados asi no dañamos el codigo
    //  original»): el RC2 original INTACTO + las TRES recetas de LA
    //  PILA DE CAPAS (A la equilibrada · B el titán · C el sueño) para
    //  elegir la ganadora en juego.
    //  v6.93 — EL RENGLÓN FINAL (la letra: «ahora usando lo nuevo
    //  aprendido crea una nueva arma definitiva»): la PRIMERA definitiva
    //  nacida sobre HazLib — la barra de tinta de 4.800 px que atraviesa
    //  al escritor y gira BORRANDO LA PÁGINA ENTERA. La bolsa la lleva.
    // ======================================================================

    public class BolsaDefinitivas : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Armas Definitivas";

        protected override string NombreCorto => "Bolsa de las Definitivas";

        protected override Color ColorFiesta => new Color(255, 214, 120);

        protected override string Nota => "Los ataques definitivos: el RC2, El Sueño y El Renglón Final";

        protected override List<(int tipo, int pila)> Contenido()
        {
            return new List<(int, int)>
            {
                (ModContent.ItemType<RayoConcentradoDos>(), 1),
                // v6.59 — LA COPIA GANADORA: los rayos de prueba A y B
                // murieron con la elección («me quedare con rayo de prueba
                // C el sueño, el resto los puedes borrar»); C — EL SUEÑO —
                // es LA definitiva (y el haz de la Ira de un Ser Exterior).
                (ModContent.ItemType<RayoPruebaC>(), 1),
                // v6.93 — EL RENGLÓN FINAL: la primera definitiva de HazLib
                // (la citación → el renglón que gira → el punto final).
                (ModContent.ItemType<RenglonFinal>(), 1)
            };
        }
    }

    // ======================================================================
    //  v6.85 — LA BOLSA DE LAS INVESTIGACIONES (bolsa 26)
    //
    //  La letra de la sesión: «todos los items creados con estas
    //  investigaciones ponlos en una nueva bolsa y daselas al jugador,
    //  ademas como todos son armas de prubas en caso de ser un arma lo
    //  que creas, esta debe tener 0 costo de mana ya que es de prueba».
    //
    //  LA SEMÁNTICA ES LA DE LA CASA (permanente + garantía + clic
    //  derecho), y su CONTENIDO son los frutos de las INVESTIGACIONES:
    //  primero los dos clickers de la v6.82 (que nacieron sin bolsa — la
    //  lección v6.14.2 recién curada), y de ahí en adelante TODO lo que
    //  nazca de las investigaciones de la casa (estudiar el arte de los
    //  efectos, las ideas de la comunidad y nuestras propias obsesiones).
    // ======================================================================
    public class BolsaInvestigaciones : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Investigaciones";

        protected override string NombreCorto => "Bolsa de las Investigaciones";

        protected override Color ColorFiesta => new Color(120, 235, 190);

        protected override string Nota => "Lo que nació de estudiar a los grandes";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // v6.170 — EL CLICKER DEL UMBRAL MURIÓ TAMBIÉN (la
            // letra: «lo puedes borrar»): sin clickers en la lista.
            // v6.85 — LOS FRUTOS DE LAS INVESTIGACIONES:
            // R8 — LA MIRADA (el rayo de energía; v6.93: recreada 100 %
            // de la casa sobre HazLib — La Mirada del Eterno).
            l.Add((ModContent.ItemType<Weapons.Investigaciones.MiradaDelEterno>(), 1));
            // v6.174 — EL FARO DEL ECLIPSE (el rayo concentrado ORIGINAL:
            // 26 capas sobre TajoLib + VFXCore, el conducto sigue al cursor).
            l.Add((ModContent.ItemType<Weapons.Investigaciones.FaroDelEclipse>(), 1));
            // v6.180 — EL ARMA PROYECTADA MUERE (la letra: «ya puedes
            // borrar el arma del plano del haz y todas sus
            // referencias, obviamente conserva la tecnica»): la TÉCNICA
            // del haz vive en HazProyectadoLib y el Faro la usa — el
            // arma, sus proyectiles y su capa NO existen.
            // v6.86 — R5 — EL ALTAR DE OFRENDAS (el altar que consagra
            // la ofrenda por el Eterno).
            l.Add((ModContent.ItemType<Items.Altar.AltarOfrendasItem>(), 1));
            // v6.89 — R6 — EL CÓDICE DE HABILIDADES VUELVE (la letra de
            //     la sesión: «borrar las armas nuevas» — el Libro Azul murió
            //     con ellas y la llave del árbol VOLVIÓ a su dueño de la
            //     v6.86: el Códice de habilidades.
            l.Add((ModContent.ItemType<Items.Investigaciones.CodiceHabilidades>(), 1));
            // v6.100 — LOS FRUTOS NUEVOS DE LA INVESTIGACIÓN (la sesión de
            // los clickers, las auras y la definitiva — todos hechos con
            // LAS HERRAMIENTAS de la casa: la forja, el motor de píxeles y
            // el cableado multicapa):
            l.Add((ModContent.ItemType<Weapons.Auras.CoronaDePlumas>(), 1));
            l.Add((ModContent.ItemType<Weapons.Auras.DerrameDeTinta>(), 1));
            l.Add((ModContent.ItemType<Weapons.Definitivas.LaUltimaPalabra>(), 1));
            // v6.136 — LA PURGA DE LAS DOS ARMAS DE INVESTIGACIÓN (la
            // letra: «puedes borrar esas armas, ya no son útiles, el
            // borrar esas armas, ya no son útiles, el resto de
            // contenido de la carpeta se queda tal cual»): murieron
            // con su jabalina, sus dagas del canje, sus marcas y su
            // sigilo — el resto de la carpeta VIVE tal cual (la Mirada
            // del Eterno, el Cetro de las Dagas y sus cinco cuchillas,
            // el Códice y el motor de píxeles).
            // v6.127 — EL CETRO DE LAS DAGAS DEL ETERNO (la letra: «las
            // dagas no van en el grimorio por ahora, es contenido de
            // prueba… crea un arma nueva que invoque las 5 dagas en la
            // posición correcta, que tenga su propio contador de minions,
            // y ese contador invoque los 11 ojos Y a la vez las 5 dagas
            // simultáneamente»): el arma de prueba del escuadrón COMPLETO
            // — una sola vara y la formación entera (los ojos + SUS
            // dagas). Mana 0: la regla de las armas de investigación.
            l.Add((ModContent.ItemType<Weapons.Investigaciones.CetroDagasEterno>(), 1));
            return l;
        }
    }

    // ======================================================================
    //  v6.104 — LA BOLSA DE LAS AURAS (bolsa 27): EL MATERIAL DE
    //  INVESTIGACIÓN DE AURAS (la letra del usuario: «ademas todas estas
    //  cosas nuevas ponlas en una nueva bolsa, esto sera material de
    //  investigacion de auras»): el Aura de Juicio (el puerto fiel del
    //  estandarte de guerra que arde — mecánica y técnica de Warbanner
    //  of the Righteous, arte 100% de la casa), el Estandarte del Juicio
    //  (la investigación del vacío exterior) y LAS CINCO FORMAS
    //  ASCENDIDAS (las auras vivas del portador) — TODO lo que AURA en
    //  un solo kit de estudio.
    // ======================================================================
    public class BolsaAuras : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de las Auras";

        protected override string NombreCorto => "Bolsa de las Auras";

        protected override Color ColorFiesta => new Color(255, 200, 90);

        protected override string Nota => "El material de investigación de auras";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // v6.109 — LA PURGA DE LOS ESTANDARTES (la letra: «ya puedes
            // borrar los otros 2 estandarte y renombrar a EL AURA DE
            // JUICIO 2 como Aura de Vacio»): EL AURA DE JUICIO (el puerto
            // del Warbanner, v6.104) y EL ESTANDARTE DEL JUICIO (v6.98)
            // MURIERON — queda LA ÚNICA, renombrada EL AURA DEL VACÍO
            // (el mismo ítem de la v6.105→.108: el calentamiento
            // aerodinámico en los impíos, la bruma de verdad y los
            // fantasMAS TAMBIÉN ardiendo).
            l.Add((ModContent.ItemType<Accessories.AuraDeJuicio2Item>(), 1));
            // LAS FORMAS ASCENDIDAS (las auras vivas del portador — la
            // familia de las luces; v6.112: quedan la 1, la 2, la 3, la 4
            // y la 8 — las 5, 6, 7, 9 y 10 murieron por la letra).
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaDosItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaTresItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaCuatroItem>(), 1));
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaOchoItem>(), 1));
            return l;
        }
    }

    // ======================================================================
    //  v6.114 — LA BOLSA DE LA FORMA ETERNA (la letra: «los accesorios
    //  mencionados se deben guardar en una nueva bolsa junto con el
    //  accesorio definitivo»): LOS OCHO DEL PANTEÓN + LA FORMA ETERNA
    //  — el kit del cosmético definitivo. La brasa del eclipse, el
    //  anillo rúnico dorsal, el sello del génesis, los anillos del sol
    //  rúnico, el brillo de los soles rúnicos, la forma ascendida, la
    //  forma ascendida 8 (las ofanim) y el aura del vacío… y el UNO
    //  que los viste todos.
    // ======================================================================
    public class BolsaFormaEterna : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de la Forma Eterna";

        protected override string NombreCorto => "Bolsa de la Forma Eterna";

        protected override Color ColorFiesta => new Color(190, 140, 255);

        protected override string Nota => "Los ocho del panteón y el UNO que los viste todos";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // LOS OCHO DE LA LETRA:
            l.Add((ModContent.ItemType<Cosmetics.BrasaDelEclipseItem>(), 1));      // la brasa del eclipse
            l.Add((ModContent.ItemType<Cosmetics.AnilloRunicoDorsalItem>(), 1));   // el anillo rúnico dorsal
            l.Add((ModContent.ItemType<Accessories.SelloGenesisItem>(), 1));       // el sello del génesis
            l.Add((ModContent.ItemType<Accessories.AnillosSolRunicoItem>(), 1));   // los anillos del sol rúnico
            l.Add((ModContent.ItemType<Cosmetics.BrilloSolarItem>(), 1));          // el brillo de los soles rúnicos
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaItem>(), 1));       // la forma ascendida
            l.Add((ModContent.ItemType<Cosmetics.FormaAscendidaOchoItem>(), 1));   // la forma ascendida 8 (las ofanim)
            l.Add((ModContent.ItemType<Accessories.AuraDeJuicio2Item>(), 1));      // el aura del vacío
            // Y EL DEFINITIVO:
            l.Add((ModContent.ItemType<Cosmetics.FormaEternaItem>(), 1));          // LA FORMA ETERNA
            return l;
        }
    }

    // ======================================================================
    //  v6.123 — LA BOLSA DE LA SUPERFORJA (la letra: «se supone que
    //  creaste nuevas armas, donde estan, recuerda que debes darselas
    //  al jugador en una bolsa»): LAS TRES ARMAS DE LA SUPERFORJA de la
    //  v6.122 vivían SOLO detrás de sus recetas de 5 maderas — el
    //  jugador no tenía NINGUNA vía de encontrarlas. Su bolsa propia
    //  (la regla permanente de la casa: todo lo nuevo llega DIRECTO +
    //  su bolsa de repuesto) y su asiento en el Cofre del Arsenal.
    // ======================================================================
    public class BolsaSuperforja : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de la Superforja";

        protected override string NombreCorto => "Bolsa de la Superforja";

        protected override Color ColorFiesta => new Color(255, 232, 150);

        protected override string Nota => "Las armas definitivas de la superforja: los dos soles y el tajo-haz del vacío";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // EL JUICIO DE LOS DOS SOLES — los DOS SOLES RÚNICOS (el
            // blanco y el negro) colisionan: fusión → EL SOL FUSIONADO
            // más grande y devastador → LA NOVA (la explosión del sol).
            l.Add((ModContent.ItemType<Weapons.Definitivas.JuicioDosSoles>(), 1));
            // EL TAJO DEL VACÍO — v6.124 (la letra: «las otras dos armas
            // las puedes borrar el tajo de oscuridad y las agujas del
            // vacio, entonces crea un nuevo tajo y para eso debes usar un
            // pequeño haz usando nuestros hazes, el inicio y final del
            // tajo tipo haz sera muy fino en el centro se vuelve mas
            // grueso, y como dije antes los colores son negro en el
            // centro, morado en los bordes»): hasta tres tajos-haz cerca
            // de los enemigos — FINOS en los extremos, GRUESOS al centro,
            // NEGRO al centro y MORADO en los bordes (todo HazLib).
            l.Add((ModContent.ItemType<Weapons.Definitivas.TajoDelVacio>(), 1));
            return l;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  v6.207 — LA BOLSA DE LAS ARMAS DE LA SFORGA (la petición: «las 11
    //  armas deben ser entregadas al jugador en una bolsa apenas entra
    //  al mundo»). LAS ONCE de la v6.205 + EL JAJANKEN de la v6.206 (la
    //  docena de la galería pixelfx — la bolsa las entrega TODAS). La
    //  LLEGADA la hace PortadorDeLaSForja (Players/): cae al entrar.
    // ════════════════════════════════════════════════════════════════
    public class BolsaArmasSForja : BolsaCategoria
    {
        protected override string Titulo => "La Bolsa de la SForja";

        protected override string NombreCorto => "Bolsa de la SForja";

        protected override Color ColorFiesta => new Color(255, 214, 120);

        protected override string Nota => "Las once armas de la galería pixelfx y el Juego del Cazador — el arte que nace de la forja";

        protected override List<(int tipo, int pila)> Contenido()
        {
            var l = new List<(int, int)>();
            // LAS ONCE (v6.205 — las recetas temáticas de la v6.206 las
            // forjan con fragmentos lunares, pero LA BOLSA LAS ENTREGA:
            // el arsenal llega al entrar al mundo, la forja es para las
            // que se pierdan o para los personajes que empiezan otra vez)
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.RayoVelozItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.BolaTormentaItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.OndaDelAlbaItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.ClamorSeptimoItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.SelloDelEscribaItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.FiloTreintaSolesItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.BovedaDelReyItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.EscaleraBethelItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.LanzaDolorItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.PurpuraImposibleItem>(), 1));
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.BalanzaArcangelItem>(), 1));
            // LA DOCENA — EL JUEGO DEL CAZADOR (v6.206): el Jajanken viaja
            // en la misma bolsa (misma galería, misma forja).
            l.Add((ModContent.ItemType<Weapons.ArmasSForja.JuegoDelCazadorItem>(), 1));
            return l;
        }
    }
}
