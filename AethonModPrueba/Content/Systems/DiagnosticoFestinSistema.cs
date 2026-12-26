using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Net;
using Terraria.Net.Sockets;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  DiagnosticoFestinSistema — v6.185 — EL BANCO DE PRUEBAS DEL FESTÍN
    //  DEL DEVORAMUNDO (v6.184: el banco nació para el pedacito; el
    //  pedacito murió con la letra «lo que sea que hayas hecho con el
    //  festín del Devoramundo bórralo» y el banco se ADAPTA al camino
    //  nuevo: EL DEVORAMUNDO CENA COMO LOS DEMÁS, al <99 % del primer
    //  golpe).
    //
    //  EL BANCO (decompile Main.cs:6038): el servidor dedicado VACÍO jamás
    //  llama Main.Update — «if (Netplay.HasClients)» — el mundo no tickea
    //  sin clientes. LA CURA DEL BANCO: Main.OnTickForThirdPartySoftwareOnly
    //  (el latido del bucle idle, corre SIEMPRE) planta un SOCKET FALSO en
    //  Netplay.Clients[0] → HasClients → Main.Update → el mundo vive → la
    //  escena corre con el camino EXACTO del juego (NPC.SpawnBoss/OnSpawn de
    //  verdad · PreAI de verdad · jugador con el Eterno en la barra).
    //
    //  LAS TRES PRUEBAS:
    //   A — EL DEVORAMUNDO CENA: la cabeza nace cerca del portador, la
    //       cadena se forma, el portador golpea UN segmento (<99 %) → la
    //       ÚLTIMA sección entra en LA PRIMERA CENA (estado 3), el cine
    //       nace y a los 430 t la sección MUERE DE VERDAD y el jefe queda
    //       registrado (JefesDevorados = EaterofWorldsHead).
    //   B — EL LEJOS SIN GOLPE NO CENA: un Devoramundo a 3000 px, sin
    //       daño y sin interacción → NINGUNA cena (el gatillo es el golpe,
    //       no la cercanía).
    //   C — EL DESTRUCTOR SIGUE FUERA: el gusano mecánico golpeado al 98 %
    //       NO cena (la exclusión de la v6.175 vive solo para él).
    //
    //  SOLO con AETHON_FESTIN_PROBE=1 (en partida normal y en el gate
    //  headless diario es un no-op total). El veredicto va al log con el
    //  prefijo [DiagnosticoFestin].
    // ======================================================================
    public class DiagnosticoFestinSistema : ModSystem
    {
        private static int _fase;             // 0=escena · 1=invoca A · 2=golpe A · 3=cine A · 4=lejos B · 5=destructor C · 9=fin
        private static int _ticks;
        private static int _piezasA;
        private static NPC _presaA;
        private static bool _cenaNacio;
        private static bool _cineNacio;
        private static string _veredictoA;
        private static NPC _munecoE1, _munecoE2;
        private static Projectile _estrellaE1, _estrellaE2;
        private static string _veredictoE1, _veredictoE2, _veredictoE3;
        private static NPC _munecoE3;
        private static Projectile _gigante;
        private static readonly System.Collections.Generic.HashSet<int> _fasesVistas = new();
        private static bool _quemaduraE3;
        private static bool _golpeoE3;
        private static bool _novaE3, _zonaE3;      // v6.189: el círculo de bruma y la zona nacieron
        private static bool _vivaTrasElEstallido; // v6.189: la gigante DESAPARECE con la explosión
        private static bool _animEstrellaOk;

        private static void Decir(string linea)
        {
            try { Terraria.ModLoader.Logging.PublicLogger.Error("[DiagnosticoFestin] " + linea); }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("DiagnosticoFestin", exRegistro); }
        }

        private static bool SondaActiva =>
            Main.dedServ &&
            Environment.GetEnvironmentVariable("AETHON_FESTIN_PROBE") == "1";

        public override void OnWorldLoad()
        {
            if (!SondaActiva) return;
            try
            {
                Main.OnTickForThirdPartySoftwareOnly -= TickIdle;
                Main.OnTickForThirdPartySoftwareOnly += TickIdle;
                _fase = 0; _ticks = 0;
                _presaA = null; _cenaNacio = false; _cineNacio = false; _veredictoA = null;
                _fasesVistas.Clear(); _quemaduraE3 = false; _golpeoE3 = false; _gigante = null; _munecoE3 = null;
                _novaE3 = false; _zonaE3 = false; _vivaTrasElEstallido = false;
                Decir("SONDA ACTIVA v6.185 — el banco del festín vive (la cena del Devoramundo al <99 %)");
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("DiagnosticoFestin", exRegistro); }
        }

        /// <summary>EL LATIDO: planta el socket falso UNA vez — el mundo
        /// empieza a tickear y el resto vive en PreUpdateWorld.</summary>
        private static void TickIdle()
        {
            try
            {
                if (Main.netMode != 2 || _fase == 9) return;
                if (Netplay.Clients[0].Socket != null) return;   // ya vive
                Netplay.Clients[0].Socket = new EnchufeFalso();
                Netplay.Clients[0].IsActive = true;
                Decir("SOCKET FALSO plantado — el mundo del banco tickea de verdad");
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("DiagnosticoFestin", exRegistro); }
        }

        public override void PreUpdateWorld()
        {
            if (!SondaActiva || _fase == 9) return;
            try
            {
                _ticks++;
                Player yo = Main.player[0];
                // EL PORTADOR ES INMORTAL (el banco prueba EL FESTÍN, no la pelea)
                if (_fase > 0 && yo != null && yo.active)
                {
                    if (yo.dead) { yo.dead = false; yo.respawnTimer = 0; }
                    if (yo.statLife < 400) yo.statLife = 400;
                    if (yo.statLifeMax < 400) yo.statLifeMax = 400;
                }
                switch (_fase)
                {
                    case 0:
                        if (_ticks < 90) return;   // que el mundo se asiente
                        // === LA ESCENA: un portador de verdad con el Eterno EN LA BARRA ===
                        yo.whoAmI = 0;
                        yo.active = true;
                        yo.dead = false;
                        yo.position = new Vector2(Main.spawnTileX * 16f, (Main.spawnTileY - 6) * 16f);
                        // v6.241 — solo las 50 ranuras de objetos: el
                        // borrado llegaba hasta la 58 y se llevaba por
                        // delante monedas, munición y la papelera.
                        for (int k = 0; k < 50 && k < yo.inventory.Length; k++) yo.inventory[k] = new Item();
                        yo.inventory[0].SetDefaults(ModContent.ItemType
                            <global::AethonModPrueba.Content.Weapons.GrimorioEterno>());
                        var sp = yo.GetModPlayer<Players.JugadorDeFragmentos>();
                        sp.JefesDevorados.Clear();          // la primera cena es del que nunca lo devoró
                        Decir("ESCENA OK: portador en (" + (int)yo.Center.X + "," + (int)yo.Center.Y +
                            ") con el Eterno en la barra — devorados=" + sp.JefesDevorados.Count);

                        // ============================================================
                        //  v6.187 — E0: LA ANIMACIÓN DE LA ESTRELLA FUGAZ (la letra:
                        //  «lo que se ve es la tira yendo de arriba hacia abajo»): el
                        //  banco mira lo que el juego ve — si la animación está
                        //  registrada y qué frame entrega GetItemDrawFrame.
                        // ============================================================
                        try
                        {
                            int tipoE = ModContent.ItemType
                                <global::AethonModPrueba.Content.Items.EstrellaFugazConsagrada>();
                            Decir("E0-paso1: tipo=" + tipoE + " · itemAnimations.Length=" + (Main.itemAnimations == null ? "NULL" : Main.itemAnimations.Length.ToString()));
                            var anim = tipoE >= 0 && Main.itemAnimations != null && tipoE < Main.itemAnimations.Length
                                ? Main.itemAnimations[tipoE] : null;
                            Decir("E0-paso2: animación=" + (anim == null ? "ninguna (UN frame — lo correcto en la v6.187)" : anim.GetType().Name + " (¡debería ser una tira!)"));
                            string info = anim == null ? "ninguna" : anim.GetType().Name;
                            // el servidor NO carga texturas de ítems (el Request da null):
                            // lo que importa — la animación — ya se leyó; el tamaño
                            // del PNG lo vigila el Guardián de Texturas en disco.
                            if (Main.dedServ)
                            {
                                _animEstrellaOk = anim == null;
                                Decir("E0-ESTRELLA: animación=" + info + " · " + (_animEstrellaOk ? "UN FRAME SIN TIRA ✔ (el PNG lo vigila el Guardián)" : "TIRA REGISTRADA ✘"));
                                _fase = 1;
                                _ticks = 0;
                                return;
                            }
                            var texE = ModContent.Request<Microsoft.Xna.Framework.Graphics.Texture2D>(
                                "AethonModPrueba/Content/Items/EstrellaFugazConsagrada",
                                ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
                            var frE = texE.Frame();
                            _animEstrellaOk = anim == null && frE.Height <= 30 && frE.Width <= 30;   // UN frame pequeño = la estrella
                            Decir("E0-ESTRELLA: " + info + " · textura " + texE.Width + "×" + texE.Height +
                                " · frame " + frE.Width + "×" + frE.Height + " · " + (_animEstrellaOk ? "UN FRAME: LA ESTRELLA ✔" : "ALGO DISTINTO ✘"));
                        }
                        catch (System.Exception exE0)
                        {
                            RegistroSistema.Fallo("DiagnosticoFestin.E0", exE0);
                            Decir("E0-ESTRELLA: no se pudo leer la animación — " + exE0.GetType().Name + " · " + exE0.Message
                                + " · " + (exE0.StackTrace ?? "").Split('\n')[0]);
                        }
                        _fase = 1;
                        _ticks = 0;
                        return;

                    case 1:
                    {
                        // === FASE A1: la invocación CERCA — la cadena nace ===
                        if (_ticks < 30) return;
                        Vector2 pos = yo.Center + new Vector2(420f, -240f);
                        NPC.SpawnBoss((int)pos.X, (int)pos.Y, NPCID.EaterofWorldsHead, 0);   // void en este tML
                        NPC cabeza = CabezaMasCercana(yo.Center, 1200f);
                        if (cabeza == null)
                        { Decir("A-FALLO: la cabeza no nació"); _fase = 9; return; }
                        Decir("A-INVOCACIÓN: cabeza whoAmI=" + cabeza.whoAmI + " a " +
                            (int)Vector2.Distance(yo.Center, cabeza.Center) + " px · piezas=" + ContarPiezas());
                        _fase = 2;
                        _ticks = 0;
                        return;
                    }

                    case 2:
                    {
                        // === FASE A2: la cadena se forma (90 t) y EL PRIMER GOLPE ===
                        if (_ticks < 90) return;
                        _piezasA = ContarPiezas();
                        NPC golpeada = CabezaMasCercana(yo.Center, 2600f);
                        if (golpeada == null)
                        { Decir("A-FALLO: no hay cabeza viva al golpear"); _fase = 9; return; }
                        // EL PORTADOR LA PELEA (la interacción de vanilla) y la
                        // deja por debajo del 99 % — el gatillo de la letra.
                        golpeada.playerInteraction[0] = true;
                        golpeada.life = (int)(golpeada.lifeMax * 0.98f);
                        golpeada.netUpdate = true;
                        // LA PRESA ESPERADA: la ÚLTIMA sección viva de la cadena
                        _presaA = UltimaSeccion(golpeada);
                        Decir("A-GOLPE: cabeza whoAmI=" + golpeada.whoAmI + " vida " + golpeada.life + "/" +
                            golpeada.lifeMax + " (" + (100f * golpeada.life / golpeada.lifeMax).ToString("F1") +
                            "%) · piezas=" + _piezasA + " · la presa esperada es la última sección whoAmI=" +
                            (_presaA != null ? _presaA.whoAmI : -1));
                        _fase = 3;
                        _ticks = 0;
                        return;
                    }

                    case 3:
                    {
                        // === FASE A3: EL CINE — 430 t de Primera Cena + margen ===
                        if (_ticks == 5 || _ticks == 60 || _ticks == 200 || _ticks == 470)
                        {
                            NPC enCena = PresaEnCena();
                            bool cine = HayCine();
                            if (!_cenaNacio && enCena != null) _cenaNacio = true;
                            if (!_cineNacio && cine) _cineNacio = true;
                            Decir("A-T+" + _ticks + ": enCena=" + (enCena != null ? enCena.whoAmI.ToString() : "—") +
                                " · cine=" + cine + " · piezas=" + ContarPiezas() +
                                (_presaA != null ? " · presa viva=" + _presaA.active + " vida=" + _presaA.life : ""));
                        }
                        if (_ticks >= 470)
                        {
                            bool presaMurio = _presaA == null || !_presaA.active || _presaA.life <= 0;
                            var spA = yo.GetModPlayer<Players.JugadorDeFragmentos>();
                            bool registrado = spA.JefesDevorados.Contains(NPCID.EaterofWorldsHead);
                            bool exito = _cenaNacio && presaMurio && registrado;
                            _veredictoA = exito
                                ? "A-CENA DEL DEVORAMUNDO ✔ (la sección entró en la cena · murió de verdad · el jefe quedó registrado" + (_cineNacio ? " · el cine nació" : "") + ")"
                                : "A-CENA FALLIDA ✘ (cena=" + _cenaNacio + " · presaMurio=" + presaMurio +
                                  " · registrado=" + registrado + " · piezas " + _piezasA + "→" + ContarPiezas() + ")";
                            Decir(_veredictoA);
                            // LIMPIEZA: el resto del gusano muere para la prueba B
                            MatarDevoramundos();
                            _fase = 4;
                            _ticks = 0;
                        }
                        return;
                    }

                    case 4:
                    {
                        // === FASE B: la invocación LEJOS, SIN GOLPE → NO CENA ===
                        if (_ticks < 30) return;
                        Vector2 lejos = yo.Center + new Vector2(3000f, -300f);
                        lejos.X = Math.Min(lejos.X, (Main.maxTilesX - 10) * 16f);
                        lejos.Y = Math.Max(lejos.Y, 200f);
                        NPC.SpawnBoss((int)lejos.X, (int)lejos.Y, NPCID.EaterofWorldsHead, 0);
                        NPC cabezaB = CabezaMasCercana(lejos, 1200f);
                        Decir("B-INVOCACIÓN a " + (cabezaB != null ? (int)Vector2.Distance(yo.Center, cabezaB.Center) : -1) +
                            " px — SIN golpe, SIN interacción");
                        _fase = 5;
                        _ticks = 0;
                        return;
                    }

                    case 5:
                    {
                        if (_ticks < 150) return;   // la cadena nace y el PreAI corre >100 veces
                        NPC enCenaB = PresaEnCena();
                        Decir(enCenaB == null
                            ? "B-VEREDICTO: EL LEJOS SIN GOLPE NO CENA ✔ (el gatillo es el <99 %, no la cercanía)"
                            : "B-VEREDICTO: EL LEJOS SIN GOLPE CENÓ ✘ (whoAmI=" + enCenaB.whoAmI + ")");
                        MatarDevoramundos();
                        _fase = 6;
                        _ticks = 0;
                        return;
                    }

                    case 6:
                    {
                        // === FASE C: EL DESTRUCTOR golpeado al 98 % NO CENA ===
                        if (_ticks < 30) return;
                        Vector2 pos = yo.Center + new Vector2(420f, -240f);
                        NPC.SpawnBoss((int)pos.X, (int)pos.Y, NPCID.TheDestroyer, 0);
                        NPC destructor = CabezaMasCercana(yo.Center, 1200f, NPCID.TheDestroyer);
                        if (destructor == null)
                        { Decir("C-FALLO: el Destructor no nació"); _fase = 9; return; }
                        destructor.playerInteraction[0] = true;
                        destructor.life = (int)(destructor.lifeMax * 0.98f);
                        destructor.netUpdate = true;
                        Decir("C-INVOCACIÓN: Destructor whoAmI=" + destructor.whoAmI + " golpeado al 98 % · piezas=" +
                            ContarPiezas(NPCID.TheDestroyerBody, NPCID.TheDestroyerTail));
                        _fase = 7;
                        _ticks = 0;
                        return;
                    }

                    case 7:
                    {
                        if (_ticks < 150) return;
                        NPC enCenaC = PresaEnCena(NPCID.TheDestroyer, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail);
                        Decir(enCenaC == null
                            ? "C-VEREDICTO: EL DESTRUCTOR SIGUE FUERA ✔ (golpeado al 98 % y no cena — la exclusión vive solo para él)"
                            : "C-VEREDICTO: EL DESTRUCTOR CENÓ ✘ (whoAmI=" + enCenaC.whoAmI + ")");
                        Decir("FIN DEL FESTÍN — " + (_veredictoA ?? "sin veredicto A"));
                        // v6.185 — LA ESTRELLA DEL GRIMORIO (T6): el banco sigue
                        //     con la IA del ataque básico por despertar.
                        _fase = 10;
                        _ticks = 0;
                        return;
                    }

                    // ============================================================
                    //  v6.185 — E1: LA ESTRELLA AL 120 CONTRA UN MUÑECO
                    // ============================================================
                    case 10:
                    {
                        if (_ticks < 60) return;   // que el Destructor muerto se limpie
                        MatarTodoCosmico();
                        // EL DUEÑO DE PRUEBAS: en el servidor dedicado Main.myPlayer es
                        // el slot 255 — NewProjectile solo escribe los ai[] si
                        // Owner == Main.myPlayer (decompile) y GolpeMotor solo
                        // resuelve si player[owner] está activo. El banco activa al
                        // 255 (fuera del rango de red 0..254: jamás viaja) en el
                        // sitio del portador — así la estrella nace con SU nivel y
                        // el motor de daño puede golpear al muñeco.
                        Player duenoBanco = Main.player[Main.myPlayer];
                        duenoBanco.whoAmI = Main.myPlayer;
                        duenoBanco.active = true;
                        duenoBanco.dead = false;
                        duenoBanco.position = yo.position;
                        duenoBanco.statLife = 400; duenoBanco.statLifeMax = 400;
                        Vector2 posMuneco = yo.Center + new Vector2(300f, 0f);
                        int idxM = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("BancoEstrella"),
                            (int)posMuneco.X, (int)posMuneco.Y, ModContent.NPCType<global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>());
                        if (idxM < 0) { Decir("E1-FALLO: el muñeco no nació"); _fase = 9; return; }
                        _munecoE1 = Main.npc[idxM];
                        _munecoE1.lifeMax = 5000; _munecoE1.life = 5000;
                        _munecoE1.velocity = Vector2.Zero;
                        // LA ESTRELLA al 120, lanzada desde el portador hacia el muñeco
                        Vector2 rumbo = (posMuneco - yo.Center).SafeNormalize(Vector2.UnitX);
                        int idxE = Projectile.NewProjectile(new Terraria.DataStructures.EntitySource_Misc("BancoEstrella"),
                            yo.Center, rumbo * 12f,
                            ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.EstrellaGrimorioProyectil>(),
                            60, 0f, Main.myPlayer, 120f, 4242f, 0f);
                        if (idxE < 0) { Decir("E1-FALLO: la estrella no nació"); _fase = 9; return; }
                        _estrellaE1 = Main.projectile[idxE];
                        Decir("E1-INVOCACIÓN: muñeco whoAmI=" + _munecoE1.whoAmI + " a 300 px · estrella al 120 whoAmI=" + idxE +
                            " · daño=" + Main.projectile[idxE].damage + " · tileCollide=" + Main.projectile[idxE].tileCollide);
                        _fase = 11;
                        _ticks = 0;
                        return;
                    }

                    case 11:
                    {
                        if (_ticks < 60) return;    // vuelo (25 t a 12 px/t) + detonación (28 t) — la Tormenta vive de t≈25 a t≈145
                        bool munecoVivo = _munecoE1 != null && _munecoE1.active;
                        int vida = munecoVivo ? _munecoE1.life : -1;
                        bool golpeo = munecoVivo && _munecoE1.life < _munecoE1.lifeMax;
                        int quemadura = ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>();
                        bool conQuemadura = munecoVivo && _munecoE1.HasBuff(quemadura);
                        bool tormenta = HayTormenta();
                        bool estrellaViva = _estrellaE1 != null && _estrellaE1.active;
                        bool exito = golpeo && conQuemadura && tormenta && !estrellaViva;
                        Decir((exito ? "E1-ESTRELLA 120 ✔" : "E1-ESTRELLA 120 ✘") +
                            " (golpeó=" + golpeo + " vida " + vida + "/" + (munecoVivo ? _munecoE1.lifeMax : -1) +
                            " · quemadura=" + conQuemadura + " · tormenta=" + tormenta + " · estrella viva=" + estrellaViva + ")");
                        if (exito) _veredictoE1 = "E1-ESTRELLA 120 ✔";
                        MatarTodoCosmico();
                        _fase = 12;
                        _ticks = 0;
                        return;
                    }

                    // ============================================================
                    //  v6.185 — E2: LA ESTRELLA AL 0 — GOLPEA Y SE ESFUMA
                    // ============================================================
                    case 12:
                    {
                        if (_ticks < 30) return;
                        // v6.189 — LIMPIAR ANTES DE E2: el muñeco del E1 sigue VIVO a 300 px
                        //     en el MISMO sitio (DummyNegro no muere solo) — la estrella al 0
                        //     golpeaba AL VIEJO primero (foreach) y el veredicto leía al nuevo
                        //     intacto a 5000. E1 y E3 ya limpiaban; E2 no.
                        MatarTodoCosmico();
                        // v6.189 — LA CAUSA RAÍZ DEL E2: el dueño de pruebas (slot 255) se
                        //     APAGA entre pruebas y GolpeMotor exige player[owner].active —
                        //     la estrella moría al llegar al muñeco SIN golpear. Se re-activa
                        //     aquí y en cada disparo del banco.
                        AsegurarDuenoBanco(yo);
                        // v6.189 — LA FAUNA DEL SPAWN: los critters del mundo nuevo (lifeMax=5)
                        //     son GOLPEABLES por la puerta de vanilla (la letra v6.188) — un
                        //     conejo en el corredor interceptaba la estrella al 0 antes del
                        //     muñeco. El banco despeja la fauna alrededor (mundo de pruebas).
                        for (int i = 0; i < Main.maxNPCs; i++)
                        {
                            NPC n = Main.npc[i];
                            if (n != null && n.active && Vector2.Distance(n.Center, yo.Center) < 700f)
                                n.active = false;
                        }
                        // v6.189 — EL PASILLO DEL E2: el mundo del banco NACE vacío en cada
                        //     sandbox (el viejo World.wld murió) y la estrella al 0 vuela RECTA
                        //     con tileCollide — una colina en el spawn la mata antes del muñeco
                        //     (falso negativo de geometría, no del mod). OJO: la del 120 pasa
                        //     porque desde el nivel 100 ignora tiles — esta prueba es la ÚNICA
                        //     que exige el corredor limpio. Se mata TODO tile del corredor
                        //     (HasTile, no SolidTile: las RAMPAS y medios bloques no son
                        //     «sólidas» para SolidTile pero SÍ matan proyectiles — fueron las
                        //     que mataron la estrella a 40 px del muñeco).
                        Point anclaE2 = yo.Center.ToTileCoordinates();
                        for (int dx = -2; dx <= 24; dx++)
                            for (int dy = -4; dy <= 5; dy++)
                            {
                                int tx = anclaE2.X + dx, ty = anclaE2.Y + dy;
                                if (tx < 10 || ty < 10 || tx >= Main.maxTilesX - 10 || ty >= Main.maxTilesY - 10) continue;
                                if (Main.tile[tx, ty].HasTile)
                                    WorldGen.KillTile(tx, ty, noItem: true);
                            }
                        Vector2 posMuneco = yo.Center + new Vector2(300f, 0f);
                        int idxM = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("BancoEstrella"),
                            (int)posMuneco.X, (int)posMuneco.Y, ModContent.NPCType<global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>());
                        if (idxM < 0) { Decir("E2-FALLO: el muñeco no nació"); _fase = 9; return; }
                        _munecoE2 = Main.npc[idxM];
                        _munecoE2.lifeMax = 5000; _munecoE2.life = 5000;
                        _munecoE2.velocity = Vector2.Zero;
                        _munecoE2.noGravity = true;   // v6.189: sin caída — el muñeco se queda EN la línea de fuego
                        _munecoE2.noTileCollide = true;
                        // v6.189 — LA PUNTERÍA REAL: NewNPC centra y asienta al muñeco (quedó
                        //     22 px fuera de la línea teórica) y su IA lo re-asienta cada tick.
                        //     La estrella al 0 vuela RECTA: se apunta al CENTRO REAL del muñeco
                        //     ya nacido, no a la posición teórica.
                        Vector2 rumbo = (_munecoE2.Center - yo.Center).SafeNormalize(Vector2.UnitX);
                        int idxE = Projectile.NewProjectile(new Terraria.DataStructures.EntitySource_Misc("BancoEstrella"),
                            yo.Center, rumbo * 12f,
                            ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.EstrellaGrimorioProyectil>(),
                            60, 0f, Main.myPlayer, 0f, 777f, 0f);
                        if (idxE < 0) { Decir("E2-FALLO: la estrella no nació"); _fase = 9; return; }
                        _estrellaE2 = Main.projectile[idxE];
                        Decir("E2-INVOCACIÓN: estrella al 0 whoAmI=" + idxE + " · tileCollide=" + Main.projectile[idxE].tileCollide
                            + " · muñeco en (" + (int)_munecoE2.Center.X + "," + (int)_munecoE2.Center.Y + ")"
                            + " · estrella en (" + (int)_estrellaE2.Center.X + "," + (int)_estrellaE2.Center.Y + ")");
                        _fase = 13;
                        _ticks = 0;
                        return;
                    }

                    case 13:
                    {
                        // v6.189 — EL FORENSE DEL VUELO (E2): tras cuatro bancos sin
                        //     veredicto, el caso se instrumenta TICK A TICK — la estrella
                        //     al 0 vuela RECTA (sin seguimiento) y muere sin golpear; se
                        //     imprime su vida, posición, velocidad y distancia al muñeco
                        //     mientras vive. El diagnóstico de la geometría, no la adivinanza.
                        if (_ticks % 15 == 0 && _ticks > 0 && _ticks < 120)
                        {
                            bool estrellaOn = _estrellaE2 != null && _estrellaE2.active;
                            bool munecoOn = _munecoE2 != null && _munecoE2.active;
                            Decir("E2-T+" + _ticks + ": estrella=" + (estrellaOn ? "viva (" +
                                (int)_estrellaE2.Center.X + "," + (int)_estrellaE2.Center.Y + ") vel=" +
                                _estrellaE2.velocity.Length().ToString("0.0") : "MUERTA") +
                                " · muñeco=" + (munecoOn ? "vivo (" + (int)_munecoE2.Center.X + "," +
                                (int)_munecoE2.Center.Y + ")" : "MUERTO") +
                                (estrellaOn && munecoOn ? " · distancia=" +
                                (int)Vector2.Distance(_estrellaE2.Center, _munecoE2.Center) : ""));
                        }
                        if (_munecoE2 != null && _munecoE2.active && _estrellaE2 != null && _estrellaE2.active)
                        {
                            _munecoE2.position = new Vector2(_munecoE2.position.X,
                                _estrellaE2.Center.Y - _munecoE2.height * 0.5f);
                            _munecoE2.velocity = Vector2.Zero;
                        }
                        if (_ticks < 120) return;   // vuelo + contacto
                        bool munecoVivo = _munecoE2 != null && _munecoE2.active;
                        bool golpeo = munecoVivo && _munecoE2.life < _munecoE2.lifeMax;
                        bool tormenta = HayTormenta();
                        bool estrellaViva = _estrellaE2 != null && _estrellaE2.active;
                        bool exito = golpeo && !tormenta && !estrellaViva;
                        Decir((exito ? "E2-ESTRELLA 0 ✔ (golpea y se esfuma, sin explosión)" : "E2-ESTRELLA 0 ✘") +
                            " (golpeó=" + golpeo + " vida " + (munecoVivo ? _munecoE2.life : -1) +
                            " · tormenta=" + tormenta + " · estrella viva=" + estrellaViva + ")");
                        if (exito) _veredictoE2 = "E2-ESTRELLA 0 ✔";
                        // v6.186 — LA GIGANTE ROJA (T-J): la secuencia entera
                        _fase = 14;
                        _ticks = 0;
                        return;
                    }

                    // ============================================================
                    //  v6.186 → v6.189 — E3: LA GIGANTE ROJA (la secuencia de la letra:
                    //  nace en 24 ticks y es gigante 5 s → implosión 1 s → frenesí 5 s
                    //  (daño masivo) → ondas 3 s → crece 26 ticks y ESTALLA: la estrella
                    //  muere ahí (la letra de la v6.189), nace el círculo de bruma y la
                    //  zona de daño con la quemadura del vacío de 10 s)
                    // ============================================================
                    case 14:
                    {
                        if (_ticks < 30) return;
                        MatarTodoCosmico();
                        Vector2 posMuneco = yo.Center + new Vector2(160f, 0f);
                        int idxM = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("BancoGigante"),
                            (int)posMuneco.X, (int)posMuneco.Y, ModContent.NPCType<global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>());
                        if (idxM < 0) { Decir("E3-FALLO: el muñeco no nació"); _fase = 9; return; }
                        _munecoE3 = Main.npc[idxM];
                        _munecoE3.lifeMax = 400000; _munecoE3.life = 400000;
                        _munecoE3.velocity = Vector2.Zero;
                        int idxG = Projectile.NewProjectile(new Terraria.DataStructures.EntitySource_Misc("BancoGigante"),
                            yo.Center, Vector2.Zero,
                            ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.GiganteRojaProyectil>(),
                            60, 0f, Main.myPlayer, 0f, 560f, 0f);
                        if (idxG < 0) { Decir("E3-FALLO: la gigante no nació"); _fase = 9; return; }
                        _gigante = Main.projectile[idxG];
                        Decir("E3-INVOCACIÓN: la Gigante Roja nace (whoAmI=" + idxG + " · daño del frenesí=" +
                            Main.projectile[idxG].ai[1] + ") · muñeco 400.000 de vida a 160 px");
                        _fase = 15;
                        _ticks = 0;
                        return;
                    }

                    case 15:
                    {
                        // las estaciones de la secuencia (300 + 60 + 300 + 180 + 26 = 866 t; la bruma vive
                        // hasta 938 y la zona hasta 962 → se miran a 880; a 900 la estrella ya no debe existir)
                        if (_ticks == 60 || _ticks == 200 || _ticks == 330 || _ticks == 500 || _ticks == 700 || _ticks == 855 || _ticks == 880 || _ticks == 900)
                        {
                            bool viva = _gigante != null && _gigante.active;
                            int fase = viva ? (int)_gigante.ai[2] : -1;
                            long vida = _munecoE3 != null && _munecoE3.active ? _munecoE3.life : -1;
                            int quemadura = ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>();
                            bool conQuemadura = _munecoE3 != null && _munecoE3.active && _munecoE3.HasBuff(quemadura);
                            Decir("E3-T+" + _ticks + ": giganteViva=" + viva + " fase=" + fase +
                                " · muñeco vida=" + vida + " · quemadura=" + conQuemadura);
                            if (viva) _fasesVistas.Add(fase);
                            if (conQuemadura) _quemaduraE3 = true;
                            // la marca PEGAJOSA del golpe (el muñeco de pruebas restaura
                            // su vida: al final puede volver a lifeMax — lo que cuenta es
                            // que la gigante lo hirió en alguna estación)
                            if (_munecoE3 != null && _munecoE3.active && vida < _munecoE3.lifeMax) _golpeoE3 = true;
                            // v6.189 — EL CÍRCULO DE BRUMA y LA ZONA nacen con el estallido (y ninguna
                            //     onda StyleNova de textura: la de vanilla aplicaba la quemadura normal)
                            if (_ticks == 880)
                            {
                                int tipoNova = ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.BrumaNovaGiganteProyectil>();
                                int tipoZona = ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.ZonaEstallidoGiganteProyectil>();
                                foreach (Projectile pr in Main.ActiveProjectiles)
                                {
                                    if (!pr.active) continue;
                                    if (pr.type == tipoNova) _novaE3 = true;
                                    if (pr.type == tipoZona) _zonaE3 = true;
                                }
                                Decir("E3-T+880: círculo de bruma=" + _novaE3 + " · zona de daño=" + _zonaE3);
                            }
                            if (_ticks >= 900 && viva) _vivaTrasElEstallido = true;
                        }
                        if (_ticks >= 1000)
                        {
                            bool murio = _gigante == null || !_gigante.active;
                            bool golpeo = _golpeoE3;
                            // v6.187 — la secuencia nueva: 0 gigante · 1 encoge · 2 frenesí ·
                            //     3 ondas · 4 crece-y-estalla (la explosión vive en la 4)
                            bool todasLasFases = _fasesVistas.Contains(0) && _fasesVistas.Contains(1)
                                && _fasesVistas.Contains(2) && _fasesVistas.Contains(3) && _fasesVistas.Contains(4);
                            // v6.189: además la bruma y la zona deben haber nacido y la estrella no
                            //     puede seguir viva tras el estallido (el cuadrado de la v6.188)
                            bool exito = golpeo && _quemaduraE3 && murio && todasLasFases && _novaE3 && _zonaE3 && !_vivaTrasElEstallido;
                            _veredictoE3 = exito ? "E3-GIGANTE ROJA ✔" : "E3-GIGANTE ROJA ✘";
                            Decir(_veredictoE3 + " (golpeó=" + golpeo + " · quemadura=" + _quemaduraE3 +
                                " · murió=" + murio + " · fases vistas=" + string.Join(",", _fasesVistas) +
                                " · bruma=" + _novaE3 + " · zona=" + _zonaE3 + " · viva tras el estallido=" + _vivaTrasElEstallido + ")");
                            Decir("FIN DEL BANCO — " + (_veredictoA ?? "sin veredicto A") + " · " +
                                (_veredictoE1 ?? "E1 sin veredicto") + " · " + (_veredictoE2 ?? "E2 sin veredicto") +
                                " · " + (_veredictoE3 ?? "E3 sin veredicto"));
                            MatarTodoCosmico();
                            _fase = 9;
                            try { Main.player[Main.myPlayer].active = false; }
                            catch (System.Exception exCierre) { RegistroSistema.Fallo("DiagnosticoFestin.Cierre", exCierre); }
                            // v6.185 — EL BANCO CIERRA EL SERVIDOR (el gate headless
                            //     queda autónomo: sin matar por timeout — tML guarda
                            //     el mundo y sale con «Saving before exit...»).
                            try { Netplay.Disconnect = true; }
                            catch (System.Exception exCierre) { RegistroSistema.Fallo("DiagnosticoFestin.Cierre", exCierre); }
                        }
                        return;
                    }
                }
            }
            catch (System.Exception exRegistro)
            {
                RegistroSistema.Fallo("DiagnosticoFestin", exRegistro);
                Decir("FALLO DEL BANCO: " + exRegistro.GetType().Name + " — " + exRegistro.Message);
                _fase = 9;
                try { Netplay.Disconnect = true; }
                        catch (System.Exception exCierre) { RegistroSistema.Fallo("DiagnosticoFestin.Cierre", exCierre); }
            }
        }

        /// <summary>La cabeza viva más cercana a un punto (del tipo pedido).</summary>
        private static NPC CabezaMasCercana(Vector2 centro, float radio, int tipo = NPCID.EaterofWorldsHead)
        {
            NPC mejor = null;
            float mejorD = radio * radio;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active || n.type != tipo) continue;
                float d = n.Center.DistanceSQ(centro);
                if (d < mejorD) { mejorD = d; mejor = n; }
            }
            return mejor;
        }

        /// <summary>Las piezas vivas del EoW (o del tipo que se pida).</summary>
        private static int ContarPiezas(int cuerpo = NPCID.EaterofWorldsBody, int cola = NPCID.EaterofWorldsTail)
        {
            int n = 0;
            int cabeza = cuerpo == NPCID.EaterofWorldsBody ? NPCID.EaterofWorldsHead : NPCID.TheDestroyer;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC nPC = Main.npc[i];
                if (nPC == null || !nPC.active) continue;
                if (nPC.type == cabeza || nPC.type == cuerpo || nPC.type == cola) n++;
            }
            return n;
        }

        /// <summary>La ÚLTIMA sección viva del gusano (la regla de la casa
        /// v6.154 — la que debe cenar).</summary>
        private static NPC UltimaSeccion(NPC cabeza)
        {
            if (cabeza == null) return null;
            NPC ultima = cabeza;
            float mejor = -1f;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (n.type != NPCID.EaterofWorldsHead && n.type != NPCID.EaterofWorldsBody &&
                    n.type != NPCID.EaterofWorldsTail) continue;
                if (n.Center.DistanceSQ(cabeza.Center) > 2600f * 2600f) continue;
                float d = n.Center.DistanceSQ(cabeza.Center);
                if (d > mejor) { mejor = d; ultima = n; }
            }
            return ultima;
        }

        /// <summary>¿Alguna pieza (de los tipos pedidos) está en LA PRIMERA CENA (estado 3)?</summary>
        private static NPC PresaEnCena(int tipo = NPCID.EaterofWorldsHead,
            int cuerpo = NPCID.EaterofWorldsBody, int cola = NPCID.EaterofWorldsTail)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (n.type != tipo && n.type != cuerpo && n.type != cola) continue;
                if (n.TryGetGlobalNPC<Globals.FaucesGlobalNPC>(out var g) &&
                    g.DevorarEstado == Globals.FaucesGlobalNPC.ESTADO_PRIMERA_CENA) return n;
            }
            return null;
        }

        /// <summary>¿Vive alguna Tormenta Nebular (la transformación del 100+)?</summary>
        private static bool HayTormenta()
        {
            int tipo = ModContent.ProjectileType
                <global::AethonModPrueba.Content.Projectiles.Cosmic.TormentaNebularProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == tipo) return true;
            }
            return false;
        }

        /// <summary>EL DUEÑO DE PRUEBAS, SIEMPRE VIVO (v6.189): en el servidor
        /// dedicado Main.myPlayer es el slot 255 y GolpeMotor solo resuelve si
        /// player[owner] está ACTIVO — el servidor lo despawnea entre pruebas
        /// (nadie lo sostiene) y el golpe moría en silencio (E2 fallaba con la
        /// estrella MURIENDO al llegar al muñeco sin tocar su vida). El banco
        /// lo re-activa antes de CADA disparo, en el sitio del portador.</summary>
        private static void AsegurarDuenoBanco(Player yo)
        {
            Player duenoBanco = Main.player[Main.myPlayer];
            duenoBanco.whoAmI = Main.myPlayer;
            duenoBanco.active = true;
            duenoBanco.dead = false;
            duenoBanco.position = yo.position;
            duenoBanco.statLife = 400; duenoBanco.statLifeMax = 400;
        }

        /// <summary>Limpieza del banco: los muñecos, las tormentas y las
        /// estrellas hijas mueren (sin cine) para la prueba siguiente.</summary>
        private static void MatarTodoCosmico()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == ModContent.NPCType<global::AethonModPrueba.Content.NPCs.MunecoNegroNPC>())
                    n.active = false;
            }
            int[] tipos =
            {
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.TormentaNebularProyectil>(),
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.MagnetarProyectil>(),
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.EnanaBlancaProyectil>(),
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Cosmic.EstrellaMuertaProyectil>(),
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.EstrellaGrimorioProyectil>(),
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.GiganteRojaProyectil>(),
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.BrumaNovaGiganteProyectil>(),
                ModContent.ProjectileType<global::AethonModPrueba.Content.Projectiles.Grimorio.ZonaEstallidoGiganteProyectil>(),
            };
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active) continue;
                foreach (int t in tipos) if (p.type == t) { p.active = false; break; }
            }
        }

        /// <summary>¿Vive el proyectil del cine (PrimeraCenaProyectil)?</summary>
        private static bool HayCine()
        {
            int tipoCine = ModContent.ProjectileType
                <global::AethonModPrueba.Content.Projectiles.Sombras.PrimeraCenaProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == tipoCine) return true;
            }
            return false;
        }

        /// <summary>Limpieza entre pruebas: todo el EoW muere normal (sin cena).</summary>
        private static void MatarDevoramundos()
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (n.type != NPCID.EaterofWorldsHead && n.type != NPCID.EaterofWorldsBody &&
                    n.type != NPCID.EaterofWorldsTail) continue;
                if (n.TryGetGlobalNPC<Globals.FaucesGlobalNPC>(out var g)) g.DevorarEstado = 2;
                n.active = false;
            }
        }
    }

    /// <summary>EL SOCKET FALSO DEL BANCO: un ISocket conectado para
    /// siempre que no dice nada — el servidor cree que hay un cliente y
    /// Main.Update tickea el mundo (decompile Main.cs:6038: el bucle idle
    /// solo actualiza con Netplay.HasClients).</summary>
    public class EnchufeFalso : ISocket
    {
        public void Close() { }
        public bool IsConnected() => true;
        public void Connect(RemoteAddress address) { }
        public void AsyncSend(byte[] data, int offset, int size, SocketSendCallback callback, object state = null) { }
        public void AsyncReceive(byte[] data, int offset, int size, SocketReceiveCallback callback, object state = null) { }
        public bool IsDataAvailable() => false;
        public void SendQueuedPackets() { }
        public bool StartListening(SocketConnectionAccepted callback) => true;
        public void StopListening() { }
        public RemoteAddress GetRemoteAddress() => null;
    }
}
