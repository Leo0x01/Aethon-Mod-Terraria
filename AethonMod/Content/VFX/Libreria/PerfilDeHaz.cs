using System;
using Microsoft.Xna.Framework;

namespace AethonMod.Content.VFX
{
    /// <summary>
    /// PerfilDeHaz — v6.222 — LA RECETA DE UN HAZ DE LA LIBRERÍA ÚNICA.
    ///
    /// Un haz de la casa es siempre EL MISMO conducto (la pila de capas de
    /// <see cref="Efectos.Conducto"/>: bruma, resplandor, segundo resplandor,
    /// cuerpo, alma, núcleo y velo de perlin) vestido con otra luz. Esta clase
    /// es esa luz: la paleta que viaja a lo largo del conducto, los blancos del
    /// alma y del núcleo, el grosor de cada capa, la forma del conducto y los
    /// efectos que lo acompañan (relámpagos, anillos de onda, soles que corren
    /// por el haz, polvo).
    ///
    /// <see cref="Ira"/> es la receta de referencia: «Ira de un Ser
    /// Exterior», el haz del grimorio del eterno y del jefe Aethon Sellado.
    /// Las demás recetas nacen de ella cambiando solo lo que las hace
    /// distintas (<see cref="Alba"/>, <see cref="Eclipse"/>, <see cref="Marea"/>).
    /// Los valores por defecto son los de la Ira, medidos y verificados por
    /// los bancos de las versiones anteriores.
    /// </summary>
    public sealed class PerfilDeHaz
    {
        /// <summary>El nombre del haz (para los registros y el arnés).</summary>
        public string Nombre = "Ira de un Ser Exterior";

        // ── LA LUZ ────────────────────────────────────────────────────────
        /// <summary>La paleta que VIAJA a lo largo del conducto.</summary>
        public Color[] Paleta =
        {
            new Color(150, 62, 235),    // violeta arcano
            new Color(104, 34, 182),    // morado profundo — el «negro» del conjuro
            new Color(208, 46, 88),     // rojo sangre
            new Color(178, 52, 214),    // magenta del conjuro
        };

        /// <summary>Ticks que tarda la paleta en dar una vuelta completa.</summary>
        public float Ciclo = 48f;

        /// <summary>El blanco del alma (la tela que viste el conducto).</summary>
        public Color Blanco = new Color(255, 250, 255);

        /// <summary>El violeta con el que se mezcla el alma.</summary>
        public Color Violeta = new Color(222, 196, 255);

        /// <summary>El blanco incandescente del núcleo (la vena).</summary>
        public Color NucleoClaro = new Color(255, 246, 255);

        /// <summary>El violeta de la vena del núcleo.</summary>
        public Color NucleoVioleta = new Color(214, 170, 255);

        /// <summary>El corazón de los soles de la carga (blanco-violeta: nunca
        /// el círculo amarillo que el jugador rechazó).</summary>
        public Color Corazon = new Color(240, 228, 255);

        /// <summary>La bruma clara que cae a la boca.</summary>
        public Color BrumaClara = new Color(214, 205, 244);

        /// <summary>El corazón blanco de la bruma.</summary>
        public Color BrumaBlanca = new Color(228, 220, 250);

        /// <summary>La bruma violeta (la mitad oscura de las bocanadas).</summary>
        public Color BrumaVioleta = new Color(138, 86, 214);

        // ── LAS CAPAS (grosor relativo y alfa; 0 apaga la capa) ──────────
        /// <summary>LA BRUMA: el resplandor ambiental (×3,60 al 20 %).</summary>
        public float GrosorBruma = 3.60f, AlfaBruma = 0.20f;

        /// <summary>EL RESPLANDOR: la envolvente difusa (×2,50 al 24 %).</summary>
        public float GrosorResplandor = 2.50f, AlfaResplandor = 0.24f;

        /// <summary>EL SEGUNDO RESPLANDOR: la envolvente interior (×1,90 al 12 %).</summary>
        public float GrosorResplandor2 = 1.90f, AlfaResplandor2 = 0.12f;

        /// <summary>EL ALMA: la tela blanca a todo el ancho (×0,96 al 30 %).</summary>
        public float GrosorAlma = 0.96f, AlfaAlma = 0.30f;

        /// <summary>EL NÚCLEO: la vena ardiente (×0,28 al 65 %).</summary>
        public float GrosorNucleo = 0.28f, AlfaNucleo = 0.65f;

