// AethonArnes/V6248.cs — EL BANCO DE LA v6.248 (solo sandbox; NUNCA se publica).
//
//   modo «burla248»: la burla del grimorio ante la muerte. El banco mata y
//   revive al muñeco una y otra vez y mide que cada diez muertes con el libro
//   a la mano haya UNA burla (ni una más, ni una menos), que cada bloque tenga
//   la suya y que dos burlas seguidas no repitan frase, que morir con el libro
//   guardado no cuente, que otro jugador lleve SU cuenta aparte, que las seis
//   frases tengan texto, que la burla viaje por la biblioteca de ecos
//   (EcoRed.HablarAlPortador) y que no salga NADA por el chat de Terraria.
//
//   Dos contadores del arnés se cuelgan de los métodos del juego:
//   uno sobre EcoRed.HablarAlPortador (las voces de la burla que se entregan
//   y a quién) y otro sobre las puertas del chat de Terraria en esta versión
//   del juego (Terraria.Chat.ChatHelper, por donde van los anuncios de mundo,
//   y Main.NewText, que en partida de un jugador es el chat).
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Systems;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static bool _v248Cerrado;
        private static int _v248Bien, _v248Mal, _v248Tick, _v248Etapa, _v248Desde, _v248Presa = -1, _v248Fallos0;
        private static int _v248Paso, _v248Hechas, _v248Quiero, _v248Quien;      // la máquina de matar y revivir
        private static int _v248Voces, _v248Chat, _v248NewText, _v248Ganchos;
        private static readonly List<string> _v248Claves = new List<string>();
        private static readonly List<int> _v248Destinos = new List<int>();
        private static readonly List<string> _v248Chats = new List<string>();
        private static readonly List<string> _v248Textos = new List<string>();

        private static void C248(string que, bool bien, string detalle = "")
        {
            _v248Bien += bien ? 1 : 0;
            _v248Mal += bien ? 0 : 1;
            Registrar("[v6.248] BURLA248 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }
        private static void Etapa248(int etapa) { _v248Etapa = etapa; _v248Desde = _v248Tick; }
        private static int T248() { return _v248Tick - _v248Desde; }
        private static int _v248Vista = -1;
        /// <summary>True la primera vez que se ejecuta la etapa actual (T248() == 0 no vale: la etapa se entra al final de otro t).</summary>
        private static bool Primera248()
        {
            if (_v248Vista == _v248Etapa) return false;
            _v248Vista = _v248Etapa;
            return true;
        }

        private static void Fallar248(string que, string detalle)
        {
            C248(que, false, "etapa " + _v248Etapa + " · t+" + T248() + " · " + detalle);
            _v248Etapa = 99;
        }

        private static void Cerrar248()
        {
            _v248Cerrado = true;
            Registrar("v6.248 · BURLA248 · RESUMEN: " + (_v248Bien + _v248Mal) + " comprobaciones · BIEN " + _v248Bien
                + " · MAL " + _v248Mal + " · resultado: " + (_v248Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v248Mal == 0 ? 0 : 7);
        }

        private static string Cuadro248()
        {
            var sb = new System.Text.StringBuilder();
            foreach (int n in VozDeMuerteSistema.BurlasDichas) sb.Append(n).Append(' ');
            return "contadas " + VozDeMuerteSistema.MuertesContadas + " · burladas " + VozDeMuerteSistema.VecesBurladas
                + " · sin libro " + VozDeMuerteSistema.MuertesSinLibro + " · en el interior " + VozDeMuerteSistema.MuertesEnElInterior
                + " · sin texto " + VozDeMuerteSistema.VecesSinTexto + " · dichas en las muertes [" + sb.ToString().Trim() + "]"
                + " · última clave " + VozDeMuerteSistema.UltimaClave + " · voces vistas por el arnés " + _v248Voces
                + " · chat " + _v248Chat + " · NewText " + _v248NewText;
        }

        // ═══ LOS CONTADORES DEL ARNÉS ═══
        private static void AnotarChat248(List<string> lista, object texto)
        {
            if (lista.Count < 6) lista.Add(texto == null ? "" : texto.ToString());
        }

        private static bool InstalarContadores248()
        {
            string instalados = "";
            try
            {
                MethodInfo hablar = typeof(EcoRed).GetMethod("HablarAlPortador", BindingFlags.Public | BindingFlags.Static);
                if (hablar == null) throw new Exception("EcoRed.HablarAlPortador no encontrado");
                Action<Action<Player, string, Color, bool, float, bool>, Player, string, Color, bool, float, bool> ganchoVoz =
                    (orig, portador, clave, tinte, rugido, escala, prioridad) =>
                    {
                        try
                        {
                            if (!string.IsNullOrEmpty(clave) && clave.StartsWith(VozDeMuerteSistema.ClaveBase, StringComparison.Ordinal))
                            {
                                _v248Voces++;
                                _v248Claves.Add(clave);
                                _v248Destinos.Add(portador == null ? -99 : portador.whoAmI);
                            }
                        }
                        catch { }
                        orig(portador, clave, tinte, rugido, escala, prioridad);
                    };
                Terraria.ModLoader.MonoModHooks.Add(hablar, ganchoVoz);
                _v248Ganchos++;
                instalados += "voz ";
            }
            catch (Exception ex)
            {
                Registrar("v6.248 · EL CONTADOR DE LA VOZ NO SE INSTALÓ: " + ex.GetType().Name + ": " + ex.Message);
                return false;
            }
            // LAS PUERTAS DEL CHAT: ChatHelper (servidor → clientes; por aquí van
            // los anuncios de mundo del propio mod) y Main.NewText (partida de un
            // jugador). Cada método se cuenta y se guarda qué texto salió.
            Type chat = typeof(Terraria.Chat.ChatHelper);
            BindingFlags estaticos = BindingFlags.Public | BindingFlags.Static;
            MethodInfo[] puertas =
            {
                chat.GetMethod("BroadcastChatMessage", estaticos, null, new[] { typeof(NetworkText), typeof(Color), typeof(int) }, null),
                chat.GetMethod("SendChatMessageToClient", estaticos, null, new[] { typeof(NetworkText), typeof(Color), typeof(int) }, null),
                typeof(Main).GetMethod("NewText", estaticos, null, new[] { typeof(NetworkText), typeof(Color) }, null),
                typeof(Main).GetMethod("NewText", estaticos, null, new[] { typeof(string), typeof(byte), typeof(byte), typeof(byte) }, null),
            };
            string[] nombres = { "ChatHelper.BroadcastChatMessage", "ChatHelper.SendChatMessageToClient", "Main.NewText(NetworkText, Color)", "Main.NewText(string, byte, byte, byte)" };
            for (int i = 0; i < puertas.Length; i++)
            {
                try
                {
                    MethodInfo m = puertas[i];
                    if (m == null) throw new Exception("no encontrada");
                    if (i < 2)
                    {
                        Action<NetworkText, Color, int> contar = (texto, color, aQuien) => { _v248Chat++; AnotarChat248(_v248Chats, texto); };
                        if (m.ReturnType == typeof(void))
                        {
                            Action<Action<NetworkText, Color, int>, NetworkText, Color, int> gancho = (orig, texto, color, aQuien) => { contar(texto, color, aQuien); orig(texto, color, aQuien); };
                            Terraria.ModLoader.MonoModHooks.Add(m, gancho);
                        }
                        else
                        {
                            Func<Func<NetworkText, Color, int, bool>, NetworkText, Color, int, bool> gancho = (orig, texto, color, aQuien) => { contar(texto, color, aQuien); return orig(texto, color, aQuien); };
                            Terraria.ModLoader.MonoModHooks.Add(m, gancho);
                        }
                    }
                    else if (i == 2)
                    {
                        Action<Action<NetworkText, Color>, NetworkText, Color> gancho = (orig, texto, color) => { _v248NewText++; AnotarChat248(_v248Textos, texto); orig(texto, color); };
                        Terraria.ModLoader.MonoModHooks.Add(m, gancho);
                    }
                    else
                    {
                        Action<Action<string, byte, byte, byte>, string, byte, byte, byte> gancho = (orig, texto, r, g, b) => { _v248NewText++; AnotarChat248(_v248Textos, texto); orig(texto, r, g, b); };
                        Terraria.ModLoader.MonoModHooks.Add(m, gancho);
                    }
                    _v248Ganchos++;
                    instalados += nombres[i] + " ";
                }
                catch (Exception ex)
                {
                    Registrar("v6.248 · LA PUERTA DEL CHAT NO SE INSTALÓ (" + nombres[i] + "): " + ex.GetType().Name + ": " + ex.Message);
                    return false;
                }
            }
            Registrar("v6.248 · contadores del arnés instalados: " + instalados);
            return true;
        }

        // ═══ LA MÁQUINA DE MATAR Y REVIVIR ═══
        // Cuatro pasos por muerte: se mata, se deja un tick para que el mod vea
        // el flanco en SU PostUpdateWorld, se revive y se deja otro para que el
        // flanco se arme otra vez. Devuelve true cuando terminó las pedidas.
        private static void Iniciar248(int quien, int cuantas) { _v248Quien = quien; _v248Quiero = cuantas; _v248Hechas = 0; _v248Paso = 0; }

        private static void Matar248(Player p) { p.dead = true; p.respawnTimer = 9999; p.statLife = 0; }
        private static void Revivir248(Player p) { p.dead = false; p.respawnTimer = 0; p.statLife = p.statLifeMax2; }

        private static bool UnMuerto248()
        {
            Player p = Main.player[_v248Quien];
            switch (_v248Paso)
            {
                case 0: Matar248(p); _v248Paso = 1; return false;
                case 1: _v248Paso = 2; return false;       // el mod ve el flanco en SU PostUpdateWorld de este t
                case 2: Revivir248(p); _v248Hechas++; _v248Paso = 3; return false;
                default: _v248Paso = 0; return _v248Hechas >= _v248Quiero;
            }
        }

        private static void PasoBurla248()
        {
            if (_v248Cerrado) return;
            _v248Tick++;
            try { BancoBurla248(); }
            catch (Exception ex)
            {
                C248("el banco de la burla corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                _v248Etapa = 99;
            }
            if (_v248Etapa == 99 || _v248Tick > 60 * 60 * 2) Cerrar248();
        }

        private static bool EnBloque(int muerte, int desde) { return muerte >= desde && muerte <= desde + 9; }

        private static void BancoBurla248()
        {
            switch (_v248Etapa)
            {
                case 0:
                {
                    ModSystem sis;
                    bool hay = ModContent.TryFind<ModSystem>("AethonMod", "VozDeMuerteSistema", out sis);
                    C248("el mod trae el sistema de la burla ante la muerte", hay, hay.ToString());
                    if (!hay) { _v248Etapa = 99; return; }
                    for (int i = 0; i < Main.maxPlayers; i++) if (Main.player[i].active) { _v248Presa = i; break; }
                    if (_v248Presa < 0) { Fallar248("el muñeco está en el mundo", "sin jugador activo"); break; }
                    Player p0 = Main.player[_v248Presa];
                    p0.statLifeMax2 = Math.Max(p0.statLifeMax2, 20000);
                    Revivir248(p0);
                    p0.inventory[0] = Libro245(1);
                    _v248Fallos0 = RegistroSistema.TotalFallos;
                    C248("los contadores del arnés (la voz del grimorio y las puertas del chat) quedan instalados", InstalarContadores248(),
                        "ganchos " + _v248Ganchos + " de 5");
                    C248("arranca limpio: ninguna muerte contada y el libro del muñeco en la barra rápida",
                        VozDeMuerteSistema.MuertesContadas == 0 && VozDeMuerteSistema.VecesBurladas == 0
                        && VozDeMuerteSistema.MuertesDelBloque(_v248Presa) == 0 && EcoSistema.TieneLibroVisible(p0), Cuadro248());
                    Matar248(p0);            // LA PRIMERA MUERTE: se queda muerto tres t
                    Etapa248(1);
                    break;
                }
                case 1:   // UNA MUERTE QUE DURA: SE CUENTA UNA SOLA VEZ
                {
                    Player p = Main.player[_v248Presa];
                    Matar248(p);
                    if (T248() == 1)
                        C248("al morir se cuenta la muerte una vez", VozDeMuerteSistema.MuertesContadas == 1
                            && VozDeMuerteSistema.MuertesDelBloque(_v248Presa) == 1, Cuadro248());
                    if (T248() < 3) break;
                    C248("seguir muerto varios t no cuenta más muertes", VozDeMuerteSistema.MuertesContadas == 1, Cuadro248());
                    Revivir248(p);
                    Iniciar248(_v248Presa, 29);   // las otras 29 del trío de bloques
                    Etapa248(2);
                    break;
                }
                case 2:   // TREINTA MUERTES: TRES BURLAS, UNA POR BLOQUE
                {
                    if (!UnMuerto248()) break;
                    bool treinta = VozDeMuerteSistema.MuertesContadas == 30;
                    bool tres = VozDeMuerteSistema.VecesBurladas == 3;
                    C248("treinta muertes con el libro a la mano se cuentan las treinta", treinta, Cuadro248());
                    C248("de cada diez muertes el grimorio se burla UNA: treinta muertes, tres burlas", treinta && tres, Cuadro248());
                    var dichas = new List<int>(VozDeMuerteSistema.BurlasDichas);
                    bool porBloque = dichas.Count == 3 && EnBloque(dichas[0], 1) && EnBloque(dichas[1], 11) && EnBloque(dichas[2], 21);
                    C248("cada bloque de diez tiene su burla dentro del bloque", porBloque,
                        "dichas en las muertes [" + string.Join(", ", dichas.ToArray()) + "]");
                    C248("el bloque de diez se cierra en la décima y arranca otro", VozDeMuerteSistema.MuertesDelBloque(_v248Presa) == 0
                        && VozDeMuerteSistema.TurnoDelBloque(_v248Presa) == 0, "muertes del bloque " + VozDeMuerteSistema.MuertesDelBloque(_v248Presa)
                        + " · turno " + VozDeMuerteSistema.TurnoDelBloque(_v248Presa));
                    C248("ninguna burla se quedó sin texto", VozDeMuerteSistema.VecesSinTexto == 0, "sin texto " + VozDeMuerteSistema.VecesSinTexto);
                    Etapa248(3);
                    break;
                }
                case 3:   // CON EL LIBRO GUARDADO NO CUENTA
                {
                    if (Primera248())
                    {
                        Main.player[_v248Presa].inventory[0].TurnToAir();
                        Iniciar248(_v248Presa, 5);
                    }
                    if (!UnMuerto248()) break;
                    C248("morir con el grimorio guardado no cuenta ni se burla",
                        !EcoSistema.TieneLibroVisible(Main.player[_v248Presa])
                        && VozDeMuerteSistema.MuertesContadas == 30 && VozDeMuerteSistema.VecesBurladas == 3
                        && VozDeMuerteSistema.MuertesSinLibro == 5 && VozDeMuerteSistema.MuertesDelBloque(_v248Presa) == 0, Cuadro248());
                    Etapa248(4);
                    break;
                }
                case 4:   // EL CUARTO BLOQUE: NUEVE MUERTES Y LUEGO LA DÉCIMA
                {
                    if (Primera248())
                    {
                        Main.player[_v248Presa].inventory[0] = Libro245(1);
                        Iniciar248(_v248Presa, 9);
                    }
                    if (!UnMuerto248()) break;
                    int turno = VozDeMuerteSistema.TurnoDelBloque(_v248Presa);
                    int esperadas = 3 + (turno >= 1 && turno <= 9 ? 1 : 0);
                    C248("las nueve primeras muertes del cuarto bloque: la burla solo sale si le tocó en ellas",
                        VozDeMuerteSistema.MuertesContadas == 39 && VozDeMuerteSistema.MuertesDelBloque(_v248Presa) == 9
                        && turno >= 1 && turno <= 10 && VozDeMuerteSistema.VecesBurladas == esperadas, Cuadro248());
                    Iniciar248(_v248Presa, 1);
                    Etapa248(5);
                    break;
                }
                case 5:
                {
                    if (!UnMuerto248()) break;
                    var dichas = new List<int>(VozDeMuerteSistema.BurlasDichas);
                    C248("a las cuarenta muertes hay cuatro burlas: el turno de la décima sale en la décima",
                        VozDeMuerteSistema.MuertesContadas == 40 && VozDeMuerteSistema.VecesBurladas == 4
                        && dichas.Count == 4 && EnBloque(dichas[3], 31) && VozDeMuerteSistema.MuertesDelBloque(_v248Presa) == 0, Cuadro248());
                    Etapa248(6);
                    break;
                }
                case 6:   // OTRO JUGADOR, SU PROPIA CUENTA
                {
                    if (Primera248())
                    {
                        int otro = -1;
                        for (int i = 0; i < Main.maxPlayers; i++) if (i != _v248Presa && !Main.player[i].active) { otro = i; break; }
                        if (otro < 0) { Fallar248("hay un hueco libre para un segundo jugador", "todos activos"); break; }
                        Player p0 = Main.player[_v248Presa], q = Main.player[otro];
                        q.whoAmI = otro;
                        q.position = p0.position;
                        q.statLifeMax2 = Math.Max(q.statLifeMax2, 20000);
                        Revivir248(q);
                        q.inventory[0] = Libro245(1);
                        q.active = true;
                        Iniciar248(otro, 10);
                    }
                    if (!UnMuerto248()) break;
                    var dichas = new List<int>(VozDeMuerteSistema.BurlasDichas);
                    bool aparte = VozDeMuerteSistema.MuertesContadas == 50 && VozDeMuerteSistema.VecesBurladas == 5
                        && dichas.Count == 5 && EnBloque(dichas[4], 41);
                    C248("las diez muertes de otro jugador le dan SU burla y no tocan la cuenta del primero", aparte
                        && VozDeMuerteSistema.MuertesDelBloque(_v248Presa) == 0 && VozDeMuerteSistema.MuertesDelBloque(_v248Quien) == 0, Cuadro248());
                    Etapa248(7);
                    break;
                }
                case 7:   // LA VOZ, EL CHAT Y LOS TEXTOS
                {
                    Main.player[_v248Quien].active = false;
                    Main.player[_v248Quien].inventory[0].TurnToAir();
                    var validas = new List<string>();
                    for (int n = 1; n <= VozDeMuerteSistema.Variantes; n++) validas.Add(VozDeMuerteSistema.ClaveBase + n);
                    bool claves = _v248Claves.Count == 5;
                    foreach (string c in _v248Claves) if (!validas.Contains(c)) claves = false;
                    string chats = string.Join(" | ", _v248Chats.ToArray());
                    string textos = string.Join(" | ", _v248Textos.ToArray());
                    C248("cada burla se entregó por la voz del grimorio (EcoRed.HablarAlPortador), con una de sus seis frases",
                        _v248Voces == 5 && claves, "voces " + _v248Voces + " · claves [" + string.Join(", ", _v248Claves.ToArray()) + "]");
                    bool distinta = _v248Claves.Count == 5;
                    for (int i = 1; i < _v248Claves.Count; i++) if (_v248Claves[i] == _v248Claves[i - 1]) distinta = false;
                    C248("dos burlas seguidas nunca repiten frase", distinta);
                    bool alQueMuere = _v248Destinos.Count == 5;
                    for (int i = 0; i < 4 && i < _v248Destinos.Count; i++) if (_v248Destinos[i] != _v248Presa) alQueMuere = false;
                    if (_v248Destinos.Count > 4 && _v248Destinos[4] != _v248Quien) alQueMuere = false;
                    C248("cada burla se le dice al jugador que murió, no a los demás", alQueMuere,
                        "destinos [" + string.Join(", ", _v248Destinos.ToArray()) + "] · muñeco " + _v248Presa + " · segundo " + _v248Quien);
                    C248("la burla no pasa por el chat de Terraria: ChatHelper no difunde nada en todo el banco", _v248Chat == 0,
                        "chat " + _v248Chat + (chats.Length > 0 ? " · [" + chats + "]" : ""));
                    C248("y tampoco se cuela por Main.NewText (el chat de la partida de un jugador)", _v248NewText == 0,
                        "NewText " + _v248NewText + (textos.Length > 0 ? " · [" + textos + "]" : ""));
                    int sinTexto = 0;
                    string falta = "";
                    foreach (string clave in validas)
                        if (Language.GetTextValue(clave) == clave) { sinTexto++; falta += clave + " "; }
                    C248("las seis frases de la burla tienen texto en el idioma del servidor", sinTexto == 0,
                        "sin texto " + sinTexto + (falta.Length > 0 ? " · " + falta : ""));
                    C248("ningún fallo del mod durante el banco", RegistroSistema.TotalFallos == _v248Fallos0,
                        "fallos " + _v248Fallos0 + " → " + RegistroSistema.TotalFallos);
                    _v248Etapa = 99;
                    break;
                }
            }
        }
    }
}
