using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  LA LLEGADA (v6.50.117 «LA CAÍDA» → v6.51.0 «LA LLEGADA») — LA
    //  OBTENCIÓN CANÓNICA DEL GRIMORIO ETERNO.
    //
    //  v6.51.0 — LA LETRA NUEVA: «que el grimorio simplemente caiga sin
    //  dañar el mapa, o sea NO HAY CRÁTERES NI CAÍDA, será algo como un
    //  APARECIMIENTO, en vez de la caída será LA LLEGADA: mucha bruma
    //  hasta el punto de que no se pueda ver cómo el grimorio aparece y
    //  luego la bruma se disipa dejando al grimorio dormido flotando a
    //  la espera del jugador. El jugador toma al grimorio y el lugar
    //  donde estaba queda limpio, sin bruma, sin rastro de cómo llegó».
    //  EL COMETA, EL CRÁTER, EL ALTAR Y LA TILE DE BRUMA MURIERON: la
    //  escena la dirige BrumaDeLlegadaProyectil (el mar de niebla), el
    //  mapa queda INTACTO y la corrupción vive DESDE EL INVENTARIO (las
    //  recetas de RecetasCorrupcionSistema piden LLEVAR el grimorio).
    //
    // LA LETRA DEL USUARIO: «por cada jugador cae un cometa de tinta (en
    // MP uno por jugador)», «reusar la estética del meteorito de fondo de
    // Terraria pero en NEGRO y MORADO», «un grimorio por jugador, cada
    // jugador solo puede tener 1, si ya tiene uno no puede tomar otro»,
    // v6.50.118 — «el cometa de tinta caiga CERCA DEL JUGADOR» (la cita
    // vieja «lejos del spawn (~30 pantallas)» MURIÓ: 32–64 tiles a un
    // lado del destinatario). LA PURGA DEL GÉNESIS mató el altar y su
    // fragmento: ESTE es el camino del libro ahora — el día 1, AL CAER
    // LA PRIMERA NOCHE (v6.50.119: time > 480 — la .117 esperaba
    // pasada la medianoche y el cometa llegaba cuando el jugador ya
    // se había ido a dormir).
    //
    // EL CIRCUITO COMPLETO (v6.51.0 — SIN CRÁTER):
    //   1. PreUpdateTime (solo AUTORIDAD): cada jugador activo cuya caída
    //      TODAVÍA NO sucedió EN ESTE MUNDO (v6.50.125: la lista
    //      _cayoEnEsteMundo — la marca del .plr CaidaRecibida YA NO calla
    //      al cielo: la ponían la toma de la .117 y la devoración de la
    //      .122 y silenciaba el cometa PARA SIEMPRE y EN TODOS LOS MUNDOS
    //      — el personaje de pruebas jamás volvía a ver el evento, la
    //      letra: «la caída no parece activarse cuando pasa la primera
    //      noche»), sin caída pendiente a su nombre, en noche recién caída
    //      (time > 480) y sin llegada YA esta noche → nace su
    //      BrumaDeLlegadaProyectil (el mar de bruma) sobre el punto
    //      CERCA DEL JUGADOR (la
    //      .118: 32–64 tiles a un lado — antes ~30 pantallas del spawn).
    //      v6.50.121 — EL COMETA ES DE TODOS: la .117-.120 exigían NO
    //      llevar el Grimorio del Eterno encima para dispararlo… pero el
    //      KIT DE PRUEBAS entrega la Bolsa Fundacional CON el grimorio
    //      dentro: el jugador de pruebas SIEMPRE lo llevaba y EL COMETA
    //      JAMÁS CAÍA (la letra: «La Caída nunca se activa al usar el
    //      ítem de hacer de noche y luego de día»). Ahora el cielo cae
    //      SIEMPRE en la primera noche de cada jugador (el ESPECTÁCULO
    //      no se le niega a nadie) y la regla «un grimorio por alma»
    //      vive donde siempre vivió: en LA TOMA. v6.50.122 — Y SI YA
    //      TIENES UNO, TE LO COMEN: TomarElLibro ya no RECHAZA al
    //      portador con una charla — el Eterno del inventario hace lo
    //      mismo que con los jefes en la primera muerte: SELLOS + LA
    //      SOMBRA DE LA PÁGINA devoran al doble caído (GrimorioDormido
    //      gatilla al acercarse, CaidaDevoradaProyectil actúa,
    //      DevorarLibroCaido cierra) y el libro dice su línea por los
    //      PENSAMIENTOS (EcoRed).
    //   2. El cometa cruza el cielo, pica, excava su cráter y deja al
    //      GRIMORIO DORMIDO flotando en el centro (NPC town con ventana
    //      de diálogo vanilla) + registra aquí su CaidaPendiente.
    //   3. El destinatario «extiende la mano» → el libro habla por
    //      primera vez y se entrega (LA DÁDIVA nace de la AUTORIDAD —
    //      la lección del drop fantasma del Altar, auditoría nº5).
    //
    // PERSISTENCIA (patrón de EsenciasModSistema): la lista de caídas
    // vive en el SaveWorldData — el libro dormido SOBREVIVE sesiones
    // (OnWorldLoad lo re-engendra en su cráter para su destinatario).
    // ======================================================================
    public class LaCaidaSistema : ModSystem
    {
        /// <summary>Una caída aún no reclamada: el libro duerme en (X, Y)… y espera a Jugador.</summary>
        public class CaidaPendiente
        {
            public float X;
            public float Y;
            public string Jugador;
        }

        /// <summary>Los libros caídos aún no reclamados (el estado por mundo).</summary>
        public readonly List<CaidaPendiente> CaidasPendientes = new List<CaidaPendiente>();

        /// <summary>¿Ya cayó un cometa para este jugador ESTA noche? (índice → bool; se limpia al amanecer).</summary>
        private readonly bool[] _cayoEstaNoche = new bool[Main.maxPlayers];

        /// <summary>v6.50.125 — LOS NOMBRES QUE YA VIVIERON SU CAÍDA EN ESTE
        /// MUNDO (el silenciador VERDADERO del cielo). La letra: «la caída
        /// no parece activarse cuando pasa la primera noche» — la marca del
        /// .plr (CaidaRecibida, la puso la toma de la .117 o la devoración
        /// del doble de la .122) callaba al cometa PARA SIEMPRE y EN TODOS
        /// LOS MUNDOS: el personaje de pruebas, que ya lo tomó o devoró
        /// todo, jamás volvía a ver el evento por muchos mundos nuevos que
        /// abriera. AHORA el cielo calla SOLO por ESTE mundo: la primera
        /// noche de cada jugador EN CADA MUNDO tiene su cometa (el espíritu
        /// .121: «el espectáculo no se le niega a nadie») y la regla «un
        /// grimorio por alma» sigue viva donde siempre vivió: en LA TOMA.
        /// La Página en Blanco también borra ESTA lista (el probador puede
        /// re-estrenar la caída en el mismo mundo).</summary>
        private readonly HashSet<string> _cayoEnEsteMundo = new HashSet<string>();

        /// <summary>v6.50.126 — EL FAILSAFE DEL PRIMER VECINO (la letra:
        /// «este deberá activarse en caso de que otros métodos no lo hayan
        /// activado en cuanto llegue el primer NPC diferente del guía»):
        /// ¿ya llegó al mundo SU primer habitante que no es el Guía? El
        /// momento queda grabado EN EL MUNDO — es la red de seguridad que
        /// garantiza que LA CAÍDA nunca se pierde (primera noche → primer
        /// vecino → Tinta del Cometa: TRES caminos al cielo).</summary>
        private bool _llegoPrimerNpc;

        /// <summary>El estado del cielo del tick anterior (para sentir el amanecer).</summary>
        private bool _eraNoche;

        /// <summary>v6.97 — LOS MANDATOS PENDIENTES: la palabra que el
        /// Eterno dice UNOS SEGUNDOS después de ser recogido (la letra:
        /// «una vez que el grimorio sea recogido este diga que hay que
        /// darles ofrendas consagradas en el altar con esencias del
        /// eterno para ayudarlo a despertar») — primero dice «Por fin.» y
        /// luego, con calma, EL MANDATO DEL ALTAR.</summary>
        private readonly List<System.ValueTuple<int, int>> _mandatos = new();

        // ================================================================
        //  LA PERSISTENCIA (el libro sobrevive sesiones)
        // ================================================================

        public override void SaveWorldData(TagCompound tag)
        {
            // El patrón de la casa: blindado, aunque tML ya capture errores.
            try
            {
                var lista = new List<TagCompound>();
                foreach (var c in CaidasPendientes)
                {
                    if (c == null || string.IsNullOrEmpty(c.Jugador)) continue;
                    lista.Add(new TagCompound
                    {
                        ["x"] = c.X,
                        ["y"] = c.Y,
                        ["jugador"] = c.Jugador
                    });
                }
                tag["caidasPendientes"] = lista;
                // v6.50.125 — el silenciador por-mundo viaja con el guardado
                // (los nombres que ya vivieron su caída AQUÍ).
                tag["cayosDelMundo"] = new List<string>(_cayoEnEsteMundo);
                // v6.50.126 — el failsafe del primer vecino también viaja
                // (el momento quedó grabado en ESTE mundo).
                tag["llegoPrimerNpc"] = _llegoPrimerNpc;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            CaidasPendientes.Clear();
            try
            {
                var lista = tag.GetList<TagCompound>("caidasPendientes");
                foreach (var entrada in lista)
                {
                    string jugador = entrada.GetString("jugador");
                    if (string.IsNullOrEmpty(jugador)) continue;
                    CaidasPendientes.Add(new CaidaPendiente
                    {
                        X = entrada.GetFloat("x"),
                        Y = entrada.GetFloat("y"),
                        Jugador = jugador
                    });
                }
                // v6.50.125 — el silenciador por-mundo vuelve con el mundo
                // (vacío en los mundos viejos: su primera noche bajo la
                // .125 vuelve a cruzar el cielo — la cura de la letra).
                foreach (string nombre in tag.GetList<string>("cayosDelMundo"))
                {
                    if (!string.IsNullOrEmpty(nombre)) _cayoEnEsteMundo.Add(nombre);
                }
                // v6.50.126 — el failsafe del primer vecino vuelve con el
                // mundo (false en los mundos viejos: su «momento» se
                // re-vive al cargar — el espectáculo no se le niega a nadie
                // y el evento NUNCA se pierde).
                _llegoPrimerNpc = tag.GetBool("llegoPrimerNpc");

                // v6.51.0 — LA PURGA DE LA VIEJA ERA: los mundos de la
                // .128-.130 traen altares, tiles doradas, tiles de bruma
                // y colmillos en sus cráteres — TODO se barre al cargar
                // (LA LLEGADA no deja rastro: ni altares, ni brumas
                // colocadas, ni lo amarillo). Las coordenadas viejas se
                // leen SOLO para limpiarlas.
                var viejos = new List<System.ValueTuple<int, int>>();
                foreach (var entrada in tag.GetList<TagCompound>("altares"))
                    viejos.Add(System.ValueTuple.Create(
                        entrada.GetInt("x"), entrada.GetInt("y")));
                PurgarLaViejaEra(viejos);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        public override void OnWorldUnload()
        {
            CaidasPendientes.Clear();
            _cayoEnEsteMundo.Clear();
            _llegoPrimerNpc = false;
            Array.Clear(_cayoEstaNoche, 0, _cayoEstaNoche.Length);
            _eraNoche = false;
        }

        // ================================================================
        //  EL RE-ENGENDRO — los libros dormidos sobreviven sesiones
        // ================================================================

        public override void OnWorldLoad()
        {
            try
            {
                // La lista del mundo vive con la AUTORIDAD (el guardado del
                // cliente MP no la trae): en clientes los libros llegan por
                // el cable (netAlways), no por aquí.
                if (Main.netMode == NetmodeID.MultiplayerClient) return;

                foreach (var pendiente in CaidasPendientes)
                {
                    if (pendiente == null || string.IsNullOrEmpty(pendiente.Jugador)) continue;
                    RevivirLibro(pendiente);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>Engendra el Grimorio Dormido de una pendiente (si aún no vive) para SU destinatario.</summary>
        private static void RevivirLibro(CaidaPendiente pendiente)
        {
            try
            {
                // ¿Ya vive el libro de ESTA pendiente? (otro engendro del
                // mismo tick, o un cliente que llegó antes — no duplicar).
                if (BuscarLibroCerca(pendiente.X, pendiente.Y) != null) return;
                // v6.141 — LA CURA DEL FANTASMA (la letra: «el grimorio
                // fansasma todavia existe»): el re-engendro usaba la
                // posición VIEJA de la pendiente — si el mundo cambió (o
                // el cráter quedó en otra parte), el libro nacía FLOTANDO
                // EN EL AIRE, solapando el altar como un fantasma. Ahora:
                // si existe EL ALTAR ACTIVO del mundo, el libro nace
                // ENCIMA DEL ALTAR (la ley de la llegada v6.137: cima −
                // 40 px − media altura); si no hay altar, DUERME EN EL
                // SUELO bajo el punto viejo (nunca en el aire).
                float xLibro = pendiente.X, yLibro = pendiente.Y;
                try
                {
                    // v6.241 — SOBRE SU ALTAR: el que la llegada levantó junto
                    // a esta pendiente (activo o no). El altar ACTIVO podía
                    // ser el de otro destinatario, que ya tiene su libro.
                    int ax = -1, ay = -1;
                    int tipoAltarR = ModContent.TileType<global::AethonModPrueba.Content.Tiles.AltarDeOfrendasBloque>();
                    int ptx = (int)(pendiente.X / 16f), pty = (int)(pendiente.Y / 16f);
                    for (int dx = -4; dx <= 4 && ax < 0; dx++)
                    {
                        for (int dy = -8; dy <= 8; dy++)
                        {
                            Tile tA = Framing.GetTileSafely(ptx + dx, pty + dy);
                            if (tA.HasTile && tA.TileType == (ushort)tipoAltarR) { ax = ptx + dx; ay = pty + dy; break; }
                        }
                    }
                    if (ax >= 0)
                    {
                        xLibro = (ax + 1) * 16f;       // el centro del 2×3
                        yLibro = ay * 16f - 40f - 21f;  // cima − 40px − ½ libro
                    }
                    else
                    {
                        int tx = (int)(pendiente.X / 16f);
                        int ty = (int)(pendiente.Y / 16f);
                        for (int dy = 0; dy < 30 && ty + dy < Main.maxTilesY - 10; dy++)
                        {
                            Tile t = Main.tile[tx, ty + dy];
                            if (t != null && t.HasTile && Main.tileSolid[t.TileType])
                            { yLibro = (ty + dy) * 16f - 40f - 21f; break; }
                        }
                    }
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }

                int idx = IndiceDeJugador(pendiente.Jugador);
                int npcIdx = NPC.NewNPC(new EntitySource_Misc("LaCaida"),
                    (int)xLibro, (int)yLibro,
                    ModContent.NPCType<NPCs.GrimorioDormido>(), 0, 0f, idx);
                NPC libro = (npcIdx >= 0 && npcIdx < Main.maxNPCs) ? Main.npc[npcIdx] : null;
                if (libro != null && libro.active)
                {
                    // v6.141 — la pendiente APRENDE la posición real del
                    // libro re-nacido (el fantasma no vuelve ni tras
                    // otra recarga).
                    pendiente.X = xLibro; pendiente.Y = yLibro;
                    // v6.51.0 — SIN GivenName (el hover dice «El Grimorio
                    // Dormido»): el nombre vive en la PENDIENTE y el
                    // índice en ai[1] (viaja por el SyncNPC).
                    libro.netUpdate = true;
                    DifundirLibro(libro);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>El índice del jugador vivo con este nombre (-1 si no está conectado).</summary>
        private static int IndiceDeJugador(string nombre)
        {
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p != null && p.active && p.name == nombre) return i;
            }
            return -1;
        }

        /// <summary>El Grimorio Dormido vivo cerca de un punto (null si
        /// nadie). v6.51.1 — EL RADAR ANCHO (la cura de los DOS GRIMORIOS:
        /// con la tolerancia vieja de ±64 y el libro flotando a −40−21±6
        /// del punto, el bobbing lo sacaba del radar en algunos ticks — el
        /// reconciliador no lo hallaba y ENGENDRABA OTRO justo al lado:
        /// «en la llegada aparecen 2 grimorios en vez de 1». Ahora el
        /// radar lee ±96/±140: TODO el rango del bobbing, siempre).</summary>
        private static NPC BuscarLibroCerca(float x, float y)
        {
            int tipo = ModContent.NPCType<NPCs.GrimorioDormido>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.type != tipo) continue;
                if (Math.Abs(n.Center.X - x) <= 96f && Math.Abs(n.Center.Y - y) <= 140f)
                    return n;
            }
            return null;
        }

        /// <summary>Sincroniza un libro recién nacido (la posición + su ai[1] viajan en el SyncNPC).</summary>
        private static void DifundirLibro(NPC libro)
        {
            if (Main.netMode != NetmodeID.Server) return;
            try
            {
                // El SyncNPC lleva la posición y el ai[1] (el destinatario);
                // GivenName no viaja — cada cliente lo reconstruye de su
                // ai[1] en su propia IA (GrimorioDormido, cada 60 ticks).
                Terraria.NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, libro.whoAmI);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        // ================================================================
        //  EL CIELO DE LA NOCHE RECÉN CAÍDA (solo AUTORIDAD)
        // ================================================================

        public override void PreUpdateTime()
        {
            try
            {
                if (Main.gameMenu) return;
                if (Main.netMode == NetmodeID.MultiplayerClient) return;

                // v6.140 — LA LLEGADA JAMÁS NACE DENTRO DEL LIBRO (la
                // letra: «al llegar al mundo interior el grimorio sigue
                // haciendo la llegada, en el mundo interior no puede
                // haber el evento de la llegada, puesto que es el mundo
                // interior del mismo grimorio no puede aparecer el
                // grimorio en el mapa»): los TRES caminos al cielo
                // (primera noche · failsave del primer vecino · Tinta
                // del Cometa) mueren mientras el interior viva — el
                // libro NO puede caer dentro de sí mismo.
                if (global::AethonModPrueba.Content.Systems.SubmundoGrimorio.Activo) return;

                // ============================================================
                //  v6.97 — LOS MANDATOS PENDIENTES: el Eterno recogido dice
                //  SU PALABRA DEL ALTAR a los ~4 s de la toma (primero
                //  «Por fin.», luego el mandato — dos pensamientos, con
                //  su compás).
                // ============================================================
                for (int m = _mandatos.Count - 1; m >= 0; m--)
                {
                    var (quien, reloj) = _mandatos[m];
                    if (reloj > 0) { _mandatos[m] = (quien, reloj - 1); continue; }
                    _mandatos.RemoveAt(m);
                    Player portador = quien >= 0 && quien < Main.maxPlayers
                        ? Main.player[quien] : null;
                    if (portador == null || !portador.active) continue;
                    EcoRed.HablarAlPortador(portador, "Mods.AethonModPrueba.Caida.ElMandatoDelAltar",
                        new Color(178, 110, 236), rugido: true, escala: 0.68f, prioridad: true);
                }

                // EL AMANECER LIMPIA LA NOCHE: una llegada por jugador por noche.
                bool esNoche = !Main.dayTime;
                if (_eraNoche && !esNoche)
                    Array.Clear(_cayoEstaNoche, 0, _cayoEstaNoche.Length);
                _eraNoche = esNoche;

                // v6.50.119 — AL CAER LA PRIMERA NOCHE (la letra: «el
                // evento de caída no parece activarse, debe activarse al
                // caer la primera noche»): time > 480 — apenas 8 s tras
                // el ocaso, el cielo ya es de noche y el cometa cruza
                // AHORA (la .117 esperaba la medianoche: con la ventana
                // a time>12000, el jugador esperaba TODA la primera
                // mitad de la noche sin ver nada y se iba a dormir).
                if (esNoche && Main.time > 480.0)
                {
                    for (int i = 0; i < Main.maxPlayers; i++)
                    {
                        Player p = Main.player[i];
                        if (p == null || !p.active || p.dead) continue;
                        if (_cayoEstaNoche[i]) continue;

                        // El pulso de la casa: cada jugador se revisa cada
                        // 30 ticks (desfase propio — sin avalancha).
                        if ((Main.GameUpdateCount + (ulong)i * 7ul) % 30ul != 0ul) continue;

                        var sp = p.GetModPlayer<Players.JugadorDeFragmentos>();
                        if (sp == null) continue;

                        // v6.50.125 — LA MARCA DEL .PLR YA NO CALLA AL
                        // CIELO (la letra: «la caída no parece activarse
                        // cuando pasa la primera noche»): el silenciador
                        // es ESTE mundo — la primera noche de cada jugador
                        // EN CADA MUNDO tiene su cometa (el espíritu .121:
                        // el espectáculo no se le niega a nadie) y la regla
                        // «un grimorio por alma» vive donde siempre vivió:
                        // en LA TOMA (el gate del grimorio murió en la
                        // .121 — TomarElLibro rechaza al portador).
                        // v6.185 — LA LLEGADA ES DEL QUE NO TIENE EL GRIMORIO
                        //     (la letra: «asegurate de que solo suceda solo
                        //     si el jugador no tiene el grimorio y solo si
                        //     nunca a visto el evento de la llegada en ese
                        //     mundo especifico»): quien ya porta el Eterno
                        //     NUNCA ve el evento — el gate de la .121 había
                        //     muerto para el kit de pruebas, y el usuario veía
                        //     la llegada REPETIRSE mundo tras mundo con el
                        //     libro encima. El cometa es para quien aún no
                        //     tiene libro; el que ya lo tiene, no lo ve.
                        if (TieneGrimorio(p)) continue;
                        if (_cayoEnEsteMundo.Contains(p.name)) continue;
                        if (YaEsperaLibro(p.name)) continue;
                        // v6.50.126 — ni cometa YA en vuelo: los TRES
                        // caminos al cielo (primera noche · primer vecino ·
                        // Tinta del Cometa) jamás se pisan entre sí.
                        if (LlegadaEnMarcha(i)) continue;

                        if (!DispararLlegada(p)) continue;   // v6.241 — sin bruma no hay marca
                        _cayoEstaNoche[i] = true;
                        // v6.50.125 — este mundo ya le dio su caída (aunque
                        // el cometa muera en pleno vuelo, no repite).
                        _cayoEnEsteMundo.Add(p.name);
                    }
                }

                // ============================================================
                //  v6.50.126 — EL FAILSAFE DEL PRIMER VECINO (la letra:
                //  «este deberá activarse en caso de que otros métodos no
                //  lo hayan activado en cuanto llegue el primer NPC
                //  diferente del guía»). LA CAÍDA NUNCA SE PIERDE: si la
                //  primera noche pasó de largo (jugador muerto en su
                //  momento, desconectado a media noche, un mundo cargado a
                //  media noche ya vivida…), el PRIMER habitante del mundo
                //  que NO es el Guía trae el cometa consigo — de día o de
                //  noche. El momento queda grabado EN EL MUNDO (una sola
                //  vez); los mundos VIEJOS (con vecinos desde hace lunas)
                //  lo re-viven al cargar: solo dispara para quien TODAVÍA
                //  no vivió su caída aquí (las guardas de arriba protegen
                //  a los demás).
                // ============================================================
                if (!_llegoPrimerNpc && HayVecinoQueNoEsElGuia())
                {
                    _llegoPrimerNpc = true;
                    for (int i = 0; i < Main.maxPlayers; i++)
                    {
                        Player p = Main.player[i];
                        if (p == null || !p.active || p.dead) continue;
                        // v6.185 — la misma regla del grimorio en el failsafe.
                        if (TieneGrimorio(p)) continue;
                        if (_cayoEnEsteMundo.Contains(p.name)) continue;
                        if (YaEsperaLibro(p.name)) continue;
                        if (LlegadaEnMarcha(i)) continue;

                        if (!DispararLlegada(p)) continue;   // v6.241 — sin bruma no hay marca
                        _cayoEstaNoche[i] = true;
                        _cayoEnEsteMundo.Add(p.name);
                    }
                }

                // EL RECONCILIADOR (cada 120 ticks): las pendientes cuyos
                // destinatarios ENTRARON TARDE (el libro los espera igual).
                if ((Main.GameUpdateCount % 120ul) == 0ul)
                    ReconciliarPendientes();
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>¿Este jugador ya tiene un Grimorio del Eterno en los 59 slots del inventario?</summary>
        public static bool TieneGrimorio(Player p)
        {
            if (p == null) return false;
            int eterno = ModContent.ItemType<Content.Weapons.GrimorioEterno>();
            for (int k = 0; k < 59; k++)
            {
                Item inv = p.inventory[k];
                if (inv != null && !inv.IsAir && inv.type == eterno) return true;
            }
            return false;
        }

        /// <summary>¿Ya cae/duerme un libro para este nombre? (un grimorio por jugador — sin cráteres en serie).</summary>
        private static bool YaEsperaLibro(string nombre)
        {
            var sys = ModContent.GetInstance<LaCaidaSistema>();
            if (sys == null) return false;
            return sys.CaidasPendientes.Exists(c => c != null && c.Jugador == nombre);
        }

        /// <summary>¿Tiene este jugador un cometa de LA CAÍDA en pleno
        /// vuelo? (v6.50.126 — el guarda-choques de los TRES caminos: la
        /// primera noche, el primer vecino y la Tinta del Cometa jamás
        /// disparan dos cometas al mismo alma).</summary>
        public static bool LlegadaEnMarcha(int idxJugador)
        {
            if (idxJugador < 0 || idxJugador >= Main.maxPlayers) return false;
            int tipo = ModContent.ProjectileType<Projectiles.BrumaDeLlegadaProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != tipo) continue;
                if (pr.owner == idxJugador) return true;
            }
            return false;
        }

        /// <summary>v6.50.126 — ¿ya vive en el mundo un vecino que NO es
        /// el Guía? (el detector del failsafe: townNPC activo y de otro
        /// tipo — el Mercader que llega con 50 monedas, la Enfermera que
        /// sigue a la primera vida… el PRIMER HABITANTE de verdad).</summary>
        private static bool HayVecinoQueNoEsElGuia()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || !n.townNPC) continue;
                if (n.type == NPCID.Guide) continue;
                return true;
            }
            return false;
        }

        /// <summary>v6.50.126 — LA TINTA DEL COMETA (la letra: «crea un
        /// item para activar el evento, este será un item de prueba,
        /// además como activador obligatorio para evitar que el evento
        /// del grimorio se pierda»). El camino MANUAL al cielo: rompe
        /// TODAS las reglas del horario (de día, de noche, con la caída
        /// de este mundo ya vivida — es un ítem DE PRUEBAS) PERO jamás
        /// duplica: si un libro ya duerme para este nombre o un cometa
        /// vuela hacia él, el cielo no insiste. Devuelve 0 = disparado ·
        /// 1 = ya hay libro esperando · 2 = cometa en vuelo (para el
        /// aviso de la tinta).</summary>
        public static int ForzarCaida(Player p)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return -1;
                // v6.140 — dentro del interior ni la TINTA (el libro no
                // cae dentro de sí mismo).
                if (global::AethonModPrueba.Content.Systems.SubmundoGrimorio.Activo) return -1;
                if (p == null || !p.active || p.dead || string.IsNullOrEmpty(p.name)) return -1;

                // v6.185 — LA TINTA TAMBIÉN RESPETA EL LIBRO (la letra: la
                //     llegada solo es de quien NO tiene el grimorio): quien
                //     ya porta el Eterno no puede forzar el cielo — la tinta
                //     le explica por qué (código 3).
                if (TieneGrimorio(p)) return 3;
                if (YaEsperaLibro(p.name)) return 1;
                if (LlegadaEnMarcha(p.whoAmI)) return 2;

                if (!DispararLlegada(p)) return -1;   // v6.241 — sin bruma no se marca nada
                var sys = ModContent.GetInstance<LaCaidaSistema>();
                if (sys != null && p.whoAmI >= 0 && p.whoAmI < Main.maxPlayers)
                    sys._cayoEstaNoche[p.whoAmI] = true;
                // ESTE mundo queda servido para este nombre (los caminos
                // automáticos no volverán a insistir tras la prueba).
                RegistrarCaidaDelMundo(p.name);
                return 0;
            }
            catch { return -1; }
        }

        /// <summary>v6.50.118 — LA LETRA: «el cometa de tinta caiga cerca
        /// del jugador»: el punto de impacto vive a 32–64 tiles a un lado
        /// DEL JUGADOR (lo ve cruzar el cielo y cae a la vista — un
        /// momento caminando y ya está sobre su cráter). La .117 lo
        /// medía desde el SPAWN DEL MUNDO (~30 pantallas): un jugador
        /// con base lejos del spawn se perdía la caída y el cráter caía a
        /// un océano de distancia. La dirección sigue siendo NO vertical
        /// (la estética del picado), con los límites del mundo de
        /// siempre y la superficie de esa columna.</summary>
        private static Vector2 PuntoDeImpacto(Player p)
        {
            // LA DIRECCIÓN: un lado al azar del JUGADOR y una distancia
            // corta (32–64 tiles = 512–1024 px: en pantalla o a un paso
            // de ella — «cerca del jugador», la letra).
            float lado = Main.rand.NextBool() ? 1f : -1f;
            float distTiles = Main.rand.NextFloat(32f, 64f);
            Vector2 destino = new Vector2(p.Center.X + lado * distTiles * 16f, p.Center.Y);

            // LOS LÍMITES DEL MUNDO (margen de 200 tiles del borde).
            destino.X = MathHelper.Clamp(destino.X, 200f * 16f, (Main.maxTilesX - 200) * 16f);

            // LA SUPERFICIE: la primera tile SÓLIDA de esa columna, del
            // cielo hacia abajo (la estrella besa la tierra, no la
            // roca); si la columna es aire puro, la altura DEL JUGADOR
            // la salva (antes el spawn — el jugador manda ahora).
            destino.Y = p.Center.Y;
            int tx = (int)(destino.X / 16f);
            int limite = Main.maxTilesY - 200;
            int filaSuelo = -1;
            for (int y = 20; y < limite; y++)
            {
                if (EsSuelo(Main.tile[tx, y])) { filaSuelo = y; destino.Y = y * 16f; break; }
            }

            // v6.241 — EL JUGADOR BAJO TIERRA: la superficie de la columna
            // quedaba a cientos de tiles por encima (la llegada se perdía
            // en el cielo del mundo). Si el destinatario está a más de 20
            // tiles bajo el suelo, el punto baja a UN SUELO CON AIRE que
            // haya a su altura en esa columna (sitio para el altar y el
            // libro); si no lo hay, la superficie de siempre.
            int filaJugador = (int)(p.Center.Y / 16f);
            if (filaSuelo >= 0 && filaJugador > filaSuelo + 20)
            {
                int filaCueva = FilaDeCueva(tx, filaJugador, limite);
                if (filaCueva >= 0) destino.Y = filaCueva * 16f;
            }
            return destino;
        }

        /// <summary>v6.241 — Una tile que sirve de suelo: sólida y que no
        /// sea un tronco de árbol (el árbol no sostiene un altar).</summary>
        /// <summary>v6.241 — ¿es un tronco (árbol, palmera, árbol de setas) o un cactus?</summary>
        private static bool EsTronco(ushort tipo)
        {
            return tipo == TileID.Cactus || tipo == TileID.Trees || tipo == TileID.PalmTree || tipo == 72U /* tronco de árbol de setas */;
        }

        /// <summary>v6.242 — ¿PUEDE LA CASA FORZAR EL ALTAR AQUÍ? Las
        /// seis celdas del 2×3 sin tile ni líquido —o, en la segunda
        /// pasada, con permiso de despejar los sólidos—, y
        /// suelo de verdad bajo las dos columnas de la base. Es la
        /// misma regla que promete la llegada; el ancla heredada del
        /// estilo a veces pide más (y hay terrenos honrados que la
        /// rechazan).</summary>
        private static bool AltarPuedeForzarse(int anclaX, int anclaY, int tipoAltar,
            bool permitirSolidosEnCeldas = false)
        {
            for (int qx = 0; qx <= 1; qx++)
            {
                for (int qy = -2; qy <= 0; qy++)
                {
                    Tile t = Framing.GetTileSafely(anclaX + qx, anclaY + qy);
                    if (t == null) return false;
                    if (!permitirSolidosEnCeldas && t.HasTile) return false;
                    if (t.LiquidAmount > 0) return false;
                }
                Tile s = Framing.GetTileSafely(anclaX + qx, anclaY + 1);
                if (!EsSuelo(s)) return false;
            }
            return true;
        }

        private static bool EsSuelo(Tile tile)
        {
            return tile != null && tile.HasTile && Main.tileSolid[tile.TileType] && tile.TileType != TileID.Trees;
        }

        /// <summary>v6.241 — El primer suelo con aire encima (5 tiles: el
        /// altar y el libro) que haya en la columna a la altura del jugador
        /// (de 12 tiles arriba a 24 abajo); -1 si no hay ninguno.</summary>
        private static int FilaDeCueva(int tx, int filaJugador, int limite)
        {
            int desde = Math.Max(25, filaJugador - 12);
            int hasta = Math.Min(limite - 1, filaJugador + 24);
            int aire = 0;
            for (int y = desde; y <= hasta; y++)
            {
                if (EsSuelo(Main.tile[tx, y]))
                {
                    if (aire >= 5) return y;
                    aire = 0;
                }
                else aire++;
            }
            return -1;
        }

        /// <summary>v6.51.0 — DISPARA LA LLEGADA (la letra: «no hay
        /// cráteres ni caída… mucha bruma hasta el punto de que no se
        /// pueda ver cómo el grimorio aparece»): el MAR DE BRUMA nace
        /// DIRECTO sobre el punto elegido (32–64 tiles a un lado del
        /// destinatario, la superficie de esa columna) — crece 3 s
        /// (nadie ve NADA), al pico engendra al Grimorio Dormido DENTRO
        /// (RegistrarLlegada) y luego se disipa solo. NI UNA TILE se
        /// toca: el mapa queda INTACTO.</summary>
        private static bool DispararLlegada(Player p)
        {
            // v6.50.118 — el punto sigue CERCA DEL JUGADOR (la letra): la
            /// bruma abre a la vista de su destinatario.
            Vector2 destino = PuntoDeImpacto(p);

            // EL MAR DE BRUMA nace sobre el punto (la escena entera la
            // dirige BrumaDeLlegadaProyectil — sin cometa, sin vuelo).
            int idx = Projectile.NewProjectile(new EntitySource_Misc("LaLlegada"),
                destino.X, destino.Y - 60f, 0f, 0f,
                ModContent.ProjectileType<Projectiles.BrumaDeLlegadaProyectil>(),
                0, 0f, p.whoAmI, 0f, destino.X / 1000f, destino.Y / 1000f);
            // v6.241 — SIN RANURA NO HAY LLEGADA: el cielo no marca a nadie
            // (antes el nombre quedaba servido aunque la bruma no naciera
            // y los caminos automáticos no volvían a intentarlo).
            if (idx < 0 || idx >= Main.maxProjectiles) return false;

            // EL AVISO DEL CIELO — PRIVADO: solo el destinatario siente
            // que el mundo va a cambiar de página (SP: pantalla; MP: su
            // chat).
            EcoRed.AnunciarAlPortador(p, "Mods.AethonModPrueba.Caida.CometaCae",
                new Color(150, 60, 220));
            return true;
        }

        // ================================================================
        //  EL PICO DE LA BRUMA — la llegada entrega el libro (lo llama la
        //  escena: BrumaDeLlegadaProyectil al llegar a su momento)
        // ================================================================

        /// <summary>v6.51.0 — Registra LA LLEGADA y engendra al Grimorio
        /// Dormido DENTRO de la bruma (solo AUTORIDAD). EL NOMBRE YA NO
        /// SE ESCRIBE en GivenName (la letra: al pasar el cursor debe
        /// decir «El Grimorio Dormido», no el nombre del jugador): la
        /// identidad del pacto viaja en ai[1] + la pendiente.</summary>
        public static void RegistrarLlegada(Vector2 destino, int idxJugador)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (idxJugador < 0 || idxJugador >= Main.maxPlayers) return;
                Player p = Main.player[idxJugador];
                if (p == null || !p.active || string.IsNullOrEmpty(p.name)) return;

                var sys = ModContent.GetInstance<LaCaidaSistema>();
                if (sys == null) return;

                // SIN DUPLICADOS: un grimorio por jugador (la marca de la
                // noche ya frenó el segundo cometa — esto frena lo exótico).
                if (sys.CaidasPendientes.Exists(c => c != null && c.Jugador == p.name)) return;

                sys.CaidasPendientes.Add(new CaidaPendiente
                {
                    X = destino.X,
                    Y = destino.Y,
                    Jugador = p.name
                });

                // EL LIBRO FLOTANDO EN SU BRUMA — EXACTO EN EL PUNTO de la
                // pendiente (v6.51.1: la cura de los DOS GRIMORIOS — el
                // libro nace donde el reconciliador lo BUSCA; flota solo:
                // noGravity + noTileCollide + su bobbing propio)… y JAMÁS
                // dos: si YA vive uno cerca, el cielo no insiste.
                // v6.140 — LA CURA DEL FANTASMA DEL ALTAR (la letra:
                // «solapando el altar hay otro grimorio, aunque este es
                // invisible y solo se hace visible cuando el grimorio
                // que tiene el jugador lo devora»): un libro YA VIVO en
                // el MUNDO (cualquier rincón, no solo el radar del
                // bobbing) es EL libro de ESTA era — el cielo NUNCA
                // engendra un segundo Dormido mientras uno espere a su
                // destinatario. El fantasma solapado era UN SEGUNDO
                // Dormido nacido de una segunda bruma (la Tinta o el
                // failsave del vecino pisando la primera noche).
                if (BuscarLibroCerca(destino.X, destino.Y) != null) return;
                // v6.241 — UN LIBRO POR DESTINATARIO (antes: un solo libro
                // en todo el mundo — el segundo jugador nuevo se quedaba sin
                // el suyo aquí, y el reconciliador lo reengendraba 120 ticks
                // después SOBRE el altar del primero). El libro que frena
                // la llegada es el que ya espera a ESTE destinatario.
                for (int iL = 0; iL < Main.maxNPCs; iL++)
                {
                    NPC nL = Main.npc[iL];
                    if (nL != null && nL.active &&
                        nL.type == ModContent.NPCType<NPCs.GrimorioDormido>() &&
                        EsElDestinatario(nL, p))
                        return;   // ya hay UN libro esperando a este destinatario
                }

                // v6.97 — EL ALTAR DEBAJO (la letra: «el grimorio ya
                //     aparezca CON EL ALTAR DEBAJO en la llegada»): el
                //     libro dormido flota SOBRE SU ALTAR DE CONSAGRACIÓN —
                //     el que le enseñará al portador el camino del
                //     Despertar (consagrar armas y materiales con
                //     esencias del Eterno).
                // v6.137 — EL LIBRO ENCIMA DEL ALTAR (la letra: «cuando
                // el grimorio llega al mundo la primera vez, este
                // aparece encima del altar, o sea arriba a unos pixeles
                // por encima, no solapando el altar que es lo que hace
                // actualmente»): el libro nace con SU BASE ~40 px por
                // encima de la CIMA del altar recién colocado — flotando
                // sobre su trono, jamás clavado dentro de las velas.
                int cimaAltar = ColocarElAltarDeLaLlegada(destino, out int xAncla, out bool altarYaEstaba);
                // v6.137 — y el altar de la llegada ES EL ACTIVO del
                // mundo (la ley del altar único: el primero que trae el
                // cometa).
                float yLibro;
                float xLibro = destino.X;
                if (cimaAltar >= 0)
                {
                    yLibro = cimaAltar * 16f - 40f - 21f;  // cima − 40px − media altura del libro
                    // v6.240 — el libro nace centrado sobre el altar que
                    // PRENDIÓ (si el terreno pidió un anclaje vecino, el
                    // mueble ya no está bajo el punto exacto).
                    xLibro = (xAncla + 1) * 16f;
                    // v6.248 — y también sobre el altar QUE YA ESTABA (la
                    // llegada que cae al lado de un altar no coloca otro:
                    // hasta hoy su libro flotaba sobre el punto de la bruma,
                    // a un lado del mueble). El altar viejo no se registra
                    // otra vez: el activo del mundo no cambia de dueño.
                    if (!altarYaEstaba)
                        global::AethonModPrueba.Content.Systems.AltarUnicoSistema.Registrar(xAncla, cimaAltar);
                }
                else
                {
                    yLibro = destino.Y - 60f;
                }

                int npcIdx = NPC.NewNPC(new EntitySource_Misc("LaLlegada"),
                    (int)xLibro, (int)yLibro,
                    ModContent.NPCType<NPCs.GrimorioDormido>(), 0, 0f, idxJugador);
                NPC libro = (npcIdx >= 0 && npcIdx < Main.maxNPCs) ? Main.npc[npcIdx] : null;
                if (libro != null && libro.active)
                {
                    // v6.51.0 — SIN GivenName: el hover dice «El Grimorio
                    // Dormido» (la identidad la lleva ai[1] + la pendiente).
                    libro.netUpdate = true;
                    DifundirLibro(libro);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>v6.51.0 — ¿ES EL DESTINATARIO de este libro? (la
        /// identidad del pacto SIN GivenName: el índice vivo de ai[1]…
        /// o el nombre de la PENDIENTE que espera junto al libro — la
        /// revalidación de la AUTORIDAD para la toma y la devoración).</summary>
        public static bool EsElDestinatario(NPC libro, Player p)
        {
            try
            {
                if (libro == null || !libro.active || p == null || !p.active) return false;
                if (string.IsNullOrEmpty(p.name)) return false;

                // EL ÍNDICE VIVO (ai[1] viaja en el SyncNPC — el
                // reconciliador lo refresca en cada reconexión).
                int idx = (int)libro.ai[1];
                // v6.241 — EN EL SERVIDOR MANDA EL NOMBRE: el índice es
                // un asiento, y un asiento lo ocupa otro jugador cuando
                // el primero se va. Solo en un jugador (sin asientos
                // que cambien) el índice basta.
                if (idx == p.whoAmI && Main.netMode != 2) return true;

                // EL NOMBRE DE LA PENDIENTE (la palabra escrita en el
                // mundo: el libro espera JUNTO a ella).
                var sys = ModContent.GetInstance<LaCaidaSistema>();
                if (sys == null) return false;
                // v6.241 — la ventana del reconciliador (±96/±140 px): el libro flota sobre su
                // altar, a unos 130 px de la pendiente que lo trajo.
                return sys.CaidasPendientes.Exists(c => c != null && c.Jugador == p.name &&
                    Math.Abs(c.X - libro.Center.X) <= 96f &&
                    Math.Abs(c.Y - libro.Center.Y) <= 140f);
            }
            catch { return false; }
        }

        /// <summary>v6.51.0 — ¿EL PODER DEL GRIMORIO YA VIVE EN ESTE
        /// MUNDO? (la puerta de los drops de Esencia Corrupta: «en el
        /// momento en el que el grimorio hace su aparición en el mundo,
        /// su poder se filtra entre las realidades»).</summary>
        public bool ElPoderViveAqui()
        {
            try
            {
                // LA LLEGADA ocurrió aquí (alguien ya la vivió o la está
                // esperando).
                if (_cayoEnEsteMundo.Count > 0) return true;
                foreach (var c in CaidasPendientes)
                    if (c != null && !string.IsNullOrEmpty(c.Jugador)) return true;
                // …o un Grimorio Dormido espera en este mundo.
                int tipo = ModContent.NPCType<NPCs.GrimorioDormido>();
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n != null && n.active && n.type == tipo) return true;
                }
                return false;
            }
            catch { return false; }
        }

        /// <summary>El reconciliador: pendientes sin libro vivo + destinatarios que entraron tarde reciben su libro igual.</summary>
        private static void ReconciliarPendientes()
        {
            try
            {
                var sys = ModContent.GetInstance<LaCaidaSistema>();
                if (sys == null) return;
                for (int i = sys.CaidasPendientes.Count - 1; i >= 0; i--)
                {
                    var pendiente = sys.CaidasPendientes[i];
                    if (pendiente == null || string.IsNullOrEmpty(pendiente.Jugador)) { sys.CaidasPendientes.RemoveAt(i); continue; }

                    NPC libro = BuscarLibroCerca(pendiente.X, pendiente.Y);
                    int idx = IndiceDeJugador(pendiente.Jugador);
                    if (libro == null)
                    {
                        // El destinatario está conectado y su libro no vive:
                        // el cráter no puede quedar huérfano (desconexión a
                        // media caída, mundo recargado… el libro REGRESA).
                        if (idx >= 0) RevivirLibro(pendiente);
                        continue;
                    }

                    // El índice vivo cambió (reconexión): el libro aprende
                    // el nuevo (la ventana de diálogo compara por NOMBRE —
                    // esto mantiene el respaldo ai[1] fresco).
                    if (idx >= 0 && (int)libro.ai[1] != idx)
                    {
                        libro.ai[1] = idx;
                        libro.netUpdate = true;
                        DifundirLibro(libro);
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        // ================================================================
        //  v6.97 — EL ALTAR DE LA LLEGADA (la letra: «el grimorio ya
        //  aparezca con el altar debajo en la llegada»): el libro dormido
        //  flota SOBRE el ALTAR DE LA CONSAGRACIÓN — la mesa nace PUESTA
        //  (la de siempre se fabrica; esta llega con la escena). Nada de
        //  cráteres: UNA tile de 2×3 que descansa en el suelo del punto.
        // ================================================================

        /// <summary>Coloca el ALTAR DE LA CONSAGRACIÓN debajo del punto
        /// de la llegada (centrado bajo el libro, descansando sobre la
        /// primera tile sólida de esa columna). Si ya vive un altar ahí,
        /// no se apila (la llegada es una por jugador por mundo).</summary>
        /// <summary>v6.137 — devuelve la fila (tile) MÁS ALTA del altar
        /// colocado (-1 si no se colocó): la llegada la usa para nacer
        /// el libro POR ENCIMA de la cima — jamás solapado. v6.240 —
        /// <paramref name="xAncla"/> es la columna del ancla que prendió
        /// (-1 si no prendió ninguna): el libro nace centrado sobre ESE
        /// altar. v6.248 — <paramref name="altarYaEstaba"/> dice que el
        /// altar no se colocó: ya había uno al lado del punto y el libro
        /// nace centrado sobre él.</summary>
        private static int ColocarElAltarDeLaLlegada(Vector2 destino, out int xAncla, out bool altarYaEstaba)
        {
            xAncla = -1;
            altarYaEstaba = false;
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return -1;
                int tipoAltar = ModContent.TileType
                    <global::AethonModPrueba.Content.Tiles.AltarDeOfrendasBloque>();
                int tx = (int)(destino.X / 16f);

                // LA FILA DEL SUELO: la primera tile SÓLIDA bajo el punto
                // (el altar descansa sobre ella).
                int suelo = -1;
                int y0 = Math.Max(10, (int)(destino.Y / 16f) - 2);
                int limite = Main.maxTilesY - 40;
                for (int y = y0; y < limite; y++)
                {
                    Tile t = Main.tile[tx, y];
                    if (EsSuelo(t)) { suelo = y; break; }
                }
                if (suelo < 0) return -1;

                // ¿YA HAY UN ALTAR AQUÍ? (no se apilan altares).
                for (int dx = -4; dx <= 5; dx++)
                {
                    for (int dy = -5; dy <= 1; dy++)
                    {
                        Tile t = Framing.GetTileSafely(tx + dx, suelo + dy);
                        if (t.HasTile && t.TileType == (ushort)tipoAltar)
                        {
                            // v6.248 — EL ALTAR QUE YA ESTABA: el libro nace
                            // centrado sobre ÉL (la letra: «aparece encima del
                            // altar»), igual que sobre el que acaba de llegar.
                            // Se busca la esquina superior izquierda del mueble
                            // caminando por sus propias celdas.
                            int hx = tx + dx, hy = suelo + dy;
                            while (hy > 0 && EsCeldaDelAltar(hx, hy - 1, tipoAltar)) hy--;
                            while (hx > 0 && EsCeldaDelAltar(hx - 1, hy, tipoAltar)) hx--;
                            // Solo si queda a la vista del punto (cuatro tiles
                            // o menos): la ventana de la toma en multijugador
                            // (±96 px alrededor del libro) sigue abrazando al
                            // punto de la bruma. Más lejos, como siempre.
                            if (Math.Abs((hx + 1) * 16f - destino.X) > 64f) return -1;
                            xAncla = hx;
                            altarYaEstaba = true;
                            return hy;
                        }
                    }
                }

                // LA COLOCACIÓN: el 2×3 centrado bajo el libro, con su
                // base descansando en el suelo (el origen de la casa es
                // (0,2): la celda ancla es la fila BAJA del mueble). Se
                // prueban el anclaje de siempre y sus VECINOS (v6.240: un
                // paso a cada lado y hacia arriba — antes solo subía en la
                // misma columna, y un escalón del terreno a un lado del
                // punto dejaba el mueble sin apoyo para siempre) y se
                // VERIFICA que el altar haya quedado vivo antes de cantar
                // victoria.
                int ax = tx - 1;
                // v6.242 — DOS PASADAS: la primera, como siempre (la
                // tierra y la piedra no se tocan). Si NINGÚN anclaje
                // prendió, la segunda despeja también los SÓLIDOS de
                // las celdas del anclaje: EL ALTAR TIENE QUE LLEGAR (la
                // letra de la llegada). Cofres, plataformas y puertas
                // nunca se tocan: no son tiles sólidas.
                for (int pasada = 0; pasada <= 1; pasada++)
                foreach (var (pasoX, pasoY) in AnclajesDelAltar)
                {
                    int anclaX = ax + pasoX;
                    int anclaY = suelo - 1 + pasoY;
                    if (anclaY < 12) continue;

                    // v6.241 — LA HIERBA DEL ESCALÓN: en una ladera de
                    // escalones cada columna tiene su suelo una fila más
                    // arriba y la hierba (una tile que se corta) ocupa
                    // una celda del mueble. Solo se retiran las tiles
                    // CORTABLES (hierba, flores, antorchas) de las seis
                    // celdas del 2×3; la tierra y la piedra no se
                    // tocan.
                    for (int qx = 0; qx <= 1; qx++)
                    {
                        for (int qy = -2; qy <= 0; qy++)
                        {
                            Tile tQ = Framing.GetTileSafely(anclaX + qx, anclaY + qy);
                            if (tQ.HasTile && Main.tileCut[tQ.TileType])
                                WorldGen.KillTile(anclaX + qx, anclaY + qy, false, false, true);
                            // v6.241 — EL ÁRBOL EN MEDIO: un tronco o un cactus (árbol, palmera
                            // o árbol de setas) que ocupa una celda del mueble se
                            // tala desde esa celda hacia arriba. La tierra y la
                            // piedra siguen sin tocarse.
                            else if (tQ.HasTile && EsTronco(tQ.TileType))
                            {
                                for (int ty = anclaY + qy; ty > anclaY + qy - 40; ty--)
                                {
                                    Tile tT = Framing.GetTileSafely(anclaX + qx, ty);
                                    if (!tT.HasTile || !EsTronco(tT.TileType)) break;
                                    WorldGen.KillTile(anclaX + qx, ty, false, false, true);
                                }
                            }
                        }
                    }
                    // v6.242 — LA SEGUNDA PASADA DESPEJA LOS SÓLIDOS (solo
                    // cuando la primera ya fracasó en todos los anclajes
                    // y el apoyo de este es de verdad).
                    if (pasada == 1 && AltarPuedeForzarse(anclaX, anclaY, tipoAltar, true))
                    {
                        for (int kx = 0; kx <= 1; kx++)
                            for (int ky = -2; ky <= 0; ky++)
                            {
                                Tile tS = Framing.GetTileSafely(anclaX + kx, anclaY + ky);
                                if (tS.HasTile && Main.tileSolid[tS.TileType])
                                    WorldGen.KillTile(anclaX + kx, anclaY + ky, false, false, true);
                            }
                    }
                    WorldGen.PlaceTile(anclaX, anclaY, tipoAltar, true, false);

                    // ¿Quedó vivo? (escaneo ANCHO: la celda de origen y
                    // sus alrededores — el altar mide 2×3).
                    int arriba = -1, abajo = -1;
                    for (int dx = 0; dx <= 1; dx++)
                    {
                        for (int dy = -4; dy <= 2; dy++)
                        {
                            Tile t = Framing.GetTileSafely(anclaX + dx, anclaY + dy);
                            if (t.HasTile && t.TileType == (ushort)tipoAltar)
                            {
                                if (arriba < 0 || anclaY + dy < arriba) arriba = anclaY + dy;
                                if (anclaY + dy > abajo) abajo = anclaY + dy;
                            }
                        }
                    }
                    // v6.242 — EL PLAN B (LA COLOCACIÓN FORZADA): hay
                    // terrenos honrados (celdas libres, apoyo sólido)
                    // donde el ancla heredada del estilo rechaza el
                    // altar — los diagnósticos del arnés lo vieron:
                    // 63 anclajes rebotados con apoyo de hierba. Si el
                    // intento normal no prendió, la casa valida por su
                    // cuenta y vuelve a colocarlo FORZADO; si tampoco
                    // prende, el bucle sigue como siempre.
                    if (arriba < 0 && AltarPuedeForzarse(anclaX, anclaY, tipoAltar))
                    {
                        // v6.242 — LA ESCRITURA DIRECTA (el mismo mecanismo
                        // que TileObject.Place, sin su validación): el
                        // ancla heredada del estilo rechaza terrenos
                        // honrados y ni el PlaceTile forzado los acepta.
                        // Las seis celdas del 2×3 con el marco del objeto
                        // (estilo 0, marco 0: el marco vivo lo suma el
                        // motor al dibujar — ver AnimateTile). Los offsets
                        // locales salen de CoordinateWidth 17 y
                        // CoordinateHeights {16, 16, 18}.
                        int[] marcoX = new int[2] { 0, 17 };
                        int[] marcoY = new int[3] { 0, 16, 32 };
                        for (int fx = 0; fx <= 1; fx++)
                            for (int fy = 0; fy <= 2; fy++)
                            {
                                Tile t = Main.tile[anclaX + fx, anclaY - 2 + fy];
                                t.HasTile = true;
                                t.TileType = (ushort)tipoAltar;
                                t.TileFrameX = (short)marcoX[fx];
                                t.TileFrameY = (short)marcoY[fy];
                            }
                        WorldGen.SquareTileFrame(anclaX, anclaY, true);
                        for (int dx2 = 0; dx2 <= 1; dx2++)
                            for (int dy2 = -4; dy2 <= 2; dy2++)
                            {
                                Tile t2 = Framing.GetTileSafely(anclaX + dx2, anclaY + dy2);
                                if (t2.HasTile && t2.TileType == (ushort)tipoAltar)
                                {
                                    if (arriba < 0 || anclaY + dy2 < arriba) arriba = anclaY + dy2;
                                    if (anclaY + dy2 > abajo) abajo = anclaY + dy2;
                                }
                            }
                        if (Main.dedServ && arriba >= 0) System.Console.WriteLine("[diag] FORZADO prendió en (" + anclaX + "," + arriba + ")");
                    }

                    if (arriba >= 0)
                    {
                        xAncla = anclaX;
                        // EL ALTAR CAMINA POR EL CABLE (MP: la sección de
                        // tiles nueva se sincroniza a todas las pantallas).
                        if (Main.netMode == NetmodeID.Server)
                        {
                            int alto = abajo - arriba + 1;
                            NetMessage.SendData(MessageID.TileSquare, -1, -1, null,
                                Math.Max(6, alto + 2), anclaX - 2, arriba - 2);
                        }
                        // v6.165 — EL MAPA APRENDE EL ALTAR (la letra:
                        // «el altar sigue sin aparecer en el mapa, no se
                        // ve»): el minimapa solo repinta la región que
                        // marcan mapMin/mapMax (el IL de DrawToMap, la
                        // lección v6.117) — un mueble colocado por
                        // CÓDIGO no dispara NINGUNA actualización.
                        // LA CURA: la región de repintado se AMPLÍA al
                        // rectángulo del altar y updateMap se enciende
                        // — el mapa lo pinta con su MapEntry al frame
                        // siguiente.
                        try
                        {
                            int rx0 = Math.Max(0, anclaX - 2), ry0 = Math.Max(0, arriba - 2);
                            int rx1 = Math.Min(Main.maxTilesX - 1, anclaX + 3);
                            int ry1 = Math.Min(Main.maxTilesY - 1, abajo + 3);
                            if (!Main.updateMap)
                            {
                                Main.mapMinX = rx0; Main.mapMaxX = rx1;
                                Main.mapMinY = ry0; Main.mapMaxY = ry1;
                            }
                            else
                            {
                                Main.mapMinX = Math.Min(Main.mapMinX, rx0);
                                Main.mapMaxX = Math.Max(Main.mapMaxX, rx1);
                                Main.mapMinY = Math.Min(Main.mapMinY, ry0);
                                Main.mapMaxY = Math.Max(Main.mapMaxY, ry1);
                            }
                            Main.updateMap = true;
                        }
                        catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
                        // v6.137 — LA CIMA DEL ALTAR: la fila más alta
                        // del mueble colocado — la llegada nace el libro
                        // POR ENCIMA, jamás solapado.
                        return arriba;
                    }
                }
                return -1;   // ningún anclaje prendió — sin altar
            }
            catch { return -1; }
        }

        /// <summary>v6.248 — ¿Esta celda es del altar de la consagración?</summary>
        private static bool EsCeldaDelAltar(int x, int y, int tipoAltar)
        {
            Tile t = Framing.GetTileSafely(x, y);
            return t.HasTile && t.TileType == (ushort)tipoAltar;
        }

        /// <summary>v6.240 — LOS ANCLAJES QUE PRUEBA LA LLEGADA, del más
        /// cercano al más lejano: el de siempre (apoyado en el suelo, bajo
        /// el punto) y sus vecinos — tres pasos a cada lado y hasta cuatro
        /// filas arriba (las cuatro alturas que ya probaba la v6.238).</summary>
        private static readonly System.ValueTuple<int, int>[] AnclajesDelAltar = CrearAnclajesDelAltar();

        private static System.ValueTuple<int, int>[] CrearAnclajesDelAltar()
        {
            var lista = new List<System.ValueTuple<int, int>>();
            // v6.242 — TRES COLUMNAS, PERO POR DISTANCIA DE VERDAD: el orden
            // antiguo (|dy|·10 + |dx|) probaba TODA la fila del suelo (hasta
            // ±3 columnas del punto) antes de subir UNA sola fila: en un
            // escalón ganaba un anclaje lejano y plano en vez del cercano y
            // elevado, y el altar acababa hasta 4 columnas del punto (fuera
            // de la ventana que limpia el mundo entre casos del arnés).
            // Ahora gana el MÁS CERCANO: primero la distancia real (dx²+dy²),
            // y en el empate el plano (|dy| menor) y la izquierda (dx menor).
            for (int dx = -3; dx <= 3; dx++)
                   for (int dy = -4; dy <= 4; dy++)
                    lista.Add((dx, dy));
            lista.Sort((a, b) => ((a.Item1 * a.Item1 + a.Item2 * a.Item2) * 32
                + Math.Abs(a.Item2) * 4 + a.Item1)
                .CompareTo((b.Item1 * b.Item1 + b.Item2 * b.Item2) * 32
                + Math.Abs(b.Item2) * 4 + b.Item1));
            return lista.ToArray();
        }

        // ================================================================
        //  LA TOMA — «extender la mano» (el clic del destinatario)
        // ================================================================

        /// <summary>
        /// EL LIBRO SE ENTREGA (solo AUTORIDAD — SP, host y server): valida,
        /// da el Grimorio del Eterno, marca al portador, apaga la pendiente,
        /// dice su primera palabra y despide al libro dormido. Llamado por
        /// GrimorioDormido.OnChatButtonClicked en SP/host y por el pedido
        /// EcoRed.MsgTomarCaida en MP dedicado.
        /// </summary>
        public static void TomarElLibro(NPC libro, Player p)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (libro == null || !libro.active || p == null || !p.active) return;

                // LA REVALIDACIÓN DE LA CASA (el chequeo del cliente no
                // basta — un cliente modificado no fabrica grimorios).
                // v6.51.0 — la identidad por ai[1]/pendiente (SIN
                // GivenName: el hover dice «El Grimorio Dormido»).
                if (!EsElDestinatario(libro, p)) return;
                if (TieneGrimorio(p)) return;

                // EL LIBRO NACE DE LA AUTORIDAD (sin drops fantasma): si el
                // inventario no tiene hueco, QuickSpawnItem lo posa en el
                // suelo a sus pies — el pacto nunca pierde el libro.
                p.QuickSpawnItem(p.GetSource_Misc("LaCaida"),
                    ModContent.ItemType<Content.Weapons.GrimorioEterno>(), 1);

                // LA MARCA (la copia de la AUTORIDAD; la del .plr la trae la
                // dádiva EcoRed.MsgTomarCaida en el cliente).
                p.GetModPlayer<Players.JugadorDeFragmentos>().CaidaRecibida = true;
                // v6.50.125 — y ESTE mundo queda servido para este nombre
                // (cierra también las pendientes nacidas antes de la lista:
                // mundos viejos con libros tomados hoy no repiten mañana).
                RegistrarCaidaDelMundo(p.name);

                // LA PENDIENTE SE APAGA (la llegada cumple su cuento).
                // v6.240 — POR EL NOMBRE del que toma: la ventana de ±64 px
                // alrededor del centro del libro no la alcanzaba (el libro
                // flota a 130 px del punto de la pendiente: cima del altar
                // − 40 − media altura, o a 81 px si no hubo altar) y la
                // pendiente sobrevivía a su propia toma — el reconciliador
                // volvía a engendrar el libro sobre el altar.
                QuitarPendienteDe(p.name);

                // v6.51.0 — EL LUGAR QUEDA LIMPIO (la letra: «el lugar
                // donde estaba queda limpio sin bruma sin rastro de cómo
                // llegó»): cualquier bruma de la llegada que aún viva
                // junto al libro se disipa YA.
                DisiparBrumaDeLaLlegada(libro.Center);

                // LA PRIMERA PALABRA — directa a los PENSAMIENTOS (LibreriaDeEcos,
                // morada): «Por fin.»
                EcoRed.HablarAlPortador(p, "Mods.AethonModPrueba.Caida.PrimerPensamiento",
                    new Color(178, 110, 236), rugido: true, escala: 0.72f, prioridad: true);

                // v6.97 — EL MANDATO DEL ALTAR (la letra: «una vez que el
                //     grimorio sea recogido este diga que hay que darles
                //     ofrendas consagradas en el altar con esencias del
                //     eterno para ayudarlo a despertar»): la vieja nota
                //     larga de la ventana de Progresión murió — ahora ESTO
                //     lo dice el propio Eterno, a los ~4 s de la toma.
                {
                    var sysMandato = ModContent.GetInstance<LaCaidaSistema>();
                    if (sysMandato != null)
                        sysMandato._mandatos.Add((p.whoAmI, 240));
                }

                // EL LIBRO SE MARCHA (su cita terminó).
                libro.active = false;
                if (Main.netMode == NetmodeID.Server)
                {
                    Terraria.NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, libro.whoAmI);
                    // LA DÁDIVA viaja al cliente del portador (marca su
                    // .plr + la sensación local del pacto).
                    EcoRed.OtorgarCaida(p);
                    // EL HOST tiene pantalla propia (la dádiva por cable no
                    // vuelve a él: su copia del portador ya quedó marcada
                    // arriba — mismo proceso, mismo Player).
                    if (!Main.dedServ) SensacionDelPacto(p);
                }
                else
                {
                    // SP puro: la sensación es toda local.
                    SensacionDelPacto(p);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>
        /// v6.50.122 — LA DEVORACIÓN DEL DOBLE (la letra: «si tienes uno
        /// en el inventario, el del inventario hace lo mismo que le hace
        /// a los jefes en la primera muerte, se lo come y lo devora como
        /// si fuera un jefe»). La cierra GrimorioDormido a los 200 t del
        /// festín (solo AUTORIDAD): marca el alma (el cielo no vuelve a
        /// insistir), apaga la pendiente, suelta la VOZ del Eterno por
        /// los PENSAMIENTOS (EcoRed) y despide al doble.
        /// </summary>
        public static void DevorarLibroCaido(NPC libro, Player p)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (libro == null || !libro.active) return;

                // LA PENDIENTE SE APAGA (el doble ya cumplió su cuento).
                // v6.240 — por el nombre del destinatario (la distancia no
                // basta: ver la toma); sin destinatario vivo, la ventana
                // antigua alrededor del libro.
                if (p != null && p.active && !string.IsNullOrEmpty(p.name)) QuitarPendienteDe(p.name);
                // v6.242 — SIN JUGADOR VIVO, EL LIBRO SABE SU NOMBRE: la ai[1]
                // del libro guarda el asiento de su destinatario y su nombre
                // apaga SU pendiente; la ventana por cercanía queda de último
                // recurso (antes podía llevarse la pendiente de OTRO jugador
                // que durmiera cerca del libro devorado).
                else if (libro.ai[1] >= 0f && libro.ai[1] < Main.maxPlayers &&
                    !string.IsNullOrEmpty(Main.player[(int)libro.ai[1]].name))
                    QuitarPendienteDe(Main.player[(int)libro.ai[1]].name);
                else QuitarPendiente(libro.Center);

                if (p != null && p.active)
                {
                    // LA MARCA DEL ALMA: el cielo no vuelve a insistir con
                    // quien ya carga su grimorio — la regla 1-por-alma vive
                    // en la posesión Y en la toma… y el devorado TAMBIÉN
                    // cuenta: esta fue SU caída.
                    p.GetModPlayer<Players.JugadorDeFragmentos>().CaidaRecibida = true;
                    // v6.50.125 — y ESTE mundo queda servido para este
                    // nombre (el silenciador por-mundo de la letra .125).
                    RegistrarCaidaDelMundo(p.name);

                    // LA VOZ DEL ETERNO — directa a los PENSAMIENTOS
                    // (LibreriaDeEcos, morada): el libro comenta SU festín.
                    EcoRed.HablarAlPortador(p, "Mods.AethonModPrueba.Caida.Devorado",
                        new Color(178, 110, 236), rugido: true, escala: 0.72f, prioridad: true);
                }

                // LA SENSACIÓN DEL TRAGO (la máquina con pantalla).
                if (!Main.dedServ)
                {
                    Terraria.Audio.SoundEngine.PlaySound(
                        SoundID.Item113.WithPitchOffset(-0.45f), libro.Center);
                    for (int i = 0; i < 22; i++)
                    {
                        Dust d = Dust.NewDustPerfect(libro.Center, DustID.Shadowflame,
                            new Vector2(Main.rand.NextFloat(-2.6f, 2.6f),
                                Main.rand.NextFloat(-3.4f, 0.4f)), 160,
                            new Color(110, 40, 170), 0.9f);
                        d.noGravity = true;
                    }
                }

                // EL DOBLE SE MARCHA (su cita terminó en la boca del Eterno).
                libro.active = false;
                if (Main.netMode == NetmodeID.Server)
                {
                    Terraria.NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, libro.whoAmI);
                    // LA MARCA del .plr del cliente (la dádiva por cable —
                    // el trago también se siente allá).
                    if (p != null && p.active)
                        EcoRed.OtorgarCaida(p);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>
        /// v6.50.117 — LA MANO EXTENDIDA (MP dedicado): el cliente del
        /// destinatario clicó «Extender la mano» — este es el brazo server
        /// de EcoRed.MsgTomarCaida. Busca SU libro (por nombre, cerca de
        /// él) y corre la toma completa de la AUTORIDAD.
        /// </summary>
        public static void AtenderManoExtendida(Player p)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (p == null || !p.active || string.IsNullOrEmpty(p.name)) return;

                // SU libro: el Grimorio Dormido que porta su nombre, el más
                // cercano (estaba hablando con él — a un paso del clic).
                int tipo = ModContent.NPCType<NPCs.GrimorioDormido>();
                NPC libro = null;
                float mejor = float.MaxValue;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || n.type != tipo) continue;
                    if (!EsElDestinatario(n, p)) continue;   // v6.51.0 — SIN GivenName
                    float d = n.DistanceSQ(p.Center);
                    if (d < mejor) { mejor = d; libro = n; }
                }
                if (libro == null || mejor > 2600f * 2600f) return;

                TomarElLibro(libro, p);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>Apaga las pendientes cuyo destinatario es este nombre (v6.240:
        /// la toma y la devoración saben QUIÉN cerró su libro — la geometría no
        /// hace falta y nunca se lleva la pendiente de otro jugador).</summary>
        private static void QuitarPendienteDe(string nombre)
        {
            try
            {
                if (string.IsNullOrEmpty(nombre)) return;
                var sys = ModContent.GetInstance<LaCaidaSistema>();
                if (sys == null) return;
                for (int i = sys.CaidasPendientes.Count - 1; i >= 0; i--)
                {
                    var c = sys.CaidasPendientes[i];
                    if (c != null && c.Jugador == nombre) sys.CaidasPendientes.RemoveAt(i);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>Apaga la pendiente cuyo libro vive cerca de este punto (la toma consumó la caída).</summary>
        public static void QuitarPendiente(Vector2 punto)
        {
            try
            {
                var sys = ModContent.GetInstance<LaCaidaSistema>();
                if (sys == null) return;
                for (int i = sys.CaidasPendientes.Count - 1; i >= 0; i--)
                {
                    var c = sys.CaidasPendientes[i];
                    if (c == null) { sys.CaidasPendientes.RemoveAt(i); continue; }
                    if (Math.Abs(c.X - punto.X) <= 64f && Math.Abs(c.Y - punto.Y) <= 64f)
                        sys.CaidasPendientes.RemoveAt(i);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>v6.50.125 — Registra que ESTE mundo ya le dio su caída a
        /// este nombre (lo llaman el disparo, la toma y la devoración — la
        /// última cierra también los mundos viejos cuyas pendientes nacieron
        /// antes de esta lista).</summary>
        public static void RegistrarCaidaDelMundo(string nombre)
        {
            try
            {
                if (string.IsNullOrEmpty(nombre)) return;
                var sys = ModContent.GetInstance<LaCaidaSistema>();
                if (sys != null) sys._cayoEnEsteMundo.Add(nombre);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        // ================================================================
        //  v6.51.0 — LA PURGA DE LA VIEJA ERA + LA LIMPIEZA DE LA LLEGADA
        // ================================================================

        /// <summary>v6.51.0 — LA PURGA (al cargar mundos de la .128-.130):
        /// en las coordenadas de los VIEJOS ALTARES mueren la TILE DORADA,
        /// LA TILE DE BRUMA y los COLMILLOS del centro (el fondo de
        /// obsidiana se queda: es el suelo ya). Los cráteres abiertos
        /// TAMBIÉN se quedan (la tierra ya movida es historia: LA LLEGADA
        /// no daña NADA NUEVO, pero no rellena el pasado). Solo
        /// AUTORIDAD.</summary>
        private static void PurgarLaViejaEra(List<System.ValueTuple<int, int>> viejos)
        {
            try
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return;
                if (viejos == null || viejos.Count == 0) return;

                int tipoDorada = ModContent.TileType
                    <global::AethonModPrueba.Content.Tiles.AltarDeLaCaida>();
                int tipoBruma = ModContent.TileType
                    <global::AethonModPrueba.Content.Tiles.AltarDeBrumaBloque>();

                foreach (var (x, y) in viejos.ToArray())
                {
                    if (x < 10 || y < 10 || x >= Main.maxTilesX - 10 ||
                        y >= Main.maxTilesY - 10) continue;
                    bool toco = false;
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        for (int dy = -9; dy <= 3; dy++)
                        {
                            int tx = x + dx, ty = y + dy;
                            if (tx < 10 || ty < 10 || tx >= Main.maxTilesX - 10 ||
                                ty >= Main.maxTilesY - 10) continue;
                            Tile t = Main.tile[tx, ty];
                            if (t == null || !t.HasTile) continue;

                            // LA TILE DORADA Y LA TILE DE BRUMA: mueren SIN
                            // soltar nada (la bruma colocada era un
                            // vestigio de la vieja caída).
                            if (t.TileType == tipoDorada || t.TileType == tipoBruma)
                            {
                                WorldGen.KillTile(tx, ty, noItem: true);
                                toco = true;
                                continue;
                            }

                            // LOS COLMILLOS DE LA GARGANTA (.128: columnas
                            // de obsidiana SOBRE el fondo): caen — el
                            // centro queda vacío. El PEDERAL (dy ≥ 0: el
                            // piso de obsidiana) se queda.
                            if (dy <= -2 && t.TileType == TileID.Obsidian)
                            {
                                WorldGen.KillTile(tx, ty, noItem: true);
                                toco = true;
                            }
                        }
                    }
                    if (toco && Main.netMode == NetmodeID.Server)
                        NetMessage.SendTileSquare(-1, x - 4, y - 10, 9, 15);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>v6.51.0 — LA BRUMA DE LA LLEGADA SE DISIPA: la toma del
        /// libro limpia su sitio («sin bruma sin rastro»).</summary>
        private static void DisiparBrumaDeLaLlegada(Vector2 punto)
        {
            try
            {
                int tipo = ModContent.ProjectileType<Projectiles.BrumaDeLlegadaProyectil>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || pr.type != tipo) continue;
                    if (pr.Center.DistanceSQ(punto) > 400f * 400f) continue;
                    pr.Kill();
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>v6.50.125 — LA PÁGINA EN BLANCO también blanquea el cielo
        /// de ESTE mundo: ¿estaba este nombre entre los que ya vivieron su
        /// caída aquí? (true si había algo que borrar — para el aviso).</summary>
        public static bool OlvidarCaidaDelMundo(string nombre)
        {
            try
            {
                if (string.IsNullOrEmpty(nombre)) return false;
                var sys = ModContent.GetInstance<LaCaidaSistema>();
                return sys != null && sys._cayoEnEsteMundo.Remove(nombre);
            }
            catch { return false; }
        }

        /// <summary>La sensación del pacto (la máquina del portador): el sonido del libro + su bruma violeta.</summary>
        private static void SensacionDelPacto(Player p)
        {
            if (Main.dedServ || p == null) return;
            try
            {
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item113.WithPitchOffset(-0.3f), p.Center);
                for (int i = 0; i < 18; i++)
                {
                    Dust d = Dust.NewDustPerfect(p.Center, DustID.PurpleTorch,
                        new Vector2(Main.rand.NextFloat(-2.2f, 2.2f),
                            Main.rand.NextFloat(-3f, 0.6f)), 180,
                        new Color(150, 70, 220), 0.85f);
                    d.noGravity = true;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }

        /// <summary>La dádiva llegó al cliente (EcoRed.MsgTomarCaida): marca local del .plr + sensación.</summary>
        public static void RecibirDadiva()
        {
            try
            {
                var sp = Main.LocalPlayer?.GetModPlayer<Players.JugadorDeFragmentos>();
                if (sp != null) sp.CaidaRecibida = true;
                SensacionDelPacto(Main.LocalPlayer);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LaCaidaSistema", exRegistro); }
        }
    }
}