        /// <summary>EL VELO DE PERLIN: el ruido semitransparente encima de todo.</summary>
        public float GrosorPerlin = 1.00f, AlfaPerlin = 0.34f;

        /// <summary>El cuerpo con el shader de plasma (false: el cuerpo se
        /// dibuja con la rampa y el mismo shader de sprites de siempre).</summary>
        public bool CuerpoConShader = true;

        // ── LA FORMA ──────────────────────────────────────────────────────
        /// <summary>Multiplicador del ancho del conducto (1 = la Ira).</summary>
        public float Ancho = 1f;

        /// <summary>El largo del conducto en píxeles.</summary>
        public float Largo = 3500f;

        /// <summary>Hasta qué fracción de su ancho se afila la punta (0,06 =
        /// aguja; 0,3 = punta roma; 1 = sin aguja, el cono del jefe).</summary>
        public float Aguja = 0.06f;

        /// <summary>Hasta qué fracción del conducto HIERE el haz (1 = hasta la
        /// punta). El haz del jefe corta donde su plasma se apaga (0,76): nunca
        /// golpea donde el jugador no ve luz.</summary>
        public float AlcanceDeColision = 1f;

        /// <summary>EL SEMIÁNGULO DEL CONO QUE HIERE (v6.222 — la lección del
        /// banco densidad). 0 = la colisión es la SILUETA COMPLETA del
        /// conducto (todas las armas del jugador: si lo ves, te pega). Un haz
        /// de jefe puede declarar aquí el cono ESTRECHO de la casa: en la
        /// v6.221 el rayo del dios DIBUJABA un conducto enorme pero hería con
        /// un cono de 0,28 rad — la carga se lee, el cono se esquiva en
        /// perpendicular — y el motor nuevo de la silueta lo convirtió en un
        /// haz de 6098 px de alcance y 1965 px de semiancho. Con semiángulo,
        /// el haz del jefe vuelve a medir lo que siempre midió.</summary>
        public float SemianguloDeColision = 0f;

        /// <summary>v6.229 — EL ANCHO DE LA SILUETA QUE HIERE (solo cuando no
        /// hay cono): cuántas veces el cuerpo del conducto. 1 = el cuerpo de
        /// plasma que se ve (la carta de la v6.229: «su rango de ataque está
        /// dentro del haz, pero no ocupa todo el haz, solo el centro» — el
        /// cono de 0,20 rad de la v6.224 hería solo el eje). 2,5 cubriría
        /// hasta el resplandor; los jefes no lo usan (van con cono).</summary>
        public float GrosorDeColision = 1f;

        /// <summary>Los ticks que tarda el conducto en abrirse del todo y en
        /// cerrarse (60 = la Ira, que «late» al encenderse; 10 = un latigazo
        /// seco). El golpe empieza al tercio de la apertura.</summary>
        public float Apertura = 60f;

        /// <summary>Si el conducto MUERE en el primer bloque sólido. La Ira
        /// atraviesa el mundo (es un conjuro); las armas que lo piden son luz
        /// que se detiene en la piedra.</summary>
        public bool SeDetieneEnTiles = false;

        // ── LA BOCA ───────────────────────────────────────────────────────
        /// <summary>La implosión de soles rúnicos de la carga.</summary>
        public bool SolesDeCarga = true;

        /// <summary>El radio lejano donde nacen los soles de la carga.</summary>
        public float RadioDeCarga = 320f;

        /// <summary>La corona rúnica que viste la boca.</summary>
        public bool Corona = true;

        /// <summary>Los dos aros que giran alrededor de la corona.</summary>
        public bool Anillos = true;

        /// <summary>La esfera luminosa y el punto de luz del nacimiento.</summary>
        public bool EsferaDeNacimiento = false;

        // ── LOS EFECTOS QUE LO ACOMPAÑAN (v6.222) ────────────────────────
        /// <summary>Relámpagos que corren por el conducto (0 = ninguno).</summary>
        public int Relampagos = 0;

        /// <summary>Anillos de onda que viajan por el conducto: cuántas ondas
        /// caben en cada 260 px (0 = ninguna).</summary>
        public float Ondas = 0f;

        /// <summary>Soles de cuatro puntas que corren por los márgenes del haz
        /// mientras dispara.</summary>
        public bool SolesConducto = false;

        /// <summary>El tipo de polvo que suelta el conducto (0 = ninguno).</summary>
        public int Polvo = 0;

