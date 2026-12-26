// AethonArnes/V6246.cs — EL BANCO DE LA v6.246: LAS TRES FASES Y SU COREOGRAFÍA (solo sandbox; NUNCA se publica).
//
//   modo «fases246»: el dios pelea de verdad contra el muñeco del servidor y el
//   banco mide, tick a tick, lo de esta versión:
//     A) FASE 1 · LA RUEDA SOLAR: al bajar al 80 % se pide una sola vez, nace
//        en una frontera de ataque, el dios se está quieto, lanza sus ocho
//        abanicos de cinco rayos y cierra con dos haces; después el ciclo fijo
//        sigue y la rueda ya no se repite.
//     B) FASE 2 · YA NO HAY CONVOCATORIA (v6.249): tras el cine no nace ningún
//        recuerdo —ya no es un jefe aparte— y la pelea sigue su curso.
//     C) FASE 3 · LA CINEMÁTICA (v6.250): tras el rugido llega el ataque
//        definitivo y AL ARRANCAR el dios saca de su cuerpo DOS recuerdos (el
//        de luz y el oscuro: sin corona ni barra, sin botín, con el 8 % de la
//        vida del dios y obedientes a él). El de luz persigue a la presa y se
//        queda SIEMPRE A SU ESPALDA; el oscuro da vueltas alrededor del dios;
//        los dos lanzan pernos que persiguen a la presa, pero solo desde que
//        el dios la soltó; los dos sobreviven a cada cambio de fase; y en la
//        fase ENTRADA se meten en el cuerpo del dios y se apagan dentro: sin
//        duelo, sin cobrarlos como jefe, sin botín, y la pelea sigue.
//     D) SI EL DIOS CAE EN MEDIO DE LA CINEMÁTICA: un segundo dios repite la
//        entrada a la cinemática, cae con sus dos recuerdos en su puesto, y
//        los recuerdos se desvanecen en lugar de quedar huérfanos.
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
        private const BindingFlags B246 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private const BindingFlags S246 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        // las fases de la cinemática (AethonSellado.D_*): son internas del mod y aquí van por su número (no van por orden)
        private const byte D246_GRITO = 0, D246_OJOS = 2, D246_CUBO = 3, D246_DODECAEDRO = 4, D246_ICOSAEDRO = 5,
            D246_EXPLOSION = 6, D246_CAMARA = 7, D246_ATURDIDO = 9, D246_ATRACCION = 10, D246_ENTRADA = 11,
            D246_GRITO_FINAL = 12, D246_BRUMA = 13, D246_AGUJERO = 14, D246_IMPLOSION = 15, D246_COLAPSO = 16, D246_ESTALLIDO = 17;
        private const int A246_DEFINITIVO = 21;   // el ataque de la cinemática (MotorDivino.A_DEFINITIVO)
        // la cuenta a mano de las andanadas (cuenta_andanadas.py): el dios suelta a la presa en el tick 270 de la escena
        private const int V246_PRIMERA_ANDANADA = 270;
        private const int V246_PERNOS_EN_EL_CUBO = 36, V246_PERNOS_EN_EL_DODECAEDRO = 15, V246_PERNOS_EN_EL_ICOSAEDRO = 29;
        private const int V246_PERNOS_HASTA_LA_CAMARA = 103, V246_PERNOS_DE_LA_LUZ = 72, V246_PERNOS_DEL_OSCURO = 34;
        private static bool _v246Cerrado, _v246DiosVivo, _v246Quieto;
        private static int _v246Bien, _v246Mal, _v246Tick, _v246Etapa, _v246Desde, _v246Dios = -1, _v246Presa = -1;
        private static int _v246NacidosRayos, _v246MaxRayos, _v246NacidosHaces, _v246MaxHaces, _v246PrevRayos, _v246PrevHaces;
        private static int _v246Rayo, _v246Haz, _v246Perno, _v246Recuerdo;
        // el arranque de la cinemática
        private static bool _v246VioRecuerdo, _v246Fase3Vista;
        // v6.251 — la ira de la fase 2 (el cine cada 60 s trae recuerdos a la fase 2)
        private static bool _v246VioPrimeraIra, _v246VioRecuerdoEnCine, _v246VioLosDosEnCine;
        private static bool _v246DueloVisto, _v246Botin, _v246SeFueAntes;
        private static int _v246AtaqueAnterior = -1, _v246AtaquesVistos, _v246VecesSellado, _v246Items;
        // la tabla de fases del mod (leída por reflexión) y lo que el banco cuenta con ella
        private static byte[] _v246Fases = new byte[0];
        private static int[] _v246Duraciones = new int[0];
        // el seguimiento tick a tick de los dos recuerdos
        private static bool[] _v246VivoEn = new bool[16];        // las fases en que el banco vio a los DOS vivos
        private static int[] _v246PernosDe = new int[16];        // los pernos nacidos en cada fase
        private static bool[] _v246FinalVisto = new bool[16];   // las fases del final que la cinemática recorrió
        private static int[] _v246VidaDelPerno = new int[Main.maxProjectiles];
        private static bool[] _v246VistoPerno = new bool[Main.maxProjectiles];
        private static int _v246CambiosVistos, _v246CambiosConLosDos, _v246PernosNacidos, _v246PernosDeLaLuz, _v246PernosDelOscuro;
        private static int _v246PernosAntesDeSoltar, _v246PernosMalos;
        private static int _v246TicksAsentado, _v246TicksPegado;   // v6.251: los asentados y los pegados a la presa
        private static int _v246FinalUltimo = -1, _v246RelojAlApagarse = -1;
        private static float _v246MaxAlPuestoLuz, _v246MaxAlPuestoOscuro;
        private static float _v246MaxAlAnclaLuz, _v246SumaALaPresa;   // v6.251: el deambular y su distancia a la presa
        private static float _v246RadioDelAro = 2000f;                  // v6.251: el radio del aro (interno: por reflexión)
        private static float _v246MinAlAnclaOscuro = float.MaxValue, _v246MaxAlAnclaOscuro, _v246GiroDelOscuro, _v246AnguloAnterior;
        private static float _v246MinAlDiosLuz = float.MaxValue, _v246MinAlDiosOscuro = float.MaxValue;
        private static bool _v246HabiaAngulo, _v246FinalEnOrden = true;
        private static bool _v246HierroAlNacer, _v246MuerdeAlNacer, _v246HierroEnPuesto, _v246SinDienteEnPuesto,
            _v246HierroAlEntrar, _v246MuerdeAlEntrar;

        private static void C246(string que, bool bien, string detalle = "")
        {
            _v246Bien += bien ? 1 : 0;
            _v246Mal += bien ? 0 : 1;
            Registrar("[v6.246] FASES246 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        // El motor del dios guarda su ataque, su paso y su fase en campos
        // privados: el arnés es OTRO mod y los lee por reflexión.
        private static int Entero246(object o, string nombre) { return Convert.ToInt32(o.GetType().GetField(nombre, B246).GetValue(o)); }
        private static bool Logico246(object o, string nombre) { return (bool)o.GetType().GetField(nombre, B246).GetValue(o); }
        private static void Etapa246(int etapa) { _v246Etapa = etapa; _v246Desde = _v246Tick; }
        private static int T246() { return _v246Tick - _v246Desde; }
        private static bool Vencio246(int ticks) { return T246() > ticks; }
        private static NPC Dios246() { return _v246Dios >= 0 && _v246Dios < Main.maxNPCs ? Main.npc[_v246Dios] : null; }
        // la cinemática de las geometrías: su fase, su reloj y el ancla sobre la que se monta
        private static byte Cine246(NPC dios) { return (byte)Entero246(dios.ModNPC, "_mDefFase"); }
        private static int Reloj246(NPC dios) { return Entero246(dios.ModNPC, "_mDefReloj"); }
        private static Vector2 Ancla246(NPC dios) { return (Vector2)dios.ModNPC.GetType().GetField("_mDefAncla", B246).GetValue(dios.ModNPC); }
        private static string Cine246Texto(NPC dios) { return "cine " + Cine246(dios) + " · reloj " + Reloj246(dios); }

        // LA TABLA DE FASES DEL MOD, leída al arrancar: el orden de la cinemática
        // y cuánto dura cada fase. Con ella el banco cuenta por su cuenta el
        // reloj de la escena y el puesto de cada recuerdo.
        private static void LeerLaEscena246()
        {
            Type tipo = typeof(global::AethonMod.Content.NPCs.AethonSellado);
            _v246Fases = (byte[])tipo.GetField("FasesDelDefinitivo", S246).GetValue(null);
            MethodInfo duracion = tipo.GetMethod("DuracionDeLaFaseDelDefinitivo", S246);
            _v246Duraciones = new int[_v246Fases.Length];
            for (int i = 0; i < _v246Fases.Length; i++)
                _v246Duraciones[i] = Convert.ToInt32(duracion.Invoke(null, new object[] { _v246Fases[i] }));
            // v6.251 — EL RADIO DEL ARO (constante interna del dios: por
            // reflexión, como todo lo suyo que el banco mira)
            object aro = tipo.GetField("RADIO_DEL_ARO", S246)?.GetValue(null);
            if (aro is float elAro) _v246RadioDelAro = elAro;
        }
        /// <summary>El puesto de una fase dentro de la cinemática (−1 si no está en ella).</summary>
        private static int Lugar246(byte fase) { return Array.IndexOf(_v246Fases, fase); }
        /// <summary>El reloj de la escena contado a mano: los ticks que han pasado desde que arrancó la cinemática.</summary>
        private static int Escena246(byte fase, int reloj)
        {
            int lugar = Lugar246(fase);
            if (lugar < 0) return -1;
            int antes = 0;
            for (int i = 0; i < lugar; i++) antes += _v246Duraciones[i];
            return antes + Math.Max(0, reloj);
        }
        /// <summary>El puesto de un recuerdo, contado a mano con las constantes
        /// públicas del mod: el de luz DEAMBULA por el aro (v6.251 — un
        /// Lissajous lento alrededor del ancla, con la semilla del dios); el
        /// oscuro, dando vueltas alrededor del ancla.</summary>
        private static Vector2 Puesto246(Player presa, Vector2 ancla, int escena, int version)
        {
            if (version == 0)
            {
                // v6.251 — EL DEAMBULAR (la carta: «debe deambular dentro de
                // los límites del círculo con shader»): la misma cuenta del
                // mod, con sus constantes públicas y el radio del aro (que es
                // interno: se lee por reflexión al arrancar el banco).
                float paso = escena * global::AethonMod.Content.NPCs.RecuerdoDelDios.PasoDelDeambular + _v246Dios * 0.017f;
                float radio = _v246RadioDelAro - global::AethonMod.Content.NPCs.RecuerdoDelDios.MargenDelDeambular;
                return ancla + new Vector2(
                    MathF.Sin(paso * 0.83f) * radio * global::AethonMod.Content.NPCs.RecuerdoDelDios.AnchoDelDeambular,
                    MathF.Sin(paso * 1.31f + 1.7f) * radio * global::AethonMod.Content.NPCs.RecuerdoDelDios.AltoDelDeambular);
            }
            float angulo = escena * global::AethonMod.Content.NPCs.RecuerdoDelDios.GiroDelOrbitante;
            return ancla + new Vector2(MathF.Cos(angulo) * global::AethonMod.Content.NPCs.RecuerdoDelDios.RadioDelOrbitaX,
                MathF.Sin(angulo) * global::AethonMod.Content.NPCs.RecuerdoDelDios.RadioDelOrbitaY);
        }
        /// <summary>Lo nacido que está un recuerdo (0 → 1 durante sus primeros 40 ticks de la escena).</summary>
        private static float Nacio246(int escena)
            => MathHelper.Clamp((escena + 1f) / global::AethonMod.Content.NPCs.RecuerdoDelDios.NaceEn, 0f, 1f);

        // el recuerdo de una versión (0: luz · 1: oscuro) si sigue vivo
        private static NPC Recuerdo246(int version)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.type == _v246Recuerdo && ((int)n.ai[2] == 1 ? 1 : 0) == version) return n;
            }
            return null;
        }
        // el duelo y el botín: el dios recoge a sus recuerdos sin abrir el duelo ni soltar nada
        private static void Vigilar246(NPC dios)
        {
            if (dios == null) return;
            if (Entero246(dios.ModNPC, "_mDuelo") > 0) _v246DueloVisto = true;
            if (Items246(Ancla246(dios)) > _v246Items) _v246Botin = true;
        }
        // los objetos del mod caídos cerca del ancla: los recuerdos no deben soltar ninguno
        private static int Items246(Vector2 ancla)
        {
            int n = 0;
            for (int i = 0; i < Main.maxItems; i++)
            {
                Item it = Main.item[i];
                if (it.active && it.ModItem != null && it.ModItem.Mod.Name == "AethonMod" && Vector2.Distance(it.Center, ancla) < 900f) n++;
            }
            return n;
        }

        private static int Activos246(int tipo)
        {
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++) if (Main.projectile[i].active && Main.projectile[i].type == tipo) n++;
            return n;
        }
        private static int Vivos246(int tipo)
        {
            int n = 0;
            for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) n++;
            return n;
        }
        private static int TipoProyectil246(string nombre)
        {
            ModContent.TryFind<ModProjectile>("AethonMod", nombre, out ModProjectile mp);
            return mp == null ? -1 : mp.Type;
        }
        private static int TipoNpc246(string nombre)
        {
            ModContent.TryFind<ModNPC>("AethonMod", nombre, out ModNPC m);
            return m == null ? -1 : m.Type;
        }
        private static string Estado246(NPC dios)
        {
            if (dios == null) return "sin dios";
            return "vida " + dios.life + "/" + dios.lifeMax + " · ataque " + Entero246(dios.ModNPC, "_mAtaque")
                + " · paso " + Entero246(dios.ModNPC, "_mPaso") + " · fase " + Entero246(dios.ModNPC, "_mFaseVida")
                + " · duelo " + Entero246(dios.ModNPC, "_mDuelo") + " · activo " + dios.active;
        }
        private static void Fallar246(string que, string detalle)
        {
            C246(que, false, "etapa " + _v246Etapa + " · t+" + T246() + " · " + detalle);
            _v246Etapa = 99;
        }

        private static void PasoFases246()
        {
            if (_v246Cerrado) return;
            _v246Tick++;
            try { BancoFases246(); }
            catch (Exception ex)
            {
                C246("el banco de las fases corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v246Etapa = 99;
            }
            if (_v246Etapa == 99 || _v246Tick > 60 * 60 * 8) { CerrarFases246(); }
        }

        /// <summary>EL SEGUIMIENTO DE LOS DOS RECUERDOS en un tick de la
        /// cinemática: de hierro y sin morder mientras nacen; en su puesto
        /// cuando ya nacieron; y hundirse en el dios mientras entran.</summary>
        private static void Seguir246(NPC dios, Player presa, int escena, bool entrando)
        {
            NPC luz = Recuerdo246(0), oscuro = Recuerdo246(1);
            if (luz == null || oscuro == null) return;
            if (entrando)
            {
                _v246MinAlDiosLuz = Math.Min(_v246MinAlDiosLuz, Vector2.Distance(luz.Center, dios.Center));
                _v246MinAlDiosOscuro = Math.Min(_v246MinAlDiosOscuro, Vector2.Distance(oscuro.Center, dios.Center));
                if (luz.dontTakeDamage || oscuro.dontTakeDamage) _v246HierroAlEntrar = true;
                if (luz.damage > 0 || oscuro.damage > 0) _v246MuerdeAlEntrar = true;
                return;
            }
            bool asentado = Nacio246(escena) >= 1f;
            // v6.251 — EL HIERRO Y EL MORDISCO SE MIRAN LEJOS DE LA FRONTERA DEL
            // NACIMIENTO: si el hueco del recuerdo es MENOR que el del dios se
            // actualiza antes y lee el reloj del tick anterior (hierro un tick
            // más tarde); si es MAYOR, lee el reloj nuevo (muerde un tick antes).
            // Los ticks de la frontera son la carrera del orden de actualización
            // — no una rotura de la letra — y no se muestrean.
            bool naciendoDeVeras = escena <= global::AethonMod.Content.NPCs.RecuerdoDelDios.NaceEn - 2;
            bool asentadoDeVeras = escena >= global::AethonMod.Content.NPCs.RecuerdoDelDios.NaceEn + 2;
            Vector2 ancla = Ancla246(dios);

            // EL DE LUZ: DEAMBULA POR EL ARO (v6.251 — la carta: «debe
            // deambular dentro de los límites del círculo con shader pero
            // siempre concentrado y atacando al jugador»)
            if (luz.dontTakeDamage) { if (asentadoDeVeras) _v246HierroEnPuesto = true; else if (naciendoDeVeras) _v246HierroAlNacer = true; }
            if (asentadoDeVeras) { if (luz.damage <= 0) _v246SinDienteEnPuesto = true; }
            else if (naciendoDeVeras && luz.damage > 0) _v246MuerdeAlNacer = true;
            if (asentado)
            {
                float alPuesto = Vector2.Distance(luz.Center, Puesto246(presa, ancla, escena, 0));
                _v246MaxAlPuestoLuz = Math.Max(_v246MaxAlPuestoLuz, alPuesto);
                float alAncla = Vector2.Distance(luz.Center, ancla);
                _v246MaxAlAnclaLuz = Math.Max(_v246MaxAlAnclaLuz, alAncla);
                // «sin pegarse al jugador»: la cuenta de los ticks que pasó
                // cerca de la presa (menos de Rodeo px) y la distancia media
                float aLaPresa = Vector2.Distance(luz.Center, presa.Center);
                _v246SumaALaPresa += aLaPresa;
                _v246TicksAsentado++;
                if (aLaPresa < global::AethonMod.Content.NPCs.RecuerdoDelDios.Rodeo) _v246TicksPegado++;
            }

            // EL OSCURO: dando vueltas alrededor del dios (el hierro y el
            // mordisco, lejos de la frontera del nacimiento igual que el de luz)
            if (oscuro.dontTakeDamage) { if (asentadoDeVeras) _v246HierroEnPuesto = true; else if (naciendoDeVeras) _v246HierroAlNacer = true; }
            if (asentadoDeVeras) { if (oscuro.damage <= 0) _v246SinDienteEnPuesto = true; }
            else if (naciendoDeVeras && oscuro.damage > 0) _v246MuerdeAlNacer = true;
            if (asentado)
            {
                _v246MaxAlPuestoOscuro = Math.Max(_v246MaxAlPuestoOscuro, Vector2.Distance(oscuro.Center, Puesto246(presa, ancla, escena, 1)));
                float alAncla = Vector2.Distance(oscuro.Center, ancla);
                _v246MinAlAnclaOscuro = Math.Min(_v246MinAlAnclaOscuro, alAncla);
                _v246MaxAlAnclaOscuro = Math.Max(_v246MaxAlAnclaOscuro, alAncla);
                // el ángulo alrededor del ancla, tick a tick: el giro total es la suma
                float angulo = MathF.Atan2(oscuro.Center.Y - ancla.Y, oscuro.Center.X - ancla.X);
                if (_v246HabiaAngulo)
                {
                    float delta = angulo - _v246AnguloAnterior;
                    if (delta > MathHelper.Pi) delta -= MathHelper.TwoPi;
                    if (delta < -MathHelper.Pi) delta += MathHelper.TwoPi;
                    _v246GiroDelOscuro += Math.Abs(delta);
                }
                _v246AnguloAnterior = angulo;
                _v246HabiaAngulo = true;
            }
        }

        /// <summary>LOS PERNOS que nacen en este tick (por el hueco: otro
        /// proyectil en el mismo hueco con más tiempo de vida acaba de nacer).</summary>
        private static void ContarPernos246(NPC dios, Player presa, int lugar, int escena)
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != _v246Perno) continue;
                bool nace = !_v246VistoPerno[i] || pr.timeLeft > _v246VidaDelPerno[i];
                _v246VistoPerno[i] = true;
                _v246VidaDelPerno[i] = pr.timeLeft;
                if (!nace) continue;
                _v246PernosNacidos++;
                if (lugar >= 0 && lugar < _v246PernosDe.Length) _v246PernosDe[lugar]++;
                if (escena < V246_PRIMERA_ANDANADA) _v246PernosAntesDeSoltar++;
                NPC dueno = pr.ai[0] >= 0 && pr.ai[0] < Main.maxNPCs ? Main.npc[(int)pr.ai[0]] : null;
                bool suyo = dueno != null && dueno.active && dueno.type == _v246Recuerdo && (int)dueno.ai[0] == dios.whoAmI;
                if (!suyo || pr.ai[2] != 1f || (int)pr.ai[1] != presa.whoAmI || pr.damage <= 0 || !pr.hostile) _v246PernosMalos++;
                else if ((int)dueno.ai[2] == 1) _v246PernosDelOscuro++;
                else _v246PernosDeLaLuz++;
            }
        }

        private static void BancoFases246()
        {
            if (_v246Etapa == 0)
            {
                _v246Rayo = TipoProyectil246("RayoSolarSelladoProyectil");
                _v246Haz = TipoProyectil246("HazSolarSelladoProyectil");
                _v246Perno = TipoProyectil246("PernoDeRecuerdoProyectil");
                _v246Recuerdo = TipoNpc246("RecuerdoDelDios");
                for (int i = 0; i < Main.maxPlayers; i++) if (Main.player[i].active) { _v246Presa = i; break; }
                LeerLaEscena246();
                int total = 0;
                for (int i = 0; i < _v246Duraciones.Length; i++) total += _v246Duraciones[i];
                C246("los cuatro tipos del banco existen, hay un muñeco activo y la tabla de fases del mod es la de esta versión (16 fases, 2910 t)",
                    _v246Rayo >= 0 && _v246Haz >= 0 && _v246Perno >= 0 && _v246Recuerdo >= 0 && _v246Presa >= 0
                    && _v246Fases.Length == 16 && total == 2910 && _v246Fases[0] == D246_ATRACCION && _v246Fases[8] == D246_ENTRADA
                    && Escena246(D246_GRITO, 120) == V246_PRIMERA_ANDANADA,
                    "rayo " + _v246Rayo + " · haz " + _v246Haz + " · perno " + _v246Perno + " · recuerdo " + _v246Recuerdo
                    + " · presa " + _v246Presa + " · fases " + _v246Fases.Length + " · " + total + " t");
                if (_v246Rayo < 0 || _v246Haz < 0 || _v246Perno < 0 || _v246Recuerdo < 0 || _v246Presa < 0
                    || _v246Fases.Length != 16 || total != 2910 || Escena246(D246_GRITO, 120) != V246_PRIMERA_ANDANADA)
                { _v246Etapa = 99; return; }
                Player p0 = Main.player[_v246Presa];
                p0.statLifeMax2 = Math.Max(p0.statLifeMax2, 20000);
                p0.statLife = p0.statLifeMax2;
                NacerDios246();
                Etapa246(1);
                return;
            }
            Player presa = Main.player[_v246Presa];
            if (presa.active) { presa.dead = false; presa.statLife = presa.statLifeMax2; }
            // (v6.251 — LA VUELTA DE LA PRESA MURIÓ: contaba los ticks en los
            //  que el puesto de la ESPALDA saltaba de lado al girar la presa;
            //  el de luz ya no vive a su espalda — DEAMBULA por el aro.)
            NPC dios = Dios246();
            // el banco mata a sus dioses a propósito en las etapas 13 y 16: desde ahí ya no se exige que viva
            if (_v246DiosVivo && (dios == null || !dios.active))
            {
                Fallar246("el dios sigue en pelea durante todo el banco", Estado246(dios));
                return;
            }
            switch (_v246Etapa)
            {
                case 1:   // LA PETICIÓN: vida al 80 %
                {
                    if (T246() == 120) dios.life = (int)(dios.lifeMax * 0.80f);
                    if (T246() > 120 && Logico246(dios.ModNPC, "_mRuedaPendiente"))
                    {
                        C246("al bajar al 80 % la rueda solar se pide (una sola vez)", !Logico246(dios.ModNPC, "_mRuedaDada"),
                            "t+" + (T246() - 120) + " · " + Estado246(dios));
                        Etapa246(2);
                    }
                    else if (Vencio246(120 + 600)) Fallar246("la rueda solar se pide al 80 % de vida", Estado246(dios));
                    break;
                }
                case 2:   // EL NACIMIENTO: en una frontera de ataque
                {
                    int ataque = Entero246(dios.ModNPC, "_mAtaque");
                    if (ataque == 22)
                    {
                        C246("la rueda nace cuando termina el ataque en curso", true, "t+" + T246() + " · " + Estado246(dios));
                        _v246NacidosRayos = 0; _v246NacidosHaces = 0; _v246MaxRayos = 0; _v246MaxHaces = 0; _v246Quieto = true;
                        _v246PrevRayos = Activos246(_v246Rayo); _v246PrevHaces = Activos246(_v246Haz);
                        Etapa246(3);
                    }
                    else if (Vencio246(2400)) Fallar246("la rueda nace tras el ataque en curso (≤ 40 s)", Estado246(dios));
                    break;
                }
                case 3:   // LA RUEDA: quieto, rayos, haces, y devuelve el turno
                {
                    int ataque = Entero246(dios.ModNPC, "_mAtaque");
                    int rayos = Activos246(_v246Rayo), haces = Activos246(_v246Haz);
                    if (rayos > _v246PrevRayos) _v246NacidosRayos += rayos - _v246PrevRayos;
                    if (haces > _v246PrevHaces) _v246NacidosHaces += haces - _v246PrevHaces;
                    _v246PrevRayos = rayos; _v246PrevHaces = haces;
                    _v246MaxRayos = Math.Max(_v246MaxRayos, rayos); _v246MaxHaces = Math.Max(_v246MaxHaces, haces);
                    if (dios.velocity.Length() > 1f) _v246Quieto = false;
                    if (ataque != 22)
                    {
                        C246("la rueda es un ataque quieto (el dios no se mueve)", _v246Quieto, "t+" + T246());
                        C246("la rueda lanza sus ocho abanicos de cinco rayos", _v246NacidosRayos >= 20 || _v246MaxRayos >= 20,
                            "nacidos " + _v246NacidosRayos + " · máximo a la vez " + _v246MaxRayos);
                        C246("la rueda cierra con dos haces", _v246NacidosHaces >= 2 || _v246MaxHaces >= 2,
                            "nacidos " + _v246NacidosHaces + " · máximo a la vez " + _v246MaxHaces);
                        bool dada = Logico246(dios.ModNPC, "_mRuedaDada"), pedida = Logico246(dios.ModNPC, "_mRuedaPendiente");
                        C246("tras la rueda el ciclo sigue (dada, ya no pendiente, otro ataque)", dada && !pedida,
                            "dada " + dada + " · pendiente " + pedida + " · " + Estado246(dios));
                        dios.life = (int)(dios.lifeMax * 0.70f);
                        Etapa246(4);
                    }
                    else if (Vencio246(900)) Fallar246("la rueda termina y devuelve el turno", Estado246(dios));
                    break;
                }
                case 4:   // NO SE REPITE: al 70 % ya no se pide; luego al 60 % → fase 2
                {
                    if (T246() < 240) break;
                    C246("la rueda no se repite (al 70 % ya no se pide)",
                        !Logico246(dios.ModNPC, "_mRuedaPendiente") && Entero246(dios.ModNPC, "_mAtaque") != 22, Estado246(dios));
                    dios.life = (int)(dios.lifeMax * 0.60f);
                    Etapa246(5);
                    break;
                }
                case 5:
                {
                    if (Entero246(dios.ModNPC, "_mFaseVida") == 2) { C246("al 60 % el dios entra en la fase 2", true, "t+" + T246()); Etapa246(6); }
                    else if (Vencio246(240)) Fallar246("al 60 % el dios entra en la fase 2", Estado246(dios));
                    break;
                }
                case 6:   // v6.251 — LA FASE 2 YA TIENE SU IRA CADA 60 s: EL CINE NACE, TRAE RECUERDOS Y SE LOS LLEVA
                {
                    bool cineDeGeometrias = Entero246(dios.ModNPC, "_mAtaque") == A246_DEFINITIVO;
                    int vivos = Vivos246(_v246Recuerdo);
                    if (cineDeGeometrias)
                    {
                        if (!_v246VioPrimeraIra)
                        {
                            _v246VioPrimeraIra = true;
                            C246("la fase 2 trae su ira a los 5 s (el cine de las geometrías de la v6.251)", true,
                                "t+" + T246() + " · " + Cine246Texto(dios));
                        }
                        if (vivos > 0) _v246VioRecuerdoEnCine = true;
                        if (vivos == 2) _v246VioLosDosEnCine = true;
                    }
                    int ataque = Entero246(dios.ModNPC, "_mAtaque");
                    if (ataque != _v246AtaqueAnterior)
                    {
                        if (_v246AtaqueAnterior >= 0) _v246AtaquesVistos++;
                        _v246AtaqueAnterior = ataque;
                    }
                    if (!_v246VioPrimeraIra)
                    {
                        // 900 t de margen: la primera ira nace a los 300 t de la fase,
                        // pero el cine de tentáculos del cruce puede retrasar el arranque
                        if (Vencio246(900)) Fallar246("la fase 2 trae su ira a los 5 s (el cine de las geometrías de la v6.251)", Estado246(dios));
                        break;
                    }
                    if (cineDeGeometrias) break;   // se espera a que el cine entero acabe
                    C246("con la ira de la fase 2 nacen los dos recuerdos DENTRO del cine (la carta de la v6.251)",
                        _v246VioLosDosEnCine, "recuerdos vistos en el cine " + _v246VioRecuerdoEnCine
                        + " · los dos a la vez " + _v246VioLosDosEnCine);
                    C246("al acabar el cine de la ira los recuerdos se van con la entrada al grimorio (fuera quedan cero)",
                        vivos == 0, "recuerdos vivos " + vivos + " · " + Estado246(dios));
                    C246("tras el cine de la ira la pelea sigue (el dios cambia de ataque)", _v246AtaquesVistos >= 1,
                        "cambios de ataque " + _v246AtaquesVistos + " · " + Estado246(dios));
                    // la vida baja con el cine ya acabado: el cruce del 30 % no puede caer en medio de uno
                    dios.life = (int)(dios.lifeMax * 0.30f);
                    _v246VioRecuerdo = false;   // la cuenta de la fase 3 empieza limpia (su sentencia traerá a los suyos)
                    Etapa246(7);
                    break;
                }
                case 7:   // LA FASE 3: EL RUGIDO YA NO DESATA AL RECUERDO; LLEGA LA CINEMÁTICA
                {
                    if (!_v246Fase3Vista && Entero246(dios.ModNPC, "_mFaseVida") == 3)
                    {
                        _v246Fase3Vista = true;
                        C246("al 30 % el dios entra en la fase 3", true, "t+" + T246());
                    }
                    int ataque = Entero246(dios.ModNPC, "_mAtaque");
                    // solo cuentan los nacidos ANTES del definitivo: dentro de la cinemática nacen los dos
                    if (ataque != A246_DEFINITIVO && Vivos246(_v246Recuerdo) > 0) _v246VioRecuerdo = true;
                    if (ataque == A246_DEFINITIVO)
                    {
                        C246("tras el rugido de la fase 3 llega la cinemática de las geometrías", _v246Fase3Vista, "t+" + T246() + " · " + Estado246(dios));
                        C246("el rugido de la fase 3 ya no desata al recuerdo (no nace ninguno fuera de la cinemática)",
                            !_v246VioRecuerdo, "recuerdos vivos " + Vivos246(_v246Recuerdo) + " · " + Cine246Texto(dios));
                        Etapa246(8);
                    }
                    else if (Vencio246(2400)) Fallar246("tras el rugido de la fase 3 llega la cinemática de las geometrías (≤ 40 s)", Estado246(dios));
                    break;
                }
                case 8:   // AL ARRANCAR LA CINEMÁTICA EL DIOS SACA DE SU CUERPO A SUS DOS RECUERDOS
                {
                    Vigilar246(dios);
                    byte cine = Cine246(dios);
                    int vivos = Vivos246(_v246Recuerdo);
                    NPC luz = Recuerdo246(0), oscuro = Recuerdo246(1);
                    if (luz == null || oscuro == null)
                    {
                        if (Vencio246(60)) Fallar246("al arrancar la cinemática nacen los dos recuerdos (≤ 60 t)",
                            Cine246Texto(dios) + " · vivos " + vivos);
                        break;
                    }
                    int esperada = Math.Max(1, (int)(dios.lifeMax * global::AethonMod.Content.NPCs.RecuerdoDelDios.FraccionDeVida));
                    float alNacer = Math.Max(Vector2.Distance(luz.Center, dios.Center), Vector2.Distance(oscuro.Center, dios.Center));
                    C246("al arrancar la cinemática (la atracción) nacen los DOS recuerdos del dios: el de luz y el oscuro (y no antes)",
                        cine == D246_ATRACCION && vivos == 2 && !_v246VioRecuerdo,
                        Cine246Texto(dios) + " · vivos " + vivos + " · visto antes del definitivo " + _v246VioRecuerdo);
                    C246("los dos recuerdos nacen del cuerpo del dios", alNacer < 160f,
                        "a " + alNacer.ToString("F0") + " px del dios la primera vez que se les ve · t+" + T246());
                    C246("cada recuerdo tiene el 8 % de la vida del dios",
                        luz.lifeMax == esperada && oscuro.lifeMax == esperada && luz.life == esperada && oscuro.life == esperada,
                        "luz " + luz.life + "/" + luz.lifeMax + " · oscuro " + oscuro.life + "/" + oscuro.lifeMax
                        + " de un dios con " + dios.lifeMax + " (esperada " + esperada + ")");
                    C246("los dos recuerdos obedecen a este dios", (int)luz.ai[0] == dios.whoAmI && (int)oscuro.ai[0] == dios.whoAmI,
                        "amos " + (int)luz.ai[0] + " y " + (int)oscuro.ai[0] + " · dios " + dios.whoAmI);
                    C246("ninguno de los dos es jefe (sin corona ni barra de jefe) ni lleva botín",
                        !luz.boss && !oscuro.boss && luz.value == 0f && oscuro.value == 0f,
                        "boss " + luz.boss + "/" + oscuro.boss + " · botín " + luz.value + "/" + oscuro.value);
                    _v246VecesSellado = presa.GetModPlayer<JugadorCazaJefes>().VecesAethonSellado;
                    for (int i = 0; i < _v246VivoEn.Length; i++) { _v246VivoEn[i] = false; _v246PernosDe[i] = 0; _v246FinalVisto[i] = false; }
                    // este es el arranque de la cinemática: la primera vez que el banco ve a los dos
                    _v246CambiosVistos = 1;
                    _v246CambiosConLosDos = 1;
                    Etapa246(9);
                    break;
                }
                case 9:   // DURANTE LA CINEMÁTICA: EL DE LUZ A LA ESPALDA DE LA PRESA, EL OSCURO RODEANDO AL DIOS, LOS DOS LANZANDO PERNOS
                {
                    Vigilar246(dios);
                    byte cine = Cine246(dios);
                    int reloj = Reloj246(dios);
                    int lugar = Lugar246(cine);
                    // el reloj −1 es el tick en que arranca una fase (la IA del dios aún no corrió): ahí también deben
                    // seguir los dos, el arranque de la ENTRADA incluido — el noveno y último cambio que los recuerdos ven
                    if (reloj < 0) { _v246CambiosVistos++; if (Vivos246(_v246Recuerdo) == 2) _v246CambiosConLosDos++; }
                    if (lugar == Lugar246(D246_ENTRADA))
                    {
                        int vivos = Vivos246(_v246Recuerdo);
                        int figuras = _v246PernosDe[Lugar246(D246_CUBO)] + _v246PernosDe[Lugar246(D246_DODECAEDRO)] + _v246PernosDe[Lugar246(D246_ICOSAEDRO)];
                        bool enTodas = true;
                        for (int i = 0; i <= Lugar246(D246_CAMARA); i++) enTodas &= _v246VivoEn[i];
                        C246("los dos recuerdos viven toda la cinemática hasta la entrada al grimorio (en cada fase y en cada cambio de fase)",
                            enTodas && !_v246SeFueAntes && vivos == 2 && _v246CambiosVistos == 9 && _v246CambiosConLosDos == _v246CambiosVistos,
                            "vivos en todas las fases hasta la toma " + enTodas + " · vivos " + vivos + " · se fue antes " + _v246SeFueAntes
                            + " · cambios de fase vistos " + _v246CambiosVistos
                            + " · con los dos vivos " + _v246CambiosConLosDos + " · " + Cine246Texto(dios));
                        C246("el recuerdo de luz DEAMBULA por el aro siguiendo su puesto (el Lissajous de la casa)",
                            // v6.251 — la tolerancia es 260: el puesto del deambular corre a ~19 px/t
                            // y el recuerdo vuela a 30, pero en los giros cerrados del Lissajous el
                            // rastro se estira (se midió 211) antes de que el alcance lo recoja
                            _v246TicksAsentado > 1500 && _v246MaxAlPuestoLuz <= 260f,
                            "lo más lejos que estuvo de su puesto: " + _v246MaxAlPuestoLuz.ToString("F0")
                            + " px en " + _v246TicksAsentado + " ticks asentado (el puesto corre a ~19 px/t y el sol le sigue a 30)");
                        C246("y el deambular vive DENTRO de los límites del círculo con shader (nunca pasa de la frontera del aro)",
                            _v246MaxAlAnclaLuz <= _v246RadioDelAro - 100f,
                            "lo más lejos que estuvo del ancla: " + _v246MaxAlAnclaLuz.ToString("F0")
                            + " px de un aro de " + _v246RadioDelAro.ToString("F0"));
                        float pegado = _v246TicksAsentado > 0 ? (float)_v246TicksPegado / _v246TicksAsentado : 1f;
                        float media = _v246TicksAsentado > 0 ? _v246SumaALaPresa / _v246TicksAsentado : 0f;
                        C246("el deambular lo DESCUELGA del jugador (ya no vive a 170 px de su espalda) y sigue concentrado en ella",
                            _v246TicksAsentado > 1500 && pegado <= 0.5f && media > 200f,
                            "pegado a la presa (menos de " + global::AethonMod.Content.NPCs.RecuerdoDelDios.Rodeo
                            + " px) en " + (pegado * 100f).ToString("F1") + " % de " + _v246TicksAsentado
                            + " ticks · distancia media " + media.ToString("F0") + " px");
                        C246("el recuerdo oscuro rodea al dios (una vuelta cada 300 t, entre 270 y 350 px del ancla)",
                            _v246GiroDelOscuro >= MathHelper.TwoPi * 5f && _v246MinAlAnclaOscuro >= 270f - 50f && _v246MaxAlAnclaOscuro <= 350f + 50f
                            && _v246MaxAlPuestoOscuro <= 90f,
                            "vueltas " + (_v246GiroDelOscuro / MathHelper.TwoPi).ToString("F2") + " · a " + _v246MinAlAnclaOscuro.ToString("F0")
                            + "–" + _v246MaxAlAnclaOscuro.ToString("F0") + " px del ancla · lo más lejos de su puesto "
                            + _v246MaxAlPuestoOscuro.ToString("F0") + " px");
                        C246("los recuerdos son de hierro y no muerden mientras nacen, y ya pueden ser heridos y muerden en su puesto",
                            _v246HierroAlNacer && !_v246MuerdeAlNacer && !_v246HierroEnPuesto && !_v246SinDienteEnPuesto,
                            "de hierro al nacer " + _v246HierroAlNacer + " · mordió al nacer " + _v246MuerdeAlNacer
                            + " · de hierro en su puesto " + _v246HierroEnPuesto + " · sin daño en su puesto " + _v246SinDienteEnPuesto);
                        C246("los recuerdos no lanzan ningún perno antes de que el dios suelte a la presa (tick 270 de la escena)",
                            _v246PernosAntesDeSoltar == 0, "pernos nacidos antes " + _v246PernosAntesDeSoltar);
                        C246("los dos recuerdos lanzan 80 pernos sobre las tres figuras (36, 15 y 29)",
                            _v246PernosDe[Lugar246(D246_CUBO)] == V246_PERNOS_EN_EL_CUBO && _v246PernosDe[Lugar246(D246_DODECAEDRO)] == V246_PERNOS_EN_EL_DODECAEDRO
                            && _v246PernosDe[Lugar246(D246_ICOSAEDRO)] == V246_PERNOS_EN_EL_ICOSAEDRO && figuras == 80,
                            "cubo " + _v246PernosDe[Lugar246(D246_CUBO)] + " · dodecaedro " + _v246PernosDe[Lugar246(D246_DODECAEDRO)]
                            + " · icosaedro " + _v246PernosDe[Lugar246(D246_ICOSAEDRO)] + " = " + figuras);
                        C246("hasta la toma siguiente nacen 103 pernos: 69 del de luz y 34 del oscuro",
                            _v246PernosNacidos == V246_PERNOS_HASTA_LA_CAMARA && _v246PernosDeLaLuz == 69 && _v246PernosDelOscuro == 34,
                            "nacidos " + _v246PernosNacidos + " · del de luz " + _v246PernosDeLaLuz + " · del oscuro " + _v246PernosDelOscuro);
                        C246("cada perno sale de un recuerdo vivo de este dios, es hostil y persigue a la presa", _v246PernosMalos == 0,
                            "pernos mal nacidos " + _v246PernosMalos + " de " + _v246PernosNacidos);
                        Etapa246(10);
                        break;
                    }
                    if (lugar < 0 || lugar > Lugar246(D246_CAMARA) || Vencio246(2100))
                    {
                        Fallar246("la cinemática recorre sus fases y llega a la entrada al grimorio (≤ 35 s)", Cine246Texto(dios));
                        break;
                    }
                    int escena = Escena246(cine, reloj);
                    Seguir246(dios, presa, escena, false);
                    ContarPernos246(dios, presa, lugar, escena);
                    int vivosAhora = Vivos246(_v246Recuerdo);
                    if (vivosAhora != 2) _v246SeFueAntes = true;
                    _v246VivoEn[lugar] |= vivosAhora == 2;
                    // el reloj −1 es el tick en que arranca una fase: ahí también deben seguir los dos
                    // (el cambio de fase ya se contó al entrar en el caso)
                    break;
                }
                case 10:   // LA ENTRADA AL GRIMORIO: SE HUNDEN EN EL DIOS Y SE APAGAN DENTRO
                {
                    Vigilar246(dios);
                    byte cine = Cine246(dios);
                    int reloj = Reloj246(dios);
                    // (el cambio de fase ya se contó al entrar en el caso anterior)
                    if (cine == D246_ENTRADA)
                    {
                        Seguir246(dios, presa, Escena246(cine, reloj), true);
                        ContarPernos246(dios, presa, Lugar246(cine), Escena246(cine, reloj));
                        if (Vivos246(_v246Recuerdo) == 0 && _v246RelojAlApagarse < 0) _v246RelojAlApagarse = reloj;
                        if (Vivos246(_v246Recuerdo) > 0 && Vencio246(150))
                        {
                            Fallar246("los dos recuerdos se apagan dentro del dios durante la entrada (≤ 150 t)", Cine246Texto(dios));
                        }
                        break;
                    }
                    // la entrada terminó (o se saltó): ya no puede quedar ninguno vivo
                    if (_v246RelojAlApagarse < 0 && Vivos246(_v246Recuerdo) == 0) _v246RelojAlApagarse = reloj;
                    C246("al empezar la entrada al grimorio los dos recuerdos dejan su puesto y se hunden en el cuerpo del dios",
                        _v246MinAlDiosLuz < 40f && _v246MinAlDiosOscuro < 40f,
                        "lo más cerca que estuvieron del dios: luz " + _v246MinAlDiosLuz.ToString("F0") + " px · oscuro "
                        + _v246MinAlDiosOscuro.ToString("F0") + " px · " + Cine246Texto(dios));
                    C246("los recuerdos se apagan dentro del dios (no queda ninguno vivo) como muy tarde en el tick 61 de la entrada",
                        _v246RelojAlApagarse >= 0 && _v246RelojAlApagarse <= 61 && Vivos246(_v246Recuerdo) == 0,
                        "vistos apagarse en el reloj " + _v246RelojAlApagarse + " de la entrada · vivos " + Vivos246(_v246Recuerdo));
                    C246("los recuerdos son de hierro y no muerden mientras se meten en el dios",
                        _v246HierroAlEntrar && !_v246MuerdeAlEntrar,
                        "de hierro al entrar " + _v246HierroAlEntrar + " · mordió al entrar " + _v246MuerdeAlEntrar);
                    C246("los dos recuerdos siguen vivos en todos los cambios de fase de la cinemática (ninguno se desvanece al saltar de fase)",
                        _v246CambiosVistos == 9 && _v246CambiosConLosDos == _v246CambiosVistos,
                        "cambios vistos " + _v246CambiosVistos + " · con los dos vivos " + _v246CambiosConLosDos);
                    C246("hasta la entrada nacen 103 pernos: 69 del de luz y 34 del oscuro, y ninguno más (al empezar a meterse en el dios dejan de disparar)",
                        _v246PernosNacidos == 103 && _v246PernosDeLaLuz == 69 && _v246PernosDelOscuro == 34,
                        "nacidos " + _v246PernosNacidos + " · del de luz " + _v246PernosDeLaLuz + " · del oscuro " + _v246PernosDelOscuro);
                    Etapa246(11);
                    break;
                }
                case 11:   // LA CINEMÁTICA TERMINA: EL GRITO, LA BRUMA, EL AGUJERO, LA IMPLOSIÓN, EL COLAPSO Y EL ESTALLIDO
                {
                    Vigilar246(dios);
                    int lugar = Lugar246(Cine246(dios));
                    if (lugar >= Lugar246(D246_GRITO_FINAL) && lugar < _v246FinalVisto.Length)
                    {
                        if (lugar != _v246FinalUltimo)
                        {
                            if (_v246FinalUltimo >= 0 && lugar != _v246FinalUltimo + 1) _v246FinalEnOrden = false;
                            _v246FinalUltimo = lugar;
                        }
                        _v246FinalVisto[lugar] = true;
                    }
                    ContarPernos246(dios, presa, lugar, Escena246(Cine246(dios), Reloj246(dios)));
                    if (Entero246(dios.ModNPC, "_mAtaque") != A246_DEFINITIVO) Etapa246(12);
                    else if (Vencio246(1500)) Fallar246("la cinemática termina (≤ 25 s tras la entrada)", Estado246(dios) + " · " + Cine246Texto(dios));
                    break;
                }
                case 12:   // TRAS LA CINEMÁTICA: SIN RECUERDO, SIN DUELO, SIN BOTÍN Y LA PELEA SIGUE
                {
                    Vigilar246(dios);
                    if (T246() < 180) break;
                    int veces = presa.GetModPlayer<JugadorCazaJefes>().VecesAethonSellado;
                    bool todoElFinal = _v246FinalVisto[Lugar246(D246_GRITO_FINAL)] && _v246FinalVisto[Lugar246(D246_BRUMA)]
                        && _v246FinalVisto[Lugar246(D246_AGUJERO)] && _v246FinalVisto[Lugar246(D246_IMPLOSION)]
                        && _v246FinalVisto[Lugar246(D246_COLAPSO)] && _v246FinalVisto[Lugar246(D246_ESTALLIDO)]
                        && _v246FinalVisto[Lugar246(D246_ATURDIDO)];
                    C246("tras la entrada la cinemática recorre el grito final, la bruma, el agujero, la implosión, el colapso, el estallido y el aturdimiento, en orden",
                        todoElFinal && _v246FinalEnOrden && _v246FinalUltimo == Lugar246(D246_ATURDIDO),
                        "última fase vista " + _v246FinalUltimo + " (el aturdimiento es la " + Lugar246(D246_ATURDIDO) + ") · en orden " + _v246FinalEnOrden);
                    C246("tras la cinemática no queda ningún recuerdo vivo", Vivos246(_v246Recuerdo) == 0, "vivos " + Vivos246(_v246Recuerdo));
                    C246("el dios recoge a sus recuerdos sin abrir el duelo", !_v246DueloVisto, Estado246(dios));
                    C246("recoger a los recuerdos no le cobra al cazador como jefe", veces == _v246VecesSellado,
                        "Aethon Sellado " + _v246VecesSellado + " → " + veces);
                    C246("los recuerdos no sueltan botín al apagarse", !_v246Botin, "objetos del mod cerca del ancla: " + _v246Items + " → " + Items246(Ancla246(dios)));
                    C246("tras la cinemática la pelea sigue", dios.active && Entero246(dios.ModNPC, "_mAtaque") != A246_DEFINITIVO, Estado246(dios));
                    Etapa246(13);
                    break;
                }
                case 13:   // EL PRIMER DIOS CAE (el banco lo mata a propósito)
                {
                    _v246DiosVivo = false;
                    dios.life = 0;
                    dios.checkDead();
                    Etapa246(14);
                    break;
                }
                case 14:   // CUANDO SE HA IDO, NACE EL SEGUNDO DIOS
                {
                    if (dios.active && T246() < 600) break;
                    NacerDios246();
                    Registrar("[v6.246] FASES246 · nace un segundo dios para la prueba de la caída en medio de la cinemática (el primero tardó en irse "
                        + T246() + " t · aún activo " + dios.active + ")");
                    Etapa246(15);
                    break;
                }
                case 15:   // EL SEGUNDO DIOS ENTRA EN LA FASE 2 Y LUEGO EN LA 3
                {
                    if (T246() == 120) dios.life = (int)(dios.lifeMax * 0.60f);
                    int fase = Entero246(dios.ModNPC, "_mFaseVida");
                    if (fase == 1) { if (Vencio246(120 + 240)) Fallar246("el segundo dios entra en la fase 2", Estado246(dios)); break; }
                    if (fase == 2)
                    {
                        dios.life = (int)(dios.lifeMax * 0.30f);
                        if (Vencio246(120 + 240 + 240)) Fallar246("el segundo dios entra en la fase 3", Estado246(dios));
                        break;
                    }
                    Etapa246(16);
                    break;
                }
                case 16:   // EL SEGUNDO DIOS SACA A SUS DOS RECUERDOS Y CAE
                {
                    NPC luz = Recuerdo246(0), oscuro = Recuerdo246(1);
                    byte cine = Cine246(dios);
                    if (Entero246(dios.ModNPC, "_mAtaque") == A246_DEFINITIVO && cine == D246_CUBO && luz != null && oscuro != null)
                    {
                        C246("el segundo dios también saca a sus dos recuerdos (luz y oscuro) y siguen vivos cuando el cubo ocupa el centro",
                            (int)luz.ai[0] == dios.whoAmI && (int)oscuro.ai[0] == dios.whoAmI, Cine246Texto(dios) + " · " + Estado246(dios));
                        _v246DiosVivo = false;
                        dios.life = 0;
                        dios.checkDead();
                        Etapa246(17);
                    }
                    else if (Vencio246(2400 + 1200)) Fallar246("el segundo dios llega al cubo de la cinemática con sus dos recuerdos (≤ 60 s)",
                        Estado246(dios) + " · " + Cine246Texto(dios));
                    break;
                }
                case 17:   // LOS RECUERDOS SE DESVANECEN
                {
                    if (Vivos246(_v246Recuerdo) == 0)
                    {
                        C246("si el dios cae en medio de la cinemática sus dos recuerdos se desvanecen (no quedan huérfanos)", true,
                            "t+" + T246() + " · " + Estado246(dios));
                        _v246Etapa = 99;
                    }
                    else if (Vencio246(120)) Fallar246("si el dios cae en medio de la cinemática sus recuerdos se desvanecen (≤ 120 t)",
                        Estado246(dios) + " · recuerdos vivos " + Vivos246(_v246Recuerdo));
                    break;
                }
            }
        }

        // el dios nace 300 px encima del muñeco, igual que cuando un jugador lo llama desde la puerta del mundo interior
        private static void NacerDios246()
        {
            Player p0 = Main.player[_v246Presa];
            _v246Dios = NPC.NewNPC(p0.GetSource_FromThis(), (int)p0.Center.X, (int)p0.Center.Y - 300,
                ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
            Main.npc[_v246Dios].target = _v246Presa;
            _v246DiosVivo = true;
            Registrar("[v6.246] FASES246 · el dios nace en el hueco " + _v246Dios + " con " + Main.npc[_v246Dios].lifeMax
                + " de vida · presa " + p0.name + " (" + _v246Presa + ")");
        }

        private static void CerrarFases246()
        {
            _v246Cerrado = true;
            Registrar("v6.246 · FASES246 · RESUMEN: " + (_v246Bien + _v246Mal) + " comprobaciones · BIEN "
                + _v246Bien + " · MAL " + _v246Mal + " · resultado: " + (_v246Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v246Mal == 0 ? 0 : 7);
        }
    }
}
