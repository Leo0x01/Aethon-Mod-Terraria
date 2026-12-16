// AethonArnes/V6218.cs — LOS BANCOS DE LA v6.218 (solo sandbox; NUNCA se publica).
//
//   modo «guardado»: lo que se guarda tiene que volver íntegro al cargar, al
//     llegar por red y al copiarse; y una partida vieja (sin las claves nuevas)
//     tiene que cargar sin errores en el registro de la casa.
//   modo «red»: cada mensaje del mod se escribe con SU emisor de verdad, se
//     captura del cable y se entrega al repartidor de verdad en el papel del
//     destinatario. El lector tiene que consumir el paquete entero y sin
//     errores, y el efecto se tiene que ver.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Net;
using Terraria.Net.Sockets;
using AethonMod.Content.Globals;
using AethonMod.Content.Players;
using AethonMod.Content.Systems;
using AethonMod.Content.Weapons;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S218 = "SONDA de la v6.218";
        private static bool _g218Cerrado, _r218Cerrado;
        private static int _v218Bien, _v218Mal;
        private static int _cabecera218 = -1, _cola218;

        private static void Comprobar218(string banco, string que, bool bien, string detalle)
        {
            if (bien) _v218Bien++; else _v218Mal++;
            Registrar("v6.218 · " + banco + " · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle));
            if (!bien) FalloSonda(S218, que + (string.IsNullOrEmpty(detalle) ? "" : " (" + detalle + ")"));
        }

        private static void Cerrar218(string banco)
        {
            // v6.233 — la convención del guion: el RESUMEN con el veredicto
            Registrar("v6.218 · " + banco + " · RESUMEN: " + (_v218Bien + _v218Mal) + " comprobaciones · BIEN " + _v218Bien
                + " · MAL " + _v218Mal + " · resultado: " + (_v218Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); }
            catch (Exception ex)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("AETHON — ARNÉS v6.218 · banco " + banco);
                sb.AppendLine("NaN=" + _nan + " · VIOLACIONES DEL LOTE: " + _firmasViolacion.Count);
                sb.AppendLine("registro de la casa: FALLOS=" + RegistroSistema.TotalFallos
                    + " · el informe común no se pudo escribir: " + ex.Message);
                foreach (string linea in _lineas) sb.AppendLine(linea);
                File.WriteAllText(Path.Combine(Salida, _nombre + "_informe.txt"), sb.ToString());
            }
            Terminar(0);
        }

        // ═══════════════════════════════════════════════════════════════
        //  EL BANCO «guardado»
        // ═══════════════════════════════════════════════════════════════
        private static void PasoGuardado()
        {
            if (_g218Cerrado || _tick < 90) return;
            _g218Cerrado = true;
            try { BancoGuardado218(); }
            catch (Exception ex) { Comprobar218("GUARDADO", "el banco de guardado termina sin caerse", false, ex.GetType().Name + ": " + ex.Message); }
            Cerrar218("guardado");
        }

        private static void BancoGuardado218()
        {
            Player p = Main.player[0];
            Registrar("v6.218 · GUARDADO · el muñeco " + p.name + " activo=" + p.active + " · red=" + Main.netMode);

            // 0) EL HECHO DEL MOTOR: ¿qué devuelve una clave que no existe?
            try
            {
                var vacio = new TagCompound();
                var lista = vacio.GetList<TagCompound>("claveQueNoExiste");
                string hecho = "clave ausente → entero=" + vacio.GetInt("x") + " · booleano=" + vacio.GetBool("b")
                    + " · largo=" + vacio.GetLong("l") + " · lista=" + (lista == null ? "NULA" : lista.Count + " elementos");
                Registrar("v6.218 · GUARDADO · HECHO DEL MOTOR — " + hecho);
                Comprobar218("GUARDADO", "el motor lee una clave ausente como 0 / false / lista vacía (las partidas viejas no fallan)",
                    vacio.GetInt("x") == 0 && !vacio.GetBool("b") && lista != null, hecho);
            }
            catch (Exception ex)
            {
                Comprobar218("GUARDADO", "el motor lee una clave ausente como 0 / false / lista vacía", false, ex.GetType().Name + ": " + ex.Message);
            }

            // 1) LA CAZA DE JEFES (los datos del jugador)
            try
            {
                var caza = p.GetModPlayer<JugadorCazaJefes>();
                caza.PuertasPagas.Clear();
                caza.PuertasPagas.Add(3);
                caza.PuertasPagas.Add(7);
                caza.VecesMoonLord = 3; caza.VecesAethon = 5; caza.VecesEmperatriz = 2;
                caza.LegadoMoonLord = true; caza.YaTuvoLibro = true; caza.LibroUsado = true; caza.LibroRecibido = true;
                caza.AvisoOjosMaxDado = true; caza.AvisoNoConsagradoDado = true;
                caza.SolesDesdeLaGigante = 9; caza.DecimasSombra = 420;
                var tag = new TagCompound();
                caza.SaveData(tag);
                var cargado = new JugadorCazaJefes();
                cargado.LoadData(tag);
                bool bien = cargado.VecesMoonLord == 3 && cargado.VecesAethon == 5 && cargado.VecesEmperatriz == 2
                    && cargado.LegadoMoonLord && cargado.YaTuvoLibro && cargado.LibroUsado && cargado.LibroRecibido
                    && cargado.AvisoOjosMaxDado && cargado.AvisoNoConsagradoDado
                    && cargado.SolesDesdeLaGigante == 9 && cargado.DecimasSombra == 420
                    && cargado.PuertasPagas.SetEquals(new[] { 3, 7 });
                Comprobar218("GUARDADO", "la caza de jefes (5 datos de libro, 4 avisos, las sombras y 2 puertas) vuelve íntegra del guardado",
                    bien, TagPrinter.Print(tag).Replace("\n", " "));
            }
            catch (Exception ex) { Comprobar218("GUARDADO", "la caza de jefes vuelve íntegra del guardado", false, ex.GetType().Name + ": " + ex.Message); }

            // 2) EL NIVEL DEL GRIMORIO
            try
            {
                int eterno = ModContent.ItemType<GrimorioEterno>();
                Item libro = new Item(); libro.SetDefaults(eterno);
                var nivel = libro.GetGlobalItem<FragmentoDeNivel>();
                nivel.Level = 7; nivel.XP = 1234; nivel.PrimeraCincoEstrellas = false;
                var tag = new TagCompound();
                nivel.SaveData(libro, tag);
                Item libro2 = new Item(); libro2.SetDefaults(eterno);
                var nivel2 = libro2.GetGlobalItem<FragmentoDeNivel>();
                nivel2.LoadData(libro2, tag);
                Comprobar218("GUARDADO", "el nivel del grimorio (nivel 7 · 1234 de experiencia) vuelve del guardado",
                    nivel2.Level == 7 && nivel2.XP == 1234 && !nivel2.PrimeraCincoEstrellas,
                    "nivel " + nivel2.Level + " · experiencia " + nivel2.XP);
                // y la marca de las cinco estrellas, guardada solo cuando es cierta
                nivel.PrimeraCincoEstrellas = true;
                var tag5 = new TagCompound();
                nivel.SaveData(libro, tag5);
                Item libro3 = new Item(); libro3.SetDefaults(eterno);
                var nivel3 = libro3.GetGlobalItem<FragmentoDeNivel>();
                nivel3.LoadData(libro3, tag5);
                Comprobar218("GUARDADO", "«ya vio las cinco estrellas» vuelve del guardado", nivel3.PrimeraCincoEstrellas, "");
            }
            catch (Exception ex) { Comprobar218("GUARDADO", "el nivel del grimorio vuelve del guardado", false, ex.GetType().Name + ": " + ex.Message); }

            // 3) LA POCIÓN DOBLE: al guardarse, al viajar por red y al copiarse
            PocionDoble218("de vida", ItemID.HealingPotion, false);
            PocionDoble218("de maná", ItemID.ManaPotion, true);
            // y la duración del efecto (la poción de regeneración)
            try
            {
                Item deFabrica = new Item(); deFabrica.SetDefaults(ItemID.RegenerationPotion);
                Item pocion = new Item(); pocion.SetDefaults(ItemID.RegenerationPotion);
                CorruptoGlobalItem.Consagrar(pocion);
                int duracion = pocion.buffTime;
                Comprobar218("GUARDADO", "la duración del efecto se duplica al consagrar (regeneración)",
                    duracion == deFabrica.buffTime * 2, duracion + " frente a " + deFabrica.buffTime + " ticks");
                var tag = new TagCompound();
                pocion.GetGlobalItem<CorruptoGlobalItem>().SaveData(pocion, tag);
                Item cargada = new Item(); cargada.SetDefaults(ItemID.RegenerationPotion);
                cargada.GetGlobalItem<CorruptoGlobalItem>().LoadData(cargada, tag);
                Comprobar218("GUARDADO", "la duración del efecto sigue duplicada después de cargar la partida",
                    cargada.buffTime == deFabrica.buffTime * 2, cargada.buffTime + " ticks");
            }
            catch (Exception ex) { Comprobar218("GUARDADO", "la duración del efecto de la poción consagrada", false, ex.GetType().Name + ": " + ex.Message); }

            // 4) EL AVISO DE LOS ANILLOS DE LA FORMA ETERNA
            try
            {
                int eterno = ModContent.ItemType<GrimorioEterno>();
                Item alma = new Item(); alma.SetDefaults(eterno);
                var a = alma.GetGlobalItem<AlmaEternoGlobalItem>();
                a.AnillosAvisoVivido = true;
                var tag = new TagCompound();
                a.SaveData(alma, tag);
                Item alma2 = new Item(); alma2.SetDefaults(eterno);
                alma2.GetGlobalItem<AlmaEternoGlobalItem>().LoadData(alma2, tag);
                Comprobar218("GUARDADO", "«ya vio el aviso de los anillos» vuelve del guardado (el aviso no se repite en cada partida)",
                    alma2.GetGlobalItem<AlmaEternoGlobalItem>().AnillosAvisoVivido, "");
                var ms = new MemoryStream();
                var w = new BinaryWriter(ms, Encoding.UTF8, true);
                a.NetSend(alma, w);
                w.Flush();
                ms.Position = 0;
                Item alma3 = new Item(); alma3.SetDefaults(eterno);
                var r = new BinaryReader(ms, Encoding.UTF8, true);
                alma3.GetGlobalItem<AlmaEternoGlobalItem>().NetReceive(alma3, r);
                Comprobar218("GUARDADO", "«ya vio el aviso de los anillos» viaja por red",
                    alma3.GetGlobalItem<AlmaEternoGlobalItem>().AnillosAvisoVivido, "");
            }
            catch (Exception ex) { Comprobar218("GUARDADO", "el aviso de los anillos vuelve del guardado y de la red", false, ex.GetType().Name + ": " + ex.Message); }

            // 5) PARTIDA VIEJA O VACÍA: todos los datos del jugador y del mundo cargan sin errores
            PartidaVacia218(p);
        }

        private static void PocionDoble218(string nombre, int tipo, bool mana)
        {
            try
            {
                Item deFabrica = new Item(); deFabrica.SetDefaults(tipo);
                Item pocion = new Item(); pocion.SetDefaults(tipo);
                CorruptoGlobalItem.Consagrar(pocion);
                int deFabricaQ = mana ? deFabrica.healMana : deFabrica.healLife;
                int dobleQ = mana ? pocion.healMana : pocion.healLife;
                Comprobar218("GUARDADO", "la poción " + nombre + " cura el doble desde que se consagra",
                    dobleQ == deFabricaQ * 2 && deFabricaQ > 0, dobleQ + " frente a " + deFabricaQ);
                var tag = new TagCompound();
                pocion.GetGlobalItem<CorruptoGlobalItem>().SaveData(pocion, tag);
                Item cargada = new Item(); cargada.SetDefaults(tipo);
                cargada.GetGlobalItem<CorruptoGlobalItem>().LoadData(cargada, tag);
                int cargadaQ = mana ? cargada.healMana : cargada.healLife;
                Comprobar218("GUARDADO", "la poción " + nombre + " sigue doble después de cargar la partida",
                    cargadaQ == deFabricaQ * 2, cargadaQ + " frente a " + deFabricaQ * 2 + " esperados");
                var ms = new MemoryStream();
                var w = new BinaryWriter(ms, Encoding.UTF8, true);
                pocion.GetGlobalItem<CorruptoGlobalItem>().NetSend(pocion, w);
                w.Flush();
                ms.Position = 0;
                Item porRed = new Item(); porRed.SetDefaults(tipo);
                var r = new BinaryReader(ms, Encoding.UTF8, true);
                porRed.GetGlobalItem<CorruptoGlobalItem>().NetReceive(porRed, r);
                int porRedQ = mana ? porRed.healMana : porRed.healLife;
                Comprobar218("GUARDADO", "la poción " + nombre + " sigue doble después de viajar por red",
                    porRedQ == deFabricaQ * 2, porRedQ + " frente a " + deFabricaQ * 2 + " esperados");
                Item copia = pocion.Clone();
                int copiaQ = mana ? copia.healMana : copia.healLife;
                Comprobar218("GUARDADO", "la poción " + nombre + " sigue doble al copiarse (partir la pila, soltarla)",
                    copiaQ == deFabricaQ * 2 && copia.GetGlobalItem<CorruptoGlobalItem>().Corrompido,
                    copiaQ + " frente a " + deFabricaQ * 2 + " esperados");
            }
            catch (Exception ex)
            {
                Comprobar218("GUARDADO", "la poción " + nombre + " consagrada se guarda, viaja y se copia doble", false, ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void PartidaVacia218(Player p)
        {
            var conFallo = new List<string>();
            int jugadores = 0, sistemas = 0;
            // los datos del jugador se piden uno a uno por su tipo (GetModPlayer<T> por reflexión)
            MethodInfo lectorDeJugador = null;
            foreach (MethodInfo m in typeof(Player).GetMethods(BindingFlags.Public | BindingFlags.Instance))
                if (m.Name == "GetModPlayer" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0) { lectorDeJugador = m; break; }
            foreach (ModPlayer plantilla in ModContent.GetContent<ModPlayer>())
            {
                if (lectorDeJugador == null) break;
                ModPlayer mp = (ModPlayer)lectorDeJugador.MakeGenericMethod(plantilla.GetType()).Invoke(p, null);
                if (mp == null) continue;
                MethodInfo carga = mp.GetType().GetMethod("LoadData", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(TagCompound) }, null);
                if (carga == null || carga.DeclaringType != mp.GetType()) continue;
                jugadores++;
                int antes = RegistroSistema.TotalFallos;
                try { mp.LoadData(new TagCompound()); }
                catch (Exception ex) { conFallo.Add(mp.GetType().Name + " lanzó " + ex.GetType().Name); continue; }
                if (RegistroSistema.TotalFallos > antes) conFallo.Add(mp.GetType().Name);
            }
            foreach (ModSystem sistema in ModContent.GetContent<ModSystem>())
            {
                MethodInfo carga = sistema.GetType().GetMethod("LoadWorldData", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(TagCompound) }, null);
                if (carga == null || carga.DeclaringType != sistema.GetType()) continue;
                sistemas++;
                int antes = RegistroSistema.TotalFallos;
                try { sistema.LoadWorldData(new TagCompound()); }
                catch (Exception ex) { conFallo.Add(sistema.GetType().Name + " lanzó " + ex.GetType().Name); continue; }
                if (RegistroSistema.TotalFallos > antes) conFallo.Add(sistema.GetType().Name);
            }
            Comprobar218("GUARDADO", "una partida sin datos guardados carga sin errores (" + jugadores + " datos del jugador · " + sistemas + " datos del mundo)",
                conFallo.Count == 0, conFallo.Count == 0 ? "" : "con errores: " + string.Join(", ", conFallo));
        }

        // ═══════════════════════════════════════════════════════════════
        //  EL BANCO «red»
        // ═══════════════════════════════════════════════════════════════
        private sealed class SocketCaptura : ISocket
        {
            public static byte[] Ultimo;
            public void Close() { }
            public bool IsConnected() => true;
            public void Connect(RemoteAddress address) { }
            public void AsyncSend(byte[] data, int offset, int size, SocketSendCallback callback, object state = null)
            {
                byte[] copia = new byte[size];
                Buffer.BlockCopy(data, offset, copia, 0, size);
                Ultimo = copia;
                callback?.Invoke(state);
            }
            public void AsyncReceive(byte[] data, int offset, int size, SocketReceiveCallback callback, object state = null) { }
            public bool IsDataAvailable() => false;
            public void SendQueuedPackets() { }
            public bool StartListening(SocketConnectionAccepted callback) => true;
            public void StopListening() { }
            public RemoteAddress GetRemoteAddress()
                => _direccion ?? (_direccion = new TcpAddress(System.Net.IPAddress.Loopback, 7777));
            private RemoteAddress _direccion;
        }

        /// <summary>Ejecuta un emisor del mod y devuelve SOLO el contenido de su paquete
        /// (sin la cabecera que el juego le pone a todo mensaje de mod).</summary>
        private static byte[] Capturar218(Action enviar)
        {
            SocketCaptura.Ultimo = null;
            try { enviar(); }
            catch (Exception ex) { Registrar("v6.218 · RED · el emisor lanzó " + ex.GetType().Name + ": " + ex.Message); return null; }
            byte[] crudo = SocketCaptura.Ultimo;
            if (crudo == null || _cabecera218 < 0) return null;
            int largo = crudo.Length - _cola218 - _cabecera218;
            if (largo <= 0) return null;
            byte[] paquete = new byte[largo];
            Buffer.BlockCopy(crudo, _cabecera218, paquete, 0, largo);
            return paquete;
        }

        /// <summary>Entrega un paquete al repartidor de verdad. papel = 1: un cliente;
        /// papel = 2: el servidor. Devuelve qué quedó sin leer y si la casa anotó errores.</summary>
        private static string Recibir218(byte[] paquete, int quienEnvia, int papel)
        {
            int red = Main.netMode;
            bool dedicado = Main.dedServ;
            int mi = Main.myPlayer;
            try
            {
                Main.netMode = papel;
                Main.dedServ = papel == NetmodeID.Server;
                Main.myPlayer = 0;
                int antes = RegistroSistema.TotalFallos;
                var ms = new MemoryStream(paquete);
                var lector = new BinaryReader(ms);
                SistemaDeSincronizacionDeFragmentos.HandlePacket(lector, quienEnvia);
                long sinLeer = ms.Length - ms.Position;
                int nuevos = RegistroSistema.TotalFallos - antes;
                return (sinLeer == 0 && nuevos == 0 ? "BIEN" : "MAL")
                    + " · sin leer " + sinLeer + " de " + ms.Length + " bytes · errores nuevos " + nuevos;
            }
            catch (Exception ex) { return "MAL · el repartidor lanzó " + ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                Main.netMode = red;
                Main.dedServ = dedicado;
                Main.myPlayer = mi;
            }
        }

        private static void PasoRed()
        {
            if (_r218Cerrado || _tick < 90) return;
            _r218Cerrado = true;
            try { BancoRed218(); }
            catch (Exception ex) { Comprobar218("RED", "el banco de la red termina sin caerse", false, ex.GetType().Name + ": " + ex.Message); }
            Cerrar218("red");
        }

        private static void BancoRed218()
        {
            Player p = Main.player[0];
            ISocket socketViejo = Netplay.Clients[0].Socket;
            Netplay.Clients[0].Socket = new SocketCaptura();
            Registrar("v6.218 · RED · el muñeco " + p.name + " activo=" + p.active + " · red=" + Main.netMode + " · dedicado=" + Main.dedServ);

            // 0) LA CABECERA: un paquete de tres bytes conocidos dice cuánto le pone el juego
            try
            {
                ModPacket sonda = global::AethonMod.AethonMod.Instance.GetPacket();
                sonda.Write((byte)0xAB); sonda.Write((byte)0xCD); sonda.Write((byte)0xEF);
                sonda.Send(0);
                byte[] crudo = SocketCaptura.Ultimo;
                _cabecera218 = -1;
                if (crudo != null)
                    for (int i = 0; i + 2 < crudo.Length; i++)
                        if (crudo[i] == 0xAB && crudo[i + 1] == 0xCD && crudo[i + 2] == 0xEF)
                        { _cabecera218 = i; _cola218 = crudo.Length - i - 3; break; }
                Comprobar218("RED", "el banco captura lo que el mod pone en el cable", _cabecera218 >= 0,
                    crudo == null ? "el conector falso no recibió nada" : "cabecera " + _cabecera218 + " bytes · cola " + _cola218);
            }
            catch (Exception ex) { Comprobar218("RED", "el banco captura lo que el mod pone en el cable", false, ex.GetType().Name + ": " + ex.Message); }
            if (_cabecera218 < 0) { Netplay.Clients[0].Socket = socketViejo; return; }

            // 1) LOS MENSAJES DEL SERVIDOR AL PORTADOR: se escriben con su emisor de verdad
            //    y se entregan al repartidor en el papel del cliente destinatario.
            int eterno = ModContent.ItemType<GrimorioEterno>();
            Item alma = new Item(); alma.SetDefaults(eterno);
            p.inventory[0] = alma;
            var a = alma.GetGlobalItem<AlmaEternoGlobalItem>();
            a.DevoracionPoder = 777; a.DevoracionExp = 123456789L; a.NivelDespertar = 4; a.OfrendaEsencias = 321;
            p.GetModPlayer<JugadorDeFragmentos>().CaidaRecibida = false;

            // LA DEVORACIÓN: el cliente que aún no sabe nada (todo en 0) recibe SU foto.
            byte[] devoracion = Capturar218(() => EcoRed.SincronizarDevoracion(p));
            if (devoracion == null) Comprobar218("RED", "el poder devorado llega al portador", false, "el servidor no envió nada");
            else
            {
                a.DevoracionPoder = 0; a.DevoracionExp = 0; a.NivelDespertar = 0; a.OfrendaEsencias = 0;
                string como = Recibir218(devoracion, 0, NetmodeID.MultiplayerClient);
                Comprobar218("RED", "el poder devorado llega al portador (poder 777 · experiencia 123456789 · despertar 4 · esencias 321)",
                    a.DevoracionPoder == 777 && a.DevoracionExp == 123456789L && a.NivelDespertar == 4 && a.OfrendaEsencias == 321,
                    como + " · leídos poder " + a.DevoracionPoder + " · experiencia " + a.DevoracionExp + " · despertar " + a.NivelDespertar
                    + " · esencias " + a.OfrendaEsencias + " · paquete de " + devoracion.Length + " bytes");
            }

            // LA DÁDIVA DE LA CAÍDA: el cliente del portador marca su libro.
            byte[] dadiva = Capturar218(() => EcoRed.OtorgarCaida(p));
            if (dadiva == null) Comprobar218("RED", "la dádiva de la caída llega a su portador", false, "el servidor no envió nada");
            else
            {
                p.GetModPlayer<JugadorDeFragmentos>().CaidaRecibida = false;
                string como = Recibir218(dadiva, 0, NetmodeID.MultiplayerClient);
                Comprobar218("RED", "la dádiva de la caída llega a su portador (la marca del libro recibido)",
                    p.GetModPlayer<JugadorDeFragmentos>().CaidaRecibida, como + " · paquete de " + dadiva.Length + " bytes");
            }

            // EL RESTO DE LOS MENSAJES DEL SERVIDOR: se leen enteros y sin errores.
            Mensaje218("el hambre del grimorio", () => EcoRed.SincronizarHambre(p));
            Mensaje218("el latido de experiencia", () => EcoRed.LatidoDeXp(p, 4321));
            Mensaje218("los niveles de los libros", () => EcoRed.SincronizarLibros(p));
            Mensaje218("la crónica del testigo", () => EcoRed.SincronizarCronica(p));
            Mensaje218("la voz del libro", () => EcoRed.HablarAlPortador(p, "Mods.AethonMod.Eco.Furia.Ira", Color.OrangeRed));

            // 2) LOS MENSAJES DEL CLIENTE AL SERVIDOR, en el papel del servidor
            try
            {
                int hueco = -1;
                for (int i = 0; i < Main.maxItems; i++)
                    if (Main.item[i] == null || !Main.item[i].active) { hueco = i; break; }
                Item plato = new Item();
                plato.SetDefaults(ItemID.StoneBlock);
                plato.stack = 5; plato.prefix = 0; plato.position = p.Center; plato.active = true;
                Main.item[hueco] = plato;
                // el paquete lo escribe EL EMISOR REAL del mod (papel de cliente):
                // así se prueba que lo que él escribe es lo que el servidor lee.
                // (v6.218: la primera sonda lo fabricaba a mano y escribía el tipo
                // de ítem con 2 bytes — ItemID es «short» — y el mod lo escribe con 4.)
                int redVieja = Main.netMode;
                ISocket conexionVieja = Netplay.Connection.Socket;
                byte[] aviso = null;
                try
                {
                    // un cliente envía por SU conexión (Netplay.Connection), no por la
                    // fila de clientes del servidor: ahí hay que poner la captura
                    Main.netMode = NetmodeID.MultiplayerClient;
                    Netplay.Connection.Socket = new SocketCaptura();
                    aviso = Capturar218(() => EcoRed.AvisarTiroDelPortador(0, ItemID.StoneBlock, 5, 0, p.Center.X, p.Center.Y));
                }
                finally { Main.netMode = redVieja; Netplay.Connection.Socket = conexionVieja; }
                string como = Recibir218(aviso ?? new byte[] { EcoRed.MsgTiro }, 0, NetmodeID.Server);
                Comprobar218("RED", "el aviso del plato arrojado llega al servidor y el servidor marca el plato",
                    aviso != null && plato.GetGlobalItem<ArrojadoGlobalItem>().DelJugador, como);
                string pedirLibros = Recibir218(new byte[] { EcoRed.MsgPedirLibros }, 0, NetmodeID.Server);
                Comprobar218("RED", "el pedido de libros (al entrar al mundo) se atiende sin errores", pedirLibros.StartsWith("BIEN"), pedirLibros);
                string carnada = Recibir218(new byte[] { EcoRed.MsgPrepararOleadas, 3 }, 0, NetmodeID.Server);
                Comprobar218("RED", "la carnada preparada (3 oleadas) llega al servidor sin errores", carnada.StartsWith("BIEN"), carnada);
            }
            catch (Exception ex) { Comprobar218("RED", "los mensajes del cliente al servidor", false, ex.GetType().Name + ": " + ex.Message); }

            Netplay.Clients[0].Socket = socketViejo;
        }

        private static void Mensaje218(string nombre, Action enviar)
        {
            byte[] paquete = Capturar218(enviar);
            if (paquete == null) { Comprobar218("RED", nombre + " se envía y se lee entero", false, "el servidor no envió nada"); return; }
            string como = Recibir218(paquete, 0, NetmodeID.MultiplayerClient);
            Comprobar218("RED", nombre + " se envía y se lee entero sin errores", como.StartsWith("BIEN"), como);
        }
    }
}