        /// <summary>Cada cuántos ticks suelta un polvo.</summary>
        public int CadaCuantoPolvo = 3;

        /// <summary>v6.224 — LAS RUNAS DEL HAZ (la carta: «que este polvo
        /// sean diferentes runas muy pequeñas, al menos 10 tipos
        /// diferentes con el color correspondiente del ataque»): el
        /// conducto suelta glifos diminutos del abecedario de la casa,
        /// tiñéndolos con la paleta del perfil en el tramo donde nazcan.
        /// 0 = apagado.</summary>
        public int RunasDelConducto = 0;

        /// <summary>Cada cuántos ticks suelta una runa (va aparte del polvo
        /// común: la runa se LEE, no llena el haz).</summary>
        public int CadaCuantoRuna = 9;

        /// <summary>v6.232 — EL POLVO DE LA IRA (la carta: «a el ataque ira de
        /// un ser exterior del grimorio y los jefes dale tambien el polvo
        /// PolvoBrasaDeHaz.png y PolvoEstrellaVacio.png, y ambos polvos
        /// pequeños»): mientras el conducto dispara suelta, cada 3 ticks, una
        /// brasa pequeña y una estrellita del vacío (más pequeñas que el
        /// polvo común). Lo usa la Ira de los jefes.</summary>
        public bool PolvoDeLaIra = false;

        /// <summary>La bruma que nace en el círculo y cae a la boca.</summary>
        public bool BrumaDeBoca = false;

        // ── EL SONIDO Y EL TEMBLOR ────────────────────────────────────────
        /// <summary>El sonido de la carga (null = silencio).</summary>
        public string SonidoDeCarga = "AethonMod/Content/Sounds/RayoConcentradoCarga";

        /// <summary>El lazo que suena mientras dispara (null = silencio).</summary>
        public string SonidoDelLazo = "AethonMod/Content/Sounds/RayoConcentradoLoop";

        /// <summary>El sonido del encendido (null = el lazo basta).</summary>
        public string SonidoDeEncendido = null;

        /// <summary>El temblor sostenido mientras dispara, en píxeles.</summary>
        public float SacudidaSostenida = 2.6f;

        /// <summary>El golpe de temblor del encendido, en píxeles (0 = sin golpe).</summary>
        public float SacudidaDeEncendido = 0f;

        /// <summary>El golpe de cine (temblor dulce y pausa de impacto) del encendido.</summary>
        public bool GolpeDeCine = true;

        /// <summary>Si el haz baja la música al 70 % mientras vive.</summary>
        public bool BajaLaMusica = true;

        /// <summary>v6.234 — EL FONDO DEL UNIVERSO: el conducto lleva DEBAJO de
        /// toda su luz una ventana al espacio de las caras de las figuras (el
        /// ataque definitivo de Aethon Sellado). Lo pinta
        /// Efectos.Conducto.CapaUniverso. v6.236 — la ventana se dibuja
        /// PRIMERO y encima vive la pila entera de la Ira (el plasma del
        /// shader incluido): el universo se ve por donde el plasma no arde.</summary>
        public bool UniversoDeFondo = false;

        /// <summary>v6.236 — EL COLOR DEL PLASMA: el color que viaja por los
        /// vértices del cuerpo cuando el conducto lleva el shader (null = la
        /// paleta del perfil, como siempre). El shader de la casa parte ese
        /// color en dos tonos con factores fijos (el cuerpo × 0,42·0,30·0,72
        /// y las venas × 1,60·0,38·0,75 más un rojo fijo): una paleta dorada
        /// saldría rosada por allí, así que el universo le entrega su propio
        /// color de plasma — un oro muy limpio de azul — y el shader lo
        /// devuelve en ámbar y naranja.</summary>
        public Color? Plasma = null;

        /// <summary>v6.236 — EL CONDUCTO CERRADO: el perfil no nace en una
        /// boca ni muere en una punta — corre ENTERO de esquina a esquina con
        /// su ancho pleno (los muros del cerco del universo). Apaga el
        /// arranque, el tope y la aguja de AnchoDe y la cola que se disuelve
        /// de ColaSuave; la estrangulación final (el muro se cierra antes de
        /// apagarse) se conserva.</summary>
        public bool SinPuntas = false;

