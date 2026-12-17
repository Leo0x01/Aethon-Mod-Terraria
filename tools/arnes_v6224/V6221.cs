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

        private static readonly int[,] _v221Letras = new int[4, 40];     // [fase, ataque]

        private static readonly int[,] _v221FamiliaMax = new int[4, 40];

        private static int _v221FamiliaAhora, _v221Acredita = -1;

        private static int _v221Fase = 1, _v221Indice, _v221Estado, _v221AtaqueDesde, _v221AtaqueObjetivo = -1, _v221Fuerzas, _v221Corrido;

        private static Type _v221TipoFamilia, _v221TipoRayo;

        private static bool _v221RayoMedido;

        private static int _v221Alcance;

        private static readonly int[] AtaquesDensidad221 = { 1, 2, 4, 5, 6, 7, 9, 10, 12, 16, 17, 18 };

        private static readonly Dictionary<int, int> Antes221 = new Dictionary<int, int> { { 1, 21 }, { 2, 42 }, { 6, 16 }, { 10, 54 } };

        private static readonly Dictionary<int, int[]> Exactas221 = new Dictionary<int, int[]>
            { { 1, new[] { 33, 39, 42 } }, { 2, new[] { 84, 126, 224 } }, { 6, new[] { 23, 27, 34 } }, { 10, new[] { 81, 95, 120 } } };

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

        private static void LimpiarHostiles221()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i] != null && Main.projectile[i].active && Main.projectile[i].hostile)
                    Main.projectile[i].active = false;
        }

        private static readonly int[] _v221NacioCampana = new int[Main.maxProjectiles];     // la campaña (ataque forzado) vigente al nacer

        private static readonly bool[] _v221NacioAbierta = new bool[Main.maxProjectiles];   // nació del dios con su ataque abierto

        private static readonly bool[] _v221NacioDelDios = new bool[Main.maxProjectiles];   // nació con el dios por origen

        private static readonly int[] _v221Madre = new int[Main.maxProjectiles];            // la madre proyectil (−1: nació del dios u otro origen)

        private static readonly int[] _v221CampanaAtaque = new int[96];                     // qué ataque forzó cada campaña

        private static readonly int[] _v221CampanaFase = new int[96];                       // en qué fase se forzó cada campaña

        private static int _v221CampanaActual, _v221Ajenas, _v221Jefe = -1;

        private static bool _v221CampanaAbierta;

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
                // v6.234: el tope estaba en segundos × 60 dos veces y nunca disparaba; ahora son 30 s antes del final
                if (_v221Estado < 3 && _tick > _total - 30 * 60)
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

    }
}
