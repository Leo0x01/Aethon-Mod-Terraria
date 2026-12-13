// AethonArnes/V6221.cs — EL BANCO DE LA v6.221 (solo sandbox; NUNCA se publica).
//
// LA LETRA: «con lo nuevo crea nuevas armas, luego ponlas en una bolsa y dasela
// al jugador» · «el jefe Aethon Sellado necesita lanzar un número mayor de
// proyectiles» · «el ataque de rayo concentrado debe llegar más lejos».
//
// Dos modos, los dos de servidor (este sandbox no tiene gráficos: el
// SpriteBatch de FNA no se crea, así que no hay fotogramas):
//   armas     — sin jefe: tipos, recetas, textos, estelas, bolsa, entrega real
//               y cada arma con su IA de verdad contra muñecos sujetos.
//   densidad  — con jefe: las tres fases fijadas por vida, los ataques con
//               letras forzados uno a uno, letras nacidas por ataque y fase,
//               la tabla de la fórmula por reflexión y el rayo real del juego
//               (nacido por su propio Spawn) medido con su cono de colisión.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S221 = "SONDA de la v6.221";
        private static int _v221Bien, _v221Mal, _v221FallosCasa;
        private static bool _v221Cerrado, _v221VistaVuelta, _v221Persigue;
        private static bool _v221PintarEstelas;                 // (el Sistema lo mira al dibujar; aquí nunca hay pantalla)
        private static int _v221Paso, _v221PasoEn, _v221Proyectil = -1, _v221PuntosMax;
        private static ModProjectile _v221Mod;
        private static int[] _v221TiposArma = new int[7], _v221TiposProyectil = new int[7];
        private static int _v221TipoBolsa, _v221TipoMuñeco = -1;
        private static readonly List<int> _v221Muñecos = new List<int>();
        private static readonly List<Vector2> _v221Fijo = new List<Vector2>();
        private static readonly long[] _v221MinDe = new long[4];
        private static readonly Vector2[] _v221Camino = new Vector2[256];
        private static MethodInfo _v221Danar;
        private static int _v221Fila, _v221Columna;   // la fila del suelo y la columna del jugador al preparar la pista

        // ── la densidad ──
        private static readonly int[,] _v221Letras = new int[4, 40];     // [fase, ataque]
        private static readonly int[,] _v221FamiliaMax = new int[4, 40];
        private static int _v221FamiliaAhora, _v221Acredita = -1;
        private static int _v221Fase = 1, _v221Indice, _v221Estado, _v221AtaqueDesde, _v221AtaqueObjetivo = -1, _v221Fuerzas, _v221Corrido;
        private static Type _v221TipoFamilia, _v221TipoRayo;
        private static bool _v221RayoMedido;
        private static int _v221Alcance;
        private static readonly int[] AtaquesDensidad221 = { 1, 2, 4, 5, 6, 7, 9, 10, 12, 16, 17, 18 };

        // Los totales de ANTES (el código anterior a la v6.221), solo donde se conocen letra a letra por el código:
        // 1 = 3 ráfagas × (5 letras + 2 cazadoras) · 2 = 14 ondas × 3 brazos · 6 = 14 letras + 2 haces · 10 = 54.
        private static readonly Dictionary<int, int> Antes221 = new Dictionary<int, int> { { 1, 21 }, { 2, 42 }, { 6, 16 }, { 10, 54 } };
        // Lo que DEBE salir en fase 1 · 2 · 3 según los bucles del motor:
        // 1 = 3 ráfagas × (Densos(5) + Densos(2)) · 2 = 14 ondas × brazos × tándem · 6 = Densos(14 o 16) + 2 haces
        // · 10 = 3 anillos + 3 tandas de cazadoras con la densidad de la fase.
        private static readonly Dictionary<int, int[]> Exactas221 = new Dictionary<int, int[]>
            { { 1, new[] { 33, 39, 42 } }, { 2, new[] { 84, 126, 224 } }, { 6, new[] { 23, 27, 34 } }, { 10, new[] { 81, 95, 120 } } };

        private static readonly string[] Armas221 =
            { "AgujaDelAlba", "DardoDelTrueno", "FarolDeLava", "SilabaSuelta", "BarridoDeCometa", "FaroDePlasma", "FaroDeEscarcha" };
        private static readonly string[] Proyectiles221 =
            { "AgujaDelAlbaProyectil", "DardoDelTruenoProyectil", "FarolDeLavaProyectil", "SilabaSueltaProyectil", "BarridoDeCometaProyectil", "FaroDePlasmaProyectil", "FaroDePlasmaProyectil" };
        private static readonly string[] ConEstela221 =
            { "AgujaDelAlbaProyectil", "DardoDelTruenoProyectil", "FarolDeLavaProyectil", "SilabaSueltaProyectil", "BarridoDeCometaProyectil" };

        private static void C221(string que, bool bien, string detalle = "")
        {
            if (bien) _v221Bien++; else _v221Mal++;
            Registrar("v6.221 · " + _modo.ToUpper() + " · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (detalle.Length > 0 ? " · " + detalle : ""));
            if (bien) return;
            FalloSonda(S221, que);
            // El aviso en el registro de la casa: así el veredicto de siempre
            // («registro de la casa: FALLOS=0») también se pone en rojo.
            AethonMod.Content.Systems.RegistroSistema.Fallo("ArnesBanco6221", new Exception(_modo + ": " + que));
        }

        private static Type TipoDeLaCasa221(string nombre)
        {
            foreach (Type t in typeof(global::AethonMod.Content.NPCs.AethonSellado).Assembly.GetTypes())
                if (t.Name == nombre) return t;
            return null;
        }

        /// <summary>El valor de una constante del mod (las const no son propiedades: se lee su valor literal).</summary>
        private static string Constante221(Type tipo, string nombre)
        {
            FieldInfo f = tipo == null ? null : tipo.GetField(nombre, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (f == null) return "?";
            try
            {
                object v = f.GetRawConstantValue();
                return v is float fl ? fl.ToString("0") : v == null ? "?" : v.ToString();
            }
            catch { return "?"; }
        }

        private static void Avanzar221()
        {
            _v221Paso++;
            _v221PasoEn = _tick + 1;   // el siguiente paso empieza en t = 0 (su preparación)
        }

        private static int Nacer221(int tipo, Vector2 lugar, Vector2 velocidad, float ai0 = 0f)
        {
            // LA PUERTA DEL DUEÑO: el juego solo aplica ai0..ai2 al nacer cuando el
            // dueño es el jugador local (en Projectile.NewProjectile la guarda
            // «ai[0] = ai0; ...» está dentro de «if (Owner == Main.myPlayer)»). En el
            // servidor dedicado Main.myPlayer es 255 y el dueño es 0: se presta la
            // identidad local durante la llamada y se devuelve en el finally.
            int mi = Main.myPlayer;
            try
            {
                Main.myPlayer = 0;
                return Projectile.NewProjectile(Main.player[0].GetSource_FromThis(), lugar, velocidad, tipo, 100, 0f, 0, ai0, 0f, 0f);
            }
            finally { Main.myPlayer = mi; }
        }

        /// <summary>
        /// El faro nace por el camino de verdad: el ítem de la librería y su Shoot
        /// (que es quien pasa la variante en ai0). Devuelve la casilla del faro vivo.
        /// </summary>
        private static int LanzarFaro221(int arma, Player p)
        {
            Item objeto = new Item(_v221TiposArma[arma]);
            bool lanzo = true;
            int mi = Main.myPlayer;
            try
            {
                Main.myPlayer = 0;   // la puerta del dueño (véase Nacer221)
                lanzo = objeto.ModItem.Shoot(p, new Terraria.DataStructures.EntitySource_ItemUse_WithAmmo(p, objeto, 1),
                    p.MountedCenter, Vector2.Zero, _v221TiposProyectil[arma], 100, 0f);
            }
            finally { Main.myPlayer = mi; }
            _v221FaroLanzado = !lanzo;   // el ítem lanza él mismo el proyectil y devuelve false
            int nacido = -1;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile f = Main.projectile[i];
                if (f != null && f.active && f.type == _v221TiposProyectil[arma] && f.owner == 0 && f.ModProjectile is FaroDePlasmaProyectil)
                    nacido = i;
            }
            return nacido;
        }

        /// <summary>
        /// El rumbo más despejado para el haz, con el mismo relevo de bloques que hace
        /// el faro (un bloque de 2×2 px cada 16 px). Deja en _v221ClaroFaro cuántos px
        /// quedan despejados en ese rumbo.
        /// </summary>
        private static Vector2 RumboLibre221(Vector2 mano)
        {
            float largo = FaroDePlasmaProyectil.LargoDelHaz;
            Vector2 mejor = -Vector2.UnitY;
            float mejorClaro = -1f;
            // se empieza mirando arriba a la derecha (hacia el cielo) y se da la vuelta
            for (int k = 0; k < 24; k++)
            {
                Vector2 rumbo = Vector2.UnitX.RotatedBy(-MathHelper.PiOver4 + k * MathHelper.TwoPi / 24f);
                float claro = largo;
                for (float d = 32f; d <= largo + 16f; d += 16f)   // una muestra de sobra: el redondeo del ratón
                {
                    if (!Collision.SolidCollision(mano + rumbo * d, 2, 2)) continue;
                    claro = Math.Max(0f, d - 16f);
                    break;
                }
                if (claro > mejorClaro)
                {
                    mejorClaro = claro;
                    mejor = rumbo;
                }
                if (claro >= largo) break;   // el primer rumbo del todo despejado
            }
            _v221ClaroFaro = Math.Min(largo, Math.Max(0f, mejorClaro));
            return mejor;
        }

        private static void Limpiar221()
        {
            foreach (int i in _v221Muñecos)
                if (i >= 0 && i < Main.maxNPCs && Main.npc[i] != null) Main.npc[i].active = false;
            _v221Muñecos.Clear();
            _v221Fijo.Clear();
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i] != null && Main.projectile[i].active) Main.projectile[i].active = false;
        }

        private static void LimpiarHostiles221()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i] != null && Main.projectile[i].active && Main.projectile[i].hostile)
                    Main.projectile[i].active = false;
        }

        private static int Muñeco221(Vector2 centro)
        {
            // El muñeco negro de la casa, con su CENTRO en «centro».
            if (_v221TipoMuñeco < 0)
            {
                foreach (ModNPC m in ModContent.GetContent<ModNPC>())
                    if (m.GetType().Name.IndexOf("MunecoNegro", StringComparison.Ordinal) >= 0) { _v221TipoMuñeco = m.Type; break; }
                if (_v221TipoMuñeco < 0) _v221TipoMuñeco = NPCID.TargetDummy;
            }
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y + 22, _v221TipoMuñeco);
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null)
            {
                NPC n = Main.npc[idx];
                n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
                if (_v221Muñecos.Count < 4) _v221MinDe[_v221Muñecos.Count] = long.MaxValue;
                _v221Muñecos.Add(idx);
                _v221Fijo.Add(n.position);
            }
            else idx = -1;
            return idx;
        }

        // La vida del muñeco la clava su propia IA (9.999.999): se cuenta la vida
        // PERDIDA tick a tick contra la que tenía justo antes del golpe.
        private static readonly long[] _v221VidaAntes = new long[4];

        private static void SujetarMuñecos221()
        {
            for (int k = 0; k < _v221Muñecos.Count; k++)
            {
                NPC n = Main.npc[_v221Muñecos[k]];
                if (n == null || !n.active) continue;
                n.position = _v221Fijo[k];
                n.velocity = Vector2.Zero;
                if (_v221VidaAntes[k] > 0 && n.life < _v221VidaAntes[k] - 1) _v221MinDe[k] = Math.Min(_v221MinDe[k], n.life);
                _v221VidaAntes[k] = n.life;
            }
        }

        private static bool PerdioVida221(int k)
        {
            if (k < 0 || k >= _v221Muñecos.Count) return false;
            NPC n = Main.npc[_v221Muñecos[k]];
            return (n != null && n.active && n.life < n.lifeMax - 1) || _v221MinDe[k] < long.MaxValue;
        }

        private static NPC MuñecoN221(int k)
        {
            if (k < 0 || k >= _v221Muñecos.Count) return null;
            int i = _v221Muñecos[k];
            return i >= 0 && i < Main.maxNPCs ? Main.npc[i] : null;
        }

        private static int Heridos221(int cuantos)
        {
            int n = 0;
            for (int k = 0; k < cuantos; k++) if (PerdioVida221(k)) n++;
            return n;
        }

        // LA PUERTA DEL DUEÑO: el juego solo resuelve el daño de choque de un
        // proyectil amigo en la máquina de su dueño (Main.myPlayer == owner); en
        // un servidor dedicado ese dueño no existe y el choque no hiere a nadie.
        // El arnés abre esa puerta como en el resto de la casa: llama al propio
        // Damage() del juego con el dueño puesto, al final del tick.
        private static bool DanarComoDueno221(Projectile pr)
        {
            if (_v221Danar == null)
                _v221Danar = typeof(Projectile).GetMethod("Damage", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
            if (_v221Danar == null) return false;
            int mi = Main.myPlayer;
            try { Main.myPlayer = pr.owner; _v221Danar.Invoke(pr, null); }
            finally { Main.myPlayer = mi; }
            return true;
        }

        // El canal del jugador de prueba (Item.channel): el juego lo apaga en la
        // actualización del jugador, ANTES de la IA del proyectil; el gancho de
        // abajo lo enciende justo antes de esa IA y lo devuelve apagado al salir.
        internal static Vector2 V221MiraFaro;   // hacia dónde apunta el haz (lo aplica CanalDelArnes6221.PreAI)
        private static Vector2 _v221RumboFaro;  // el rumbo despejado elegido para el haz
        private static float _v221ClaroFaro;    // cuántos px quedan despejados en ese rumbo
        private static bool _v221FaroLanzado;   // el ítem lanzó él mismo su proyectil (su Shoot devuelve false)
        // ── EL LINAJE DE LAS LETRAS (a quién pertenece de verdad cada letra) ──
        private static readonly int[] _v221NacioCampana = new int[Main.maxProjectiles];     // la campaña (ataque forzado) vigente al nacer
        private static readonly bool[] _v221NacioAbierta = new bool[Main.maxProjectiles];   // nació del dios con su ataque abierto
        private static readonly bool[] _v221NacioDelDios = new bool[Main.maxProjectiles];   // nació con el dios por origen
        private static readonly int[] _v221Madre = new int[Main.maxProjectiles];            // la madre proyectil (−1: nació del dios u otro origen)
        private static readonly int[] _v221CampanaAtaque = new int[96];                     // qué ataque forzó cada campaña
        private static readonly int[] _v221CampanaFase = new int[96];                       // en qué fase se forzó cada campaña
        private static int _v221CampanaActual, _v221Ajenas, _v221Jefe = -1;
        private static bool _v221CampanaAbierta;

        internal static bool V221CanalPedida;

        internal static void Canal221(bool encendido)
        {
            FieldInfo campo = typeof(Player).GetField("channel", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (campo == null) return;
            foreach (Player q in Main.player) if (q != null && q.active) campo.SetValue(q, encendido);
        }

        private static int CuentaEnInventario221(Player p, int tipo)
        {
            int n = 0;
            for (int i = 0; i < 58; i++) if (p.inventory[i] != null && p.inventory[i].type == tipo) n += p.inventory[i].stack;
            return n;
        }

        private static int CuentaEnElSuelo221(int tipo)
        {
            int n = 0;
            for (int i = 0; i < Main.maxItems; i++)
                if (Main.item[i] != null && Main.item[i].active && Main.item[i].type == tipo) n += Main.item[i].stack;
            return n;
        }

        private static int[] ConteoDeArmas221(Player p)
        {
            int[] conteo = new int[7];
            for (int i = 0; i < 58; i++)
                for (int k = 0; k < 7; k++)
                    if (p.inventory[i] != null && p.inventory[i].type == _v221TiposArma[k] && _v221TiposArma[k] > 0) conteo[k] += p.inventory[i].stack;
            return conteo;
        }

        private static string Junto221(int[] conteo)
        {
            string s = "";
            foreach (int c in conteo) s += c + " ";
            return s.TrimEnd();
        }

        private static string HeridosTexto221(int cuantos)
        {
            string s = "";
            for (int k = 0; k < cuantos; k++) s += PerdioVida221(k) ? "1" : "0";
            return s;
        }

        private static bool Quemado221(int k, int buff)
        {
            NPC n = MuñecoN221(k);
            return n != null && n.HasBuff(buff);
        }

        // ══════════════════════════ EL MODO «armas» ══════════════════════════

        private static void PasoArmas221()
        {
            if (_v221Cerrado) return;
            try
            {
                int t = _tick - _v221PasoEn;
                if (_v221Paso == 0) { Estaticos221(); Avanzar221(); return; }
                if (_v221Paso == 1) { Entrega221(); Avanzar221(); return; }
                if (_v221Paso == 2) { Bolsa221(); Avanzar221(); return; }
                if (_v221Paso >= 3 && _v221Paso <= 9) { Arma221(_v221Paso - 3, t); return; }
                CerrarArmas221();
            }
            catch (Exception ex)
            {
                C221("el banco de las armas corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                CerrarArmas221();
            }
        }

        private static void Estaticos221()
        {
            _v221FallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            BancoTerreno(false);   // la pista despejada: nada choca con bloques
            // La fila del suelo y la columna del jugador TAL COMO estaban al preparar (el juego
            // mueve su punto de aparición durante la corrida; la pista no se mueve).
            _v221Fila = Main.spawnTileY;
            _v221Columna = Main.spawnTileX;
            for (int k = 0; k < 4; k++) { _v221MinDe[k] = long.MaxValue; _v221VidaAntes[k] = 0; }
            Registrar("v6.221 · ARMAS · AVISO — este sandbox no tiene gráficos (el SpriteBatch de FNA no se crea en servidor): "
                + "no hay fotogramas; el banco mide la lógica de cada arma en servidor");

            int resueltos = 0, conProyectil = 0, conReceta = 0, conTexto = 0;
            string faltan = "";
            for (int i = 0; i < 7; i++)
            {
                if (!ModContent.TryFind<ModItem>("AethonMod/" + Armas221[i], out ModItem it)) { faltan += Armas221[i] + " "; continue; }
                resueltos++;
                _v221TiposArma[i] = it.Type;
                Item prueba = new Item();
                prueba.SetDefaults(it.Type);
                if (ModContent.TryFind<ModProjectile>("AethonMod/" + Proyectiles221[i], out ModProjectile mp))
                {
                    _v221TiposProyectil[i] = mp.Type;
                    if (prueba.shoot == mp.Type && prueba.damage > 0 && prueba.useTime > 0) conProyectil++;
                }
                for (int r = 0; r < Recipe.numRecipes; r++)
                {
                    Recipe rec = Main.recipe[r];
                    if (rec == null || rec.createItem == null || rec.createItem.type != it.Type) continue;
                    foreach (Item ing in rec.requiredItem)
                        if (ing.type == ItemID.Wood && ing.stack == 10) conReceta++;
                }
                string clave = "Mods.AethonMod.Items." + Armas221[i] + ".DisplayName";
                if (Terraria.Localization.Language.GetTextValue(clave) != clave) conTexto++;
            }
            C221("las siete armas de la librería existen en el contenido del mod", resueltos == 7, "resueltas " + resueltos + (faltan.Length > 0 ? " · faltan " + faltan : ""));
            C221("cada arma dispara SU proyectil de la librería con daño y uso propios", conProyectil == 7, "armas " + conProyectil + "/7");
            C221("las siete armas tienen su receta de 10 madera", conReceta == 7, "recetas " + conReceta + "/7");
            C221("las siete armas tienen nombre traducido en el juego", conTexto == 7, "nombres " + conTexto + "/7");

            int estelas = 0;
            foreach (string c in ConEstela221)
            {
                if (!ModContent.TryFind<ModProjectile>("AethonMod/" + c, out ModProjectile mp)) continue;
                if (SistemaDeEstelas.TieneEstela(mp.Type) && Efectos.Mascaras.Ficha(SistemaDeEstelas.PinturaDe(mp.Type).Mascara) != null) estelas++;
            }
            C221("las cinco armas con estela tienen receta propia de la librería (máscara del catálogo)", estelas == 5, "estelas " + estelas + "/5");
            C221("el mod apunta 30 clases de proyectil con estela (14 + 5 de la v6.221 + 10 de la librería combinada + el Metrónomo Tardío de la v6.223) y ninguna queda sin resolver",
                SistemaDeEstelas.Registradas == 30 && SistemaDeEstelas.Resueltas == 30 && SistemaDeEstelas.ClasesSinResolver().Length == 0,
                "registradas " + SistemaDeEstelas.Registradas + " · resueltas " + SistemaDeEstelas.Resueltas);

            // LA BOLSA Y EL COFRE (por reflexión sobre Contenido, que es protected).
            MethodInfo contenido = typeof(BolsaCategoria).GetMethod("Contenido", BindingFlags.NonPublic | BindingFlags.Instance);
            ModItem bolsa = null, maestra = null;
            foreach (ModItem it in ModContent.GetContent<ModItem>())
            {
                if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") bolsa = it;
                if (it.GetType().Name == "BolsaMaestra") maestra = it;
            }
            bool dentroBien = false, enElCofre = false;
            string detalle = "no se encontró la bolsa";
            if (bolsa != null && contenido != null)
            {
                _v221TipoBolsa = bolsa.Type;
                var dentro = (List<(int tipo, int pila)>)contenido.Invoke(bolsa, null);
                int propias = 0;
                foreach (var par in dentro)
                    if (Array.IndexOf(_v221TiposArma, par.tipo) >= 0 && par.pila == 1) propias++;
                dentroBien = dentro.Count == 34 && propias == 7;
                detalle = "dentro " + dentro.Count + " · las siete de la v6.221 " + propias;
                if (maestra != null)
                {
                    var cofre = (List<(int tipo, int pila)>)contenido.Invoke(maestra, null);
                    foreach (var par in cofre) if (par.tipo == bolsa.Type) enElCofre = true;
                }
            }
            C221("la Bolsa de las Armas de Efectos contiene 34 armas (las siete de la v6.221 + las 26 de la v6.222 + el Metrónomo Tardío de la v6.223), las siete antiguas una de cada", dentroBien, detalle);
            C221("la bolsa viaja dentro de la Bolsa Maestra (el cofre de la casa)", enElCofre, maestra == null ? "no se encontró la Bolsa Maestra" : "lista " + (enElCofre ? "sí" : "no"));
        }

        private static void Entrega221()
        {
            Player p = Main.player[0];
            int tipo = _v221TipoBolsa;
            int antes = CuentaEnInventario221(p, tipo) + CuentaEnElSuelo221(tipo);
            var deLaCasa = p.GetModPlayer<global::AethonMod.Content.Players.JugadorDePruebas>();
            int trasEntrar = antes, enInventario = 0, trasSegunda = antes;
            int myViejo = Main.myPlayer, redVieja = Main.netMode;
            try
            {
                Main.myPlayer = 0;
                Main.netMode = 0;
                deLaCasa.OnEnterWorld();
                trasEntrar = CuentaEnInventario221(p, tipo) + CuentaEnElSuelo221(tipo);
                RecogerDelSuelo(p);
                enInventario = CuentaEnInventario221(p, tipo);
                deLaCasa.OnEnterWorld();
                trasSegunda = CuentaEnInventario221(p, tipo) + CuentaEnElSuelo221(tipo);
            }
            finally { Main.myPlayer = myViejo; Main.netMode = redVieja; }
            C221("la Bolsa de las Armas de Efectos nace al entrar al mundo (el gancho real de la casa)", trasEntrar - antes == 1,
                "nacen " + (trasEntrar - antes));
            C221("tras la recogida del juego la bolsa está en el inventario (una)", enInventario == 1, "en inventario " + enInventario);
            C221("entrar al mundo una segunda vez no duplica la bolsa", trasSegunda == trasEntrar, "total " + trasSegunda);
        }

        private static void Bolsa221()
        {
            Player p = Main.player[0];
            ModItem bolsa = null;
            foreach (ModItem it in ModContent.GetContent<ModItem>())
                if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") bolsa = it;
            if (bolsa == null) { C221("la bolsa se puede abrir", false, "no existe"); return; }

            bolsa.RightClick(p);
            int[] primera = ConteoDeArmas221(p);
            bool siete = true;
            foreach (int c in primera) if (c != 1) siete = false;
            C221("abrir la bolsa vacía entrega exactamente las siete armas (una de cada)", siete, "conteo " + Junto221(primera));

            bolsa.RightClick(p);
            int[] segunda = ConteoDeArmas221(p);
            bool sinDuplicar = true;
            for (int k = 0; k < 7; k++) if (segunda[k] != 1) sinDuplicar = false;
            C221("abrir la bolsa otra vez no duplica ninguna arma", sinDuplicar, "conteo " + Junto221(segunda));

            int quitada = -1;
            for (int i = 0; i < 58; i++)
                if (p.inventory[i] != null && p.inventory[i].type == _v221TiposArma[3] && _v221TiposArma[3] > 0) { p.inventory[i].TurnToAir(); quitada = 3; break; }
            bolsa.RightClick(p);
            int[] tercera = ConteoDeArmas221(p);
            C221("al perder una de las armas, la bolsa devuelve solo esa", quitada == 3 && tercera[3] == 1 && Junto221(tercera) == Junto221(segunda),
                "conteo " + Junto221(tercera));
        }

        private static void Arma221(int arma, int t)
        {
            Player p = Main.player[0];
            Vector2 origen = p.Center + new Vector2(0f, -160f);
            bool esFaro = arma >= 5;
            int espera = new[] { 40, 50, 70, 120, 210, 45, 45 }[arma];
            if (t == 0)
            {
                Limpiar221();
                _v221VistaVuelta = _v221Persigue = false;
                _v221Proyectil = -1;
                _v221Mod = null;
                _v221PuntosMax = 0;
                for (int k = 0; k < 4; k++) { _v221MinDe[k] = long.MaxValue; _v221VidaAntes[k] = 0; }
                V221CanalPedida = false;
                switch (arma)
                {
                    case 0:
                        for (int k = 0; k < 3; k++) Muñeco221(origen + new Vector2(260f + 100f * k, 0f));
                        _v221Proyectil = Nacer221(_v221TiposProyectil[0], origen, new Vector2(26f, 0f));
                        break;
                    case 1:
                        Muñeco221(origen + new Vector2(280f, 0f));
                        Muñeco221(origen + new Vector2(400f, 0f));
                        Muñeco221(origen + new Vector2(530f, 0f));
                        _v221Proyectil = Nacer221(_v221TiposProyectil[1], origen, new Vector2(21f, 0f));
                        break;
                    case 2:
                        Muñeco221(origen + new Vector2(0f, 110f));
                        Muñeco221(origen + new Vector2(80f, 110f));
                        Muñeco221(origen + new Vector2(230f, 110f));
                        _v221Proyectil = Nacer221(_v221TiposProyectil[2], origen + new Vector2(0f, -20f), new Vector2(0f, 3f));
                        break;
                    case 3:
                        // LA PRUEBA DURA: la sílaba sale hacia ARRIBA y el enemigo está de lado.
                        Muñeco221(origen + new Vector2(330f, 0f));
                        _v221Proyectil = Nacer221(_v221TiposProyectil[3], origen, new Vector2(0f, -13f));
                        break;
                    case 4:
                        Muñeco221(p.MountedCenter + new Vector2(0f, -40f) + new Vector2(240f, 0f));
                        _v221Proyectil = Nacer221(_v221TiposProyectil[4], p.MountedCenter + new Vector2(0f, -40f), new Vector2(20f, 0f));
                        break;
                    default:
                    {
                        // EL JUGADOR DE PIE: el jugador de prueba del arnés nace hundido
                        // en la fila del suelo; para el haz se le pone con los pies sobre
                        // la pista (como estaría en el juego), y ahí se le sujeta.
                        p.position = new Vector2(_v221Columna * 16f + 8f - p.width / 2f, _v221Fila * 16f - p.height);
                        p.velocity = Vector2.Zero;
                        p.fallStart = (int)(p.position.Y / 16f);
                        // LA MIRA: el juego vuelve a colocar el ratón al empezar cada
                        // fotograma (en el servidor no hay ratón y el haz salía siempre
                        // hacia la izquierda, a veces contra el terreno). El banco busca
                        // el rumbo despejado desde la mano y lo aplica justo antes de la
                        // IA del faro (CanalDelArnes6221.PreAI); el muñeco se pone EN el
                        // haz que el propio faro traza (4 ticks más tarde).
                        _v221RumboFaro = RumboLibre221(p.MountedCenter);
                        V221MiraFaro = p.MountedCenter + _v221RumboFaro * 400f;
                        V221CanalPedida = true;
                        _v221Proyectil = LanzarFaro221(arma, p);
                        break;
                    }
                }
                if (_v221Proyectil >= 0 && _v221Proyectil < Main.maxProjectiles && Main.projectile[_v221Proyectil] != null)
                {
                    _v221Mod = Main.projectile[_v221Proyectil].ModProjectile;
                    Registrar("v6.221 · ARMAS · MEDIDA — " + Armas221[arma] + " nace en (" + Main.projectile[_v221Proyectil].Center.X.ToString("0") + ", "
                        + Main.projectile[_v221Proyectil].Center.Y.ToString("0") + ") · muñecos en "
                        + string.Join(" | ", _v221Fijo.ConvertAll(v => "(" + (v.X + 10).ToString("0") + ", " + (v.Y + 22).ToString("0") + ")")));
                }
                return;
            }

            // LA ESPERA: la IA de verdad corre tick a tick; aquí solo se mira.
            Projectile vivo = _v221Proyectil >= 0 && _v221Proyectil < Main.maxProjectiles ? Main.projectile[_v221Proyectil] : null;
            if (esFaro)
            {
                // el jugador de pie se queda quieto mientras dura el haz
                p.position = new Vector2(_v221Columna * 16f + 8f - p.width / 2f, _v221Fila * 16f - p.height);
                p.velocity = Vector2.Zero;
                if (t == 4 && vivo != null && vivo.active && _v221Muñecos.Count == 0)
                {
                    // el muñeco EN el haz real: 376 px más allá del núcleo (a 400 px de la mano),
                    // o más cerca si el terreno despeja menos
                    Vector2 rumbo = vivo.rotation.ToRotationVector2();
                    float aLoLargo = Math.Min(376f, Math.Max(120f, _v221ClaroFaro - 40f));
                    Muñeco221(vivo.Center + rumbo * aLoLargo);
                    Registrar("v6.221 · ARMAS · MEDIDA — el haz del " + Armas221[arma] + " apunta a (" + rumbo.X.ToString("0.00") + ", "
                        + rumbo.Y.ToString("0.00") + ") · variante ai0 " + vivo.ai[0] + " · despejado " + _v221ClaroFaro.ToString("0")
                        + " px · muñeco a " + aLoLargo.ToString("0") + " px del núcleo");
                }
            }
            SujetarMuñecos221();
            SistemaDeEstelas.Actualizar();
            if (vivo != null && vivo.active)
            {
                if (!esFaro) DanarComoDueno221(vivo);   // la puerta del dueño (véase arriba)
                EstelaPintada estela = SistemaDeEstelas.EstelaDe(vivo.whoAmI);   // la librería borra la estela al morir el proyectil: se mira vivo
                if (estela != null) _v221PuntosMax = Math.Max(_v221PuntosMax, estela.Camino(_v221Camino));
            }
            if (_v221Mod is SilabaSueltaProyectil silaba && silaba.Persigue) _v221Persigue = true;
            if (_v221Mod is BarridoDeCometaProyectil cometa && cometa.Vuelve) _v221VistaVuelta = true;

            int fallosAhora = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            int esperados = _v221FallosCasa + _v221Mal;   // los avisos que este banco ha puesto él mismo no cuentan

            if (esFaro)
            {
                if (t == espera)
                {
                    Projectile pr = vivo;
                    FaroDePlasmaProyectil faro = _v221Mod as FaroDePlasmaProyectil;
                    bool escarcha = arma == 6;
                    C221("el " + Armas221[arma] + " corre sin avisar al registro de la casa", fallosAhora == esperados,
                        "fallos " + fallosAhora + " · esperados " + esperados);
                    bool golpeo = faro != null && faro.VecesQueGolpeo >= 2;
                    bool herido = PerdioVida221(0);
                    bool conBuff = Quemado221(0, escarcha ? BuffID.Frostburn : BuffID.OnFire);
                    float largo = faro == null ? 0f : faro.LargoActual;
                    C221("el " + Armas221[arma] + " hiere por el haz cada 10 t (sin proyectil de choque)", golpeo && herido && pr != null && pr.active,
                        "golpes " + (faro == null ? 0 : faro.VecesQueGolpeo) + " · herido " + (herido ? "sí" : "no") + " · haz vivo " + (pr != null && pr.active ? "sí" : "no"));
                    C221("el " + Armas221[arma] + (escarcha ? " deja Escarcha" : " deja Fuego") + " a su blanco", conBuff, "buff " + (conBuff ? "sí" : "no"));
                    float largoEsperado = Math.Min(FaroDePlasmaProyectil.LargoDelHaz, _v221ClaroFaro);
                    C221("el haz mide 720 px con el cielo despejado o se corta en el primer bloque sólido", Math.Abs(largo - largoEsperado) < 1f,
                        "largo " + largo.ToString("0") + " · despejado " + _v221ClaroFaro.ToString("0"));
                    int variante = escarcha ? FaroDePlasmaProyectil.VarianteEscarcha : FaroDePlasmaProyectil.VariantePlasma;
                    C221("el " + Armas221[arma] + " nace con SU variante (ai0 = " + variante + ") por el Shoot real del ítem",
                        pr != null && pr.active && pr.ai[0] == variante && _v221FaroLanzado,
                        "ai0 " + (pr == null ? "?" : pr.ai[0].ToString()) + " · el ítem lanzó su proyectil " + (_v221FaroLanzado ? "sí" : "no"));
                    V221CanalPedida = false;   // el jugador suelta el botón
                    return;
                }
                if (t == espera + 6)
                {
                    Projectile pr = _v221Proyectil >= 0 && _v221Proyectil < Main.maxProjectiles ? Main.projectile[_v221Proyectil] : null;
                    C221("el " + Armas221[arma] + " se apaga cuando el jugador suelta el botón", pr == null || !pr.active,
                        "a 6 t de soltar: " + (pr == null || !pr.active ? "apagado" : "sigue activo"));
                    Avanzar221();
                    return;
                }
                if (t > espera + 6) Avanzar221();
                return;
            }

            if (t < espera) return;
            Projectile v = vivo;
            bool activo = v != null && v.active;
            string heridos = HeridosTexto221(3);
            switch (arma)
            {
                case 0:
                {
                    C221("la Aguja del Alba corre sin avisar al registro de la casa", fallosAhora == esperados, "fallos " + fallosAhora + " · esperados " + esperados);
                    C221("la Aguja del Alba atraviesa a tres enemigos", PerdioVida221(0) && PerdioVida221(1) && PerdioVida221(2),
                        "heridos " + heridos + " · posición de la aguja " + (v == null ? "—" : v.Center.ToString()));
                    break;
                }
                case 1:
                {
                    C221("el Dardo del Trueno corre sin avisar al registro de la casa", fallosAhora == esperados, "fallos " + fallosAhora + " · esperados " + esperados);
                    int saltos = _v221Mod is DardoDelTruenoProyectil d ? d.SaltosDados : -1;
                    C221("el Dardo del Trueno hiere al blanco y salta a otros dos (cadena de 2 saltos)",
                        Heridos221(3) == 3 && saltos == 2, "saltos " + saltos + " · heridos " + heridos + " · posición del dardo " + (v == null ? "—" : v.Center.ToString()));
                    break;
                }
                case 2:
                {
                    C221("el Farol de Lava corre sin avisar al registro de la casa", fallosAhora == esperados, "fallos " + fallosAhora + " · esperados " + esperados);
                    bool exploto = _v221Mod is FarolDeLavaProyectil farol && farol.Exploto;
                    C221("el Farol de Lava explota: hiere y quema a los dos cercanos (dentro de 96 px) y no alcanza al tercero (a 230 px)",
                        exploto && Heridos221(2) == 2 && !PerdioVida221(2) && Quemado221(0, BuffID.OnFire) && Quemado221(1, BuffID.OnFire) && !Quemado221(2, BuffID.OnFire),
                        "estalló " + (exploto ? "sí" : "no") + " · heridos " + heridos + " · quemados " + (Quemado221(0, BuffID.OnFire) ? "1" : "0")
                        + (Quemado221(1, BuffID.OnFire) ? "1" : "0") + (Quemado221(2, BuffID.OnFire) ? "1" : "0"));
                    break;
                }
                case 3:
                {
                    C221("la Sílaba Suelta corre sin avisar al registro de la casa", fallosAhora == esperados, "fallos " + fallosAhora + " · esperados " + esperados);
                    C221("la Sílaba Suelta persigue y alcanza a un enemigo aunque salga en perpendicular", _v221Persigue && PerdioVida221(0),
                        "persigue " + (_v221Persigue ? "sí" : "no") + " · herido " + (PerdioVida221(0) ? "sí" : "no") + " · viva al final " + (activo ? "sí" : "no")
                        + " · posición " + (v == null ? "—" : v.Center.ToString()));
                    break;
                }
                case 4:
                {
                    C221("el Barrido de Cometa corre sin avisar al registro de la casa", fallosAhora == esperados, "fallos " + fallosAhora + " · esperados " + esperados);
                    bool enMano = !activo || Vector2.Distance(v.Center, p.MountedCenter) < 48f;
                    C221("el Barrido de Cometa sale, hiere, vuelve y regresa a la mano", _v221VistaVuelta && enMano && PerdioVida221(0),
                        "volvió " + (_v221VistaVuelta ? "sí" : "no") + " · en mano " + (enMano ? "sí" : "no") + " · herido " + (PerdioVida221(0) ? "sí" : "no"));
                    break;
                }
            }
            C221("la " + Armas221[arma] + " deja estela de la librería con camino propio (2 o más puntos mientras vuela)", _v221PuntosMax >= 2, "puntos " + _v221PuntosMax);
            Avanzar221();
        }

        private static void CerrarArmas221()
        {
            if (_v221Cerrado) return;
            _v221Cerrado = true;
            V221CanalPedida = false;
            try { Canal221(false); Limpiar221(); } catch { }
            int fallos = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            C221("el registro de la casa solo tiene los avisos de este banco (ninguna prueba hizo saltar el suyo)",
                fallos == _v221FallosCasa + _v221Mal, "fallos " + fallos + " · al empezar " + _v221FallosCasa + " · avisos del banco " + _v221Mal);
            Registrar("RESUMEN: " + (_v221Bien + _v221Mal) + " comprobaciones · BIEN " + _v221Bien + " · MAL " + _v221Mal
                + " · resultado: " + (_v221Mal == 0 ? "VERDE" : "ROJO"));
            Informe(null);
            Terminar(_v221Mal == 0 ? 0 : 6);
        }

        // ══════════════════════════ EL MODO «densidad» ══════════════════════════

        private static int FaseDeVida221(NPC dios)
        {
            if (dios == null || dios.lifeMax <= 0) return 1;
            float frac = (float)dios.life / dios.lifeMax;
            return frac <= 0.33f ? 3 : frac <= 0.66f ? 2 : 1;
        }

        private static void FijarFase221(NPC jefe, int fase)
        {
            jefe.life = (int)(jefe.lifeMax * (fase == 1 ? 1f : fase == 2 ? 0.5f : 0.2f));
        }

        private static int FamiliaViva221()
        {
            int n = 0;
            if (_v221TipoFamilia == null) return 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr != null && pr.active && pr.ModProjectile != null && _v221TipoFamilia.IsInstanceOfType(pr.ModProjectile)) n++;
            }
            return n;
        }

        // Lo llama Medir (Sistema.cs) en cuanto nace un proyectil hostil: suma la
        // letra de la familia al ataque forzado que está corriendo.
        /// <summary>Lo llama el gancho de nacimiento: de quién nace el proyectil y con qué ataque abierto.</summary>
        internal static void AnotarNacimiento221(Projectile proyectil, Terraria.DataStructures.IEntitySource origen)
        {
            int i = proyectil.whoAmI;
            if (i < 0 || i >= Main.maxProjectiles) return;
            _v221NacioCampana[i] = _v221CampanaActual;
            _v221NacioAbierta[i] = false;
            _v221NacioDelDios[i] = false;
            _v221Madre[i] = -1;
            if (!(origen is Terraria.DataStructures.EntitySource_Parent padre) || padre.Entity == null) return;
            if (padre.Entity is Projectile madre) _v221Madre[i] = madre.whoAmI;
            else if (padre.Entity is NPC dios && dios.whoAmI == _v221Jefe)
            {
                // La raíz solo cuenta si el ataque forzado estaba CORRIENDO en ese
                // instante (se mira aquí, en el nacimiento, sin esperar al paso del banco).
                int ataque = _v221CampanaAtaque[_v221CampanaActual];
                bool corre = _v221CampanaAbierta
                    && global::AethonMod.Content.NPCs.AethonSellado.EstadoDivino == ataque
                    && global::AethonMod.Content.NPCs.AethonSellado.RugidoSelladoActivo == 0;
                _v221NacioDelDios[i] = true;
                _v221NacioAbierta[i] = corre;
            }
        }

        /// <summary>La campaña a la que pertenece una letra por linaje (−1: de nadie).</summary>
        private static int CampanaDeLaLetra221(int i)
        {
            for (int salto = 0; salto < 16; salto++)
            {
                if (i < 0 || i >= Main.maxProjectiles) return -1;
                if (_v221NacioAbierta[i]) return _v221NacioCampana[i];   // la raíz: la parió el dios con el ataque abierto
                if (_v221NacioDelDios[i]) return -1;                     // la parió el dios en el respiro
                i = _v221Madre[i];
            }
            return -1;
        }

        private static void Acreditar221(NPC dios, int ataque, ModProjectile mod)
        {
            if (mod == null) return;
            if (_v221TipoFamilia == null || !_v221TipoFamilia.IsInstanceOfType(mod)) return;
            int campana = CampanaDeLaLetra221(mod.Projectile.whoAmI);
            if (campana <= 0 || campana >= _v221CampanaAtaque.Length) { _v221Ajenas++; return; }
            _v221Letras[_v221CampanaFase[campana], _v221CampanaAtaque[campana]]++;
        }

        private static void AbrirAtaque221(NPC jefe)
        {
            int ataque = AtaquesDensidad221[_v221Indice];
            // LA ARENA LIMPIA: en el respiro el dios suelta un ataque suyo (el
            // Portal Trío, por ejemplo) y sus portales siguen escupiendo letras
            // de la familia durante el ataque que se fuerza después. Se apagan
            // sin pasar por Kill (sin estallidos) para que lo que nazca de aquí
            // en adelante sea solo del ataque forzado.
            LimpiarHostiles221();
            ForzarAtaque(jefe, ataque);
            // LA CAMPAÑA: desde aquí lo que pare el dios es de este ataque, hasta que se cierre
            _v221CampanaActual++;
            if (_v221CampanaActual >= _v221CampanaAtaque.Length) _v221CampanaActual = 1;
            _v221CampanaAtaque[_v221CampanaActual] = ataque;
            _v221CampanaFase[_v221CampanaActual] = _v221Fase;
            _v221CampanaAbierta = true;
            _v221AtaqueObjetivo = ataque;
            _v221Fuerzas = 1;
            _v221Corrido = 0;
            _v221Acredita = ataque;   // desde aquí todo lo que nazca es del ataque forzado
            _v221AtaqueDesde = _tick;
            _v221PasoEn = _tick;
            _v221Estado = 1;
        }

        private static void CerrarAtaque221(NPC jefe)
        {
            _v221CampanaAbierta = false;   // lo que pare el dios de aquí en adelante (su ataque natural) ya no es del ataque forzado
            _v221Acredita = -1;
            LimpiarHostiles221();
            _v221Indice++;
            _v221PasoEn = _tick;
            if (_v221Indice >= AtaquesDensidad221.Length)
            {
                if (_v221Fase >= 3) { _v221Estado = 3; return; }
                _v221Fase++;
                FijarFase221(jefe, _v221Fase);
                _v221Indice = 0;
                _v221Estado = 2;      // el dios anuncia la fase nueva y luego se fuerza el primer ataque
                return;
            }
            _v221Estado = 4;          // el respiro: lo que suelte el ataque siguiente no se acredita a nadie
        }

        private static void Formula221()
        {
            MethodInfo densos = null;
            foreach (MethodInfo m in typeof(global::AethonMod.Content.NPCs.AethonSellado).GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static))
                if (m.Name == "Densos" && m.GetParameters().Length == 2) densos = m;
            if (densos == null) { C221("la tabla de la densidad (Densos) se puede leer", false, "método no encontrado"); return; }
            // La tabla esperada, escrita aparte del mod: tamaño de tanda y lo que debe salir en fase 1, 2 y 3
            // (redondeo de tamaño × 1,5 · 1,75 · 2, nunca menos de una letra más).
            int[,] tabla = {
                { 3, 5, 5, 6 }, { 5, 8, 9, 10 }, { 2, 3, 4, 4 }, { 14, 21, 25, 28 }, { 16, 24, 28, 32 }, { 6, 9, 11, 12 },
                { 8, 12, 14, 16 }, { 20, 30, 35, 40 }, { 12, 18, 21, 24 }, { 4, 6, 7, 8 }, { 10, 15, 18, 20 }, { 9, 14, 16, 18 } };
            int mal = 0;
            var visto = new StringBuilder();
            for (int f = 0; f < tabla.GetLength(0); f++)
            {
                int c = tabla[f, 0];
                int d1 = (int)densos.Invoke(null, new object[] { 1.5f, c });
                int d2 = (int)densos.Invoke(null, new object[] { 1.75f, c });
                int d3 = (int)densos.Invoke(null, new object[] { 2f, c });
                if (d1 != tabla[f, 1] || d2 != tabla[f, 2] || d3 != tabla[f, 3]) mal++;
                if (d1 <= c || d3 <= c || d1 > d2 || d2 > d3) mal++;
                visto.Append(c).Append("→").Append(d1).Append("·").Append(d2).Append("·").Append(d3).Append("  ");
            }
            C221("cada tanda del dios crece con la fase y nunca baja de una letra más (12 tamaños × 3 fases, contra la tabla escrita aparte)",
                mal == 0, "filas mal " + mal + " · " + visto.ToString().TrimEnd());
        }

        private static void Multiplicador221(NPC jefe)
        {
            MethodInfo densidadDe = null;
            foreach (MethodInfo m in typeof(global::AethonMod.Content.NPCs.AethonSellado).GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static))
                if (m.Name == "DensidadDe" && m.GetParameters().Length == 1) densidadDe = m;
            if (densidadDe == null) { C221("el multiplicador de la fase se puede leer", false, "método no encontrado"); return; }
            float esperado = _v221Fase == 1 ? 1.5f : _v221Fase == 2 ? 1.75f : 2f;
            float real = (float)densidadDe.Invoke(null, new object[] { jefe });
            C221("en la fase " + _v221Fase + " el multiplicador del dios es ×" + esperado.ToString("0.00") + " (vida "
                + (100f * jefe.life / jefe.lifeMax).ToString("0") + " %)", Math.Abs(real - esperado) < 0.001f, "medido ×" + real.ToString("0.00"));
        }

        private static string PruebaDelRayo221(Projectile pr, out bool cerca, out bool nuevo, out bool lejos, out bool lateral, out int alcance)
        {
            // v6.222 — EL CONO ESTRECHO DE LA CASA VUELVE AL HAZ DEL DIOS: el
            // motor nuevo hería por silueta completa (medido: 6098 px de
            // alcance · 967 px de lado a 3000 px) y la v6.221 hería con un cono
            // de 0,28 rad y 4560 px. El perfil declara SemianguloDeColision y
            // el conducto dibuja lo mismo de siempre; el banco mide el CONO.
            Vector2 dir = pr.rotation.ToRotationVector2(), ladoV = new Vector2(-dir.Y, dir.X);
            MethodInfo col = _v221TipoRayo.GetMethod("Colliding", BindingFlags.Public | BindingFlags.Instance);
            bool Toca(float d, float l)
            {
                Vector2 c = pr.Center + dir * d + ladoV * l;
                Rectangle caja = new Rectangle((int)c.X - 10, (int)c.Y - 11, 20, 22);   // el hueco de un jugador (20 × 22)
                return col != null && (bool?)col.Invoke(pr.ModProjectile, new object[] { pr.Hitbox, caja }) == true;
            }
            cerca = Toca(2500f, 0f);
            nuevo = Toca(4400f, 0f);
            lejos = !Toca(4800f, 0f) && !Toca(5990f, 0f);
            lateral = !Toca(3000f, 3000f * MathF.Tan(0.28f) + 60f);
            float a = 0f, b = 6100f;
            for (int i = 0; i < 12; i++)
            {
                float m = (a + b) / 2f;
                if (Toca(m, 0f)) a = m; else b = m;
            }
            alcance = (int)a;
            return "a 2500 px " + (cerca ? "SÍ" : "no") + " · a 4400 px " + (nuevo ? "SÍ" : "no") + " · a 4800 y 5990 px "
                + (lejos ? "no" : "SÍ") + " · fuera del cono " + (lateral ? "no" : "SÍ") + " · alcance medido " + alcance + " px";
        }

        private static void RayoReal221(NPC jefe)
        {
            int t = _tick - _v221PasoEn;
            if (_v221Proyectil < 0)
            {
                if (t < 30) return;   // el respiro tras la última fase
                // EL HAZ DE VERDAD (v6.222): la misma entrada que usa el motor
                // del dios — IraDelJefe.Disparar — con el dios haciendo de ojo.
                // Devuelve el proyectil del haz (null en el cliente en red).
                Projectile nacido = IraDelJefe.Disparar(jefe, jefe, jefe.Center + new Vector2(0f, -300f), 0, 0, IraDelJefe.CargaTicks);
                _v221Proyectil = nacido != null && nacido.active ? nacido.whoAmI : -1;
                _v221PasoEn = _tick;
                Projectile rayo = nacido;
                C221("el haz del dios nace por la entrada real del juego (IraDelJefe.Disparar; el dios hace de ojo)",
                    rayo != null && rayo.active, "casilla " + _v221Proyectil);
                // El dueño del haz es la presa del dios, que aquí NO es el jugador local
                // (Main.myPlayer vale 255 en el servidor dedicado): es el camino más
                // estricto. El juego no guardaría ai al nacer; el mod la escribe siempre.
                // ai[1] lleva el número de conducta y, en los decimales, la carga: la
                // carga real va de CargaTicks − 72 a CargaTicks + 72 (el encuadre musical).
                // v6.222 — TOLERANCIA DE REDONDEO: la carga viaja como
                // enteros/1000 en float32 y al reconstruirse puede bailar una
                // diezmilésima (252 → 252,00009): se mide con margen.
                int numero = rayo == null ? -1 : (int)MathF.Floor(rayo.ai[1]);
                float cargaNacimiento = rayo == null ? -1f : (rayo.ai[1] - numero) * 1000f;
                bool cargaBien = rayo != null && rayo.owner != Main.myPlayer
                    && rayo.ai[0] == 0f
                    && numero == global::AethonMod.Content.VFX.Efectos.Conducto.NumeroDe(typeof(ConductaIraDelJefe))
                    && cargaNacimiento >= IraDelJefe.CargaTicks - 72f && cargaNacimiento <= IraDelJefe.CargaTicks + 72f + 0.01f
                    && rayo.ai[2] == jefe.whoAmI;
                C221("el haz del dios nace con su conducta (Ira de un Ser Exterior), su carga y su ojo aunque el dueño no sea el jugador local (servidor dedicado)",
                    cargaBien, "dueño " + (rayo == null ? "?" : rayo.owner.ToString()) + " · jugador local " + Main.myPlayer
                    + " · reloj " + (rayo == null ? "?" : rayo.ai[0].ToString()) + " · conducta " + numero
                    + " · carga " + cargaNacimiento.ToString("0") + " · ojo " + (rayo == null ? "?" : rayo.ai[2].ToString()) + " · el dios " + jefe.whoAmI);
                if (_v221Proyectil < 0) { _v221Estado = 6; _v221PasoEn = _tick; }
                return;
            }
            Projectile pr = Main.projectile[_v221Proyectil];
            if (pr == null || !pr.active)
            {
                C221("el haz vive hasta encenderse a tamaño completo", false, "murió antes de encender (reloj " + (pr == null ? "?" : pr.ai[0].ToString()) + ")");
                _v221Estado = 6; _v221PasoEn = _tick; return;
            }
            float cargaViva = (pr.ai[1] - MathF.Floor(pr.ai[1])) * 1000f;
            if (pr.ai[0] < cargaViva + 150f)
            {
                if (t > 560) { C221("el haz enciende a tiempo", false, "reloj " + pr.ai[0] + " · enciende en " + cargaViva); pr.active = false; _v221Estado = 6; _v221PasoEn = _tick; }
                return;
            }
            string detalle = PruebaDelRayo221(pr, out bool cerca, out bool nuevo, out bool lejos, out bool lateral, out int alcance);
            C221("el haz del dios (Ira de un Ser Exterior) hiere a 2500 px sobre su eje (ya llegaba)", cerca, detalle);
            C221("el haz del dios hiere a 4400 px sobre su eje (antes de la v6.221 solo llegaba a 1976 px)", nuevo, detalle);
            C221("el haz se apaga pasados los 4560 px (a 4800 y a 5990 px no hiere)", lejos, detalle);
            C221("el haz sigue siendo un cono estrecho (a 3000 px, fuera del cono no hiere)", lateral, detalle);
            _v221RayoMedido = cerca && nuevo && lejos && lateral;
            _v221Alcance = alcance;
            // Las medidas ya no son constantes de una clase: viven en el perfil
            // de la conducta del haz que está vivo.
            var haz = pr.ModProjectile as HazDeLaLibreria;
            PerfilDeHaz perfil = haz != null && haz.Conducta != null ? haz.Conducta.Perfil : null;
            string nombreDelPerfil = perfil == null ? "?" : perfil.Nombre;
            string largoDelPerfil = perfil == null ? "?" : perfil.Largo.ToString("0");
            string alcanceDelPerfil = perfil == null ? "?" : perfil.AlcanceDeColision.ToString("0.00");
            Registrar("v6.222 · DENSIDAD · MEDIDA — alcance que hiere el haz del dios: " + alcance + " px (antes de la v6.221: 1976 px = 2600 × 0,76)"
                + " · perfil " + nombreDelPerfil + " · largo del conducto " + largoDelPerfil + " · alcance de colisión " + alcanceDelPerfil
                + " · margen de dibujo " + ProjectileID.Sets.DrawScreenCheckFluff[pr.type]);
            // El alcance que hiere se mide dos veces: por la geometría (la búsqueda de más arriba) y por el perfil.
            // v6.222 — el perfil declara ADEMÁS el semiángulo del cono (0,28 = el de la casa).
            C221("las medidas del haz son las de la v6.222 (conducto 6000 · cono 0,28 rad · alcance 4560 · margen de dibujo 7000) y el alcance medido las cumple",
                perfil != null && perfil.Nombre == "Ira de un Ser Exterior" && perfil.Largo == 6000f
                && MathF.Abs(perfil.AlcanceDeColision - 0.76f) < 0.0001f
                && MathF.Abs(perfil.SemianguloDeColision - 0.28f) < 0.0001f
                && ProjectileID.Sets.DrawScreenCheckFluff[pr.type] >= 7000 && alcance >= 4400 && alcance <= 4600,
                "perfil " + nombreDelPerfil + " · conducto " + largoDelPerfil + " · alcance " + alcanceDelPerfil
                + " · cono " + (perfil == null ? "?" : perfil.SemianguloDeColision.ToString("0.00"))
                + " · margen " + ProjectileID.Sets.DrawScreenCheckFluff[pr.type] + " · medido " + alcance + " px");
            pr.active = false;
            _v221Proyectil = -1;
            _v221Estado = 6;
            _v221PasoEn = _tick;
        }

        private static void PasoDensidad221(NPC jefe)
        {
            if (_v221Cerrado || jefe == null || !jefe.active) return;
            try
            {
                if (_v221TipoFamilia == null)
                {
                    _v221Jefe = jefe.whoAmI;
                    _v221TipoFamilia = TipoDeLaCasa221("ProyectilDelSello");
                    _v221TipoRayo = TipoDeLaCasa221("HazHostilDeEfectosProyectil");   // v6.222: el haz del dios es la Ira de un Ser Exterior
                    _forzarFases = false;      // las fases las fija este banco por vida
                    _forzada2 = true;
                    _forzada3 = true;
                    _v221PasoEn = _tick;
                }
                int t = _tick - _v221PasoEn;
                _v221FamiliaAhora = FamiliaViva221();
                if (_v221Acredita >= 0 && _v221FamiliaAhora > _v221FamiliaMax[_v221Fase, _v221Acredita])
                    _v221FamiliaMax[_v221Fase, _v221Acredita] = _v221FamiliaAhora;

                // Sin tiempo para otra ronda: se cierra con lo medido (y queda en rojo por lo no medido).
                if (_v221Estado < 3 && _tick > (_total - 30) * 60)
                {
                    Registrar("v6.221 · DENSIDAD · AVISO — el tiempo se acabó con la fase " + _v221Fase + " a medias; se cierra con lo medido");
                    _v221Acredita = -1;
                    CerrarDensidad221(jefe);
                    return;
                }

                switch (_v221Estado)
                {
                    case 0:
                        if (_actual == null) return;
                        _v221FallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
                        FijarFase221(jefe, 1);
                        _v221Fase = 1;
                        _v221Indice = 0;
                        Formula221();
                        Multiplicador221(jefe);
                        _v221Estado = 2;
                        _v221PasoEn = _tick;
                        return;
                    case 1:
                    {
                        int ataque = _v221AtaqueObjetivo;
                        // con el rugido del 33 % el dios anuncia el ataque forzado pero no lo corre
                        bool corre = global::AethonMod.Content.NPCs.AethonSellado.EstadoDivino == ataque
                            && global::AethonMod.Content.NPCs.AethonSellado.RugidoSelladoActivo == 0;
                        _v221Acredita = corre ? ataque : -1;   // en cuanto el dios lo suelta, lo que nazca ya no es suyo
                        if (corre) _v221Corrido++;
                        if (t > 420 || (_v221Corrido >= 40 && !corre)) { CerrarAtaque221(jefe); return; }
                        if (!corre && _v221Fuerzas < 4 && t > 60 * _v221Fuerzas)
                        {
                            // El dios soltó el ataque antes de empezar (un cine, un cambio de fase): se vuelve a forzar.
                            ForzarAtaque(jefe, ataque);
                            _v221Fuerzas++;
                            _v221Acredita = ataque;
                        }
                        else if (!corre && t > 300) CerrarAtaque221(jefe);
                        return;
                    }
                    case 2:   // cambio de fase: el dios anuncia la fase nueva y luego se fuerza el primer ataque
                        if (t < 60) return;
                        // al cruzar el 33 % el dios RUGE 180 t y, al terminar, se impone la
                        // Sentencia RC2 del umbral: un ataque forzado durante el rugido se pierde
                        if (global::AethonMod.Content.NPCs.AethonSellado.RugidoSelladoActivo != 0) return;
                        Multiplicador221(jefe);
                        AbrirAtaque221(jefe);
                        return;
                    case 4:   // el respiro entre ataques
                        if (t < 30) return;
                        AbrirAtaque221(jefe);
                        return;
                    case 3:
                        LimpiarHostiles221();
                        _v221Estado = 5;
                        _v221Proyectil = -1;
                        _v221PasoEn = _tick;
                        return;
                    case 5:
                        RayoReal221(jefe);
                        return;
                    default:
                        if (t > 10) CerrarDensidad221(jefe);
                        return;
                }
            }
            catch (Exception ex)
            {
                C221("el banco de la densidad corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                CerrarDensidad221(jefe);
            }
        }

        private static void CerrarDensidad221(NPC jefe)
        {
            if (_v221Cerrado) return;
            _v221Cerrado = true;
            int sinLetras = 0, sinCrecer = 0, menosQueAntes = 0, conocidos = 0, exactasMal = 0, exactas = 0, valvula = 0;
            var tabla = new StringBuilder();
            foreach (int a in AtaquesDensidad221)
            {
                int n1 = _v221Letras[1, a], n2 = _v221Letras[2, a], n3 = _v221Letras[3, a];
                bool tope = _v221FamiliaMax[1, a] >= 600 || _v221FamiliaMax[2, a] >= 600 || _v221FamiliaMax[3, a] >= 600;
                if (tope) valvula++;
                if (n1 == 0 || n2 == 0 || n3 == 0) sinLetras++;
                if (!tope && !(n3 > n1 && n2 >= n1)) sinCrecer++;
                if (Antes221.TryGetValue(a, out int antes))
                {
                    conocidos++;
                    if (!tope && n1 <= antes) menosQueAntes++;
                }
                if (Exactas221.TryGetValue(a, out int[] exacta))
                {
                    exactas++;
                    if (!tope && (n1 != exacta[0] || n2 != exacta[1] || n3 != exacta[2])) exactasMal++;
                }
                tabla.Append("ataque ").Append(a).Append(": ").Append(n1).Append(" · ").Append(n2).Append(" · ").Append(n3).Append("   ");
            }
            Registrar("v6.221 · DENSIDAD · TABLA medida — letras de la familia nacidas por ataque en fase 1 · 2 · 3: " + tabla.ToString().TrimEnd());
            Registrar("v6.221 · DENSIDAD · MEDIDA — letras de la familia vistas que no son de ningún ataque forzado (nacieron de un proyectil del respiro "
                + "o de otro ataque): " + _v221Ajenas);
            int vivosMax = 0;
            for (int f = 1; f <= 3; f++) for (int a = 0; a < 40; a++) vivosMax = Math.Max(vivosMax, _v221FamiliaMax[f, a]);
            C221("los 12 ataques con letras disparan letras de la familia en las tres fases", sinLetras == 0, "sin letras " + sinLetras + "/12");
            C221("los cuatro ataques con total conocido lanzan MÁS letras que antes ya en la fase 1 (antes: 21 · 42 · 16 · 54)",
                menosQueAntes == 0 && conocidos == 4, "ataques " + conocidos + "/4 · por debajo o igual " + menosQueAntes);
            C221("cada ataque lanza más letras en la fase 3 que en la fase 1", sinCrecer == 0, "sin crecer " + sinCrecer + "/12");
            C221("los cuatro ataques cuya cuenta se conoce letra a letra dan exacto (1: 33 · 39 · 42 · 2: 84 · 126 · 224 · "
                + "6: 23 · 27 · 34 · 10: 81 · 95 · 120)",
                exactasMal == 0 && exactas == 4, "ataques " + exactas + "/4 · desiguales " + exactasMal);
            C221("la válvula de 600 letras vivas no tuvo que entrar en ninguna ronda", valvula == 0, "rondas con válvula " + valvula + " · máximo de letras vivas " + vivosMax);
            C221("el haz del dios (Ira de un Ser Exterior) se midió en esta corrida (cuatro pruebas de alcance y cono)", _v221RayoMedido, "alcance medido " + _v221Alcance + " px");
            int fallos = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            C221("el registro de la casa solo tiene los avisos de este banco", fallos == _v221FallosCasa + _v221Mal,
                "fallos " + fallos + " · al empezar " + _v221FallosCasa + " · avisos del banco " + _v221Mal);
            Registrar("RESUMEN: " + (_v221Bien + _v221Mal) + " comprobaciones · BIEN " + _v221Bien + " · MAL " + _v221Mal
                + " · resultado: " + (_v221Mal == 0 ? "VERDE" : "ROJO"));
            Informe(jefe);
            Terminar(_v221Mal == 0 ? 0 : 6);
        }
    }

    /// <summary>El canal del jugador de prueba mientras el banco pide un haz: el juego apaga
    /// «channel» en la actualización del jugador y el haz lo lee en su IA; este gancho lo
    /// enciende justo antes de esa IA y lo devuelve como estaba al salir.</summary>
    public class CanalDelArnes6221 : GlobalProjectile
    {
        public override void OnSpawn(Projectile projectile, Terraria.DataStructures.IEntitySource source)
        {
            ArnesSistema.AnotarNacimiento221(projectile, source);
        }

        public override bool PreAI(Projectile projectile)
        {
            if (ArnesSistema.V221CanalPedida && projectile.active && projectile.ModProjectile is FaroDePlasmaProyectil)
            {
                ArnesSistema.Canal221(true);
                // LA MIRA: el ratón se coloca aquí, justo antes de que el faro lea
                // Main.MouseWorld, hacia el rumbo despejado que eligió el banco.
                Main.mouseX = (int)(ArnesSistema.V221MiraFaro.X - Main.screenPosition.X) - 1;
                Main.mouseY = (int)(ArnesSistema.V221MiraFaro.Y - Main.screenPosition.Y) - 1;
            }
            return true;
        }

        public override void PostAI(Projectile projectile)
        {
            if (projectile.ModProjectile is FaroDePlasmaProyectil && ArnesSistema.V221CanalPedida)
                ArnesSistema.Canal221(false);
        }
    }
}