        /// <summary>El color del perfil en un instante del reloj: la paleta
        /// viaja de boca a punta y vuelve a empezar.</summary>
        public Color ColorEn(float reloj)
        {
            float ciclo = MathF.Max(1f, Ciclo);
            float t = reloj % ciclo;
            if (t < 0f) t += ciclo;
            float seg = t / (ciclo / Paleta.Length);
            int i = (int)seg % Paleta.Length;
            int j = (i + 1) % Paleta.Length;
            return Color.Lerp(Paleta[i], Paleta[j], seg - (int)seg);
        }

        /// <summary>LA RECETA DE REFERENCIA: la Ira de un Ser Exterior.</summary>
        public static PerfilDeHaz Ira() => new PerfilDeHaz();

        /// <summary>LA IRA DEL ALBA: oro y blanco, con soles corriendo por el
        /// haz y brasas de luz cálida.</summary>
        public static PerfilDeHaz Alba() => new PerfilDeHaz
        {
            Nombre = "Ira de un Ser Exterior: Alba",
            Paleta = new[]
            {
                new Color(255, 196, 84), new Color(255, 140, 44),
                new Color(255, 240, 190), new Color(255, 168, 60),
            },
            Ciclo = 40f,
            Blanco = new Color(255, 250, 228),
            Violeta = new Color(255, 214, 150),
            NucleoVioleta = new Color(255, 206, 120),
            Corazon = new Color(255, 246, 214),
            BrumaClara = new Color(255, 226, 170),
            BrumaBlanca = new Color(255, 242, 214),
            BrumaVioleta = new Color(236, 150, 48),
            GrosorResplandor2 = 2.20f,
            AlfaResplandor2 = 0.16f,
            SolesConducto = true,
            Ondas = 0.5f,
            SacudidaDeEncendido = 3f,
            SonidoDeEncendido = "AethonMod/Content/Sounds/Sellado_Rayo",
        };

        /// <summary>LA IRA DEL ECLIPSE: morado oscuro y rojo, con tres
        /// relámpagos trepando por el conducto.</summary>
        public static PerfilDeHaz Eclipse() => new PerfilDeHaz
        {
            Nombre = "Ira de un Ser Exterior: Eclipse",
            Paleta = new[]
            {
                new Color(122, 34, 176), new Color(150, 20, 62),
                new Color(206, 48, 112), new Color(84, 22, 138),
            },
            Ciclo = 56f,
            GrosorBruma = 4.20f,
            AlfaBruma = 0.16f,
            GrosorNucleo = 0.22f,
            Relampagos = 3,
            SacudidaDeEncendido = 4f,
        };

        /// <summary>LA IRA DE LA MAREA: azul y turquesa, con anillos de onda
        /// viajando por el conducto y un grosor que respira.</summary>
        public static PerfilDeHaz Marea() => new PerfilDeHaz
        {
            Nombre = "Ira de un Ser Exterior: Marea",
            Paleta = new[]
            {
                new Color(56, 142, 255), new Color(34, 92, 206),
                new Color(96, 232, 236), new Color(150, 120, 255),
            },
            Ciclo = 64f,
            Blanco = new Color(244, 252, 255),
            Violeta = new Color(170, 214, 255),
            NucleoVioleta = new Color(150, 208, 255),
            Corazon = new Color(228, 248, 255),
            BrumaClara = new Color(196, 224, 250),
            BrumaBlanca = new Color(224, 242, 255),
            BrumaVioleta = new Color(70, 130, 236),
            GrosorResplandor = 2.90f,
            Ondas = 1f,
            SacudidaSostenida = 3.2f,
        };

