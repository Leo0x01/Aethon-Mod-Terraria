// V6233.cs — v6.233 — EL BANCO DE LA CARTA DE LAS FIGURAS, EL ARSENAL Y EL LINAJE.
//
// LA LETRA: «todos los proyectiles lanzados por el grimorio incluyendo los
// nuevos que se agreguen con el trío del eterno deben golpear al muñeco de
// pruebas negro»; «una opción para modificar la inteligencia del ataque
// original del grimorio … solo se desbloquee a nivel 120 … la original y la
// otra seguir al cursor»; «quita todas esas partículas y usa el sistema de
// estelas»; «los anillos rúnicos … una parte encima y la otra detrás»;
// «cada cara de las 3 geometrías deben brillar y al explotar debe ser
// impresionante»; «las 3 armas geométricas se puedan usar en los 3 slots del
// arsenal»; «en la info … solo este texto»; «en el altar el nombre será
// Arsenal del Grimorio»; «el daño no puede salir del haz».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   figuras233 — sin jefe:
//   · LAS ESTELAS: las tres figuras tienen CINCO CAPAS y llevan runas del
//     camino; ninguna capa es el ámbar viejo; el odómetro cuenta, el
//     retroceso encuentra el punto y los glifos quedan clavados en el mundo;
//   · LOS ANILLOS A MITADES: la mitad de abajo va delante; los tres pintores
//     pintan espalda → figura → frente en la malla y en la vía 2D; los aros
//     de las hijas nacen del cuerpo y la gigante roja no pasa por ahí;
//   · EL ARSENAL: las tres armas entran SOLO consagradas (v6.237), la
//     inteligencia del libro se abre al 120, los consejos son EXACTOS y el
//     altar se llama Arsenal del Grimorio (sin el nombre viejo); la voz del
//     Arsenal vacío dice «vincula», suena una vez por partida y solo desde el
//     despertar 40 (v6.237);
//   · LAS SOMBRAS DEL PAISAJE (v6.237): una por jefe devorado más una por
//     cada 20 de despertar — seis al 120 sin jefes devorados;
//   · LA IRA: el daño no sale del haz y el lazo suena desde el disparo;
//   · EL ESTALLIDO: las cuentas de la bruma y ni un polvo en la biblioteca;
//   · EL LINAJE: las tres puertas, la tabla del resguardo, el resguardo con
//     un muñeco y un proyectil de verdad, y una figura nacida del Arsenal
//     que hiere por su propio cauce SIN que el resguardo le sume golpes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Globals;
using AethonMod.Content.Projectiles.Definitivas;
using AethonMod.Content.Projectiles.Grimorio;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.VFX;

using AethonMod.Content.Weapons.Investigaciones;
using AethonMod.Content.Weapons.Libreria;

namespace AethonArnes
{
    /// <summary>Una fuente de nacimiento con el contexto que se le diga (las familias que nacen sueltas).</summary>
    internal sealed class FuenteDeContexto233 : IEntitySource
    {
        public string Context { get; set; }
    }

    public partial class ArnesSistema
    {
        private const BindingFlags Banderas233 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

        private static int _v233Bien, _v233Mal;
        private static bool _v233Cerrado, _v233Estatico;
        private static int _v233Escena;            // 0 el proyectil sin canal · 1 la figura nacida del Arsenal
        private static int _v233Nacio;
        private static int _v233Who = -1, _v233Suelto = -1, _v233Hijo = -1;
        private static int _v233Muñeco = -1, _v233MuñecoFigura = -1;
        private static int _v233MuñecoNacio;
        private static Vector2 _v233BocaAnterior;
        private static LineajeDelGrimorio _v233LinajeDeLaFigura;
        private static readonly List<int> _v233Golpes = new List<int>();

