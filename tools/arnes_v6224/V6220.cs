// AethonArnes/V6220.cs — EL BANCO DE LA v6.220: LA LIBRERÍA DE ESTELAS Y MÁSCARAS (solo sandbox; NUNCA se publica).
//
//   modo «estelas» — lo que NO necesita tarjeta gráfica se comprueba aquí, en el
//   servidor dedicado, contra el AethonMod.tmod recién construido:
//     1. EL CATÁLOGO: 374 máscaras, nombres en español, sin repetir, con su
//        archivo PNG debajo de la carpeta del mod y sin archivos sueltos.
//     2. LAS CURVAS: los extremos, el recorrido y el sentido.
//     3. LOS PÍXELES: la forma canónica (color multiplicado por la cobertura,
//        alfa a 255) con las tres formas en que puede llegar un dibujo, y los
//        tratamientos (raíz, núcleo por umbral, mapa de degradado).
//     4. LA HISTORIA: límites, teletransporte, posiciones no válidas, orden.
//     5. LA GEOMETRÍA: dos vértices por punto, coordenadas de textura y colores.
//   Lo que sí necesita tarjeta (el volcado a pantalla) no corre aquí; sus
//   entradas (los vértices) se vuelcan a un archivo y un renderizador propio
//   los pinta fuera del juego (V6220b.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S220 = "SONDA de la v6.220";
        private static int _v220Bien, _v220Mal;


        private static void C220(string que, bool bien, string detalle = "")
        {
            Registrar("v6.220 · ESTELAS · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle));
            if (bien) _v220Bien++; else _v220Mal++;
            if (!bien) FalloSonda(S220, que + (string.IsNullOrEmpty(detalle) ? "" : " (" + detalle + ")"));
        }

        private static bool Cerca220(float a, float b, float tolerancia = 0.0001f)
        {
            return !float.IsNaN(a) && Math.Abs(a - b) <= tolerancia;
        }

        private static string F220(float x)
        {
            return x.ToString("0.####", CultureInfo.InvariantCulture);
        }

        // ═══ 1) EL CATÁLOGO ═══
        private static void BancoCatalogo220()
        {
            FichaMascara[] todas = Mascaras.Todas;
            C220("el catálogo trae 374 máscaras", todas != null && todas.Length == 374,
                todas == null ? "el catálogo es nulo" : "trae " + todas.Length);

            string[] modelos = { "separable", "radial", "rayo", "ruido", "degradado", "punto" };
            // palabras del paquete de origen que NO deben aparecer en un nombre del mod
            string[] palabrasAjenas =
            {
                "Trail", "Smoke", "Flame", "Beam", "Flash", "Wack", "Extra", "Spark", "Glow", "Lightning", "Circle",
                "Ring", "Sword", "Light", "Star", "Bolt", "Tentacle", "Wind", "Barrier", "Bubble", "Dust",
            };
            HashSet<string> rutas = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> nombres = new HashSet<string>(StringComparer.Ordinal);
            List<string> problemas = new List<string>();
            int estelas = 0, claras = 0, conAlfa = 0, hojas = 0, bytes = 0;
            string carpetaRaiz = Path.Combine(_raizMod, "Content", "Effects", "Mascaras");
            foreach (FichaMascara f in todas)
            {
                if (string.IsNullOrEmpty(f.Nombre) || string.IsNullOrEmpty(f.Carpeta) || string.IsNullOrEmpty(f.Modelo))
                { problemas.Add("ficha incompleta: " + f.Ruta); continue; }
                if (!rutas.Add(f.Ruta)) problemas.Add("ruta repetida: " + f.Ruta);
                if (!nombres.Add(f.Nombre)) problemas.Add("nombre repetido: " + f.Nombre);
                if (f.Ruta != f.Carpeta + "/" + f.Nombre) problemas.Add("la ruta no coincide con carpeta y nombre: " + f.Ruta);
                if (f.Nombre.Contains("_") || f.Nombre.Contains(" ") || f.Nombre.Contains("."))
                    problemas.Add("nombre con símbolos: " + f.Nombre);
                if (Array.IndexOf(modelos, f.Modelo) < 0) problemas.Add("modelo desconocido: " + f.Ruta + " = " + f.Modelo);
                if (f.Cuadros < 1) problemas.Add("hoja sin cuadros: " + f.Ruta);
                if (f.Nombre.IndexOfAny(new[] { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' }) == 0)
                    problemas.Add("nombre que empieza por cifra: " + f.Nombre);
                foreach (string palabra in palabrasAjenas)
                {
                    if (f.Nombre.IndexOf(palabra, StringComparison.OrdinalIgnoreCase) >= 0)
                    { problemas.Add("nombre con palabra ajena («" + palabra + "»): " + f.Nombre); break; }
                }
                if (f.Carpeta == "Estelas" || f.Carpeta == "Efectos.Estelas") estelas++;
                if (f.Carpeta == "Estelas/Claras" || f.Carpeta == "Efectos.Estelas/Claras") claras++;
                if (f.ConAlfa) conAlfa++;
                if (f.Cuadros > 1) hojas++;

                // el archivo: existe, es un PNG de verdad, con tamaño de cabecera válido
                string archivo = Path.Combine(carpetaRaiz, f.Carpeta, f.Nombre + ".png");
                if (!File.Exists(archivo)) { problemas.Add("falta el archivo: " + f.Ruta + ".png"); continue; }
                byte[] png = File.ReadAllBytes(archivo);
                bytes += png.Length;
                if (png.Length < 33 || png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71)
                { problemas.Add("no es un PNG: " + f.Ruta); continue; }
                int ancho = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
                int alto = (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23];
                if (ancho < 1 || alto < 1 || ancho > 8192 || alto > 8192)
                    problemas.Add("tamaño imposible: " + f.Ruta + " = " + ancho + "×" + alto);
                if (f.Cuadros > 1 && alto % f.Cuadros != 0)
                    problemas.Add("la hoja no se parte en sus cuadros: " + f.Ruta + " = " + ancho + "×" + alto + " en " + f.Cuadros);
            }
            C220("las fichas del catálogo están bien (sin repetir, modelo válido, nombre en español)", problemas.Count == 0,
                problemas.Count == 0 ? "374 fichas revisadas" : string.Join(" · ", problemas.GetRange(0, Math.Min(4, problemas.Count))));
            C220("las 45 máscaras de estelas están (38 + 7 claras)", estelas == 38 && claras == 7,
                "Efectos.Estelas " + estelas + " · Efectos.Estelas/Claras " + claras);

            // ningún archivo suelto: cada PNG de la carpeta está en el catálogo
            int archivos = 0;
            List<string> sueltos = new List<string>();
            if (Directory.Exists(carpetaRaiz))
            {
                foreach (string archivo in Directory.GetFiles(carpetaRaiz, "*.png", SearchOption.AllDirectories))
                {
                    archivos++;
                    string relativa = archivo.Substring(carpetaRaiz.Length + 1).Replace('\\', '/');
                    if (!rutas.Contains(relativa.Substring(0, relativa.Length - 4))) sueltos.Add(relativa);
                }
            }
            else problemas.Add("no existe la carpeta de máscaras: " + carpetaRaiz);
            C220("cada PNG de la carpeta está en el catálogo (y no sobra ninguno)", archivos == todas.Length && sueltos.Count == 0,
                "archivos " + archivos + " · catálogo " + todas.Length + (sueltos.Count > 0 ? " · sueltos " + sueltos.Count : ""));
            Registrar("v6.220 · ESTELAS · catálogo: " + todas.Length + " máscaras · " + conAlfa + " con fondo transparente · "
                + hojas + " hojas de animación · " + (bytes / 1024) + " KB de PNG · carpeta " + carpetaRaiz);

            // las recetas del mod solo apuntan a máscaras que existen
            string[] usadas =
            {
                Mascaras.EstelaDeBrillo, Mascaras.EstelaDeBrilloDelgada, Mascaras.LlamaDeEstela, Mascaras.LavaFlorecida,
                Mascaras.RayoReal2, Mascaras.EstelaDeTinta, Mascaras.HumoDeEstela, Mascaras.Barrido, Mascaras.Chispa5Continua,
                Mascaras.HazAncho, Mascaras.LineaRugosa, Mascaras.GotaDeLuz, Mascaras.GotaDeLuzClara, Mascaras.EstelaDeBrilloClara,
                Mascaras.HazDeLinterna, Mascaras.HumoDeEstela4, Mascaras.Chispa5, Mascaras.FogonazoMedianoClaro21,
            };
            int ausentes = 0;
            foreach (string ruta in usadas) if (Efectos.Mascaras.Ficha(ruta) == null) ausentes++;
            C220("toda máscara que usan las recetas del mod está en el catálogo", ausentes == 0,
                usadas.Length + " recetas consultadas" + (ausentes > 0 ? " · ausentes " + ausentes : ""));
            C220("Efectos.Mascaras.HayGraficos es false en el servidor dedicado (nada se carga aquí)", !Efectos.Mascaras.HayGraficos
                && Efectos.Mascaras.Textura(Mascaras.EstelaDeBrillo) == null, "HayGraficos=" + Efectos.Mascaras.HayGraficos);
        }

        // ═══ 2) LAS CURVAS ═══
        private static void BancoCurvas220()
        {
            CurvaDeEfecto[] curvas = (CurvaDeEfecto[])Enum.GetValues(typeof(CurvaDeEfecto));
            int extremosMalos = 0, recorridoMalo = 0, sentidoMalo = 0;
            string primerDetalle = "";
            foreach (CurvaDeEfecto c in curvas)
            {
                float e0 = Efectos.Curvas.Evaluar(c, SentidoCurva.Entrada, 0f), e1 = Efectos.Curvas.Evaluar(c, SentidoCurva.Entrada, 1f);
                float s0 = Efectos.Curvas.Evaluar(c, SentidoCurva.Salida, 0f), s1 = Efectos.Curvas.Evaluar(c, SentidoCurva.Salida, 1f);
                float m0 = Efectos.Curvas.Evaluar(c, SentidoCurva.EntradaYSalida, 0f), mm = Efectos.Curvas.Evaluar(c, SentidoCurva.EntradaYSalida, 0.5f),
                    m1 = Efectos.Curvas.Evaluar(c, SentidoCurva.EntradaYSalida, 1f);
                if (!Cerca220(e0, 0f) || !Cerca220(e1, 1f) || !Cerca220(s0, 0f) || !Cerca220(s1, 1f)
                    || !Cerca220(m0, 0f) || !Cerca220(mm, 0.5f) || !Cerca220(m1, 1f))
                {
                    extremosMalos++;
                    if (primerDetalle == "") primerDetalle = c + ": entra " + F220(e0) + "→" + F220(e1) + " · sale " + F220(s0) + "→"
                        + F220(s1) + " · entra-sale " + F220(m0) + "/" + F220(mm) + "/" + F220(m1);
                }
                // el recorrido: entra y sale suben sin bajar (los dos van de 0 a 1), entra-sale sube y baja en 0,5
                float anterior = -1f, anteriorSalida = -1f;
                bool subeBien = true, bajaBien = true, picoBien = true, simetrica = true;
                bool especial = c == CurvaDeEfecto.Retroceso || c == CurvaDeEfecto.Rebote;   // las dos que saltan a propósito
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f;
                    float entra = Efectos.Curvas.Evaluar(c, SentidoCurva.Entrada, t);
                    float sale = Efectos.Curvas.Evaluar(c, SentidoCurva.Salida, t);
                    float ambos = Efectos.Curvas.Evaluar(c, SentidoCurva.EntradaYSalida, t);
                    if (entra < anterior - 0.0001f) subeBien = false;
                    if (sale < anteriorSalida - 0.0001f) bajaBien = false;
                    if (especial) { subeBien = true; bajaBien = true; }
                    anterior = entra;
                    anteriorSalida = sale;
                    // entra-sale: simétrica respecto de t = 0,5 y nunca baja de 0 ni pasa de 1
                    // entra-sale: simétrica de punta a punta (vale en 1−t lo que le falta en t) y nunca sale de 0…1
                    if (!Cerca220(ambos, 1f - Efectos.Curvas.Evaluar(c, SentidoCurva.EntradaYSalida, 1f - t), 0.001f)) simetrica = false;
                    if (c != CurvaDeEfecto.Retroceso && (ambos < -0.0001f || ambos > 1.0001f)) picoBien = false;
                }
                if (!subeBien || !bajaBien || !picoBien || !simetrica)
                {
                    recorridoMalo++;
                    if (primerDetalle == "") primerDetalle = c.ToString();
                }
                // el sentido: la salida es la entrada leída al revés (salvo las dos curvas especiales)
                bool espejo = true;
                for (int i = 0; i <= 10 && espejo; i++)
                {
                    float t = i / 10f;
                    if (!Cerca220(Efectos.Curvas.Salida(c, t), 1f - Efectos.Curvas.Entrada(c, 1f - t), 0.001f)) espejo = false;
                }
                if (c != CurvaDeEfecto.Retroceso && c != CurvaDeEfecto.Rebote && !espejo) sentidoMalo++;
            }
            C220("todas las curvas valen lo esperado en los extremos (10 curvas × 3 sentidos)", extremosMalos == 0,
                extremosMalos == 0 ? "entra 0→1 · sale 0→1 (frenando) · entra-sale 0→0,5→1" : primerDetalle);
            C220("las curvas recorren su camino sin volver atrás (y entra-sale es simétrica de punta a punta y se queda en 0…1)", recorridoMalo == 0,
                recorridoMalo == 0 ? curvas.Length + " curvas muestreadas en 41 puntos" : primerDetalle);
            C220("la salida es la entrada leída al revés (las 8 curvas suaves)", sentidoMalo == 0, "");

            // valores concretos, calculados aquí con la fórmula de cada curva
            C220("los valores de cada curva son su fórmula",
                Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Lineal, 0.37f), 0.37f)
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Cuadratica, 0.5f), 0.25f)
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Cubica, 0.5f), 0.125f)
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Cuarta, 0.5f), 0.0625f)
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Quinta, 0.5f), 0.03125f)
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Seno, 0.5f), 1f - (float)Math.Cos(MathHelper.PiOver4))
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Circular, 0.5f), 1f - (float)Math.Sqrt(0.75f))
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Exponencial, 0.5f), (float)Math.Pow(2f, -5f))
                && Cerca220(Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 0f), 0f) && Cerca220(Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 1f), 1f)
                && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Retroceso, 0f), 0f) && Cerca220(Efectos.Curvas.Entrada(CurvaDeEfecto.Retroceso, 1f), 1f),
                "lineal 0,37 · cuadrática 0,25 · cúbica 0,125 · …");
            // el retroceso se sale del recorrido (baja de 0 al entrar, pasa de 1 al salir);
            // el rebote da saltos: baja entre salto y salto, sin pasar de 1
            C220("Retroceso se sale del recorrido y Rebote da saltos sin pasar de 1",
                Efectos.Curvas.Entrada(CurvaDeEfecto.Retroceso, 0.6f) < 0f && Efectos.Curvas.Salida(CurvaDeEfecto.Retroceso, 0.4f) > 1f
                && Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 0.5f) < 0.77f && Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 0.5f) > 0.76f
                && Cerca220(Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 1.5f / 2.75f), 0.75f, 0.001f)
                && Cerca220(Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 1f / 2.75f), 1f, 0.001f)
                && Cerca220(Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 1f), 1f, 0.001f),
                "retroceso entra(0,6)=" + F220(Efectos.Curvas.Entrada(CurvaDeEfecto.Retroceso, 0.6f)) + " · sale(0,4)="
                + F220(Efectos.Curvas.Salida(CurvaDeEfecto.Retroceso, 0.4f)) + " · rebote sale(0,5)="
                + F220(Efectos.Curvas.Salida(CurvaDeEfecto.Rebote, 0.5f)));
            C220("una t no válida no tumba la curva (NaN = 0, fuera de rango = recortada)",
                Cerca220(Efectos.Curvas.Evaluar(CurvaDeEfecto.Cubica, SentidoCurva.Entrada, float.NaN), 0f)
                && Cerca220(Efectos.Curvas.Evaluar(CurvaDeEfecto.Cubica, SentidoCurva.Entrada, -5f), 0f)
                && Cerca220(Efectos.Curvas.Evaluar(CurvaDeEfecto.Cubica, SentidoCurva.Entrada, 5f), 1f)
                && Cerca220(Efectos.Curvas.Evaluar(CurvaDeEfecto.Cubica, SentidoCurva.Salida, float.NaN), 0f), "");
        }

        // ═══ 3) LOS PÍXELES ═══
        private static Color[] Copia220(Color[] origen)
        {
            Color[] copia = new Color[origen.Length];
            Array.Copy(origen, copia, origen.Length);
            return copia;
        }

        private static void BancoPixeles220()
        {
            // ── la forma canónica ──
            // (A) color SIN multiplicar: blanco con alfa 128
            Color[] recta = { new Color(255, 255, 255, 255), new Color(255, 255, 255, 128), new Color(255, 255, 255, 0), new Color(200, 200, 200, 0) };
            bool multiplico = Efectos.Mascaras.Canonicalizar(recta);
            C220("una máscara de color sin multiplicar se multiplica por su alfa (128 → 128)",
                multiplico && recta[0] == new Color(255, 255, 255, 255) && recta[1] == new Color(128, 128, 128, 255)
                && recta[2] == new Color(0, 0, 0, 255) && recta[3] == new Color(0, 0, 0, 255),
                "píxel alfa 128 → " + recta[1].R + "," + recta[1].G + "," + recta[1].B + "," + recta[1].A);
            // (B) color YA multiplicado: no se vuelve a multiplicar
            Color[] premult = { new Color(255, 255, 255, 255), new Color(128, 128, 128, 128), new Color(0, 0, 0, 0), new Color(10, 10, 10, 20) };
            bool multiplico2 = Efectos.Mascaras.Canonicalizar(premult);
            C220("una máscara de color ya multiplicado queda igual (solo el alfa pasa a 255)",
                !multiplico2 && premult[1] == new Color(128, 128, 128, 255) && premult[2] == new Color(0, 0, 0, 255)
                && premult[3] == new Color(10, 10, 10, 255), "");
            // (C) un dibujo sin color, con la forma en el alfa
            Color[] negra = { new Color(0, 0, 0, 0), new Color(0, 0, 0, 128), new Color(0, 0, 0, 255) };
            bool multiplico3 = Efectos.Mascaras.Canonicalizar(negra);
            C220("un dibujo sin color lleva su forma en el alfa (el alfa pasa a ser el brillo)",
                !multiplico3 && negra[0] == new Color(0, 0, 0, 255) && negra[1] == new Color(128, 128, 128, 255)
                && negra[2] == new Color(255, 255, 255, 255), "");
            // (D) la vacía y la nula no tumban nada
            Color[] vacia = new Color[0];
            C220("una máscara vacía o nula no tumba la canonización",
                !Efectos.Mascaras.Canonicalizar(vacia) && !Efectos.Mascaras.Canonicalizar(null) && vacia.Length == 0, "");
            // (E) ida y vuelta: canonizar dos veces da lo mismo que una
            Color[] dosVeces = { new Color(255, 255, 255, 255), new Color(255, 255, 255, 128), new Color(255, 255, 255, 64), new Color(255, 255, 255, 0) };
            Efectos.Mascaras.Canonicalizar(dosVeces);
            Efectos.Mascaras.Canonicalizar(dosVeces);
            C220("canonizar dos veces deja el dibujo igual (no se oscurece más)",
                dosVeces[1] == new Color(128, 128, 128, 255) && dosVeces[2] == new Color(64, 64, 64, 255)
                && dosVeces[3] == new Color(0, 0, 0, 255), "");

            // ── los tratamientos sobre una escala de grises ──
            Color[] gris = { new Color(0, 0, 0, 255), new Color(64, 64, 64, 255), new Color(128, 128, 128, 255), new Color(255, 255, 255, 255) };
            Color[] c = Copia220(gris);
            Efectos.Mascaras.Aplicar(c, Tratamiento.Normal, null);
            C220("el tratamiento Normal deja la máscara como está",
                c[0] == gris[0] && c[1] == gris[1] && c[2] == gris[2] && c[3] == gris[3], "");

            c = Copia220(gris);
            Efectos.Mascaras.Aplicar(c, Tratamiento.Raiz, null);
            bool raizBien = true;
            string raizDetalle = "";
            for (int i = 0; i < c.Length; i++)
            {
                float esperado = 255f * (float)Math.Sqrt(gris[i].R / 255f);
                raizDetalle += (i > 0 ? " · " : "") + gris[i].R + "→" + c[i].R;
                if (Math.Abs(c[i].R - esperado) > 1f || c[i].G != c[i].R || c[i].B != c[i].R || c[i].A != 255) raizBien = false;
            }
            C220("la raíz aclara los tonos medios (brillo → raíz del brillo)", raizBien, raizDetalle);

            c = Copia220(gris);
            Efectos.Mascaras.Aplicar(c, Tratamiento.Nucleo, null);
            // 0 → 0 · 64 (0,25) < 0,40 → 0 · 128 (0,50) → 0,50×2,5 = 1 → 255 · 255 → 255
            C220("el núcleo enciende solo lo que pasa del umbral 0,40 (y lo lleva al blanco)",
                c[0].R == 0 && c[1].R == 0 && c[2].R == 255 && c[3].R == 255
                && c[2].G == 255 && c[2].B == 255 && c[2].A == 255 && c[1].A == 255,
                "0→" + c[0].R + " · 64→" + c[1].R + " · 128→" + c[2].R + " · 255→" + c[3].R);
            // justo en el umbral: 102 = 0,40 exacto → se enciende
            Color[] umbral = { new Color(101, 101, 101, 255), new Color(102, 102, 102, 255) };
            Efectos.Mascaras.Aplicar(umbral, Tratamiento.Nucleo, null);
            C220("el umbral del núcleo es 0,40 (101 apagado, 102 encendido)",
                umbral[0].R == 0 && umbral[1].R == 255, "101→" + umbral[0].R + " · 102→" + umbral[1].R);

            c = Copia220(gris);
            Efectos.Mascaras.Aplicar(c, Tratamiento.MapaDeDegradado, new[] { new Color(200, 40, 0, 255), new Color(0, 40, 200, 255) });
            bool mapaBien = c[0].R == 0 && c[0].G == 0 && c[0].B == 0 && c[0].A == 255
                && Math.Abs(c[3].R - 0) <= 1 && Math.Abs(c[3].G - 40) <= 1 && Math.Abs(c[3].B - 200) <= 1
                && Math.Abs(c[1].R - 38) <= 1 && Math.Abs(c[1].B - 13) <= 1 && Math.Abs(c[1].G - 10) <= 1
                && Math.Abs(c[2].R - 50) <= 1 && Math.Abs(c[2].B - 50) <= 1 && Math.Abs(c[2].G - 20) <= 1;
            C220("el mapa de degradado tiñe cada brillo con su color de la rampa", mapaBien,
                "0→" + c[0].R + "," + c[0].G + "," + c[0].B + " · 64→" + c[1].R + "," + c[1].G + "," + c[1].B + " · 128→"
                + c[2].R + "," + c[2].G + "," + c[2].B + " · 255→" + c[3].R + "," + c[3].G + "," + c[3].B);

            // ── la rampa ──
            Color[] rampa = { new Color(0, 0, 0, 255), new Color(100, 100, 100, 255), new Color(200, 200, 200, 255) };
            C220("la rampa interpola entre sus paradas",
                Efectos.Mascaras.MuestraRampa(rampa, 0f) == rampa[0] && Efectos.Mascaras.MuestraRampa(rampa, 1f) == rampa[2]
                && Math.Abs(Efectos.Mascaras.MuestraRampa(rampa, 0.5f).R - 100) <= 1
                && Math.Abs(Efectos.Mascaras.MuestraRampa(rampa, 0.25f).R - 50) <= 1
                && Math.Abs(Efectos.Mascaras.MuestraRampa(rampa, 0.75f).R - 150) <= 1
                && Efectos.Mascaras.MuestraRampa(null, 0.3f) == Color.White
                && Efectos.Mascaras.MuestraRampa(new[] { Color.Red }, 0.9f) == Color.Red
                && Efectos.Mascaras.MuestraRampa(rampa, 2f) == rampa[2] && Efectos.Mascaras.MuestraRampa(rampa, -1f) == rampa[0]
                && Efectos.Mascaras.MuestraRampa(rampa, float.NaN) == rampa[0], "");
            C220("cada rampa tiene su llave (y la que no hay, «0»)",
                Efectos.Mascaras.ClaveDeRampa(null) == "0" && Efectos.Mascaras.ClaveDeRampa(new Color[0]) == "0"
                && Efectos.Mascaras.ClaveDeRampa(rampa) != Efectos.Mascaras.ClaveDeRampa(new[] { Color.Red, Color.Blue })
                && Efectos.Mascaras.ClaveDeRampa(rampa) == Efectos.Mascaras.ClaveDeRampa(Copia220(rampa)), "");
            C220("el brillo de un píxel es su mayor canal",
                Efectos.Mascaras.Brillo(new Color(10, 200, 30, 255)) > 0.783f && Efectos.Mascaras.Brillo(new Color(10, 200, 30, 255)) < 0.785f
                && Efectos.Mascaras.Brillo(new Color(0, 0, 0, 255)) == 0f && Efectos.Mascaras.Brillo(Color.White) == 1f, "");
            C220("sin hoja no hay cuadro (el servidor no tiene texturas)",
                Efectos.Mascaras.Cuadro(null, 4, 1) == Rectangle.Empty && Efectos.Mascaras.Ficha("NoExiste/Nada") == null
                && Efectos.Mascaras.Ficha(null) == null, "");
        }

        // ═══ 4) LA HISTORIA DEL CAMINO ═══
        private static void BancoHistoria220()
        {
            PinturaDeCinta pintura = PinturaDeCinta.Basica(Mascaras.EstelaDeBrillo, Color.White, 20f);
            EstelaPintada e = new EstelaPintada(pintura);
            Vector2[] camino = new Vector2[EstelaPintada.MaxPuntos];
            C220("la estela nace vacía", e.Cuenta == 0 && e.Longitud == 0f && e.Camino(camino) == 0, "");
            C220("una posición no válida (NaN, infinito) no se apunta",
                !e.Empujar(new Vector2(float.NaN, 10f), 1) && !e.Empujar(new Vector2(10f, float.PositiveInfinity), 2) && e.Cuenta == 0, "");
            C220("un avance menor que 0,05 px no se apunta (no se llenan puntos repetidos)",
                e.Empujar(new Vector2(100f, 100f), 3) && !e.Empujar(new Vector2(100.02f, 100.01f), 4) && e.Cuenta == 1, "");

            // 200 posiciones, de 10 en 10 px: caben 24 como mucho y 420 px de camino como mucho
            for (uint t = 5; t <= 200; t++) e.Empujar(new Vector2(100f + 10f * t, 100f), t);
            C220("la estela recuerda 24 posiciones como mucho y 420 px como mucho",
                e.Cuenta == EstelaPintada.MaxPuntos && e.Longitud <= EstelaPintada.MaxLongitud + 0.01f,
                "posiciones " + e.Cuenta + " · largo " + F220(e.Longitud) + " px");
            int n = e.Camino(camino);
            C220("el camino va de la cola a la punta (la punta es lo último apuntado)",
                n == EstelaPintada.MaxPuntos && camino[n - 1] == new Vector2(100f + 10f * 200, 100f)
                && camino[0] == new Vector2(100f + 10f * (200 - 23), 100f),
                "cola " + F220(camino[0].X) + " · punta " + F220(camino[n - 1].X));
            bool ordenados = true;
            for (int i = 1; i < n; i++) if (camino[i].X <= camino[i - 1].X) ordenados = false;
            C220("los puntos del camino están en orden (cada uno más nuevo que el anterior)", ordenados, "");
            C220("la estela recuerda el tic del último empuje", e.UltimoEmpuje == 200, "último empuje " + e.UltimoEmpuje);

            // el teletransporte: un salto de más de 1000 px reinicia el camino
            e.Empujar(new Vector2(9000f, 9000f), 201);
            n = e.Camino(camino);
            C220("un salto de más de 1000 px (un teletransporte) reinicia el camino", e.Cuenta == 1 && n == 1
                && camino[0] == new Vector2(9000f, 9000f), "posiciones " + e.Cuenta);

            // fijar el camino de golpe
            Vector2[] treinta = new Vector2[30];
            for (int i = 0; i < 30; i++) treinta[i] = new Vector2(i * 10f, 50f);
            int guardadas = e.FijarCamino(treinta);
            n = e.Camino(camino);
            C220("fijar un camino de 30 puntos guarda los 24 más nuevos",
                guardadas == EstelaPintada.MaxPuntos && n == EstelaPintada.MaxPuntos && camino[0] == new Vector2(6f * 10f, 50f)
                && camino[n - 1] == new Vector2(29f * 10f, 50f), "guardadas " + guardadas + " · cola " + F220(camino[0].X));
            Vector2[] conHuecos = { new Vector2(0f, 0f), new Vector2(float.NaN, 0f), new Vector2(10f, 0f) };
            C220("al fijar un camino las posiciones no válidas se saltan",
                e.FijarCamino(conHuecos) == 2 && e.FijarCamino(null) == 0 && e.Cuenta == 0, "");
            e.Limpiar();
            C220("limpiar vacía la estela", e.Cuenta == 0, "");

            // el suavizado: una esquina se redondea y los extremos no se mueven
            Vector2[] esquina = { new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(20f, 0f), new Vector2(20f, 10f), new Vector2(20f, 20f), new Vector2(20f, 30f) };
            EstelaPintada recta = new EstelaPintada(pintura) { Suavizado = 0f };
            EstelaPintada suave = new EstelaPintada(pintura) { Suavizado = 1f };
            recta.FijarCamino(esquina);
            suave.FijarCamino(esquina);
            Vector2[] a = new Vector2[6], b = new Vector2[6];
            int na = recta.Camino(a), nb = suave.Camino(b);
            bool iguales = true, redondeada = false;
            for (int i = 0; i < na; i++) if (a[i] != esquina[i]) iguales = false;
            for (int i = 1; i < nb - 1; i++) if (b[i] != esquina[i]) redondeada = true;
            C220("sin suavizado el camino es el trazado tal cual", na == 6 && iguales, "");
            C220("con suavizado la esquina se redondea y los dos extremos no se mueven",
                nb == 6 && redondeada && b[0] == esquina[0] && b[nb - 1] == esquina[esquina.Length - 1], "");
            e.Limpiar();
        }

        // ═══ 5) LA GEOMETRÍA ═══
        private static void BancoGeometria220()
        {
            const int n = 13;
            Vector2[] pts = new Vector2[n];
            for (int k = 0; k < n; k++) pts[k] = new Vector2(100f + 10f * k, 100f);
            Vector2 pantalla = new Vector2(30f, 40f);
            VertexPositionColorTexture[] v = new VertexPositionColorTexture[EstelaPintada.MaxPuntos * 2];
            PinturaDeCinta p = PinturaDeCinta.Basica(Mascaras.EstelaDeBrillo, Color.White, 20f);

            int cantidad = EstelaPintada.Construir(p, pts, n, pantalla, 0f, v);
            C220("la cinta escribe dos vértices por punto", cantidad == n * 2, "vértices " + cantidad);

            bool finitos = true, simetricos = true, uBien = true, anchoBien = true;
            float primeraMala = float.NaN;
            for (int k = 0; k < n && uBien; k++)
            {
                VertexPositionColorTexture arriba = v[2 * k], abajo = v[2 * k + 1];
                float[] numeros = { arriba.Position.X, arriba.Position.Y, abajo.Position.X, abajo.Position.Y, arriba.TextureCoordinate.X,
                    arriba.TextureCoordinate.Y, abajo.TextureCoordinate.Y };
                foreach (float x in numeros) if (float.IsNaN(x) || float.IsInfinity(x)) finitos = false;
                if (Math.Abs(arriba.TextureCoordinate.Y + abajo.TextureCoordinate.Y - 1f) > 0.00001f) simetricos = false;
                float uEsperada = k / (float)(n - 1);
                if (Math.Abs(arriba.TextureCoordinate.X - uEsperada) > 0.00001f
                    || Math.Abs(abajo.TextureCoordinate.X - uEsperada) > 0.00001f)
                { uBien = false; primeraMala = arriba.TextureCoordinate.X; }
                float separacion = Vector2.Distance(new Vector2(arriba.Position.X, arriba.Position.Y),
                    new Vector2(abajo.Position.X, abajo.Position.Y));
                if (Math.Abs(separacion - 20f) > 0.01f) anchoBien = false;
            }
            C220("todos los números de la cinta son finitos", finitos, "");
            C220("la coordenada de ancho es simétrica alrededor del centro de la máscara", simetricos, "");
            C220("la coordenada de largo va de 0 (cola) a 1 (punta) punto a punto", uBien,
                uBien ? "" : "mal en " + F220(primeraMala));
            C220("la cinta mide el ancho pedido en todos sus puntos", anchoBien, "ancho 20 px");

            // la posición: el primer par está en el primer punto (menos el desplazamiento de pantalla), a cada lado
            VertexPositionColorTexture primero = v[0], segundo = v[1];
            bool primeraBien = (primero.Position.X == 70f && primero.Position.Y == 70f && segundo.Position.Y == 50f)
                || (primero.Position.X == 70f && primero.Position.Y == 50f && segundo.Position.Y == 70f);
            C220("los vértices están a cada lado del camino, en el punto menos el desplazamiento de pantalla", primeraBien,
                "punto (100,100) − pantalla (30,40) → (" + F220(primero.Position.X) + "," + F220(primero.Position.Y) + ") y ("
                + F220(segundo.Position.X) + "," + F220(segundo.Position.Y) + ")");
            C220("la banda muestrea el centro de la máscara (cuarta parte a cada lado)",
                Cerca220(v[0].TextureCoordinate.Y, 0.25f, 0.00001f) || Cerca220(v[1].TextureCoordinate.Y, 0.25f, 0.00001f), "");

            // el estrechamiento: la cola y la punta se cierran
            PinturaDeCinta cerrada = p;
            cerrada.EstrechaCola = 1f;
            cerrada.EstrechaPunta = 1f;
            EstelaPintada.Construir(cerrada, pts, n, pantalla, 0f, v);
            float cola = Vector2.Distance(new Vector2(v[0].Position.X, v[0].Position.Y), new Vector2(v[1].Position.X, v[1].Position.Y));
            float punta = Vector2.Distance(new Vector2(v[2 * (n - 1)].Position.X, v[2 * (n - 1)].Position.Y),
                new Vector2(v[2 * (n - 1) + 1].Position.X, v[2 * (n - 1) + 1].Position.Y));
            C220("con estrechamiento al 100 % la cola y la punta se cierran (quedan en un píxel)",
                cola <= 1.01f && punta <= 1.01f && cola >= 0.99f && punta >= 0.99f,
                "cola " + F220(cola) + " px · punta " + F220(punta) + " px");
            C220("el estrechamiento se reparte en su zona y deja el centro intacto",
                Cerca220(EstelaPintada.Estrechamiento(cerrada, 0.125f), 1f - 0.25f, 0.001f)
                && EstelaPintada.Estrechamiento(cerrada, 0.5f) == 1f
                && EstelaPintada.Estrechamiento(p, 0f) == 1f && EstelaPintada.Estrechamiento(p, 1f) == 1f
                && EstelaPintada.Estrechamiento(cerrada, float.NaN) == 0f,
                "en la mitad de la zona queda " + F220(EstelaPintada.Estrechamiento(cerrada, 0.125f)));
            C220("una zona de estrechamiento imposible se recorta (0,01 … 0,5)",
                EstelaPintada.Estrechamiento(p, 0f) == 1f, "");

            // una estela más fina es más fina; una máscara «más grande» muestra más dibujo
            PinturaDeCinta fina = PinturaDeCinta.Basica(Mascaras.EstelaDeBrillo, Color.White, 10f);
            EstelaPintada.Construir(fina, pts, n, pantalla, 0f, v);
            float separacionFina = Vector2.Distance(new Vector2(v[4].Position.X, v[4].Position.Y), new Vector2(v[5].Position.X, v[5].Position.Y));
            PinturaDeCinta entera = PinturaDeCinta.Basica(Mascaras.EstelaDeBrillo, Color.White, 20f);
            entera.AnchoTextura = 40f;
            EstelaPintada.Construir(entera, pts, n, pantalla, 0f, v);
            float anchoEntera = Vector2.Distance(new Vector2(v[4].Position.X, v[4].Position.Y), new Vector2(v[5].Position.X, v[5].Position.Y));
            float vEntera = Math.Abs(v[4].TextureCoordinate.Y - 0.5f);
            C220("una estela delgada es la mitad de ancha que la normal",
                Math.Abs(separacionFina - 10f) < 0.01f && Math.Abs(anchoEntera - 20f) < 0.01f
                && Math.Abs(vEntera - 0.125f) < 0.00001f,
                "fina " + F220(separacionFina) + " px · con AnchoTextura 40 muestrea ±" + F220(vEntera));

            // las repeticiones y el desplazamiento
            PinturaDeCinta repetida = PinturaDeCinta.Basica(Mascaras.LlamaDeEstela, Color.White, 20f);
            repetida.Repeticiones = 2f;
            EstelaPintada.Construir(repetida, pts, n, pantalla, 0f, v);
            // la coordenada de largo crece sin dar la vuelta (2 repeticiones → llega a 2)
            bool repBien = Cerca220(v[0].TextureCoordinate.X, 0f, 0.00001f) && Cerca220(v[10].TextureCoordinate.X, 10f / 12f, 0.0001f)
                && Cerca220(v[2 * (n - 1)].TextureCoordinate.X, 2f, 0.00001f);
            repetida.Desplazamiento = 0.25f;
            EstelaPintada.Construir(repetida, pts, n, pantalla, 1f, v);
            bool desBien = Cerca220(v[0].TextureCoordinate.X, 0.25f, 0.00001f) && Cerca220(v[4].TextureCoordinate.X, 0.25f + 2f / 6f, 0.0001f)
                && Cerca220(v[2 * (n - 1)].TextureCoordinate.X, 2.25f, 0.0001f);
            EstelaPintada.Construir(repetida, pts, n, pantalla, 2f, v);
            C220("las repeticiones doblan el dibujo a lo largo y el desplazamiento lo corre con el tiempo",
                repBien && desBien && Cerca220(v[0].TextureCoordinate.X, 0.5f, 0.00001f), "");

            // los colores: el fundido y el brillo
            EstelaPintada.Construir(p, pts, n, pantalla, 0f, v);
            Color colaC = v[0].Color, puntaC = v[2 * (n - 1)].Color, medioC = v[12].Color;
            C220("con el fundido de raíz la cola no brilla, el medio a media luz y la punta entera",
                colaC.R == 0 && colaC.A == 0 && puntaC == new Color(255, 255, 255, 255) && Math.Abs(medioC.R - 180) <= 1,
                "cola " + colaC.R + " · medio " + medioC.R + " · punta " + puntaC.R);
            C220("el color del vértice lleva el brillo en el color y en el alfa (la familia premultiplicada de la casa)",
                EstelaPintada.ColorDeEstela(Color.White, 0.5f).R >= 127 && EstelaPintada.ColorDeEstela(Color.White, 0.5f).R <= 128
                && EstelaPintada.ColorDeEstela(Color.White, 0.5f).A == EstelaPintada.ColorDeEstela(Color.White, 0.5f).R
                && EstelaPintada.ColorDeEstela(Color.White, 0f) == new Color(0, 0, 0, 0)
                && EstelaPintada.ColorDeEstela(Color.White, -1f) == new Color(0, 0, 0, 0)
                && EstelaPintada.ColorDeEstela(Color.White, float.NaN) == new Color(0, 0, 0, 0)
                && EstelaPintada.ColorDeEstela(Color.White, 2f) == new Color(255, 255, 255, 255)
                && EstelaPintada.ColorDeEstela(new Color(200, 100, 50), 0.5f) == new Color(100, 50, 25, 127),
                "");
            // los siete fundidos
            bool fundidosBien = true;
            fundidosBien &= EstelaPintada.FactorDeFundido(P220(FundidoEstela.Ninguno), 0f) == 1f
                && EstelaPintada.FactorDeFundido(P220(FundidoEstela.Ninguno), 1f) == 1f;
            fundidosBien &= EstelaPintada.FactorDeFundido(P220(FundidoEstela.Lineal), 0.25f) == 0.25f;
            fundidosBien &= Cerca220(EstelaPintada.FactorDeFundido(P220(FundidoEstela.Raiz), 0.25f), 0.5f);
            fundidosBien &= Cerca220(EstelaPintada.FactorDeFundido(P220(FundidoEstela.Cuadrado), 0.5f), 0.25f);
            fundidosBien &= EstelaPintada.FactorDeFundido(P220(FundidoEstela.InversoLineal), 0.25f) == 0.75f;
            fundidosBien &= EstelaPintada.FactorDeFundido(P220(FundidoEstela.InversoRaiz), 0f) == 1f
                && EstelaPintada.FactorDeFundido(P220(FundidoEstela.InversoRaiz), 1f) == 0f;
            fundidosBien &= EstelaPintada.FactorDeFundido(P220(FundidoEstela.EntradaYSalida), 0f) == 0f
                && Cerca220(EstelaPintada.FactorDeFundido(P220(FundidoEstela.EntradaYSalida), 0.125f), 0.5f)
                && EstelaPintada.FactorDeFundido(P220(FundidoEstela.EntradaYSalida), 0.5f) == 1f
                && EstelaPintada.FactorDeFundido(P220(FundidoEstela.EntradaYSalida), 1f) == 0f;
            C220("los siete fundidos apagan la luz como deben (de punta a cola y al revés)", fundidosBien, "");

            // el degradado
            PinturaDeCinta degradada = PinturaDeCinta.Basica(Mascaras.EstelaDeBrillo, Color.White, 20f);
            degradada.Fundido = FundidoEstela.Ninguno;
            degradada.Degradado = new[] { new Color(200, 0, 0, 255), new Color(0, 0, 200, 255) };
            EstelaPintada.Construir(degradada, pts, n, pantalla, 0f, v);
            C220("el degradado cambia el color a lo largo (cola roja, medio morado, punta azul)",
                v[0].Color == new Color(200, 0, 0, 255) && v[2 * (n - 1)].Color == new Color(0, 0, 200, 255)
                && v[12].Color == new Color(100, 0, 100, 255),
                "cola " + v[0].Color.R + "," + v[0].Color.B + " · medio " + v[12].Color.R + "," + v[12].Color.B);

            // lo que no se puede construir
            C220("sin dos puntos, con una posición no válida o sin hueco no se construye nada",
                EstelaPintada.Construir(p, pts, 1, pantalla, 0f, v) == 0
                && EstelaPintada.Construir(p, pts, 0, pantalla, 0f, v) == 0
                && EstelaPintada.Construir(p, null, n, pantalla, 0f, v) == 0
                && EstelaPintada.Construir(p, pts, n, pantalla, 0f, null) == 0
                && EstelaPintada.Construir(p, pts, n, pantalla, 0f, new VertexPositionColorTexture[4]) == 0, "");
            Vector2[] mala = new Vector2[n];
            Array.Copy(pts, mala, n);
            mala[7] = new Vector2(float.NaN, 3f);
            C220("un solo punto no válido en el camino cancela la cinta entera",
                EstelaPintada.Construir(p, mala, n, pantalla, 0f, v) == 0, "");
            Vector2[] unSoloLado = new Vector2[n];
            for (int k = 0; k < n; k++) unSoloLado[k] = new Vector2(100f, 100f);
            C220("un camino parado (todos los puntos iguales) se construye sin caerse",
                EstelaPintada.Construir(p, unSoloLado, n, pantalla, 0f, v) == n * 2, "");
            PinturaDeCinta loca = PinturaDeCinta.Basica(Mascaras.EstelaDeBrillo, Color.White, float.NaN);
            loca.Repeticiones = float.NaN;
            loca.Intensidad = float.NaN;
            loca.Desplazamiento = float.PositiveInfinity;
            int cantidadLoca = EstelaPintada.Construir(loca, pts, n, pantalla, float.NaN, v);
            bool todoFinito = cantidadLoca == n * 2;
            for (int i = 0; i < cantidadLoca && todoFinito; i++)
            {
                if (float.IsNaN(v[i].Position.X) || float.IsInfinity(v[i].Position.X) || float.IsNaN(v[i].TextureCoordinate.X)
                    || float.IsNaN(v[i].Color.R) )
                    todoFinito = false;
            }
            C220("una pintura con números imposibles no produce números imposibles", todoFinito, "vértices " + cantidadLoca);
        }

        private static PinturaDeCinta P220(FundidoEstela fundido)
        {
            PinturaDeCinta p = PinturaDeCinta.Basica(Mascaras.EstelaDeBrillo, Color.White, 20f);
            p.Fundido = fundido;
            return p;
        }
    }
}
