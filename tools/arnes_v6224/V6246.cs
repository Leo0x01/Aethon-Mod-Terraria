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
//     C) FASE 3 · LA CINEMÁTICA DE LAS GEOMETRÍAS: tras el rugido llega el
//        ataque definitivo; cuando el cubo ocupa el centro el dios saca de su
//        cuerpo UN recuerdo (sin corona ni barra, sin botín, con el 8 % de la
//        vida del dios y obediente a él); lo mantiene en su puesto mientras
//        duran el cubo, el dodecaedro y el icosaedro, lanzando pernos; y al
//        estallar el icosaedro lo hunde en su cuerpo y se apaga dentro: sin
//        duelo, sin cobrarlo como jefe, sin botín, y la pelea sigue.
//     D) SI EL DIOS CAE EN MEDIO DE LA CINEMÁTICA: un segundo dios repite la
//        entrada a la cinemática, cae con su recuerdo en el puesto, y el
//        recuerdo se desvanece en lugar de quedar huérfano.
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
        // las fases de la cinemática de las geometrías (AethonSellado.D_*): son internas del mod y aquí van por su número
        private const byte D246_CUBO = 3, D246_DODECAEDRO = 4, D246_ICOSAEDRO = 5, D246_EXPLOSION = 6, D246_CAMARA = 7;
        private const int A246_DEFINITIVO = 21;   // el ataque de la cinemática (MotorDivino.A_DEFINITIVO)
        private static bool _v246Cerrado, _v246DiosVivo, _v246Quieto;
        private static int _v246Bien, _v246Mal, _v246Tick, _v246Etapa, _v246Desde, _v246Dios = -1, _v246Hijo = -1, _v246Presa = -1;
        private static int _v246NacidosRayos, _v246MaxRayos, _v246NacidosHaces, _v246MaxHaces, _v246PrevRayos, _v246PrevHaces;
        private static int _v246Rayo, _v246Haz, _v246Perno, _v246Recuerdo;
        // la coreografía nueva del recuerdo (v6.249): vive dentro de la cinemática de las geometrías
        private static bool _v246VioRecuerdo, _v246RecuerdoAntesDelCubo, _v246Fase3Vista;
        private static bool _v246HierroAlNacer, _v246HierroEnPuesto, _v246HierroAlEntrar, _v246SeFueAntes, _v246SeApago, _v246DueloVisto, _v246Botin;
        private static int _v246AtaqueAnterior = -1, _v246AtaquesVistos, _v246FaseAlApagarse = -1, _v246VecesSellado, _v246Items, _v246CuboEn = -1;
        private static float _v246DistanciaAlNacer = -1f, _v246MinAlAncla = float.MaxValue, _v246MaxAlAncla, _v246MinAlDios = float.MaxValue;
        private static int[] _v246MaxPernosDe = new int[16];
        private static bool[] _v246VivoEn = new bool[16];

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
        private static NPC Hijo246() { return _v246Hijo >= 0 && _v246Hijo < Main.maxNPCs ? Main.npc[_v246Hijo] : null; }
        // la cinemática de las geometrías: su fase, su reloj y el ancla sobre la que se monta
        private static byte Cine246(NPC dios) { return (byte)Entero246(dios.ModNPC, "_mDefFase"); }
        private static int Reloj246(NPC dios) { return Entero246(dios.ModNPC, "_mDefReloj"); }
        private static Vector2 Ancla246(NPC dios) { return (Vector2)dios.ModNPC.GetType().GetField("_mDefAncla", B246).GetValue(dios.ModNPC); }
        private static string Cine246Texto(NPC dios) { return "cine " + Cine246(dios) + " · reloj " + Reloj246(dios); }
        // el recuerdo del hueco guardado, si sigue vivo y es un recuerdo
        private static bool Vivo246(NPC hijo) { return hijo != null && hijo.active && hijo.type == _v246Recuerdo; }
        // los objetos del mod caídos cerca del ancla: el recuerdo no debe soltar ninguno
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
        private static NPC Buscar246(int tipo)
        {
            for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) return Main.npc[i];
            return null;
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
            if (_v246Etapa == 99 || _v246Tick > 60 * 60 * 7) { CerrarFases246(); }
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
                C246("los cuatro tipos del banco existen y hay un muñeco activo",
                    _v246Rayo >= 0 && _v246Haz >= 0 && _v246Perno >= 0 && _v246Recuerdo >= 0 && _v246Presa >= 0,
                    "rayo " + _v246Rayo + " · haz " + _v246Haz + " · perno " + _v246Perno + " · recuerdo " + _v246Recuerdo + " · presa " + _v246Presa);
                if (_v246Rayo < 0 || _v246Haz < 0 || _v246Perno < 0 || _v246Recuerdo < 0 || _v246Presa < 0) { _v246Etapa = 99; return; }
                Player p0 = Main.player[_v246Presa];
                p0.statLifeMax2 = Math.Max(p0.statLifeMax2, 20000);
                p0.statLife = p0.statLifeMax2;
                NacerDios246();
                Etapa246(1);
                return;
            }
            Player presa = Main.player[_v246Presa];
            if (presa.active) { presa.dead = false; presa.statLife = presa.statLifeMax2; }
            NPC dios = Dios246();
            // el banco mata a sus dios a propósito en las etapas 13 y 16: desde ahí ya no se exige que viva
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
                case 6:   // LA FASE 2 YA NO CONVOCA AL RECUERDO: 15 s de pelea sin que nazca ninguno
                {
                    if (Vivos246(_v246Recuerdo) > 0) _v246VioRecuerdo = true;
                    int ataque = Entero246(dios.ModNPC, "_mAtaque");
                    if (ataque != _v246AtaqueAnterior)
                    {
                        if (_v246AtaqueAnterior >= 0) _v246AtaquesVistos++;
                        _v246AtaqueAnterior = ataque;
                    }
                    if (T246() < 900) break;
                    C246("tras el cine de la fase 2 no nace ningún recuerdo (ya no es un jefe aparte: vive dentro de la cinemática de las geometrías)",
                        !_v246VioRecuerdo, "900 t de pelea mirando · recuerdos vivos " + Vivos246(_v246Recuerdo) + " · " + Estado246(dios));
                    C246("tras el cine de la fase 2 la pelea sigue (el dios cambia de ataque)", _v246AtaquesVistos >= 1,
                        "cambios de ataque " + _v246AtaquesVistos + " · " + Estado246(dios));
                    dios.life = (int)(dios.lifeMax * 0.30f);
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
                    if (Vivos246(_v246Recuerdo) > 0) _v246VioRecuerdo = true;
                    if (Entero246(dios.ModNPC, "_mAtaque") == A246_DEFINITIVO)
                    {
                        C246("tras el rugido de la fase 3 llega la cinemática de las geometrías", _v246Fase3Vista, "t+" + T246() + " · " + Estado246(dios));
                        C246("el rugido de la fase 3 ya no desata al recuerdo (no nace ninguno fuera de la cinemática)",
                            !_v246VioRecuerdo, "recuerdos vivos " + Vivos246(_v246Recuerdo) + " · " + Cine246Texto(dios));
                        Etapa246(8);
                    }
                    else if (Vencio246(2400)) Fallar246("tras el rugido de la fase 3 llega la cinemática de las geometrías (≤ 40 s)", Estado246(dios));
                    break;
                }
                case 8:   // EL CUBO OCUPA EL CENTRO Y EL DIOS SACA A SU RECUERDO
                {
                    byte cine = Cine246(dios);
                    NPC hijo = Buscar246(_v246Recuerdo);
                    // la cinemática no va por orden de número: empieza en la atracción (10) y luego pasa al grito (0)
                    if (hijo != null && cine != D246_CUBO) _v246RecuerdoAntesDelCubo = true;
                    if (hijo == null)
                    {
                        if (cine == D246_CUBO)
                        {
                            // el cubo entra con el reloj en −1 y el recuerdo nace en su primer tic (reloj 0)
                            if (_v246CuboEn < 0) _v246CuboEn = _v246Tick;
                            if (_v246Tick - _v246CuboEn > 30) Fallar246("en cuanto el cubo ocupa el centro nace el recuerdo", Cine246Texto(dios));
                        }
                        else if (Vencio246(900)) Fallar246("la cinemática llega a la fase del cubo", Cine246Texto(dios));
                        break;
                    }
                    _v246Hijo = hijo.whoAmI;
                    _v246DistanciaAlNacer = Vector2.Distance(hijo.Center, dios.Center);
                    int esperada = Math.Max(1, (int)(dios.lifeMax * global::AethonMod.Content.NPCs.RecuerdoDelDios.FraccionDeVida));
                    C246("en cuanto el cubo ocupa el centro nace UN recuerdo del dios (y no antes)",
                        cine == D246_CUBO && Vivos246(_v246Recuerdo) == 1 && !_v246RecuerdoAntesDelCubo,
                        Cine246Texto(dios) + " · vivos " + Vivos246(_v246Recuerdo) + " · visto antes del cubo " + _v246RecuerdoAntesDelCubo);
                    C246("el recuerdo nace del cuerpo del dios", _v246DistanciaAlNacer < 160f,
                        "a " + _v246DistanciaAlNacer.ToString("F0") + " px del dios la primera vez que se le ve · t+" + T246());
                    C246("el recuerdo tiene el 8 % de la vida del dios", hijo.lifeMax == esperada && hijo.life == esperada,
                        hijo.life + "/" + hijo.lifeMax + " de un dios con " + dios.lifeMax + " (esperada " + esperada + ")");
                    C246("el recuerdo obedece a este dios", (int)hijo.ai[0] == dios.whoAmI, "amo " + (int)hijo.ai[0] + " · dios " + dios.whoAmI);
                    C246("el recuerdo no es jefe (sin corona ni barra de jefe) y no lleva botín", !hijo.boss && hijo.value == 0f,
                        "boss " + hijo.boss + " · botín " + hijo.value + " · daño " + hijo.damage);
                    _v246VecesSellado = presa.GetModPlayer<JugadorCazaJefes>().VecesAethonSellado;
                    for (int i = 0; i < _v246MaxPernosDe.Length; i++) { _v246MaxPernosDe[i] = 0; _v246VivoEn[i] = false; }
                    Etapa246(9);
                    break;
                }
                case 9:   // SOBRE LAS TRES FIGURAS: EN SU PUESTO, LANZA PERNOS, SIN PERSEGUIR AL JUGADOR
                {
                    byte cine = Cine246(dios);
                    NPC hijo = Hijo246();
                    _v246MaxPernosDe[cine] = Math.Max(_v246MaxPernosDe[cine], Activos246(_v246Perno));
                    if (Vivo246(hijo))
                    {
                        _v246VivoEn[cine] = true;
                        float alAncla = Vector2.Distance(hijo.Center, Ancla246(dios));
                        // los primeros 40 t del cubo el recuerdo nace (es de hierro y sube desde el dios); después ya está en su puesto
                        bool asentado = cine != D246_CUBO || Reloj246(dios) >= global::AethonMod.Content.NPCs.RecuerdoDelDios.NaceEn;
                        if (asentado)
                        {
                            _v246MinAlAncla = Math.Min(_v246MinAlAncla, alAncla);
                            _v246MaxAlAncla = Math.Max(_v246MaxAlAncla, alAncla);
                            if (hijo.dontTakeDamage) _v246HierroEnPuesto = true;
                        }
                        else if (hijo.dontTakeDamage) _v246HierroAlNacer = true;
                    }
                    else _v246SeFueAntes = true;
                    if (cine < D246_EXPLOSION)
                    {
                        if (Vencio246(1500)) Fallar246("la cinemática recorre el cubo, el dodecaedro y el icosaedro y llega a la explosión", Cine246Texto(dios));
                        break;
                    }
                    float altura = global::AethonMod.Content.NPCs.RecuerdoDelDios.AlturaDelSol, vaiven = global::AethonMod.Content.NPCs.RecuerdoDelDios.VaivenDelSol;
                    C246("el recuerdo vive sobre las tres figuras (cubo, dodecaedro e icosaedro)",
                        _v246VivoEn[D246_CUBO] && _v246VivoEn[D246_DODECAEDRO] && _v246VivoEn[D246_ICOSAEDRO] && !_v246SeFueAntes,
                        "cubo " + _v246VivoEn[D246_CUBO] + " · dodecaedro " + _v246VivoEn[D246_DODECAEDRO] + " · icosaedro " + _v246VivoEn[D246_ICOSAEDRO]
                        + " · se fue antes " + _v246SeFueAntes + " · " + Cine246Texto(dios));
                    C246("el recuerdo está en su puesto sobre la figura y no persigue al jugador",
                        _v246MinAlAncla >= altura - vaiven - 30f && _v246MaxAlAncla <= altura + vaiven + 30f,
                        "a " + _v246MinAlAncla.ToString("F0") + "–" + _v246MaxAlAncla.ToString("F0") + " px del ancla (su puesto: " + altura + " px encima, con " + vaiven + " px de vaivén)");
                    C246("el recuerdo lanza sus pernos en cada figura (5, 5 y 7 a la vez)",
                        _v246MaxPernosDe[D246_CUBO] >= 5 && _v246MaxPernosDe[D246_DODECAEDRO] >= 5 && _v246MaxPernosDe[D246_ICOSAEDRO] >= 7,
                        "máximo a la vez · cubo " + _v246MaxPernosDe[D246_CUBO] + " · dodecaedro " + _v246MaxPernosDe[D246_DODECAEDRO] + " · icosaedro " + _v246MaxPernosDe[D246_ICOSAEDRO]);
                    C246("el recuerdo es de hierro mientras nace y ya puede ser herido en su puesto", _v246HierroAlNacer && !_v246HierroEnPuesto,
                        "de hierro al nacer " + _v246HierroAlNacer + " · de hierro en su puesto " + _v246HierroEnPuesto);
                    _v246Items = Items246(Ancla246(dios));
                    Etapa246(10);
                    break;
                }
                case 10:   // AL ESTALLAR EL ICOSAEDRO SE HUNDE EN EL DIOS Y SE APAGA DENTRO
                {
                    byte cine = Cine246(dios);
                    NPC hijo = Hijo246();
                    if (Vivo246(hijo))
                    {
                        _v246MinAlDios = Math.Min(_v246MinAlDios, Vector2.Distance(hijo.Center, dios.Center));
                        if (hijo.dontTakeDamage) _v246HierroAlEntrar = true;
                        if (cine > D246_EXPLOSION && Vencio246(300)) Fallar246("al estallar el icosaedro el recuerdo se apaga dentro del dios (≤ 150 t)", Cine246Texto(dios));
                    }
                    else if (!_v246SeApago)
                    {
                        _v246SeApago = true;
                        _v246FaseAlApagarse = cine;
                    }
                    if (!_v246SeApago) break;
                    // se apaga en el último tick de la explosión: si el arnés lo ve un tick después, la cinemática ya pasó a la toma siguiente
                    C246("al estallar el icosaedro el recuerdo deja su puesto y se hunde en el cuerpo del dios", _v246MinAlDios < 80f,
                        "lo más cerca que estuvo del dios: " + _v246MinAlDios.ToString("F0") + " px · " + Cine246Texto(dios));
                    C246("el recuerdo se apaga dentro del dios al terminar la explosión (no queda ninguno vivo)",
                        _v246FaseAlApagarse <= D246_CAMARA && Vivos246(_v246Recuerdo) == 0,
                        "visto apagarse en la fase " + _v246FaseAlApagarse + " (la explosión es la " + D246_EXPLOSION + ") · vivos " + Vivos246(_v246Recuerdo));
                    _v246Hijo = -1;
                    Etapa246(11);
                    break;
                }
                case 11:   // LA CINEMÁTICA TERMINA
                {
                    if (Entero246(dios.ModNPC, "_mDuelo") > 0) _v246DueloVisto = true;
                    if (Items246(Ancla246(dios)) > _v246Items) _v246Botin = true;
                    if (Entero246(dios.ModNPC, "_mAtaque") != A246_DEFINITIVO) Etapa246(12);
                    else if (Vencio246(600)) Fallar246("la cinemática de las geometrías termina (≤ 10 s tras la explosión)", Estado246(dios));
                    break;
                }
                case 12:   // TRAS LA CINEMÁTICA: SIN RECUERDO, SIN DUELO, SIN BOTÍN Y LA PELEA SIGUE
                {
                    if (Entero246(dios.ModNPC, "_mDuelo") > 0) _v246DueloVisto = true;
                    if (Items246(Ancla246(dios)) > _v246Items) _v246Botin = true;
                    if (T246() < 180) break;
                    int veces = presa.GetModPlayer<JugadorCazaJefes>().VecesAethonSellado;
                    C246("tras la cinemática no queda ningún recuerdo vivo", Vivos246(_v246Recuerdo) == 0, "vivos " + Vivos246(_v246Recuerdo));
                    C246("el dios recoge a su recuerdo sin abrir el duelo", !_v246DueloVisto, Estado246(dios));
                    C246("recoger al recuerdo no le cobra al cazador como jefe", veces == _v246VecesSellado,
                        "Aethon Sellado " + _v246VecesSellado + " → " + veces);
                    C246("el recuerdo no suelta botín al apagarse", !_v246Botin, "objetos del mod cerca del ancla: " + _v246Items + " → " + Items246(Ancla246(dios)));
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
                case 16:   // EL SEGUNDO DIOS SACA A SU RECUERDO Y CAE
                {
                    NPC hijo = Buscar246(_v246Recuerdo);
                    if (Entero246(dios.ModNPC, "_mAtaque") == A246_DEFINITIVO && Cine246(dios) >= D246_CUBO && Cine246(dios) <= D246_ICOSAEDRO && hijo != null)
                    {
                        _v246Hijo = hijo.whoAmI;
                        C246("el segundo dios también saca su recuerdo cuando el cubo ocupa el centro", true, Cine246Texto(dios) + " · " + Estado246(dios));
                        _v246DiosVivo = false;
                        dios.life = 0;
                        dios.checkDead();
                        Etapa246(17);
                    }
                    else if (Vencio246(2400 + 900)) Fallar246("el segundo dios llega al cubo de la cinemática con su recuerdo (≤ 55 s)",
                        Estado246(dios) + " · " + Cine246Texto(dios));
                    break;
                }
                case 17:   // EL RECUERDO SE DESVANECE
                {
                    if (Vivos246(_v246Recuerdo) == 0)
                    {
                        C246("si el dios cae en medio de la cinemática el recuerdo se desvanece (no queda huérfano)", true,
                            "t+" + T246() + " · " + Estado246(dios));
                        _v246Hijo = -1;
                        _v246Etapa = 99;
                    }
                    else if (Vencio246(120)) Fallar246("si el dios cae en medio de la cinemática el recuerdo se desvanece (≤ 120 t)",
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
