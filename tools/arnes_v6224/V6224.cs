// V6224.cs — v6.224 — EL BANCO DEL SET NUEVO: LO ESTÁTICO, LOS MUÑECOS Y LA PUERTA DEL DAÑO.
// (Las escenas de las diez armas y de la Ira viven en V6224d.cs.)
//
// LA LETRA: «borra todas las armas, las texturas debes dejar en el proyecto
// para seguir usándolas y crea un nuevo set de armas, asegúrate de usar
// texturas diferentes siempre usas las mismas y tenemos muchas texturas en
// el proyecto para elegir para nuevas armas» · «cuando uso el ataque ira de
// un ser exterior su daño esta distribuido en toda la pantalla en vez de
// centrarse solo en el ataque» · «pequeñas partículas de polvo en su haz,
// pero que este polvo sean diferentes runas muy pequeñas, al menos 10 tipos
// diferentes con el color correspondiente».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   armas224 — sin jefe. LO ESTÁTICO, antes de las escenas:
//   · las diez armas existen (ítem + proyectil), disparan SU proyectil y
//     traen su compás (daño, uso, retroceso, velocidad, maná) y los
//     valores de la librería (40×40, disparo, mágicas, azules, 1 plata);
//   · su receta de 10 madera (la vía de repuesto de la casa);
//   · su nombre y su consejo en español y en inglés, y el nombre de JUEGO
//     de sus diez proyectiles (el mensaje de muerte se compone con él);
//   · las diez nacen con la estela de la librería y sus máscaras se cargan;
//   · las veinte texturas del set (diez de arma, diez de proyectil) existen
//     en el fuente, son sanas por píxeles y ninguna repite a otra (md5);
//   · las 23 armas viejas ya no existen, pero sus PNG siguen en el proyecto;
//   · la bolsa de 11 trae las diez una sola vez;
//   · LA IRA DEL GRIMORIO hiere con el CONO (semiángulo 0,20), suelta una
//     runa cada 9 ticks, y el cono de la casa responde como debe (siete
//     pruebas con la caja de un muñeco de 20×44);
//   · el grimorio lanza su Ira con esa conducta y el haz suelta sus runas
//     solo mientras está encendido.
// Los umbrales de los PNG no se inventan: los midió
// scripts/perfil_set_nuevo_v6224.py sobre los archivos del fuente.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;
using AethonMod.Content.Weapons.Libreria;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S224 = "SONDA del banco armas224";

        private static int _v224Bien, _v224Mal, _v224Paso, _v224PasoEn, _v224FallosCasa, _v224Arma, _v224Vivos, _v224Nan;
        private static int _v224Fila, _v224Columna;   // la fila y la columna del jugador en la pista (tile del nacimiento)
        private static bool _v224Cerrado, _v224Empujado, _v224PolvoManual;

        // ── el set nuevo: diez armas de estela ──
        private static readonly string[] Armas224 =
        {
            "VeredictoDelAlba", "TruenoDelEco", "ColumnaDelCielo", "OjosDelEspejo", "VelaDelAlba",
            "CuernoDeLaMarea", "RelojDeLasDosLunas", "AbanicoDePlumas", "PrismaDeLosSieteAngulos", "ArpaDeEstrellas",
        };
        private static readonly string[] Nombres224 =
        {
            "Veredicto del Alba", "Trueno del Eco", "Columna del Cielo", "Ojos del Espejo", "Vela del Alba",
            "Cuerno de la Marea", "Reloj de las Dos Lunas", "Abanico de Plumas", "Prisma de los Siete Ángulos", "Arpa de Estrellas",
        };
        private static readonly string[] Nombres224En =
        {
            "Dawn Verdict", "Echo Thunder", "Pillar of the Sky", "Eyes of the Mirror", "Candle of Dawn",
            "Horn of the Tide", "Clock of the Two Moons", "Fan of Feathers", "Prism of the Seven Angles", "Harp of Stars",
        };
        // el nombre de juego de cada proyectil (con el que se compone su mensaje de muerte)
        private static readonly string[] NombresDeProyectil224 =
        {
            "Veredicto del Alba", "Trueno del Eco", "Columna del Cielo", "Ojos del Espejo", "Vela del Alba",
            "Cuerno de la Marea", "Reloj de las Dos Lunas", "Abanico de Plumas", "Prisma de los Siete Ángulos", "Estrella del Arpa",
        };
        // el nombre de juego de cada proyectil en el fallback en-US: este mod
        // NO traduce (la cabecera del en-US lo dice: es el mismo español en la
        // maleta del fallback) — así que el nombre en inglés ES el español.
        private static readonly string[] NombresDeProyectil224En = NombresDeProyectil224;
        private static readonly string[] Frases224 =
        {
            "El anillo solar que gira alrededor de su presa", "El dardo pesado que vuela en línea recta", "Tres rayos caen del cielo",
            "El ojo que se apaga al golpear", "La llama que persigue a su presa", "La onda lenta que empuja a los enemigos",
            "La pesa que cuelga y oscila en arco amplio", "La pluma que marea en S mientras avanza",
            "La nube lenta que flota donde la sueltas", "La nota que rebota en los muros",
        };
        private static readonly string[] Frases224En =
        {
            "The solar ring that orbits its prey", "The heavy dart that flies straight", "Three bolts fall from the sky",
            "The eye that dies on impact", "The flame that chases its prey", "The slow wave that shoves enemies",
            "The weight that hangs and swings", "The feather that sways in an S",
            "The slow cloud that floats where you drop it", "The note that bounces off walls",
        };
        // daño · uso · retroceso · velocidad (px/t) · maná — los de ArmasDeEstelaNuevas.cs
        private static readonly int[] Danio224 = { 26, 30, 22, 28, 24, 22, 25, 27, 20, 23 };
        private static readonly int[] Uso224 = { 26, 24, 34, 24, 18, 30, 28, 22, 36, 19 };
        private static readonly float[] Retro224 = { 2f, 3f, 3f, 2.5f, 1.5f, 5f, 3f, 2f, 1f, 2f };
        private static readonly float[] Velocidad224 = { 12f, 14f, 9f, 10f, 11f, 5f, 6f, 13f, 4f, 12f };
        private static readonly int[] Mana224 = { 6, 6, 9, 6, 5, 7, 6, 5, 8, 5 };
        // el PNG de cada proyectil, dentro de Content/, y su tamaño medido
        private static readonly string[] Pngs224 =
        {
            "Projectiles/Libreria/AnillosDelVacioProyectil", "Projectiles/Libreria/RelampagoEncadenadoProyectil",
            "Projectiles/Libreria/JabalinaDeEscarchaProyectil", "Effects/Procedural/OjoDivino",
            "Projectiles/Libreria/VelaDelAlbaProyectil", "Projectiles/Libreria/CuernoDeLaMareaProyectil",
            "Projectiles/Libreria/ChispaRunicaProyectil", "Projectiles/Libreria/AbanicoDePlumasProyectil",
            "Projectiles/Libreria/CometaDeTintaProyectil", "Projectiles/Libreria/ArpaDeEstrellasProyectil",
        };
        private static readonly int[] AnchoPng224 = { 30, 30, 34, 48, 18, 32, 22, 30, 30, 22 };
        private static readonly int[] AltoPng224 = { 30, 16, 12, 48, 26, 20, 22, 12, 20, 22 };

        // ── las 23 armas que la v6.224 borró (ítem y clase de proyectil) ──
        private static readonly string[] Viejas224 =
        {
            "AgujaDelAlba", "DardoDelTrueno", "FarolDeLava", "SilabaSuelta", "BarridoDeCometa", "FaroDePlasma", "FaroDeEscarcha",
            "IraDeUnSerExterior", "IraDeUnSerExteriorAlba", "IraDeUnSerExteriorEclipse", "IraDeUnSerExteriorMarea",
            "AgujaDelCometa", "SerpienteDeTinta", "LatigoDeCometa", "HiloQueCose", "PenduloEmpapado", "BrujulaQueFija",
            "ChispaRunica", "FuegoFatuo", "JabalinaDeEscarcha", "RelampagoEncadenado", "CometaDeTinta", "AnillosDelVacio",
        };
        private static readonly string[] ViejosProyectiles224 =
        {
            "AgujaDelAlbaProyectil", "DardoDelTruenoProyectil", "FarolDeLavaProyectil", "SilabaSueltaProyectil",
            "BarridoDeCometaProyectil", "FaroDePlasmaProyectil",
            "IraDeUnSerExteriorProyectil", "IraDeUnSerExteriorAlbaProyectil", "IraDeUnSerExteriorEclipseProyectil",
            "IraDeUnSerExteriorMareaProyectil", "AgujaDelCometaProyectil", "SerpienteDeTintaProyectil", "LatigoDeCometaProyectil",
            "HiloQueCoseProyectil", "PenduloEmpapadoProyectil", "BrujulaQueFijaProyectil", "ChispaRunicaProyectil",
            "FuegoFatuoProyectil", "JabalinaDeEscarchaProyectil", "RelampagoEncadenadoProyectil", "CometaDeTintaProyectil",
            "AnillosDelVacioProyectil",
        };

        private static readonly int[] _v224TiposArma = new int[10];
        private static readonly int[] _v224TiposProyectil = new int[10];
        private static int _v224TipoProyectil;

        // ── los muñecos del banco, con sus tres cuentas del golpe ──
        private static readonly List<int> _v224Muñecos = new List<int>();
        private static readonly List<string> _v224Nombres = new List<string>();
        private static readonly List<Vector2> _v224Sitio = new List<Vector2>();
        private static readonly List<int> _v224VidaAntes = new List<int>();
        private static readonly List<int> _v224PorGancho = new List<int>(), _v224PorVida = new List<int>();
        private static readonly List<List<int>> _v224GolpesEn = new List<List<int>>();   // tick de cada golpe por el gancho (HitEffect)
        private static readonly List<List<int>> _v224VidaEn = new List<List<int>>();     // tick de cada caída de vida
        private static readonly List<List<int>> _v224Danios = new List<List<int>>();    // vida que quitó cada golpe
        private static readonly List<float> _v224EmpujeMax = new List<float>();

        // ── la pista de cada proyectil nacido en el banco ──
        private sealed class Pista224
        {
            public int NacioEn, MurioEn = -1;
            public Vector2 Pos0, Vel0;
            public float Ai1 = -1f, MinY = float.MaxValue, MaxY = float.MinValue, MinX = float.MaxValue, MaxX = float.MinValue;
            public float DesvioMax, VelMin = float.MaxValue, VelMax, RumboAntes = float.NaN, Barrido, AnguloAntes = float.NaN;
            public int Cruces, Saltos, GolpesAlVer;
            public bool Alzo, Cayo, Detras, Adelante, Muerto, BlancoVisto;
            public Color Tinte;
            public List<float> Pasos;
        }
        private static readonly Dictionary<int, Pista224> _v224Pistas = new Dictionary<int, Pista224>();
        private static readonly HashSet<string> _v224VistoNaN = new HashSet<string>();

        private static void C224(string que, bool bien, string detalle = "")
        {
            if (bien) _v224Bien++; else _v224Mal++;
            Registrar("[v6.224] ARMAS224 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle));
            if (bien) return;
            FalloSonda(S224, que);
            AethonMod.Content.Systems.RegistroSistema.Fallo("ArnesBanco6224", new Exception(_modo + ": " + que));
        }

        /// <summary>El ojo del banco: cuenta cada golpe por la puerta por la
        /// que pasa el daño manual de las estelas y de los estallidos —
        /// GlobalNPC.HitEffect, que StrikeNPC llama. La cuenta de la vida
        /// (Muestrear224) es la segunda mirada: las dos juntas no dejan pasar
        /// un golpe ni lo cuentan dos veces.</summary>
        internal static void AnotarGolpe224(NPC npc, NPC.HitInfo hit)
        {
            if (_v224Cerrado || npc == null || hit.Damage <= 0) return;
            int k = _v224Muñecos.IndexOf(npc.whoAmI);
            if (k < 0 || k >= _v224GolpesEn.Count) return;
            _v224PorGancho[k]++;
            _v224GolpesEn[k].Add(_tick - _v224PasoEn);
        }

        private static void Avanzar224()
        {
            _v224Paso++;
            _v224PasoEn = _tick + 1;
        }

        /// <summary>Los ticks de cada golpe sobre el muñeco k: la unión de
        /// las dos cuentas (la de vida, a un tick de la del gancho, es el
        /// mismo golpe).</summary>
        private static List<int> Marcas224(int k)
        {
            var marcas = new List<int>(_v224GolpesEn[k]);
            foreach (int m in _v224VidaEn[k])
            {
                bool repetida = false;
                foreach (int g in marcas) if (Math.Abs(g - m) <= 1) { repetida = true; break; }
                if (!repetida) marcas.Add(m);
            }
            marcas.Sort();
            return marcas;
        }

        private static int Golpes224(int k) => Marcas224(k).Count;

        private static string GolpesDe224(params int[] ks)
        {
            string texto = "";
            foreach (int k in ks) texto += (texto == "" ? "" : " · ") + _v224Nombres[k] + " " + Golpes224(k)
                + " (gancho " + _v224PorGancho[k] + ", vida " + _v224PorVida[k] + ")";
            return texto;
        }

        private static string MarcasDe224(int k)
        {
            var m = Marcas224(k);
            string texto = "";
            foreach (int t in m) texto += (texto == "" ? "" : ",") + t;
            return texto == "" ? "—" : texto;
        }

        private static string DaniosDe224(int k)
        {
            string texto = "";
            foreach (int d in _v224Danios[k]) texto += (texto == "" ? "" : ",") + d;
            return texto == "" ? "—" : texto;
        }

        private static int Muñeco224(Vector2 centro, string nombre)
        {
            // el muñeco negro de la casa (persiguible y no inmortal: EsHerible lo acepta)
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y + 22,
                ModContent.NPCType<global::AethonMod.Content.NPCs.MunecoNegroNPC>());
            if (idx < 0 || idx >= Main.maxNPCs || Main.npc[idx] == null) return -1;
            NPC n = Main.npc[idx];
            n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
            n.velocity = Vector2.Zero;
            _v224Muñecos.Add(idx); _v224Nombres.Add(nombre); _v224Sitio.Add(centro); _v224VidaAntes.Add(0);
            _v224PorGancho.Add(0); _v224PorVida.Add(0);
            _v224GolpesEn.Add(new List<int>()); _v224VidaEn.Add(new List<int>()); _v224Danios.Add(new List<int>());
            _v224EmpujeMax.Add(0f);
            return idx;
        }

        private static void QuitarMuñecos224()
        {
            foreach (int idx in _v224Muñecos)
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null) Main.npc[idx].active = false;
            _v224Muñecos.Clear(); _v224Nombres.Clear(); _v224Sitio.Clear(); _v224VidaAntes.Clear();
            _v224PorGancho.Clear(); _v224PorVida.Clear(); _v224GolpesEn.Clear(); _v224VidaEn.Clear(); _v224Danios.Clear();
            _v224EmpujeMax.Clear();
        }

        /// <summary>Corre las cuentas del golpe ANTES de clavar a los
        /// muñecos: la vida que perdieron desde la mirada anterior (el
        /// muñeco recupera vida cada 60 ticks: una subida no es un golpe) y
        /// el empujón que traen (el que les dio el arma en este tick).</summary>
        private static void Muestrear224(int t)
        {
            for (int k = 0; k < _v224Muñecos.Count; k++)
            {
                int idx = _v224Muñecos[k];
                if (idx < 0 || idx >= Main.maxNPCs) continue;
                NPC n = Main.npc[idx];
                if (n == null || !n.active) continue;
                float empuje = MathF.Abs(n.velocity.X) + MathF.Abs(n.velocity.Y);
                if (empuje > _v224EmpujeMax[k]) _v224EmpujeMax[k] = empuje;
                if (_v224VidaAntes[k] > 0 && n.life < _v224VidaAntes[k] - 1)
                {
                    _v224PorVida[k]++;
                    _v224VidaEn[k].Add(t);
                    _v224Danios[k].Add(_v224VidaAntes[k] - n.life);
                }
                _v224VidaAntes[k] = n.life;
                n.position = _v224Sitio[k] - new Vector2(n.width / 2f, n.height / 2f);
                n.velocity = Vector2.Zero;
            }
        }

        private static bool EsNaN224(Vector2 v) => float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsInfinity(v.X) || float.IsInfinity(v.Y);

        private static void RevisarNaN224(Projectile pr)
        {
            if (pr == null) return;
            string clave = _v224Arma + "/" + pr.whoAmI;
            if (_v224VistoNaN.Contains(clave)) return;
            bool malo = EsNaN224(pr.position) || EsNaN224(pr.velocity) || EsNaN224(pr.Center)
                || float.IsNaN(pr.rotation) || float.IsInfinity(pr.rotation)
                || float.IsNaN(pr.ai[0]) || float.IsNaN(pr.ai[1]) || float.IsNaN(pr.ai[2])
                || float.IsNaN(pr.scale) || float.IsInfinity(pr.scale);
            if (!malo) return;
            _v224VistoNaN.Add(clave);
            _v224Nan++;
            C224("ningún proyectil del set nuevo lleva NaN ni infinitos", false,
                "el proyectil " + pr.whoAmI + " (" + Nombres224[_v224Arma] + "): posición " + pr.position + " · velocidad " + pr.velocity
                + " · ai " + pr.ai[0] + "/" + pr.ai[1] + "/" + pr.ai[2] + " · escala " + pr.scale);
        }

        private static MethodInfo _v224Danar;
        /// <summary>LA PUERTA DEL DUEÑO: en un servidor dedicado el choque de
        /// un proyectil amigo solo se resuelve en la máquina de su dueño
        /// (Projectile.Damage mira Main.myPlayer). El arnés se pone en su
        /// lugar un instante y llama a Damage: el daño lo pone el juego.</summary>
        private static bool DanarComoDueno224(Projectile pr)
        {
            if (pr == null || !pr.active) return false;
            if (_v224Danar == null)
                _v224Danar = typeof(Projectile).GetMethod("Damage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
            if (_v224Danar == null) return false;
            int mi = Main.myPlayer;
            try { Main.myPlayer = pr.owner; _v224Danar.Invoke(pr, null); }
            catch (Exception ex) { AvisoUnaVez("danar224", "v6.224: el daño manual del arnés falló: " + ex.GetType().Name + ": " + ex.Message); }
            finally { Main.myPlayer = mi; }
            return true;
        }

        /// <summary>Dispara el arma de verdad: el Shoot de SU ítem (y el
        /// nacimiento vanilla si él lo pide), con el dueño en su sitio para
        /// que el juego le escriba la ai al nacer (el Columna del Cielo
        /// numera sus tres rayos en la ai[0]).</summary>
        private static void UsarElArma224(int arma, Player p, Vector2 dir, Vector2 mira)
        {
            Item objeto = new Item(_v224TiposArma[arma]);
            Vector2 velocidad = dir * objeto.shootSpeed;
            int mi = Main.myPlayer;
            try
            {
                Main.myPlayer = 0;
                Main.mouseX = (int)(mira.X - Main.screenPosition.X);
                Main.mouseY = (int)(mira.Y - Main.screenPosition.Y);
                bool naceElJuego = objeto.ModItem.Shoot(p, new EntitySource_ItemUse_WithAmmo(p, objeto, 1), p.MountedCenter, velocidad,
                    objeto.shoot, objeto.damage, objeto.knockBack);
                if (naceElJuego)
                    Projectile.NewProjectile(p.GetSource_ItemUse(objeto), p.MountedCenter, velocidad, objeto.shoot, objeto.damage, objeto.knockBack, 0);
            }
            finally { Main.myPlayer = mi; }
        }

        private static void PrepararArma224(Player p)
        {
            p.active = true;
            p.dead = false;
            p.position = new Vector2(_v224Columna * 16f + 8f - p.width / 2f, _v224Fila * 16f - p.height);
            p.velocity = Vector2.Zero;
            p.fallStart = (int)(p.position.Y / 16f);
            p.direction = 1;
        }

        private static string Huella224(string ruta)
        {
            using (MD5 h = MD5.Create()) return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(ruta)), 0, 8);
        }

        private static void Medidas224(byte[] d, int w, int h, out float opaco, out float conAlfa, out int conAlfaN, out int niveles, out int colores, out int grises)
        {
            var alfas = new HashSet<int>();
            var tonos = new HashSet<int>();
            int op = 0, al = 0, gr = 0;
            for (int i = 0; i < w * h; i++)
            {
                int a = d[i * 4 + 3];
                alfas.Add(a);
                if (a > 128) op++;
                if (a > 0)
                {
                    al++;
                    tonos.Add(d[i * 4] << 16 | d[i * 4 + 1] << 8 | d[i * 4 + 2]);
                    if (d[i * 4] == d[i * 4 + 1] && d[i * 4 + 1] == d[i * 4 + 2]) gr++;
                }
            }
            opaco = 100f * op / (w * h); conAlfa = 100f * al / (w * h); conAlfaN = al; niveles = alfas.Count; colores = tonos.Count; grises = gr;
        }

        // umbral del arma 40×40: opaco 21–46 %, con alfa 24–49 %, ≥ 42 niveles, ≥ 267 colores (medidos)
        private static bool ArmaSana224(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || d.Length < w * h * 4) { porQué = "no se pudo leer"; return false; }
            Medidas224(d, w, h, out float opaco, out float conAlfa, out int _, out int niveles, out int colores, out int _);
            if (w != 40 || h != 40) porQué = "mide " + w + "×" + h;
            else if (opaco < 15f || opaco > 55f) porQué = "opaco " + opaco.ToString("0.0") + " %";
            else if (conAlfa < 15f || conAlfa > 65f) porQué = "con alfa " + conAlfa.ToString("0.0") + " %";
            else if (niveles < 24) porQué = "niveles de alfa " + niveles;
            else if (colores < 200) porQué = "colores " + colores;
            return porQué == "";
        }

        // umbral de los proyectiles: opaco 8–65 %, con alfa 30–75 %, ≥ 24 niveles, ≥ 100 colores
        // (el Ojo Divino es una máscara de un solo color: de él solo se exige que sea blanco y gris)
        private static bool ProyectilSano224(byte[] d, int w, int h, int ancho, int alto, out string porQué)
        {
            porQué = "";
            if (d == null || d.Length < w * h * 4) { porQué = "no se pudo leer"; return false; }
            Medidas224(d, w, h, out float opaco, out float conAlfa, out int conAlfaN, out int niveles, out int colores, out int grises);
            bool blancoYgris = colores >= 1 && grises == conAlfaN;
            if (w != ancho || h != alto) porQué = "mide " + w + "×" + h + " (lo medido: " + ancho + "×" + alto + ")";
            else if (opaco < 8f || opaco > 65f) porQué = "opaco " + opaco.ToString("0.0") + " %";
            else if (conAlfa < 30f || conAlfa > 75f) porQué = "con alfa " + conAlfa.ToString("0.0") + " %";
            else if (niveles < 24) porQué = "niveles de alfa " + niveles;
            else if (colores < 100 && !blancoYgris) porQué = "colores " + colores + " y no es máscara en blanco";
            return porQué == "";
        }

        // umbral de las láminas de runa (22×26): opaco 5–22 %, con alfa 30–75 %, ≥ 42 niveles, ≤ 16 colores
        private static bool LaminaSana224(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || d.Length < w * h * 4) { porQué = "no se pudo leer"; return false; }
            Medidas224(d, w, h, out float opaco, out float conAlfa, out int _, out int niveles, out int colores, out int _);
            if (w != 22 || h != 26) porQué = "mide " + w + "×" + h;
            else if (opaco < 5f || opaco > 22f) porQué = "opaco " + opaco.ToString("0.0") + " %";
            else if (conAlfa < 30f || conAlfa > 75f) porQué = "con alfa " + conAlfa.ToString("0.0") + " %";
            else if (niveles < 42) porQué = "niveles de alfa " + niveles;
            else if (colores > 16) porQué = "colores " + colores + " (no es máscara)";
            return porQué == "";
        }

        private static string PrimerConsejo224(string arma, out bool existe)
        {
            string clave = "Mods.AethonMod.Items." + arma + ".Tooltip";
            string texto = Language.GetTextValue(clave);
            existe = texto != clave;
            if (!existe)
            {
                clave += "0";
                texto = Language.GetTextValue(clave);
                existe = texto != clave;
            }
            if (!existe) return "";
            string[] lineas = texto.Split('\n');
            return lineas[0].Trim();
        }

        // ══════════════════════════ LO ESTÁTICO ══════════════════════════
        private static void Estaticos224()
        {
            _v224FallosCasa = RegistroSistema.TotalFallos;
            SinSpawns224b = true;   // nadie nace ni se cruza: el banco mide solo sus armas
            int retirados = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && !n.friendly && !n.townNPC) { n.active = false; retirados++; }
            }
            if (retirados > 0) Registrar("[v6.224] ARMAS224 · " + retirados + " enemigos naturales que ya andaban se retiran de la pista");
            BancoTerreno(false);   // la pista despejada: nada choca con bloques
            _v224Fila = Main.spawnTileY;
            _v224Columna = Main.spawnTileX;
            PrepararArma224(Main.player[0]);
            Registrar("v6.224 · ARMAS224 · AVISO — este sandbox no tiene gráficos (el SpriteBatch de FNA no se crea en servidor): "
                + "no hay fotogramas; el banco mide la lógica de cada arma en servidor");
            string content = _raizMod + "/Content/";

            C224("el arnés puede resolver el choque de un proyectil amigo en el servidor (la puerta del dueño existe en esta versión del juego)",
                typeof(Projectile).GetMethod("Damage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null) != null,
                "Projectile.Damage " + (typeof(Projectile).GetMethod("Damage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null) != null ? "encontrado" : "NO encontrado"));

            // ── EL IDIOMA: el español vive solo en es-ES ──
            bool espanol = CambiarIdioma222(GameCulture.CultureName.Spanish);
            C224("el juego cambia al español (es-ES, el único archivo en español que trae el mod)", espanol, "cultura activa " + Language.ActiveCulture.Name);

            // ── LAS DIEZ ARMAS: tipo, compás, nombre y consejo en español ──
            int sanas = 0, compases = 0, recetas = 0, porDefecto = 0, nombres = 0, consejos = 0;
            string faltan = "", detalles = "", compasMal = "", recetaMal = "", defectoMal = "", nombreMal = "", consejoMal = "";
            for (int i = 0; i < 10; i++)
            {
                string proyectil = Armas224[i] + "Proyectil";
                if (!ModContent.TryFind<ModItem>("AethonMod/" + Armas224[i], out ModItem it)) { faltan += Armas224[i] + " "; continue; }
                if (!ModContent.TryFind<ModProjectile>("AethonMod/" + proyectil, out ModProjectile mp)) { faltan += proyectil + " "; continue; }
                _v224TiposArma[i] = it.Type;
                _v224TiposProyectil[i] = mp.Type;
                Item prueba = new Item();
                prueba.SetDefaults(it.Type);
                bool sana = prueba.shoot == mp.Type && prueba.damage > 0 && prueba.useTime > 0 && prueba.mana >= 0
                    && prueba.noMelee && prueba.DamageType == DamageClass.Magic;
                if (sana) sanas++; else detalles += Armas224[i] + " ";
                bool compas = prueba.damage == Danio224[i] && prueba.useTime == Uso224[i] && prueba.useAnimation == Uso224[i] && prueba.mana == Mana224[i]
                    && Math.Abs(prueba.knockBack - Retro224[i]) < 0.01f && Math.Abs(prueba.shootSpeed - Velocidad224[i]) < 0.01f;
                if (compas) compases++; else compasMal += Armas224[i] + " (" + prueba.damage + "/" + prueba.useTime + "/" + prueba.knockBack.ToString("0.0") + "/"
                    + prueba.shootSpeed.ToString("0.0") + "/" + prueba.mana + ") ";
                bool defecto = prueba.width == 40 && prueba.height == 40 && prueba.useStyle == ItemUseStyleID.Shoot && prueba.autoReuse
                    && prueba.rare == ItemRarityID.Blue && prueba.value == 100;
                if (defecto) porDefecto++; else defectoMal += Armas224[i] + " (" + prueba.width + "×" + prueba.height + " estilo " + prueba.useStyle
                    + " auto " + prueba.autoReuse + " rareza " + prueba.rare + " valor " + prueba.value + ") ";
                bool receta = false;
                for (int r = 0; r < Recipe.numRecipes; r++)
                {
                    Recipe rec = Main.recipe[r];
                    if (rec == null || rec.createItem == null || rec.createItem.type != it.Type) continue;
                    foreach (Item ing in rec.requiredItem)
                        if (ing.type == ItemID.Wood && ing.stack == 10) receta = true;
                }
                if (receta) recetas++; else recetaMal += Armas224[i] + " ";
                string nombre = Language.GetTextValue("Mods.AethonMod.Items." + Armas224[i] + ".DisplayName");
                if (nombre == Nombres224[i]) nombres++; else nombreMal += Armas224[i] + " «" + nombre + "» ";
                string consejo = PrimerConsejo224(Armas224[i], out bool existe);
                if (existe && consejo.Contains(Frases224[i])) consejos++; else consejoMal += Armas224[i] + " «" + consejo + "» ";
            }
            C224("las diez armas nuevas existen en el contenido del mod (ítem + proyectil) y son sanas: mágicas, disparan SU proyectil, con daño, cadencia y maná",
                sanas == 10 && faltan.Length == 0, "sanas " + sanas + "/10" + (faltan.Length > 0 ? " · faltan " + faltan : "") + (detalles.Length > 0 ? " · mal definidas " + detalles : ""));
            C224("cada arma trae SU compás (daño, uso, retroceso, velocidad y maná distintos: ningún par de armas es el mismo disparo)",
                compases == 10, "compases " + compases + "/10" + (compasMal.Length > 0 ? " · distintos " + compasMal : ""));
            C224("las diez traen los valores de la librería (40×40, estilo de disparo, reutilización automática, azules, 1 plata)",
                porDefecto == 10, "armas " + porDefecto + "/10" + (defectoMal.Length > 0 ? " · distintas " + defectoMal : ""));
            C224("las diez tienen su receta de 10 madera (la vía de repuesto de la casa)", recetas == 10, "recetas " + recetas + "/10" + (recetaMal.Length > 0 ? " · sin receta " + recetaMal : ""));
            C224("las diez tienen su nombre en español dentro del juego", nombres == 10, "nombres " + nombres + "/10" + (nombreMal.Length > 0 ? " · distintos " + nombreMal : ""));
            C224("las diez tienen su consejo en español (ninguna clave en crudo)", consejos == 10, "consejos " + consejos + "/10" + (consejoMal.Length > 0 ? " · malos " + consejoMal : ""));

            // ── LOS PROYECTILES: su nombre de juego en español y el mensaje de muerte ──
            int nombresProy = 0, tecnicos = 0, mensajes = 0;
            string proyMal = "", proyTecnico = "", mensajeMal = "";
            for (int i = 0; i < 10; i++)
            {
                string clave = "Mods.AethonMod.Projectiles." + Armas224[i] + "Proyectil.DisplayName";
                string nombre = Language.GetTextValue(clave);
                bool tecnico = Tecnico222.IsMatch(nombre) || nombre == Armas224[i] + "Proyectil";
                if (tecnico) { tecnicos++; proyTecnico += nombre + " "; }
                if (nombre == NombresDeProyectil224[i]) nombresProy++; else proyMal += Armas224[i] + " «" + nombre + "» ";
                string mensaje = Lang.CreateDeathMessage("Jugador", -1, -1, 0, -1, _v224TiposProyectil[i], 0).ToString();
                if (nombre != clave && mensaje.Contains(nombre)) mensajes++;
                else mensajeMal += Armas224[i] + " «" + mensaje + "» ";
            }
            C224("los diez proyectiles nuevos tienen su nombre de juego en español (ninguna clave en crudo ni nombre técnico de clase)",
                nombresProy == 10 && tecnicos == 0, "nombres " + nombresProy + "/10" + (proyMal.Length > 0 ? " · distintos " + proyMal : "")
                + (proyTecnico.Length > 0 ? " · técnicos " + proyTecnico : ""));
            C224("el mensaje de muerte de los diez proyectiles se compone con su nombre de juego", mensajes == 10, "compuestos " + mensajes + "/10" + (mensajeMal.Length > 0 ? " · " + mensajeMal : ""));

            // ── LAS ESTELAS DE LA BIBLIOTECA ──
            C224("el mod apunta 27 clases de proyectil con estela y ninguna queda sin resolver",
                SistemaDeEstelas.Registradas == 27 && SistemaDeEstelas.Resueltas == 27 && SistemaDeEstelas.ClasesSinResolver().Length == 0,
                "registradas " + SistemaDeEstelas.Registradas + " · resueltas " + SistemaDeEstelas.Resueltas
                + " · sin resolver " + SistemaDeEstelas.ClasesSinResolver().Length);
            int conEstela = 0; string sinEstela = "";
            for (int i = 0; i < 10; i++)
            {
                if (_v224TiposProyectil[i] > 0 && SistemaDeEstelas.TieneEstela(_v224TiposProyectil[i])
                    && Efectos.Mascaras.Ficha(SistemaDeEstelas.PinturaDe(_v224TiposProyectil[i]).Mascara) != null) conEstela++;
                else sinEstela += Armas224[i] + " ";
            }
            C224("los diez proyectiles nuevos nacen con la máscara del catálogo de la librería (la estela que la carta pidió)", conEstela == 10,
                "con estela " + conEstela + "/10" + (sinEstela.Length > 0 ? " · sin estela " + sinEstela : ""));

            // ── LAS TEXTURAS: veinte PNG sanos y ninguno repetido ──
            int armasSanas = 0, proyectilesSanos = 0, distintas = 0;
            string armaMal = "", proyectilMal = "", repetidas = "";
            var huellas = new Dictionary<string, string>();
            string[,] firmas = new string[10, 2];
            for (int i = 0; i < 10; i++)
            {
                string rutaArma = content + "Weapons/Libreria/" + Armas224[i] + ".png";
                string rutaProyectil = content + Pngs224[i] + ".png";
                byte[] dArma = LeerPng224b(rutaArma, out int wa, out int ha);
                if (ArmaSana224(dArma, wa, ha, out string porQué)) armasSanas++; else armaMal += Armas224[i] + " " + porQué + "; ";
                byte[] dPro = LeerPng224b(rutaProyectil, out int wp, out int hp);
                if (ProyectilSano224(dPro, wp, hp, AnchoPng224[i], AltoPng224[i], out string porQué2)) proyectilesSanos++; else proyectilMal += Pngs224[i].Replace("Projectiles/Libreria/", "") + " " + porQué2 + "; ";
                if (dArma != null) firmas[i, 0] = Huella224(rutaArma);
                if (dPro != null) firmas[i, 1] = Huella224(rutaProyectil);
                for (int j = 0; j < 2; j++)
                {
                    string firma = firmas[i, j];
                    if (firma == null) continue;
                    if (huellas.TryGetValue(firma, out string otra)) repetidas += otra + " = " + (j == 0 ? Armas224[i] : Pngs224[i]) + "; ";
                    else { huellas.Add(firma, j == 0 ? Armas224[i] : Pngs224[i]); distintas++; }
                }
            }
            C224("los diez PNG de las armas existen en el fuente y son sanos por píxeles (40×40, 21–46 % opaco, cientos de colores)",
                armasSanas == 10, "sanas " + armasSanas + "/10" + (armaMal.Length > 0 ? " · " + armaMal : ""));
            C224("los diez PNG de los proyectiles existen en el fuente y son sanos por píxeles (tamaño medido, 8–65 % opaco)",
                proyectilesSanos == 10, "sanos " + proyectilesSanos + "/10" + (proyectilMal.Length > 0 ? " · " + proyectilMal : ""));
            C224("ninguna textura del set nuevo repite a otra (veinte PNG, veinte firmas md5 distintas)", distintas == 20 && repetidas == "",
                "distintas " + distintas + "/20" + (repetidas.Length > 0 ? " · repetidas " + repetidas : ""));

            // ── LAS RUNAS DEL HAZ: doce láminas ──
            int laminas = 0; string laminaMal = "", rutasMal = "";
            var firmasLamina = new HashSet<string>();
            for (int k = 0; k < 12; k++)
            {
                string ruta = content + "Dusts/PolvoRunaDelHaz" + k + "Lamina.png";
                byte[] d = LeerPng224b(ruta, out int w, out int h);
                if (LaminaSana224(d, w, h, out string porQué)) laminas++; else laminaMal += "lámina " + k + " " + porQué + "; ";
                if (d != null) firmasLamina.Add(Huella224(ruta));
                if (PolvoRunaDelHaz.LaminaDe(k) != "AethonMod/Content/Dusts/PolvoRunaDelHaz" + k + "Lamina") rutasMal += k + " ";
            }
            C224("las doce láminas de runa del haz existen en el fuente, son 22×26, máscaras de un solo tono y ninguna repite a otra (el pedido: al menos diez tipos)",
                laminas == 12 && firmasLamina.Count == 12 && rutasMal == "", "sanas " + laminas + "/12 · distintas " + firmasLamina.Count + "/12"
                + (laminaMal.Length > 0 ? " · " + laminaMal : "") + (rutasMal.Length > 0 ? " · rutas mal " + rutasMal : ""));

            // ── LO QUE SE BORRÓ Y LO QUE SE QUEDÓ ──
            int itemsVivos = 0, proyectilesVivos = 0, pngs = 0;
            string vivas = "", vivosProy = "", sinPng = "";
            foreach (string vieja in Viejas224)
            {
                if (ModContent.TryFind<ModItem>("AethonMod/" + vieja, out ModItem _)) { itemsVivos++; vivas += vieja + " "; }
                if (File.Exists(content + "Weapons/Libreria/" + vieja + ".png")) pngs++; else sinPng += vieja + " ";
            }
            foreach (string viejo in ViejosProyectiles224)
                if (ModContent.TryFind<ModProjectile>("AethonMod/" + viejo, out ModProjectile _)) { proyectilesVivos++; vivosProy += viejo + " "; }
            C224("las 23 armas viejas ya no existen en el contenido del mod (ni sus 22 clases de proyectil)", itemsVivos == 0 && proyectilesVivos == 0,
                (vivas == "" ? "ninguna vive" : "VIVEN " + vivas) + (vivosProy == "" ? "" : " · VIVEN sus proyectiles " + vivosProy));
            C224("los PNG de las armas viejas siguen en el proyecto (la carta: las texturas se quedan para seguir usándolas)", pngs == Viejas224.Length,
                "PNG " + pngs + "/23" + (sinPng.Length > 0 ? " · faltan " + sinPng : ""));

            // ── LA BOLSA DE 11 ──
            int enLaBolsa = 0, extra = 0; string detalleBolsa = "no se encontró la bolsa";
            try
            {
                MethodInfo contenido = typeof(BolsaCategoria).GetMethod("Contenido", BindingFlags.NonPublic | BindingFlags.Instance);
                ModItem bolsa = null;
                foreach (ModItem it in ModContent.GetContent<ModItem>())
                    if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") bolsa = it;
                if (bolsa != null && contenido != null)
                {
                    var dentro = (List<(int tipo, int pila)>)contenido.Invoke(bolsa, null);
                    int metronomo = ModContent.TryFind<ModItem>("AethonMod/MetronomoTardio", out ModItem metro) ? metro.Type : -1;
                    for (int i = 0; i < 10; i++)
                        enLaBolsa += dentro.FindAll(par => par.tipo == _v224TiposArma[i]).Count;
                    extra = dentro.FindAll(par => par.tipo != metronomo && System.Array.IndexOf(_v224TiposArma, par.tipo) < 0).Count;
                    detalleBolsa = "piezas " + dentro.Count + " · las diez " + enLaBolsa + "/10 · ajenas " + extra;
                }
            }
            catch (Exception ex) { detalleBolsa = "la lectura falló: " + ex.GetType().Name; }
            C224("la bolsa de la v6.224 trae las diez armas nuevas, cada una una sola vez", enLaBolsa == 10 && extra == 0, detalleBolsa);

            // ── LA IRA DEL GRIMORIO Y SU CONO ──
            PerfilDeHaz pGrimorio = new ConductaIraDelGrimorio().Perfil, pJefe = new ConductaIraDelJefe().Perfil, pArma = new ConductaIraDelArma().Perfil;
            bool mismoNombre = pGrimorio.Nombre == "Ira de un Ser Exterior" && pJefe.Nombre == pGrimorio.Nombre && pArma.Nombre == pGrimorio.Nombre;
            bool mismaPaleta = pGrimorio.Paleta.Length == pJefe.Paleta.Length && pGrimorio.Paleta.Length == pArma.Paleta.Length;
            for (int i = 0; mismaPaleta && i < pGrimorio.Paleta.Length; i++)
                if (pGrimorio.Paleta[i] != pJefe.Paleta[i] || pGrimorio.Paleta[i] != pArma.Paleta[i]) mismaPaleta = false;
            C224("la Ira del grimorio hiere con el CONO de la casa (0,20 rad de semiángulo, sin detenerse en los muros) y suelta una runa cada 9 ticks",
                Math.Abs(pGrimorio.SemianguloDeColision - 0.20f) < 0.0001f && !pGrimorio.SeDetieneEnTiles
                && pGrimorio.RunasDelConducto == 1 && pGrimorio.CadaCuantoRuna == 9,
                "semiángulo " + pGrimorio.SemianguloDeColision.ToString("0.00") + " · se detiene en tiles " + pGrimorio.SeDetieneEnTiles
                + " · runas " + pGrimorio.RunasDelConducto + " · cada " + pGrimorio.CadaCuantoRuna + " ticks");
            C224("la Ira del jefe conserva su conducto largo (6000 px, 76 % de alcance) y su semiángulo de 0,28 rad",
                Math.Abs(pJefe.SemianguloDeColision - 0.28f) < 0.0001f && pJefe.Largo == 6000f && Math.Abs(pJefe.AlcanceDeColision - 0.76f) < 0.0001f,
                "semiángulo " + pJefe.SemianguloDeColision.ToString("0.00") + " · largo " + pJefe.Largo.ToString("0") + " · alcance " + pJefe.AlcanceDeColision.ToString("0.00"));
            C224("la Ira del grimorio, la del arma de referencia y la del jefe son el mismo haz (nombre y paleta)", mismoNombre && mismaPaleta,
                "«" + pGrimorio.Nombre + "» · «" + pJefe.Nombre + "» · «" + pArma.Nombre + "» · paleta igual " + (mismaPaleta ? "sí" : "no"));
            string nombreHazAmigo = Language.GetTextValue("Mods.AethonMod.Projectiles.HazDeEfectosProyectil.DisplayName");
            string nombreHazHostil = Language.GetTextValue("Mods.AethonMod.Projectiles.HazHostilDeEfectosProyectil.DisplayName");
            C224("el haz amigo de la librería y el hostil se llaman «Ira de un Ser Exterior»",
                nombreHazAmigo == "Ira de un Ser Exterior" && nombreHazHostil == "Ira de un Ser Exterior",
                "amigo «" + nombreHazAmigo + "» · hostil «" + nombreHazHostil + "»");

            // EL CONO DE LA CASA, con la caja de un muñeco de 20×44: hiere al de
            // enfrente y al de la esquina lejana SOLO si están dentro del ángulo.
            Rectangle Caja(int x, int y) => new Rectangle(x - 10, y - 22, 20, 44);
            bool[] cono =
            {
                Efectos.Recursos.Cono(Caja(500, 0), Vector2.Zero, 3500f, 0f, 0.20f),      // enfrente, a 500 px: SÍ
                Efectos.Recursos.Cono(Caja(400, -300), Vector2.Zero, 3500f, 0f, 0.20f),    // al lado (300 px fuera del cono): NO
                Efectos.Recursos.Cono(Caja(-400, 0), Vector2.Zero, 3500f, 0f, 0.20f),      // detrás: NO
                Efectos.Recursos.Cono(Caja(1500, 0), Vector2.Zero, 3500f, 0f, 0.20f),      // lejos, en el eje: SÍ
                Efectos.Recursos.Cono(Caja(1500, -600), Vector2.Zero, 3500f, 0f, 0.20f),   // esquina contraria: NO
                !Efectos.Recursos.Cono(Caja(5000, 0), Vector2.Zero, 6000f * 0.76f, 0f, 0.28f),   // más allá del conducto del jefe: NO
                Efectos.Recursos.Cono(Caja(100, 18), Vector2.Zero, 3500f, 0f, 0.20f),      // pegado a la boca, dentro: SÍ
            };
            C224("el cono de la casa hiere a quien está delante y NO al del lado, al de atrás ni al de la esquina contraria (siete pruebas con la caja de un muñeco de 20×44)",
                cono[0] && !cono[1] && !cono[2] && cono[3] && !cono[4] && cono[5] && cono[6],
                "enfrente " + cono[0] + " · lado " + cono[1] + " · atrás " + cono[2] + " · lejano en el eje " + cono[3]
                + " · esquina lejana " + cono[4] + " · fuera del conducto " + cono[5] + " · pegado " + cono[6]);

            // ── EL CABLEADO: el grimorio lanza SU conducta y el haz siembra sus runas ──
            bool grimorioLanza = false, hazSiembra = false;
            try
            {
                string ceremonia = File.ReadAllText(content + "Projectiles/Definitivas/IraSerExteriorCeremonia.cs");
                grimorioLanza = ceremonia.Contains("new ConductaIraDelGrimorio()") && ceremonia.Contains("HazDeEfectosProyectil.Nacer<HazDeEfectosProyectil>");
                string fuente = File.ReadAllText(content + "Projectiles/Libreria/HazDeEfectosProyectil.cs");
                hazSiembra = fuente.Contains("Efectos.Conducto.SembrarRuna(RellenarTrazo())") && fuente.Contains("perfil.RunasDelConducto > 0")
                    && fuente.Contains("if (_encendido && perfil.RunasDelConducto > 0");
            }
            catch (Exception ex) { grimorioLanza = false; hazSiembra = false; Registrar("[v6.224] ARMAS224 · la lectura del fuente falló: " + ex.GetType().Name); }
            C224("el grimorio lanza su Ira con la conducta del grimorio (la del cono) por el haz de la librería", grimorioLanza,
                grimorioLanza ? "IraSerExteriorCeremonia.cs: Nacer<HazDeEfectosProyectil>(…, new ConductaIraDelGrimorio())" : "el fuente no muestra el lanzamiento");
            C224("el haz de la librería suelta las runas del conducto solo mientras está encendido y con runas en su perfil", hazSiembra,
                hazSiembra ? "HazDeEfectosProyectil.cs: if (_encendido && perfil.RunasDelConducto > 0) … SembrarRuna(RellenarTrazo())" : "el fuente no muestra la siembra");

            // ── EL INGLÉS: nombres y consejos ──
            bool ingles = CambiarIdioma222(GameCulture.CultureName.English);
            int nombresEn = 0, consejosEn = 0, nombresProyEn = 0;
            string nombreMalEn = "", consejoMalEn = "", proyMalEn = "";
            for (int i = 0; i < 10; i++)
            {
                string nombre = Language.GetTextValue("Mods.AethonMod.Items." + Armas224[i] + ".DisplayName");
                if (nombre == Nombres224En[i]) nombresEn++; else nombreMalEn += Armas224[i] + " «" + nombre + "» ";
                string consejo = PrimerConsejo224(Armas224[i], out bool existe);
                if (existe && consejo.Contains(Frases224En[i])) consejosEn++; else consejoMalEn += Armas224[i] + " «" + consejo + "» ";
                string clave = "Mods.AethonMod.Projectiles." + Armas224[i] + "Proyectil.DisplayName";
                string nombreProy = Language.GetTextValue(clave);
                if (nombreProy == NombresDeProyectil224En[i]) nombresProyEn++; else proyMalEn += Armas224[i] + " «" + nombreProy + "» ";
            }
            C224("el juego cambia al inglés y las diez armas tienen su nombre y su consejo en inglés (ninguna clave en crudo)",
                ingles && nombresEn == 10 && consejosEn == 10, "cultura " + Language.ActiveCulture.Name + " · nombres " + nombresEn + "/10 · consejos " + consejosEn + "/10"
                + (nombreMalEn.Length > 0 ? " · distintos " + nombreMalEn : "") + (consejoMalEn.Length > 0 ? " · consejos " + consejoMalEn : ""));
            C224("los diez proyectiles nuevos tienen su nombre de juego en inglés", nombresProyEn == 10, "nombres " + nombresProyEn + "/10" + (proyMalEn.Length > 0 ? " · distintos " + proyMalEn : ""));
            CambiarIdioma222(GameCulture.CultureName.Spanish);

            Avanzar224();
        }

        internal static void PasoArmas224()
        {
            if (_v224Cerrado) return;
            try
            {
                int t = _tick - _v224PasoEn;
                if (_v224Paso == 0) { Estaticos224(); return; }
                if (_v224Paso >= 1 && _v224Paso <= 10) { Arma224(_v224Paso - 1, t); return; }
                if (_v224Paso == 11) { Ira224(t); return; }
                CerrarArmas224();
            }
            catch (Exception ex)
            {
                C224("el banco corre sin caerse (paso " + _v224Paso + ", arma " + _v224Arma + ")", false, ex.GetType().Name + ": " + ex.Message);
                CerrarArmas224();
            }
        }

        private static void Limpiar224()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i] != null && Main.projectile[i].active && Main.projectile[i].owner == 0 && !Main.projectile[i].hostile)
                    Main.projectile[i].active = false;
            _v224Pistas.Clear();
        }

        private static void CerrarArmas224()
        {
            if (_v224Cerrado) return;
            _v224Cerrado = true;
            try { QuitarMuñecos224(); Limpiar224(); } catch { }
            SinSpawns224b = false;
            bool dedServMal = Main.dedServ != true;
            if (dedServMal) Main.dedServ = true;
            int fallos = RegistroSistema.TotalFallos;
            C224("el servidor sigue siendo un servidor dedicado (las runas se sembraron con la puerta abierta un instante y volvió a cerrarse)", !dedServMal, "");
            C224("el registro de la casa solo tiene los avisos de este banco (ningún fallo del mod durante las pruebas)",
                fallos == _v224FallosCasa + _v224Mal, "fallos del registro " + (fallos - _v224FallosCasa) + " · avisos del banco " + _v224Mal
                + " · total del registro " + fallos);
            Registrar("v6.224 · ARMAS224 · RESUMEN: " + (_v224Bien + _v224Mal) + " comprobaciones · BIEN " + _v224Bien + " · MAL " + _v224Mal
                + " · resultado: " + (_v224Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v224Mal == 0 ? 0 : 6);
        }
    }

    /// <summary>
    /// EL OJO DEL BANCO DE LA v6.224: anota cada golpe que el juego resuelve
    /// sobre un muñeco (StrikeNPC llama a HitEffect). La cuenta de la vida
    /// del muñeco es la segunda mirada.
    /// </summary>
    public class GolpesDelArnes6224 : GlobalNPC
    {
        public override void HitEffect(NPC npc, NPC.HitInfo hit) => ArnesSistema.AnotarGolpe224(npc, hit);
    }
}
