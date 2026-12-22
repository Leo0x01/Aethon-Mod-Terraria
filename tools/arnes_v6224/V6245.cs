// AethonArnes/V6245.cs — EL BANCO DE LA v6.245: LOS DOS RELOJES DEL HAMBRE (solo sandbox; NUNCA se publica).
//
//   modo «hambre245»: lo de esta versión, medido con los muñecos del servidor:
//     A) LA TABLA del segundo reloj (ProbabilidadOleada): de 0 a 90 %, menos
//        del 5 % (1 %); del 91 al 99, cinco puntos más por punto (5 % … 45 %);
//        al 100 %, la directa. Nunca baja, nunca pasa de 100.
//     B) LA DECISIÓN con el dado forzado (DecidirFuria): debajo del 100 % el
//        dado manda; al 100 % arranca sí o sí; no arranca con el evento
//        apagado en la configuración, con un jefe vivo o una invasión (mundo
//        ocupado), con otro festín en marcha o con el portador caído; el
//        festín nace con EL NIVEL de furia del portador.
//     C) EL CAMINO REAL (PostUpdate, el reloj interno): el libro al 100 % con
//        los momentos en 0 estalla EN ESE INSTANTE (el defecto de la v6.244:
//        la puerta de tiempo); al 100 % con el mundo ocupado espera y
//        reintenta cada 5 s; del 91 al 99 cada punto NUEVO tira el dado
//        (ensayo estadístico: 120 subidas al 95 %, ventana 12..52); el mismo
//        punto no vuelve a tirar; alimentar el libro lo baja sin tirar; en la
//        banda baja subir un punto no tira y solo sale el dado al momento
//        nuevo (ensayo estadístico: 1200 momentos al 50 %, ventana 2..30).
//     D) EL CERO ES UN CERO: un libro saciado (0 %) con 10 momentos lee 0 %;
//        guardado fuera de la bolsa el libro duerme con su hambre (37,5 % sigue
//        siendo 37 %); sin libro y con el reloj en cero manda el respaldo de
//        los momentos; un libro de nivel 10 todavía no siente hambre (el
//        mínimo es el 25).
//     E) CADA JUGADOR, SU RELOJ: dos portadores con libros, hambres, momentos
//        y niveles de furia distintos no se mezclan; dos festines no caben en
//        un mundo y el segundo queda prometido (arranca al quedar libre, con
//        SU nivel).
//     F) LA SACIEDAD: ganar el festín pone el hambre en 0 % (campo del
//        portador y reloj del arma) y el libro no vuelve a estallar.
//     G) EL PUNTO VISTO NO SE GUARDA: _puntoRodado es memoria de la sesión.
//
// Las ventanas de los dos ensayos estadísticos salen de
// scripts/ventanas_binomiales_v6245.py (rojo por puro azar: 1 de 100 000).
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Globals;
using AethonMod.Content.Players;
using AethonMod.Content.Systems;
using AethonMod.Content.Weapons;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const BindingFlags Banderas245 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private static bool _v245Cerrado;
        private static int _v245Bien, _v245Mal;

        private static void C245(string que, bool bien, string detalle = "")
        {
            _v245Bien += bien ? 1 : 0;
            _v245Mal += bien ? 0 : 1;
            Registrar("[v6.245] HAMBRE245 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        private static void PasoHambre245()
        {
            if (_v245Cerrado || _tick < 120) return;
            _v245Cerrado = true;
            try { BancoHambre245(); }
            catch (Exception ex) { C245("el banco del hambre corre sin caerse", false, ex.GetType().Name + ": " + ex.Message); }
            CerrarHambre245();
        }

        private static void CerrarHambre245()
        {
            Registrar("v6.245 · HAMBRE245 · RESUMEN: " + (_v245Bien + _v245Mal) + " comprobaciones · BIEN "
                + _v245Bien + " · MAL " + _v245Mal + " · resultado: " + (_v245Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v245Mal == 0 ? 0 : 7);
        }

        // ── LOS ACCESOS DEL BANCO ──────────────────────────────────────────────
        // DecidirFuria es internal y _puntoRodado es privado: el arnés es OTRO
        // mod y llega a ellos por reflexión (lo mismo que hace cima244 con
        // _cayoLaPresa). ProbabilidadOleada, PorcientoHambreDelLibro, PostUpdate
        // y el festín son públicos: se llaman como el juego los llama.
        private static readonly MethodInfo DecidirForzado245 =
            typeof(JugadorDeFragmentos).GetMethod("DecidirFuria", Banderas245);
        private static readonly FieldInfo PuntoVisto245 =
            typeof(JugadorDeFragmentos).GetField("_puntoRodado", Banderas245);

        private static bool Decidir245(JugadorDeFragmentos j, int pct, int tirada)
        {
            if (DecidirForzado245 == null) throw new MissingMethodException("JugadorDeFragmentos.DecidirFuria");
            return (bool)DecidirForzado245.Invoke(j, new object[] { pct, tirada });
        }

        private static int Punto245(JugadorDeFragmentos j)
        {
            if (PuntoVisto245 == null) throw new MissingFieldException("JugadorDeFragmentos._puntoRodado");
            return (int)PuntoVisto245.GetValue(j);
        }

        private static void Apuntar245(JugadorDeFragmentos j, int pct)
        {
            if (PuntoVisto245 == null) throw new MissingFieldException("JugadorDeFragmentos._puntoRodado");
            PuntoVisto245.SetValue(j, pct);
        }

        /// <summary>Un Grimorio del Eterno del nivel pedido, listo para la
        /// bolsa de un muñeco (el nivel vive en el GlobalItem del ítem).</summary>
        private static Item Libro245(int nivel)
        {
            Item libro = new Item();
            libro.SetDefaults(ModContent.ItemType<GrimorioEterno>());
            libro.GetGlobalItem<FragmentoDeNivel>().Level = nivel;
            return libro;
        }

        /// <summary>El reloj del portador en el servidor: el hambre (0..1) y
        /// los momentos, con sus ticks ya contados.</summary>
        private static void Estado245(JugadorDeFragmentos j, float hambre, int momentos)
        {
            j.HambreLibro = hambre;
            j.MomentosHambre = momentos;
            j.TicksSinMatar = momentos * 60 * JugadorDeFragmentos.SegundosPorMomento;
        }

        /// <summary>El tick de juego en el que el reintento del 100 % le toca
        /// a este jugador ((GameUpdateCount + whoAmI × 61) % 300 == 0).</summary>
        private static ulong TickDeReintento245(int whoAmI)
        {
            uint resto = ((uint)whoAmI * 61u) % 300u;
            return (300u - resto) % 300u + 600u;
        }

        /// <summary>Corre «preparar» y PostUpdate una vez por ensayo y cuenta
        /// cuántas veces el festín arrancó (lo detiene en cada una: el banco
        /// no deja oleadas sueltas en el mundo).</summary>
        private static int Ensayos245(JugadorDeFragmentos j, int ensayos, Action preparar)
        {
            int festines = 0;
            for (int i = 0; i < ensayos; i++)
            {
                preparar();
                j.PostUpdate();
                if (!GrimorioFuriaSistema.Activo) continue;
                festines++;
                GrimorioFuriaSistema.DetenerFestin();
            }
            return festines;
        }

        /// <summary>El contador de ticks del juego (Main.GameUpdateCount) es
        /// de solo lectura en este tModLoader: el banco escribe su campo
        /// interno por reflexión para ponerse justo en el tick de reintento
        /// (o justo al lado) y lo devuelve a su sitio al terminar.</summary>
        private static readonly FieldInfo CampoDelTick245 =
            typeof(Main).GetField("_gameUpdateCount", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);

        private static void FijarTick245(ulong tick)
        {
            if (CampoDelTick245 == null) throw new MissingFieldException("Main._gameUpdateCount");
            CampoDelTick245.SetValue(null, (object)(uint)tick);   // el campo es de 32 bits
        }

        /// <summary>El reloj del arma (GrimorioEterno.EstadoEterno.Hambre) es
        /// interno del mod: el banco lo lee por reflexión (−1 si no lo
        /// encuentra).</summary>
        private static float HambreDelArma245()
        {
            var banderas = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
            var prop = typeof(GrimorioEterno).GetProperty("EstadoEterno", banderas);
            object estado = prop?.GetValue(null);
            var campo = estado?.GetType().GetField("Hambre");
            if (estado == null || campo == null) return -1f;
            return (float)campo.GetValue(estado);
        }

        private static string ComoVa245(bool activo)
        {
            return activo ? "activo · dueño " + (GrimorioFuriaSistema.Portador == null ? "nadie" : GrimorioFuriaSistema.Portador.name)
                + " · nivel " + GrimorioFuriaSistema.NivelFuriaPublico + " · oleadas " + GrimorioFuriaSistema.TotalesServidor
                : "sin festín";
        }

        // ── EL BANCO ────────────────────────────────────────────────────────────
        private static void BancoHambre245()
        {
            Registrar("[v6.245] HAMBRE245 · el mundo " + (Main.expertMode ? "experto" : "normal")
                + (Main.masterMode ? " (maestro)" : "") + " · netMode " + Main.netMode + " · dedServ " + Main.dedServ);

            Player alfa = Muneco244(0, "Alfa", true, true);
            Player beta = Muneco244(1, "Beta", true, true);
            var a = alfa.GetModPlayer<JugadorDeFragmentos>();
            var b = beta.GetModPlayer<JugadorDeFragmentos>();
            alfa.position = new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f - 48f);
            beta.position = alfa.position + new Vector2(64f, 0f);
            int fallosAntes = RegistroSistema.TotalFallos;

            try
            {
                GrimorioFuriaSistema.DetenerFestin();
                Main.invasionType = 0;
                C245("preparación: el mundo del banco nace libre", GrimorioFuriaSistema.MundoLibre() && !GrimorioFuriaSistema.Activo,
                    "libre " + GrimorioFuriaSistema.MundoLibre() + " · activo " + GrimorioFuriaSistema.Activo);
                C245("preparación: el dado forzado y el punto visto existen en el libro", DecidirForzado245 != null && PuntoVisto245 != null, "");

                Tabla245();
                Decision245(alfa, a, beta, b);
                CaminoReal245(alfa, a);
                Saciedad245(alfa, a);
                Cero245(alfa, a);
                PorJugador245(alfa, a, beta, b);
                Guardado245(a);

                int nuevos = RegistroSistema.TotalFallos - fallosAntes;
                C245("el libro no anotó ningún fallo interno durante el banco", nuevos == 0,
                    "fallos nuevos " + nuevos + " · " + string.Join(" | ", RegistroSistema.Peores(3)));
            }
            finally
            {
                GrimorioFuriaSistema.DetenerFestin();
                ApagarMunecos244();
            }
        }

        // ── A) LA TABLA DEL SEGUNDO RELOJ ───────────────────────────────────────
        private static void Tabla245()
        {
            int[,] tabla = {
                { 0, 1 }, { 1, 1 }, { 45, 1 }, { 89, 1 }, { 90, 1 },
                { 91, 5 }, { 92, 10 }, { 93, 15 }, { 94, 20 }, { 95, 25 },
                { 96, 30 }, { 97, 35 }, { 98, 40 }, { 99, 45 }, { 100, 100 } };
            for (int i = 0; i < tabla.GetLength(0); i++)
            {
                int p = tabla[i, 0], esperado = tabla[i, 1], sale = JugadorDeFragmentos.ProbabilidadOleada(p);
                C245("la tabla: al " + p + " % de hambre el segundo reloj marca " + esperado + " %", sale == esperado, "sale " + sale + " %");
            }
            bool bajaBien = true, subidaBien = true, nuncaBaja = true, topeBien = true;
            int anterior = 0;
            for (int p = 0; p <= 100; p++)
            {
                int v = JugadorDeFragmentos.ProbabilidadOleada(p);
                if (p <= 90 && v >= 5) bajaBien = false;
                if (p >= 91 && p <= 99 && v != (p - 90) * 5) subidaBien = false;
                if (v < anterior) nuncaBaja = false;
                if (v < 0 || v > 100) topeBien = false;
                anterior = v;
            }
            C245("de 0 a 90 % el segundo reloj siempre queda por debajo del 5 %", bajaBien, "");
            C245("del 91 al 99 % cada punto de hambre suma exactamente un 5 %", subidaBien, "");
            C245("la tabla nunca baja al subir el hambre y nunca pasa de 100", nuncaBaja && topeBien, "");
        }

        // ── B) LA DECISIÓN CON EL DADO FORZADO ──────────────────────────────────
        private static void Decision245(Player alfa, JugadorDeFragmentos a, Player beta, JugadorDeFragmentos b)
        {
            a.FuriaNivel = 1;
            C245("al 50 % con el dado 1 (de 100) el festín no arranca: la probabilidad es 1 %", !Decidir245(a, 50, 1), ComoVa245(GrimorioFuriaSistema.Activo));
            C245("al 50 % con el dado 0 el festín arranca: el uno por ciento existe", Decidir245(a, 50, 0) && GrimorioFuriaSistema.Portador == alfa, ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
            C245("al 90 % con el dado 1 el festín no arranca (sigue en la banda baja)", !Decidir245(a, 90, 1), ComoVa245(GrimorioFuriaSistema.Activo));
            C245("al 91 % con el dado 4 el festín arranca (la probabilidad subió a 5 %)", Decidir245(a, 91, 4), ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
            C245("al 91 % con el dado 5 el festín no arranca", !Decidir245(a, 91, 5), ComoVa245(GrimorioFuriaSistema.Activo));
            C245("al 95 % con el dado 24 el festín arranca (25 %)", Decidir245(a, 95, 24), ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
            C245("al 95 % con el dado 25 el festín no arranca", !Decidir245(a, 95, 25), ComoVa245(GrimorioFuriaSistema.Activo));
            C245("al 99 % con el dado 44 el festín arranca (45 %)", Decidir245(a, 99, 44), ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
            C245("al 99 % con el dado 45 el festín no arranca", !Decidir245(a, 99, 45), ComoVa245(GrimorioFuriaSistema.Activo));
            int directas = 0;
            foreach (int dado in new[] { 0, 37, 99 })
            {
                directas += Decidir245(a, 100, dado) ? 1 : 0;
                GrimorioFuriaSistema.DetenerFestin();
            }
            C245("al 100 % el dado no importa: arranca con 0, con 37 y con 99 (la directa)", directas == 3, "arrancó " + directas + " de 3");
            C245("un dado fuera de la tabla (−1) nunca arranca el festín", !Decidir245(a, 95, -1), ComoVa245(GrimorioFuriaSistema.Activo));

            // EL NIVEL ES DEL PORTADOR
            a.FuriaNivel = 3;
            C245("el festín nace con el nivel de furia del portador (3): tres oleadas, nivel 3",
                Decidir245(a, 100, 0) && GrimorioFuriaSistema.NivelFuriaPublico == 3 && GrimorioFuriaSistema.TotalesServidor == 3,
                ComoVa245(GrimorioFuriaSistema.Activo));

            // UN FESTÍN A LA VEZ: el segundo jugador queda fuera mientras tanto
            b.FuriaNivel = 2;
            C245("con el festín de Alfa en marcha, el de Beta no arranca y el dueño sigue siendo Alfa",
                !Decidir245(b, 100, 0) && GrimorioFuriaSistema.Portador == alfa && GrimorioFuriaSistema.NivelFuriaPublico == 3,
                ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
            C245("el festín de Beta nace con SU nivel (2), no con el de Alfa",
                Decidir245(b, 100, 0) && GrimorioFuriaSistema.Portador == beta && GrimorioFuriaSistema.NivelFuriaPublico == 2,
                ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
            a.FuriaNivel = 1;

            // LA CONFIGURACIÓN DEL SERVIDOR
            var config = ModContent.GetInstance<AethonMod.Content.ConfiguracionServidorDeAethon>();
            if (config != null)
            {
                bool antes = config.EventoHambreGrimorio;
                config.EventoHambreGrimorio = false;
                C245("con el evento apagado en la configuración del servidor el 100 % no arranca nada",
                    !Decidir245(a, 100, 0), ComoVa245(GrimorioFuriaSistema.Activo));
                config.EventoHambreGrimorio = antes;
                C245("al reencender el evento el 100 % vuelve a arrancar", Decidir245(a, 100, 0), ComoVa245(GrimorioFuriaSistema.Activo));
                GrimorioFuriaSistema.DetenerFestin();
            }

            // EL MUNDO OCUPADO
            int invasion = Main.invasionType;
            Main.invasionType = 1;
            C245("preparación: con una invasión en marcha el mundo está ocupado", !GrimorioFuriaSistema.MundoLibre(), "");
            C245("con una invasión en marcha el 100 % no arranca nada", !Decidir245(a, 100, 0), ComoVa245(GrimorioFuriaSistema.Activo));
            Main.invasionType = invasion;

            int ojo = NPC.NewNPC(alfa.GetSource_FromThis(), (int)alfa.Center.X, (int)alfa.Center.Y - 240, NPCID.EyeofCthulhu);
            bool hayJefe = ojo >= 0 && ojo < Main.maxNPCs;
            if (hayJefe) Main.npc[ojo].boss = true;
            C245("preparación: con un jefe vivo el mundo está ocupado", hayJefe && !GrimorioFuriaSistema.MundoLibre(),
                hayJefe ? "jefe " + Main.npc[ojo].TypeName + " vivo" : "sin hueco para el jefe");
            C245("con un jefe vivo el 100 % no arranca nada", !Decidir245(a, 100, 0), ComoVa245(GrimorioFuriaSistema.Activo));
            if (hayJefe) Main.npc[ojo].active = false;
            C245("preparación: sin el jefe el mundo vuelve a estar libre", GrimorioFuriaSistema.MundoLibre(), "");

            // EL PORTADOR CAÍDO
            alfa.dead = true;
            C245("con el portador caído el 100 % no arranca nada", !Decidir245(a, 100, 0), ComoVa245(GrimorioFuriaSistema.Activo));
            alfa.dead = false;
            C245("de pie el portador, el 100 % arranca", Decidir245(a, 100, 0), ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
        }

        // ── C) EL CAMINO REAL: EL RELOJ INTERNO DE POSTUPDATE ──────────────────
        private static void CaminoReal245(Player alfa, JugadorDeFragmentos a)
        {
            alfa.inventory[0] = Libro245(100);
            a.FuriaNivel = 1;

            // LA DIRECTA, SIN MIRAR LOS MOMENTOS
            Estado245(a, 1f, 0);
            Apuntar245(a, -1);
            C245("preparación: el libro de Alfa lee 100 % con los momentos en 0",
                a.PorcientoHambreDelLibro() == 100 && a.MomentosHambre == 0, "lee " + a.PorcientoHambreDelLibro() + " % · momentos " + a.MomentosHambre);
            a.PostUpdate();
            C245("el libro al 100 % estalla EN ESE INSTANTE aunque los momentos estén en 0 (el defecto de la v6.244)",
                GrimorioFuriaSistema.Activo && GrimorioFuriaSistema.Portador == alfa, ComoVa245(GrimorioFuriaSistema.Activo));
            C245("ese festín nace con el nivel del portador (1): una oleada",
                GrimorioFuriaSistema.NivelFuriaPublico == 1 && GrimorioFuriaSistema.TotalesServidor == 1, ComoVa245(GrimorioFuriaSistema.Activo));
            C245("disparar no mueve los momentos (siguen en 0)", a.MomentosHambre == 0, "momentos " + a.MomentosHambre);
            GrimorioFuriaSistema.DetenerFestin();
            C245("al detenerlo el mundo queda libre", !GrimorioFuriaSistema.Activo && GrimorioFuriaSistema.MundoLibre(), ComoVa245(GrimorioFuriaSistema.Activo));

            // EL MUNDO OCUPADO Y EL REINTENTO CADA 5 SEGUNDOS
            ulong tickDeJuego = Main.GameUpdateCount;
            int ojo = NPC.NewNPC(alfa.GetSource_FromThis(), (int)alfa.Center.X, (int)alfa.Center.Y - 240, NPCID.EyeofCthulhu);
            bool hayJefe = ojo >= 0 && ojo < Main.maxNPCs;
            if (hayJefe) Main.npc[ojo].boss = true;
            Estado245(a, 1f, 0);
            Apuntar245(a, -1);
            FijarTick245(TickDeReintento245(alfa.whoAmI));
            a.PostUpdate();
            C245("al 100 % con el mundo ocupado el festín espera (no arranca)", hayJefe && !GrimorioFuriaSistema.Activo, ComoVa245(GrimorioFuriaSistema.Activo));
            if (hayJefe) Main.npc[ojo].active = false;
            FijarTick245(TickDeReintento245(alfa.whoAmI) + 1u);   // un tick SIN turno de reintento
            a.PostUpdate();
            C245("libre el mundo, el 100 % espera su turno de reintento (no arranca en cualquier tick)",
                !GrimorioFuriaSistema.Activo, ComoVa245(GrimorioFuriaSistema.Activo));
            FijarTick245(TickDeReintento245(alfa.whoAmI));        // el turno: cada 300 ticks = 5 s
            a.PostUpdate();
            C245("el 100 % reintenta cada 5 segundos: arranca en cuanto el mundo queda libre",
                GrimorioFuriaSistema.Activo && GrimorioFuriaSistema.Portador == alfa, ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
            FijarTick245(tickDeJuego);

            // LA BANDA DEL 91 AL 99: CADA PUNTO NUEVO TIRA EL DADO
            a.HambreLibro = 0.955f;
            C245("preparación: el libro lee 95 %", a.PorcientoHambreDelLibro() == 95, "lee " + a.PorcientoHambreDelLibro() + " %");
            int festines = Ensayos245(a, 120, () => { Apuntar245(a, 94); Estado245(a, 0.955f, 0); });
            C245("del 91 al 99 cada punto nuevo tira el dado: 120 subidas al 95 % arrancan entre 12 y 52 festines (25 %, media 30)",
                festines >= 12 && festines <= 52, "arrancaron " + festines + " de 120");

            festines = Ensayos245(a, 60, () => { Apuntar245(a, 95); Estado245(a, 0.955f, 0); });
            C245("el mismo punto no vuelve a tirar: 60 ticks al 95 % ya visto no arrancan nada", festines == 0, "arrancaron " + festines + " de 60");

            festines = Ensayos245(a, 60, () => { Apuntar245(a, 99); Estado245(a, 0.985f, 0); });
            C245("alimentar el libro lo baja sin tirar el dado: 60 bajadas del 99 al 98 no arrancan nada", festines == 0, "arrancaron " + festines + " de 60");

            // LA BANDA BAJA: SUBIR UN PUNTO NO TIRA; SOLO EL MOMENTO NUEVO
            festines = Ensayos245(a, 60, () => { Apuntar245(a, 50); Estado245(a, 0.515f, 0); });
            C245("de 0 a 90 % subir un punto no tira el dado: 60 subidas al 51 % no arrancan nada", festines == 0, "arrancaron " + festines + " de 60");

            festines = Ensayos245(a, 1200, () =>
            {
                Apuntar245(a, 50);
                Estado245(a, 0.505f, 0);
                a.TicksSinMatar = 60 * JugadorDeFragmentos.SegundosPorMomento - 1;   // a un tick del momento 1
            });
            C245("en la banda baja el dado solo sale al momento nuevo: 1200 momentos con el libro al 50 % arrancan entre 2 y 30 festines (1 %, media 12)",
                festines >= 2 && festines <= 30, "arrancaron " + festines + " de 1200");
            C245("el ensayo de la banda baja dejó los momentos en 1 (la voz del libro)", a.MomentosHambre == 1, "momentos " + a.MomentosHambre);
        }

        // ── G) LA SACIEDAD: GANAR EL FESTÍN LLENA EL LIBRO ─────────────────────
        private static void Saciedad245(Player alfa, JugadorDeFragmentos a)
        {
            alfa.inventory[0] = Libro245(100);
            Estado245(a, 1f, 9);
            Apuntar245(a, 100);
            a.PerdonarHambre();                                     // lo que llama GrimorioFuriaSistema al ganar
            float arma = HambreDelArma245();
            C245("ganar el festín sacia el libro: el hambre vuelve a 0 % en el campo del portador y en el reloj del arma",
                a.PorcientoHambreDelLibro() == 0 && a.HambreLibro == 0f && arma == 0f,
                "lee " + a.PorcientoHambreDelLibro() + " % · campo " + a.HambreLibro.ToString("0.####") + " · arma " + arma.ToString("0.####"));
            C245("y también se perdonan los momentos (9 → 0)", a.MomentosHambre == 0 && a.TicksSinMatar == 0, "momentos " + a.MomentosHambre);
            FijarTick245(TickDeReintento245(alfa.whoAmI));
            a.PostUpdate();
            C245("un libro saciado no vuelve a estallar: el tick de reintento no arranca nada (el bucle de la v6.244 ya no existe)",
                !GrimorioFuriaSistema.Activo, ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
        }

        // ── D) EL CERO ES UN CERO ──────────────────────────────────────────────
        private static void Cero245(Player alfa, JugadorDeFragmentos a)
        {
            alfa.inventory[0] = Libro245(100);
            Estado245(a, 0f, 10);
            C245("el cero es un cero: el libro saciado lee 0 % aunque los momentos digan 10",
                a.PorcientoHambreDelLibro() == 0, "lee " + a.PorcientoHambreDelLibro() + " % · momentos " + a.MomentosHambre);
            a.HambreLibro = 0.375f;
            C245("el libro lee su propio hambre (37,5 % → 37 %)", a.PorcientoHambreDelLibro() == 37, "lee " + a.PorcientoHambreDelLibro() + " %");
            alfa.inventory[0] = new Item();
            C245("guardado fuera de la bolsa el libro DUERME con su hambre (37,5 % → 37 %): no olvida lo que comió",
                a.PorcientoHambreDelLibro() == 37, "lee " + a.PorcientoHambreDelLibro() + " %");
            Estado245(a, 0f, 10);
            C245("sin libro y con el reloj en cero manda el respaldo de los momentos (10 → 100 %)", a.PorcientoHambreDelLibro() == 100, "lee " + a.PorcientoHambreDelLibro() + " %");
            a.MomentosHambre = 4;
            C245("sin libro y con el reloj en cero, cuatro momentos leen 40 %", a.PorcientoHambreDelLibro() == 40, "lee " + a.PorcientoHambreDelLibro() + " %");

            // EL MÍNIMO: un libro de nivel 10 todavía no siente hambre
            alfa.inventory[0] = Libro245(10);
            Estado245(a, 1f, 0);
            Apuntar245(a, -1);
            FijarTick245(TickDeReintento245(alfa.whoAmI));
            a.PostUpdate();
            C245("un libro de nivel 10 no siente hambre todavía (el mínimo es el nivel 25): ni al 100 % arranca",
                !GrimorioFuriaSistema.Activo && Punto245(a) == -1, ComoVa245(GrimorioFuriaSistema.Activo) + " · punto visto " + Punto245(a));
            GrimorioFuriaSistema.DetenerFestin();

            alfa.inventory[0] = Libro245(25);
            Apuntar245(a, -1);
            a.PostUpdate();
            C245("en el nivel 25 el libro ya siente hambre: al 100 % arranca", GrimorioFuriaSistema.Activo && GrimorioFuriaSistema.Portador == alfa,
                ComoVa245(GrimorioFuriaSistema.Activo));
            GrimorioFuriaSistema.DetenerFestin();
        }

        // ── E) CADA JUGADOR, SU RELOJ ──────────────────────────────────────────
        private static void PorJugador245(Player alfa, JugadorDeFragmentos a, Player beta, JugadorDeFragmentos b)
        {
            alfa.inventory[0] = Libro245(100);
            beta.inventory[0] = Libro245(30);
            a.FuriaNivel = 1; b.FuriaNivel = 2;
            Estado245(a, 1f, 0); Apuntar245(a, -1);
            Estado245(b, 0f, 0); Apuntar245(b, -1);
            C245("cada libro lee SU hambre: Alfa 100 % y Beta 0 %",
                a.PorcientoHambreDelLibro() == 100 && b.PorcientoHambreDelLibro() == 0,
                "Alfa " + a.PorcientoHambreDelLibro() + " % · Beta " + b.PorcientoHambreDelLibro() + " %");

            a.PostUpdate();
            C245("el festín de Alfa nace para Alfa", GrimorioFuriaSistema.Activo && GrimorioFuriaSistema.Portador == alfa, ComoVa245(GrimorioFuriaSistema.Activo));

            b.HambreLibro = 1f;
            FijarTick245(TickDeReintento245(beta.whoAmI));
            b.PostUpdate();
            C245("dos festines no caben en un mundo: el de Beta queda prometido y el dueño sigue siendo Alfa",
                GrimorioFuriaSistema.Activo && GrimorioFuriaSistema.Portador == alfa && GrimorioFuriaSistema.TotalesServidor == 1, ComoVa245(GrimorioFuriaSistema.Activo));
            C245("mientras espera, Beta conserva su reloj (100 %) y su nivel de furia (2)",
                b.PorcientoHambreDelLibro() == 100 && b.FuriaNivel == 2 && Punto245(b) == 100,
                "hambre " + b.PorcientoHambreDelLibro() + " % · nivel " + b.FuriaNivel + " · punto visto " + Punto245(b));

            GrimorioFuriaSistema.DetenerFestin();
            FijarTick245(TickDeReintento245(beta.whoAmI));
            b.PostUpdate();
            C245("al quedar libre el mundo arranca el festín prometido de Beta, con SU nivel (2)",
                GrimorioFuriaSistema.Activo && GrimorioFuriaSistema.Portador == beta && GrimorioFuriaSistema.NivelFuriaPublico == 2
                && GrimorioFuriaSistema.TotalesServidor == 2, ComoVa245(GrimorioFuriaSistema.Activo));
            C245("el festín de Beta no toca el reloj ni el nivel de Alfa",
                a.PorcientoHambreDelLibro() == 100 && a.FuriaNivel == 1 && Punto245(a) == 100,
                "Alfa " + a.PorcientoHambreDelLibro() + " % · nivel " + a.FuriaNivel + " · punto visto " + Punto245(a));
            GrimorioFuriaSistema.DetenerFestin();

            // LA COMIDA DE UNO NO LLENA AL OTRO
            b.HambreLibro = 1f;
            GrimorioEterno.SumarHambreAlPortador(alfa, -0.10f);      // Alfa devora un jefe
            C245("la cena de Alfa baja el hambre de Alfa (100 → 90 %) y no la de Beta",
                a.PorcientoHambreDelLibro() == 90 && b.PorcientoHambreDelLibro() == 100,
                "Alfa " + a.PorcientoHambreDelLibro() + " % · Beta " + b.PorcientoHambreDelLibro() + " %");
            GrimorioEterno.SumarHambreAlPortador(beta, -0.01f);      // Beta devora una criatura
            C245("la cena de Beta baja la de Beta (100 → 99 %) y no la de Alfa",
                b.PorcientoHambreDelLibro() == 99 && a.PorcientoHambreDelLibro() == 90,
                "Alfa " + a.PorcientoHambreDelLibro() + " % · Beta " + b.PorcientoHambreDelLibro() + " %");

            // LOS MOMENTOS Y LA MUERTE QUE ALIMENTA
            a.MomentosHambre = 7; a.TicksSinMatar = 7 * 60 * JugadorDeFragmentos.SegundosPorMomento;
            b.MomentosHambre = 2; b.TicksSinMatar = 2 * 60 * JugadorDeFragmentos.SegundosPorMomento;
            a.RegistrarKill(NPCID.BlueSlime);
            C245("la kill de Alfa apaga SUS momentos (7 → 0) y no los de Beta (2)",
                a.MomentosHambre == 0 && a.TicksSinMatar == 0 && b.MomentosHambre == 2,
                "Alfa " + a.MomentosHambre + " · Beta " + b.MomentosHambre);
            C245("y la kill de Alfa no baja el hambre de su libro por sí sola (sigue en 90 %: la cena es otra vía)",
                a.PorcientoHambreDelLibro() == 90, "Alfa " + a.PorcientoHambreDelLibro() + " %");
        }

        // ── F) EL PUNTO VISTO NO SE GUARDA ─────────────────────────────────────
        private static void Guardado245(JugadorDeFragmentos a)
        {
            Apuntar245(a, 95);
            var tag = new Terraria.ModLoader.IO.TagCompound();
            a.SaveData(tag);
            var cargado = new JugadorDeFragmentos();
            cargado.LoadData(tag);
            C245("el punto visto no viaja en el guardado: al volver empieza sin ver ninguno (−1)", Punto245(cargado) == -1, "punto " + Punto245(cargado));
            C245("el hambre del libro sí viaja en el guardado", Math.Abs(cargado.HambreLibro - a.HambreLibro) < 0.00011f,
                "guardada " + a.HambreLibro.ToString("0.####") + " · cargada " + cargado.HambreLibro.ToString("0.####"));
        }
    }
}
