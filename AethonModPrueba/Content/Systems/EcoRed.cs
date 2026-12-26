using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// EcoRed — v6.49 — LA VOZ CAMINA EN RED (el paquete MP nivel 2).
    ///
    /// EL DISEÑO DEL USUARIO, tal cual:
    /// · "La voz y el hambre son del portador del grimorio hambriento en
    ///   ese momento" — cada portador siente SOLO la voz y el hambre de
    ///   SU propio grimorio.
    /// · "Solo el portador correcto debe ver los reclamos de su propio
    ///   grimorio" — los paquetes de voz viajan AL CLIENTE DEL PORTADOR
    ///   (ModPacket.Send(whoAmI): nadie más los recibe siquiera).
    /// · "El evento de uno es el evento del mundo… pero los demás solo
    ///   ven al Testigo tomar notas" — los ANUNCIOS del festín (oleadas,
    ///   jefes que llegan) van a TODOS por chat de vanilla
    ///   (ChatHelper.BroadcastChatMessage); las VOCES solo al portador.
    ///
    /// ARQUITECTURA (mínima y autoritativa):
    /// · La AUTORIDAD de la hambre y del reparto de variantes es el
    ///   servidor (en SP: el propio proceso). EcoRed decide por netMode:
    ///   — SP: habla directo en la pantalla del portador (cero red).
    ///   — Server: empaqueta LA CLAVE hjson ya resuelta (variante
    ///     elegida por la autoridad) + color + escala + flags y la manda
    ///   — Client: la lógica local del propio portador (el Libro Celoso,
    ///     las burbujas del Testigo) habla directo — nunca por red.
    /// · El paquete lleva la CLAVE, no el texto: el portador la resuelve
    ///   en SU idioma y la línea ocupa lo mismo con 2 o 20 clientes.
    /// · LA HAMBRE EN RED: el servidor cuenta los momentos (régimen
    ///   autoritativo — el cliente MP ya no cuenta los suyos propios) y
    ///   sincroniza el estado (momentos + ticks) al portador para la
    ///   BARRA PALIDECIDA, el aura de ceniza y los celos del libro.
    /// · EL LATIDO DE XP: el pulso de la barra dorada (SistemaDeHUDDeFragmentos)
    ///   viaja al portador cuando su libro cobra.
    ///
    /// CONTRATO:
    /// - HablarAlPortador(portador, clave, tinte, rugido, escala,
    ///   prioridad): la voz del grimorio de ESE portador.
    /// - HablarVarianteAlPortador(..., claveBase, variantes): el reparto
    ///   sin repetición resuelto POR LA AUTORIDAD (LibreriaDeEcos.ElegirClave).
    /// - SincronizarHambre(portador): el estado del hambre al portador.
    /// - LatidoDeXp(portador, xp): el pulso de la barra dorada.
    /// - AnunciarMundo(clave, color, args): chat de vanilla a TODOS (el
    ///   festín es del mundo).
    /// - AnunciarAlPortador(portador, clave, color, args): chat solo al
    ///   portador (sus logros privados: el derecho a las esencias).
    /// - EnviarPrepararOleadas(oleadas): v6.50.2 — la selección de la
    ///   Carnada (clic derecho) viaja del cliente a la AUTORIDAD (el
    ///   estático por-máquina jamás llegó al server).
    ///
    /// v6.50.2 — BANDWIDTH (auditoría: 3 paquetes por kill):
    /// - MsgLatidoXp LLEVA el estado del libro (slot/nivel/XP de la
    ///   primera copia): un paquete por kill, la barra sigue exacta.
    /// - MsgLibro (la foto completa) SOLO al subir de nivel, en
    ///   OnEnterWorld y en la red de seguridad 600t — nunca por kill.
    /// - MsgHambre SOLO cuando el hambre cambia o en la red de
    ///   seguridad — y además lleva el FESTÍN (fase/oleada/total) para
    ///   el diagnóstico de furia de los clientes (antes siempre
    ///   "inactivo": las fases vivían solo en el server).
    ///
    /// REGLAS DE LA CASA: cero alocaciones en render (esto es lógica de
    /// juego — corre una vez por evento, no por frame); nada de texto
    /// hardcodeado: TODO viaja por clave hjson.
    /// </summary>
    public static class EcoRed
    {
        // === LOS TIPOS DE MENSAJE (continúan la serie de SistemaDeSincronizacionDeFragmentos) ===
        public const byte MsgVoz = 3;      // la voz del libro → SU portador
        // v6.252 — LA VOZ CON TEXTO YA RESUELTO → SU portador: para las
        // líneas que llevan ARGUMENTOS (como el aviso de la llamada del
        // sello, que nombra al jugador que abrió el libro): no hay clave
        // que resolver en el cliente, el texto viaja cerrado.
        public const byte MsgVozTexto = 28;
        public const byte MsgHambre = 4;   // el estado del hambre → SU portador
        public const byte MsgLatidoXp = 5; // el pulso de la barra dorada → SU portador
        // v6.50 — LOS LIBROS CAMINAN (la deuda nº1 de la auditoría MP):
        // la XP la cuenta el SERVIDOR, pero el nivel manda en tooltips,
        // daño y HUD del CLIENTE — sin este paquete la progresión era
        // fantasma en MP (nivel 1 eterno en la pantalla del portador).
        public const byte MsgLibro = 6;     // niveles/XP de los libros visibles → SU portador
        public const byte MsgCronica = 7;   // crónica del Testigo + DerrotaOleada10 → SU portador
        public const byte MsgPedirLibros = 8; // cliente → server: "dame mis libros" (al entrar)
        // v6.50.117 — LA PURGA DEL GÉNESIS: MsgPedirFragmento (9) murió
        // con el Altar Antiguo — el ID queda RETIRADO (no se reusa: los
        // paquetes viejos en tránsito simplemente ya no encuentran
        // receptor). LA CAÍDA no pide fragmentos: el cometa cae solo.
        // v6.50.2 — FIX (la selección de la carnada NO viajaba en MP):
        // OleadasPreparadas era un ESTÁTICO por máquina — el remoto ciclaba
        // SU contador y el server (que corre el clic izquierdo por el uso
        // sincronizado) desataba la furia con SU propio 3. La selección
        // viaja ahora del cliente del portador a la AUTORIDAD y vive en
        // JugadorDeFragmentos.OleadasPreparadasRemoto (toda la sesión).
        public const byte MsgPrepararOleadas = 10; // cliente → server: la Carnada prepara N oleadas
        // v6.50.61 — LA PURGA: MsgPedirResonancia (11) murió con el
        // Testigo — su único llamador era la tienda. El ID queda
        // RETIRADO (no se reusa: los paquetes viejos en tránsito
        // simplemente ya no encuentran receptor).
        // v6.50.74 — EL AMBIENTE DE LA OLEADA (server → TODOS: el festín
        // es del mundo y su cielo también). Un solo byte: ¿hay festín?
        // Con esto cada cliente viste SU cielo sin sondear al server.
        public const byte MsgAmbienteOleada = 12;
        // v6.50.75 — EL RELOJ DE ARENA DEL ESCRIBA (server → TODOS: la hora
        // es del mundo). El server giró Main.dayTime/time por el uso
        // sincronizado y BROADCASTEA el nuevo cielo: {bool día, double
        // tiempo, byte quiénLoGiró} — cada cliente aplica el reloj y siente
        // el giro (aviso + lluvia de tinta) en su propia pantalla.
        public const byte MsgCambiarHorario = 13;
        // v6.50.117 — LA CAÍDA (bidireccional, como la voz): el
        // destinatario del Grimorio Dormido EXTIENDE LA MANO. Cliente →
        // server: el pedido (la AUTORIDAD revalida y entrega el libro —
        // sin drops fantasma). Server → cliente: la DÁDIVA (la marca del
        // .plr + la sensación del pacto). El 9 (Génesis) y el 11
        // (Resonancia) siguen RETIRADOS: nada se renumera.
        public const byte MsgTomarCaida = 14;
        /// <summary>v6.50.128 — EL PODER DEVORADO → SU portador: lo que el
        /// altar le hizo comer (el daño del Eterno se calcula en SU
        /// máquina — el número tiene que llegar).</summary>
        public const byte MsgDevoracion = 16;
        /// <summary>v6.50.129 — LAS ZONAS DE LA BRUMA: la foto del mundo
        /// (los cráteres registrados) → los clientes. La .128 descubría
        /// las zonas ESCANEANDO la tile dorada — la tile murió con el
        /// altar (la bruma es la puerta): ahora la lista CAMINA.</summary>
        // v6.50.126 — LA TINTA DEL COMETA (cliente → server): el uso del
        // ítem de pruebas pide a la AUTORIDAD que dispare el cometa de
        // LA CAÍDA para quien la sostiene (la misma lección de la mano
        // extendida: sin este paquete, el cometa sería un fantasma en
        // MP). Sin respuesta — el cometa mismo ES la respuesta (y el
        // aviso privado viaja por AnunciarAlPortador desde la autoridad).
        public const byte MsgForzarCaida = 15;
        // v6.96 — EL TIRO DEL PORTADOR (cliente → server): el mensaje 13
        // del tML NO viaja con controlThrow — el server JAMÁS simula el
        // tiro remoto por su cuenta, y el mensaje 21 del tiro sale ANTES
        // de que la marca del arrojo exista. Sin este paquete, en MP el
        // Eterno se moriría de hambre otra vez (la marca del plato vive
        // en la AUTORIDAD: la huella + el lugar del tiro).
        public const byte MsgTiro = 17;
        /// <summary>v6.243 — EL ALTAR ACTIVO → TODOS los clientes: las
        /// coordenadas del altar registrado (cada máquina tenía las
        /// suyas y el mapa del cliente marcaba «(ACTIVO)» la copia
        /// equivocada — hallazgo D4). El cliente que entra lo PIDE
        /// con el mismo código (carga vacía: dos -1).</summary>
        public const byte MsgAltarActivo = 19;   // 18 ya es el Tomo de Entrada
        /// <summary>v6.243 — LA PRESENTACIÓN DEL LIBRO (cliente →
        /// server): el cliente abrió el diálogo del dormido por
        /// primera vez; la marca ai[3] vive en la autoridad
        /// (hallazgo D11).</summary>
        public const byte MsgMarcarPresentacion = 20;
        public const byte MsgRelojesDeCaza = 21;     // v6.244 — los relojes del cazador → SU dueño
        // v6.249 — LA LLEGADA DEL DIOS EN MULTIJUGADOR: la Autoridad difunde y las
        // pantallas dibujan. (El 22–25 vive en BolsillosInterior: MsgSalir,
        // MsgEstado, MsgInvocar y MsgEntrar.)
        /// <summary>v6.249 — LA HORA QUE CORRE: el broadcast de la Autoridad mientras
        /// el reloj del mundo avanza a saltos hacia la mañana del día nuevo (la puerta
        /// de multijugador) → TODAS las pantallas ven el tiempo correr de verdad.</summary>
        public const byte MsgCorrerTiempo = 26;
        /// <summary>v6.249 — EL ESTADO DE LA LLEGADA: la fase de la escena del dios
        /// (corriendo / amanecer) → TODAS las pantallas (el sol del centro, el
        /// ambiente). El anfitrión no lo necesita por red: corre la máquina en su
        /// propio proceso.</summary>
        public const byte MsgLlegadaDelDios = 27;
        // (v6.50.130 — LA BRUMA COLOCADA no necesita paquete: la AUTORIDAD
        // la descubre sola con el escaneo periódico de LaCaidaSistema.
        // DescubrirBrumasColocadas — sin hook de colocación en ESTE tML,
        // la colocación SIEMPRE pasa cerca de un jugador.)

        // ================================================================
        //  LA VOZ — al portador correcto y a NADIE más
        // ================================================================

        /// <summary>
        /// LA VOZ DEL GRIMORIO de este portador. La clave llega YA
        /// resuelta (con variante si la había — LibreriaDeEcos.ElegirClave).
        /// En SP habla directo; en MP el servidor empaqueta
        /// (destinatario+clave+color+escala+flags) y SOLO el cliente del
        /// portador la encola en su LibreriaDeEcos. El texto lo resuelve cada
        /// quien con SU hjson.
        /// </summary>
        public static void HablarAlPortador(Player portador, string clave, Color tinte,
            bool rugido = true, float escala = 0.62f, bool prioridad = false)
        {
            try
            {
                if (portador == null || !portador.active || string.IsNullOrEmpty(clave))
                    return;

                switch (Main.netMode)
                {
                    case NetmodeID.MultiplayerClient:
                        // Lógica local del propio portador (celos, burbujas):
                        // su grimorio, su pantalla — sin red.
                        if (portador.whoAmI == Main.myPlayer)
                            LibreriaDeEcos.Hablar(Language.GetTextValue(clave), tinte, rugido, escala, prioridad);
                        return;

                    case NetmodeID.Server:
                        EnviarPaquete(portador, p =>
                        {
                            p.Write(MsgVoz);
                            p.Write((byte)portador.whoAmI);
                            p.Write(clave);
                            p.Write(tinte.R);
                            p.Write(tinte.G);
                            p.Write(tinte.B);
                            p.Write(escala);
                            p.Write((byte)((prioridad ? 1 : 0) | (rugido ? 2 : 0)));
                        });
                        return;

                    default: // SP: el portador ES el jugador local
                        if (portador.whoAmI == Main.myPlayer)
                            LibreriaDeEcos.Hablar(Language.GetTextValue(clave), tinte, rugido, escala, prioridad);
                        return;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.252 — LA VOZ CON TEXTO CERRADO (la carta: «todos los mensajes
        /// que dice el grimorio sellado deben mostrarse con los mensajes
        /// que usa a la mente del jugador, nada de usar el chat»). Igual que
        /// <see cref="HablarAlPortador"/> pero con el texto YA RESUELTO —
        /// para las líneas con argumentos (p. ej. el aviso de la llamada del
        /// sello, que nombra a quien abrió el libro). En SP habla directo;
        /// en MP el servidor empaqueta el TEXTO (no la clave) y sólo el
        /// cliente del portador lo encola en su LibreriaDeEcos.
        /// </summary>
        public static void HablarTextoAlPortador(Player portador, string texto, Color tinte,
            bool rugido = true, float escala = 0.62f, bool prioridad = false)
        {
            try
            {
                if (portador == null || !portador.active || string.IsNullOrEmpty(texto))
                    return;

                switch (Main.netMode)
                {
                    case NetmodeID.MultiplayerClient:
                        if (portador.whoAmI == Main.myPlayer)
                            LibreriaDeEcos.Hablar(texto, tinte, rugido, escala, prioridad);
                        return;

                    case NetmodeID.Server:
                        EnviarPaquete(portador, p =>
                        {
                            p.Write(MsgVozTexto);
                            p.Write((byte)portador.whoAmI);
                            p.Write(texto);
                            p.Write(tinte.R);
                            p.Write(tinte.G);
                            p.Write(tinte.B);
                            p.Write(escala);
                            p.Write((byte)((prioridad ? 1 : 0) | (rugido ? 2 : 0)));
                        });
                        return;

                    default: // SP: el portador ES el jugador local
                        if (portador.whoAmI == Main.myPlayer)
                            LibreriaDeEcos.Hablar(texto, tinte, rugido, escala, prioridad);
                        return;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// EL SUSURRO: el atajo del hambre (escala menuda, sin rugido) —
        /// la voz que solo el portador oye de su propio grimorio.
        /// </summary>
        public static void SusurrarAlPortador(Player portador, string clave, Color tinte,
            bool prioridad = false)
        {
            HablarAlPortador(portador, clave, tinte, rugido: false, escala: 0.52f, prioridad);
        }

        /// <summary>
        /// LA VOZ CON REPARTO: elige la variante POR LA AUTORIDAD
        /// (LibreriaDeEcos.ElegirClave — la memoria anti-repetición vive en el
        /// servidor, así el reparto es el mismo para quien mire) y la
        /// manda ya resuelta. "Matar al Rey Gelatina veinte veces no
        /// puede escuchar siempre la misma línea" — ni en SP ni en MP.
        /// </summary>
        public static void HablarVarianteAlPortador(Player portador, string claveBase,
            int variantes, Color tinte, bool rugido = true, float escala = 0.62f,
            bool prioridad = false)
        {
            string clave = LibreriaDeEcos.ElegirClave(claveBase, variantes);
            HablarAlPortador(portador, clave, tinte, rugido, escala, prioridad);
        }

        // ================================================================
        //  LA HAMBRE — autoridad del servidor, pantalla del portador
        // ================================================================

        /// <summary>
        /// EL ESTADO DEL HAMBRE hacia SU portador: la barra dorada
        /// palidece, la ceniza del aura y los celos del libro leen los
        /// momentos en su propio cliente. La la llama JugadorDeFragmentos cuando
        /// la autoridad cambia algo (momento nuevo, kill que alimenta,
        /// perdón del festín). No-op en SP y en clientes.
        /// </summary>
        public static void SincronizarHambre(Player portador)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return; // SP no necesita red
                if (portador == null || !portador.active) return;
                var sp = portador.GetModPlayer<Players.JugadorDeFragmentos>();
                if (sp == null) return;

                EnviarPaquete(portador, p =>
                {
                    p.Write(MsgHambre);
                    p.Write((byte)portador.whoAmI);
                    p.Write((byte)System.Math.Min(sp.MomentosHambre, 255));
                    p.Write(sp.TicksSinMatar);
                    // v6.50.2 — FIX (furia siempre "inactiva" en clientes
                    // MP): EL FESTÍN CAMINA con el hambre — fase, oleada y
                    // total (3 bytes, simétricos con el case de recepción).
                    // Lo mandan la red de seguridad 600t y cada cambio de
                    // fase del ciclo (GrimorioFuriaSistema).
                    p.Write((byte)GrimorioFuriaSistema.FaseServidor);
                    p.Write((byte)System.Math.Max(0, System.Math.Min(
                        GrimorioFuriaSistema.OleadaServidor, 255)));
                    p.Write((byte)System.Math.Max(0, System.Math.Min(
                        GrimorioFuriaSistema.TotalesServidor, 255)));
                    // v6.50.29 — EL INDICADOR DE OLEADA EN MP: los PUNTOS
                    // y el UMBRAL de la oleada (la barra de progreso del
                    // cliente remoto — FaseMonstruos los refresca cada 60 t
                    // y cada muerte llega con el siguiente latido).
                    p.Write((byte)System.Math.Max(0, System.Math.Min(
                        GrimorioFuriaSistema.PuntosServidor, 255)));
                    p.Write((byte)System.Math.Max(0, System.Math.Min(
                        GrimorioFuriaSistema.RequeridosServidor, 255)));
                    // v6.241 — EL HAMBRE DEL LIBRO CAMINA (1 float, simétrico
                    // con el lector de MsgHambre): el campo guardado del
                    // portador (0..1) que la autoridad hace avanzar — el
                    // cliente lo aplica a su campo y al estático del libro.
                    float hambreLibro = sp.HambreLibro;
                    if (float.IsNaN(hambreLibro)) hambreLibro = 0f;
                    p.Write(System.Math.Max(0f, System.Math.Min(1f, hambreLibro)));
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        // ================================================================
        //  EL LATIDO — el pulso de la barra dorada del portador
        // ================================================================

        /// <summary>
        /// EL PULSO DE XP: la barra dorada del portador late cuando su
        /// libro cobra (en MP el cobro lo hace el servidor — el HUD vive
        /// en el cliente del portador). No-op en SP y en clientes.
        /// v6.50.2 — FIX (bandwidth): EL LATIDO LLEVA EL LIBRO — (slot,
        /// nivel, XP) de la primera copia visible viaja en el MISMO
        /// paquete para que el cliente aplique el estado sin la FOTO
        /// COMPLETA de MsgLibro (esa ya solo viaja al subir de nivel, en
        /// OnEnterWorld y en la red de seguridad 600t — nunca por kill).
        /// Simétrico con el case de recepción.
        /// </summary>
        public static void LatidoDeXp(Player portador, int xp, int slot = -1,
            int nivel = 0, int xpLibro = 0)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                if (portador == null || !portador.active || xp <= 0) return;

                EnviarPaquete(portador, p =>
                {
                    p.Write(MsgLatidoXp);
                    p.Write((byte)portador.whoAmI);
                    p.Write(xp);
                    // v6.50.2 — el estado del libro en el mismo paquete
                    // (slot 255 = "sin libro que aplicar": solo pulsa la
                    // barra — la aplicación la cubre la foto completa).
                    // v6.241 — EL LATIDO ACEPTA TODOS LOS SLOTS: el libro
                    // puede vivir en cualquier ranura 0-57 (antes sólo las
                    // 10 de la barra rápida: fuera de ahí la barra dorada
                    // del portador remoto no se enteraba del cobro).
                    p.Write((byte)(slot >= 0 && slot < 58 ? slot : 255));
                    p.Write(nivel);
                    p.Write(xpLibro);
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        // ================================================================
        //  v6.50 — LOS LIBROS CAMINAN (nivel/XP del portador en MP)
        // ================================================================

        /// <summary>
        /// EL ESTADO DE LOS LIBROS hacia SU portador: la XP la cobra el
        /// SERVIDOR (autoridad), pero el NIVEL manda en el cliente
        /// (ModifyWeaponDamage, tooltips, ShardHUD, NivelLibro). Este
        /// paquete lleva (slot, nivel, XP, banderas) de cada Grimorio
        /// visible del portador — el cliente lo aplica a SUS copias y
        /// celebra la subida (FX locales) solo con el DELTA.
        /// La llama la autoridad tras cada cobro (GlobalNPCDeExperiencia), tras las
        /// esencias (server) y como red de seguridad periódica. No-op en
        /// SP y en clientes.
        /// </summary>
        public static void SincronizarLibros(Player portador)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                if (portador == null || !portador.active) return;

                EnviarPaquete(portador, p =>
                {
                    p.Write(MsgLibro);
                    p.Write((byte)portador.whoAmI);
                    byte libros = 0;
                    // v6.241 — LA FOTO RECORRE TODO EL INVENTARIO (0-57): el
                    // grimorio guardado en la mochila también sube de nivel y
                    // su copia en el cliente del portador debe enterarse.
                    for (int i = 0; i < 58; i++)
                    {
                        Item inv = portador.inventory[i];
                        if (inv != null && !inv.IsAir &&
                            inv.type == ModContent.ItemType<Content.Weapons.GrimorioEterno>())
                            libros++;
                    }
                    p.Write(libros);
                    for (int i = 0; i < 58; i++)
                    {
                        Item inv = portador.inventory[i];
                        if (inv == null || inv.IsAir ||
                            inv.type != ModContent.ItemType<Content.Weapons.GrimorioEterno>())
                            continue;
                        var sl = inv.GetGlobalItem<Globals.FragmentoDeNivel>();
                        p.Write((byte)i);
                        p.Write(sl != null ? sl.Level : 1);
                        p.Write(sl != null ? sl.XP : 0);
                        p.Write((byte)((sl != null && sl.PrimeraCincoEstrellas) ? 1 : 0));
                    }
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.50 — LA CRÓNICA CAMINA: el Testigo lee la crónica y la puerta
        /// de la tienda de esencias (DerrotaOleada10) en la copia del
        /// JUGADOR LOCAL — pero quien las marca es el servidor. Este
        /// paquete lleva la crónica completa hacia SU portador. La llama
        /// GlobalNPCDeExperiencia al marcar jefe devorado y GrimorioFuriaSistema al
        /// cerrar la oleada 10.
        /// v6.50.1 — RESONANCIA TAMBIÉN CAMINA: sin SSC el .plr lo escribe
        /// el CLIENTE — los shards que acreditaba el server (OnKill de los
        /// 5 jefes) morían con la sesión. Viajan aquí y el portador aplica
        /// con merge (nunca degradar).
        /// </summary>
        public static void SincronizarCronica(Player portador)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                if (portador == null || !portador.active) return;
                var sp = portador.GetModPlayer<Players.JugadorDeFragmentos>();
                if (sp == null) return;

                EnviarPaquete(portador, p =>
                {
                    p.Write(MsgCronica);
                    p.Write((byte)portador.whoAmI);
                    p.Write((byte)(sp.DerrotaOleada10 ? 1 : 0));
                    p.Write((byte)System.Math.Min(sp.CronicaJefes.Count, 255));
                    for (int i = 0; i < sp.CronicaJefes.Count && i < 255; i++)
                        p.Write((ushort)sp.CronicaJefes[i]);
                    p.Write(sp.CronicaNarrada);
                    p.Write(sp.ResonanceShards);
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        // ================================================================
        //  LOS ANUNCIOS — el festín es del MUNDO (vanilla chat)
        // ================================================================

        /// <summary>
        /// EL ANUNCIO PÚBLICO: chat de vanilla a TODOS los jugadores
        /// (oleadas, jefes que llegan, el Juicio). En SP es Main.NewText
        /// local; en MP el servidor difunde con ChatHelper (la
        /// localización la resuelve cada cliente — NetworkText.FromKey
        /// viaja por CLAVE, no por texto).
        /// </summary>
        public static void AnunciarMundo(string clave, Color color, params object[] args)
        {
            try
            {
                if (Main.netMode == NetmodeID.Server)
                {
                    Terraria.Chat.ChatHelper.BroadcastChatMessage(
                        NetworkText.FromKey(clave, args), color);
                }
                else if (Main.netMode != NetmodeID.MultiplayerClient && !Main.dedServ)
                {
                    // v6.243 — EL CHAT PUEDE FALTAR aunque el modo
                    // diga que no: un servidor dedicado fingiendo un
                    // jugador local (lo hace el arnés para probar los
                    // ítems) deja el chat sin contenedores y
                    // Main.NewText revienta. Sin chat no hay aviso —
                    // y eso no es un fallo del juego.
                    try { Main.NewText(Language.GetTextValue(clave, args), color); }
                    catch (System.NullReferenceException) { }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.50.128 — EL PODER DEVORADO → SU portador: lo que el ALTAR DE
        /// LA CAÍDA le hizo comer (esencias corruptas tragadas por el
        /// Eterno). El número manda en el CLIENTE (ModifyWeaponDamage y el
        /// techo de ojos lo leen allá) — este paquete lo lleva. Lo llaman
        /// la foto de entrada (MsgPedirLibros) y el propio trago del altar
        /// (JugadorDeFragmentos.SyncAhoraDevoracion).
        /// v6.50.129 — EL FESTÍN COMPLETO CAMINA: EXP + los 5 stats por
        /// clase + las 6 almas únicas (mismo cauce, mismo paquete — la
        /// máquina del portador calcula el daño del Eterno: TODOS los
        /// números tienen que llegar).
        /// </summary>
        public static void SincronizarDevoracion(Player portador)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                if (portador == null || !portador.active) return;

                // v6.51.6 — LOS NÚMEROS SON DEL LIBRO (la letra: el
                // despertar y las estadísticas son exclusivas de cada
                // grimorio): se leen del ETERNO ACTIVO del portador (en
                // la mano primero; si no, el primero del inventario).
                var alma = global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem
                    .De(global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem.Activo(portador));
                if (alma == null) return;

                EnviarPaquete(portador, p =>
                {
                    p.Write(MsgDevoracion);
                    p.Write((byte)portador.whoAmI);   // v6.218 — el destinatario (el lector lo lee siempre)
                    p.Write(alma.DevoracionPoder);
                    p.Write(alma.DevoracionExp);
                    p.Write(alma.DevoracionFuerza);
                    p.Write(alma.DevoracionPrisa);
                    p.Write(alma.DevoracionMirada);
                    p.Write(alma.DevoracionCorona);
                    p.Write(alma.DevoracionMordida);
                    p.Write(alma.AlmaIgnea);
                    p.Write(alma.AlmaSalvaje);
                    p.Write(alma.AlmaVampira);
                    p.Write(alma.CorazonEstelar);
                    p.Write(alma.AlmaVeloz);
                    p.Write(alma.PunoTitan);
                    // v6.51.0 — EL NIVEL DE DESPERTAR también (el daño y
                    // los tooltips del portador lo leen en su máquina).
                    p.Write(alma.NivelDespertar);
                    // v6.51.11 — LA MESA DEL DESPERTAR + EL FESTÍN DEL
                    //     PORTADOR: los contadores parciales de la
                    //     ofrenda (la lista del despertar los lee VIVA)
                    //     y las esencias que EL JUGADOR se comió (su
                    //     daño: +0,1 % por esencia, tope +100 %).
                    p.Write(alma.OfrendaEsencias);
                    p.Write(alma.OfrendaMonedas);
                    p.Write(alma.OfrendaMineral);
                    p.Write(alma.OfrendaArma);
                    p.Write(portador.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorDeFragmentos>().EsenciasConsumidas);
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// EL ANUNCIO PRIVADO: chat de vanilla SOLO al portador (el
        /// derecho a las esencias, los avisos de su propio festín).
        /// </summary>
        public static void AnunciarAlPortador(Player portador, string clave, Color color,
            params object[] args)
        {
            try
            {
                if (portador == null || !portador.active) return;
                if (Main.netMode == NetmodeID.Server)
                {
                    // v6.244 — SIN CONEXIÓN NO HAY A QUIÉN AVISAR: una ranura
                    // que acaba de irse (o un proceso sin cabeza, sin
                    // clientes) no tiene enchufe, y el motor soltaba una
                    // excepción silenciosa al intentar entregarle el aviso.
                    // El anfitrión (su ranura ES «mi jugador») no pasa por
                    // aquí: el motor le muestra el aviso en su propia pantalla.
                    int quien = portador.whoAmI;
                    if (quien < 0 || quien >= Terraria.Netplay.Clients.Length) return;
                    if (quien != Main.myPlayer && !Terraria.Netplay.Clients[quien].IsConnected()) return;
                    Terraria.Chat.ChatHelper.SendChatMessageToClient(
                        NetworkText.FromKey(clave, args), color, quien);
                }
                else if (Main.netMode != NetmodeID.MultiplayerClient && !Main.dedServ &&
                         portador.whoAmI == Main.myPlayer)
                {
                    // v6.243 — EL CHAT PUEDE FALTAR aunque el modo
                    // diga que no (ver el anuncio público): sin chat
                    // no hay aviso — y eso no es un fallo del juego.
                    try { Main.NewText(Language.GetTextValue(clave, args), color); }
                    catch (System.NullReferenceException) { }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        // ================================================================
        //  LA RECEPCIÓN (solo clientes) — cada quien su propia voz
        // ================================================================

        /// <summary>
        /// Procesa un paquete de EcoRed recibido en un CLIENTE. La regla
        /// de oro: si el destinatario no soy YO, el paquete se descarta
        /// en silencio — "solo el portador correcto ve los reclamos de
        /// su propio grimorio" (el Send(whoAmI) ya lo limita de red;
        /// este filtro es la doble puerta).
        /// v6.50: también procesa el PEDIDO del cliente (MsgPedirLibros,
        /// recibido en el SERVER al entrar al mundo) y aplica los libros
        /// (MsgLibro) y la crónica (MsgCronica) en el cliente dueño.
        /// </summary>
        public static void Recibir(BinaryReader reader, int quienEnvia = -1)
        {
            try
            {
                byte tipo = reader.ReadByte();

                // v6.50.74 — EL AMBIENTE DE LA OLEADA: el BROADCAST del
                // servidor (llega a TODOS los clientes — sin doble puerta:
                // el festín es del mundo y el cielo se viste igual para
                // todos). El host no lo necesita por red (mismo proceso:
                // lee GrimorioFuriaSistema.Activo directo).
                if (tipo == MsgAmbienteOleada)
                {
                    bool festinActivo = reader.ReadBoolean();
                    // v6.241 — EL CIELO DEL FESTÍN LO DECIDE EL SERVIDOR: este
                    // paquete es un broadcast suyo; si llega a un proceso que
                    // NO es cliente (nadie puede activarle el festín por red),
                    // se lee la carga y se descarta.
                    if (Main.netMode != NetmodeID.MultiplayerClient) return;
                    AmbienteOleadaSistema.Recibir(festinActivo);
                    return;
                }

                // v6.249 — LA HORA QUE CORRE (la puerta del dios en multijugador):
                // el broadcast de la Autoridad con el reloj del mundo mientras corre
                // hacia la mañana del día nuevo — TODAS las pantallas aplican la hora
                // (día/noche, la luna madura, la sangre se lava) y ven el cielo
                // barriéndose. En cualquier proceso que no sea cliente se lee la
                // carga y se descarta (la hora del mundo solo la toca la Autoridad).
                if (tipo == MsgCorrerTiempo)
                {
                    bool dia = reader.ReadBoolean();
                    double tiempo = reader.ReadDouble();
                    byte faseLuna = reader.ReadByte();
                    bool lunaDeSangre = reader.ReadBoolean();
                    bool eclipse = reader.ReadBoolean();
                    if (Main.netMode != NetmodeID.MultiplayerClient) return;
                    Main.dayTime = dia;
                    Main.time = tiempo;
                    Main.moonPhase = faseLuna;
                    Main.bloodMoon = lunaDeSangre;
                    Main.eclipse = eclipse;
                    return;
                }

                // v6.249 — EL ESTADO DE LA LLEGADA DEL DIOS: el broadcast de la
                // Autoridad con la fase de la escena — los clientes remotos dibujan
                // el sol del centro y visten el ambiente. (El anfitrión corre la
                // máquina en su propio proceso: no lo necesita por red.)
                if (tipo == MsgLlegadaDelDios)
                {
                    bool activa = reader.ReadBoolean();
                    byte fase = reader.ReadByte();
                    if (Main.netMode != NetmodeID.MultiplayerClient) return;
                    LlegadaDelDiosSistema.Recibir(activa, fase);
                    return;
                }

                // v6.50.75 — EL GIRO DEL RELOJ: el broadcast del server
                // con el cielo nuevo (llega a TODOS los clientes — la hora
                // es del mundo). Cada quien aplica Main.dayTime/time y
                // siente el giro: aviso del escriba + lluvia de tinta
                // alrededor de quien giró el reloj. (El HOST no lo recibe
                // por red: su mismo proceso ya giró y lo cantó en UseItem.)
                if (tipo == MsgCambiarHorario)
                {
                    bool dia = reader.ReadBoolean();
                    double tiempo = reader.ReadDouble();
                    byte quien = reader.ReadByte();
                    // v6.241 — EL RELOJ DEL MUNDO SOLO LO GIRA EL SERVIDOR: el
                    // paquete es un broadcast suyo; en cualquier otro proceso
                    // se lee la carga y se descarta (ningún cliente puede
                    // fijar la hora del mundo ajeno).
                    if (Main.netMode != NetmodeID.MultiplayerClient) return;
                    Main.dayTime = dia;
                    Main.time = tiempo;
                    Content.Items.RelojDeArenaDelEscriba.GiroLocal(dia, quien);
                    return;
                }

                // v6.243 — EL ALTAR ACTIVO CAMINA (hallazgo D4): el
                // broadcast del server con las coordenadas del altar
                // registrado — llega a TODOS los clientes (el host no lo
                // necesita por red: su mismo proceso es la autoridad que
                // lo envió). Llega también como PEDIDO vacío del cliente
                // que acaba de entrar: la autoridad le contesta a ÉL.
                if (tipo == MsgAltarActivo)
                {
                    short x = reader.ReadInt16();
                    short y = reader.ReadInt16();
                    if (Main.netMode == NetmodeID.Server)
                    {
                        EnviarAltarActivo(quienEnvia);
                        return;
                    }
                    if (Main.netMode != NetmodeID.MultiplayerClient) return;
                    AltarUnicoSistema.RecibirAltarActivo(x, y);
                    return;
                }

                // v6.244 — LOS RELOJES DE LA CAZA (servidor → SU dueño): la
                // autoridad pagó una muerte de jefe y manda al dueño sus
                // cuatro relojes (Señor de la Luna, Emperatriz, Aethon y
                // Aethon Sellado). Llega solo al jugador al que va: quien
                // no es el destinatario lee la carga y la descarta. El host
                // no lo necesita (su copia ES la del servidor).
                if (tipo == MsgRelojesDeCaza)
                {
                    byte quien = reader.ReadByte();
                    int moonLord = reader.ReadInt32();
                    int emperatriz = reader.ReadInt32();
                    int aethon = reader.ReadInt32();
                    int aethonSellado = reader.ReadInt32();
                    if (Main.netMode != NetmodeID.MultiplayerClient) return;
                    if (quien != Main.myPlayer) return;
                    Player dueno = Main.LocalPlayer;
                    if (dueno == null || !dueno.active) return;
                    dueno.GetModPlayer<Players.JugadorCazaJefes>()?.CopiarRelojes(
                        moonLord, emperatriz, aethon, aethonSellado);
                    return;
                }

                // v6.243 — LA PRESENTACIÓN DEL LIBRO (hallazgo D11, solo
                // server): el cliente abrió el diálogo del dormido por
                // primera vez. La marca ai[3] la fija la autoridad y su
                // SyncNPC la reparte — sin esto, la réplica local se
                // borraba en la siguiente sincronización y el libro se
                // presentaba dos veces.
                if (Main.netMode == NetmodeID.Server && tipo == MsgMarcarPresentacion)
                {
                    short libro = reader.ReadInt16();
                    if (libro >= 0 && libro < Main.maxNPCs)
                    {
                        NPC n = Main.npc[libro];
                        if (n != null && n.active &&
                            n.type == ModContent.NPCType<Content.NPCs.GrimorioDormido>())
                        {
                            n.ai[3] = 1f;
                            n.netUpdate = true;
                        }
                    }
                    return;
                }

                // v6.96 — EL TIRO DEL PORTADOR (solo server): el cliente
                // marcó el plato que su portador arrojó — la AUTORIDAD
                // busca el gemelo (huella + lugar) y lo marca en SU
                // mundo. Sin doble puerta: el que come es el server.
                if (Main.netMode == NetmodeID.Server && tipo == MsgTiro)
                {
                    int quienTiro = reader.ReadByte();
                    int tipoPlato = reader.ReadInt32();
                    int pilaPlato = reader.ReadInt32();
                    int prefijoPlato = reader.ReadInt32();
                    float xPlato = reader.ReadSingle();
                    float yPlato = reader.ReadSingle();
                    // v6.241 — EL TIRO ES DE QUIEN LO ENVÍA: manda la
                    // identificación del paquete, no el byte interior (un
                    // cliente no puede marcar platos a nombre de otro
                    // jugador). Remitente inválido o distinto: se lee todo
                    // y se descarta.
                    if (quienEnvia < 0 || quienEnvia >= Main.maxPlayers ||
                        quienTiro != quienEnvia)
                        return;
                    global::AethonModPrueba.Content.Globals.ArrojadoGlobalItem
                        .MarcarPorRed(quienEnvia, tipoPlato, pilaPlato,
                            prefijoPlato, xPlato, yPlato);
                    return;
                }

                // EL PEDIDO DE ENTRADA: el cliente recién llegado pide sus
                // libros — el server contesta con la foto completa.
                // v6.50.2 — también el pedido de la CARNADA (la selección
                // del clic derecho viaja a la autoridad).
                if (Main.netMode == NetmodeID.Server &&
                    (tipo == MsgPedirLibros || tipo == MsgPrepararOleadas ||
                     tipo == MsgTomarCaida || tipo == MsgForzarCaida))
                {
                    Player solicitante = quienEnvia >= 0 && quienEnvia < Main.player.Length
                        ? Main.player[quienEnvia] : null;
                    if (solicitante != null && solicitante.active)
                    {
                        if (tipo == MsgPedirLibros)
                        {
                            SincronizarLibros(solicitante);
                            SincronizarCronica(solicitante);
                            SincronizarHambre(solicitante);
                            // v6.50.128 — EL PODER DEVORADO también llega
                            // con la foto de entrada (el altar come aunque
                            // el portador esté desconectado).
                            SincronizarDevoracion(solicitante);
                        }
                        else if (tipo == MsgTomarCaida)
                        {
                            // v6.50.117 — LA MANO EXTENDIDA: el destinatario
                            // clicó «Extender la mano» en la ventana del
                            // Grimorio Dormido — el libro, el ítem y la marca
                            // nacen de LA AUTORIDAD (LaCaidaSistema valida,
                            // entrega y devuelve la dádiva).
                            LaCaidaSistema.AtenderManoExtendida(solicitante);
                        }
                        else if (tipo == MsgForzarCaida)
                        {
                            // v6.50.126 — LA TINTA DEL COMETA: el ítem de
                            // pruebas pide el cielo — la AUTORIDAD decide
                            // (dispara / ya espera un libro / cometa en
                            // vuelo) y el aviso viaja solo al portador.
                            // v6.241 — LA TINTA SE EXIGE EN LA AUTORIDAD: el
                            // pedido sólo se atiende si el remitente LLEVA
                            // la Tinta del Cometa en su inventario (slots
                            // 0-57) — sin el ítem no se dispara el cometa
                            // por red.
                            bool llevaTinta = false;
                            int tipoTinta = ModContent.ItemType<Content.Items.Llamados.TintaDelCometa>();
                            for (int i = 0; i < 58; i++)
                            {
                                Item inv = solicitante.inventory[i];
                                if (inv != null && !inv.IsAir && inv.type == tipoTinta)
                                {
                                    llevaTinta = true;
                                    break;
                                }
                            }
                            if (llevaTinta)
                                Content.Items.Llamados.TintaDelCometa.AtenderPedido(solicitante);
                        }
                        else
                        {
                            // v6.50.2 — LA SELECCIÓN DE LA CARNADA CAMINA: el
                            // clic derecho cicla un estático LOCAL — este
                            // paquete lo deja en la réplica del server para
                            // que SU UseItem (el uso sincronizado) lea el
                            // valor que el REMOTO preparó. Vive en el
                            // JugadorDeFragmentos (sesión completa, sin persistir).
                            // v6.50.117 — LA PURGA DEL GÉNESIS: la rama del
                            // Altar (el spawn del fragmento del server) murió
                            // con el altar — solo queda la carnada.
                            byte oleadas = reader.ReadByte();
                            var spc = solicitante.GetModPlayer<Players.JugadorDeFragmentos>();
                            if (spc != null && oleadas >= 1 && oleadas <= 11)
                                spc.OleadasPreparadasRemoto = oleadas;
                        }
                    }
                    return;
                }

                byte destinatario = reader.ReadByte();

                // LA DOBLE PUERTA: la voz de OTRO grimorio no me llega.
                // v6.50.1 — el HOST (listen server: netMode Server con
                // pantalla propia) también es destinatario legítimo: sus
                // paquetes viajan por la entrega local de EnviarPaquete.
                // En dedicado el jugador 0 es REMOTO: Main.dedServ lo
                // distingue.
                bool soyYo = Main.netMode == NetmodeID.MultiplayerClient ||
                             (Main.netMode == NetmodeID.Server && !Main.dedServ);
                if (!soyYo || destinatario != Main.myPlayer)
                    return;

                switch (tipo)
                {
                    case MsgVoz:
                    {
                        string clave = reader.ReadString();
                        byte r = reader.ReadByte(), g = reader.ReadByte(), b = reader.ReadByte();
                        float escala = reader.ReadSingle();
                        byte flags = reader.ReadByte();
                        LibreriaDeEcos.Hablar(Language.GetTextValue(clave),
                            new Color(r, g, b), (flags & 2) != 0,
                            escala, (flags & 1) != 0);
                        break;
                    }

                    case MsgVozTexto:   // v6.252 — la voz con el texto ya resuelto (líneas con argumentos)
                    {
                        string texto = reader.ReadString();
                        byte r = reader.ReadByte(), g = reader.ReadByte(), b = reader.ReadByte();
                        float escala = reader.ReadSingle();
                        byte flags = reader.ReadByte();
                        LibreriaDeEcos.Hablar(texto,
                            new Color(r, g, b), (flags & 2) != 0,
                            escala, (flags & 1) != 0);
                        break;
                    }

                    case MsgHambre:
                    {
                        byte momentos = reader.ReadByte();
                        int ticks = reader.ReadInt32();
                        // v6.50.2 — EL FESTÍN CAMINA (3 bytes simétricos con
                        // el writer de SincronizarHambre): llenan los
                        // estáticos públicos que GrimorioFuriaSistema.
                        // Diagnostico lee en clientes MP (antes la furia
                        // aparecía siempre "inactiva": las fases vivían
                        // solo en la máquina del server).
                        GrimorioFuriaSistema.FaseCliente = reader.ReadByte();
                        GrimorioFuriaSistema.OleadaCliente = reader.ReadByte();
                        GrimorioFuriaSistema.TotalesCliente = reader.ReadByte();
                        // v6.50.29 — EL INDICADOR EN MP (2 bytes simétricos
                        // con el writer de SincronizarHambre): los puntos y
                        // el umbral de la oleada — la barra del indicador.
                        GrimorioFuriaSistema.PuntosCliente = reader.ReadByte();
                        GrimorioFuriaSistema.RequeridosCliente = reader.ReadByte();
                        // v6.241 — EL HAMBRE DEL LIBRO TAMBIÉN CAMINA (1 float,
                        // simétrico con el writer de SincronizarHambre): el
                        // campo guardado del portador (0..1). El cliente lo
                        // adopta en su campo (lo guarda su .plr) y en el
                        // estático del libro (la barra, el aura y los celos
                        // lo leen allá).
                        float hambreLibro = reader.ReadSingle();
                        if (float.IsNaN(hambreLibro)) hambreLibro = 0f;
                        hambreLibro = System.Math.Max(0f, System.Math.Min(1f, hambreLibro));
                        var sp = Main.LocalPlayer?.GetModPlayer<Players.JugadorDeFragmentos>();
                        if (sp != null)
                        {
                            sp.MomentosHambre = momentos;
                            sp.TicksSinMatar = ticks;
                            sp.HambreLibro = hambreLibro;
                        }
                        global::AethonModPrueba.Content.Weapons.GrimorioEterno.EstadoEterno.Hambre = hambreLibro;
                        break;
                    }

                    case MsgLatidoXp:
                    {
                        int xp = reader.ReadInt32();
                        // v6.50.2 — EL LIBRO EN EL LATIDO (simétrico con el
                        // writer de LatidoDeXp): el cliente aplica el estado
                        // de la primera copia Y pulsa la barra — sin la foto
                        // completa (MsgLibro ya solo viaja al subir nivel /
                        // entrar / red de seguridad).
                        byte slot = reader.ReadByte();
                        int nivel = reader.ReadInt32();
                        int xpLibro = reader.ReadInt32();
                        if (xp > 0) SistemaDeHUDDeFragmentos.MarcarGanancia(xp);
                        // v6.241 — acepta cualquier slot 0-57 (simétrico con el
                        // writer); 255 = sin libro: solo el pulso.
                        if (slot < 58)
                        {
                            var yo = Main.LocalPlayer;
                            if (yo != null)
                            {
                                Item inv = yo.inventory[slot];
                                if (inv != null && !inv.IsAir &&
                                    inv.type == ModContent.ItemType<Content.Weapons.GrimorioEterno>())
                                {
                                    var sl = inv.GetGlobalItem<Globals.FragmentoDeNivel>();
                                    if (sl != null)
                                    {
                                        // MERGE (el contrato de MsgLibro):
                                        // jamás degradar. El latido solo
                                        // llega cuando NO subió nivel (la
                                        // subida dispara la foto completa):
                                        // a nivel igual gana la XP más rica;
                                        // a nivel mayor se asigna en
                                        // silencio — la fiesta la celebra
                                        // MsgLibro con su delta (una sola).
                                        if (nivel > sl.Level)
                                        {
                                            sl.Level = System.Math.Max(1, nivel);
                                            sl.XP = System.Math.Max(0, xpLibro);
                                        }
                                        else if (nivel == sl.Level)
                                            sl.XP = System.Math.Max(sl.XP, System.Math.Max(0, xpLibro));
                                    }
                                }
                            }
                        }
                        break;
                    }

                    case MsgLibro:
                    {
                        // LOS LIBROS DEL PORTADOR: aplicar (slot, nivel, XP,
                        // bandera) a las copias LOCALES — la subida se
                        // celebra solo con el DELTA (el servidor ya contó
                        // la XP; el cliente ya no desincroniza).
                        byte libros = reader.ReadByte();
                        var yo = Main.LocalPlayer;
                        if (yo == null) break;
                        for (int k = 0; k < libros; k++)
                        {
                            byte slot = reader.ReadByte();
                            int nivel = reader.ReadInt32();
                            int xp = reader.ReadInt32();
                            bool primera5 = reader.ReadByte() != 0;
                            if (slot >= 58) continue; // v6.241 — toda la mochila (0-57)
                            Item inv = yo.inventory[slot];
                            if (inv == null || inv.IsAir ||
                                inv.type != ModContent.ItemType<Content.Weapons.GrimorioEterno>())
                                continue;
                            var sl = inv.GetGlobalItem<Globals.FragmentoDeNivel>();
                            if (sl == null) continue;
                            // v6.50.1 — FIX (integridad de progresión): aplicar
                            // con MERGE, jamás degradar. Sin SSC la copia del
                            // server puede llegar “fresca” (nivel 1) antes de
                            // que ItemIO traiga los datos del libro — el
                            // overwrite incondicional borraba progresión real
                            // del .plr en cada reconexión. El NetSend/NetReceive
                            // de FragmentoDeNivel alimenta al server con los
                            // datos reales; este guard cubre la ventana previa
                            // y cualquier deriva.
                            if (nivel < sl.Level)
                            {
                                sl.PrimeraCincoEstrellas |= primera5;
                                continue;
                            }
                            int delta = nivel - sl.Level;
                            // v6.50.2 — FIX (XP degradada a nivel igual): el
                            // overwrite incondicional pisaba la XP local (más
                            // rica) cuando el nivel coincidía — la misma
                            // ventana pre-ItemIO que el guard del nivel cubre.
                            // A nivel igual: máximo. A nivel mayor: la del
                            // server (es la autoridad que acaba de contar).
                            bool mismoNivel = nivel == sl.Level;
                            sl.Level = System.Math.Max(1, nivel);
                            sl.XP = mismoNivel
                                ? System.Math.Max(sl.XP, System.Math.Max(0, xp))
                                : System.Math.Max(0, xp);
                            sl.PrimeraCincoEstrellas |= primera5;
                            if (delta > 0)
                                sl.CelebrarSubida(inv, delta);
                        }
                        break;
                    }

                    // v6.50.128 — EL PODER DEVORADO: el altar alimentó a
                    // ESTE portador (la foto de entrada o el trago recién
                    // servido) — su copia local manda para el daño y los
                    // ojos del Eterno. v6.50.129 — EL FESTÍN ENTERO: EXP +
                    // stats por clase + las almas únicas (el mismo paquete,
                    // más gordo: ambas puntas corren la misma versión).
                    case MsgDevoracion:
                    {
                        int poder = reader.ReadInt32();
                        long exp = reader.ReadInt64();
                        int fuerza = reader.ReadInt32();
                        int prisa = reader.ReadInt32();
                        int mirada = reader.ReadInt32();
                        int corona = reader.ReadInt32();
                        int mordida = reader.ReadInt32();
                        int almaIgnea = reader.ReadInt32();
                        int almaSalvaje = reader.ReadInt32();
                        int almaVampira = reader.ReadInt32();
                        int corazonEstelar = reader.ReadInt32();
                        int almaVeloz = reader.ReadInt32();
                        int punoTitan = reader.ReadInt32();
                        int nivelDespertar = reader.ReadInt32();
                        // v6.51.11 — LA MESA + EL FESTÍN DEL PORTADOR.
                        int ofrendaEsencias = reader.ReadInt32();
                        long ofrendaMonedas = reader.ReadInt64();
                        int ofrendaMineral = reader.ReadInt32();
                        bool ofrendaArma = reader.ReadBoolean();
                        int esenciasComidas = reader.ReadInt32();
                        // v6.51.6 — LOS NÚMEROS SE ESCRIBEN EN EL LIBRO
                        // ACTIVO del jugador local (el despertar y las
                        // estadísticas son del ITEM, no del jugador).
                        var almaR = global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem
                            .De(global::AethonModPrueba.Content.Globals.AlmaEternoGlobalItem
                                .Activo(Main.LocalPlayer));
                        if (almaR != null && poder >= 0)
                        {
                            almaR.DevoracionPoder = poder;
                            almaR.DevoracionExp = System.Math.Max(0L, exp);
                            almaR.DevoracionFuerza = System.Math.Max(0, fuerza);
                            almaR.DevoracionPrisa = System.Math.Max(0, prisa);
                            almaR.DevoracionMirada = System.Math.Max(0, mirada);
                            almaR.DevoracionCorona = System.Math.Max(0, corona);
                            almaR.DevoracionMordida = System.Math.Max(0, mordida);
                            almaR.AlmaIgnea = System.Math.Max(0, almaIgnea);
                            almaR.AlmaSalvaje = System.Math.Max(0, almaSalvaje);
                            almaR.AlmaVampira = System.Math.Max(0, almaVampira);
                            almaR.CorazonEstelar = System.Math.Max(0, corazonEstelar);
                            almaR.AlmaVeloz = System.Math.Max(0, almaVeloz);
                            almaR.PunoTitan = System.Math.Max(0, punoTitan);
                            almaR.NivelDespertar = System.Math.Clamp(nivelDespertar, 0,
                                Content.Systems.DespertarGrimorio.NivelMax);
                            // v6.51.11 — LA MESA DEL DESPERTAR (contadores
                            // parciales del peldaño vivo) + EL FESTÍN DEL
                            // PORTADOR (sus esencias comidas — su daño).
                            almaR.OfrendaEsencias = System.Math.Max(0, ofrendaEsencias);
                            almaR.OfrendaMonedas = System.Math.Max(0L, ofrendaMonedas);
                            almaR.OfrendaMineral = System.Math.Max(0, ofrendaMineral);
                            almaR.OfrendaArma = ofrendaArma;
                            var spLocal = Main.LocalPlayer.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorDeFragmentos>();
                            if (spLocal != null)
                                spLocal.EsenciasConsumidas = System.Math.Max(0, esenciasComidas);
                        }
                        break;
                    }

                    case MsgCronica:
                    {
                        byte derrota10 = reader.ReadByte();
                        byte total = reader.ReadByte();
                        var sp = Main.LocalPlayer?.GetModPlayer<Players.JugadorDeFragmentos>();
                        if (sp == null) break;
                        // v6.50.1 — FIX: MERGE, nunca wipe. La copia del
                        // server nace vacía cada sesión (sin SSC el .plr
                        // vive en el cliente): Clear() + overwrite borraba
                        // la crónica real y el derecho a las esencias de
                        // la copia persistente. Con el NetSend/NetReceive
                        // de FragmentoDeNivel + este merge, la crónica que
                        // manda es la MÁS RICA de las dos.
                        sp.DerrotaOleada10 |= derrota10 != 0;
                        if (total > 0)
                        {
                            // v6.50.2 — FIX (wipe disfrazado de merge): el
                            // Clear() destraba la unión — el Contains del
                            // bucle ya la hace (add si falta). Con Clear la
                            // crónica histórica del .plr se reemplazaba por
                            // la copia fresca del server y el Testigo callaba
                            // para siempre; SIN Clear la lista resultante es
                            // la MÁS RICA de las dos (la unión real).
                            for (int k = 0; k < total; k++)
                            {
                                int tipoJefe = reader.ReadUInt16();
                                if (!sp.CronicaJefes.Contains(tipoJefe))
                                    sp.CronicaJefes.Add(tipoJefe);
                            }
                        }
                        // total == 0: el cauce sigue alineado (0 ushorts) y
                        // la crónica local se conserva — nada que limpiar.
                        sp.CronicaNarrada = System.Math.Max(sp.CronicaNarrada, reader.ReadInt32());
                        // v6.50.1 — LA RESONANCIA CAMINA: acreditada por el
                        // server (OnKill), persistida por el cliente —
                        // merge máximo para que ningún lado la pierda.
                        sp.ResonanceShards = System.Math.Max(sp.ResonanceShards, reader.ReadInt32());
                        break;
                    }

                    case MsgTomarCaida:
                    {
                        // v6.50.117 — LA DÁDIVA LLEGÓ: la autoridad entregó
                        // el Grimorio del Eterno de LA CAÍDA — la marca local
                        // (persiste en el .plr del portador) + la sensación
                        // del pacto (sonido + bruma violeta).
                        // v6.218 — el destinatario ya lo leyó la doble puerta: el
                        // paquete trae tipo + destinatario y nada más.
                        LaCaidaSistema.RecibirDadiva();
                        break;
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        // ================================================================
        //  EL PEDIDO DE ENTRADA — el cliente pide sus libros al conectar
        // ================================================================

        /// <summary>
        /// v6.50 — LA FOTO DE ENTRADA: el cliente que entra al mundo pide
        /// el estado de SUS libros (nivel/XP/crónica/hambre) — vanilla
        /// sincroniza el inventario, pero NO los datos de GlobalItem. Se
        /// llama desde JugadorDeFragmentos.OnEnterWorld (solo cliente MP).
        /// </summary>
        public static void PedirMisLibros()
        {
            try
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgPedirLibros);
                p.Send();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.50.2 — LA CARNADA PREPARA: el clic derecho del ítem cicla un
        /// contador LOCAL (la UI del clic solo corre en el cliente que
        /// clica) — este paquete lleva la selección NUEVA a la AUTORIDAD
        /// para que el clic izquierdo (el uso SINCRONIZADO que corre el
        /// server) lea el número que el portador preparó y no el estático
        /// por defecto de la máquina del server. Llamado desde
        /// CarnadaDelGrimorio.UseItem (cliente MP).
        /// </summary>
        public static void EnviarPrepararOleadas(int oleadas)
        {
            try
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgPrepararOleadas);
                p.Write((byte)System.Math.Max(1, System.Math.Min(oleadas, 11)));
                p.Send();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.50.117 — LA MANO SE EXTIENDE (cliente → server): el
        /// destinatario clicó «Extender la mano» en la ventana del
        /// Grimorio Dormido. El clic del botón de diálogo corre SOLO en
        /// el cliente — sin este paquete, el libro sería un drop fantasma
        /// en MP (la misma lección del Altar, auditoría nº5). Llamado
        /// desde GrimorioDormido.OnChatButtonClicked (cliente MP).
        /// </summary>
        public static void PedirTomarCaida()
        {
            try
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgTomarCaida);
                p.Send();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.243 — EL ALTAR ACTIVO VIAJA (server → clientes): la
        /// autoridad le cuenta a TODAS las pantallas qué altar está
        /// registrado. Se llama al Registrar/promover el altar; con
        /// aQuien se contesta SOLO al cliente que lo acaba de pedir.
        /// </summary>
        public static void EnviarAltarActivo(int aQuien = -1)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                if (AltarUnicoSistema.ActivoX < -32000) return;
                // v6.249 — SIN CABLE NO HAY PAQUETE (el destinatario suelto puede ser un
                // jugador sin conexión: el mismo guardia de EnviarPaquete).
                if (aQuien >= 0 && !ClienteConectado(aQuien)) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgAltarActivo);
                p.Write((short)AltarUnicoSistema.ActivoX);
                p.Write((short)AltarUnicoSistema.ActivoY);
                p.Send(aQuien);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.244 — LOS RELOJES DEL CAZADOR VIAJAN A SU DUEÑO: el servidor
        /// acaba de pagar una muerte de jefe y manda a ESE jugador sus cuatro
        /// relojes (MsgRelojesDeCaza). Solo en servidor; el camino de
        /// EnviarPaquete entrega en local al anfitrión de una partida
        /// alojada. Llamado desde CazaJefesGlobalNPC.OnKill.
        /// </summary>
        public static void AvisarRelojesDeCaza(Player dueno)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                if (dueno == null || !dueno.active) return;
                var cazador = dueno.GetModPlayer<Players.JugadorCazaJefes>();
                if (cazador == null) return;
                int quien = dueno.whoAmI;
                int moonLord = cazador.VecesMoonLord;
                int emperatriz = cazador.VecesEmperatriz;
                int aethon = cazador.VecesAethon;
                int sellado = cazador.VecesAethonSellado;
                EnviarPaquete(dueno, p =>
                {
                    p.Write(MsgRelojesDeCaza);
                    p.Write((byte)quien);
                    p.Write(moonLord);
                    p.Write(emperatriz);
                    p.Write(aethon);
                    p.Write(sellado);
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.243 — EL CLIENTE PIDE SU ALTAR: al entrar al mundo, el
        /// cliente aún no conoce las coordenadas del altar activo
        /// (viven en el guardado del servidor). Llamado desde
        /// JugadorDeFragmentos.OnEnterWorld (solo cliente MP).
        /// </summary>
        public static void PedirAltarActivo()
        {
            try
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgAltarActivo);
                p.Write((short)-1);   // la carga del pedido: el server la lee y la descarta
                p.Write((short)-1);
                p.Send();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.243 — LA PRESENTACIÓN CAMINA (cliente → server): el
        /// jugador abrió el diálogo del Grimorio Dormido por primera
        /// vez — la marca ai[3] la fija la autoridad y su SyncNPC la
        /// reparte (hallazgo D11). Llamado desde GrimorioDormido
        /// (cliente MP).
        /// </summary>
        public static void PedirMarcarPresentacion(int npcIdx)
        {
            try
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgMarcarPresentacion);
                p.Write((short)npcIdx);
                p.Send();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.50.126 — LA TINTA SE DERRAMA (cliente → server): el uso de
        /// la Tinta del Cometa en MP pide a la AUTORIDAD el cielo (el
        /// cometa — y su cráter — nacen del server, como toda LA CAÍDA).
        /// Llamado desde TintaDelCometa.UseItem (cliente MP).
        /// </summary>
        public static void PedirForzarCaida()
        {
            try
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgForzarCaida);
                p.Send();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.96 — EL TIRO DEL PORTADOR (cliente → server): ArrojadoTirosSistema
        /// acaba de marcar en ESTE cliente el plato que el portador arrojó
        /// (tecla T / arrastre) — pero el mensaje 21 del tiro salió ANTES de
        /// que la marca existiera, y el server no simula el tiro remoto (el
        /// mensaje 13 del tML no lleva controlThrow). Este paquete lleva LA
        /// HUELLA del plato (tipo/pila/prefijo) y el lugar donde cayó: la
        /// AUTORIDAD busca su gemelo cerca del tirador y lo marca en SU
        /// mundo — el que come es el que manda.
        /// </summary>
        public static void AvisarTiroDelPortador(int quien, int tipo, int pila,
            int prefijo, float x, float y)
        {
            try
            {
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgTiro);
                p.Write((byte)quien);
                p.Write(tipo);
                p.Write(pila);
                p.Write(prefijo);
                p.Write(x);
                p.Write(y);
                p.Send();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.50.117 — LA DÁDIVA VIAJA (server → SU portador): la
        /// autoridad entregó el libro de LA CAÍDA — el cliente del
        /// destinatario marca su .plr (CaidaRecibida) y siente el pacto.
        /// Llamado desde LaCaidaSistema.TomarElLibro (rama server).
        /// </summary>
        public static void OtorgarCaida(Player portador)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                EnviarPaquete(portador, p =>
                {
                    p.Write(MsgTomarCaida);
                    p.Write((byte)portador.whoAmI);
                });
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        /// <summary>
        /// v6.50.75 — EL RELOJ GIRA (server → TODOS): el Reloj de Arena
        /// del Escriba cambió la hora del mundo en el server (uso
        /// sincronizado) y el cielo nuevo viaja a todos los clientes de
        /// golpe — sin esperar al pulso de sincronización de vanilla.
        /// Llamado desde RelojDeArenaDelEscriba.UseItem (rama server).
        /// </summary>
        public static void DifundirGiroReloj(bool dia, double tiempo, byte quien)
        {
            try
            {
                if (Main.netMode != NetmodeID.Server) return;
                ModPacket p = AethonModPrueba.Instance.GetPacket();
                p.Write(MsgCambiarHorario);
                p.Write(dia);
                p.Write(tiempo);
                p.Write(quien);
                p.Send(); // broadcast: TODOS los clientes
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("EcoRed", exRegistro); }
        }

        // ================================================================
        //  EL TRANSPORTE
        // ================================================================

        /// <summary>
        /// Empaqueta y envía SOLO al cliente del portador (ModPacket con
        /// delegado para escribir el cuerpo sin repetir el boilerplate).
        /// Lógica de servidor: una llamada por evento, no por frame.
        /// v6.50.1 — FIX (EL HOST SORDO): en un listen server (Host & Play)
        /// el host es el jugador 0 y NO tiene socket de vuelta —
        /// ModPacket.Send(0) no le llega a nadie. La entrega LOCAL
        /// atraviesa el MISMO cauce (el cuerpo se serializa a memoria y
        /// Recibir lo procesa como si viniera de red): la doble puerta ya
        /// admite al host como destinatario. En dedicado el jugador 0 es
        /// remoto y Main.dedServ mantiene el camino de red.
        /// </summary>
        private static void EnviarPaquete(Player portador, System.Action<BinaryWriter> escribir)
        {
            if (Main.netMode == NetmodeID.Server && !Main.dedServ &&
                portador.whoAmI == Main.myPlayer)
            {
                // EL HOST COMO DESTINATARIO: entrega local, mismo formato.
                using (var ms = new System.IO.MemoryStream())
                {
                    using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
                        escribir(w);
                    ms.Position = 0;
                    using (var r = new BinaryReader(ms, System.Text.Encoding.UTF8, leaveOpen: true))
                        Recibir(r, -1);
                }
                return;
            }
            // v6.249 — SIN CABLE NO HAY PAQUETE: un jugador activo sin conexión de
            // verdad (el muñeco del banco de pruebas) no tiene socket y
            // ModPacket.Send(whoAmI) reventaba con una referencia nula DENTRO del
            // propio tML. Mismo guardia que ya usaba el bolsillo: sin cliente
            // conectado, el paquete se queda en casa (el destinatario de verdad
            // está en este proceso o todavía no se conectó).
            if (Main.netMode == NetmodeID.Server && !ClienteConectado(portador.whoAmI)) return;
            ModPacket p = AethonModPrueba.Instance.GetPacket();
            escribir(p);
            p.Send(portador.whoAmI);
        }

        /// <summary>v6.249 — ¿ESTE hueco de jugador es un cliente conectado de verdad? (Sin
        /// socket no se le puede enviar nada: Send(idx) revienta dentro de tML.)</summary>
        internal static bool ClienteConectado(int quien)
        {
            return quien >= 0 && quien < Netplay.Clients.Length
                && Netplay.Clients[quien] != null
                && Netplay.Clients[quien].IsConnected();
        }
    }
}
