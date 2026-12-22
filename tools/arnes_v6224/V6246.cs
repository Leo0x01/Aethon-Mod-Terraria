// AethonArnes/V6246.cs — EL BANCO DE LA v6.246: LAS TRES FASES Y SU COREOGRAFÍA (solo sandbox; NUNCA se publica).
//
//   modo «fases246»: el dios pelea de verdad contra el muñeco del servidor y el
//   banco mide, tick a tick, lo de esta versión:
//     A) FASE 1 · LA RUEDA SOLAR: al bajar al 80 % se pide una sola vez, nace
//        en una frontera de ataque, el dios se está quieto, lanza sus ocho
//        abanicos de cinco rayos y cierra con dos haces; después el ciclo fijo
//        sigue y la rueda ya no se repite.
//     B) FASE 2 · EL RECUERDO CONVOCADO: tras el cine nace UN Recuerdo del
//        dios, sin corona ni barra (no es jefe), con el 8 % de la vida del
//        dios, obediente a ese dios; orbita y lanza pernos en calma.
//     C) FASE 3 · EL FRENESÍ: al final del rugido el recuerdo vivo se desata
//        (andanadas más largas y más seguidas); su muerte abre el duelo de
//        180 t con el dios quieto y sin cobrar al cazador; sin rugido no
//        vuelve a nacer; y muere junto al dios.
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
        private static bool _v246Cerrado;
        private static int _v246Bien, _v246Mal, _v246Tick, _v246Etapa, _v246Desde, _v246Dios = -1, _v246Hijo = -1, _v246Presa = -1;
        private static int _v246NacidosRayos, _v246MaxRayos, _v246NacidosHaces, _v246MaxHaces, _v246PrevRayos, _v246PrevHaces;
        private static int _v246MaxPernos, _v246DueloAlto, _v246VecesSellado;
        private static bool _v246Quieto, _v246DueloVisto, _v246DueloQuieto;
        private static int _v246Rayo, _v246Haz, _v246Perno, _v246Recuerdo;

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
                _v246Dios = NPC.NewNPC(p0.GetSource_FromThis(), (int)p0.Center.X, (int)p0.Center.Y - 300,
                    ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
                Main.npc[_v246Dios].target = _v246Presa;
                Registrar("[v6.246] FASES246 · el dios nace en el hueco " + _v246Dios + " con " + Main.npc[_v246Dios].lifeMax
                    + " de vida · presa " + p0.name + " (" + _v246Presa + ")");
                Etapa246(1);
                return;
            }
            Player presa = Main.player[_v246Presa];
            if (presa.active) { presa.dead = false; presa.statLife = presa.statLifeMax2; }
            NPC dios = Dios246();
            if (_v246Etapa < 14 && (dios == null || !dios.active))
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
                case 6:   // LA FASE 2 ABRE CON LA CONVOCATORIA
                {
                    int ataque = Entero246(dios.ModNPC, "_mAtaque");
                    if (ataque == 24) { C246("tras el cine de la fase 2 llega la convocatoria", true, "t+" + T246()); Etapa246(7); }
                    else if (Vencio246(2400)) Fallar246("tras el cine de la fase 2 llega la convocatoria (≤ 40 s)", Estado246(dios));
                    break;
                }
                case 7:   // NACE EL RECUERDO
                {
                    NPC hijo = Buscar246(_v246Recuerdo);
                    if (hijo == null) { if (Vencio246(900)) Fallar246("la convocatoria hace nacer al recuerdo", Estado246(dios)); break; }
                    _v246Hijo = hijo.whoAmI;
                    int esperada = Math.Max(1, (int)(dios.lifeMax * 0.08f));
                    C246("nace UN recuerdo del dios", Vivos246(_v246Recuerdo) == 1, "vivos " + Vivos246(_v246Recuerdo) + " · t+" + T246());
                    C246("el recuerdo no es jefe (sin corona ni barra de jefe)", !hijo.boss, "boss " + hijo.boss + " · daño " + hijo.damage);
                    C246("el recuerdo tiene el 8 % de la vida del dios", hijo.lifeMax == esperada && hijo.life == esperada,
                        hijo.life + "/" + hijo.lifeMax + " de un dios con " + dios.lifeMax + " (esperada " + esperada + ")");
                    C246("el recuerdo obedece a este dios", (int)hijo.ai[0] == dios.whoAmI, "amo " + (int)hijo.ai[0] + " · dios " + dios.whoAmI);
                    _v246VecesSellado = presa.GetModPlayer<JugadorCazaJefes>().VecesAethonSellado;
                    _v246MaxPernos = 0;
                    Etapa246(8);
                    break;
                }
                case 8:   // ORBITA Y LANZA PERNOS EN CALMA
                {
                    NPC hijo = Hijo246();
                    _v246MaxPernos = Math.Max(_v246MaxPernos, Activos246(_v246Perno));
                    if (T246() < 220) break;
                    bool vivo = hijo != null && hijo.active;
                    float distancia = vivo ? Vector2.Distance(hijo.Center, dios.Center) : -1f;
                    C246("el recuerdo orbita junto al dios (no persigue al jugador)", distancia > 0f && distancia < 520f,
                        "distancia al dios " + distancia.ToString("F0") + " px");
                    C246("el recuerdo lanza pernos al jugador", _v246MaxPernos >= 3, "máximo a la vez " + _v246MaxPernos);
                    C246("antes del rugido de la fase 3 el recuerdo va en calma", vivo && hijo.ai[2] < 1f,
                        vivo ? "frenesí " + hijo.ai[2].ToString("F0") : "sin recuerdo vivo");
                    dios.life = (int)(dios.lifeMax * 0.30f);
                    Etapa246(9);
                    break;
                }
                case 9:
                {
                    if (Entero246(dios.ModNPC, "_mFaseVida") == 3) { C246("al 30 % el dios entra en la fase 3", true, "t+" + T246()); Etapa246(10); }
                    else if (Vencio246(240)) Fallar246("al 30 % el dios entra en la fase 3", Estado246(dios));
                    break;
                }
                case 10:   // EL RUGIDO DESATA AL RECUERDO VIVO
                {
                    NPC hijo = Hijo246();
                    if (vivo246(hijo) && hijo.ai[2] >= 1f)
                    {
                        C246("al final del rugido de la fase 3 el recuerdo vivo entra en frenesí", true, "t+" + T246() + " · " + Estado246(dios));
                        _v246MaxPernos = 0;
                        Etapa246(11);
                    }
                    else if (Vencio246(2400)) Fallar246("al final del rugido el recuerdo entra en frenesí (≤ 40 s)",
                        Estado246(dios) + " · recuerdo vivo " + vivo246(hijo));
                    break;
                }
                case 11:   // EL FRENESÍ DISPARA; LUEGO SU MUERTE ABRE EL DUELO
                {
                    _v246MaxPernos = Math.Max(_v246MaxPernos, Activos246(_v246Perno));
                    if (T246() < 160) break;
                    C246("en frenesí las andanadas son más largas (siete pernos)", _v246MaxPernos >= 5, "máximo a la vez " + _v246MaxPernos);
                    NPC hijo = Hijo246();
                    hijo.life = 0;
                    hijo.checkDead();
                    _v246DueloVisto = false; _v246DueloQuieto = true; _v246DueloAlto = 0;
                    Etapa246(12);
                    break;
                }
                case 12:   // EL DUELO
                {
                    int duelo = Entero246(dios.ModNPC, "_mDuelo");
                    if (duelo > 0)
                    {
                        _v246DueloVisto = true;
                        _v246DueloAlto = Math.Max(_v246DueloAlto, duelo);
                        // el duelo espera a que termine el ataque definitivo (21): la quietud solo se mide cuando corre de verdad
                        if (Entero246(dios.ModNPC, "_mAtaque") != 21 && dios.velocity.Length() > 1f) _v246DueloQuieto = false;
                    }
                    if (_v246DueloVisto && duelo == 0)
                    {
                        C246("la muerte del recuerdo abre el duelo (el dios lo siente)", dios.active && Vivos246(_v246Recuerdo) == 0, Estado246(dios));
                        C246("el duelo dura 180 t (tres segundos)", _v246DueloAlto >= 178 && T246() >= 178, "alto " + _v246DueloAlto + " · t+" + T246());
                        C246("en el duelo el dios está quieto", _v246DueloQuieto, "velocidad " + dios.velocity.Length().ToString("F2"));
                        C246("la muerte del recuerdo no cobra al cazador como jefe",
                            presa.GetModPlayer<JugadorCazaJefes>().VecesAethonSellado == _v246VecesSellado,
                            "Aethon Sellado " + _v246VecesSellado + " → " + presa.GetModPlayer<JugadorCazaJefes>().VecesAethonSellado);
                        _v246Hijo = -1;
                        Etapa246(13);
                    }
                    else if (!_v246DueloVisto && Vencio246(60)) Fallar246("la muerte del recuerdo abre el duelo", Estado246(dios));
                    break;
                }
                case 13:   // SIN RUGIDO NO VUELVE A NACER; EL DIOS PUEDE VOLVER A LLAMARLO
                {
                    if (T246() < 300) break;
                    C246("sin rugido el recuerdo no vuelve a nacer solo", Vivos246(_v246Recuerdo) == 0, "vivos " + Vivos246(_v246Recuerdo));
                    typeof(global::AethonMod.Content.NPCs.AethonSellado).GetMethod("NacerElRecuerdo", B246).Invoke(dios.ModNPC, new object[] { presa });
                    Etapa246(14);
                    break;
                }
                case 14:
                {
                    NPC hijo = Buscar246(_v246Recuerdo);
                    if (hijo == null) { if (Vencio246(60)) Fallar246("el dios puede volver a llamar al recuerdo", Estado246(dios)); break; }
                    _v246Hijo = hijo.whoAmI;
                    dios.life = 0;
                    dios.checkDead();
                    Etapa246(15);
                    break;
                }
                case 15:   // MUERE JUNTO AL DIOS
                {
                    NPC hijo = Hijo246();
                    if (hijo != null && !hijo.active && (!dios.active || dios.life <= 0))
                    {
                        C246("el recuerdo muere junto al dios", true, "t+" + T246() + " · dios activo " + dios.active + " · vida " + dios.life);
                        _v246Etapa = 99;
                    }
                    else if (Vencio246(120)) Fallar246("el recuerdo muere junto al dios", Estado246(dios)
                        + " · recuerdo activo " + (hijo != null && hijo.active) + " · vida del recuerdo " + (hijo != null ? hijo.life + "" : "-"));
                    break;
                }
            }
        }

        private static bool vivo246(NPC n) { return n != null && n.active; }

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