        /// <summary>v6.234 — EL BARRIDO DEL UNIVERSO (el ataque definitivo de
        /// Aethon Sellado): un haz dorado cuyo fondo es el universo de las
        /// caras del cubo (espacio, estrellas y paralaje), con runas del
        /// abecedario corriendo por el conducto y el polvo de la Ira.
        ///
        /// v6.236 — LA ESTELA VISTE LA IRA (la carta: «el ataque de barrido
        /// qué es una estela se ve plano, que tenga las texturas del ataque
        /// ira de un ser exterior, pero con el fondo de universo como está
        /// ahora»). Hasta la v6.235 esta receta APAGABA cinco capas de la
        /// Ira (el segundo resplandor, el plasma del shader, el núcleo, el
        /// velo de perlin y la corona de la boca) y bajaba las demás: por
        /// eso se veía plana. Ahora nace de la Ira ENTERA — bruma, resplandor,
        /// segundo resplandor, el plasma que hierve, alma, núcleo, velo, los
        /// soles de la carga, la corona rúnica y sus aros — y solo cambia lo
        /// que es del universo: la paleta dorada, el color del plasma, la
        /// ventana de espacio debajo de todo, la forma fina y el hecho de no
        /// bajar la música ni dar el golpe de cine.</summary>
        public static PerfilDeHaz Universo() => new PerfilDeHaz
        {
            Nombre = "Barrido del Universo",
            Paleta = new[]
            {
                new Color(255, 205, 112), new Color(255, 160, 64),
                new Color(255, 238, 186), new Color(255, 178, 72),
            },
            Ciclo = 46f,
            Blanco = new Color(255, 248, 222),
            Violeta = new Color(255, 214, 140),
            NucleoVioleta = new Color(255, 226, 160),
            Corazon = new Color(255, 244, 206),
            BrumaClara = new Color(255, 222, 150),
            BrumaBlanca = new Color(255, 242, 206),
            BrumaVioleta = new Color(236, 160, 60),
            Plasma = new Color(255, 240, 60),
            // LA FORMA DEL UNIVERSO (lo único que no es la Ira): fina, de
            // punta roma, que abre rápido y hiere casi hasta la punta
            Ancho = 0.16f,
            Largo = 2200f,
            Aguja = 0.30f,
            AlcanceDeColision = 0.96f,
            Apertura = 4f,
            RunasDelConducto = 2,
            CadaCuantoRuna = 6,
            PolvoDeLaIra = true,
            SacudidaSostenida = 2.4f,
            SacudidaDeEncendido = 5f,
            GolpeDeCine = false,
            BajaLaMusica = false,
            SonidoDeEncendido = "AethonMod/Content/Sounds/Sellado_Rayo",
            UniversoDeFondo = true,
        };

        /// <summary>v6.236 — EL MURO DEL CERCO DEL UNIVERSO: «la sala» del
        /// ataque definitivo. Nace de la Ira con la ventana de espacio
        /// debajo (como el barrido) pero SIN el plasma del shader ni el velo
        /// de perlin — un muro sereno: la banda de estrellas vestida con la
        /// luz de la Ira y una vena de núcleo en el eje — para que lo que
        /// HIERE (los barridos, que hierven) sea siempre lo más brillante de
        /// la pantalla. Fino (≈ 77 px de cuerpo), cerrado de esquina a
        /// esquina, sin polvo ni runas y sin temblor.</summary>
        public static PerfilDeHaz MuroDelUniverso() => new PerfilDeHaz
        {
            Nombre = "Muro del Universo",
            Paleta = new[]
            {
                new Color(255, 205, 112), new Color(255, 160, 64),
                new Color(255, 238, 186), new Color(255, 178, 72),
            },
            Ciclo = 46f,
            Blanco = new Color(255, 248, 222),
            Violeta = new Color(255, 214, 140),
            NucleoClaro = new Color(255, 252, 236),
            NucleoVioleta = new Color(255, 226, 160),
            Corazon = new Color(255, 244, 206),
            BrumaClara = new Color(255, 222, 150),
            BrumaBlanca = new Color(255, 242, 206),
            BrumaVioleta = new Color(236, 160, 60),
            GrosorBruma = 4.20f,
            AlfaBruma = 0.13f,
            GrosorResplandor = 2.60f,
            AlfaResplandor = 0.17f,
            GrosorResplandor2 = 1.80f,
            AlfaResplandor2 = 0.14f,
            GrosorAlma = 1.00f,
            AlfaAlma = 0.30f,
            GrosorNucleo = 0.30f,
            AlfaNucleo = 0.70f,
            GrosorPerlin = 0f,
            AlfaPerlin = 0f,
            CuerpoConShader = false,
            Ancho = 0.011f,
            Largo = 2400f,
            Aguja = 1f,
            AlcanceDeColision = 1f,
            Apertura = 12f,
            SolesDeCarga = false,
            Corona = true,
            Anillos = true,
            RunasDelConducto = 0,
            PolvoDeLaIra = false,
            SacudidaSostenida = 0f,
            SacudidaDeEncendido = 0f,
            GolpeDeCine = false,
            BajaLaMusica = false,
            SonidoDeCarga = null,
            SonidoDelLazo = null,
            SinPuntas = true,
            UniversoDeFondo = true,
        };
    }
}
