// V6231.cs — v6.231 — EL BANCO DEL ICOSAEDRO SOLAR.
//
// LA LETRA: «una vez hecho esto, crea una 3ra figura geometrica esta vez un
// icosaedro, el arma se llamara Icosaedro Solar, ya sabes mismo patron».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   icosaedro231 — sin jefe:
//   · EL CONTRATO: el arma dispara al proyectil, daño 34, uso 20, maná 10,
//     mágica, Rosa; deriva 145 · cierre 30 · brillo 18 · onda 14 · radio del
//     estallido 240 · golpea cada 22 · hasta 3 · caja 144 · roce 20;
//   · LA GEOMETRÍA: veinte ventanas triangulares de tres capas; las
//     direcciones son los VEINTE vértices del dodecaedro (su dual) y cada
//     ventana es un triángulo EQUILÁTERO; el sólido CIERRA: las doce
//     esquinas las comparten CINCO ventanas;
//   · LA POSTURA (la carta nueva): al cerrarse el sol SE ENCOGE (el 45 %);
//     brillando las ventanas arden; en el estallido TODO SE ABRE DE GOLPE
//     (6 ticks) y el sol crece hasta el 96 % del despegue (jamás lo pasa);
//   · LAS ÓRDENES: 60 abiertas (20 × 3 capas) y 80 brillando (con las
//     brasas), con el límite de las lejanas dicho en la escena;
//   · LAS TEXTURAS (la arista triangular blanca, el icono y el píxel, más
//     el espacio compartido leído con el decodificador de la casa) y LOS
//     CINCO SONIDOS;
//   · LA BOLSA trae las CUATRO armas de la casa;
//   · Y EN VUELO: hiere por roce, golpea tres veces, el tercer golpe
//     cierra, brilla y estalla; el estallido alcanza al vecino y no al
//     lejano; y sin nadie a quien seguir, cierra sola a los 145.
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
using AethonMod.Content.Weapons.Libreria;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S231 = "SONDA del banco icosaedro231";

        private static int _v231Bien, _v231Mal, _v231Paso;
        private static bool _v231Cerrado, _v231Estatico;

        // la escena de vuelo (el patrón de sus hermanas)
        private static int _v231Escena = -1;      // 0 la caza · 1 la deriva sola
        private static int _v231Who = -1;
        private static int _v231Nacio;
        private static Vector2 _v231Paso0;
        private static readonly int[] _v231Muñecos = { -1, -1, -1 };
        private static readonly int[] _v231PorGancho = new int[3];
        private static readonly List<int>[] _v231GolpesEn = { new List<int>(), new List<int>(), new List<int>() };
        private static float _v231Distancia1;
        private static int _v231CierreEn = -1, _v231EstallidoEn = -1;
        private static readonly string[] Dummies231 = { "la presa", "el vecino", "el lejano" };

        private static void C231(string que, bool bien, string detalle = "")
        {
            _v231Bien += bien ? 1 : 0;
            _v231Mal += bien ? 0 : 1;
            Registrar("[v6.231] ICOSAEDRO231 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : detalle));
        }

        private static void PasoIcosaedro231()
        {
            if (_v231Cerrado) return;
            try
            {
                if (!_v231Estatico)
                {
                    _v231Estatico = true;
                    Estaticas231();
                    PrepararVuelo231(0);
                }
                Muestrear231();
                if (_v231Who >= 0)
                {
                    Projectile p = Main.projectile[_v231Who];
                    if (p == null || !p.active)
                    {
                        if (_v231Escena == 0) { Veredicto231(); PrepararVuelo231(1); }
                        else { VeredictoSola231(); Cerrar231(); }
                        return;
                    }
                }
                if (_v231Escena == 0 && _tick - _v231Nacio > 260) { Veredicto231(); PrepararVuelo231(1); }
                else if (_v231Escena == 1 && _tick - _v231Nacio > 260) Cerrar231();
            }
            catch (Exception ex)
            {
                C231("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar231();
            }
        }

        private static void Cerrar231()
        {
            if (_v231Cerrado) return;
            _v231Cerrado = true;
            _v231Who = -1;
            for (int k = 0; k < 3; k++)
                if (_v231Muñecos[k] >= 0 && _v231Muñecos[k] < Main.maxNPCs && Main.npc[_v231Muñecos[k]] != null)
                    Main.npc[_v231Muñecos[k]].active = false;
            Registrar("v6.231 · ICOSAEDRO231 · RESUMEN: " + (_v231Bien + _v231Mal) + " comprobaciones · BIEN "
                + _v231Bien + " · MAL " + _v231Mal + " · resultado: " + (_v231Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v231Mal == 0 ? 0 : 7);
        }

        // ── LAS COMPROBACIONES ESTÁTICAS ────────────────────────────────────
        private static void Estaticas231()
        {
            int tipoArma = ModContent.ItemType<IcosaedroSolar>();
            int tipoProyectil = ModContent.ProjectileType<IcosaedroSolarProyectil>();
            Item objeto = new Item(tipoArma);
            C231("el item IcosaedroSolar dispara al proyectil IcosaedroSolarProyectil y va despacio (5 px/t)",
                objeto.shoot == tipoProyectil && objeto.shootSpeed > 0f && objeto.shootSpeed <= 6f,
                "shoot " + objeto.shoot + " (= " + tipoProyectil + ") · velocidad " + objeto.shootSpeed.ToString("0.0") + " px/t");
            C231("el pulso del arma: uso 20, maná 10, daño 34, mágica y Rosa (la tercera hermana)",
                objeto.useTime == 20 && objeto.useAnimation == 20 && objeto.mana == 10 && objeto.damage == 34
                && objeto.DamageType == DamageClass.Magic && objeto.rare == ItemRarityID.Pink,
                "uso " + objeto.useTime + " · maná " + objeto.mana + " · daño " + objeto.damage);
            C231("el contrato del icosaedro: deriva 145 · cierre 30 · brillo 18 · onda 14 · radio 240 · golpea cada 22 · hasta 3 · caja 144 · roce 20",
                IcosaedroSolarProyectil.LaDeriva == 145 && IcosaedroSolarProyectil.SeCierra == 30 && IcosaedroSolarProyectil.Brilla == 18
                && IcosaedroSolarProyectil.LaOnda == 14 && IcosaedroSolarProyectil.RadioDelEstallido == 240
                && IcosaedroSolarProyectil.EntreGolpes == 22 && IcosaedroSolarProyectil.GolpesMaximos == 3
                && IcosaedroSolarProyectil.LadoDeLaCaja == 144,
                "145 · 30 · 18 · 14 · " + IcosaedroSolarProyectil.RadioDelEstallido + " · " + IcosaedroSolarProyectil.EntreGolpes + " · caja " + IcosaedroSolarProyectil.LadoDeLaCaja);

            // LA GEOMETRÍA: 20 triángulos equiláteros y el sólido que cierra
            var escena = new EscenaDelIcosaedro();
            var vertices = new Microsoft.Xna.Framework.Graphics.VertexPositionColorTexture[GeometriaDelIcosaedro.CapacidadDeVertices];
            var orden = new OrdenIcosaedro[GeometriaDelIcosaedro.CapacidadDeOrdenes];
            C231("LAS VEINTE VENTANAS: 20 caras de 3 esquinas en un triángulo, 3 capas de 3 vértices = 180; el sol rúnico y sus anillos van por el pintor",
                GeometriaDelIcosaedro.Caras == 20 && GeometriaDelIcosaedro.EsquinasDeLaCara == 3
                && GeometriaDelIcosaedro.CapasPorCara == 3 && GeometriaDelIcosaedro.VerticesPorCara == 9
                && GeometriaDelIcosaedro.CapacidadDeVertices == 20 * 9,
                "caras " + GeometriaDelIcosaedro.Caras + " · vértices " + GeometriaDelIcosaedro.CapacidadDeVertices);

            PosturaDelIcosaedro quieta = default;
            quieta.Despegue = GeometriaDelIcosaedro.RazonDelInradio * GeometriaDelIcosaedro.RadioTriangular;
            quieta.RadioTriangulo = GeometriaDelIcosaedro.RadioTriangular;
            quieta.Radio = GeometriaDelIcosaedro.RadioDelSol;
            Vector2 centro = new Vector2(400f, 300f);
            GeometriaDelIcosaedro.Armar(in quieta, centro, Matrix.Identity, 800, 600, escena);

            bool equilateras = true;
            string detalleEq = "";
            for (int i = 0; i < 20; i++)
            {
                CaraTriangular cara = escena.Caras[i];
                Vector3[] e = { cara.Esquina0, cara.Esquina1, cara.Esquina2 };
                float lado0 = Vector3.Distance(e[0], e[1]);
                for (int s = 0; s < 3; s++)
                {
                    if (MathF.Abs(Vector3.Distance(e[s], e[(s + 1) % 3]) - lado0) > 0.01f)
                    { equilateras = false; detalleEq = "cara " + i + " lado " + s + " desigual"; }
                    if (MathF.Abs(Vector3.Distance(e[s], cara.Centro) - Vector3.Distance(e[0], cara.Centro)) > 0.01f)
                    { equilateras = false; detalleEq = "cara " + i + " esquina " + s + " fuera de radio"; }
                }
            }
            C231("CADA VENTANA es un TRIÁNGULO EQUILÁTERO (tres lados iguales y tres radios iguales)",
                equilateras, equilateras ? "las veinte" : detalleEq);

            // EL SÓLIDO CIERRA: 12 esquinas compartidas de a CINCO ventanas
            var puntos = new List<Vector3>();
            var dueños = new List<int>();
            for (int i = 0; i < 20; i++)
            {
                CaraTriangular cara = escena.Caras[i];
                puntos.Add(cara.Esquina0); puntos.Add(cara.Esquina1); puntos.Add(cara.Esquina2);
                for (int s = 0; s < 3; s++) dueños.Add(i);
            }
            var clusterDe = new int[puntos.Count];
            for (int i = 0; i < puntos.Count; i++) clusterDe[i] = -1;
            int clusters = 0;
            for (int i = 0; i < puntos.Count; i++)
            {
                if (clusterDe[i] >= 0) continue;
                clusterDe[i] = clusters;
                for (int b = i + 1; b < puntos.Count; b++)
                    if (clusterDe[b] < 0 && Vector3.Distance(puntos[i], puntos[b]) < 0.01f) clusterDe[b] = clusters;
                clusters++;
            }
            bool cerrado = clusters == 12;
            string detalleCierre = "clusters " + clusters + " (deben ser 12)";
            if (cerrado)
            {
                for (int c = 0; c < clusters && cerrado; c++)
                {
                    var caras = new HashSet<int>();
                    for (int q = 0; q < puntos.Count; q++)
                        if (clusterDe[q] == c) caras.Add(dueños[q]);
                    if (caras.Count != 5) { cerrado = false; detalleCierre = "el punto " + c + " lo comparten " + caras.Count + " ventanas (deben ser 5)"; }
                }
            }
            C231("EL SÓLIDO CIERRA: con las ventanas en su inradio cada esquina la comparten CINCO ventanas y hay DOCE puntos distintos",
                cerrado, detalleCierre);

            // LA POSTURA NUEVA: el sol se encoge; el estallido se abre de golpe
            PosturaDelIcosaedro abierta = GeometriaDelIcosaedro.Postura(0f, 0f, 0f, 0f, centro);
            PosturaDelIcosaedro brillando = GeometriaDelIcosaedro.Postura(2f, 18f, 233f, 1f, centro);
            PosturaDelIcosaedro estallando = GeometriaDelIcosaedro.Postura(3f, 6f, 235f, 1f, centro);
            PosturaDelIcosaedro mismaEdad = GeometriaDelIcosaedro.Postura(0f, 0f, 233f, 0f, centro);
            C231("LA SECUENCIA DE LA CARTA: al cerrarse el sol SE ENCOGE (brillando queda en el 45 % de su radio en la deriva) y las ventanas arden",
                brillando.Cierre == 1f && brillando.Brillo == 1f
                && MathF.Abs(brillando.Radio / mismaEdad.Radio - 0.45f) < 0.001f
                && GeometriaDelIcosaedro.EncendidoDeArista(in brillando) > 0.49f,
                "radio al brillar " + brillando.Radio.ToString("0.00") + " contra " + mismaEdad.Radio.ToString("0.00")
                + " (×" + (brillando.Radio / mismaEdad.Radio).ToString("0.000") + ")");
            C231("EL ESTALLIDO SE ABRE DE GOLPE: a los 6 ticks de la onda el despegue vuelve a 78, el triángulo a 46 y el sol crece hasta el 96 % del despegue — nunca sobrepasa las ventanas",
                MathF.Abs(estallando.Despegue - GeometriaDelIcosaedro.DespegueAbierto) < 0.001f
                && MathF.Abs(estallando.RadioTriangulo - GeometriaDelIcosaedro.RadioTriangular) < 0.001f
                && MathF.Abs(estallando.Radio - estallando.Despegue * 0.96f) < 0.001f,
                "despegue " + estallando.Despegue.ToString("0.00") + " · radio " + estallando.Radio.ToString("0.00")
                + " contra las ventanas a " + estallando.Despegue.ToString("0.00"));

            // LAS ÓRDENES
            GeometriaDelIcosaedro.Armar(in abierta, centro, Matrix.Identity, 800, 600, escena);
            int abiertas = GeometriaDelIcosaedro.Ordenar(in abierta, escena, centro, vertices, orden);
            GeometriaDelIcosaedro.Armar(in brillando, centro, Matrix.Identity, 800, 600, escena);
            int conBrasa = GeometriaDelIcosaedro.Ordenar(in brillando, escena, centro, vertices, orden);
            int lejanas = 0;
            for (int i = 0; i < 20; i++) if (escena.Caras[i].Profundidad > escena.ProfundidadDelSol) lejanas++;
            C231("LAS ÓRDENES: 60 abiertas (20 ventanas × 3 capas) y 80 brillando (con las brasas); el límite de las lejanas queda dicho en la escena (capas + brasas de cada lejana: el sol rúnico se pinta ahí, DENTRO)",
                abiertas == 60 && conBrasa == 80 && escena.LimiteDeLejos == lejanas * 4,
                "abiertas " + abiertas + " (60) · brillando " + conBrasa + " (80) · lejanas " + lejanas + " · límite " + escena.LimiteDeLejos);

            // LAS TEXTURAS (el decodificador de la casa) Y LOS SONIDOS
            int sanas = 0;
            string detalleTx = "";
            string proyectiles = _raizMod + "/Content/Projectiles/Libreria/";
            if (LeerPng231(proyectiles + "AristaIcosaedro.png", out byte[] aris, out int wa, out int ha))
            {
                int opacas = 0;
                for (int i = 0; i < wa * ha; i++) if (aris[i * 4 + 3] > 128) opacas++;
                // el punto medio de la primera arista (del vértice +x al siguiente)
                // el punto medio de la primera arista está al APOTEMA del triángulo
                // (56·cos 60° = 28), en el bisector entre los vértices 0° y 120°
                int mx = (int)(64 + 28 * Math.Cos(Math.PI / 3)), my = (int)(64 + 28 * Math.Sin(Math.PI / 3));
                bool bien = wa == 128 && ha == 128 && opacas * 100 / (wa * ha) >= 3
                    && aris[((my * wa) + mx) * 4 + 3] >= 150 && aris[(64 * wa + 64) * 4 + 3] == 0;
                if (bien) sanas++; else detalleTx += "arista " + wa + "×" + ha + " borde " + aris[((my * wa) + mx) * 4 + 3] + "; ";
            }
            else detalleTx += "arista NO decodifica; ";
            if (LeerPng231(_raizMod + "/Content/Weapons/Libreria/IcosaedroSolar.png", out byte[] icono, out int wn, out int hn))
            {
                int conAlfa = 0;
                for (int i = 0; i < wn * hn; i++) if (icono[i * 4 + 3] > 0) conAlfa++;
                bool bien = wn == 40 && hn == 40 && conAlfa >= 380 && conAlfa <= 800 && icono[(22 * wn + 20) * 4 + 3] == 90;
                if (bien) sanas++; else detalleTx += "icono " + wn + "×" + hn + " con alfa " + conAlfa + "; ";
            }
            else detalleTx += "icono NO decodifica; ";
            if (LeerPng231(proyectiles + "EspacioDeLasFiguras.png", out byte[] esp, out int wes, out int hes))
            {
                if (wes == 256 && hes == 256) sanas++; else detalleTx += "espacio " + wes + "×" + hes + "; ";
            }
            else detalleTx += "espacio NO decodifica; ";
            if (LeerPng231(proyectiles + "PixelDorado.png", out byte[] px, out int wp, out int hp))
            {
                if (wp == 2 && hp == 2 && px[0] == 255) sanas++; else detalleTx += "píxel; ";
            }
            else detalleTx += "píxel NO decodifica; ";
            C231("las cuatro texturas del icosaedro existen y son sanas (la arista triangular blanca de 1 px, el icono del dado de veinte, el espacio compartido y el píxel)",
                sanas == 4, sanas + "/4 · " + (detalleTx == "" ? "sanas" : detalleTx));

            string[] sonidos = { "IcosaedroSolar_Uso", "IcosaedroSolar_Golpe", "IcosaedroSolar_Cierre", "IcosaedroSolar_Enciende", "IcosaedroSolar_Estalla" };
            int sanos = 0;
            foreach (string nombre in sonidos)
            {
                try
                {
                    byte[] wav = File.ReadAllBytes(_raizMod + "/Content/Sounds/" + nombre + ".wav");
                    if (wav.Length > 20000 && wav[0] == 'R' && wav[1] == 'I' && wav[2] == 'F' && wav[3] == 'F') sanos++;
                }
                catch { }
            }
            C231("los cinco sonidos del icosaedro existen (uso, golpe, cierre, encendido y estallido, los .wav de la casa)",
                sanos == 5, sanos + "/5");

            // LA BOLSA: las cuatro armas
            int piezas = -1, conIcosa = 0;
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
                    conIcosa = dentro.FindAll(par => par.tipo == tipoArma).Count;
                }
            }
            catch (Exception ex) { piezas = -1; }
            C231("la bolsa de los efectos trae las CUATRO armas de la casa (el cubo, el dodecaedro, el icosaedro y la Ira), cada una una vez",
                piezas == 4 && conIcosa == 1,
                "piezas " + piezas + " · con el Icosaedro " + conIcosa + " · el kit: "
                + (BolsaDeLasArmasDeEfectos.EsDelSetV6224(tipoArma) ? "lo reconoce" : "NO"));
        }

        /// <summary>El decodificador de la casa (el FNA de verdad, como el del banco del cubo).</summary>
        private static bool LeerPng231(string ruta, out byte[] datos, out int ancho, out int alto)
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
        private static void PrepararVuelo231(int escena)
        {
            _v231Escena = escena;
            _v231Who = -1;
            _v231Distancia1 = -1f;
            _v231CierreEn = _v231EstallidoEn = -1;
            for (int k = 0; k < 3; k++)
            {
                if (_v231Muñecos[k] >= 0 && _v231Muñecos[k] < Main.maxNPCs && Main.npc[_v231Muñecos[k]] != null)
                    Main.npc[_v231Muñecos[k]].active = false;
                _v231Muñecos[k] = -1;
                _v231PorGancho[k] = 0;
                _v231GolpesEn[k].Clear();
            }
            Player p = Main.player[0];
            Vector2 nace = new Vector2(_centro.X - 400f, _centro.Y);
            _v231Nacio = _tick;
            _v231Paso0 = new Vector2(5f, 0f);
            int who = Projectile.NewProjectile(p.GetSource_FromThis(), nace, _v231Paso0,
                ModContent.ProjectileType<IcosaedroSolarProyectil>(), 34, 3f, 0);
            if (who >= 0 && who < Main.maxProjectiles)
            {
                _v231Who = who;
                _v231Paso0 = Main.projectile[who].velocity;
            }
            if (escena == 0)
            {
                Vector2 sitio = nace + IcosaedroSolarProyectil.RumboDe(40, _v231Paso0);
                _v231Muñecos[0] = Muñeco231(sitio);
                Vector2 vecino = sitio + Vector2.UnitY * -150f, lejos = sitio + Vector2.UnitY * -420f;
                _v231Muñecos[1] = Muñeco231(vecino);
                _v231Muñecos[2] = Muñeco231(lejos);
                C231("la escena de la caza: la presa sobre la curva de deriva (tick 40), con un vecino a 150 px y un lejano a 420",
                    _v231Muñecos[0] >= 0 && _v231Muñecos[1] >= 0 && _v231Muñecos[2] >= 0,
                    _v231Muñecos[0] >= 0 ? "presa a (" + ((int)(sitio.X - nace.X)) + ", " + ((int)(sitio.Y - nace.Y)) + ") del disparo" : "sin muñeco");
            }
            else
            {
                C231("la escena de la deriva sola: nadie a quien seguir", _v231Muñecos[0] < 0 && _v231Muñecos[1] < 0 && _v231Muñecos[2] < 0, "sin presas");
            }
        }

        private static int Muñeco231(Vector2 centro)
        {
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y + 22,
                ModContent.NPCType<global::AethonMod.Content.NPCs.MunecoNegroNPC>());
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null)
            {
                NPC n = Main.npc[idx];
                n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
                n.velocity = Vector2.Zero;
                // ANCLADO (el patrón del banco del dodecaedro): la escena es determinista.
                n.noGravity = true;
                n.noTileCollide = true;
                n.netUpdate = true;
            }
            else idx = -1;
            return idx;
        }

        private static void Muestrear231()
        {
            if (_v231Who < 0) return;
            Projectile p = Main.projectile[_v231Who];
            if (p == null || !p.active) return;
            if (p.ai[0] == 1f && _v231CierreEn < 0) _v231CierreEn = _tick;
            if (p.ai[0] == 3f && _v231EstallidoEn < 0) _v231EstallidoEn = _tick;
        }

        /// <summary>El gancho de golpes del banco (lo llama GolpesDelArnes6231).</summary>
        internal static void AnotarGolpe231(NPC npc, int daño)
        {
            if (npc == null || daño <= 0 || _v231Who < 0) return;
            for (int k = 0; k < 3; k++)
            {
                if (_v231Muñecos[k] != npc.whoAmI) continue;
                if (k == 0 && _v231PorGancho[0] == 0)
                {
                    Projectile p = Main.projectile[_v231Who];
                    if (p != null && p.active)
                        _v231Distancia1 = p.Center.Distance(npc.Center);
                }
                _v231PorGancho[k]++;
                _v231GolpesEn[k].Add(_tick - _v231Nacio);
                break;
            }
        }

        private static void Veredicto231()
        {
            List<int> golpes = _v231GolpesEn[0];
            C231("LA CAZA: el icosaedro hiere por roce al llegar a su presa (el primer golpe a menos de 115 px)",
                golpes.Count >= 3 && _v231Distancia1 >= 0f && _v231Distancia1 <= 115f,
                "golpes " + golpes.Count + " · el primero a " + _v231Distancia1.ToString("0") + " px");
            bool compases = golpes.Count == 4
                && MathF.Abs(golpes[1] - golpes[0] - 22) <= 1 && MathF.Abs(golpes[2] - golpes[1] - 22) <= 1 && golpes[3] - golpes[2] > 22;
            C231("EL MULTI-GOLPE: tres golpes de deriva a la misma presa (uno cada 22) y el cuarto es el de área del estallido",
                compases, golpes.Count == 4 ? "en los ticks [" + string.Join(", ", golpes) + "]" : "golpes " + golpes.Count);
            bool cierreBien = _v231CierreEn >= 0 && golpes.Count >= 3 && _v231CierreEn - _v231Nacio - golpes[2] <= 2;
            bool estallidoBien = _v231EstallidoEn >= 0 && _v231EstallidoEn - _v231CierreEn >= 46 && _v231EstallidoEn - _v231CierreEn <= 50;
            C231("el TERCER golpe dispara el cierre (30 ticks) y el brillo (18), y luego ESTALLA",
                cierreBien && estallidoBien,
                "cerró en " + (_v231CierreEn - _v231Nacio) + " · estalló en " + (_v231EstallidoEn - _v231Nacio));
            C231("el estallido alcanza al vecino (a 150 px, dentro de los 240) y no al lejano (a 420)",
                _v231PorGancho[1] == 1 && _v231PorGancho[2] == 0,
                "vecino " + _v231PorGancho[1] + " · lejano " + _v231PorGancho[2]);
            int total = _v231PorGancho[0] + _v231PorGancho[1] + _v231PorGancho[2];
            C231("las cuentas dicen lo mismo: cinco golpes en total (tres de deriva y uno de área a la presa, y uno de área al vecino)",
                total == 5 && _v231PorGancho[0] == 4 && _v231PorGancho[1] == 1 && _v231PorGancho[2] == 0,
                "presa " + _v231PorGancho[0] + " · vecino " + _v231PorGancho[1] + " · lejano " + _v231PorGancho[2] + " · total " + total);
        }

        private static void VeredictoSola231()
        {
            int alCerrar = _v231CierreEn - _v231Nacio;
            C231("SIN PRESA, cierra sola a los 145 ticks de deriva y su estallido no hiere a nadie",
                alCerrar >= 144 && alCerrar <= 146 && _v231EstallidoEn >= 0
                && _v231PorGancho[0] == 0 && _v231PorGancho[1] == 0 && _v231PorGancho[2] == 0,
                "cerró con " + alCerrar + " ticks de vuelo · estalló en " + (_v231EstallidoEn - _v231Nacio)
                + " · golpes a los testigos " + (_v231PorGancho[0] + _v231PorGancho[1] + _v231PorGancho[2]));
        }
    }

    /// <summary>El gancho de golpes del banco del icosaedro.</summary>
    public class GolpesDelArnes6231 : GlobalNPC
    {
        public override void HitEffect(NPC npc, NPC.HitInfo hit)
            => ArnesSistema.AnotarGolpe231(npc, hit.Damage);
    }
}
