using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.GameContent;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  LLEGADADELDIOSSISTEMA — v6.249 — LA LLEGADA DE AETHON SELLADO EN
    //  MULTIJUGADOR (la letra: «al tocar el buff de mundo interior entonces
    //  el mundo cambiaría con el tiempo corriendo hacia adelante sin
    //  importar si es de día o de noche, en caso de ser de noche se hace de
    //  día y el sol se pone en el centro de la pantalla; en caso de ser de
    //  día transcurre una noche completa y al llegar el nuevo día el sol se
    //  pone en el centro de la pantalla, aparecerá el bioma que usamos para
    //  las oleadas de hambre y Aethon Sellado será invocado entre nubes de
    //  bruma»).
    //
    //  EN UN SERVIDOR EL JUGADOR NO ENTRA AL MUNDO INTERIOR (queda
    //  desactivado): la puerta del altar —las 1000 esencias y el despertar
    //  119— desata esta ESCENA sobre el mundo de Terraria, y la Autoridad
    //  (el servidor, con pantalla o sin ella) la dirige tic a tic:
    //
    //    1. EL TIEMPO CORRE: el reloj del mundo avanza a saltos hasta la
    //       MAÑANA DEL DÍA NUEVO. Si es de noche, se hace de día; si es de
    //       día, transcurre una noche completa y amanece. La luna madura
    //       con la noche que pasa, el amanecer lava la sangre y no clava
    //       un eclipse en el día nuevo. Cada 10 t la Autoridad difunde la
    //       hora (MsgCorrerTiempo): TODAS las pantallas ven el tiempo
    //       correr de verdad (el sol barre el cielo).
    //    2. EL AMANECER: el SOL se pone EN EL CENTRO DE LA PANTALLA (el
    //       sol eclipse de vanilla teñido de morado, dibujado por código
    //       en el mismo lote del cielo, con la masa de bruma del grimorio
    //       cubriéndolo — las dos piezas del ambiente de las oleadas de
    //       hambre). El estado viaja por MsgLlegadaDelDios.
    //    3. EL BIOMA DE LAS OLEADAS DE HAMBRE: el ambiente del festín
    //       (AmbienteOleadaSistema) viste el mundo durante la llegada Y
    //       MIENTRAS VIVA EL DIOS — la luz, la niebla, los astros
    //       prestados y la bruma del grimorio, SIN tocar un solo evento
    //       real del juego.
    //    4. EL DIOS ENTRE BRUMAS: en el pico de la bruma nace Aethon
    //       Sellado (BrumaDeLaInvocacionProyectil — el mar de niebla que
    //       nadie ve nacer), 300 px sobre quien abrió el libro, con su
    //       aviso en el chat.
    //
    //  LA RED: la Autoridad corre la máquina de estados y difunde; los
    //  clientes remotos solo dibujan (el sol del centro, el ambiente). El
    //  ANFITRIÓN (Host & Play: netMode de servidor CON pantalla) corre la
    //  máquina en su propio proceso y se dibuja a sí mismo — no necesita
    //  paquete. En partida de UN JUGADOR nada de esto corre: la puerta
    //  sigue entrando al mundo interior de siempre.
    // ======================================================================
    public class LlegadaDelDiosSistema : ModSystem
    {
        // === LAS FASES ===
        private const byte FQuieta = 0;       // no hay llegada
        private const byte FCorriendo = 1;    // el tiempo corre hacia la mañana
        private const byte FAmanecer = 2;     // el sol en el centro, la bruma y el dios

        /// <summary>El amanecer dura 4 s: el sol sube, la bruma engorda, el dios nace y el sol baja.</summary>
        internal const int RelojDeLaLlegada = 240;

        /// <summary>El pico de la bruma (180 t = 3 s de niebla creciendo): ahí nace el dios.</summary>
        internal const int BrumaListaEn = 180;

        /// <summary>Tope de seguridad del tiempo corriendo (nunca debería llegar: el salto se mide para 180 t).</summary>
        private const int TopeCorriendo = 420;

        private static byte _fase = FQuieta;
        private static int _reloj;
        private static int _jugador = -1;                 // quién abrió el libro
        private static Vector2 _punto;                    // donde nacerá el dios (300 px sobre él)
        private static double _restante, _paso;           // lo que falta de reloj del mundo y su salto por tic

        // === LA COPIA REMOTA (solo clientes) ===
        private static bool _clienteActiva;
        private static byte _clienteFase;

        // === EL SOL DEL CENTRO (cada pantalla que dibuja) ===
        private static float _sol;                        // 0..1 — el fundido del sol del centro

        // === LO QUE EL BANCO Y LA CASA PUEDEN LEER ===
        /// <summary>¿La llegada está en marcha (Autoridad: su estado; cliente remoto: el paquete)?</summary>
        public static bool EnMarcha => ActivaLocal;

        /// <summary>La fase que corre ahora (0 quieta · 1 corriendo · 2 amanecer).</summary>
        public static byte FaseActual => FaseLocal;

        /// <summary>El reloj de la fase que corre (solo tiene sentido en la Autoridad).</summary>
        public static int RelojActual => _reloj;

        /// <summary>El punto donde nacerá el dios (la Autoridad lo fija al abrir el libro).</summary>
        public static Vector2 PuntoActual => _punto;

        /// <summary>¿El ambiente de las oleadas de hambre viste ESTE mundo? (la llegada en marcha o
        /// el dios que llegó sigue vivo — solo en multijugador: en un jugador la puerta entra al
        /// interior y esto jamás se enciende).</summary>
        public static bool Ambientada
        {
            get
            {
                if (Main.netMode == NetmodeID.MultiplayerClient) return _clienteActiva;
                if (_fase != FQuieta) return true;
                return Main.netMode == NetmodeID.Server && HayUnDiosVivo();
            }
        }

        private static bool ActivaLocal => Main.netMode == NetmodeID.MultiplayerClient ? _clienteActiva : _fase != FQuieta;
        private static byte FaseLocal => Main.netMode == NetmodeID.MultiplayerClient ? _clienteFase : _fase;

        // ================================================================
        //  LA PUERTA PIDE LA LLEGADA (solo la Autoridad)
        // ================================================================

        /// <summary>LA PUERTA EN UN SERVIDOR: en vez de parir al dios en el acto, desata la escena —
        /// el tiempo corre hasta la mañana del día nuevo y el dios nace entre brumas. Devuelve false
        /// (y lo dice en el chat) si no puede: quien abrió ya no está, ya hay un dios despierto o ya
        /// hay una llegada corriendo.</summary>
        public static bool PedirLlegada(Player player)
        {
            if (Main.netMode != NetmodeID.Server) return NPCs.AethonSellado.InvocarDesdeLaPuerta(player);
            if (player == null || !player.active || player.dead) return false;
            if (_fase != FQuieta) return false;   // ya hay una llegada: el mundo ya está cambiando
            if (HayUnDiosVivo())
            {
                // v6.252 — A LA MENTE, NADA DE CHAT (la carta: los mensajes
                // del grimorio sellado van a la mente del jugador): el sello
                // ya despierto se lo dice a quien abrió el libro.
                EcoRed.HablarAlPortador(player,
                    "Mods.AethonModPrueba.PilarInterior.YaDespierto", new Color(185, 110, 250));
                return false;
            }
            _jugador = player.whoAmI;
            _punto = new Vector2(player.Center.X, player.Center.Y - 300f);
            _fase = FCorriendo;
            _reloj = 0;
            // CUÁNTO HASTA LA MAÑANA DEL DÍA NUEVO: si es de noche, hasta el amanecer de hoy;
            // si es de día, hasta el amanecer de MAÑANA (la noche completa transcurre).
            _restante = Main.dayTime
                ? (Main.dayLength - Main.time) + Main.nightLength
                : Main.nightLength - Main.time;
            if (_restante < 1.0) _restante = 1.0;
            _paso = Math.Max(90.0, Math.Ceiling(_restante / 180.0));
            EcoRed.AnunciarMundo("Mods.AethonModPrueba.Submundo.AvisoTiempoCorriendo", new Color(200, 160, 255));
            Difundir();
            return true;
        }

        // ================================================================
        //  LA MÁQUINA — cada tic de la Autoridad
        // ================================================================

        public override void PostUpdateWorld()
        {
            if (Main.netMode != NetmodeID.Server) return;
            try { Paso(); }
            catch (Exception exRegistro) { RegistroSistema.Fallo("LlegadaDelDiosSistema", exRegistro); }
        }

        private static void Paso()
        {
            if (_fase == FQuieta) return;
            _reloj++;
            if (_fase == FCorriendo)
            {
                CorrerElTiempo();
                if (_reloj % 10 == 0) MandarLaHora();
                if (_restante <= 0.0)
                {
                    // LA MAÑANA DEL DÍA NUEVO, clavada y limpia.
                    Main.dayTime = true;
                    Main.time = 0.0;
                    Main.bloodMoon = false;
                    Main.eclipse = false;
                    _fase = FAmanecer;
                    _reloj = 0;
                    NacerLaBruma();
                    MandarLaHora();
                    Difundir();
                }
                else if (_reloj > TopeCorriendo) { _fase = FQuieta; _reloj = 0; Difundir(); }
            }
            else if (_fase == FAmanecer)
            {
                if (_reloj == BrumaListaEn)
                {
                    Player p = _jugador >= 0 && _jugador < Main.maxPlayers ? Main.player[_jugador] : null;
                    bool seFue = p == null || !p.active || p.dead;
                    bool nacio = !seFue && NPCs.AethonSellado.InvocarDesdeLaPuerta(p);
                    if (!nacio)
                    {
                        if (seFue) EcoRed.AnunciarMundo("Mods.AethonModPrueba.Submundo.AvisoLlegadaRota", new Color(200, 160, 255));
                        _fase = FQuieta; _reloj = 0; Difundir();   // la bruma se disipa sola
                    }
                }
                if (_reloj >= RelojDeLaLlegada) { _fase = FQuieta; _reloj = 0; Difundir(); }
                else if (_reloj % 30 == 0) Difundir();   // latido: quien entra a media fiesta se entera
            }
        }

        /// <summary>EL RELOJ DEL MUNDO AVANZA A SALTOS (uno por tic de la escena). El salto respeta
        /// las fronteras del día y de la noche: al cruzar el anochecer la luna madura, y al cruzar el
        /// amanecer la sangre se lava y el día nuevo amanece limpio.</summary>
        private static void CorrerElTiempo()
        {
            double salto = Math.Min(_restante, _paso);
            _restante -= salto;
            double t = Main.time + salto;
            if (Main.dayTime)
            {
                if (t < Main.dayLength) { Main.time = t; }
                else
                {
                    t -= Main.dayLength;
                    Main.dayTime = false;
                    Main.moonPhase = (Main.moonPhase + 1) % 8;   // la noche que pasa madura la luna
                    Main.time = Math.Min(t, Main.nightLength - 1.0);
                }
            }
            else
            {
                if (t < Main.nightLength) { Main.time = t; }
                else
                {
                    t -= Main.nightLength;
                    Main.dayTime = true;
                    Main.time = Math.Min(t, 1.0);
                    Main.bloodMoon = false;   // el amanecer lava la sangre
                    Main.eclipse = false;     // y no clava un eclipse en el día nuevo
                }
            }
        }

        /// <summary>EL MAR DE BRUMA sobre el punto del nacimiento: nadie ve cómo llega el dios.</summary>
        private static void NacerLaBruma()
        {
            int idx = Projectile.NewProjectile(new EntitySource_Misc("LaLlegadaDelDios"),
                _punto.X, _punto.Y, 0f, 0f,
                ModContent.ProjectileType<Projectiles.BrumaDeLaInvocacionProyectil>(),
                0, 0f, Main.myPlayer, 0f, _punto.X / 1000f, _punto.Y / 1000f);
            if (idx >= 0 && idx < Main.maxProjectiles) Main.projectile[idx].netUpdate = true;
        }

        // ================================================================
        //  LA RED — la Autoridad difunde, el cliente dibuja
        // ================================================================

        /// <summary>LA HORA que corre: TODAS las pantallas ven el reloj del mundo barriendo el cielo.</summary>
        private static void MandarLaHora()
        {
            ModPacket p = AethonModPrueba.Instance.GetPacket();
            p.Write(EcoRed.MsgCorrerTiempo);
            p.Write(Main.dayTime);
            p.Write(Main.time);
            p.Write((byte)Main.moonPhase);
            p.Write(Main.bloodMoon);
            p.Write(Main.eclipse);
            p.Send();
        }

        /// <summary>EL ESTADO de la llegada (al cambiar de fase y en latidos): los clientes saben
        /// cuándo el sol tiene que ponerse en el centro de su pantalla.</summary>
        private static void Difundir()
        {
            ModPacket p = AethonModPrueba.Instance.GetPacket();
            p.Write(EcoRed.MsgLlegadaDelDios);
            bool activa = _fase != FQuieta;
            p.Write(activa);
            p.Write(_fase);
            p.Send();
        }

        /// <summary>La recepción del estado (solo clientes remotos: el anfitrión corre la máquina en su propio proceso).</summary>
        public static void Recibir(bool activa, byte fase)
        {
            _clienteActiva = activa;
            _clienteFase = fase;
        }

        // ================================================================
        //  EL SOL DEL CENTRO — el fundido de cada pantalla que dibuja
        // ================================================================

        public override void PostUpdateEverything()
        {
            if (Main.dedServ) return;   // sin pantalla no hay sol que fundir (el anfitrión SÍ tiene)
            bool amanecer = ActivaLocal && FaseLocal == FAmanecer;
            float objetivo = amanecer ? 1f : 0f;
            _sol += (objetivo - _sol) * 0.07f;   // sube y baja en ~0,5 s: nada de cortes
            if (_sol < 0.004f) _sol = 0f;
            if (_sol > 0.996f) _sol = 1f;
        }

        /// <summary>EL SOL PUESTO EN EL CENTRO DE LA PANTALLA: el sol eclipse de vanilla (el mismo
        /// que prestan las oleadas de hambre) teñido de morado, dibujado con las dos pasadas de
        /// vanilla (el resplandor y el núcleo) y cubierto por la masa de bruma del grimorio. Corre en
        /// el mismo lote del cielo, junto al dibujo de vanilla — la casa no usa texturas cuadradas
        /// raras: el sprite es EL del juego y el tinte y la bruma son de código.</summary>
        private static void DibujarSolDelCentro(Terraria.On_Main.orig_DrawSunAndMoon orig, Terraria.Main self,
            Main.SceneArea sceneArea, Color moonColor, Color sunColor, float tempMushroomInfluence)
        {
            orig(self, sceneArea, moonColor, sunColor, tempMushroomInfluence);
            if (Main.dedServ || _sol <= 0.01f || Main.gameMenu) return;
            try
            {
                Texture2D sol = TextureAssets.Sun3.Value;   // EL SOL ECLIPSE de vanilla
                float escala = 2.2f * Main.ForcedMinimumZoom * (0.94f + 0.06f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 0.6f));
                float rot = Main.GlobalTimeWrappedHourly * 0.05f;

                // EL CENTRO DE LA PANTALLA (la letra: «el sol se pone en el centro de la pantalla») —
                // el lote del cielo dibuja en coordenadas de escena: el centro menos el corrimiento.
                Vector2 centro = new Vector2(Main.screenWidth, Main.screenHeight) * new Vector2(0.5f, 0.45f)
                    - sceneArea.SceneLocalScreenPositionOffset;

                // LAS DOS PASADAS DE VANILLA (resplandor y núcleo), con el tinte morado de las oleadas.
                float num13 = 1f - tempMushroomInfluence - Main.cloudAlpha * 1.5f * Main.atmo;
                if (num13 < 0f) num13 = 0f;
                float a = num13 * _sol;
                Color tinte = AmbienteOleadaSistema.TinteSolEclipse;
                Color resplandor = new Color((byte)(255f * a), (byte)(tinte.G * a), (byte)(tinte.B * a), (byte)(255f * a));
                Color nucleo = new Color((byte)(tinte.R * a), (byte)(tinte.G * a), (byte)(tinte.B * a), (byte)(tinte.B * a));
                Vector2 origen = sol.Size() / 2f;
                Main.spriteBatch.Draw(sol, centro, null, resplandor, rot, origen, escala, SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(sol, centro, null, nucleo, rot, origen, escala, SpriteEffects.None, 0f);

                // LA MASA DE BRUMA DEL GRIMORIO sobre el sol (la misma de las oleadas de hambre).
                AmbienteOleadaSistema.DibujarBrumaDelAstro(centro, sol.Width * 0.5f * escala, _sol);
            }
            catch (Exception exRegistro) { RegistroSistema.Fallo("LlegadaDelDiosSistema", exRegistro); }
        }

        // ================================================================
        //  LA CARGA Y LA LIMPIEZA (nada de anclas muertas)
        // ================================================================

        public override void Load()
        {
            Terraria.On_Main.DrawSunAndMoon += DibujarSolDelCentro;
        }

        public override void Unload()
        {
            try { Terraria.On_Main.DrawSunAndMoon -= DibujarSolDelCentro; }
            catch (Exception exRegistro) { RegistroSistema.Fallo("LlegadaDelDiosSistema", exRegistro); }
        }

        public override void OnWorldUnload()
        {
            _fase = FQuieta; _reloj = 0; _jugador = -1; _punto = default;
            _restante = 0.0; _paso = 0.0;
            _clienteActiva = false; _clienteFase = FQuieta;
            _sol = 0f;
        }

        // ================================================================
        //  LOS APOYOS
        // ================================================================

        private static bool HayUnDiosVivo()
        {
            int tipo = ModContent.NPCType<NPCs.AethonSellado>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == tipo) return true;
            }
            return false;
        }
    }
}