        private static void C233(string que, bool bien, string detalle = "")
        {
            _v233Bien += bien ? 1 : 0;
            _v233Mal += bien ? 0 : 1;
            Registrar("[v6.233] FIGURAS233 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        private static void PasoFiguras233()
        {
            if (_v233Cerrado) return;
            try
            {
                if (!_v233Estatico)
                {
                    _v233Estatico = true;
                    Estaticas233();
                    PrepararSinCanal233();
                }
                if (_v233Escena == 0) MuestrearSinCanal233();
                else if (_v233Escena == 2) MuestrearIra233();
                else MuestrearFigura233();
            }
            catch (Exception ex)
            {
                C233("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar233();
            }
        }

        private static void Cerrar233()
        {
            if (_v233Cerrado) return;
            _v233Cerrado = true;
            Apagar233(ref _v233Who); Apagar233(ref _v233Suelto); Apagar233(ref _v233Hijo);
            ApagarNpc233(ref _v233Muñeco); ApagarNpc233(ref _v233MuñecoFigura);
            Registrar("v6.233 · FIGURAS233 · RESUMEN: " + (_v233Bien + _v233Mal) + " comprobaciones · BIEN "
                + _v233Bien + " · MAL " + _v233Mal + " · resultado: " + (_v233Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v233Mal == 0 ? 0 : 7);
        }

        private static void Apagar233(ref int who)
        {
            if (who >= 0 && who < Main.maxProjectiles && Main.projectile[who] != null) Main.projectile[who].active = false;
            who = -1;
        }

        private static void ApagarNpc233(ref int who)
        {
            if (who >= 0 && who < Main.maxNPCs && Main.npc[who] != null) Main.npc[who].active = false;
            who = -1;
        }

        // ── LAS COMPROBACIONES ESTÁTICAS ────────────────────────────────────
        private static void Estaticas233()
        {
            // ── LAS ESTELAS (punto 4) ──
            int[] tipos = { ModContent.ProjectileType<CuboSolarProyectil>(), ModContent.ProjectileType<DodecaedroSolarProyectil>(),
                ModContent.ProjectileType<IcosaedroSolarProyectil>() };
            string[] nombres = { "el Cubo", "el Dodecaedro", "el Icosaedro" };
            int conCapas = 0, conRunas = 0, bienDeAncho = 0, sinAmbar = 0;
            string detalleCapas = "";
            for (int i = 0; i < 3; i++)
            {
                PinturaDeCinta[] capas = SistemaDeEstelas.CapasDe(tipos[i]);
                if (SistemaDeEstelas.TieneEstela(tipos[i]) && capas != null && capas.Length == 5) conCapas++;
                else detalleCapas += nombres[i] + " " + (capas == null ? "sin capas" : capas.Length + " capas") + "; ";
                if (SistemaDeEstelas.LlevaRunas(tipos[i])) conRunas++;
                if (capas != null && capas.Length == 5)
                {
                    bool ancho = true;
                    float[] esperados = { 96f, 150f, 34f, 40f, 10f };
                    for (int j = 0; j < 5; j++) if (MathF.Abs(capas[j].Ancho - esperados[j]) > 0.01f) ancho = false;
                    if (ancho) bienDeAncho++;
                    bool ambar = false;
                    for (int j = 0; j < 5 && !ambar; j++)
                        if (capas[j].Degradado == null) ambar = true;
                        else foreach (Color c in capas[j].Degradado) if (c.R > 200 && c.G < 180 && c.B < 120) ambar = true;
                    if (!ambar) sinAmbar++;
                    else detalleCapas += nombres[i] + " lleva un ámbar; ";
                }
            }
            C233("las TRES figuras tienen estela en CINCO capas (banda de luz 96 · humo violeta 150 · línea rugosa 34 · chispas 40 · núcleo blanco 10) y ninguna capa es el ámbar viejo: todo es la banda morado→azul→blanco",
                conCapas == 3 && bienDeAncho == 3 && sinAmbar == 3,
                "capas " + conCapas + "/3 · con los anchos de la casa " + bienDeAncho + "/3 · sin ámbar " + sinAmbar + "/3 " + detalleCapas);
            bool nucleo = false;
            {
                PinturaDeCinta[] capas = SistemaDeEstelas.CapasDe(tipos[0]);
                if (capas != null && capas.Length == 5 && capas[4].Degradado != null && capas[0].Degradado != null)
                    nucleo = capas[4].Degradado.Length == 2 && capas[4].Degradado[1] == Color.White
                        && capas[0].Degradado.Length == 3 && capas[0].Degradado[0] == new Color(118, 66, 206);
            }
            C233("la banda empieza en el morado (118, 66, 206) y el núcleo acaba en blanco puro — la paleta de la familia del cubo",
                nucleo, nucleo ? "morado → azul → blanco" : "las rampas no son las de la familia");
            C233("las tres figuras llevan las RUNAS DEL CAMINO y todas las clases del registro de estelas quedan resueltas",
                conRunas == 3 && SistemaDeEstelas.Resueltas == SistemaDeEstelas.Registradas && SistemaDeEstelas.ClasesSinResolver().Length == 0,
                "con runas " + conRunas + "/3 · resueltas " + SistemaDeEstelas.Resueltas + "/" + SistemaDeEstelas.Registradas);
            bool nombresBien = SistemaDeEstelas.FigurasConEstela.Length == 3
                && SistemaDeEstelas.FigurasConEstela[0] == "CuboSolarProyectil"
                && SistemaDeEstelas.FigurasConEstela[1] == "DodecaedroSolarProyectil"
                && SistemaDeEstelas.FigurasConEstela[2] == "IcosaedroSolarProyectil";
            C233("las constantes de las runas del camino: un glifo cada 34 px, 150 px de camino escrito, la estela entera 8 tics parada y apagada a los 28",
                nombresBien && SistemaDeEstelas.PasoDeLasRunas == 34f && SistemaDeEstelas.VidaDeLasRunas == 150f
                && SistemaDeEstelas.TicsDeEstelaParada == 8u && SistemaDeEstelas.TicsDeEstelaApagada == 28u
                && EstelaPintada.MaxPuntos == 24,
                "34 · 150 · 8 · 28 · 24 puntos");

            // EL ODÓMETRO Y EL RETROCESO
            var estela = new EstelaPintada(SistemaDeEstelas.CapasDeLaFigura()[0]);
            uint tic = 100u;
            for (int i = 0; i <= 3; i++) estela.Empujar(new Vector2(i * 10f, 0f), tic++);
            bool odometro = estela.Cuenta == 4 && MathF.Abs(estela.Odometro - 30f) < 0.01f && estela.TickDelUltimoAvance == 103u;
            Vector2 posicion, rumbo;
            bool alRetroceso = estela.PuntoAlRetroceso(10f, out posicion, out rumbo)
                && MathF.Abs(posicion.X - 20f) < 0.01f && MathF.Abs(posicion.Y) < 0.01f
                && MathF.Abs(rumbo.X - 1f) < 0.0001f && MathF.Abs(rumbo.Y) < 0.0001f;
            bool alRetroceso2 = estela.PuntoAlRetroceso(25f, out posicion, out rumbo) && MathF.Abs(posicion.X - 5f) < 0.01f;
            bool masAlla = !estela.PuntoAlRetroceso(31f, out posicion, out rumbo) && MathF.Abs(posicion.X) < 0.01f;
            C233("EL ODÓMETRO cuenta lo recorrido (30 px en cuatro puntos) y EL RETROCESO encuentra el punto que queda a tantos píxeles detrás de la punta (10 px atrás → x 20; 25 px → x 5; más allá del camino → false)",
                odometro && alRetroceso && alRetroceso2 && masAlla,
                "cuenta " + estela.Cuenta + " · odómetro " + estela.Odometro.ToString("0.0") + " · el rumbo sale hacia adelante: " + (alRetroceso ? "sí" : "no"));
            bool salto = estela.Empujar(new Vector2(5000f, 0f), 104u) && estela.Cuenta == 1 && estela.Odometro == 0f
                && !estela.PuntoAlRetroceso(1f, out posicion, out rumbo);
            estela.Limpiar();
            C233("un salto de teletransporte reinicia el camino Y el odómetro (no hay raya cruzando el mundo ni glifos contando lo que no se recorrió)",
                salto && estela.Cuenta == 0 && estela.Odometro == 0f, salto ? "el salto de 4970 px lo pone a cero" : "el salto no se trató como tal");

            // LA FUERZA DE LA ESTELA
            var corta = new EstelaPintada(SistemaDeEstelas.CapasDeLaFigura()[0]);
            corta.Empujar(Vector2.Zero, 200u);
            corta.Empujar(new Vector2(10f, 0f), 201u);
            float fMoviendo = SistemaDeEstelas.FuerzaDeLaEstela(corta, 201u);
            float fParada8 = SistemaDeEstelas.FuerzaDeLaEstela(corta, 209u);
            float fParada14 = SistemaDeEstelas.FuerzaDeLaEstela(corta, 215u);
            float fParada28 = SistemaDeEstelas.FuerzaDeLaEstela(corta, 229u);
            float fParada60 = SistemaDeEstelas.FuerzaDeLaEstela(corta, 261u);
            var vacia = new EstelaPintada(SistemaDeEstelas.CapasDeLaFigura()[0]);
            float fVacia = SistemaDeEstelas.FuerzaDeLaEstela(vacia, 300u);
            C233("la estela se apaga sola: entera mientras avanza y hasta 8 tics parada (1), a la mitad entre 8 y 28 (0,7 a los 14), nada a los 28 y nada sin camino",
                fMoviendo == 1f && fParada8 == 1f && MathF.Abs(fParada14 - 0.7f) < 0.0001f && fParada28 == 0f && fParada60 == 0f && fVacia == 0f,
                fMoviendo.ToString("0.0") + " · " + fParada8.ToString("0.0") + " · " + fParada14.ToString("0.00") + " · " + fParada28.ToString("0.0") + " · " + fVacia.ToString("0.0"));

            // LOS GLIFOS CLAVADOS EN EL MUNDO
            var larga = new EstelaPintada(SistemaDeEstelas.CapasDeLaFigura()[0]);
            tic = 400u;
            for (int i = 0; i < 24; i++) larga.Empujar(new Vector2(i * 15f, 0f), tic++);   // x 0..345 · odómetro 345
            var posA = new Vector2[16]; var indA = new int[16];
            int nA = SistemaDeEstelas.GlifosDelCamino(larga, posA, indA);
            bool clavados = nA == 5;
            int[] indicesEsperados = { 2, 1, 0, 7, 6 };
            float[] xEsperadas = { 340f, 306f, 272f, 238f, 204f };
            for (int j = 0; j < nA && clavados; j++)
                clavados = indA[j] == indicesEsperados[j] && MathF.Abs(posA[j].X - xEsperadas[j]) < 0.01f && MathF.Abs(posA[j].Y) < 0.01f;
            larga.Empujar(new Vector2(360f, 0f), tic++);   // la figura avanzó 15 px
            var posB = new Vector2[16]; var indB = new int[16];
            int nB = SistemaDeEstelas.GlifosDelCamino(larga, posB, indB);
            bool siguen = nB == 4;
            for (int b = 0; b < nB && siguen; b++)
            {
                bool hallado = false;
                for (int a = 0; a < nA && !hallado; a++)
                    hallado = indA[a] == indB[b] && Vector2.Distance(posA[a], posB[b]) < 0.01f;
                siguen = hallado;
            }
            C233("LAS RUNAS DEL CAMINO: un glifo cada 34 px hasta los 150, su número sale del odómetro y da la vuelta a las ocho letras (10 → 2, 8 → 0)",
                nA == 5 && clavados, nA + " glifos " + (clavados ? "en x 340, 306, 272, 238 y 204 con los números 2, 1, 0, 7 y 6" : "donde no tocaba"));
            C233("los glifos QUEDAN CLAVADOS en el mundo: tras avanzar 15 px los cuatro glifos que siguen vivos están en el mismo sitio y con la misma letra",
                nB == 4 && siguen, nB + " glifos tras avanzar " + (siguen ? "· los mismos" : "· se movieron"));

            // ── LOS ANILLOS A MITADES (puntos 4 y 5) ──
            Vector2 centro = new Vector2(400f, 300f);
            bool mitad = LibreriaDeSigilos.EnElFrente(centro, 100f, 40f, 0f, MathHelper.PiOver2)
                && !LibreriaDeSigilos.EnElFrente(centro, 100f, 40f, 0f, -MathHelper.PiOver2)
                && !LibreriaDeSigilos.EnElFrente(centro, 100f, 40f, 0f, 0f)
                && !LibreriaDeSigilos.EnElFrente(centro, 100f, 40f, 0f, MathHelper.Pi)
                && LibreriaDeSigilos.EnElFrente(centro, 100f, 40f, MathHelper.PiOver2, 0f)
                && !LibreriaDeSigilos.EnElFrente(centro, 100f, 40f, MathHelper.PiOver2, MathHelper.Pi);
            C233("LA MITAD DE ABAJO de cada órbita va DELANTE (y la de arriba detrás): se mide sobre el punto ya inclinado, así que la mitad gira con el plano",
                mitad, mitad ? "abajo delante · arriba detrás · con el plano girado también" : "la mitad no se reparte bien");
            int pintores = 0;
            string detallePintores = "";
            string[] archivos = { "PintorDelCuboSolar.cs", "PintorDelDodecaedro.cs", "PintorDelIcosaedro.cs" };
            foreach (string archivo in archivos)
            {
                try
                {
                    string texto = File.ReadAllText(_raizMod + "/Content/Projectiles/Libreria/" + archivo);
                    const string espalda = "DibujarAnillosRunicos(in postura, semilla, false)";
                    const string sol = "DibujarSolRunico(in postura, centro)";
                    const string frente = "DibujarAnillosRunicos(in postura, semilla, true)";
                    int veces = 0, bueno = 0;
                    int desde = 0;
                    while (true)
                    {
                        int a = texto.IndexOf(espalda, desde, StringComparison.Ordinal);
                        if (a < 0) break;
                        veces++;
                        int b = texto.IndexOf(sol, a, StringComparison.Ordinal);
                        int c = texto.IndexOf(frente, b, StringComparison.Ordinal);
                        int siguienteEspalda = texto.IndexOf(espalda, a + 1, StringComparison.Ordinal);
                        if (b > a && c > b && (siguienteEspalda < 0 || c < siguienteEspalda)) bueno++;
                        desde = a + 1;
                    }
                    if (veces == 2 && bueno == 2) pintores++;
                    else detallePintores += archivo + " " + veces + " veces/" + bueno + " bien; ";
                }
                catch (Exception ex) { detallePintores += archivo + " " + ex.GetType().Name + "; "; }
            }
            C233("los TRES pintores pintan ESPALDA → figura (el sol y sus dos tandas) → FRENTE, en la malla y en la vía 2D: una parte del anillo queda encima y la otra detrás",
                pintores == 3, pintores + "/3 " + detallePintores);
            bool sistema = false;
            try
            {
                string texto = File.ReadAllText(_raizMod + "/Content/VFX/LibreriaDeSigilos.cs");
                sistema = texto.Contains("SistemaDeAnillosAMitad(center, R, time, seed, tier, rg, lifeT, alpha, false);")
                    && texto.Contains("SistemaDeAnillosAMitad(center, R, time, seed, tier, rg, lifeT, alpha, true);");
            }
            catch { }
            C233("el sistema de anillos entero es la espalda más el frente (quien no abraza nada lo sigue pintando entero)",
                sistema, sistema ? "las dos mitades" : "falta una mitad");
            float[] multiplo = Campo233("MultiploDelCuerpo")?.GetValue(null) as float[];
            bool hijas = multiplo != null && multiplo.Length == 3 && multiplo[0] > 2f && multiplo[1] > multiplo[0] && multiplo[2] > multiplo[1];
            bool gigante = false;
            try
            {
                string texto = File.ReadAllText(_raizMod + "/Content/Globals/AnillosSolaresHijosGlobalProjectile.cs");
                int metodo = texto.IndexOf("public static void DibujarArosDetras", StringComparison.Ordinal);
                int fin = texto.IndexOf("public override void PostDraw", StringComparison.Ordinal);
                gigante = metodo >= 0 && fin > metodo
                    && texto.Substring(metodo, fin - metodo).Contains("GiganteRojaProyectil) return;");
            }
            catch { }
            C233("los aros de las hijas nacen del radio de SU cuerpo (2,10 · 2,75 · 3,40: ya no pegan al sol) y la GIGANTE ROJA no pasa por el reparto a mitades",
                hijas && gigante, multiplo == null ? "sin la tabla" : string.Join(" · ", multiplo) + (gigante ? " · la gigante intacta" : " · LA GIGANTE PASA POR AHÍ"));
            C233("las hijas pintan la espalda antes del sol y el frente después (PreDraw y PostDraw reparten)",
                LlamaALaMitad233("DibujarArosDetras", "false") && LlamaALaMitad233("public override void PostDraw", "true"),
                "la espalda en PreDraw · el frente en PostDraw");

            // ── EL ARSENAL (puntos 7, 8, 9 y 2) ──
            var armaCubo = new Item(ModContent.ItemType<CuboSolar>());
            var armaDode = new Item(ModContent.ItemType<DodecaedroSolar>());
            var armaIco = new Item(ModContent.ItemType<IcosaedroSolar>());
            // v6.237 — «solo se pueden vincular armas mágicas consagradas»: la exención de la
            //     v6.233 (las tres figuras entraban sin consagrar) murió con EsArmaDelArsenal.
            //     Sin el sello del altar NO entran y la voz del rechazo lo dice; consagradas,
            //     entran las tres; y una espada, aunque esté consagrada, no entra jamás.
            string razonCubo, razonDode, razonIco, razonEspada;
            bool sinSelloCubo = ArsenalDelGrimorio.PuedeEntrar(armaCubo, out razonCubo);
            bool sinSelloDode = ArsenalDelGrimorio.PuedeEntrar(armaDode, out razonDode);
            bool sinSelloIco = ArsenalDelGrimorio.PuedeEntrar(armaIco, out razonIco);
            armaCubo.GetGlobalItem<CorruptoGlobalItem>().Corrompido = true;
            armaDode.GetGlobalItem<CorruptoGlobalItem>().Corrompido = true;
            armaIco.GetGlobalItem<CorruptoGlobalItem>().Corrompido = true;
            bool conSello = ArsenalDelGrimorio.PuedeEntrar(armaCubo, out _) && ArsenalDelGrimorio.PuedeEntrar(armaDode, out _)
                && ArsenalDelGrimorio.PuedeEntrar(armaIco, out _);
            var espadaConsagrada = new Item(ItemID.WoodenSword);
            espadaConsagrada.GetGlobalItem<CorruptoGlobalItem>().Corrompido = true;
            bool espadaEntra = ArsenalDelGrimorio.PuedeEntrar(espadaConsagrada, out razonEspada);
            string vozDelSello = Language.GetTextValue("Mods.AethonMod.Items.TrioRequiereConsagrada");
            string vozDeNoArma = Language.GetTextValue("Mods.AethonMod.Items.TrioNoArma");
            bool vocesBien = !string.IsNullOrEmpty(vozDelSello) && razonCubo == vozDelSello && razonDode == vozDelSello
                && razonIco == vozDelSello && razonEspada == vozDeNoArma;
            C233("SOLO ENTRAN ARMAS MÁGICAS CONSAGRADAS (v6.237): las tres figuras sin consagrar NO entran y el altar dice por qué; consagradas entran las tres; una espada consagrada no entra",
                !sinSelloCubo && !sinSelloDode && !sinSelloIco && vocesBien && conSello && !espadaEntra,
                "sin sello: cubo " + (sinSelloCubo ? "ENTRA" : "no") + " · dodecaedro " + (sinSelloDode ? "ENTRA" : "no")
                + " · icosaedro " + (sinSelloIco ? "ENTRA" : "no") + " · con sello las tres: " + (conSello ? "entran" : "NO ENTRAN")
                + " · espada consagrada: " + (espadaEntra ? "ENTRA" : "no entra") + " · la voz del rechazo: "
                + (vocesBien ? "la del sello y la de «no es arma»" : "«" + razonCubo + "» / «" + razonEspada + "»"));
            var grimorio = new Item(ModContent.ItemType<global::AethonMod.Content.Weapons.GrimorioEterno>());
            AlmaEternoGlobalItem alma = grimorio.GetGlobalItem<AlmaEternoGlobalItem>();
            alma.NivelDespertar = 119;
            bool puerta119 = !ArsenalDelGrimorio.InteligenciaDelLibroAbierta(grimorio) && ArsenalDelGrimorio.RanurasDesbloqueadas(grimorio) == 2;
            int ranuras119 = ArsenalDelGrimorio.RanurasDesbloqueadas(grimorio);
            alma.NivelDespertar = 120;
            bool puerta120 = ArsenalDelGrimorio.InteligenciaDelLibroAbierta(grimorio) && ArsenalDelGrimorio.RanurasDesbloqueadas(grimorio) == 3;
            alma.NivelDespertar = 40;
            bool puerta40 = !ArsenalDelGrimorio.InteligenciaDelLibroAbierta(grimorio) && ArsenalDelGrimorio.RanurasDesbloqueadas(grimorio) == 1;
            alma.NivelDespertar = 80;
            bool puerta80 = !ArsenalDelGrimorio.InteligenciaDelLibroAbierta(grimorio) && ArsenalDelGrimorio.RanurasDesbloqueadas(grimorio) == 2;
            C233("LA INTELIGENCIA DEL ATAQUE DEL LIBRO solo se abre al despertar 120 (cerrada a los 40, 80 y 119; las ranuras a 40, 80 y 120)",
                ArsenalDelGrimorio.DespertarDeLaInteligencia == 120 && ArsenalDelGrimorio.DespertarDeLaRanura[0] == 40
                && ArsenalDelGrimorio.DespertarDeLaRanura[1] == 80 && ArsenalDelGrimorio.DespertarDeLaRanura[2] == 120
                && puerta119 && puerta120 && puerta40 && puerta80,
                "a los 119 la inteligencia: " + (puerta119 ? "cerrada" : "ABIERTA O CON OTRA CUENTA DE RANURAS") + " con " + ranuras119
                + " ranuras · a los 120: " + (puerta120 ? "abierta con tres" : "cerrada o sin tres") + " · a los 40 y 80: "
                + (puerta40 && puerta80 ? "cerrada con una y dos" : "ABIERTA"));
            Player jugador = Main.player[0];
            Item guardada = jugador.inventory[57];
            bool activoAntes = jugador.active;
            bool alCursor = false, noAlCursor = false, cerradaAlCursor = false;
            ArsenalDelGrimorio arsenalJugador = null;
            int inteligenciaAntes = 0;
            try
            {
                // el Arsenal del jugador vive en el libro que lleva: el banco le pone el libro y lo despierta un instante
                jugador.inventory[57] = grimorio;
                jugador.active = true;
                arsenalJugador = ArsenalDelGrimorio.Del(jugador);
                if (arsenalJugador != null)
                {
                    inteligenciaAntes = arsenalJugador.InteligenciaDelLibro;
                    alma.NivelDespertar = 120;
                    arsenalJugador.InteligenciaDelLibro = 1;
                    alCursor = ArsenalDelGrimorio.AtaqueDelLibroAlCursor(jugador);
                    arsenalJugador.InteligenciaDelLibro = 0;
                    noAlCursor = !ArsenalDelGrimorio.AtaqueDelLibroAlCursor(jugador);
                    alma.NivelDespertar = 119;
                    arsenalJugador.InteligenciaDelLibro = 1;
                    cerradaAlCursor = !ArsenalDelGrimorio.AtaqueDelLibroAlCursor(jugador);
                }
            }
            finally
            {
                if (arsenalJugador != null) arsenalJugador.InteligenciaDelLibro = inteligenciaAntes;
                jugador.inventory[57] = guardada;
                jugador.active = activoAntes;
            }
            C233("el ataque del libro sigue al cursor SOLO elegido y con la puerta abierta: en Original no obedece, y con la puerta cerrada tampoco",
                alCursor && noAlCursor && cerradaAlCursor,
                (arsenalJugador == null ? "el jugador de prueba no lleva Arsenal · " : "")
                + "elegido y abierto: " + (alCursor ? "al cursor" : "NO") + " · en Original: " + (noAlCursor ? "como nace" : "AL CURSOR")
                + " · cerrada: " + (cerradaAlCursor ? "como nace" : "AL CURSOR"));

            string esperadoEs = "Una estrella encerrada con el poder de una entidad desconocida.\nConságralo en el altar y vínculalo al Arsenal del Grimorio";
            string esperadoEn = "A star enclosed with the power of an unknown entity.\nConsecrate it at the altar and bind it to the Grimoire's Arsenal";
            string[] nombresItem = { "CuboSolar", "DodecaedroSolar", "IcosaedroSolar" };
            int exactos = 0;
            string detalleTexto = "";
            CambiarIdioma222(GameCulture.CultureName.Spanish);
            string tituloEs = Normalizar233(Language.GetTextValue("Mods.AethonMod.Altar.TrioTitulo"));
            string tituloLibroEs = Normalizar233(Language.GetTextValue("Mods.AethonMod.Altar.TrioLibroTitulo"));
            string cerradaEs = Language.GetTextValue("Mods.AethonMod.Altar.TrioLibroCerrada");
            string[] consejosEs = new string[3];
            for (int i = 0; i < 3; i++) consejosEs[i] = Normalizar233(Language.GetTextValue("Mods.AethonMod.Items." + nombresItem[i] + ".Tooltip"));
            CambiarIdioma222(GameCulture.CultureName.English);
            string tituloEn = Normalizar233(Language.GetTextValue("Mods.AethonMod.Altar.TrioTitulo"));
            string tituloLibroEn = Normalizar233(Language.GetTextValue("Mods.AethonMod.Altar.TrioLibroTitulo"));
            string[] consejosEn = new string[3];
            for (int i = 0; i < 3; i++) consejosEn[i] = Normalizar233(Language.GetTextValue("Mods.AethonMod.Items." + nombresItem[i] + ".Tooltip"));
            CambiarIdioma222(GameCulture.CultureName.Spanish);
            for (int i = 0; i < 3; i++)
            {
                if (consejosEs[i] == esperadoEs && consejosEn[i] == esperadoEn) exactos++;
                else detalleTexto += nombresItem[i] + " es «" + consejosEs[i].Replace("\n", " / ") + "»; ";
            }
            C233("la INFO de las tres figuras es exacta en los dos idiomas — «Una estrella encerrada con el poder de una entidad desconocida.» y, desde la v6.237 (solo entran consagradas), «Conságralo en el altar y vínculalo al Arsenal del Grimorio»",
                exactos == 3, exactos + "/3 " + detalleTexto);
            C233("en el altar la página se llama EL ARSENAL DEL GRIMORIO (y su apartado del libro, EL ATAQUE DEL GRIMORIO), en los dos idiomas, y queda el nombre viejo del mueble",
                tituloEs == "EL ARSENAL DEL GRIMORIO" && tituloEn == "THE GRIMOIRE'S ARSENAL"
                && tituloLibroEs.Contains("EL ATAQUE DEL GRIMORIO") && tituloLibroEn.Contains("THE GRIMOIRE'S ATTACK")
                && cerradaEs.Contains("{0}") && !QuedaElNombreViejo233(),
                "es «" + tituloEs + "» · en «" + tituloEn + "» · " + (QuedaElNombreViejo233() ? "QUEDA EL NOMBRE VIEJO" : "sin el nombre viejo"));

            // ── v6.237 — LA VOZ DEL ARSENAL VACÍO ──
            //     «El Arsenal del Grimorio está vacío — vincula armas mágicas desde el altar.»;
            //     suena UNA vez por partida y solo desde el despertar 40 (la primera ranura).
            string vacioEs = Language.GetTextValue("Mods.AethonMod.Items.TrioVacio");
            CambiarIdioma222(GameCulture.CultureName.English);
            string vacioEn = Language.GetTextValue("Mods.AethonMod.Items.TrioVacio");
            CambiarIdioma222(GameCulture.CultureName.Spanish);
            C233("la voz del Arsenal vacío dice «vincula armas mágicas desde el altar» (la carta: «vincular es mucho mejor»), en los dos idiomas",
                vacioEs == "El Arsenal del Grimorio está vacío — vincula armas mágicas desde el altar."
                && vacioEn == "The Grimoire's Arsenal is empty — bind magic weapons to it at the altar.",
                "es «" + vacioEs + "» · en «" + vacioEn + "»");
            bool avisoAntesDe40 = false, avisoDesde40 = false, avisoUnaVez = false, avisoMedible = false;
            string detalleAviso = "";
            int miJugadorAntes = Main.myPlayer;
            try
            {
                MethodInfo olvidarAviso = typeof(ArsenalDelGrimorio).GetMethod("OlvidarElAvisoDeVacio", Banderas233);
                FieldInfo banderaAviso = typeof(ArsenalDelGrimorio).GetField("_avisoDeVacioDado", Banderas233);
                FieldInfo campoChat = typeof(Main).GetField("chatEntries", BindingFlags.Public | BindingFlags.Static);
                if (olvidarAviso != null && banderaAviso != null && arsenalJugador != null)
                {
                    avisoMedible = true;
                    Main.myPlayer = jugador.whoAmI;
                    jugador.inventory[57] = grimorio;
                    for (int i = 0; i < arsenalJugador.Ranuras.Length; i++) arsenalJugador.Ranuras[i].TurnToAir();
                    int LineasDeChat() => campoChat?.GetValue(null) is System.Collections.ICollection col ? col.Count : -1;
                    void Dispara() { try { arsenalJugador.Disparar(jugador); } catch (Exception ex) { detalleAviso = ex.GetType().Name + ": " + ex.Message; } }

                    olvidarAviso.Invoke(null, null);        // al entrar al mundo la voz vuelve a nacer
                    alma.NivelDespertar = 39;
                    Dispara();
                    avisoAntesDe40 = !(bool)banderaAviso.GetValue(null);   // al 39 no tiene ranuras: no suena
                    alma.NivelDespertar = 40;
                    int chat0 = LineasDeChat();
                    Dispara();
                    avisoDesde40 = (bool)banderaAviso.GetValue(null);      // al 40 suena
                    int chat1 = LineasDeChat();
                    Dispara();                                            // y otra vez: ya no
                    int chat2 = LineasDeChat();
                    avisoUnaVez = (bool)banderaAviso.GetValue(null) && (chat0 < 0 || (chat1 - chat0 <= 1 && chat2 == chat1));
                    detalleAviso = "chat " + chat0 + " → " + chat1 + " → " + chat2 + (detalleAviso.Length > 0 ? " · " + detalleAviso : "");
                }
            }
            catch (Exception ex) { avisoMedible = false; detalleAviso = ex.GetType().Name + ": " + ex.Message; }
            finally { Main.myPlayer = miJugadorAntes; jugador.inventory[57] = guardada; }
            C233("la voz del Arsenal vacío suena UNA sola vez por partida y solo desde el despertar 40 (al 39 calla; al 40 suena; el disparo siguiente ya no)",
                avisoMedible && avisoAntesDe40 && avisoDesde40 && avisoUnaVez,
                (avisoMedible ? "al 39: " + (avisoAntesDe40 ? "calla" : "SONÓ") + " · al 40: " + (avisoDesde40 ? "suena" : "CALLÓ")
                    + " · segunda vez: " + (avisoUnaVez ? "ya no" : "VOLVIÓ A SONAR") : "NO MEDIBLE") + " · " + detalleAviso);

            // ── v6.237 — LAS SOMBRAS DEL PAISAJE DEL MUNDO INTERIOR ──
            //     una por cada jefe devorado + una por cada 20 de despertar (6 al 120).
            MethodInfo sombrasDe = typeof(global::AethonMod.Content.Effects.CieloInteriorEterno).GetMethod("SombrasDelDespertar", Banderas233);
            int Sombras(int despertar, int jefes) => sombrasDe != null ? (int)sombrasDe.Invoke(null, new object[] { despertar, jefes }) : -1;
            object techoSombras = typeof(global::AethonMod.Content.Effects.CieloInteriorEterno)
                .GetField("MAXIMO_DE_SOMBRAS", Banderas233)?.GetRawConstantValue();
            object cadaDespertar = typeof(global::AethonMod.Content.Effects.CieloInteriorEterno)
                .GetField("CADA_DESPERTAR_SALE_UNA_SOMBRA", Banderas233)?.GetRawConstantValue();
            bool sombrasBien = Sombras(120, 0) == 6 && Sombras(119, 0) == 5 && Sombras(40, 0) == 2 && Sombras(39, 0) == 1
                && Sombras(0, 0) == 1 && Sombras(20, 1) == 2 && Sombras(120, 4) == 10 && Sombras(120, 30) == 33
                && Sombras(200, 0) == 6 && techoSombras is int techo && techo == 33 && cadaDespertar is int cada && cada == 20;
            C233("las sombras de la página del paisaje: una por jefe devorado + una por cada 20 de despertar (seis al despertar 120 sin jefes devorados; nunca menos de una; techo 33)",
                sombrasBien,
                "al 120 sin jefes: " + Sombras(120, 0) + " · al 119: " + Sombras(119, 0) + " · al 40: " + Sombras(40, 0)
                + " · al 39: " + Sombras(39, 0) + " · al 20 con un jefe devorado: " + Sombras(20, 1)
                + " · al 120 con cuatro jefes devorados: " + Sombras(120, 4) + " · con treinta: " + Sombras(120, 30)
                + " · techo " + (techoSombras ?? "?") + " · cada " + (cadaDespertar ?? "?"));

            // ── LA IRA (punto 3) ──
            MethodInfo silueta = typeof(HazDeLaIraDeUnSerExteriorProyectil).GetMethod("ElPuntoEstaEnElHaz", Banderas233);
            bool Dentro(float aLoLargo, float perp, float cola)
                => silueta != null && (bool)silueta.Invoke(null, new object[] { aLoLargo, perp, 500f, 40f, cola });
            // v6.234 — LA REGLA CAMBIÓ CON LA CARTA: el daño llega al CUERPO
            //     ENTERO del conducto (la carta de la v6.229) y no un píxel más.
            bool haz = Dentro(250f, 0f, 1f) && Dentro(250f, 39.9f, 1f) && Dentro(250f, 40f, 1f)
                && !Dentro(250f, 40.01f, 1f) && !Dentro(250f, 60f, 1f);
            C233("EL DAÑO DE LA IRA LLEGA A LOS BORDES DEL HAZ (v6.234): hiere del centro hasta el borde del cuerpo (40 px de un conducto de 40) y ni un píxel más (40,01 ya no)",
                haz, "centro y borde sí · 40,01 y 60 px no: " + (haz ? "correcto" : "FUERA"));
            bool bordes = !Dentro(-1f, 0f, 1f) && !Dentro(501f, 0f, 1f) && !Dentro(250f, 0f, 0.04f) && Dentro(250f, 0f, 0.05f);
            C233("el haz hiere solo entre la boca y la punta, y donde la cola aún se ve",
                bordes, bordes ? "delante de la boca y tras la punta no · cola 0,05 sí y 0,04 no" : "los límites del haz están mal");
            object kBorde = Campo233("KBordeDelHaz")?.GetRawConstantValue();
            object colaMinima = Campo233("ColaMinima")?.GetRawConstantValue();
            C233("las constantes del corte: el daño llega al cuerpo entero del conducto (el 100 % del semiancho) y la cola mínima 0,05",
                kBorde is float k && MathF.Abs(k - 1.00f) < 0.0001f && colaMinima is float kCola && MathF.Abs(kCola - 0.05f) < 0.0001f,
                "borde " + (kBorde ?? "sin constante") + " · cola " + (colaMinima ?? "sin constante"));
            bool lazo = false;
            long tamanoLazo = 0;
            try
            {
                string texto = File.ReadAllText(_raizMod + "/Content/Projectiles/Definitivas/HazDeLaIraDeUnSerExteriorProyectil.cs");
                tamanoLazo = new FileInfo(_raizMod + "/Content/Sounds/RayoConcentradoLoop.ogg").Length;
                lazo = tamanoLazo > 30000 && texto.Contains("1.3f * Utils.GetLerpValue(ChargeTime, ChargeTime + 2f, Time, true)");
            }
            catch { }
            C233("el lazo de la Ira suena desde el disparo: RayoConcentradoLoop.ogg existe y el volumen nace al 100 % al soltar el disparo (sube a 1,3 en dos tics)",
                lazo, tamanoLazo + " B " + (lazo ? "· volumen desde el disparo" : "· SIN VOLUMEN DESDE EL DISPARO"));

            // ── EL ESTALLIDO (punto 6) ──
            C233("las cuentas del estallido: 54 tics de bruma, onda de 14, 46 chispas, 14 rayos y 10 runas",
                EstallidoDeLaFigura.VidaDeLaBruma == 54 && EstallidoDeLaFigura.TicksDeLaOnda == 14
                && EstallidoDeLaFigura.Chispas == 46 && EstallidoDeLaFigura.Rayos == 14 && EstallidoDeLaFigura.RunasDelEstallido == 10,
                EstallidoDeLaFigura.VidaDeLaBruma + " · " + EstallidoDeLaFigura.TicksDeLaOnda + " · "
                + EstallidoDeLaFigura.Chispas + " · " + EstallidoDeLaFigura.Rayos + " · " + EstallidoDeLaFigura.RunasDelEstallido);
            int polvo = 0;
            try
            {
                foreach (string archivo in Directory.GetFiles(_raizMod + "/Content/Projectiles/Libreria/", "*.cs"))
                    polvo += Cuenta233(File.ReadAllText(archivo), "Dust.");
            }
            catch { }
            C233("ni un polvo en la biblioteca de las figuras: las tres geometrías y su estallido ya no usan partículas (todo es estela y bruma)",
                polvo == 0, polvo + " usos de Dust en Projectiles/Libreria");

            // ── EL LINAJE (punto 1): las puertas y la tabla ──
            bool puertas = LineajeDelGrimorio.NaceDelGrimorio(null) == false
                && LineajeDelGrimorio.NaceDelGrimorio(new EntitySource_ItemUse(jugador, grimorio))
                && !LineajeDelGrimorio.NaceDelGrimorio(new EntitySource_ItemUse(jugador, armaCubo))
                && LineajeDelGrimorio.NaceDelGrimorio(new FuenteDeContexto233 { Context = "IraSerExterior" })
                && LineajeDelGrimorio.NaceDelGrimorio(new FuenteDeContexto233 { Context = "SolCombinado" })
                && LineajeDelGrimorio.NaceDelGrimorio(new FuenteDeContexto233 { Context = "AgujeroCombinado" })
                && LineajeDelGrimorio.NaceDelGrimorio(new FuenteDeContexto233 { Context = "SupremoCombinado" })
                && !LineajeDelGrimorio.NaceDelGrimorio(new FuenteDeContexto233 { Context = "OtroContexto" })
                && !LineajeDelGrimorio.NaceDelGrimorio(new FuenteDeContexto233 { Context = null });
            C233("nacen del grimorio: lo disparado con el libro en la mano y las familias sueltas del libro (la Ira de un Ser Exterior y los tres ataques combinados); otra cosa, no",
                puertas, puertas ? "el libro y los cuatro contextos" : "una puerta no responde como debe");
            bool tabla = LineajeDelGrimorio.Decidir(true, false, 0u, 100u) == MotorDelResguardo.YaGolpeo
                && LineajeDelGrimorio.Decidir(false, true, 0u, 100u) == MotorDelResguardo.CanalPropio
                && LineajeDelGrimorio.Decidir(false, false, 100u, 100u) == MotorDelResguardo.MotorReciente
                && LineajeDelGrimorio.Decidir(false, false, 99u, 100u) == MotorDelResguardo.MotorReciente
                && LineajeDelGrimorio.Decidir(false, false, 98u, 100u) == MotorDelResguardo.Golpear
                && LineajeDelGrimorio.Decidir(false, false, 0u, 100u) == MotorDelResguardo.Golpear
                && LineajeDelGrimorio.Decidir(true, true, 100u, 100u) == MotorDelResguardo.YaGolpeo
                && LineajeDelGrimorio.Decidir(false, false, 0xFFFFFFFFu, 1u) == MotorDelResguardo.Golpear;
            C233("LA TABLA DEL RESGUARDO: ya golpeó → se queda; la vida bajó → canal propio; el motor acaba de golpear → su turno; el resto → golpear (y la cuenta de tics no se rompe al dar la vuelta)",
                tabla, tabla ? "los ocho casos" : "un caso falla");
            bool captura = false;
            try
            {
                string texto = File.ReadAllText(_raizMod + "/Content/Weapons/Investigaciones/ArsenalDelGrimorio.cs");
                int abre = texto.IndexOf("LineajeDelGrimorio.AbrirCaptura();", StringComparison.Ordinal);
                int cierra = texto.IndexOf("LineajeDelGrimorio.CerrarCaptura();", StringComparison.Ordinal);
                int dispara = texto.IndexOf("bool porCanon = false;", StringComparison.Ordinal);
                captura = abre >= 0 && dispara > abre && cierra > dispara && texto.Contains("LineajeDelGrimorio.Nacer(() => Projectile.NewProjectile(");
            }
            catch { }
            C233("el Arsenal del Grimorio abre la captura del linaje alrededor del disparo de cada ranura (las armas que entren allí nacen del grimorio)",
                captura, captura ? "captura alrededor del disparo y de la brasa" : "la captura no está");
        }

        private static string Normalizar233(string texto)
            => (texto ?? "").Replace("\r\n", "\n").Trim();

        private static int Cuenta233(string texto, string buscado)
        {
            int n = 0, desde = 0;
            while (true)
            {
                int i = texto.IndexOf(buscado, desde, StringComparison.Ordinal);
                if (i < 0) return n;
                n++;
                desde = i + buscado.Length;
            }
        }

        /// <summary>¿El método «metodo» del archivo de las hijas llama al reparto a mitades con esa mitad?</summary>
        private static bool LlamaALaMitad233(string metodo, string mitad)
        {
            try
            {
                string texto = File.ReadAllText(_raizMod + "/Content/Globals/AnillosSolaresHijosGlobalProjectile.cs");
                int desde = texto.IndexOf(metodo, StringComparison.Ordinal);
                if (desde < 0) return false;
                int hasta = texto.IndexOf("\n        }", desde, StringComparison.Ordinal);
                return hasta > desde && texto.Substring(desde, hasta - desde).Contains(", time, " + mitad + ")");
                // (la espalda: AnilloHija(…, i, time, false) · el frente: AnilloHija(…, i, time, true))
            }
            catch { return false; }
        }

        /// <summary>True si en el mod queda el nombre viejo del altar (solo vale la palabra «teatrillo», que lo contiene).</summary>
        private static bool QuedaElNombreViejo233()
        {
            int viejos = 0, teatrillos = 0;
            try
            {
                var archivos = new List<string>(Directory.GetFiles(_raizMod + "/Content", "*.cs", SearchOption.AllDirectories));
                archivos.AddRange(Directory.GetFiles(_raizMod + "/Localization", "*.hjson"));
                foreach (string archivo in archivos)
                {
                    string texto = File.ReadAllText(archivo).ToLowerInvariant();
                    viejos += Cuenta233(texto, "atril");
                    teatrillos += Cuenta233(texto, "teatrillo");
                }
            }
            catch { return true; }
            return viejos != teatrillos;
        }

        private static FieldInfo Campo233(string nombre)
        {
            foreach (Type tipo in typeof(LineajeDelGrimorio).Assembly.GetTypes())
            {
                FieldInfo campo = tipo.GetField(nombre, Banderas233);
                if (campo != null) return campo;
            }
            return null;
        }

        // ── LA ESCENA DEL PROYECTIL SIN CANAL ───────────────────────────────
        private static void PrepararSinCanal233()
        {
            _v233Escena = 0;
            _v233Nacio = _tick;
            Player p = Main.player[0];
            Vector2 sitio = new Vector2(_centro.X + 400f, _centro.Y - 300f);
            _v233Muñeco = Muñeco233(sitio);
            _v233Who = LineajeDelGrimorio.Nacer(() => Projectile.NewProjectile(p.GetSource_FromThis(), sitio, Vector2.Zero,
                ProjectileID.WoodenArrowFriendly, 7, 0f, 0));
            _v233Suelto = Projectile.NewProjectile(p.GetSource_FromThis(), sitio + Vector2.UnitX * 600f, Vector2.Zero,
                ProjectileID.WoodenArrowFriendly, 7, 0f, 0);
            foreach (int who in new[] { _v233Who, _v233Suelto })
            {
                if (who < 0 || who >= Main.maxProjectiles) continue;
                Main.projectile[who].tileCollide = false;
            }
            C233("la escena del resguardo: un muñeco negro y encima un proyectil nacido DENTRO de la captura del grimorio (y otro nacido fuera, lejos)",
                _v233Muñeco >= 0 && _v233Who >= 0 && _v233Suelto >= 0,
                "muñeco " + _v233Muñeco + " · capturado " + _v233Who + " · suelto " + _v233Suelto);
        }

        private static void MuestrearSinCanal233()
        {
            if (_v233Who < 0 || _v233Suelto < 0 || _v233Muñeco < 0) { PrepararFigura233(); return; }
            Projectile p = Main.projectile[_v233Who];
            Projectile suelto = Main.projectile[_v233Suelto];
            NPC muñeco = Main.npc[_v233Muñeco];
            if (p == null || !p.active || suelto == null || !suelto.active || muñeco == null || !muñeco.active)
            {
                C233("la escena del resguardo dura lo que dura el banco", false, "el proyectil o el muñeco desaparecieron");
                PrepararFigura233();
                return;
            }
            p.velocity = Vector2.Zero; p.timeLeft = 120;
            suelto.velocity = Vector2.Zero; suelto.timeLeft = 120;
            if (_tick - _v233Nacio < 6) return;

            uint tick = Main.GameUpdateCount;
            LineajeDelGrimorio linaje = p.GetGlobalProjectile<LineajeDelGrimorio>();
            LineajeDelGrimorio linajeSuelto = suelto.GetGlobalProjectile<LineajeDelGrimorio>();
            C233("en el juego de verdad: lo nacido dentro de la captura queda marcado del grimorio y lo nacido fuera no",
                linaje.EsDelGrimorio && !linajeSuelto.EsDelGrimorio,
                "capturado " + linaje.EsDelGrimorio + " · suelto " + linajeSuelto.EsDelGrimorio);
            C233("lo que nace DE un proyectil del grimorio es del grimorio, y de uno sin la marca no",
                LineajeDelGrimorio.NaceDelGrimorio(p.GetSource_FromAI()) && !LineajeDelGrimorio.NaceDelGrimorio(suelto.GetSource_FromThis()),
                "el padre marcado sí · el suelto no");
            _v233Hijo = Projectile.NewProjectile(p.GetSource_FromAI(), sitioLejos233(), Vector2.Zero, ProjectileID.WoodenArrowFriendly, 7, 0f, 0);
            bool hijoMarcado = _v233Hijo >= 0 && Main.projectile[_v233Hijo].GetGlobalProjectile<LineajeDelGrimorio>().EsDelGrimorio;
            Apagar233(ref _v233Hijo);
            C233("y un hijo de verdad (nacido por GetSource_FromAI de un proyectil marcado) lleva la marca",
                hijoMarcado, hijoMarcado ? "marcado" : "SIN MARCA");
            C233("el resguardo solo mira al muñeco: es muñeco el negro, el proyectil que está encima lo TOCA según la pregunta del motor y el lejano no toca a nadie",
                LineajeDelMuñeco.EsMuñeco(muñeco) && LineajeDelMuñeco.MuñecoTocado(p) == muñeco && LineajeDelMuñeco.MuñecoTocado(suelto) == null,
                "capturado " + (LineajeDelMuñeco.MuñecoTocado(p) == muñeco) + " · lejano " + (LineajeDelMuñeco.MuñecoTocado(suelto) == null));
            int holgura = (int)LineajeDelMuñeco.HolguraDeAlcance;
            Rectangle cerca = muñeco.Hitbox;
            suelto.position = new Vector2(cerca.Right + (holgura - 2), muñeco.Center.Y - suelto.height * 0.5f);
            bool aHolgura = LineajeDelMuñeco.MuñecoAlcanzado(suelto) == muñeco && LineajeDelMuñeco.MuñecoTocado(suelto) == null;
            suelto.position = new Vector2(cerca.Right + (holgura + 3), muñeco.Center.Y - suelto.height * 0.5f);
            bool fueraDeHolgura = LineajeDelMuñeco.MuñecoAlcanzado(suelto) == null;
            C233("la zona de ALCANCE llega hasta 40 px de la caja del proyectil (el roce de una figura cuenta como golpe propio) sin llegar a ser un toque del motor: a 38 px alcanza pero no toca, a 43 px ya no alcanza",
                aHolgura && fueraDeHolgura && holgura == 40, "holgura " + holgura + " px");

            bool sinGolpes = linaje.GolpesDeResguardo == 0 && !linaje.YaGolpeoAlMuñeco && !LineajeDelMuñeco.LaVidaBajo(muñeco, tick);
            C233("un proyectil del grimorio SOBRE el muñeco sin que nadie lo golpee: el resguardo lo decide cada tic y en un servidor nadie es dueño (cero golpes del motor)",
                sinGolpes && linaje.DecisionesDeResguardo >= 3,
                "decisiones " + linaje.DecisionesDeResguardo + " · golpes del motor " + linaje.GolpesDeResguardo);
            MotorDelResguardo fresh = LineajeDelMuñeco.Decidir(p, linaje, muñeco, tick);
            C233("la decisión con el estado real es GOLPEAR", fresh == MotorDelResguardo.Golpear, fresh.ToString());

            // el turno del motor: el tic pasado o este, no; dos tics atrás, sí
            FieldInfo ultimo = typeof(LineajeDelGrimorio).GetField("UltimoGolpeAlMuñeco", Banderas233);
            LineajeDelGrimorio.Marcar(suelto);
            suelto.position = muñeco.Center - new Vector2(suelto.width * 0.5f, suelto.height * 0.5f);
            MotorDelResguardo reciente = MotorDelResguardo.Golpear, turnoDelMotor = MotorDelResguardo.Golpear;
            if (ultimo != null)
            {
                ultimo.SetValue(linajeSuelto, tick);
                turnoDelMotor = LineajeDelMuñeco.Decidir(suelto, linajeSuelto, muñeco, tick);
                ultimo.SetValue(linajeSuelto, unchecked(tick - 2u));
                reciente = LineajeDelMuñeco.Decidir(suelto, linajeSuelto, muñeco, tick);
            }
            C233("cuando el motor acaba de golpear con ESE proyectil se le deja el turno (este tic), y dos tics después vuelve a decidir golpear",
                turnoDelMotor == MotorDelResguardo.MotorReciente && reciente == MotorDelResguardo.Golpear,
                turnoDelMotor + " · " + reciente);
            MethodInfo resguardar = typeof(LineajeDelMuñeco).GetMethod("Resguardar", Banderas233);
            int decisionesAntes = linajeSuelto.DecisionesDeResguardo;
            resguardar?.Invoke(null, new object[] { suelto, linajeSuelto });
            C233("EL RESGUARDO de verdad sobre el proyectil marcado a mano: cuenta UNA decisión y en el servidor no golpea (el golpe lo resuelve la máquina del dueño)",
                resguardar != null && linajeSuelto.DecisionesDeResguardo == decisionesAntes + 1 && linajeSuelto.GolpesDeResguardo == 0
                && !linajeSuelto.YaGolpeoAlMuñeco,
                "decisiones " + linajeSuelto.DecisionesDeResguardo + " · golpes " + linajeSuelto.GolpesDeResguardo);

            // el canal propio: la vida baja en este tic con el proyectil encima
            int vida = muñeco.life;
            muñeco.life = vida - 1;
            bool bajo = LineajeDelMuñeco.LaVidaBajo(muñeco, tick);
            MotorDelResguardo canal = LineajeDelMuñeco.Decidir(p, linaje, muñeco, tick);
            resguardar?.Invoke(null, new object[] { p, linaje });
            bool marcado = linaje.YaGolpeoAlMuñeco;
            muñeco.life = vida;
            C233("si la vida del muñeco baja con el proyectil encima (un canal propio silencioso: el roce de una figura), el resguardo lo da por bueno y lo deja en paz para siempre",
                bajo && canal == MotorDelResguardo.CanalPropio && marcado && !LineajeDelMuñeco.LaVidaBajo(muñeco, tick),
                "bajó " + bajo + " · decisión " + canal + " · marcado " + marcado);
            C233("y marcado como que ya golpeó, la decisión es dejarlo",
                LineajeDelMuñeco.Decidir(p, linaje, muñeco, tick) == MotorDelResguardo.YaGolpeo, "YaGolpeo");
            Apagar233(ref _v233Who); Apagar233(ref _v233Suelto);
            ApagarNpc233(ref _v233Muñeco);
            PrepararIra233();
        }

        private static Vector2 sitioLejos233()
            => new Vector2(_centro.X + 1400f, _centro.Y - 300f);

        // ── LA ESCENA DEL HAZ QUE CARGA ─────────────────────────────────────
        private static void PrepararIra233()
        {
            _v233Escena = 2;
            _v233Nacio = _tick;
            _v233Muñeco = -1;
            _v233BocaAnterior = _centro + new Vector2(-700f, -300f) + new Vector2(1e6f, 0f);   // todavía sin muestra
            Player p = Main.player[0];
            _v233Who = LineajeDelGrimorio.Nacer(() => Projectile.NewProjectile(p.GetSource_FromThis(),
                _centro + new Vector2(-700f, -300f), new Vector2(1f, 0f),
                ModContent.ProjectileType<HazDeLaIraDeUnSerExteriorProyectil>(), 50, 0f, 0));
            C233("la escena del haz: la Ira de un Ser Exterior nace del grimorio y empieza a cargar", _v233Who >= 0, "haz " + _v233Who);
        }

        private static void MuestrearIra233()
        {
            if (_v233Who < 0) { PrepararFigura233(); return; }
            Projectile p = Main.projectile[_v233Who];
            if (p == null || !p.active)
            {
                C233("el haz de la Ira vive mientras carga", false, "murió a los " + (_tick - _v233Nacio) + " tics");
                PrepararFigura233();
                return;
            }
            if (_v233Muñeco < 0)
            {
                // la boca viaja hacia el pecho de su dueño con un lerp de 0,18 por
                // tic: el muñeco nace cuando la boca ya está casi quieta (menos de
                // 2 px por tic), donde está la boca
                if (Vector2.Distance(p.Center, _v233BocaAnterior) > 2f)
                {
                    _v233BocaAnterior = p.Center;
                    return;
                }
                _v233Muñeco = Muñeco233(p.Center);
                _v233MuñecoNacio = _tick;
                return;
            }
            if (_tick - _v233MuñecoNacio < 4) return;
            NPC muñeco = Main.npc[_v233Muñeco];
            LineajeDelGrimorio linaje = p.GetGlobalProjectile<LineajeDelGrimorio>();
            bool vivo = muñeco != null && muñeco.active;
            bool alcanza = vivo && LineajeDelMuñeco.MuñecoAlcanzado(p) == muñeco;
            bool toca = vivo && LineajeDelMuñeco.MuñecoTocado(p) != null;
            bool vidaBajo = vivo && LineajeDelMuñeco.LaVidaBajo(muñeco, Main.GameUpdateCount);
            bool cargando = vivo && alcanza && !toca && !vidaBajo;
            C233("el haz de la Ira alcanza al muñeco mientras carga pero todavía NO lo toca (su silueta solo hiere cuando dispara): el resguardo no le suma ni un golpe",
                cargando && linaje.EsDelGrimorio && linaje.DecisionesDeResguardo == 0 && linaje.GolpesDeResguardo == 0,
                "alcanza " + alcanza + " · toca " + toca + " · la vida baja " + vidaBajo + " · boca a muñeco "
                + (vivo ? Vector2.Distance(muñeco.Center, p.Center).ToString("0") : "?") + " px · decisiones "
                + linaje.DecisionesDeResguardo + " · golpes " + linaje.GolpesDeResguardo);
            Apagar233(ref _v233Who);
            ApagarNpc233(ref _v233Muñeco);
            PrepararFigura233();
        }

        // ── LA ESCENA DE LA FIGURA NACIDA DEL ARSENAL ───────────────────────
        private static void PrepararFigura233()
        {
            _v233Escena = 1;
            _v233Nacio = _tick;
            _v233Golpes.Clear();
            _v233LinajeDeLaFigura = null;
            Player p = Main.player[0];
            Vector2 nace = new Vector2(_centro.X - 400f, _centro.Y);
            _v233Who = LineajeDelGrimorio.Nacer(() => Projectile.NewProjectile(p.GetSource_FromThis(), nace, new Vector2(5f, 0f),
                ModContent.ProjectileType<IcosaedroSolarProyectil>(), 34, 3f, 0));
            if (_v233Who >= 0 && _v233Who < Main.maxProjectiles)
            {
                Vector2 paso0 = Main.projectile[_v233Who].velocity;
                Vector2 sitio = nace + IcosaedroSolarProyectil.RumboDe(40, paso0);
                _v233MuñecoFigura = Muñeco233(sitio);
                _v233LinajeDeLaFigura = Main.projectile[_v233Who].GetGlobalProjectile<LineajeDelGrimorio>();
            }
            C233("la escena de la figura: un icosaedro nacido DENTRO de la captura (como dispara una ranura del Arsenal) vuela hacia un muñeco",
                _v233Who >= 0 && _v233MuñecoFigura >= 0, "figura " + _v233Who + " · muñeco " + _v233MuñecoFigura);
        }

        private static void MuestrearFigura233()
        {
            if (_v233Who < 0 || _v233MuñecoFigura < 0) { Cerrar233(); return; }
            Projectile p = Main.projectile[_v233Who];
            if (p == null || !p.active || _tick - _v233Nacio > 320)
            {
                LineajeDelGrimorio linaje = _v233LinajeDeLaFigura;
                if (linaje != null)
                {
                    C233("la figura nacida del Arsenal golpea al muñeco por SU PROPIO cauce (tres golpes de deriva y el estallido) y el resguardo NO le suma ni uno",
                        _v233Golpes.Count == 4 && linaje.YaGolpeoAlMuñeco && linaje.DecisionesDeResguardo == 0 && linaje.GolpesDeResguardo == 0,
                        "golpes " + _v233Golpes.Count + " [" + string.Join(", ", _v233Golpes) + "] · su canal la marcó: " + linaje.YaGolpeoAlMuñeco
                        + " · decisiones del resguardo " + linaje.DecisionesDeResguardo);
                }
                else C233("la figura nacida del Arsenal guarda su linaje hasta el final", false, "sin linaje");
                Apagar233(ref _v233Who);
                ApagarNpc233(ref _v233MuñecoFigura);
                Cerrar233();
            }
        }

        /// <summary>El gancho de golpes del banco (lo llama GolpesDelArnes6233).</summary>
        internal static void AnotarGolpe233(NPC npc, int daño)
        {
            if (npc == null || daño <= 0 || _v233Escena != 1 || _v233MuñecoFigura < 0 || npc.whoAmI != _v233MuñecoFigura) return;
            _v233Golpes.Add(_tick - _v233Nacio);
        }

        private static int Muñeco233(Vector2 centro)
        {
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y + 22,
                ModContent.NPCType<global::AethonMod.Content.NPCs.MunecoNegroNPC>());
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null)
            {
                NPC n = Main.npc[idx];
                n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
                n.velocity = Vector2.Zero;
                // ANCLADO (el patrón de los bancos de las figuras): la escena es determinista.
                n.noGravity = true;
                n.noTileCollide = true;
                n.netUpdate = true;
            }
            else idx = -1;
            return idx;
        }
    }

    /// <summary>El gancho de golpes del banco de la v6.233.</summary>
    public class GolpesDelArnes6233 : GlobalNPC
    {
        public override void HitEffect(NPC npc, NPC.HitInfo hit)
            => ArnesSistema.AnotarGolpe233(npc, hit.Damage);
    }
}
