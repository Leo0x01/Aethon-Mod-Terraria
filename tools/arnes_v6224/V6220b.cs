// AethonArnes/V6220b.cs — EL BANCO DE LA v6.220 (parte 2): LAS ESTELAS DE LOS
// PROYECTILES DE VERDAD Y EL VOLCADO DE VÉRTICES (solo sandbox; NUNCA se publica).
//
//   · LAS RECETAS: las que trae el mod (Efectos.Recetas) apuntan a máscaras del
//     catálogo y el haz de varias capas se dibuja sin caerse también sin tarjeta.
//   · LOS PROYECTILES: nacen los 19 proyectiles que el mod apunta con estela.
//     El banco CONGELA su IA (cada proyectil tiene su propia manera de volar y
//     aquí no se prueba esa manera sino la estela) y los mueve a mano; la
//     estela los tiene que seguir, soltarlos si desaparecen, empezar de cero
//     ante un teletransporte o una casilla reutilizada, e ignorar a los que
//     no tienen receta.
//   · EL VOLCADO: los vértices de unas cuantas recetas (y de las capas del haz)
//     se escriben a un archivo; un renderizador propio los pinta fuera del juego.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static bool _v220Cerrado, _v220CongeladorListo;
        private static int _v220Fase, _v220NacidosEn;
        private static readonly HashSet<int> _v220Congelados = new HashSet<int>();
        private static readonly List<int> _v220Who = new List<int>();
        private static readonly Vector2[] _v220Camino = new Vector2[EstelaPintada.MaxPuntos];

        private static void Cerrar220()
        {
            if (_v220Cerrado) return;
            _v220Cerrado = true;
            foreach (int who in _v220Who)
            {
                if (who >= 0 && who < Main.maxProjectiles && Main.projectile[who] != null) Main.projectile[who].active = false;
            }
            try { Informe(null); }
            catch (Exception ex)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("AETHON — ARNÉS v6.220 · banco estelas");
                sb.AppendLine("NaN=" + _nan + " · VIOLACIONES DEL LOTE: " + _firmasViolacion.Count);
                sb.AppendLine("registro de la casa: FALLOS=" + AethonMod.Content.Systems.RegistroSistema.TotalFallos
                    + " · el informe común no se pudo escribir: " + ex.Message);
                foreach (string linea in _lineas) sb.AppendLine(linea);
                File.WriteAllText(Path.Combine(Salida, _nombre + "_informe.txt"), sb.ToString());
            }
            Terminar(0);
        }

        // ── LAS RECETAS QUE TRAE EL MOD ──
        private static void BancoRecetas220()
        {
            Color color = new Color(255, 170, 60);
            PinturaDeCinta[] recetas =
            {
                Efectos.Recetas.EstelaDeBrillo(color), Efectos.Recetas.EstelaDeBrilloDelgada(color),
                Efectos.Recetas.EstelaDeFuego(color), Efectos.Recetas.EstelaDeLava(color), Efectos.Recetas.EstelaDeRayo(color),
                Efectos.Recetas.EstelaDeTinta(color), Efectos.Recetas.EstelaDeHumo(color), Efectos.Recetas.EstelaBarrida(color),
                Efectos.Recetas.EstelaDeChispas(color), Efectos.Recetas.EstelaDegradada(Color.Red, Color.Blue),
                Efectos.Recetas.DeMascara(Mascaras.GotaDeLuzClara, color, 20f),
            };
            int sinMascara = 0, malaMedida = 0;
            string ausente = "";
            foreach (PinturaDeCinta r in recetas)
            {
                if (Efectos.Mascaras.Ficha(r.Mascara) == null) { sinMascara++; ausente += " " + r.Mascara; }
                if (!(r.Ancho > 0f) || !(r.AnchoTextura > 0f) || !(r.Intensidad > 0f) || !(r.Repeticiones > 0f)) malaMedida++;
            }
            C220("las 11 recetas de estelas del mod usan máscaras del catálogo", sinMascara == 0 && recetas.Length == 11,
                sinMascara == 0 ? "11 recetas" : "faltan:" + ausente);
            C220("las recetas traen medidas válidas (ancho, brillo y repeticiones mayores que 0)", malaMedida == 0, "");

            PinturaDeCinta fuego = Efectos.Recetas.EstelaDeFuego(color);
            PinturaDeCinta rayo = Efectos.Recetas.EstelaDeRayo(color);
            PinturaDeCinta tinta = Efectos.Recetas.EstelaDeTinta(color);
            PinturaDeCinta degradada = Efectos.Recetas.EstelaDegradada(Color.Red, Color.Blue);
            C220("la receta de fuego repite el dibujo 3 veces, lo hace correr y lo enrolla",
                fuego.Mascara == Mascaras.LlamaDeEstela && fuego.Repeticiones == 3f && fuego.Enrollar
                && fuego.Tratamiento == Tratamiento.Raiz && fuego.Desplazamiento > 0f,
                fuego.Mascara + " ×" + F220(fuego.Repeticiones) + " · corre a " + F220(fuego.Desplazamiento));
            C220("la receta de rayo pinta solo el núcleo incandescente y corre rápido",
                rayo.Mascara == Mascaras.RayoReal2 && rayo.Tratamiento == Tratamiento.Nucleo && rayo.Desplazamiento >= 2f, "");
            C220("la receta de tinta no se mueve",
                tinta.Mascara == Mascaras.EstelaDeTinta && tinta.Desplazamiento == 0f && !tinta.Enrollar, "");
            C220("la receta degradada va del primer color (cola) al segundo (punta)",
                degradada.Degradado != null && degradada.Degradado.Length == 2
                && EstelaPintada.ColorEn(degradada, 0f) == Color.Red && EstelaPintada.ColorEn(degradada, 1f) == Color.Blue, "");

            // el haz de varias capas
            Vector2 cola = new Vector2(100f, 100f), punta = new Vector2(900f, 300f);
            HazPorCapas haz = Efectos.Recetas.HazDePlasma(cola, punta, color);
            int n = haz.Camino.Camino(_v220Camino);
            bool caminoBien = n == 13 && _v220Camino[0] == cola && _v220Camino[n - 1] == punta;
            C220("el haz de plasma trae 5 capas sobre un camino de 13 puntos (de la cola a la punta)",
                haz.NumeroDeCapas == 5 && caminoBien, "capas " + haz.NumeroDeCapas + " · puntos " + n);
            int capaSinMascara = 0, capaParada = 0, capaAncha = 0, capaSinFundido = 0;
            float menor = float.MaxValue, mayor = 0f;
            foreach (CapaDeHaz capa in haz.Capas)
            {
                PinturaDeCinta pintura = haz.PinturaDeLaCapa(capa);
                if (Efectos.Mascaras.Ficha(capa.Mascara) == null) capaSinMascara++;
                if (!(capa.Velocidad > 0f)) capaParada++;
                if (!(pintura.Ancho > 0f) || pintura.Ancho > haz.Ancho + 0.01f) capaAncha++;
                if (pintura.Fundido != FundidoEstela.EntradaYSalida) capaSinFundido++;   // se enciende y se apaga en los extremos
                if (pintura.Ancho < menor) menor = pintura.Ancho;
                if (pintura.Ancho > mayor) mayor = pintura.Ancho;
            }
            C220("cada capa del haz tiene su máscara, su velocidad, su fundido y un ancho dentro del haz",
                capaSinMascara == 0 && capaParada == 0 && capaAncha == 0 && capaSinFundido == 0 && menor < mayor,
                "anchos de " + F220(menor) + " a " + F220(mayor) + " px de un haz de " + F220(haz.Ancho));
            // el orden de las capas del estudio: el resplandor ancho, la línea rugosa, las llamas y dos brillos
            HazPorCapas blanco = Efectos.Recetas.HazDePlasma(cola, punta, Color.White);
            bool ordenBien = blanco.Capas.Count == 5
                && blanco.Capas[0].Mascara == Mascaras.HazAncho && blanco.Capas[1].Mascara == Mascaras.LineaRugosa
                && blanco.Capas[2].Mascara == Mascaras.LlamaDeEstela && blanco.Capas[3].Mascara == Mascaras.GotaDeLuz
                && blanco.Capas[4].Mascara == Mascaras.GotaDeLuz
                && blanco.Capas[3].Velocidad != blanco.Capas[4].Velocidad;
            C220("las capas del haz son las del estudio (resplandor, línea rugosa, llamas y dos brillos a distinta velocidad)",
                ordenBien, Efectos.Recetas.HazSolar(cola, punta).NumeroDeCapas + " capas solares · "
                + Efectos.Recetas.HazDeEscarcha(cola, punta).NumeroDeCapas + " capas de escarcha");
            int pintadas = -1;
            bool sinCaida = true;
            try { pintadas = haz.Dibujar(Vector2.Zero, 0f); }
            catch (Exception ex) { sinCaida = false; Registrar("v6.220 · ESTELAS · el haz se cayó sin tarjeta: " + ex.GetType().Name + ": " + ex.Message); }
            C220("el haz se pide dibujar también en el servidor y no se cae (allí no pinta nada)", sinCaida && pintadas == 0,
                "capas pintadas " + pintadas);
            bool estelaSinCaida = true;
            int estelaPintada = -1;
            try
            {
                EstelaPintada e = new EstelaPintada(Efectos.Recetas.EstelaDeBrillo(color));
                e.FijarCamino(_v220Camino);
                estelaPintada = e.Dibujar(Vector2.Zero, 0f) ? 1 : 0;
            }
            catch (Exception ex) { estelaSinCaida = false; Registrar("v6.220 · ESTELAS · la estela se cayó sin tarjeta: " + ex.GetType().Name + ": " + ex.Message); }
            C220("una estela se pide dibujar también en el servidor y no se cae", estelaSinCaida && estelaPintada == 0, "");
        }

        // ── LOS PROYECTILES DE VERDAD ──
        private static void InstalarCongelador220()
        {
            if (_v220CongeladorListo) return;
            MethodInfo m = typeof(Projectile).GetMethod("AI", BindingFlags.Public | BindingFlags.Instance);
            if (m == null) throw new Exception("no se encontró Projectile.AI");
            Action<Action<Projectile>, Projectile> gancho = (orig, self) =>
            {
                if (_v220Congelados.Contains(self.whoAmI)) return;   // el banco lo mueve a mano
                orig(self);
            };
            MonoModHooks.Add(m, gancho);
            _v220CongeladorListo = true;
        }

        private static void NacerProyectiles220()
        {
            string[] clases = SistemaDeEstelas.ClasesRegistradas();
            // v6.233 — 17 clases: las 27 de la v6.224 menos las diez armas de
            // estela que la v6.225 retiró; el Cubo, el Dodecaedro y el
            // Icosaedro Solar siguen en el registro.
            C220("el mod apunta 17 clases de proyectil con su estela (las diez armas de estela de la v6.224 se retiraron en la v6.225)",
                clases.Length == 17 && SistemaDeEstelas.Registradas == 17,
                clases.Length + " clases: " + string.Join(", ", clases));
            string[] sinResolver = SistemaDeEstelas.ClasesSinResolver();
            C220("las 17 clases se encontraron en el contenido del mod", sinResolver.Length == 0 && SistemaDeEstelas.Resueltas == 17,
                "resueltas " + SistemaDeEstelas.Resueltas + (sinResolver.Length > 0 ? " · sin resolver: " + string.Join(", ", sinResolver) : ""));

            InstalarCongelador220();
            int nacidos = 0;
            int avisosAntes = SistemaDeEstelas.Nacimientos;
            int sinAviso = 0;
            for (int i = 0; i < clases.Length; i++)
            {
                ModProjectile contenido;
                if (!ModContent.TryFind<ModProjectile>("AethonMod", clases[i], out contenido)) continue;
                Vector2 sitio = _centro + new Vector2(-320f + 46f * i, -420f);
                int who = Projectile.NewProjectile(Main.player[0].GetSource_FromThis(), sitio, Vector2.Zero, contenido.Type,
                    0, 0f, Main.myPlayer, 0f, 0f, 0f);
                if (who < 0 || who >= Main.maxProjectiles || Main.projectile[who] == null)
                {
                    C220("nació el proyectil de «" + clases[i] + "»", false, "casilla " + who);
                    continue;
                }
                Projectile pr = Main.projectile[who];
                if (SistemaDeEstelas.NacimientosDe(who) < 1) sinAviso++;
                pr.velocity = Vector2.Zero;
                pr.timeLeft = 3600;
                _v220Congelados.Add(who);
                _v220Who.Add(who);
                nacidos++;
                PinturaDeCinta pintura = SistemaDeEstelas.PinturaDe(pr.type);
                C220("«" + clases[i] + "» tiene estela con una máscara del catálogo",
                    SistemaDeEstelas.TieneEstela(pr.type) && Efectos.Mascaras.Ficha(pintura.Mascara) != null && pintura.Ancho > 0f,
                    "tipo " + pr.type + " · máscara " + pintura.Mascara + " · ancho " + F220(pintura.Ancho) + " px");
            }
            C220("nacieron los 17 proyectiles de prueba (una por clase del registro)", nacidos == 17, "nacidos " + nacidos);
            C220("el juego avisó del nacimiento de cada proyectil de prueba (el aviso de nacimientos de la librería)",
                SistemaDeEstelas.Nacimientos == avisosAntes + nacidos && sinAviso == 0 && nacidos == 17,
                "avisos " + avisosAntes + " → " + SistemaDeEstelas.Nacimientos + " · casillas sin aviso " + sinAviso);
            _v220NacidosEn = _tick;
        }

        /// <summary>Nace un proyectil del tipo pedido, quieto y congelado; devuelve su casilla.</summary>
        private static int Nacer220(int tipo, Vector2 lugar)
        {
            int who = Projectile.NewProjectile(Main.player[0].GetSource_FromThis(), lugar, Vector2.Zero, tipo,
                0, 0f, Main.myPlayer, 0f, 0f, 0f);
            if (who < 0 || who >= Main.maxProjectiles || Main.projectile[who] == null) return -1;
            Main.projectile[who].velocity = Vector2.Zero;
            Main.projectile[who].timeLeft = 3600;
            _v220Congelados.Add(who);
            return who;
        }

        /// <summary>La casilla libre más baja (la que el juego reutiliza al nacer un proyectil).</summary>
        private static int CasillaLibre220()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                if (Main.projectile[i] != null && !Main.projectile[i].active) return i;
            }
            return -1;
        }

        private static void Mover220(Vector2 paso)
        {
            for (int i = 0; i < _v220Who.Count; i++)
            {
                Projectile pr = Main.projectile[_v220Who[i]];
                if (pr == null) continue;
                if (!pr.active) continue;
                pr.Center += paso;
                pr.timeLeft = 3600;
            }
            SistemaDeEstelas.Actualizar();
            _v220MovidoEn = Main.GameUpdateCount;
        }

        private static uint _v220MovidoEn;

        private static void ComprobarVuelo220(int tiques, Vector2 paso)
        {
            bool bien = SistemaDeEstelas.Vivas == _v220Who.Count;
            string detalle = "vivas " + SistemaDeEstelas.Vivas;
            int menosPuntos = int.MaxValue, sinPintura = 0;
            for (int i = 0; i < _v220Who.Count; i++)
            {
                Projectile pr = Main.projectile[_v220Who[i]];
                EstelaPintada estela = SistemaDeEstelas.EstelaDe(_v220Who[i]);
                if (pr == null || estela == null) { bien = false; continue; }
                int n = estela.Camino(_v220Camino);
                // la punta del camino es donde está el proyectil ahora
                if (n < 2 || Vector2.Distance(_v220Camino[n - 1], pr.Center) > 0.001f) bien = false;
                if (estela.UltimoEmpuje != _v220MovidoEn) bien = false;   // se empujó en el tique del último movimiento
                if (n < menosPuntos) menosPuntos = n;
                if (Efectos.Mascaras.Ficha(estela.Pintura.Mascara) == null) sinPintura++;
            }
            if (menosPuntos < 24) bien = false;
            if (sinPintura > 0) bien = false;
            C220("las " + _v220Who.Count + " estelas siguieron a sus proyectiles durante " + tiques + " tiques de vuelo", bien,
                detalle + " · puntos de la estela más corta " + menosPuntos + " · avance por tique ("
                + F220(paso.X) + ", " + F220(paso.Y) + ") px");
        }

        private static void Determinismo220()
        {
            PinturaDeCinta p = Efectos.Recetas.EstelaDeFuego(new Color(255, 150, 40));
            EstelaPintada a = new EstelaPintada(p), b = new EstelaPintada(p);
            for (uint i = 0; i < 60; i++)
            {
                Vector2 pos = new Vector2(200f + 7f * i, 300f + 40f * (float)Math.Sin(i * 0.3f));
                a.Empujar(pos, i);
                b.Empujar(pos, i);
            }
            Vector2[] ca = new Vector2[EstelaPintada.MaxPuntos], cb = new Vector2[EstelaPintada.MaxPuntos];
            int na = a.Camino(ca), nb = b.Camino(cb);
            VertexPositionColorTexture[] va = new VertexPositionColorTexture[EstelaPintada.MaxPuntos * 2];
            VertexPositionColorTexture[] vb = new VertexPositionColorTexture[EstelaPintada.MaxPuntos * 2];
            int qa = EstelaPintada.Construir(p, ca, na, new Vector2(13f, 17f), 1.25f, va);
            int qb = EstelaPintada.Construir(p, cb, nb, new Vector2(13f, 17f), 1.25f, vb);
            bool igual = na == nb && qa == qb && qa > 0;
            for (int i = 0; i < qa && igual; i++)
            {
                if (va[i].Position != vb[i].Position || va[i].Color != vb[i].Color
                    || va[i].TextureCoordinate != vb[i].TextureCoordinate) igual = false;
            }
            C220("el mismo camino y la misma pintura dan siempre los mismos vértices (dos veces, punto por punto)",
                igual, na + " puntos · " + qa + " vértices");
        }

        // ── EL VOLCADO PARA EL RENDERIZADOR ──
        private static int Este220(Vector2[] destino, float x0, float y0, float largo, float alto)
        {
            for (int k = 0; k < destino.Length; k++)
            {
                float t = k / (float)(destino.Length - 1);
                destino[k] = new Vector2(x0 + largo * t, y0 + alto * (float)Math.Sin(t * MathHelper.TwoPi));
            }
            return destino.Length;
        }

        private static void VolcarEstela220(StringBuilder sb, string nombre, PinturaDeCinta p, Vector2[] pts, int n, float tiempo)
        {
            VertexPositionColorTexture[] v = new VertexPositionColorTexture[EstelaPintada.MaxPuntos * 2];
            int c = EstelaPintada.Construir(p, pts, n, Vector2.Zero, tiempo, v);
            sb.AppendLine("ESTELA " + nombre);
            string rampa = "-";
            if (p.Degradado != null && p.Degradado.Length > 0)
            {
                rampa = "";
                foreach (Color color in p.Degradado)
                    rampa += (rampa.Length > 0 ? "," : "") + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
            }
            sb.AppendLine("MASCARA " + p.Mascara + " " + (int)p.Tratamiento + " " + (p.Enrollar ? 1 : 0) + " "
                + (p.Pantalla ? 1 : 0) + " " + rampa);
            for (int i = 0; i < c; i++)
            {
                VertexPositionColorTexture q = v[i];
                sb.AppendLine("VERT " + F220(q.Position.X) + " " + F220(q.Position.Y) + " " + q.Color.R + " " + q.Color.G + " "
                    + q.Color.B + " " + q.Color.A + " " + F220(q.TextureCoordinate.X) + " " + F220(q.TextureCoordinate.Y));
            }
            sb.AppendLine("FIN");
        }

        private static void VolcarVertices220()
        {
            Color dorado = new Color(255, 214, 96), cian = new Color(120, 220, 255), naranja = new Color(255, 150, 40);
            Color violeta = new Color(150, 90, 240), azul = new Color(90, 150, 255), blanco = new Color(235, 225, 255);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# VERTICES de la v6.220 — los calcula el propio mod en el servidor (EstelaPintada.Construir)");
            sb.AppendLine("# ESTELA <nombre> / MASCARA <ruta> <tratamiento 0 normal 1 raiz 2 nucleo 3 mapa> <enrollar> <pantalla> <rampa RRGGBB,…> / VERT x y r g b a u v / FIN");
            sb.AppendLine("# tiempo de animacion: 0,7 s · las posiciones ya están en pantalla");
            float tiempo = 0.7f;
            VolcarEstela220(sb, "EstelaDeBrillo", Efectos.Recetas.EstelaDeBrillo(dorado), CaminoEste220(60f, 90f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeBrilloDelgada", Efectos.Recetas.EstelaDeBrilloDelgada(cian), CaminoEste220(490f, 90f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDegradada", Efectos.Recetas.EstelaDegradada(violeta, Color.White, 16f), CaminoEste220(60f, 190f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeFuego", Efectos.Recetas.EstelaDeFuego(naranja), CaminoEste220(490f, 190f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeLava", Efectos.Recetas.EstelaDeLava(new Color(255, 120, 30)), CaminoEste220(60f, 290f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeRayo", Efectos.Recetas.EstelaDeRayo(new Color(190, 230, 255)), CaminoEste220(490f, 290f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeTinta", Efectos.Recetas.EstelaDeTinta(violeta), CaminoEste220(60f, 390f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeHumo", Efectos.Recetas.EstelaDeHumo(violeta), CaminoEste220(490f, 390f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeChispas", Efectos.Recetas.EstelaDeChispas(dorado), CaminoEste220(60f, 490f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaBarrida", Efectos.Recetas.EstelaBarrida(azul), CaminoEste220(490f, 490f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "GotaDeLuzClara", Efectos.Recetas.DeMascara(Mascaras.GotaDeLuzClara, dorado, 20f),
                CaminoEste220(60f, 590f, 330f, 40f), 24, tiempo);
            VolcarEstela220(sb, "EstelaDeBrilloClara", Efectos.Recetas.DeMascara(Mascaras.EstelaDeBrilloClara, cian, 18f),
                CaminoEste220(490f, 590f, 330f, 40f), 24, tiempo);

            HazPorCapas haz = Efectos.Recetas.HazDePlasma(new Vector2(80f, 720f), new Vector2(820f, 720f), naranja);
            int n = haz.Camino.Camino(_v220Camino);
            for (int i = 0; i < haz.Capas.Count; i++)
                VolcarEstela220(sb, "HazDePlasma_capa" + (i + 1), haz.PinturaDeLaCapa(haz.Capas[i]), _v220Camino, n, tiempo);

            string archivo = Path.Combine(Salida, _nombre + "_vertices.txt");
            File.WriteAllText(archivo, sb.ToString());
            FileInfo info = new FileInfo(archivo);
            C220("los vértices de 12 estelas y las 5 capas del haz quedaron volcados para el renderizador",
                info.Exists && info.Length > 1000f, info.Exists ? info.Length + " bytes · " + archivo : "no se escribió " + archivo);
        }

        private static Vector2[] CaminoEste220(float x0, float y0, float largo, float alto)
        {
            Vector2[] camino = new Vector2[24];
            Este220(camino, x0, y0, largo, alto);
            return camino;
        }

        // ── EL PASO DEL BANCO (lo llama Sistema.Paso cada tique) ──
        private const int VUELO220 = 40;

        private static void PasoEstelas220()
        {
            if (_v220Cerrado) return;
            try
            {
                if (_v220Fase == 0)
                {
                    BancoCatalogo220();
                    BancoCurvas220();
                    BancoPixeles220();
                    BancoHistoria220();
                    BancoGeometria220();
                    BancoRecetas220();
                    NacerProyectiles220();
                    _v220Fase = 1;
                    return;
                }
                int t = _tick - _v220NacidosEn;
                Vector2 paso = new Vector2(4f, 0.6f);
                if (t <= VUELO220)
                {
                    Mover220(paso);
                    return;
                }
                if (t == VUELO220 + 1)
                {
                    ComprobarVuelo220(VUELO220, paso);
                    // el teletransporte
                    Projectile brinca = Main.projectile[_v220Who[0]];
                    brinca.Center += new Vector2(5000f, 0f);
                    SistemaDeEstelas.Actualizar();
                    EstelaPintada estela = SistemaDeEstelas.EstelaDe(_v220Who[0]);
                    C220("el proyectil que se teletransporta deja su estela vieja (no se dibuja una raya cruzando la pantalla)",
                        estela != null && estela.Cuenta == 1, "posiciones recordadas " + (estela == null ? -1 : estela.Cuenta));
                    return;
                }
                if (t == VUELO220 + 2)
                {
                    Main.projectile[_v220Who[1]].active = false;
                    SistemaDeEstelas.Actualizar();
                    C220("la estela del proyectil desaparecido se borra",
                        SistemaDeEstelas.EstelaDe(_v220Who[1]) == null && SistemaDeEstelas.Vivas == _v220Who.Count - 1,
                        "vivas " + SistemaDeEstelas.Vivas);
                    // la casilla libre recibe OTRO proyectil: el juego reutiliza la casilla libre más baja
                    int libre = CasillaLibre220();
                    int nacidosAntes = SistemaDeEstelas.NacimientosDe(libre);
                    int avisos = SistemaDeEstelas.Nacimientos;
                    int reusado = Nacer220(Main.projectile[_v220Who[2]].type, _centro + new Vector2(0f, -420f));
                    SistemaDeEstelas.Actualizar();
                    EstelaPintada recienNacida = SistemaDeEstelas.EstelaDe(reusado);
                    C220("la casilla que se libera recibe otro proyectil y su estela nace de cero",
                        libre == _v220Who[1] && reusado == libre && SistemaDeEstelas.Nacimientos == avisos + 1
                        && SistemaDeEstelas.NacimientosDe(reusado) == nacidosAntes + 1
                        && recienNacida != null && recienNacida.Cuenta == 1 && SistemaDeEstelas.Vivas == _v220Who.Count,
                        "casilla libre " + libre + " · casilla del nuevo " + reusado + " · nacimientos de la casilla "
                        + SistemaDeEstelas.NacimientosDe(reusado) + " · puntos " + (recienNacida == null ? -1 : recienNacida.Cuenta)
                        + " · vivas " + SistemaDeEstelas.Vivas);
                    // el caso más escondido: el proyectil muere y en el MISMO tique nace otro IGUAL en su casilla,
                    // cerca de donde estaba el viejo (la regla del teletransporte no sirve aquí: solo vale el aviso de nacimiento)
                    int muerto = _v220Who[3];
                    int tipoViejo = Main.projectile[muerto].type;
                    int cunaVieja = SistemaDeEstelas.NacimientosDe(muerto);
                    float salto = Vector2.Distance(Main.projectile[muerto].Center, _centro + new Vector2(0f, -300f));
                    Main.projectile[muerto].active = false;
                    int libre3 = CasillaLibre220();
                    int gemelo = Nacer220(tipoViejo, _centro + new Vector2(0f, -300f));
                    SistemaDeEstelas.Actualizar();   // una sola vez: para el sistema es el mismo tique
                    EstelaPintada delGemelo = SistemaDeEstelas.EstelaDe(gemelo);
                    C220("si un proyectil muere y en el mismo tique nace otro igual en su casilla, la estela también nace de cero",
                        libre3 == muerto && gemelo == muerto && salto < EstelaPintada.SaltoMaximo
                        && SistemaDeEstelas.NacimientosDe(gemelo) == cunaVieja + 1
                        && delGemelo != null && delGemelo.Cuenta == 1 && SistemaDeEstelas.Vivas == _v220Who.Count,
                        "casilla " + gemelo + " · salto de " + F220(salto) + " px · nacimientos de la casilla "
                        + SistemaDeEstelas.NacimientosDe(gemelo) + " · puntos " + (delGemelo == null ? -1 : delGemelo.Cuenta)
                        + " · vivas " + SistemaDeEstelas.Vivas);
                    return;
                }
                if (t >= VUELO220 + 3)
                {
                    int avisosFlecha = SistemaDeEstelas.Nacimientos;
                    int flecha = Nacer220(ProjectileID.WoodenArrowFriendly, _centro + new Vector2(0f, -700f));
                    SistemaDeEstelas.Actualizar();
                    C220("un proyectil sin receta (una flecha de madera) nace avisado pero no deja estela ni estorba",
                        flecha >= 0 && SistemaDeEstelas.Nacimientos == avisosFlecha + 1
                        && !SistemaDeEstelas.TieneEstela(ProjectileID.WoodenArrowFriendly)
                        && SistemaDeEstelas.EstelaDe(flecha) == null && SistemaDeEstelas.Vivas == _v220Who.Count,
                        "casilla " + flecha + " · vivas " + SistemaDeEstelas.Vivas);
                    Determinismo220();
                    Registrar("v6.220 · ESTELAS · RESUMEN: " + (_v220Bien + _v220Mal) + " comprobaciones · BIEN " + _v220Bien
                        + " · MAL " + _v220Mal + " · resultado: " + (_v220Mal == 0 ? "VERDE" : "ROJO"));
                    VolcarVertices220();
                    _v220Fase = 2;
                    Cerrar220();
                }
            }
            catch (Exception ex)
            {
                C220("el banco de las estelas termina sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar220();
            }
        }
    }
}
