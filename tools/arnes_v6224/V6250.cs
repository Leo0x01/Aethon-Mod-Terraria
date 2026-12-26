// AethonArnes/V6250.cs — EL BANCO DE LA v6.250 (solo sandbox; NUNCA se publica).
//
//   modo «final250»: el final del ataque definitivo y los pernos que persiguen.
//   Tres dioses, uno detrás de otro, cada uno llevado hasta su cinemática:
//     A) LAS CUENTAS PURAS (sin pelear): la escala y la lente del agujero en
//        cada fase y tick; las diez ondas (cuándo nace cada frente, a qué
//        velocidad anda, hasta dónde llega y que nunca pasa del alcance); los
//        100 puntos de vida de la implosión repartidos en 60 t; el tirón del
//        agujero según la distancia; el límite del campo que se encoge hasta
//        el centro; y la ley de «nunca mata» de las ondas.
//     B) EL PRIMER DIOS (los dos recuerdos vivos): el final entero, medido
//        sobre el muñeco — el agujero nace una vez, en el ancla, muerde
//        mientras absorbe y ya no cuando implota; tira del muñeco hacia el
//        ancla (más fuerte de cerca, nada fuera del agujero); la implosión le
//        quita EXACTAMENTE 100 y arrastra al aro hasta el centro (el muñeco
//        puesto a 1237 px acaba en el ancla); y el estallido lo empuja hacia
//        fuera una vez por onda y le quita 11 por onda (110).
//     C) EL SEGUNDO DIOS (los dos recuerdos muertos al nacer): la entrada al
//        grimorio se salta, el final llega igual y el duelo que el dios debe
//        a sus recuerdos espera a que acabe la cinemática y se abre entonces.
//     D) EL TERCER DIOS (solo el recuerdo de luz muerto): el recuerdo oscuro
//        se mete en el dios igual; la implosión con 50 de vida deja al
//        muñeco en 1 (no lo mata); y las ondas con 12 de vida le quitan 11
//        una sola vez y lo dejan en 1.
//     E) LOS PERNOS QUE PERSIGUEN: vuelan a 10 px/t, viran hacia el muñeco
//        sin pasar de 0,045 rad por tick y se apagan con su recuerdo.
using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.Players;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const BindingFlags B250 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private const BindingFlags S250 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        private const int A250_DEFINITIVO = 21;   // el ataque definitivo del motor del dios

        private static bool _v250Cerrado;
        private static int _v250Bien, _v250Mal, _v250Tick, _v250Etapa, _v250Desde, _v250Dios = -1, _v250Corrida = 1;
        private static int _v250Perno, _v250Agujero, _v250Recuerdo;
        private static byte[] _q250Fases;
        private static byte _q250Entrada, _q250GritoFinal, _q250Bruma, _q250Agujero, _q250Implosion, _q250Colapso, _q250Estallido, _q250Aturdido;
        private static float _q250Respiro;
        private static int _q250DueloDuracion;

        // lo que junta cada corrida hasta que la cinemática acaba
        private static int _v250LugarAnterior, _v250LugarVisto, _v250TicksEnEntrada, _v250MaxDuelo;
        private static bool _v250OrdenBien = true, _v250Murio;
        // el agujero
        private static readonly bool[] _v250VistoAgujero = new bool[Main.maxProjectiles];
        private static int _v250AgujerosNacidos, _v250VidaAntesDelAgujero = -1, _v250VidaTrasElAgujero = -1, _v250DañoDelAgujero = -1;
        private static bool _v250EscalaBien = true, _v250MordiscoBien = true, _v250UnSoloAgujero = true, _v250EnElAncla = true;
        // el tirón (medido sobre el muñeco quieto; el «control» es el mismo punto sin agujero, en el colapso)
        private static Vector2 _v250VelocidadALos600, _v250VelocidadALos100, _v250VelocidadALos1500, _v250VelocidadDeControl;
        private static float _v250TironDeInstancia = -1f, _v250TironAntesDelFinal = -1f, _v250TironDeControl = -1f;
        private static bool _v250PuntoEnTiles;
        // la mordedura del agujero (el golpe lo da el banco: ver Morder250)
        private static int _v250Mordidas, _v250GolpeDelAgujero = -1, _v250GolpeEsperado = -1, _v250TechoDelAgujero = -1;
        // la implosión
        private static int _v250VidaAlImplosionar = -1, _v250VidaTrasLaImplosion = -1;
        private static bool _v250AroBien = true;
        private static float _v250DistanciaAlFinal = -1f, _v250SobraDelAro;
        // el estallido
        private static int _v250VidaAlEstallar = -1, _v250VidaAlAturdir = -1, _v250Empujones;
        private static float _v250EmpujonMinimo = float.MaxValue, _v250EmpujonMaximo;
        // el duelo
        private static int _v250DueloAlAcabar = -1, _v250TicksDeDuelo;
        // los pernos
        private static readonly bool[] _v250VistoPerno = new bool[Main.maxProjectiles];
        private static readonly Vector2[] _v250CentroDelPerno = new Vector2[Main.maxProjectiles];
        private static readonly float[] _v250RumboDelPerno = new float[Main.maxProjectiles];
        private static readonly int[] _v250VidaDelPerno = new int[Main.maxProjectiles];
        private static int _v250PernosNacidos, _v250PernoMuestras, _v250PernoViras, _v250PernoBienViradas, _v250PernosVivosAlFinal;
        private static float _v250PernoPasoMin = float.MaxValue, _v250PernoPasoMax, _v250PernoGiroMax;

        // los puntos de prueba, contados desde el ancla (en alto, para que el terreno no estorbe)
        private static readonly Vector2 Q250_ALOS600 = new Vector2(600f, -300f);
        private static readonly Vector2 Q250_ALOS100 = new Vector2(100f, -100f);
        private static readonly Vector2 Q250_ALOS1500 = new Vector2(1500f, -300f);
        private static readonly Vector2 Q250_PARA_LA_IMPLOSION = new Vector2(1200f, -300f);
        private static readonly Vector2 Q250_PARA_EL_ESTALLIDO = new Vector2(900f, -300f);
        private static readonly Vector2 Q250_DE_ESPERA = new Vector2(340f, -60f);

        private static void C250(string que, bool bien, string detalle = "")
        {
            _v250Bien += bien ? 1 : 0;
            _v250Mal += bien ? 0 : 1;
            Registrar("[v6.250] FINAL250 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }
        private static void Etapa250(int etapa) { _v250Etapa = etapa; _v250Desde = _v250Tick; }
        private static int T250() { return _v250Tick - _v250Desde; }
        private static bool Vencio250(int ticks) { return T250() > ticks; }
        private static NPC Dios250() { return _v250Dios >= 0 && _v250Dios < Main.maxNPCs ? Main.npc[_v250Dios] : null; }
        private static void Fallar250(string que, string detalle)
        {
            C250(que, false, "etapa " + _v250Etapa + " · t+" + T250() + " · " + detalle);
            _v250Etapa = 99;
        }
        private static string Corrida250()
        {
            if (_v250Corrida == 1) return "primer dios · los dos recuerdos vivos";
            if (_v250Corrida == 2) return "segundo dios · los dos recuerdos muertos";
            return "tercer dios · solo el recuerdo de luz muerto";
        }

        private static string Estado250(NPC dios)
        {
            if (dios == null) return "sin dios";
            return "vida " + dios.life + "/" + dios.lifeMax + " · ataque " + Entero250(dios.ModNPC, "_mAtaque")
                + " · fase de vida " + Entero250(dios.ModNPC, "_mFaseVida") + " · cinemática " + Entero250(dios.ModNPC, "_mDefFase")
                + " · reloj " + Entero250(dios.ModNPC, "_mDefReloj") + " · duelo " + Entero250(dios.ModNPC, "_mDuelo") + " · activo " + dios.active;
        }

        // LOS MIEMBROS INTERNOS DEL MOD, por reflexión (el arnés es OTRO mod).
        private static Type TipoDelDios250 => typeof(global::AethonMod.Content.NPCs.AethonSellado);
        private static int Entero250(object o, string nombre) { return Convert.ToInt32(o.GetType().GetField(nombre, B250).GetValue(o)); }
        private static Vector2 Ancla250(NPC dios) { return (Vector2)dios.ModNPC.GetType().GetField("_mDefAncla", B250).GetValue(dios.ModNPC); }
        private static object Estatica250(string metodo, params object[] args) { return TipoDelDios250.GetMethod(metodo, S250).Invoke(null, args); }
        private static float EstF250(string metodo, params object[] args) { return Convert.ToSingle(Estatica250(metodo, args)); }
        private static int EstI250(string metodo, params object[] args) { return Convert.ToInt32(Estatica250(metodo, args)); }
        private static float Flot250(Type tipo, string nombre) { return Convert.ToSingle(tipo.GetField(nombre, S250).GetValue(null)); }
        private static int EnteroDe250(Type tipo, string nombre) { return Convert.ToInt32(tipo.GetField(nombre, S250).GetValue(null)); }
        private static byte Byte250(string nombre) { return (byte)EnteroDe250(TipoDelDios250, nombre); }
        private static float TironDeInstancia250(NPC dios, Vector2 punto)
        {
            return Convert.ToSingle(TipoDelDios250.GetMethod("TirónDelAgujeroDelFinal", B250).Invoke(dios.ModNPC, new object[] { punto }));
        }
        private static int Lugar250(byte fase) { return Array.IndexOf(_q250Fases, fase); }
        private static int Duracion250(byte fase) { return EstI250("DuracionDeLaFaseDelDefinitivo", fase); }
        private static float Escala250(byte fase, int reloj) { return EstF250("EscalaDelAgujeroFinal", fase, reloj); }
        private static float Lente250(byte fase, int reloj) { return EstF250("LenteDelAgujeroFinal", fase, reloj); }
        private static bool Cerca250(float a, float b, float tolero = 0.001f) { return Math.Abs(a - b) <= tolero; }
        private static int TipoProyectil250(string nombre)
        {
            ModContent.TryFind<ModProjectile>("AethonMod", nombre, out ModProjectile mp);
            return mp == null ? -1 : mp.Type;
        }
        private static int TipoNpc250(string nombre)
        {
            ModContent.TryFind<ModNPC>("AethonMod", nombre, out ModNPC m);
            return m == null ? -1 : m.Type;
        }
        private static int Vivos250(int tipo)
        {
            int n = 0;
            for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) n++;
            return n;
        }
        private static int Activos250(int tipo)
        {
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++) if (Main.projectile[i].active && Main.projectile[i].type == tipo) n++;
            return n;
        }
        private static NPC Recuerdo250(int version)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.type == _v250Recuerdo && ((int)n.ai[2] == 1 ? 1 : 0) == version) return n;
            }
            return null;
        }
        private static bool EnTilesSolidos250(Vector2 centro)
        {
            return Collision.SolidCollision(centro - new Vector2(10f, 21f), 20, 42);
        }

        private static void PasoFinal250()
        {
            if (_v250Cerrado) return;
            _v250Tick++;
            try
            {
                switch (_v250Etapa)
                {
                    case 0: Arrancar250(); break;
                    case 1: EsperarLaPelea250(); break;
                    case 2: EsperarLaCinematica250(); break;
                    case 3: LaCinematica250(); break;
                    case 4: ElDuelo250(); break;
                    case 5: CambiarDeDios250(); break;
                    default: Cerrar250(); return;
                }
            }
            catch (Exception ex)
            {
                C250("el banco del final corre sin caerse", false, ex.GetType().Name + ": " + ex.Message + " · " + Traza250(ex) + " · etapa " + _v250Etapa + " · " + Corrida250());
                _v250Etapa = 99;
            }
            if (_v250Etapa == 99 || _v250Tick > 60 * 60 * 12) Cerrar250();
        }

        private static void Cerrar250()
        {
            NPC dios = Dios250();
            if (dios != null) dios.active = false;
            Player p = Main.player[0];
            p.immune = false; p.immuneTime = 0;
            _muñecoSuelto = false;
            _idxJefe = -1;
            _v250Cerrado = true;
            Registrar("v6.250 · FINAL250 · RESUMEN: " + (_v250Bien + _v250Mal) + " comprobaciones · BIEN " + _v250Bien
                + " · MAL " + _v250Mal + " · resultado: " + (_v250Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v250Mal == 0 ? 0 : 7);
        }

        private static void NacerDios250()
        {
            Player p0 = Main.player[0];
            _v250Dios = NPC.NewNPC(p0.GetSource_FromThis(), (int)p0.Center.X, (int)p0.Center.Y - 300,
                ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
            Main.npc[_v250Dios].target = 0;
            _idxJefe = _v250Dios;   // para que el detector de saltos del muñeco mire a ESTE dios
            Registrar("[v6.250] FINAL250 · " + Corrida250() + " · el dios nace en el hueco " + _v250Dios + " con "
                + Main.npc[_v250Dios].lifeMax + " de vida · daño de contacto " + Main.npc[_v250Dios].damage);
        }

        private static void ReiniciarCorrida250()
        {
            _v250LugarAnterior = -1; _v250LugarVisto = -1; _v250TicksEnEntrada = 0; _v250MaxDuelo = 0;
            _v250OrdenBien = true; _v250Murio = false;
            for (int i = 0; i < Main.maxProjectiles; i++) { _v250VistoAgujero[i] = false; _v250VistoPerno[i] = false; }
            _v250AgujerosNacidos = 0; _v250VidaAntesDelAgujero = -1; _v250VidaTrasElAgujero = -1; _v250DañoDelAgujero = -1;
            _v250Mordidas = 0; _v250GolpeDelAgujero = -1; _v250GolpeEsperado = -1; _v250TechoDelAgujero = -1;
            _v250EscalaBien = true; _v250MordiscoBien = true; _v250UnSoloAgujero = true; _v250EnElAncla = true;
            _v250VelocidadALos600 = _v250VelocidadALos100 = _v250VelocidadALos1500 = _v250VelocidadDeControl = new Vector2(float.NaN, float.NaN);
            _v250TironDeInstancia = -1f; _v250TironAntesDelFinal = -1f; _v250TironDeControl = -1f; _v250PuntoEnTiles = false;
            _v250VidaAlImplosionar = -1; _v250VidaTrasLaImplosion = -1; _v250AroBien = true;
            _v250DistanciaAlFinal = -1f; _v250SobraDelAro = 0f;
            _v250VidaAlEstallar = -1; _v250VidaAlAturdir = -1; _v250Empujones = 0;
            _v250EmpujonMinimo = float.MaxValue; _v250EmpujonMaximo = 0f;
            _v250DueloAlAcabar = -1; _v250TicksDeDuelo = 0;
            _v250PernosNacidos = 0; _v250PernoMuestras = 0; _v250PernoViras = 0; _v250PernoBienViradas = 0; _v250PernosVivosAlFinal = 0;
            _v250PernoPasoMin = float.MaxValue; _v250PernoPasoMax = 0f; _v250PernoGiroMax = 0f;
            Player p = Main.player[0];
            p.statLife = p.statLifeMax2; p.dead = false;
        }

        // ── ETAPA 0: los tipos, la tabla de fases y LAS CUENTAS PURAS ──────────
        private static void Arrancar250()
        {
            _muñecoSuelto = false;
            Muñeco();
            Player p = Main.player[0];
            VidaDeSobra250(p);
            p.lifeRegen = 0; p.lifeRegenCount = 0;
            _v250Perno = TipoProyectil250("PernoDeRecuerdoProyectil");
            _v250Agujero = TipoProyectil250("AgujeroRunicoDelFinalProyectil");
            _v250Recuerdo = TipoNpc250("RecuerdoDelDios");
            bool tipos = _v250Perno >= 0 && _v250Agujero >= 0 && _v250Recuerdo >= 0 && TipoNpc250("AethonSellado") >= 0 && p.active;
            C250("el banco encuentra en el mod al dios, al recuerdo, al perno que persigue y al agujero del final, y hay un muñeco activo", tipos,
                "perno " + _v250Perno + " · agujero " + _v250Agujero + " · recuerdo " + _v250Recuerdo + " · muñeco " + p.active
                + " · mundo " + (Main.masterMode ? "maestro" : Main.expertMode ? "experto" : "normal"));
            if (!tipos) { _v250Etapa = 99; return; }

            _q250Fases = (byte[])TipoDelDios250.GetField("FasesDelDefinitivo", S250).GetValue(null);
            _q250Entrada = Byte250("D_ENTRADA"); _q250GritoFinal = Byte250("D_GRITO_FINAL"); _q250Bruma = Byte250("D_BRUMA");
            _q250Agujero = Byte250("D_AGUJERO"); _q250Implosion = Byte250("D_IMPLOSION"); _q250Colapso = Byte250("D_COLAPSO");
            _q250Estallido = Byte250("D_ESTALLIDO"); _q250Aturdido = Byte250("D_ATURDIDO");
            _q250Respiro = Flot250(typeof(JugadorPresoDelDefinitivo), "RespiroDelAro");
            _q250DueloDuracion = EnteroDe250(TipoDelDios250, "DUELO_DURACION");
            Estaticas250();

            NacerDios250();
            Etapa250(1);
        }

        private static void Estaticas250()
        {
            Type tipo = TipoDelDios250;
            byte agujero = _q250Agujero, implosion = _q250Implosion, colapso = _q250Colapso, estallido = _q250Estallido;
            int durAgujero = Duracion250(agujero), durImplosion = Duracion250(implosion), durColapso = Duracion250(colapso), durEstallido = Duracion250(estallido);
            int total = 0;
            for (int i = 0; i < _q250Fases.Length; i++) total += Duracion250(_q250Fases[i]);

            C250("la tabla de la cinemática es la de esta versión: dieciséis fases, 2910 t; el final entra tras la cámara (grito, bruma, agujero, implosión, colapso y estallido) y el estallido desemboca en el aturdido",
                _q250Fases.Length == 16 && total == 2910 && Lugar250(_q250Entrada) == 8 && Lugar250(_q250GritoFinal) == 9 && Lugar250(_q250Bruma) == 10
                && Lugar250(agujero) == 11 && Lugar250(implosion) == 12 && Lugar250(colapso) == 13 && Lugar250(estallido) == 14 && Lugar250(_q250Aturdido) == 15,
                "fases " + _q250Fases.Length + " · " + total + " t");
            C250("el agujero absorbe cinco segundos (300 t), la implosión dura un segundo (60 t), el colapso 45 t y el estallido 270 t",
                durAgujero == 300 && durImplosion == 60 && durColapso == 45 && durEstallido == 270,
                "agujero " + durAgujero + " · implosión " + durImplosion + " · colapso " + durColapso + " · estallido " + durEstallido);

            // EL AGUJERO: escala, lente y vida
            bool creceBien = true, hinchaBien = true, bajaBien = true;
            for (int r = 1; r <= durAgujero; r++) if (Escala250(agujero, r) < Escala250(agujero, r - 1)) creceBien = false;
            for (int r = 1; r < durImplosion; r++) if (Escala250(implosion, r) < Escala250(implosion, r - 1)) hinchaBien = false;
            for (int r = 1; r < durColapso; r++) if (Escala250(colapso, r) > Escala250(colapso, r - 1)) bajaBien = false;
            C250("la escala del agujero: nace en 0,12, llega a 2 en 25 t, se queda en 2 los cinco segundos, se hincha hasta 2,28 al implotar y vuelve a 0,12 al final del colapso",
                Cerca250(Escala250(agujero, 0), 0.12f) && Cerca250(Escala250(agujero, 25), 2f) && Cerca250(Escala250(agujero, 150), 2f) && Cerca250(Escala250(agujero, durAgujero - 1), 2f)
                && Cerca250(Escala250(implosion, 0), 2f) && Cerca250(Escala250(implosion, durImplosion - 1), 2.28f, 0.0005f)
                && Cerca250(Escala250(colapso, 0), 2.28f, 0.0005f) && Cerca250(Escala250(colapso, durColapso - 1), 0.12f, 0.0005f)
                && creceBien && hinchaBien && bajaBien,
                "nace " + Escala250(agujero, 0) + " · t25 " + Escala250(agujero, 25) + " · implosión " + Escala250(implosion, durImplosion - 1)
                + " · fin del colapso " + Escala250(colapso, durColapso - 1));
            int vivasEnOtras = 0;
            foreach (byte f in _q250Fases) if (f != agujero && f != implosion && f != colapso && Escala250(f, 0) != 0f) vivasEnOtras++;
            C250("fuera del agujero, la implosión y el colapso el agujero no existe (escala 0 y «no vive»)",
                vivasEnOtras == 0 && !(bool)Estatica250("ViveElAgujeroFinal", _q250Entrada) && !(bool)Estatica250("ViveElAgujeroFinal", _q250Bruma)
                && !(bool)Estatica250("ViveElAgujeroFinal", estallido)
                && (bool)Estatica250("ViveElAgujeroFinal", agujero) && (bool)Estatica250("ViveElAgujeroFinal", implosion) && (bool)Estatica250("ViveElAgujeroFinal", colapso));
            C250("la lente curva entera mientras absorbe y mientras implota, y en el colapso se apaga en 30 t — antes que el agujero, que tarda 45",
                Lente250(agujero, 0) == 1f && Lente250(agujero, durAgujero - 1) == 1f && Lente250(implosion, 0) == 1f && Lente250(implosion, durImplosion - 1) == 1f
                && Lente250(colapso, 0) == 1f && Cerca250(Lente250(colapso, 15), 0.5f, 0.0005f) && Lente250(colapso, 30) == 0f && Lente250(colapso, durColapso - 1) == 0f
                && Escala250(colapso, 30) > 0.5f && Lente250(_q250Entrada, 0) == 0f && Lente250(estallido, 0) == 0f,
                "lente a los 15 t del colapso " + Lente250(colapso, 15) + " · escala entonces " + Escala250(colapso, 15)
                + " · lente a los 30 t " + Lente250(colapso, 30) + " · escala entonces " + Escala250(colapso, 30));

            // LAS ONDAS DEL ESTALLIDO
            int[] nace = { 4, 12, 20, 28, 52, 68, 84, 116, 136, 156 };
            float[] vel = { 64f, 64f, 64f, 64f, 40f, 40f, 40f, 25f, 25f, 25f };
            float alcance = Flot250(tipo, "FINAL_ONDA_ALCANCE");
            bool cuentaBien = EnteroDe250(tipo, "FINAL_ONDAS") == 10 && EnteroDe250(tipo, "FINAL_ONDAS_RAPIDAS") == 4
                && EnteroDe250(tipo, "FINAL_ONDAS_MEDIANAS") == 3 && EnteroDe250(tipo, "FINAL_ONDAS_LENTAS") == 3;
            bool nacenBien = true, correnBien = true;
            for (int o = 0; o < 10; o++)
            {
                cuentaBien &= Cerca250(EstF250("VelocidadDeLaOndaFinal", o), vel[o]);
                nacenBien &= EstI250("NaceLaOndaFinal", o) == nace[o] && EstF250("RadioDeLaOndaFinal", nace[o] - 1, o) == -1f
                    && EstF250("RadioDeLaOndaFinal", nace[o], o) == 0f && Cerca250(EstF250("RadioDeLaOndaFinal", nace[o] + 1, o), vel[o]);
                for (int r = 0; r <= durEstallido; r++)
                {
                    float esperado = r < nace[o] ? -1f : Math.Min((r - nace[o]) * vel[o], alcance);
                    correnBien &= Cerca250(EstF250("RadioDeLaOndaFinal", r, o), esperado);
                }
            }
            C250("son diez ondas: cuatro rápidas a 64 px/t, tres más lentas a 40 px/t y tres lentas a 25 px/t", cuentaBien);
            C250("cada onda nace en su tick (4, 12, 20, 28, 52, 68, 84, 116, 136 y 156) y su frente no existe antes de nacer", nacenBien);
            C250("cada frente corre a su velocidad hasta los 2600 px del alcance y ahí se queda (nunca pasa)", correnBien && Cerca250(alcance, 2600f));
            int ultimaLlega = nace[9] + (int)(alcance / 25f);
            C250("las diez ondas nacen dentro del estallido y la última llega al alcance antes de que acabe (tick 260 de 270)",
                nace[9] < durEstallido && ultimaLlega == 260 && ultimaLlega <= durEstallido, "la última llega al alcance en el tick " + ultimaLlega);
            C250("cada onda empuja hacia fuera con 6 px/t", Cerca250(Flot250(tipo, "FINAL_EMPUJON_DE_LA_ONDA"), 6f));

            // LA IMPLOSIÓN
            int suma = 0, mayorPaso = 0, menorPaso = int.MaxValue, anterior = 0;
            for (int r = 0; r < durImplosion; r++)
            {
                int quita = EstI250("VidaQueQuitaLaImplosion", r);
                int paso = quita - anterior;
                anterior = quita; suma += paso;
                mayorPaso = Math.Max(mayorPaso, paso); menorPaso = Math.Min(menorPaso, paso);
            }
            C250("la implosión quita 100 puntos de vida en total, repartidos en los 60 t: nunca quita más de 2 de golpe, nunca devuelve vida y cada cuarto de segundo lleva 25",
                EstI250("VidaQueQuitaLaImplosion", -1) == 0 && suma == 100 && mayorPaso <= 2 && menorPaso >= 1 && EnteroDe250(tipo, "FINAL_VIDA_QUE_QUITA") == 100
                && EstI250("VidaQueQuitaLaImplosion", 14) == 25 && EstI250("VidaQueQuitaLaImplosion", 29) == 50
                && EstI250("VidaQueQuitaLaImplosion", 44) == 75 && EstI250("VidaQueQuitaLaImplosion", 59) == 100,
                "pasos de " + menorPaso + " a " + mayorPaso + " · suma " + suma);

            // EL TIRÓN
            C250("el tirón del agujero según la distancia: 0,55 pegado al núcleo, 0,12 desde 900 px y proporcional por medio",
                Cerca250(EstF250("TirónDelAgujeroFinal", 0f), 0.55f) && Cerca250(EstF250("TirónDelAgujeroFinal", 450f), 0.335f, 0.0005f)
                && Cerca250(EstF250("TirónDelAgujeroFinal", 900f), 0.12f) && Cerca250(EstF250("TirónDelAgujeroFinal", 5000f), 0.12f)
                && Cerca250(Flot250(tipo, "FINAL_TIRON_CERCA"), 0.55f) && Cerca250(Flot250(tipo, "FINAL_TIRON_LEJOS"), 0.12f));

            // LA LEY DE LAS ONDAS
            C250("la ley de las ondas: 11 de daño con 12 o más de vida y nada por debajo (nunca mata)",
                EstI250("DañoDeLaOnda", 12) == 11 && EstI250("DañoDeLaOnda", 1000000) == 11 && EstI250("DañoDeLaOnda", 11) == 0 && EstI250("DañoDeLaOnda", 1) == 0
                && EnteroDe250(tipo, "GRITO_DAÑO_DE_LA_ONDA") == 11 && EnteroDe250(tipo, "GRITO_VIDA_QUE_LA_ONDA_NO_TOCA") == 12);

            // EL LÍMITE DEL CAMPO
            bool encogeBien = true;
            for (int r = 1; r < durImplosion; r++) if (EstF250("RadioDelAroEn", implosion, r) > EstF250("RadioDelAroEn", implosion, r - 1)) encogeBien = false;
            C250("el límite del campo mide 2000 px de radio hasta el final del agujero y, en la implosión, se contrae hasta un punto en el centro (un radio que solo baja)",
                Cerca250(Flot250(tipo, "RADIO_DEL_ARO"), 2000f) && Cerca250(EstF250("RadioDelAroEn", agujero, durAgujero - 1), 2000f)
                && Cerca250(EstF250("RadioDelAroEn", implosion, 0), 2000f) && EstF250("RadioDelAroEn", implosion, durImplosion - 1) == 0f && encogeBien);
            C250("el límite del campo se apaga al llegar al centro (entero hasta el tick 52 y apagado al acabar la implosión) y ya no existe en el colapso",
                EstF250("AlfaDelAroEn", agujero, 0) == 1f && EstF250("AlfaDelAroEn", implosion, 52) == 1f && EstF250("AlfaDelAroEn", implosion, durImplosion - 1) == 0f
                && EstF250("AlfaDelAroEn", colapso, 0) == 0f);

            // LAS PARTÍCULAS Y LOS PERNOS
            Type particula = typeof(global::AethonMod.Content.Projectiles.Jefes.ParticulaAbsorbidaProyectil);
            MethodInfo velocidad = particula.GetMethod("VelocidadDe", S250);
            float vmin = float.MaxValue, vmax = 0f;
            for (int i = 0; i < 60; i++)
            {
                float v = Convert.ToSingle(velocidad.Invoke(null, new object[] { i % 7, i * 0.37f, 200f + i * 31f }));
                vmin = Math.Min(vmin, v); vmax = Math.Max(vmax, v);
            }
            C250("las partículas que caen al agujero van acelerando de 4,5 a 8 px/t y mueren en la garganta (100 px del centro); salen de a dos cada 15 t: 40 en los cinco segundos",
                vmin >= 4.499f && vmax <= 8.001f && vmin < vmax && EnteroDe250(tipo, "FINAL_LA_GARGANTA") == 100
                && EnteroDe250(tipo, "FINAL_PARTICULAS_CADA") == 15 && EnteroDe250(tipo, "FINAL_PARTICULAS_CUANTAS") == 2 && durAgujero / 15 * 2 == 40,
                "velocidad de " + vmin + " a " + vmax);
            Type perno = typeof(global::AethonMod.Content.Projectiles.PernoDeRecuerdoProyectil);
            C250("el perno de los recuerdos busca al jugador sin virar más de 0,045 rad por tick y sale a 10 px/t",
                Cerca250(Flot250(perno, "GiroDelQuePersigue"), 0.045f) && Cerca250(Flot250(typeof(global::AethonMod.Content.NPCs.RecuerdoDelDios), "RapidezDelPerno"), 10f));
        }

        // ── ETAPA 1: el dios empieza a pelear; el banco lo baja al 33 % ───────
        private static void EsperarLaPelea250()
        {
            _muñecoSuelto = false;
            Muñeco();
            Player p = Main.player[0];
            p.statLife = p.statLifeMax2;
            NPC dios = Dios250();
            if (dios == null || !dios.active || dios.lifeMax <= 0) { Fallar250("el dios nace y empieza a pelear", "el dios no está activo"); return; }
            if ((int)dios.ai[0] != 1)
            {
                if (Vencio250(400)) Fallar250("el dios nace y empieza a pelear (≤ 400 t)", Estado250(dios));
                return;
            }
            _jefeTocado = true;
            dios.life = (int)(dios.lifeMax * 0.33f) - 1;
            Registrar("[v6.250] FINAL250 · " + Corrida250() + " · la pelea empezó (tick " + _tick + "): el banco baja la vida del dios al 33 % · daño de contacto " + dios.damage);
            Etapa250(2);
        }

        // ── ETAPA 2: llega la cinemática; en las corridas 2 y 3 se mata a los recuerdos ──
        private static void EsperarLaCinematica250()
        {
            _muñecoSuelto = false;
            Muñeco();
            Player p = Main.player[0];
            p.statLife = p.statLifeMax2;
            NPC dios = Dios250();
            if (dios == null || !dios.active) { Fallar250("el dios llega a su cinemática", "el dios ya no está"); return; }
            if (Entero250(dios.ModNPC, "_mAtaque") != A250_DEFINITIVO)
            {
                if (Vencio250(1500)) Fallar250("el dios llega a su cinemática (≤ 25 s después de bajar al 33 %)", Estado250(dios));
                return;
            }
            if (Vivos250(_v250Recuerdo) < 2)
            {
                if (Vencio250(120)) Fallar250("la cinemática empieza con los dos recuerdos vivos", "recuerdos vivos " + Vivos250(_v250Recuerdo));
                return;
            }
            string corrida = Corrida250();
            if (_v250Corrida == 2) { MatarRecuerdo250(0); MatarRecuerdo250(1); }
            if (_v250Corrida == 3) MatarRecuerdo250(0);
            ReiniciarCorrida250();
            Registrar("[v6.250] FINAL250 · " + corrida + " · la cinemática arranca · recuerdos vivos " + Vivos250(_v250Recuerdo)
                + " · duelo pendiente " + Entero250(dios.ModNPC, "_mDuelo") + " · ataque " + Entero250(dios.ModNPC, "_mAtaque"));
            Etapa250(3);
        }

        private static void MatarRecuerdo250(int version)
        {
            NPC n = Recuerdo250(version);
            if (n == null) return;
            n.life = 0;
            n.checkDead();
        }

        // ── ETAPA 3: LA CINEMÁTICA, tick a tick ────────────────────────────────
        private static void LaCinematica250()
        {
            NPC dios = Dios250();
            Player p = Main.player[0];
            if (dios == null || !dios.active) { Fallar250("el dios vive toda su cinemática", "el dios ya no está"); return; }
            bool activo = Entero250(dios.ModNPC, "_mAtaque") == A250_DEFINITIVO;
            if (!activo)
            {
                _v250DueloAlAcabar = Entero250(dios.ModNPC, "_mDuelo");
                CierraLaCorrida250(dios, p);
                Etapa250(4);
                return;
            }
            if (Vencio250(4200)) { Fallar250("la cinemática acaba (48,5 s)", Estado250(dios)); return; }

            byte fase = (byte)Entero250(dios.ModNPC, "_mDefFase");
            int reloj = Entero250(dios.ModNPC, "_mDefReloj");
            int lugar = Lugar250(fase);
            Vector2 ancla = Ancla250(dios);
            _muñecoSuelto = true;
            Muñeco();
            p.lifeRegen = 0; p.lifeRegenCount = 0;
            _v250MaxDuelo = Math.Max(_v250MaxDuelo, Entero250(dios.ModNPC, "_mDuelo"));

            // 1) EL ORDEN DE LAS FASES
            if (lugar != _v250LugarAnterior)
            {
                if (lugar != _v250LugarAnterior + 1) _v250OrdenBien = false;
                _v250LugarAnterior = lugar; _v250LugarVisto = lugar;
            }
            if (lugar == Lugar250(_q250Entrada)) _v250TicksEnEntrada++;
            if (lugar >= Lugar250(_q250GritoFinal)) _v250PernosVivosAlFinal = Math.Max(_v250PernosVivosAlFinal, Activos250(_v250Perno));

            // 2) LO QUE EL JUEGO ACABA DE HACER EN ESTE TICK
            LeerElTick250(dios, p, fase, reloj, lugar, ancla);

            // 3) DÓNDE VA EL MUÑECO EN EL TICK QUE VIENE
            PonerElMuñeco250(p, fase, reloj, lugar, ancla);
        }

        private static void LeerElTick250(NPC dios, Player p, byte fase, int reloj, int lugar, Vector2 ancla)
        {
            if (p.dead) _v250Murio = true;
            Pernos250();
            int agujero = Lugar250(_q250Agujero), implosion = Lugar250(_q250Implosion), colapso = Lugar250(_q250Colapso), estallido = Lugar250(_q250Estallido);
            float lejos = Vector2.Distance(p.Center, ancla);
            if (lugar == agujero)
            {
                MirarElAgujero250(dios, fase, reloj);
                if (reloj == 0) _v250VidaAntesDelAgujero = p.statLife;
                // LA MORDEDURA, con el golpe que da el juego (Morder250)
                if (reloj <= 8) Morder250(p);
                if (reloj == 9) _v250VidaTrasElAgujero = p.statLife;
                if (reloj == 15)
                {
                    _v250VelocidadALos600 = p.velocity;
                    _v250TironDeInstancia = TironDeInstancia250(dios, ancla + Q250_ALOS600);
                }
                if (reloj == 20) _v250VelocidadALos100 = p.velocity;
                if (reloj == 25) _v250VelocidadALos1500 = p.velocity;
                if (reloj >= Duracion250(_q250Agujero) - 10 && _v250VidaAlImplosionar < 0)
                {
                    p.statLife = _v250Corrida == 3 ? 50 : p.statLifeMax2;
                    _v250VidaAlImplosionar = p.statLife;
                }
            }
            else if (lugar == implosion)
            {
                MirarElAgujero250(dios, fase, reloj);
                if (reloj >= 0 && EstF250("AlfaDelAroEn", fase, reloj) > 0.01f)
                {
                    float aro = EstF250("RadioDelAroEn", fase, reloj);
                    float clavo = Math.Max(0f, aro - _q250Respiro);
                    // el juego actualiza a los jugadores antes que a los NPCs: la ley del aro corre con el
                    // radio del tick anterior y el aro se encoge después (hasta 50,84 px en un tick). El
                    // jugador puede quedar atrás del respiro como máximo ese paso del aro; como el respiro
                    // (72 px) es mayor que el paso mayor, nunca llega a pasar del aro. En el último tick
                    // el aro ya es un punto y el jugador tarda un tick más en llegar al centro.
                    float pasoDelAro = Math.Max(0f, EstF250("RadioDelAroEn", fase, reloj - 1) - aro);
                    _v250SobraDelAro = Math.Max(_v250SobraDelAro, lejos - clavo);
                    // v6.252 — la carta mandó a los DOS recuerdos a deambular
                    // PERSIGUIENDO al jugador: ahora vuelan a su lado y sus
                    // roces lo empujan (hasta ~70 px medidos) — el aro lo
                    // devuelve al tick siguiente (la distancia FINAL al
                    // centro, ≤ 8 px, sigue siendo la prueba dura de la
                    // contención). El margen viejo de 6 px era de cuando
                    // NADA volaba junto al jugador, y hacía el banco
                    // intermitente.
                    if (lejos > clavo + pasoDelAro + 80f) _v250AroBien = false;
                }
            }
            else if (lugar == colapso)
            {
                MirarElAgujero250(dios, fase, reloj);
                // el último tick de la implosión (reloj 59) cambia de fase dentro de su propia IA y el banco no
                // llega a verlo: la vida y el sitio al acabar la implosión se leen en el arranque del colapso
                if (reloj < 0 && _v250VidaTrasLaImplosion < 0) { _v250VidaTrasLaImplosion = p.statLife; _v250DistanciaAlFinal = lejos; }
                if (reloj == 6)
                {
                    _v250VelocidadDeControl = p.velocity;
                    _v250TironDeControl = TironDeInstancia250(dios, ancla + Q250_ALOS600);
                }
                if (reloj >= Duracion250(fase) - 5 && _v250VidaAlEstallar < 0)
                {
                    p.statLife = _v250Corrida == 3 ? 12 : p.statLifeMax2;
                    _v250VidaAlEstallar = p.statLife;
                }
            }
            else if (lugar == estallido)
            {
                if (lejos > 1f)
                {
                    float haciaFuera = Vector2.Dot(p.velocity, (p.Center - ancla) / lejos);
                    if (haciaFuera >= 3f)
                    {
                        _v250Empujones++;
                        _v250EmpujonMinimo = Math.Min(_v250EmpujonMinimo, haciaFuera);
                        _v250EmpujonMaximo = Math.Max(_v250EmpujonMaximo, haciaFuera);
                    }
                }
            }
            else if (lugar == Lugar250(_q250Aturdido))
            {
                if (_v250VidaAlAturdir < 0) _v250VidaAlAturdir = p.statLife;
            }
            // «antes del agujero» se mide en la bruma, que dura sus 60 t siempre; la entrada no sirve
            // porque sin recuerdos vivos se salta y el banco no llega a verla
            if (lugar == Lugar250(_q250Bruma) && reloj >= 0 && _v250TironAntesDelFinal < 0f)
                _v250TironAntesDelFinal = TironDeInstancia250(dios, ancla + Q250_ALOS600);
        }

        /// <summary>La vida máxima del muñeco para las cuentas del final. El juego la recalcula en
        /// cada tick (100, más 20 por cristal de vida y 5 por fruta: 500 como máximo) y recorta a
        /// ella la vida que pase de ahí, así que se le dan los cristales y las frutas, no solo el número.</summary>
        private static void VidaDeSobra250(Player p)
        {
            p.ConsumedLifeCrystals = 15; p.ConsumedLifeFruit = 20;
            p.statLifeMax = 500; p.statLifeMax2 = 500;
            p.statLife = 500;
        }

        /// <summary>LA MORDEDURA del agujero, con el golpe que da el juego. En un servidor dedicado el
        /// golpe de un proyectil hostil no se computa (Terraria.Projectile.Damage vuelve en netMode 2:
        /// lo computa el cliente del jugador golpeado), así que el banco lo da por el juego con la misma
        /// cuenta: daño variable por 2, sobre el muñeco sin inmunidad que lo toca; de ahí en adelante la
        /// inmunidad la gestiona el juego. Dentro del aro la ley del dios recorta el golpe a su techo.</summary>
        private static void Morder250(Player p)
        {
            if (p.immune || p.dead) return;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (!pr.active || pr.type != _v250Agujero || pr.damage <= 0 || !pr.Hitbox.Intersects(p.Hitbox)) continue;
                int bruto = Main.DamageVar(pr.damage, 0f - Main.player[pr.owner].luck) * 2;
                int direccion = p.Center.X < pr.Center.X ? -1 : 1;
                Terraria.DataStructures.PlayerDeathReason razon = Terraria.DataStructures.PlayerDeathReason.ByProjectile(-1, pr.whoAmI);
                Type tipoPreso = typeof(AethonMod.Content.Players.JugadorPresoDelDefinitivo);
                // los datos del jugador se piden por su tipo (GetModPlayer<T> por reflexión), como en V6218
                MethodInfo lectorDelPreso = null;
                foreach (MethodInfo m in typeof(Player).GetMethods())
                    if (m.Name == "GetModPlayer" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0) { lectorDelPreso = m; break; }
                object preso = lectorDelPreso.MakeGenericMethod(tipoPreso).Invoke(p, null);
                bool dentro = (bool)tipoPreso.GetMethod("EncerradoEnElAro", B250).Invoke(preso, null);
                _v250TechoDelAgujero = dentro ? Convert.ToInt32(tipoPreso.GetMethod("TechoDeDaño", S250).Invoke(null, new object[] { p })) : -1;
                // EL GOLPE ESPERADO se cuenta con las reglas del propio juego (defensa, grimorio y, dentro del
                // aro, la ley del dios): el mismo camino que sigue Player.Hurt antes de descontar la vida, sin
                // aplicarlo. Así el banco no tiene que copiar la fórmula del daño.
                Player.HurtModifiers reglas = new Player.HurtModifiers
                { DamageSource = razon, PvP = false, CooldownCounter = -1, Dodgeable = true, HitDirection = direccion };
                PlayerLoader.ModifyHurt(p, ref reglas);
                _v250GolpeEsperado = reglas.ToHurtInfo(bruto, p.statDefense, p.DefenseEffectiveness.Value, 4.5f, false).Damage;
                int vida = p.statLife;
                // argumentos por nombre: los de Player.Hurt en este tModLoader (pvp, quiet, cooldownCounter,
                // dodgeable, armorPenetration), como los que pasa el juego al herir con un proyectil hostil
                p.Hurt(razon, bruto, direccion, pvp: false, quiet: false, cooldownCounter: -1, dodgeable: true, armorPenetration: 0f);
                _v250GolpeDelAgujero = vida - p.statLife;
                _v250Mordidas++;
                return;
            }
        }

        private static void MirarElAgujero250(NPC dios, byte fase, int reloj)
        {
            int vivos = 0;
            Vector2 ancla = Ancla250(dios);
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                bool vivo = pr.active && pr.type == _v250Agujero && (int)pr.ai[0] == dios.whoAmI;
                if (!vivo)
                {
                    if (!pr.active) _v250VistoAgujero[i] = false;
                    continue;
                }
                vivos++;
                if (!_v250VistoAgujero[i]) { _v250VistoAgujero[i] = true; _v250AgujerosNacidos++; }
                if (Math.Abs(pr.scale - Escala250(fase, reloj)) > 0.002f) _v250EscalaBien = false;
                int muerde = fase == _q250Agujero ? (int)pr.ai[1] : 0;
                if (pr.damage != muerde) _v250MordiscoBien = false;
                if (fase == _q250Agujero && pr.damage > _v250DañoDelAgujero) _v250DañoDelAgujero = pr.damage;
                if (Vector2.Distance(pr.Center, ancla) > 1f) _v250EnElAncla = false;
            }
            if (vivos > 1) _v250UnSoloAgujero = false;
        }

        private static void PonerElMuñeco250(Player p, byte fase, int reloj, int lugar, Vector2 ancla)
        {
            int agujero = Lugar250(_q250Agujero), implosion = Lugar250(_q250Implosion), colapso = Lugar250(_q250Colapso), estallido = Lugar250(_q250Estallido);
            int finDelAgujero = Duracion250(_q250Agujero) - 10;
            Vector2 punto = ancla + Q250_DE_ESPERA;
            bool ciego = true, abrir = false, mover = true;
            if (lugar == agujero)
            {
                // LA MORDEDURA: el muñeco sobre el núcleo durante 9 t (a reloj 0 se le quita la inmunidad; luego la gestiona el juego)
                if (reloj <= 8) { punto = ancla; ciego = false; abrir = reloj == 0; }
                else if (reloj < 16) punto = ancla + Q250_ALOS600;
                else if (reloj < 21) punto = ancla + Q250_ALOS100;
                else if (reloj < 26) punto = ancla + Q250_ALOS1500;
                else if (reloj < finDelAgujero) punto = ancla + Q250_ALOS600;
                else punto = ancla + Q250_PARA_LA_IMPLOSION;
                if (reloj == 0 && (EnTilesSolidos250(ancla + Q250_ALOS600) || EnTilesSolidos250(ancla + Q250_ALOS100)
                    || EnTilesSolidos250(ancla + Q250_ALOS1500) || EnTilesSolidos250(ancla + Q250_PARA_LA_IMPLOSION)
                    || EnTilesSolidos250(ancla + Q250_PARA_EL_ESTALLIDO))) _v250PuntoEnTiles = true;
            }
            else if (lugar == implosion) mover = false;        // la implosión lo arrastra: el banco no lo mueve
            else if (lugar == colapso)
            {
                if (reloj == 5) punto = ancla + Q250_ALOS600;
                else if (reloj == 6) mover = false;
                else if (reloj >= 7) punto = ancla + Q250_PARA_EL_ESTALLIDO;
                else mover = false;
            }
            else if (lugar == estallido || lugar == Lugar250(_q250Aturdido)) punto = ancla + Q250_PARA_EL_ESTALLIDO;
            else p.statLife = p.statLifeMax2;

            if (mover) p.Center = punto;
            p.velocity = Vector2.Zero;
            if (abrir) { p.immune = false; p.immuneTime = 0; }
            else if (ciego) { p.immune = true; p.immuneTime = 30; }
        }

        private static void Pernos250()
        {
            Player presa = Main.player[0];
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                bool vivo = pr.active && pr.type == _v250Perno && pr.ai[2] == 1f;
                if (!vivo) { _v250VistoPerno[i] = false; continue; }
                if (!_v250VistoPerno[i] || pr.timeLeft > _v250VidaDelPerno[i]) _v250PernosNacidos++;
                float rumbo = pr.velocity.LengthSquared() > 0.01f ? pr.velocity.ToRotation() : 0f;
                if (_v250VistoPerno[i])
                {
                    float paso = Vector2.Distance(pr.Center, _v250CentroDelPerno[i]);
                    _v250PernoPasoMin = Math.Min(_v250PernoPasoMin, paso);
                    _v250PernoPasoMax = Math.Max(_v250PernoPasoMax, paso);
                    _v250PernoMuestras++;
                    float giro = MathHelper.WrapAngle(rumbo - _v250RumboDelPerno[i]);
                    _v250PernoGiroMax = Math.Max(_v250PernoGiroMax, Math.Abs(giro));
                    float deseado = (presa.Center - _v250CentroDelPerno[i]).ToRotation();
                    float falta = MathHelper.WrapAngle(deseado - _v250RumboDelPerno[i]);
                    if (Math.Abs(falta) > 0.02f)
                    {
                        _v250PernoViras++;
                        if (giro * falta > 0f || Math.Abs(giro) < 1e-5f) _v250PernoBienViradas++;
                    }
                }
                _v250VistoPerno[i] = true;
                _v250CentroDelPerno[i] = pr.Center;
                _v250RumboDelPerno[i] = rumbo;
                _v250VidaDelPerno[i] = pr.timeLeft;
            }
        }

        private static float TironMedido250(Vector2 v, Vector2 control, Vector2 desde)
        {
            if (float.IsNaN(v.X) || float.IsNaN(control.X)) return float.NaN;
            return Vector2.Dot(v - control, -desde / desde.Length());
        }

        // LO QUE SE EXIGE A CADA CORRIDA cuando la cinemática acaba
        private static void CierraLaCorrida250(NPC dios, Player p)
        {
            string c = Corrida250();
            bool sinRecuerdos = _v250Corrida == 2;

            C250("[" + c + "] la cinemática recorre sus dieciséis fases en orden, hasta el aturdido, y ahí acaba",
                _v250OrdenBien && _v250LugarVisto == Lugar250(_q250Aturdido) && _v250VidaAlAturdir >= 0, "último puesto " + _v250LugarVisto + " de 15");
            C250("[" + c + "] " + (sinRecuerdos
                    ? "sin recuerdos vivos no hay a quién tragar: la entrada al grimorio se salta (uno o dos ticks, en vez de 90) y el final llega igual"
                    : "con un recuerdo vivo la entrada al grimorio dura sus 90 t"),
                sinRecuerdos ? _v250TicksEnEntrada <= 2 : _v250TicksEnEntrada >= 90, "t en la entrada " + _v250TicksEnEntrada);
            C250("[" + c + "] el agujero nace UNA vez, en el ancla del dios; su escala viva sigue la cuenta y solo muerde mientras absorbe (al implotar y al colapsar ya no)",
                _v250AgujerosNacidos == 1 && _v250UnSoloAgujero && _v250EnElAncla && _v250EscalaBien && _v250MordiscoBien && _v250DañoDelAgujero > 0,
                "nacidos " + _v250AgujerosNacidos + " · daño de contacto " + _v250DañoDelAgujero);
            C250("[" + c + "] el agujero hiere UNA vez al jugador que lo toca mientras absorbe (en 9 t), con el golpe que dan las reglas del juego a su daño de contacto, y dentro del aro la ley del dios le pone techo (el golpe lo da el banco: en un servidor dedicado no lo computa el juego)",
                _v250VidaAntesDelAgujero > 0 && _v250Mordidas == 1 && _v250GolpeEsperado > 0
                    && _v250GolpeDelAgujero == _v250GolpeEsperado && _v250VidaAntesDelAgujero - _v250VidaTrasElAgujero == _v250GolpeEsperado
                    && (_v250TechoDelAgujero < 0 || _v250GolpeDelAgujero <= _v250TechoDelAgujero),
                "vida " + _v250VidaAntesDelAgujero + " → " + _v250VidaTrasElAgujero + " · daño de contacto " + _v250DañoDelAgujero
                    + " · golpe " + _v250GolpeDelAgujero + " · esperado " + _v250GolpeEsperado + " (techo del aro " + _v250TechoDelAgujero + ") · mordidas " + _v250Mordidas);

            float e600 = EstF250("TirónDelAgujeroFinal", Q250_ALOS600.Length());
            float e100 = EstF250("TirónDelAgujeroFinal", Q250_ALOS100.Length());
            float e1500 = EstF250("TirónDelAgujeroFinal", Q250_ALOS1500.Length());
            float t600 = TironMedido250(_v250VelocidadALos600, _v250VelocidadDeControl, Q250_ALOS600);
            float t100 = TironMedido250(_v250VelocidadALos100, _v250VelocidadDeControl, Q250_ALOS100);
            float t1500 = TironMedido250(_v250VelocidadALos1500, _v250VelocidadDeControl, Q250_ALOS1500);
            C250("[" + c + "] el agujero tira del jugador hacia su centro: más fuerte de cerca (a 141 px) que de lejos (0,12 desde 900 px)",
                Cerca250(t600, e600, 0.06f) && Cerca250(t100, e100, 0.06f) && Cerca250(t1500, e1500, 0.04f)
                && t100 > t600 + 0.1f && t600 > t1500 + 0.05f && !_v250PuntoEnTiles,
                "medido " + t100 + " / " + t600 + " / " + t1500 + " · cuenta " + e100 + " / " + e600 + " / " + e1500
                + (_v250PuntoEnTiles ? " · AVISO: un punto de prueba cayó dentro de tiles sólidos" : ""));
            C250("[" + c + "] el agujero solo tira mientras absorbe o implota: antes del agujero (en la bruma) y en el colapso no tira nada",
                Cerca250(_v250TironDeInstancia, e600, 0.001f) && _v250TironDeControl == 0f && _v250TironAntesDelFinal == 0f,
                "en el agujero " + _v250TironDeInstancia + " · en el colapso " + _v250TironDeControl + " · antes del final " + _v250TironAntesDelFinal);

            C250("[" + c + "] la implosión encoge el límite del campo hasta el centro y arrastra con él al jugador (puesto a 1237 px, acaba en el centro)",
                _v250AroBien && _v250DistanciaAlFinal >= 0f && _v250DistanciaAlFinal <= 8f && _v250VidaAlImplosionar > 0,
                "se pasa del aro como máximo " + _v250SobraDelAro.ToString("0.00") + " px · distancia final " + _v250DistanciaAlFinal.ToString("0.00") + " px");
            if (_v250Corrida == 3)
                C250("[" + c + "] con 50 de vida la implosión lo deja en 1 y no lo mata",
                    _v250VidaAlImplosionar == 50 && _v250VidaTrasLaImplosion == 1 && !p.dead, "vida " + _v250VidaAlImplosionar + " → " + _v250VidaTrasLaImplosion);
            else
                C250("[" + c + "] la implosión le quita exactamente 100 puntos de vida",
                    _v250VidaTrasLaImplosion == _v250VidaAlImplosionar - 100, "vida " + _v250VidaAlImplosionar + " → " + _v250VidaTrasLaImplosion);

            if (_v250Corrida == 3)
                C250("[" + c + "] con 12 de vida la primera onda le quita 11 y lo deja en 1: las demás no lo tocan y no muere",
                    _v250VidaAlEstallar == 12 && _v250VidaAlAturdir == 1 && !_v250Murio && _v250Empujones == 10,
                    "vida " + _v250VidaAlEstallar + " → " + _v250VidaAlAturdir + " · empujones " + _v250Empujones);
            else
            {
                C250("[" + c + "] el estallido lo empuja hacia fuera UNA vez por onda (diez empujones, uno al paso de cada frente)",
                    _v250Empujones == 10 && _v250EmpujonMinimo >= 3f,
                    "empujones " + _v250Empujones + " · de " + _v250EmpujonMinimo.ToString("0.00") + " a " + _v250EmpujonMaximo.ToString("0.00") + " px/t");
                C250("[" + c + "] cada onda le quita 11: 110 en total",
                    _v250VidaAlEstallar - _v250VidaAlAturdir == 110, "vida " + _v250VidaAlEstallar + " → " + _v250VidaAlAturdir);
            }
            C250("[" + c + "] el jugador no muere en el final", !_v250Murio);

            if (_v250Corrida == 1)
                C250("[" + c + "] el dios no debe ningún duelo: sus dos recuerdos siguen vivos hasta entrar en el grimorio",
                    _v250DueloAlAcabar == 0 && _v250MaxDuelo == 0 && Vivos250(_v250Recuerdo) == 0,
                    "duelo al acabar " + _v250DueloAlAcabar + " · máximo " + _v250MaxDuelo + " · recuerdos vivos " + Vivos250(_v250Recuerdo));
            else
                C250("[" + c + "] el duelo que el dios debe por su recuerdo muerto espera a que acabe la cinemática (no la interrumpe) y está pendiente al acabar",
                    _v250MaxDuelo > 0 && _v250DueloAlAcabar > 0, "duelo máximo " + _v250MaxDuelo + " · al acabar " + _v250DueloAlAcabar);

            // 103 = 23 andanadas de 3 del recuerdo de luz (69) más 17 andanadas de 2 del oscuro (34): la cuenta que mide el banco de las fases
            int pernosEsperados = _v250Corrida == 2 ? 0 : _v250Corrida == 3 ? 34 : 103;
            C250("[" + c + "] salen " + pernosEsperados + " pernos" + (_v250Corrida == 1 ? " (23 andanadas de la luz por 3 y 17 del oscuro por 2)" : ""),
                _v250PernosNacidos == pernosEsperados, "nacidos " + _v250PernosNacidos);
            if (_v250Corrida != 2)
                C250("[" + c + "] los pernos vuelan a 10 px/t, no viran más de 0,045 rad por tick y siempre viran hacia el jugador",
                    _v250PernoMuestras > 200 && _v250PernoPasoMin >= 9.9f && _v250PernoPasoMax <= 10.1f && _v250PernoGiroMax <= 0.0455f
                    && _v250PernoViras > 50 && _v250PernoBienViradas == _v250PernoViras,
                    "paso de " + _v250PernoPasoMin.ToString("0.000") + " a " + _v250PernoPasoMax.ToString("0.000") + " · giro máximo "
                    + _v250PernoGiroMax.ToString("0.00000") + " · viradas " + _v250PernoBienViradas + " de " + _v250PernoViras
                    + " · muestras " + _v250PernoMuestras);
            C250("[" + c + "] los pernos se apagan con su recuerdo: desde el grito final no queda ninguno", _v250PernosVivosAlFinal == 0,
                "vivos tras la entrada " + _v250PernosVivosAlFinal);
        }

        // ── ETAPA 4: tras la cinemática — el duelo pendiente se agota ─────────
        private static void ElDuelo250()
        {
            _muñecoSuelto = true;
            Muñeco();
            Player p = Main.player[0];
            p.immune = true; p.immuneTime = 30;
            p.lifeRegen = 0; p.lifeRegenCount = 0;
            NPC dios = Dios250();
            if (dios == null || !dios.active) { Fallar250("el dios sigue vivo tras su cinemática", "ya no está"); return; }
            int duelo = Entero250(dios.ModNPC, "_mDuelo");
            if (_v250Corrida == 1)
            {
                if (duelo != 0) { Fallar250("tras la cinemática el dios no debe ningún duelo", "duelo " + duelo); return; }
                MatarAlDios250();
                return;
            }
            if (duelo > 0)
            {
                _v250TicksDeDuelo++;
                if (Vencio250(300)) Fallar250("el duelo se agota (≤ 5 s)", "duelo " + duelo);
                return;
            }
            C250("[" + Corrida250() + "] el duelo se abre al acabar la cinemática y dura sus tres segundos (180 t)",
                Math.Abs(_v250TicksDeDuelo - _q250DueloDuracion) <= 2,
                "t de duelo " + _v250TicksDeDuelo + " · ataque del dios entonces " + Entero250(dios.ModNPC, "_mAtaque"));
            MatarAlDios250();
        }

        private static void MatarAlDios250()
        {
            NPC dios = Dios250();
            if (dios != null && dios.active) { _jefeTocado = true; dios.life = 0; dios.checkDead(); }
            Etapa250(5);
        }

        // ── ETAPA 5: el dios muerto deja el campo; nace el siguiente ──────────
        private static void CambiarDeDios250()
        {
            NPC dios = Dios250();
            if (dios != null && dios.active)
            {
                if (Vencio250(600)) Fallar250("el dios muerto deja el campo (≤ 10 s)", Estado250(dios));
                return;
            }
            Player p = Main.player[0];
            p.immune = false; p.immuneTime = 0;
            p.statLife = p.statLifeMax2;
            p.dead = false;
            _muñecoSuelto = false;
            C250("[" + Corrida250() + "] el dios muerto deja el campo limpio: no queda ningún recuerdo ni ningún agujero",
                Vivos250(_v250Recuerdo) == 0 && Activos250(_v250Agujero) == 0,
                "recuerdos vivos " + Vivos250(_v250Recuerdo) + " · agujeros " + Activos250(_v250Agujero));
            if (_v250Corrida >= 3) { _v250Etapa = 100; return; }
            _v250Corrida++;
            NacerDios250();
            Etapa250(1);
        }
    }
}
