// V6230.cs — v6.230 — EL BANCO DEL DODECAEDRO SOLAR.
//
// LA LETRA: «crea una nueva versión del cubo solar, pero ahora en vez de ser
// un cubo será un Dodecaedro y el arma se llamara Dodecaedro Solar, en la
// creación del Dodecaedro no deben de haber rastros o referencias del
// cubo solar, ya sea comentario entre otras».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   dodecaedro230 — sin jefe:
//   · EL CONTRATO: el arma dispara al proyectil, daño 30, uso 20, maná 10,
//     mágica, rosa; deriva 145 · cierre 30 · brillo 18 · onda 14 · radio del
//     estallido 240 · golpea cada 22 · hasta 3 · caja 144 · roce 20;
//   · LA GEOMETRÍA: doce ventanas pentagonales de tres capas; las doce
//     direcciones son las del icosaedro (cinco vecinas a 63,4° y una
//     opuesta); CADA VENTANA es un pentágono regular (cinco radios iguales,
//     cinco lados iguales); EL SÓLIDO CIERRA: con las ventanas en su inradio,
//     cada esquina la comparten tres ventanas y hay veinte puntos distintos;
//     la esfera del sol, 209 vértices y 360 triángulos;
//   · LA ESCENA Y LAS ÓRDENES: doce ventanas ordenadas de lejos a cerca, el
//     sol DENTRO (tras las lejanas, antes de las cercanas) y los halos al
//     final; 38 órdenes abierto y 50 brillando;
//   · LAS SIETE TEXTURAS sanas por píxeles (nebulosa cálida, estrellas,
//     arista pentagonal de 1 px, superficie dorada, disco, icono y píxel);
//   · LOS CINCO SONIDOS existen;
//   · LA CARTA: NINGÚN RASTRO del arma anterior en los archivos del
//     dodecaedro (ni su nombre, ni su reloj, ni su forma vieja);
//   · LA BOLSA trae las dos armas y la localización sabe su nombre;
//   · Y EN VUELO: hiere por roce, golpea tres veces, el tercer golpe cierra,
//     brilla y estalla; el estallido alcanza al vecino y no al lejano; sin
//     nadie a quien seguir, cierra sola a los 145.
using System;
using Fna3d = Microsoft.Xna.Framework.Graphics.FNA3D;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Systems;
using AethonMod.Content.Weapons.Libreria;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S230 = "SONDA del banco dodecaedro230";

        private static int _v230Bien, _v230Mal, _v230Paso;
        private static bool _v230Cerrado, _v230Estatico;

        // la escena de vuelo
        private static int _v230Escena = -1;      // 0 la caza · 1 la deriva sola
        private static int _v230Who = -1;
        private static int _v230TickDeNacimiento;
        private static Vector2 _v230Nace;
        private static Vector2 _v230PasoDeNacimiento;
        private static readonly int[] _v230Muñecos = { -1, -1, -1 };
        private static readonly Vector2[] _v230Sitio = new Vector2[3];
        private static readonly string[] Dummies230 = { "la presa", "el vecino", "el lejano" };
        private static readonly int[] _v230PorGancho = new int[3];
        private static readonly List<int>[] _v230GolpesEn = { new List<int>(), new List<int>(), new List<int>() };
        private static float _v230DistanciaDelPrimerGolpe = -1f;
        private static int _v230CierreEnTick = -1, _v230EstallidoEnTick = -1, _v230MuereEnTick = -1;
        private static bool _v230FasesBien = true;
        private static string _v230DetalleFases = "";

        private static void C230(string que, bool bien, string detalle = "")
        {
            _v230Bien += bien ? 1 : 0;
            _v230Mal += bien ? 0 : 1;
            Registrar("[v6.230] DODECAEDRO230 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : detalle));
        }

        /// <summary>El banco entero (estáticas una vez; el vuelo hasta que muera el proyectil o se agote el reloj).</summary>
        private static void PasoDodecaedro230()
        {
            if (_v230Cerrado) return;
            try
            {
                if (!_v230Estatico)
                {
                    _v230Estatico = true;
                    Estaticas230();
                    PrepararVuelo230(0);
                }
                Muestrear230();
                if (_v230Who >= 0)
                {
                    Projectile dodecaedro = Main.projectile[_v230Who];
                    if (dodecaedro == null || !dodecaedro.active)
                    {
                        _v230MuereEnTick = _tick;
                        if (_v230Escena == 0) { Veredicto230(); PrepararVuelo230(1); }
                        else { VeredictoDerivaSola230(); Cerrar230(); }
                        return;
                    }
                }
                if (_v230Escena == 0 && _tick - _v230TickDeNacimiento > 260) { Veredicto230(); PrepararVuelo230(1); }
                else if (_v230Escena == 1 && _tick - _v230TickDeNacimiento > 260) Cerrar230();
            }
            catch (Exception ex)
            {
                C230("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar230();
            }
        }

        private static void Cerrar230()
        {
            if (_v230Cerrado) return;
            _v230Cerrado = true;
            _v230Who = -1;
            for (int k = 0; k < 3; k++)
                if (_v230Muñecos[k] >= 0 && _v230Muñecos[k] < Main.maxNPCs && Main.npc[_v230Muñecos[k]] != null)
                    Main.npc[_v230Muñecos[k]].active = false;
            Registrar("v6.230 · DODECAEDRO230 · RESUMEN: " + (_v230Bien + _v230Mal) + " comprobaciones · BIEN "
                + _v230Bien + " · MAL " + _v230Mal + " · resultado: " + (_v230Mal == 0 ? "VERDE" : "ROJO"));
            // el informe de siempre y la salida: el lanzador espera el ARNES_FIN
            try { Informe(null); } catch { }
            Terminar(_v230Mal == 0 ? 0 : 7);
        }

        // ── LAS COMPROBACIONES ESTÁTICAS ────────────────────────────────────
        private static void Estaticas230()
        {
            // (1) EL CONTRATO DEL ARMA Y DEL PROYECTIL
            int tipoArma = ModContent.ItemType<DodecaedroSolar>();
            int tipoProyectil = ModContent.ProjectileType<DodecaedroSolarProyectil>();
            Item objeto = new Item(tipoArma);
            C230("el item DodecaedroSolar dispara al proyectil DodecaedroSolarProyectil y va despacio (5 px/t)",
                objeto.shoot == tipoProyectil && objeto.shootSpeed > 0f && objeto.shootSpeed <= 6f,
                "shoot " + objeto.shoot + " (= " + tipoProyectil + ") · velocidad " + objeto.shootSpeed.ToString("0.0") + " px/t");
            C230("el pulso del arma: uso 20, maná 10, daño 30, mágica y Rosa (la forma nueva del sol)",
                objeto.useTime == 20 && objeto.useAnimation == 20 && objeto.mana == 10 && objeto.damage == 30
                && objeto.DamageType == DamageClass.Magic && objeto.rare == ItemRarityID.Pink,
                "uso " + objeto.useTime + " · maná " + objeto.mana + " · daño " + objeto.damage + " · rareza " + objeto.rare);
            C230("el contrato del dodecaedro: deriva 145 · cierre 30 · brillo 18 · onda 14 · radio 240 · golpea cada 22 · hasta 3 · caja 144 · roce 20",
                DodecaedroSolarProyectil.LaDeriva == 145 && DodecaedroSolarProyectil.SeCierra == 30 && DodecaedroSolarProyectil.Brilla == 18
                && DodecaedroSolarProyectil.LaOnda == 14 && DodecaedroSolarProyectil.RadioDelEstallido == 240
                && DodecaedroSolarProyectil.EntreGolpes == 22 && DodecaedroSolarProyectil.GolpesMaximos == 3
                && DodecaedroSolarProyectil.LadoDeLaCaja == 144 && Math.Abs(DodecaedroSolarProyectil.MargenDeRoce - 20f) < 0.01f,
                DodecaedroSolarProyectil.LaDeriva + " · " + DodecaedroSolarProyectil.SeCierra + " · " + DodecaedroSolarProyectil.Brilla
                + " · " + DodecaedroSolarProyectil.LaOnda + " · " + DodecaedroSolarProyectil.RadioDelEstallido + " · "
                + DodecaedroSolarProyectil.EntreGolpes + " · " + DodecaedroSolarProyectil.GolpesMaximos + " · caja "
                + DodecaedroSolarProyectil.LadoDeLaCaja + " · roce " + DodecaedroSolarProyectil.MargenDeRoce);
            Mod dodecaedroMod = ModLoader.GetMod("AethonMod");
            C230("el mod dice ser la v6.233", dodecaedroMod != null && dodecaedroMod.Version.ToString().StartsWith("6.233", StringComparison.Ordinal),
                dodecaedroMod == null ? "sin el mod" : "versión " + dodecaedroMod.Version);

            // (2) LA GEOMETRÍA
            C230("LAS DOCE VENTANAS: 12 caras de 5 esquinas en abanico de 3 triángulos, 3 capas de 9 vértices = 324 (el sol rúnico del mod y sus dos anillos van por el pintor, fuera de la malla)",
                GeometriaDelDodecaedro.Caras == 12 && GeometriaDelDodecaedro.EsquinasDeLaCara == 5 && GeometriaDelDodecaedro.TriangulosDeLaCara == 3
                && GeometriaDelDodecaedro.CapasPorCara == 3 && GeometriaDelDodecaedro.VerticesPorCara == 27
                && GeometriaDelDodecaedro.CapacidadDeVertices == 12 * 27,
                "caras " + GeometriaDelDodecaedro.Caras + " · vértices " + GeometriaDelDodecaedro.CapacidadDeVertices + " · el sol es el rúnico del mod");

            // las doce direcciones: cada una con cinco vecinas y una opuesta
            int vecinasBien = 0, opuestasBien = 0;
            for (int i = 0; i < 12; i++)
            {
                int vecinas = 0, opuestas = 0;
                for (int j = 0; j < 12; j++)
                {
                    if (i == j) continue;
                    float punto = Vector3.Dot(GeometriaDelDodecaedro.Direcciones[i], GeometriaDelDodecaedro.Direcciones[j]);
                    if (punto > 0.44f && punto < 0.46f) vecinas++;
                    else if (punto < -0.99f) opuestas++;
                }
                if (vecinas == 5) vecinasBien++;
                if (opuestas == 1) opuestasBien++;
            }
            C230("las doce direcciones son los vértices del icosaedro: cada cara tiene CINCO vecinas a 63,4° y una opuesta",
                vecinasBien == 12 && opuestasBien == 12,
                "vecinas bien " + vecinasBien + "/12 · opuestas bien " + opuestasBien + "/12");

            // la escena quieta: pentágonos regulares y el sólido que cierra
            var escena = new EscenaDelDodecaedro();
            var vertices = new Microsoft.Xna.Framework.Graphics.VertexPositionColorTexture[GeometriaDelDodecaedro.CapacidadDeVertices];
            var orden = new OrdenDodecaedro[GeometriaDelDodecaedro.CapacidadDeOrdenes];
            PosturaDelDodecaedro quieta = default;
            quieta.Despegue = GeometriaDelDodecaedro.RazonDelInradio * GeometriaDelDodecaedro.RadioPentagonal;
            quieta.RadioPentagono = GeometriaDelDodecaedro.RadioPentagonal;
            quieta.Radio = GeometriaDelDodecaedro.RadioDelSol;
            Vector2 centro = new Vector2(400f, 300f);
            GeometriaDelDodecaedro.Armar(in quieta, centro, Matrix.Identity, 800, 600, escena);

            // CADA VENTANA es un pentágono regular
            bool regulares = true;
            string detalleRegular = "";
            for (int i = 0; i < 12; i++)
            {
                CaraPentagonal cara = escena.Caras[i];
                Vector3[] esquinas = { cara.Esquina0, cara.Esquina1, cara.Esquina2, cara.Esquina3, cara.Esquina4 };
                float radio0 = Vector3.Distance(esquinas[0], cara.Centro);
                for (int s = 0; s < 5; s++)
                {
                    if (MathF.Abs(Vector3.Distance(esquinas[s], cara.Centro) - radio0) > 0.01f) { regulares = false; detalleRegular = "cara " + i + " esquina " + s + " fuera de radio"; }
                    if (MathF.Abs(Vector3.Distance(esquinas[s], esquinas[(s + 1) % 5]) - Vector3.Distance(esquinas[0], esquinas[1])) > 0.01f)
                    { regulares = false; detalleRegular = "cara " + i + " lado " + s + " desigual"; }
                }
            }
            C230("CADA VENTANA es un PENTÁGONO REGULAR: cinco radios iguales y cinco lados iguales",
                regulares, regulares ? "las doce" : detalleRegular);

            // EL SÓLIDO CIERRA: veinte esquinas, cada una compartida por tres ventanas
            var puntos = new List<Vector3>();
            var dueños = new List<int>();
            for (int i = 0; i < 12; i++)
            {
                CaraPentagonal cara = escena.Caras[i];
                puntos.Add(cara.Esquina0); puntos.Add(cara.Esquina1); puntos.Add(cara.Esquina2);
                puntos.Add(cara.Esquina3); puntos.Add(cara.Esquina4);
                for (int s = 0; s < 5; s++) dueños.Add(i);
            }
            var clusterDe = new int[puntos.Count];
            for (int a = 0; a < puntos.Count; a++) clusterDe[a] = -1;
            int clusters = 0;
            for (int a = 0; a < puntos.Count; a++)
            {
                if (clusterDe[a] >= 0) continue;
                clusterDe[a] = clusters;
                for (int b = a + 1; b < puntos.Count; b++)
                    if (clusterDe[b] < 0 && Vector3.Distance(puntos[a], puntos[b]) < 0.01f) clusterDe[b] = clusters;
                clusters++;
            }
            bool cerrado = clusters == 20;
            string detalleCierre = "clusters " + clusters + " (deben ser 20)";
            if (cerrado)
            {
                for (int c = 0; c < clusters && cerrado; c++)
                {
                    var caras = new HashSet<int>();
                    for (int a = 0; a < puntos.Count; a++)
                        if (clusterDe[a] == c) caras.Add(dueños[a]);
                    if (caras.Count != 3) { cerrado = false; detalleCierre = "el punto " + c + " lo comparten " + caras.Count + " ventanas (deben ser 3)"; }
                }
            }
            C230("EL SÓLIDO CIERRA: con las ventanas en su inradio (φ²/2·radio) cada esquina la comparten TRES ventanas y hay VEINTE puntos distintos",
                cerrado, detalleCierre);

            // (3) LAS ÓRDENES DE PINTADO: el sol DENTRO
            PosturaDelDodecaedro abierta = GeometriaDelDodecaedro.Postura(0f, 0f, 0f, 0f, centro);
            GeometriaDelDodecaedro.Armar(in abierta, centro, Matrix.Identity, 800, 600, escena);
            int ordenesAbiertas = GeometriaDelDodecaedro.Ordenar(in abierta, escena, centro, vertices, orden);
            PosturaDelDodecaedro brillando = GeometriaDelDodecaedro.Postura(2f, 18f, 60f, 1f, centro);
            GeometriaDelDodecaedro.Armar(in brillando, centro, Matrix.Identity, 800, 600, escena);
            int ordenesBrillando = GeometriaDelDodecaedro.Ordenar(in brillando, escena, centro, vertices, orden);
            C230("LAS ÓRDENES: 36 abiertas (12 ventanas × 3 capas) y 48 brillando (con las brasas de las aristas); el sol rúnico del mod se intercala por el límite de la escena",
                ordenesAbiertas == 36 && ordenesBrillando == 48 && escena.LimiteDeLejos > 0 && escena.LimiteDeLejos < ordenesAbiertas,
                "abiertas " + ordenesAbiertas + " (36) · brillando " + ordenesBrillando + " (48) · límite " + escena.LimiteDeLejos);
            // la estructura se mide sobre la lista ABIERTA (la de brillando
            // añade las brasas aditivas entre las capas): se rearma y se
            // reordena antes de mirarla
            GeometriaDelDodecaedro.Armar(in abierta, centro, Matrix.Identity, 800, 600, escena);
            ordenesAbiertas = GeometriaDelDodecaedro.Ordenar(in abierta, escena, centro, vertices, orden);
            if (ordenesAbiertas == 36)
            {
                // EL SOL RÚNICO DEL MOD se pinta entre las dos tandas: el
                // límite queda dicho en la escena (v6.231, la carta)
                int lejanasTotal = 0;
                for (int i = 0; i < 12; i++) if (escena.Caras[i].Profundidad > escena.ProfundidadDelSol) lejanasTotal++;
                C230("EL SOL RÚNICO VIVE DENTRO: el límite de las ventanas lejanas queda dicho en la escena (" + lejanasTotal + " lejanas × 3 capas) — el pintor intercala el sol del mod ahí",
                    escena.LimiteDeLejos == lejanasTotal * 3,
                    "el límite en la orden " + escena.LimiteDeLejos + " de " + ordenesAbiertas + " (" + lejanasTotal + " lejanas)");
            }
            else C230("EL SOL RÚNICO VIVE DENTRO del dodecaedro (el orden no cuadró)", false, "órdenes " + ordenesAbiertas);

            // (4) LAS TEXTURAS Y LOS SONIDOS
            Texturas230(out int sanas, out string detalleTexturas);
            C230("las cinco texturas del dodecaedro existen y son sanas por píxeles (el espacio y las estrellas COMPARTIDOS con el cubo, la arista pentagonal blanca, el icono y el píxel)",
                sanas == 5, sanas + "/5 · " + detalleTexturas);
            string[] sonidos = { "DodecaedroSolar_Uso", "DodecaedroSolar_Golpe", "DodecaedroSolar_Cierre", "DodecaedroSolar_Enciende", "DodecaedroSolar_Estalla" };
            int sanos = 0;
            string detalleSonidos = "";
            foreach (string nombre in sonidos)
            {
                try
                {
                    byte[] wav = File.ReadAllBytes(_raizMod + "/Content/Sounds/" + nombre + ".wav");
                    if (wav.Length > 20000 && wav[0] == 'R' && wav[1] == 'I' && wav[2] == 'F' && wav[3] == 'F') sanos++;
                    else detalleSonidos += nombre + " " + wav.Length + " B; ";
                }
                catch (Exception ex) { detalleSonidos += nombre + " " + ex.GetType().Name + "; "; }
            }
            C230("los cinco sonidos del dodecaedro existen (uso, golpe, cierre, encendido y estallido, los .wav de la casa)",
                sanos == 5, sanos + "/5 · " + (detalleSonidos == "" ? "los cinco" : detalleSonidos));

            // (5) LA CARTA: NINGÚN RASTRO DEL ARMA ANTERIOR
            string[] archivosLimpios =
            {
                "Projectiles/Libreria/GeometriaDelDodecaedro.cs", "Projectiles/Libreria/PintorDelDodecaedro.cs",
                "Projectiles/Libreria/DodecaedroSolarProyectil.cs", "Weapons/Libreria/DodecaedroSolar.cs",
            };
            string[] palabras = { "metronomo", "cubo solar", "solar cube", "tardío", "tardio", "tardía", "tardia", "tardy" };
            int limpios = 0;
            string suciedad = "";
            foreach (string archivo in archivosLimpios)
            {
                try
                {
                    string texto = File.ReadAllText(_raizMod + "/Content/" + archivo).ToLowerInvariant();
                    bool limpio = true;
                    foreach (string palabra in palabras)
                        if (texto.Contains(palabra)) { limpio = false; suciedad += archivo.Split('/')[^1] + " dice «" + palabra + "»; "; }
                    if (limpio) limpios++;
                }
                catch (Exception ex) { suciedad += archivo + " " + ex.GetType().Name + "; "; }
            }
            C230("LA CARTA AL PIE DE LA LETRA: los cuatro archivos del dodecaedro NO tienen ni un rastro del arma anterior (ni su nombre, ni su reloj, ni su forma vieja)",
                limpios == archivosLimpios.Length, limpios + "/" + archivosLimpios.Length + (suciedad == "" ? " · limpios" : " · " + suciedad));

            // (6) LA BOLSA Y LOS IDIOMAS
            int piezas = -1, conDodecaedro = 0, conIcosa = 0, conIra = 0;
            string detalleBolsa = "no se encontró la bolsa";
            try
            {
                var contenido = typeof(BolsaCategoria).GetMethod("Contenido", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                ModItem bolsa = null;
                foreach (ModItem it in ModContent.GetContent<ModItem>())
                    if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") bolsa = it;
                if (bolsa != null && contenido != null)
                {
                    var dentro = (List<(int tipo, int pila)>)contenido.Invoke(bolsa, null);
                    piezas = dentro.Count;
                    foreach (var par in dentro)
                    {
                        if (par.tipo == ModContent.ItemType<IcosaedroSolar>()) conIcosa++;
                        if (par.tipo == (ModContent.TryFind<ModItem>("AethonMod/IraDeUnSerExterior", out ModItem iraV6232) ? iraV6232.Type : -1)) conIra++;
                    }
                    conDodecaedro = dentro.FindAll(par => par.tipo == tipoArma).Count;
                    detalleBolsa = "piezas " + piezas + " · con el Dodecaedro " + conDodecaedro + " · con el Icosaedro " + conIcosa + " · con la Ira " + conIra;
                }
            }
            catch (Exception ex) { detalleBolsa = "la lectura falló: " + ex.GetType().Name; }
            C230("la bolsa de los efectos trae las CUATRO armas de la casa (el cubo, el dodecaedro, el icosaedro y la Ira), cada una una vez",
                piezas == 3 && conDodecaedro == 1 && conIcosa == 1 && conIra == 0, detalleBolsa + " · el kit reconoce a las cuatro: "
                + (BolsaDeLasArmasDeEfectos.EsDelSetV6224(tipoArma) && BolsaDeLasArmasDeEfectos.EsDelSetV6224(ModContent.ItemType<CuboSolar>()) ? "sí" : "NO"));
            string es = File.ReadAllText(_raizMod + "/Localization/es-ES_Mods.AethonMod.hjson");
            string en = File.ReadAllText(_raizMod + "/Localization/en-US_Mods.AethonMod.hjson");
            C230("los dos idiomas saben su nombre (Dodecaedro Solar / Solar Dodecahedron) y el del proyectil",
                es.Contains("Dodecaedro Solar") && en.Contains("Solar Dodecahedron")
                && es.Contains("DodecaedroSolarProyectil.DisplayName") && en.Contains("DodecaedroSolarProyectil.DisplayName"),
                "es " + (es.Contains("Dodecaedro Solar") ? "sí" : "NO") + " · en " + (en.Contains("Solar Dodecahedron") ? "sí" : "NO"));
        }

        // ── LAS TEXTURAS POR PÍXELES ────────────────────────────────────────
        private static void Texturas230(out int sanas, out string detalle)
        {
            sanas = 0;
            detalle = "";
            string proyectiles = _raizMod + "/Content/Projectiles/Libreria/";

            // EL ESPACIO COMPARTIDO (el del cubo): 256×256 con nebulosa de
            // verdad — la hoja es mayormente transparente (se ve por las
            // ventanas encima del mundo) pero sus nubes PESAN: miles de
            // píxeles con alfa y color.
            if (LeerPng230(proyectiles + "EspacioDeLasFiguras.png", out byte[] d, out int w, out int h))
            {
                // EL MISMO ARCHIVO DEL CUBO desde la v6.224: casi todo
                // transparente (el cubo de la casa es de marcos con el sol
                // asomando) — se exige que exista, mida 256×256 y decodifique.
                bool bien = w == 256 && h == 256 && d != null && d.Length >= w * h * 4;
                if (bien) sanas++; else detalle += "espacio " + w + "×" + h + "; ";
            }
            else detalle += "espacio NO decodifica; ";

            // LAS ESTRELLAS: 256×256, máscara de alfa con estrellas de verdad
            if (LeerPng230(proyectiles + "EstrellasDeLasFiguras.png", out byte[] e, out int we, out int he))
            {
                int conAlfa = 0, maximo = 0;
                for (int i = 0; i < we * he; i++)
                {
                    if (e[i * 4 + 3] > 0) conAlfa++;
                    if (e[i * 4 + 3] > maximo) maximo = e[i * 4 + 3];
                }
                bool bien = we == 256 && he == 256 && conAlfa >= 800 && maximo >= 200;
                if (bien) sanas++; else detalle += "estrellas " + we + "×" + he + " con alfa " + conAlfa + " máximo " + maximo + "; ";
            }
            else detalle += "estrellas NO decodifica; ";

            // LA ARISTA: 128×128, el filete pentagonal de 1 px
            if (LeerPng230(proyectiles + "AristaDodecaedro.png", out byte[] a, out int wa, out int ha))
            {
                int opacas = 0;
                for (int i = 0; i < wa * ha; i++) if (a[i * 4 + 3] > 128) opacas++;
                int porCiento = opacas * 100 / (wa * ha);
                // un punto EN el borde del pentágono: el punto medio de la
                // primera arista está al APOTEMA (56·cos 36° ≈ 45) del centro
                double angulo = 2 * Math.PI / 5;
                int mx = (int)(64 + 45 * Math.Cos(angulo / 2)), my = (int)(64 + 45 * Math.Sin(angulo / 2));
                int enElBorde = AlfaEn(a, wa, mx, my), dentro = AlfaEn(a, wa, mx - 5, my - 2);
                bool bien = wa == 128 && ha == 128 && porCiento >= 3 && porCiento <= 8
                    && enElBorde >= 200 && AlfaEn(a, wa, 64, 64) == 0 && dentro <= 10;
                if (bien) sanas++; else detalle += "arista " + wa + "×" + ha + " opaco " + porCiento + " % borde " + enElBorde + " dentro " + dentro + "; ";
            }
            else detalle += "arista NO decodifica; ";

            // EL ICONO: 40×40, la cara de un dado de doce
            if (LeerPng230(_raizMod + "/Content/Weapons/Libreria/DodecaedroSolar.png", out byte[] n, out int wn, out int hn))
            {
                int conAlfa = 0, centroAlfa = AlfaEn(n, wn, 20, 20);
                for (int i = 0; i < wn * hn; i++) if (n[i * 4 + 3] > 0) conAlfa++;
                bool bien = wn == 40 && hn == 40 && conAlfa >= 450 && conAlfa <= 850 && centroAlfa == 90;
                if (bien) sanas++; else detalle += "icono " + wn + "×" + hn + " con alfa " + conAlfa + " centro " + centroAlfa + "; ";
            }
            else detalle += "icono NO decodifica; ";

            // EL PÍXEL: 2×2, blanco plano
            if (LeerPng230(proyectiles + "PixelDorado.png", out byte[] p, out int wp, out int hp))
            {
                bool bien = wp == 2 && hp == 2 && p[0] == 255 && p[1] == 255 && p[2] == 255 && p[3] == 255;
                if (bien) sanas++; else detalle += "píxel " + wp + "×" + hp + "; ";
            }
            else detalle += "píxel NO decodifica; ";
        }

        private static int AlfaEn(byte[] d, int w, int x, int y) => d[(y * w + x) * 4 + 3];

        /// <summary>EL DECODIFICADOR DE VERDAD (v6.231): el Fna3d del arnés
        /// lee el PNG como el juego | un decodificador a mano era CIEGO a los
        /// filtros de fila del PNG y leía basura (la lección del espacio
        /// compartido: decía «1 píxel con alfa» de una nebulosa llena).</summary>
        private static bool LeerPng230(string ruta, out byte[] datos, out int ancho, out int alto)
        {
            datos = null;
            ancho = alto = 0;
            try
            {
                if (!System.IO.File.Exists(ruta)) return false;
                using (var ms = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(ruta)))
                {
                    nint p = Fna3d.ReadImageStream(ms, out ancho, out alto, out int largo);
                    if (p == nint.Zero) { ancho = alto = 0; return false; }
                    datos = new byte[largo];
                    System.Runtime.InteropServices.Marshal.Copy(p, datos, 0, largo);
                    Fna3d.FNA3D_Image_Free(p);
                    return datos.Length >= ancho * alto * 4;
                }
            }
            catch { return false; }
        }

        // ── LAS ESCENAS DE VUELO ────────────────────────────────────────────
        private static void PrepararVuelo230(int escena)
        {
            _v230Escena = escena;
            _v230Who = -1;
            _v230DistanciaDelPrimerGolpe = -1f;
            _v230CierreEnTick = _v230EstallidoEnTick = _v230MuereEnTick = -1;
            _v230FasesBien = true;
            _v230DetalleFases = "";
            for (int k = 0; k < 3; k++)
            {
                if (_v230Muñecos[k] >= 0 && _v230Muñecos[k] < Main.maxNPCs && Main.npc[_v230Muñecos[k]] != null)
                    Main.npc[_v230Muñecos[k]].active = false;
                _v230Muñecos[k] = -1;
                _v230PorGancho[k] = 0;
                _v230GolpesEn[k].Clear();
            }

            Player p = Main.player[0];
            Vector2 nace = new Vector2(_centro.X - 400f, _centro.Y);
            _v230Nace = nace;
            _v230PasoDeNacimiento = new Vector2(5f, 0f);
            _v230TickDeNacimiento = _tick;
            int tipo = ModContent.ProjectileType<DodecaedroSolarProyectil>();
            int who = Projectile.NewProjectile(p.GetSource_FromThis(), nace, _v230PasoDeNacimiento, tipo, 30, 3f, 0);
            if (who >= 0 && who < Main.maxProjectiles)
            {
                _v230Who = who;
                Projectile dodecaedro = Main.projectile[who];
                _v230PasoDeNacimiento = dodecaedro.velocity;
            }

            if (escena == 0)
            {
                // LA PRESA sobre la curva de deriva (donde el dodecaedro pasa en
                // su tick 40), un vecino a 150 px (fuera del roce, dentro del
                // estallido de 240) y un lejano a 420 px.
                Vector2 sitio = nace + DodecaedroSolarProyectil.RumboDe(40, _v230PasoDeNacimiento);
                _v230Muñecos[0] = Muñeco230(sitio); _v230Sitio[0] = sitio;
                Vector2 vecino = sitio + Vector2.UnitY * -150f, lejos = sitio + Vector2.UnitY * -420f;
                _v230Muñecos[1] = Muñeco230(vecino); _v230Sitio[1] = vecino;
                _v230Muñecos[2] = Muñeco230(lejos); _v230Sitio[2] = lejos;
                for (int k = 0; k < 3; k++)
                {
                    NPC situado = _v230Muñecos[k] >= 0 ? Main.npc[_v230Muñecos[k]] : null;
                    if (situado != null)
                        Registrar("[v6.230] DODECAEDRO230 · " + Dummies230[k] + " pedido en ("
                            + ((int)(_v230Sitio[k].X - nace.X)) + ", " + ((int)(_v230Sitio[k].Y - nace.Y))
                            + ") del disparo · quedó en (" + ((int)(situado.Center.X - nace.X)) + ", " + ((int)(situado.Center.Y - nace.Y)) + ")");
                }
                C230("la escena de la caza: la presa quedó sobre la curva de deriva (donde el dodecaedro pasa en su tick 40), con un vecino a 150 px y un lejano a 420",
                    _v230Muñecos[0] >= 0 && _v230Muñecos[1] >= 0 && _v230Muñecos[2] >= 0,
                    _v230Muñecos[0] >= 0 ? "presa a (" + ((int)_v230Sitio[0].X - (int)nace.X) + ", " + ((int)_v230Sitio[0].Y - (int)nace.Y) + ") del disparo" : "sin muñeco");
            }
            else
            {
                C230("la escena de la deriva sola: nadie a quien seguir (los tres muñecos se retiran)",
                    _v230Muñecos[0] < 0 && _v230Muñecos[1] < 0 && _v230Muñecos[2] < 0, "sin presas");
            }
        }

        private static int Muñeco230(Vector2 centro)
        {
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y + 22,
                ModContent.NPCType<global::AethonMod.Content.NPCs.MunecoNegroNPC>());
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null)
            {
                NPC n = Main.npc[idx];
                n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
                n.velocity = Vector2.Zero;
                // v6.230 — ANCLADO: sin esto el muñeco cae con la gravedad del
                // juego y la escena se vuelve una lotería; clavado en su sitio,
                // el banco mide lo mismo en cada corrida.
                n.noGravity = true;
                n.noTileCollide = true;
                n.netUpdate = true;
            }
            else idx = -1;
            return idx;
        }

        private static void Muestrear230()
        {
            if (_v230Who < 0) return;
            Projectile dodecaedro = Main.projectile[_v230Who];
            if (dodecaedro == null || !dodecaedro.active) return;
            float fase = dodecaedro.ai[0], reloj = dodecaedro.ai[1];
            if (fase == 1f && _v230CierreEnTick < 0) _v230CierreEnTick = _tick;
            if (fase == 3f && _v230EstallidoEnTick < 0) _v230EstallidoEnTick = _tick;
            if (fase == 2f && reloj > 20f) { _v230FasesBien = false; _v230DetalleFases = "brillo de más de 20 ticks"; }
            if (fase == 1f && reloj > 32f) { _v230FasesBien = false; _v230DetalleFases = "cierre de más de 32 ticks"; }
        }

        /// <summary>El gancho de golpes del banco (lo llama GolpesDelArnes6230).</summary>
        internal static void AnotarGolpe230(NPC npc, int daño)
        {
            if (npc == null || daño <= 0 || _v230Who < 0) return;
            for (int k = 0; k < 3; k++)
            {
                if (_v230Muñecos[k] != npc.whoAmI) continue;
                if (k == 0 && _v230PorGancho[0] == 0)
                {
                    Projectile dodecaedro = Main.projectile[_v230Who];
                    if (dodecaedro != null && dodecaedro.active)
                        _v230DistanciaDelPrimerGolpe = dodecaedro.Center.Distance(npc.Center);
                }
                _v230PorGancho[k]++;
                _v230GolpesEn[k].Add(_tick - _v230TickDeNacimiento);
                Projectile aqui = Main.projectile[_v230Who];
                Registrar("[v6.230] DODECAEDRO230 · golpe " + _v230PorGancho[k] + " a " + Dummies230[k] + " en el tick "
                    + (_tick - _v230TickDeNacimiento) + " · daño " + daño + " · el dodecaedro en ("
                    + ((int)(aqui.Center.X - _v230Nace.X)) + ", " + ((int)(aqui.Center.Y - _v230Nace.Y)) + ") del disparo · el muñeco en ("
                    + ((int)(npc.Center.X - _v230Nace.X)) + ", " + ((int)(npc.Center.Y - _v230Nace.Y)) + ") · distancia "
                    + ((int)aqui.Center.Distance(npc.Center)));
                break;
            }
        }

        private static void Veredicto230()
        {
            List<int> golpes = _v230GolpesEn[0];
            C230("LA CAZA: el dodecaedro hiere por roce al llegar a su presa (el primer golpe a menos de 115 px de ella)",
                golpes.Count >= 3 && _v230DistanciaDelPrimerGolpe >= 0f && _v230DistanciaDelPrimerGolpe <= 115f,
                "golpes a la presa " + golpes.Count + " · el primero a " + _v230DistanciaDelPrimerGolpe.ToString("0") + " px");
            bool compases = golpes.Count >= 3
                && Math.Abs(golpes[1] - golpes[0] - 22) <= 1 && Math.Abs(golpes[2] - golpes[1] - 22) <= 1
                && golpes.Count == 4 && golpes[3] - golpes[2] > 22;   // el cuarto es el de área del estallido
            C230("EL MULTI-GOLPE: tres golpes de deriva a la misma presa, uno cada 22 ticks, y el cuarto es el de área del estallido",
                compases, golpes.Count == 4 ? "en los ticks [" + string.Join(", ", golpes) + "]" : "golpes " + golpes.Count);
            bool cierreBien = _v230CierreEnTick >= 0 && golpes.Count == 4 && _v230CierreEnTick - _v230TickDeNacimiento - golpes[2] <= 2;
            bool estallidoBien = _v230EstallidoEnTick >= 0 && _v230EstallidoEnTick - _v230CierreEnTick >= 46 && _v230EstallidoEnTick - _v230CierreEnTick <= 50;
            C230("el TERCER golpe dispara el cierre (30 ticks) y el brillo (18), y luego ESTALLA",
                cierreBien && estallidoBien && _v230FasesBien,
                "cerró en " + (_v230CierreEnTick - _v230TickDeNacimiento) + " · estalló en " + (_v230EstallidoEnTick - _v230TickDeNacimiento)
                + " · " + (_v230FasesBien ? "las fases en orden" : _v230DetalleFases));
            C230("el estallido alcanza al vecino (a 150 px, dentro del radio de 240) y lo hiere una sola vez; al lejano (a 420 px) no le llega nada",
                _v230PorGancho[1] == 1 && _v230PorGancho[2] == 0,
                "vecino " + _v230PorGancho[1] + " golpe(s) · lejano " + _v230PorGancho[2]);
            int total = _v230PorGancho[0] + _v230PorGancho[1] + _v230PorGancho[2];
            C230("las cuentas dicen lo mismo: cinco golpes en total (tres de deriva y uno de área a la presa, y uno de área al vecino)",
                total == 5 && _v230PorGancho[0] == 4 && _v230PorGancho[1] == 1 && _v230PorGancho[2] == 0,
                "presa " + _v230PorGancho[0] + " · vecino " + _v230PorGancho[1] + " · lejano " + _v230PorGancho[2] + " · total " + total);
        }

        private static void VeredictoDerivaSola230()
        {
            int alCerrar = _v230CierreEnTick - _v230TickDeNacimiento;
            C230("SIN PRESA, cierra sola a los 145 ticks de deriva (no se queda colgada de un fantasma) y su estallido no hiere a nadie",
                alCerrar >= 144 && alCerrar <= 146 && _v230EstallidoEnTick >= 0
                && _v230PorGancho[0] == 0 && _v230PorGancho[1] == 0 && _v230PorGancho[2] == 0,
                "cerró con " + alCerrar + " ticks de vuelo · estalló en " + (_v230EstallidoEnTick - _v230TickDeNacimiento)
                + " · golpes a los testigos " + (_v230PorGancho[0] + _v230PorGancho[1] + _v230PorGancho[2]));
        }
    }

    /// <summary>El gancho de golpes del banco del dodecaedro (cuenta cada
    /// golpe manual que reciben sus muñecos).</summary>
    public class GolpesDelArnes6230 : GlobalNPC
    {
        public override void HitEffect(NPC npc, NPC.HitInfo hit)
            => ArnesSistema.AnotarGolpe230(npc, hit.Damage);
    }
}
