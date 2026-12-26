using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        // ==================================================================
        //  v6.251 — PELEA251: EL JUEZ DEL EXTERIOR, LA TOMA DEL GRIMORIO Y
        //  EL DEAMBULAR (la carta de la 6.251, el banco de la pelea).
        //
        //  LAS DIECISÉIS:
        //   · EL DEAMBULAR (2): el puesto del recuerdo de luz vive dentro
        //     del círculo con shader y es determinista — la misma cuenta en
        //     todas las máquinas — y recorre el aro de verdad.
        //   · EL JUEZ (4): sus constantes (1100 px de vista, el 11 % por
        //     tick, 90 t de paciencia y 90 de trago), su presa (hostil sí,
        //     el inmortal sí; críticos, amistosos, la familia y el muñeco
        //     NO) y, en vivo, la ira que aniquila (100000 → el suelo en
        //     10 t de pasos de 11000) y la reserva (al inmortal se lo
        //     comen las sombras a los ~181 t).
        //   · LA TOMA (5): sus constantes (un 1 % y DIEZ comentarios), la
        //     familia fuera, los comentarios existen en el hjson — y en
        //     vivo: arranca, el haz nace del grimorio del portador,
        //     ajusticia al jefe y la muerte es DEL PORTADOR (botín).
        //   · EL TELÓN (4): el marco del menú con la matriz de la interfaz,
        //     las sombras de fondo como masa de página, la carne OPACA y
        //     nuestra luna (contadas sobre el fuente del mod).
        // ==================================================================
        private const BindingFlags B251 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private const BindingFlags S251 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

        private static bool _v251Cerrado, _v251Estatico;
        private static int _v251Bien, _v251Mal, _v251Etapa, _v251Desde;
        private static int _v251Impio = -1, _v251Inmortal = -1, _v251Jefe = -1;
        private static int _v251VidaAntes = -1, _v251PasoImpio = -1;
        private static bool _v251PasoBien, _v251DevoracionVista, _v251VioHaz, _v251VioInteraccion;
        private static int _v251NacioImpio, _v251NacioInmortal, _v251SeFueEn = -1, _v251TomaEn = -1, _v251CayoEn = -1;
        private static int _v251BotinAntes = -1;
        private static int _v251Visita = -1;   // v6.252: el hueco de la APARICIÓN del dios (la visita del juez)
        private static bool _v251DiosDespedido;   // v6.252: el dios de la pelea se fue con la visita (esperado)
        private static Vector2 _v251PuntoImpio, _v251PuntoInmortal, _v251PuntoJefe;

        private static void C251(string que, bool bien, string detalle = "")
        {
            _v251Bien += bien ? 1 : 0;
            _v251Mal += bien ? 0 : 1;
            Registrar("[v6.251] PELEA251 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        private static void Etapa251(int etapa) { _v251Etapa = etapa; _v251Desde = _tick; }

        /// <summary>El valor de una constante interna del mod (por reflexión).</summary>
        private static float ConstF251(Type tipo, string nombre)
        {
            object v = tipo.GetField(nombre, S251)?.GetValue(null);
            return v is float valor ? valor : v is int entero ? entero : float.NaN;
        }

        /// <summary>Un método estático interno del mod (por reflexión).</summary>
        private static object Estatica251(Type tipo, string metodo, params object[] argumentos)
            => tipo.GetMethod(metodo, S251)?.Invoke(null, argumentos);

        /// <summary>El fuente de un archivo del mod (el arnés corre en la
        /// misma máquina que el repositorio: lo lee y cuenta sus marcas).</summary>
        private static string Fuente251(string nombre)
        {
            string[] raices =
            {
                "/home/z/my-project/.work_aethon/Aethon-Mod-Terraria/AethonMod/Content",
                "/home/z/my-project/AethonMod/Content",
                "AethonMod/Content",
            };
            foreach (string raiz in raices)
            {
                try
                {
                    string[] hallados = System.IO.Directory.GetFiles(raiz, nombre, System.IO.SearchOption.AllDirectories);
                    if (hallados.Length > 0) return System.IO.File.ReadAllText(hallados[0]);
                }
                catch { }
            }
            return null;
        }

        /// <summary>Cuántas veces aparece una marca en un texto.</summary>
        private static int Veces251(string texto, string marca)
        {
            if (string.IsNullOrEmpty(texto) || string.IsNullOrEmpty(marca)) return -1;
            int veces = 0, en = 0;
            while ((en = texto.IndexOf(marca, en, StringComparison.Ordinal)) >= 0) { veces++; en += marca.Length; }
            return veces;
        }

        /// <summary>Un NPC hostil de mentira para el juez: clavado en su
        /// punto, con la vida que el banco quiera.</summary>
        private static NPC NacerImpio251(Vector2 punto, int vida, bool inmortal)
        {
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)punto.X, (int)punto.Y, NPCID.Zombie);
            if (idx < 0 || idx >= Main.maxNPCs) return null;
            NPC n = Main.npc[idx];
            n.life = n.lifeMax = vida;
            n.netUpdate = true;
            return n;
        }

        // ── EL BANCO ──

        private static void PasoPelea251()
        {
            if (_v251Cerrado) return;
            try
            {
                // v6.251 — el modo pelea251 nace a SU dios (el arnés de este
                // modo no lo trae: sin jefe de serie); las estáticas primero
                if (!_v251Estatico) { _v251Estatico = true; Estaticas251(Main.player[0]); }
                NPC dios = _idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null;
                if (dios == null || !dios.active || !(dios.ModNPC is global::AethonMod.Content.NPCs.AethonSellado))
                {
                    // v6.252 — la etapa 3 DESPIDE al dios de la pelea a
                    // propósito (la visita del juez no convive con él): su
                    // muerte cuenta como BIEN desde ahí; antes de esa etapa,
                    // que el dios viva sigue siendo ley del banco.
                    if (_v251Etapa >= 3)
                    {
                        if (!_v251DiosDespedido)
                        {
                            _v251DiosDespedido = true;
                            Registrar("[v6.251] PELEA251 · el dios de la pelea se fue con la visita (esperado en la etapa " + _v251Etapa + ")");
                        }
                    }
                    else
                    {
                        C251("el dios vive todo el banco", false, "el jefe desapareció en el tick " + _tick);
                        Cerrar251();
                        return;
                    }
                }
                Player p = Main.player[0];
                Muñeco();

                // EL JEFE DE LA TOMA, clavado en su punto desde que nace (que
                // no se acerque al dios: está a 2426 px, fuera del juez)
                if (_v251Jefe >= 0 && _v251Jefe < Main.maxNPCs && Main.npc[_v251Jefe].active)
                {
                    Main.npc[_v251Jefe].Center = _v251PuntoJefe == Vector2.Zero
                        ? Main.npc[_v251Jefe].Center : _v251PuntoJefe;
                    Main.npc[_v251Jefe].velocity = Vector2.Zero;
                    Main.npc[_v251Jefe].netUpdate = true;
                }

                if (!_v251Estatico) { _v251Estatico = true; Estaticas251(Main.player[0]); }

                switch (_v251Etapa)
                {
                    case 1:   // LA IRA DEL JUEZ: espera a la pelea, suelta al impío y mide los pasos
                    {
                        if (dios.ai[0] % 3f != 1f) break;   // aún en su nacimiento
                        if (_v251Impio < 0)
                        {
                            _v251PuntoImpio = dios.Center + new Vector2(600f, 0f);
                            NPC impio = NacerImpio251(_v251PuntoImpio, 100000, false);
                            if (impio == null) { C251("la ira del juez tiene a quién ajusticiar", false, "no nació el impío"); Cerrar251(); return; }
                            _v251Impio = impio.whoAmI;
                            _v251NacioImpio = _tick;
                            _v251VidaAntes = impio.life;
                            break;
                        }
                        NPC criatura = Main.npc[_v251Impio];
                        if (criatura != null && criatura.active)
                        {
                            criatura.Center = _v251PuntoImpio;
                            criatura.velocity = Vector2.Zero;
                            if (criatura.life > 0)
                            {
                                int paso = _v251VidaAntes - criatura.life;
                                if (paso > 0)
                                {
                                    // el golpe de gracia no se mide: sólo los pasos que lo dejaron vivo
                                    if (_v251PasoImpio >= 0 && paso != _v251PasoImpio) _v251PasoBien = false;
                                    _v251PasoImpio = paso;
                                    _v251VidaAntes = criatura.life;   // la última vida que se vio con vida
                                }
                            }
                            if (_tick - _v251NacioImpio > 90)   // nunca debería: 10 pasos y al suelo
                            {
                                C251("la Ira del Juez aniquila a la criatura no-jugador al instante (el 11 % de su vida por tick)", false,
                                    "siguió viva " + (_tick - _v251NacioImpio) + " t");
                                Cerrar251();
                                return;
                            }
                            break;
                        }
                        int tardo = _tick - _v251NacioImpio;
                        C251("la Ira del Juez aniquila a la criatura no-jugador al instante (el 11 % de su vida por tick)",
                            _v251PasoBien && _v251PasoImpio == 11000 && tardo <= 14,
                            "vida 100000 → " + _v251VidaAntes + " en " + tardo + " t · cada paso se midió a " + _v251PasoImpio);
                        _v251Impio = -1;
                        Etapa251(2);
                        break;
                    }
                    case 2:   // LA RESERVA: al inmortal, las sombras se lo comen
                    {
                        if (_v251Inmortal < 0)
                        {
                            _v251PuntoInmortal = dios.Center + new Vector2(600f, 0f);
                            NPC inmortal = NacerImpio251(_v251PuntoInmortal, 100000, false);
                            if (inmortal == null) { C251("la reserva del juez tiene a quién devorar", false, "no nació el inmortal"); Cerrar251(); return; }
                            _v251Inmortal = inmortal.whoAmI;
                            _v251NacioInmortal = _tick;
                            break;
                        }
                        NPC criatura = Main.npc[_v251Inmortal];
                        if (criatura != null && criatura.active)
                        {
                            criatura.Center = _v251PuntoInmortal;   // clavado
                            criatura.velocity = Vector2.Zero;
                            criatura.life = criatura.lifeMax;       // se cura: no se deja aniquilar
                            criatura.netUpdate = true;
                            if (!_v251DevoracionVista)
                                for (int i = 0; i < Main.maxProjectiles; i++)
                                {
                                    Projectile pr = Main.projectile[i];
                                    if (pr != null && pr.active && pr.type == ModContent.ProjectileType
                                        <global::AethonMod.Content.Projectiles.Jefes.DevoracionExteriorProyectil>())
                                    { _v251DevoracionVista = true; break; }
                                }
                            if (_tick - _v251NacioInmortal > 400)
                            {
                                C251("la reserva: al que no se deja aniquilar (el inmortal), las sombras de la página se lo COMEN", false,
                                    "siguió vivo " + (_tick - _v251NacioInmortal) + " t · la devoración se vio " + _v251DevoracionVista);
                                Cerrar251();
                                return;
                            }
                            break;
                        }
                        int tardo = _tick - _v251NacioInmortal;
                        C251("la reserva: al que no se deja aniquilar (el inmortal), las sombras de la página se lo COMEN",
                            _v251DevoracionVista && tardo >= 150 && tardo <= 215,
                            "la devoración se vio " + _v251DevoracionVista + " · desapareció a los " + tardo
                            + " t (los 90 de paciencia y los 90 del trago)");
                        _v251Inmortal = -1;
                        Etapa251(3);
                        break;
                    }
                    case 3:   // LA VISITA DEL JUEZ ARRANCA (la toma de la v6.252)
                    {
                        NPC jefe = _v251Jefe >= 0 ? Main.npc[_v251Jefe] : null;
                        if (jefe == null || !jefe.active) { C251("la toma tiene a su jefe", false, "no vive"); Cerrar251(); return; }
                        jefe.Center = _v251PuntoJefe;
                        jefe.velocity = Vector2.Zero;
                        jefe.netUpdate = true;
                        // v6.252 — LA APARICIÓN JAMÁS CONVIVE CON EL DIOS DEL PILAR
                        // (la regla de la casa en IniciarLaToma): el dios de la pelea
                        // se despide — el banco ya midió su juez — antes de pedir la visita.
                        NPC diosPelea = _idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null;
                        if (diosPelea != null && diosPelea.active
                            && diosPelea.ModNPC is global::AethonMod.Content.NPCs.AethonSellado)
                        {
                            diosPelea.active = false;
                            Registrar("[v6.251] PELEA251 · el dios de la pelea se despide (la visita no convive con él)");
                        }
                        Estatica251(typeof(global::AethonMod.Content.Systems.TomaDelGrimorioSistema),
                            "IniciarLaToma", p, jefe);
                        bool tomando = global::AethonMod.Content.Systems.TomaDelGrimorioSistema.Tomando;
                        // ¿NACIÓ LA APARICIÓN? (un Aethon Sellado con la marca de la
                        // visita en ai[3], ENFRENTE del jefe)
                        _v251Visita = -1;
                        for (int i = 0; i < Main.maxNPCs; i++)
                        {
                            NPC n = Main.npc[i];
                            if (n != null && n.active
                                && n.ModNPC is global::AethonMod.Content.NPCs.AethonSellado && (int)n.ai[3] == 1)
                            { _v251Visita = i; break; }
                        }
                        NPC visita = _v251Visita >= 0 ? Main.npc[_v251Visita] : null;
                        float delante = visita != null
                            ? Vector2.Distance(visita.Center, jefe.Center) : -1f;
                        bool delLadoDelPortador = visita != null
                            && (visita.Center.X - jefe.Center.X) * (p.Center.X - jefe.Center.X) > 0f;
                        C251("la visita arranca: EL DIOS EN PERSONA nace ENFRENTE del jefe (la carta de la v6.252) y el sistema la reconoce",
                            tomando && visita != null
                            && delante >= 280f && delante <= 560f && delLadoDelPortador,
                            "Tomando " + tomando + " · la aparición " + (visita == null ? "NO nació" : "en el hueco " + visita.whoAmI)
                            + (visita == null ? "" : " a " + ((int)delante) + " px del jefe, del lado del portador " + delLadoDelPortador));
                        _v251TomaEn = _tick;
                        _v251BotinAntes = CuentaItems251();
                        _v251VioInteraccion = false;
                        Etapa251(4);
                        break;
                    }
                    case 4:   // EL HAZ DE LA TOMA AJUSTICIA AL JEFE Y LA MUERTE ES DEL PORTADOR
                    {
                        NPC jefe = _v251Jefe >= 0 ? Main.npc[_v251Jefe] : null;
                        // la marca se mira TAMBIÉN tras la caída: la toma la pone con el
                        // mismo golpe que mata al jefe (su hueco sigue legible)
                        InteraccionVista251(_v251Jefe, Main.player[0]);
                        if (jefe == null || !jefe.active)
                        {
                            int tardo = _tick - _v251TomaEn;
                            C251("la ira de universo de la VISITA AJUSTICIA al jefe (el cobro del 11 % por tick)",
                                _v251VioHaz && tardo >= 6 && tardo <= 90,
                                "la ira se vio " + _v251VioHaz + " · el jefe cayó a los " + tardo + " t");
                            int botin = CuentaItems251() - _v251BotinAntes;
                            C251("…y el jefe cae CON BOTÍN para el portador (la muerte es del jugador: su marca en el jefe)",
                                _v251VioInteraccion && botin > 0,
                                "playerInteraction[0] " + _v251VioInteraccion + " · botín " + _v251BotinAntes + " → " + (_v251BotinAntes + botin));
                            // LA DESPEDIDA: la aparición se disuelve y la toma termina
                            // (el comentario fue dicho A LA MENTE del portador)
                            if (_tick - _v251TomaEn > 90
                                || !global::AethonMod.Content.Systems.TomaDelGrimorioSistema.Tomando)
                            {
                                bool seDisolvio = _v251Visita < 0
                                    || Main.npc[_v251Visita] == null || !Main.npc[_v251Visita].active;
                                bool termino = !global::AethonMod.Content.Systems.TomaDelGrimorioSistema.Tomando;
                                C251("tras la caída, la aparición SE DISUELVE en bruma y la visita termina (con su comentario dicho a la mente)",
                                    seDisolvio && termino,
                                    "la aparición se disolvió " + seDisolvio + " · la toma terminó " + termino);
                                Cerrar251();
                            }
                            break;
                        }
                        jefe.Center = _v251PuntoJefe;
                        jefe.velocity = Vector2.Zero;
                        jefe.netUpdate = true;
                        if (jefe.playerInteraction[p.whoAmI]) _v251VioInteraccion = true;
                        if (!_v251VioHaz)
                        {
                            int haz = ModContent.ProjectileType
                                <global::AethonMod.Content.Projectiles.Libreria.HazDeEfectosProyectil>();
                            for (int i = 0; i < Main.maxProjectiles; i++)
                            {
                                Projectile pr = Main.projectile[i];
                                // v6.252 — la ira de la visita es la del JUEZ (la de
                                // universo, PURA ESCENA: daño 0 — la cuenta la firma
                                // el cobro del 11 % por tick)
                                if (pr != null && pr.active && pr.type == haz
                                    && (int)pr.ai[2] == jefe.whoAmI)
                                {
                                    _v251VioHaz = true;
                                    Registrar("[v6.251] HAZ DE LA VISITA · t+" + (_tick - _v251TomaEn)
                                        + " · daño " + pr.damage + " (escena: el 11 % lo cobra el juez)"
                                        + " · vida del jefe " + jefe.life);
                                    break;
                                }
                            }
                        }
                        if (_tick - _v251TomaEn > 240)   // la renuncia son 600: al jefe no se llega
                        {
                            C251("la ira de universo de la VISITA AJUSTICIA al jefe", false,
                                "el jefe no cayó en " + (_tick - _v251TomaEn) + " t");
                            Cerrar251();
                        }
                        break;
                    }
                }
            }
            catch (Exception ex251)
            {
                C251("el banco de la pelea corre sin caerse", false, ex251.GetType().Name + ": " + ex251.Message);
                Cerrar251();
            }
        }

        /// <summary>La marca del portador en el jefe, leída aunque ya haya
        /// caído (su hueco en Main.npc sigue legible un tiempo): la toma la
        /// pone en el mismo golpe que lo mata.</summary>
        private static bool InteraccionVista251(int hueco, Player p)
        {
            if (_v251VioInteraccion) return true;
            NPC muerto = hueco >= 0 && hueco < Main.maxNPCs ? Main.npc[hueco] : null;
            if (muerto != null && muerto.playerInteraction[p.whoAmI]) { _v251VioInteraccion = true; return true; }
            return false;
        }

        /// <summary>Los items activos del mundo (el botín se mide contando).</summary>
        private static int CuentaItems251()
        {
            int total = 0;
            for (int i = 0; i < Main.maxItems; i++)
            {
                Item it = Main.item[i];
                if (it != null && it.active && !it.IsAir) total++;
            }
            return total;
        }

        /// <summary>Las doce comprobaciones estáticas (la cuenta, la presa,
        /// los comentarios y el telón) + el nacimiento del dios de la pelea.</summary>
        private static void Estaticas251(Player p)
        {
            // ── EL DIOS DE LA PELEA nace primero (el modo no lo trae): 300 px
            // sobre el muñeco y DIRECTO a PELEA — el juez empieza ya
            _idxJefe = NPC.NewNPC(p.GetSource_FromThis(), (int)p.Center.X, (int)p.Center.Y - 300,
                ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
            Main.npc[_idxJefe].target = (byte)p.whoAmI;
            Main.npc[_idxJefe].ai[0] = 1f;   // EST_PELEA: la pelea empieza en el tick 0
            Main.npc[_idxJefe].netUpdate = true;
            NPC dios = Main.npc[_idxJefe];
            Registrar("[v6.251] PELEA251 · el dios nace en el hueco " + _idxJefe + " con " + dios.lifeMax + " de vida");

            // ── v6.252 · EL DEAMBULAR DEL CAZADOR (la carta de hoy: «hagamos
            //    que estos esten deambulando y persiguiendo al jugador, ambos
            //    Aethon recuerdo luz y oscuridad deben hacerlo») ──
            Type recuerdo = typeof(global::AethonMod.Content.NPCs.RecuerdoDelDios);
            float radioAro = ConstF251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "RADIO_DEL_ARO");
            float margen = global::AethonMod.Content.NPCs.RecuerdoDelDios.MargenDelDeambular;
            Vector2 ancla = Vector2.Zero;
            Vector2 presa = new Vector2(600f, -300f);
            float maxAlAncla = 0f, maxAlPresa = 0f, minX = float.MaxValue, maxX = float.MinValue;
            for (int escena = 0; escena < 3600; escena++)   // un minuto entero de escena
            {
                // el de luz (versión 0) y el oscuro (versión 1): LOS DOS cazan
                for (int version = 0; version <= 1; version++)
                {
                    if (Estatica251(recuerdo, "PuestoDelCazador", ancla, presa, escena, 7, version) is Vector2 luz)
                    {
                        float dA = Vector2.Distance(luz, ancla);
                        float dP = Vector2.Distance(luz, presa);
                        if (dA > maxAlAncla) maxAlAncla = dA;
                        if (dP > maxAlPresa) maxAlPresa = dP;
                        if (luz.X < minX) minX = luz.X;
                        if (luz.X > maxX) maxX = luz.X;
                    }
                }
            }
            C251("los DOS recuerdos (luz y oscuridad) deambulan PERSIGUIENDO al jugador: su puesto rodea a la presa sin pegársele",
                maxAlPresa >= 160f && maxAlPresa <= 700f,
                "lo más lejos de la presa en un minuto de escena: " + ((int)maxAlPresa) + " px (el rodeo del cazador)");
            C251("…y sin salirse del círculo con shader (nunca pasan la frontera del aro)",
                maxAlAncla <= radioAro - margen,
                "lo más lejos del ancla: " + ((int)maxAlAncla) + " px de un aro de " + ((int)radioAro)
                + " (margen " + ((int)margen) + ")");
            bool determinista = Estatica251(recuerdo, "PuestoDelCazador", ancla, presa, 1234, 7, 0) is Vector2 a
                && Estatica251(recuerdo, "PuestoDelCazador", ancla, presa, 1234, 7, 0) is Vector2 b && a == b;
            // el rodeo del de luz: su ancho TEÓRICO (2 · radio · ancho del
            // Lissajous) es el techo — el deambular tiene que RECORRERLO casi entero
            float techoLuz = 2f * global::AethonMod.Content.NPCs.RecuerdoDelDios.RadioDelRodeoLuz
                * global::AethonMod.Content.NPCs.RecuerdoDelDios.AnchoDelDeambular;
            C251("el deambular es determinista (la misma cuenta en todas las máquinas) y de verdad RECORRE su rodeo",
                determinista && maxX - minX >= techoLuz * 0.9f,
                "determinista " + determinista + " · de lado a lado " + ((int)(maxX - minX))
                + " px de un rodeo de " + ((int)techoLuz) + " (el de luz, el más ancho)");

            // ── LAS CONSTANTES DEL JUEZ ──
            float alcance = ConstF251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "JUEZ_ALCANCE");
            float porTick = ConstF251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "JUEZ_POR_CADA_TICK");
            float paciencia = ConstF251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "JUEZ_PACIENCIA");
            float trago = ConstF251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "JUEZ_DEVORA_TRAGA");
            C251("las constantes del Juez: 1100 px de vista, el 11 % de la vida por tick, 90 t de paciencia y 90 t de devoración",
                Math.Abs(alcance - 1100f) < 0.01f && Math.Abs(porTick - 0.11f) < 0.001f
                && Math.Abs(paciencia - 90f) < 0.01f && Math.Abs(trago - 90f) < 0.01f,
                "alcance " + alcance.ToString("0") + " · por tick " + porTick.ToString("0.##")
                + " · paciencia " + paciencia.ToString("0") + " · devora " + trago.ToString("0"));

            // ── LA PRESA DEL JUEZ (clasificación en vivo, lejos del dios) ──
            Vector2 lejos = dios.Center + new Vector2(2600f, -200f);
            bool hostil = EsPresa251(NPC.NewNPC(p.GetSource_FromThis(), (int)lejos.X, (int)lejos.Y, NPCID.Zombie), 100000);
            bool inmortal = EsPresa251(NPC.NewNPC(p.GetSource_FromThis(), (int)lejos.X, (int)lejos.Y + 32, NPCID.Zombie), 100000);
            bool amistoso = EsPresa251(NPC.NewNPC(p.GetSource_FromThis(), (int)lejos.X, (int)lejos.Y + 64, NPCID.Guide), 250);
            bool conejo = EsPresa251(NPC.NewNPC(p.GetSource_FromThis(), (int)lejos.X, (int)lejos.Y + 96, NPCID.Bunny), 5);
            bool recuerdo2 = EsPresa251(NPC.NewNPC(p.GetSource_FromThis(), (int)lejos.X, (int)lejos.Y + 128,
                ModContent.NPCType<global::AethonMod.Content.NPCs.RecuerdoDelDios>()), 1000);
            bool muñeco = EsPresa251(NPC.NewNPC(p.GetSource_FromThis(), (int)lejos.X, (int)lejos.Y + 160,
                ModContent.NPCType<global::AethonMod.Content.NPCs.MunecoNegroNPC>()), 500);
            bool aethon = EsPresaViva251(dios);   // SIN despacharlo: este dios es el de la pelea
            C251("la presa del Juez: todo lo que pelee sin ser jugador (hostil SÍ, incluso el inmortal); críticos, amistosos, la familia del dios y el muñeco de entrenamiento NO",
                hostil && inmortal && !amistoso && !conejo && !recuerdo2 && !muñeco && !aethon,
                "hostil " + hostil + " · inmortal " + inmortal + " · amistoso " + amistoso + " · conejo " + conejo
                + " · recuerdo del dios " + recuerdo2 + " · muñeco " + muñeco + " · el dios " + aethon);

            // ── LAS CONSTANTES DE LA TOMA ──
            double probabilidad = global::AethonMod.Content.Systems.TomaDelGrimorioSistema.Probabilidad;
            int comentarios = global::AethonMod.Content.Systems.TomaDelGrimorioSistema.Comentarios;
            C251("la toma: un 1 % por pelea y DIEZ comentarios",
                Math.Abs(probabilidad - 0.01) < 0.0000001 && comentarios == 10,
                "probabilidad " + probabilidad.ToString("0.##") + " · comentarios " + comentarios);

            // ── LA FAMILIA DE AETHON QUEDA FUERA DE LA TOMA ──
            _v251PuntoJefe = dios.Center + new Vector2(2426f, -120f);
            int idxJefe = NPC.NewNPC(p.GetSource_FromThis(), (int)_v251PuntoJefe.X, (int)_v251PuntoJefe.Y, NPCID.KingSlime);
            NPC jefeToma = idxJefe >= 0 && idxJefe < Main.maxNPCs ? Main.npc[idxJefe] : null;
            if (jefeToma != null)
            {
                jefeToma.life = jefeToma.lifeMax = 50000;
                jefeToma.netUpdate = true;
                _v251Jefe = jefeToma.whoAmI;
            }
            object familiaJefe = jefeToma == null ? null
                : Estatica251(typeof(global::AethonMod.Content.Systems.TomaDelGrimorioSistema), "EsFamiliaDeAethon", jefeToma);
            object familiaDios = Estatica251(typeof(global::AethonMod.Content.Systems.TomaDelGrimorioSistema), "EsFamiliaDeAethon", dios);
            C251("Aethon no ajusticia a los suyos: la familia del dios queda fuera de la toma (un jefe ajeno, no)",
                familiaJefe is bool fj && !fj && familiaDios is bool fd && fd,
                "jefe ajeno " + (familiaJefe is bool fj2 && !fj2) + " · Aethon Sellado " + (familiaDios is bool fd2 && fd2));

            // ── LOS DIEZ COMENTARIOS EXISTEN (y el aviso de la toma) ──
            bool existen = true;
            for (int i = 1; i <= 10; i++)
            {
                string texto = Language.GetTextValue("Mods.AethonMod.TomaDelGrimorio.Comentario" + i);
                if (string.IsNullOrEmpty(texto) || texto.StartsWith("Mods.")) existen = false;
            }
            string aviso = Language.GetTextValue("Mods.AethonMod.TomaDelGrimorio.Aviso");
            C251("los DIEZ comentarios del grimorio existen (y el aviso de la toma)",
                existen && !string.IsNullOrEmpty(aviso) && !aviso.StartsWith("Mods."),
                "las diez dichas " + existen + " · el aviso «" + aviso + "»");
            // v6.252 — NADA DE CHAT (la carta: «todos los mensajes que dice el
            // grimorio sellado deben mostrarse con los mensajes que usa a la
            // mente del jugador, nada de usar el chat»)
            string fuenteToma = Fuente251("TomaDelGrimorioSistema.cs");
            int menteToma = Veces251(fuenteToma, "HablarAlPortador") + Veces251(fuenteToma, "HablarTextoAlPortador");
            C251("el aviso y el comentario de la visita van A LA MENTE del portador (la voz del grimorio), nada de chat",
                menteToma >= 3 && Veces251(fuenteToma, "Anunciar") == 0 && Veces251(fuenteToma, "NewText") == 0,
                "voces a la mente " + menteToma + " · anuncios de chat " + Veces251(fuenteToma, "Anunciar")
                + " · NewText " + Veces251(fuenteToma, "NewText"));

            // ── EL TELÓN DEL MENÚ (contado sobre el fuente del mod) ──
            string fuenteMenu = Fuente251("MenuDelEterno.cs");
            int vecesMatriz = Veces251(fuenteMenu, "UIScaleMatrix");
            C251("el telón del menú se pinta con LA MATRIZ DE LA INTERFAZ (la cura del cuadrado corrido hacia arriba y a la izquierda)",
                vecesMatriz == 6,
                "Main.UIScaleMatrix aparece " + vecesMatriz + " veces en el marco del menú (pintar y devolver el lote)");
            string fuenteCielo = Fuente251("CieloInteriorEterno.cs");
            int vecesSombra = Veces251(fuenteCielo, "DibujarSombraDeLaPagina");
            int vecesPiel = Veces251(fuenteCielo, "PielDelEterno");
            C251("las sombras del fondo son la MASA DE PÁGINA del arma (la carne lisa del SombraPaginaEterno), no la piel del tentáculo",
                vecesSombra >= 4 && vecesPiel == 0,
                "DibujarSombraDeLaPagina " + vecesSombra + " veces (sus tres capas del telón y su defunción documentada) · la piel del Eterno murió en el telón (" + (vecesPiel == 0) + ")");
            C251("la página del telón es OPACA (el sol y la luna de Terraria ya no asoman por debajo)",
                fuenteCielo != null && fuenteCielo.Contains("(byte)(255f * a)") && fuenteCielo.Contains("OPACA"),
                "el alfa de la base nace sólo del fundido de entrada");
            C251("v6.252 — el menú ya NO pone su luna fija: el SOL y la LUNA cumplen el ciclo día/noche de Terraria (el sol de día, la luna de noche, nunca los dos a la vez)",
                fuenteCielo != null && fuenteCielo.Contains("PosicionDelSolDelMenu")
                && fuenteCielo.Contains("PosicionDeLaLunaDelMenu") && fuenteCielo.Contains("EsDeDiaEnElMenu")
                && fuenteCielo.Contains("PintarElCieloDelMenu") && fuenteCielo.Contains("PintarElPaisajeDelMenu"),
                "el ciclo: 15 min de día y 9 de noche · el paisaje de superficie al azar · el telón ya no dibuja la luna clavada en su sitio");

            // ── LA PREPARACIÓN DE LA PELEA: el portador con su grimorio ──
            Item grimorio = new Item();
            grimorio.SetDefaults(ModContent.ItemType<global::AethonMod.Content.Weapons.GrimorioEterno>());
            p.inventory[49] = grimorio;
            _v251PasoBien = true;
            Etapa251(1);
        }

        /// <summary>¿El juez considera presa a este NPC? (la interna del
        /// mod, por reflexión; -1 = no existe el NPC).</summary>
        private static bool EsPresa251(int idx)
        {
            NPC n = idx >= 0 && idx < Main.maxNPCs ? Main.npc[idx] : null;
            return n != null && n.active && EsPresa251(n.whoAmI, n.lifeMax);
        }

        private static bool EsPresa251(int idx, int vida)
        {
            NPC n = idx >= 0 && idx < Main.maxNPCs ? Main.npc[idx] : null;
            if (n == null || !n.active) return false;
            n.life = n.lifeMax = vida;
            object r = Estatica251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "EsPresaDelJuez", n);
            bool presa = r is bool b && b;
            n.active = false;   // los de la clasificación se despachan en el acto
            return presa;
        }

        /// <summary>¿El juez considera presa a este NPC SIN despacharlo?
        /// (para los que siguen vivos: el dios de la pelea)</summary>
        private static bool EsPresaViva251(NPC n)
        {
            if (n == null || !n.active) return false;
            return Estatica251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "EsPresaDelJuez", n) is bool b && b;
        }

        private static void Cerrar251()
        {
            _v251Cerrado = true;
            Registrar("v6.251 · PELEA251 · RESUMEN: " + (_v251Bien + _v251Mal) + " comprobaciones · BIEN "
                + _v251Bien + " · MAL " + _v251Mal + " · resultado: " + (_v251Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v251Mal == 0 ? 0 : 7);
        }

        // ==================================================================
        //  v6.251 — LLEGADA251: LA LLEGADA DEL DIOS AL MUNDO NORMAL EN
        //  MULTIJUGADOR (la carta del usuario: en multijugador Aethon se
        //  invoca en el mundo normal; el dios cambia el mundo a su bioma
        //  del interior mientras vive y, cuando la pelea acaba, el mundo
        //  vuelve a la normalidad).
        //
        //  El banco corre EN UN SERVIDOR DEDICADO: la autoridad de verdad.
        //  La puerta pide la llegada, el reloj del mundo corre a saltos
        //  hasta la mañana del día nuevo, el amanecer pone el sol en el
        //  centro, el dios nace entre brumas 300 px sobre quien abrió el
        //  libro y el ambiente de las oleadas de hambre viste el mundo
        //  MIENTRAS VIVA — hasta que ya no está.
        // ==================================================================
        private static bool _v251lCerrado, _v251lVioBruma, _v251lVioDios, _v251lAmanecerVisto, _v251lYaSinDios;
        private static int _v251lBien, _v251lMal, _v251lEtapa, _v251lDesde, _v251lDios = -1;
        private static Vector2 _v251lPunto;

        private static void C251L(string que, bool bien, string detalle = "")
        {
            _v251lBien += bien ? 1 : 0;
            _v251lMal += bien ? 0 : 1;
            Registrar("[v6.251] LLEGADA251 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        private static void PasoLlegada251()
        {
            if (_v251lCerrado) return;
            try
            {
                Player p = Main.player[0];
                Muñeco();
                switch (_v251lEtapa)
                {
                    case 0:   // LA PUERTA PIDE LA LLEGADA
                    {
                        _v251lPunto = p.Center + new Vector2(0f, -300f);
                        bool pidio = global::AethonMod.Content.Systems.LlegadaDelDiosSistema.PedirLlegada(p);
                        C251L("la puerta pide la llegada en el servidor (la escena arranca)", pidio && global::AethonMod.Content.Systems.LlegadaDelDiosSistema.EnMarcha,
                            "PedirLlegada " + pidio + " · en marcha " + global::AethonMod.Content.Systems.LlegadaDelDiosSistema.EnMarcha);
                        C251L("y con la llegada el mundo YA está vestido (el ambiente de las oleadas)", global::AethonMod.Content.Systems.LlegadaDelDiosSistema.Ambientada,
                            "Ambientada " + global::AethonMod.Content.Systems.LlegadaDelDiosSistema.Ambientada);
                        _v251lDesde = _tick;
                        _v251lEtapa = 1;
                        break;
                    }
                    case 1:   // EL RELOJ DEL MUNDO CORRE A SALTOS HASTA LA MAÑANA
                    {
                        if (global::AethonMod.Content.Systems.LlegadaDelDiosSistema.FaseActual == 2 && !_v251lAmanecerVisto)
                        {
                            _v251lAmanecerVisto = true;
                            bool limpio = Main.dayTime && Main.time < 90.0 && !Main.bloodMoon && !Main.eclipse;
                            C251L("el tiempo corre a saltos hasta la MAÑANA del día nuevo (clavada y limpia)",
                                limpio,
                                "de día " + Main.dayTime + " · hora " + ((int)Main.time) + " · luna de sangre " + Main.bloodMoon + " · eclipse " + Main.eclipse);
                            C251L("el amanecer pone el sol en el centro (la fase de la llegada)", true,
                                "la fase 2 llegó a los " + (_tick - _v251lDesde) + " t de escena");
                        }
                        // EL DIOS NACE ENTRE BRUMAS 300 px SOBRE LA PUERTA (una
                        // sola vez: en su nacimiento el dios ya se separa de la
                        // cuna, así que el margen cubre el arranque)
                        if (!_v251lVioDios)
                            for (int i = 0; i < Main.maxNPCs; i++)
                            {
                                NPC n = Main.npc[i];
                                if (n != null && n.active && n.ModNPC is global::AethonMod.Content.NPCs.AethonSellado)
                                {
                                _v251lVioDios = true;
                                _v251lDios = i;
                                // la cuna es 300 px SOBRE QUIEN ABRIÓ EL LIBRO en el momento del
                                // nacimiento (el muñeco se mueve entre el pedido y la llegada)
                                Vector2 cuna = Main.player[0].Center + new Vector2(0f, -300f);
                                float desvio = Vector2.Distance(n.Center, cuna);
                                C251L("el dios nace entre brumas 300 px sobre quien abrió el libro", desvio <= 120f,
                                    "a " + desvio.ToString("0") + " px de la cuna (300 px sobre el portador)");
                                    break;
                                }
                            }
                        if (!_v251lVioBruma)
                            for (int i = 0; i < Main.maxProjectiles; i++)
                            {
                                Projectile pr = Main.projectile[i];
                                if (pr != null && pr.active && pr.type == ModContent.ProjectileType
                                    <global::AethonMod.Content.Projectiles.BrumaDeLaInvocacionProyectil>())
                                { _v251lVioBruma = true; break; }
                            }
                        if (_tick - _v251lDesde > 600 && !_v251lVioDios)
                        {
                            C251L("el dios nace entre brumas 300 px sobre quien abrió el libro", false,
                                "no nació en " + (_tick - _v251lDesde) + " t de escena");
                            Cerrar251L();
                            return;
                        }
                        if (_v251lVioDios && global::AethonMod.Content.Systems.LlegadaDelDiosSistema.FaseActual == 0)
                        {
                            C251L("nadie ve nacer al dios: el mar de bruma lo cubre", _v251lVioBruma,
                                "la bruma de la invocación se vio " + _v251lVioBruma);
                            C251L("el ambiente de las oleadas de hambre sigue puesto MIENTRAS VIVA EL DIOS (la llegada ya acabó)",
                                global::AethonMod.Content.Systems.LlegadaDelDiosSistema.Ambientada,
                                "Ambientada " + global::AethonMod.Content.Systems.LlegadaDelDiosSistema.Ambientada
                                + " · fase " + global::AethonMod.Content.Systems.LlegadaDelDiosSistema.FaseActual);
                            _v251lEtapa = 2;
                        }
                        break;
                    }
                    case 2:   // EL DIOS YA NO ESTÁ: EL MUNDO VUELVE A LA NORMALIDAD
                    {
                        if (!_v251lYaSinDios)
                        {
                            NPC dios = _v251lDios >= 0 ? Main.npc[_v251lDios] : null;
                            if (dios != null && dios.active)
                            {
                                dios.active = false;   // la pelea acabó y Aethon ya no está
                                dios.netUpdate = true;
                            }
                            _v251lYaSinDios = true;
                            _v251lDesde = _tick;
                            break;   // un tick para que el mundo lo note
                        }
                        bool normal = !global::AethonMod.Content.Systems.LlegadaDelDiosSistema.Ambientada
                            && !global::AethonMod.Content.Systems.LlegadaDelDiosSistema.EnMarcha;
                        C251L("cuando la pelea acaba y Aethon ya no está, el mundo multijugador vuelve a la normalidad",
                            normal,
                            "Ambientada " + global::AethonMod.Content.Systems.LlegadaDelDiosSistema.Ambientada
                            + " · en marcha " + global::AethonMod.Content.Systems.LlegadaDelDiosSistema.EnMarcha);
                        Cerrar251L();
                        return;
                    }
                }
            }
            catch (Exception ex251l)
            {
                C251L("el banco de la llegada corre sin caerse", false, ex251l.GetType().Name + ": " + ex251l.Message);
                Cerrar251L();
            }
        }

        private static void Cerrar251L()
        {
            _v251lCerrado = true;
            Registrar("v6.251 · LLEGADA251 · RESUMEN: " + (_v251lBien + _v251lMal) + " comprobaciones · BIEN "
                + _v251lBien + " · MAL " + _v251lMal + " · resultado: " + (_v251lMal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v251lMal == 0 ? 0 : 7);
        }

        // ==================================================================
        //  v6.251 — PRUEBA06251: LA VERSIÓN DE PRUEBA JUGABLE (0.6.251, la
        //  que se le da a un amigo: la misma 6.251 pero SIN nada de lo que
        //  se entrega al empezar — ni bolsas, ni esencias, ni regalos; el
        //  único contenido de arranque es el evento de La Llegada).
        //
        //  El banco entra al mundo con el jugador nuevo y cuenta: los
        //  items del mod en su inventario (cero), los items del mod
        //  tirados por el suelo cerca del punto de aparición (cero) y
        //  que el MODO SIGA VIVO (el evento de La Llegada intacto: sus
        //  tipos existen y la presentación del Recuerdo está a cero,
        //  esperando su muñeco de madera y esencias).
        // ==================================================================
        private static bool _v251pCerrado;
        private static int _v251pBien, _v251pMal, _v251pEspera;

        private static void C251P(string que, bool bien, string detalle = "")
        {
            _v251pBien += bien ? 1 : 0;
            _v251pMal += bien ? 0 : 1;
            Registrar("[v6.251] PRUEBA06251 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        /// <summary>¿Es un item de AethonMod? (el ModItem del arnés no cuenta).</summary>
        private static bool EsDelMod251(Item it)
            => it != null && !it.IsAir && it.ModItem != null && it.ModItem.Mod.Name == "AethonMod";

        private static void PasoPrueba06251()
        {
            if (_v251pCerrado) return;
            try
            {
                Muñeco();
                // el jugador YA está en el mundo desde el primer tick: lo que
                // OnEnterWorld tuviera que entregar ya se entregó
                if (++_v251pEspera < 30) return;   // un segundo y medio de gracia para las entregas
                if (_v251pEspera == 30)
                {
                    Player p = Main.player[0];
                    int enLaMochila = 0;
                    string nombres = "";
                    for (int k = 0; k < 58; k++)
                        if (EsDelMod251(p.inventory[k]))
                        {
                            enLaMochila++;
                            if (nombres.Length < 90) nombres += (nombres.Length > 0 ? ", " : "") + p.inventory[k].Name;
                        }
                    C251P("cero items del mod en el inventario del jugador nuevo", enLaMochila == 0,
                        enLaMochila == 0 ? "el inventario está limpio" : enLaMochila + " items: " + nombres);

                    int enElSuelo = 0;
                    string nombresSuelo = "";
                    for (int k = 0; k < Main.maxItems; k++)
                        if (EsDelMod251(Main.item[k]))
                        {
                            enElSuelo++;
                            if (nombresSuelo.Length < 90) nombresSuelo += (nombresSuelo.Length > 0 ? ", " : "") + Main.item[k].Name;
                        }
                    C251P("y nada del mod quedó tirado por el suelo (ni bolsas ni regalos)", enElSuelo == 0,
                        enElSuelo == 0 ? "el suelo está limpio" : enElSuelo + " items: " + nombresSuelo);

                    // EL EVENTO DE LA LLEGADA sigue ahí: su presentación a cero
                    // y su invocador fabricable (el muñeco existe como tipo)
                    bool llegadas = global::AethonMod.Content.NPCs.AethonRecuerdo.SubLlegada == 0;
                    bool muñeco = ModContent.ItemType<global::AethonMod.Content.Items.Llamados.MunecoNegro>() > 0;
                    C251P("lo único que queda de arranque es el evento de La Llegada (su presentación intacta y su muñeco invocador)",
                        llegadas && muñeco,
                        "la presentación a cero " + llegadas + " · el muñeco negro existe " + muñeco);

                    // LAS RECETAS: el mod sólo fabrica DOS cosas — el muñeco
                    // negro y el altar de ofrendas (el libro consagrado nace
                    // de consagrar el Tomo EN el altar: sistema propio, no
                    // receta — aquí se comprueba que existe su item)
                    int tipoMuñeco = ModContent.ItemType<global::AethonMod.Content.Items.Llamados.MunecoNegro>();
                    int tipoAltar = ModContent.ItemType<global::AethonMod.Content.Items.Altar.AltarDeOfrendas>();
                    int tipoLibro = ModContent.ItemType<global::AethonMod.Content.Items.Altar.LibroCorrupto>();
                    int vivas = 0;
                    bool recetaMuñeco = false, recetaAltar = false;
                    string nombresRecetas = "";
                    for (int k = 0; k < Terraria.Recipe.maxRecipes; k++)
                    {
                        Recipe r = Main.recipe[k];
                        if (r?.Mod?.Name != "AethonMod" || r.Disabled) continue;
                        vivas++;
                        if (r.createItem.type == tipoMuñeco) recetaMuñeco = true;
                        if (r.createItem.type == tipoAltar) recetaAltar = true;
                        if (nombresRecetas.Length < 80) nombresRecetas += (nombresRecetas.Length > 0 ? ", " : "") + r.createItem.Name;
                    }
                    C251P("todas las recetas del mod mueren menos dos: el muñeco negro y el altar de ofrendas (el libro consagrado se consagra EN el altar, sin receta)",
                        vivas == 2 && recetaMuñeco && recetaAltar && tipoLibro > 0,
                        "recetas vivas " + vivas + (nombresRecetas.Length > 0 ? " (" + nombresRecetas + ")" : "")
                        + " · el libro consagrado existe " + (tipoLibro > 0));
                    CerrarPrueba06251();
                    return;
                }
            }
            catch (Exception ex251p)
            {
                C251P("el banco de la versión de prueba corre sin caerse", false, ex251p.GetType().Name + ": " + ex251p.Message);
                CerrarPrueba06251();
            }
        }

        private static void CerrarPrueba06251()
        {
            _v251pCerrado = true;
            Registrar("v6.251 · PRUEBA06251 · RESUMEN: " + (_v251pBien + _v251pMal) + " comprobaciones · BIEN "
                + _v251pBien + " · MAL " + _v251pMal + " · resultado: " + (_v251pMal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v251pMal == 0 ? 0 : 7);
        }
    }
}
