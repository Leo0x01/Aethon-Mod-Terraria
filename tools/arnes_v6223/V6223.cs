// V6223.cs — v6.223 — EL BANCO DEL METRÓNOMO TARDÍO.
// La carta: «quiero que crees una nueva arma unica, esta debes darsela al
// jugador», basada en el Delayed Tardus Metron de Asuka R♯ (R. Kreutz) de
// Guilty Gear Strive: una esfera solar lenta dentro de un cubo de seis
// caras despegadas que reflejan el espacio; golpea hasta tres veces, las
// caras se cierran, el cubo brilla y estalla.
//
// LA VÍA ÚNICA DEL DAÑO (la lección de la corrida que dejó 3 rojos): el cubo
// hiere con el golpe manual de la casa (StrikeNPC dentro de Golpear) y
// tiene APAGADO el pipeline vanilla de colisión (CanHitNPC = false). Por eso
// el ojo del banco ya no es OnHitByProjectile —esa puerta solo la abre el
// pipeline vanilla— sino HitEffect (la llama StrikeNPC), cruzado con el
// bamboleo que el muñeco negro nace en SU HitEffect (ai[0] = 24) y con la
// vida que pierde. Tres cuentas independientes: tienen que decir lo mismo.
//
// TRES ESCENAS, con el muñeco negro de la casa clavado en el cielo:
//   0 — LA SECUENCIA COMPLETA: la presa plantada sobre la curva de deriva
//       (DerivaEn en su tick 40), un vecino a 90 px y un lejano a 260 px.
//       La esfera la hiere por roce al llegar, se cuelga de ella, la golpea
//       tres veces (una cada 22 ticks) y el tercer golpe dispara el cierre;
//       tras el brillo, el estallido hiere UNA vez más a la presa y una al
//       vecino, y al lejano nada.
//   1 — SIN PRESA: la esfera deriva sobre su curva (medida tick a tick) y
//       cierra sola a los 145 ticks; nadie recibe daño.
//   2 — LA PRESA MUERE: tras el primer golpe la presa desaparece; la esfera
//       la suelta (Presa = −1), retoma la deriva y cierra sola.
// Este sandbox no tiene gráficos (FNA sin tarjeta: no hay fotogramas), así
// que el banco comprueba TODO lo que no necesita pantalla:
//   · las SEIS texturas nuevas (núcleo, nebulosa, estrellas, marco, arma y
//     polvo) existen en el fuente y son sanas por píxeles; la cara única de
//     42 px ya no existe (cada cara son tres capas);
//   · el item dispara al proyectil correcto, lento, con su compás;
//   · el contrato del proyectil (145/30/18/160/22/3), la puerta vanilla
//     cerrada y EsHerible campo por campo;
//   · LA BOLSA y la regla R8 (34 armas; «lleva el kit» es la bolsa o el
//     Metrónomo; quien solo trae las 33 viejas recibe la bolsa al entrar y,
//     al abrirla, SOLO el Metrónomo: nada duplicado);
//   · el polvo, la estela, la localización es-ES/en-US y la versión;
//   · el Registro de la casa no anota NI UN FALLO durante el banco.
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.DataStructures;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;
using AethonMod.Content.Weapons.Libreria;
using Fna3d = Microsoft.Xna.Framework.Graphics.FNA3D;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static int _v223Bien, _v223Mal, _v223Paso, _v223PasoEn, _v223FallosCasa;
        private static bool _v223Cerrado;

        // ── la esfera en vuelo ──
        private static int _v223Who = -1, _v223Escena, _v223TickNacio, _v223TickDeLaMuerte;
        private static Vector2 _v223Nace, _v223PasoDeNacimiento, _v223CentroAntesDeMorir;
        private static int _v223EnCierre = -1, _v223EnBrillo = -1, _v223EnMuerte = -1, _v223EdadAlCerrar, _v223GolpesAlCerrar, _v223PresaAlCerrar, _v223RelojAntes;
        private static float _v223CierreMaximo, _v223CierreAnterior, _v223VelocidadMaximaEnBrillo, _v223DistanciaAlMorir, _v223DistanciaAlCerrar;
        private static bool _v223CierreMonotono = true;
        private static float _v223DistanciaDelPrimerGolpe = -1f, _v223MaximaTrasElGolpe, _v223MinimaTrasElGolpe = float.MaxValue;
        private static float _v223MaximoDesvio;
        private static int _v223MuestrasDeCurva;
        private static bool _v223PresaMuerta, _v223Soltada;

        // ── los muñecos del banco: 0 la presa · 1 el vecino (90 px) · 2 el lejano (260 px) ──
        private static readonly int[] _v223Muñecos = { -1, -1, -1 };
        private static readonly Vector2[] _v223Sitio = new Vector2[3];
        private static readonly int[] _v223VidaAntes = new int[3], _v223BamboleoAntes = new int[3];
        private static readonly int[] _v223PorGancho = new int[3], _v223PorBamboleo = new int[3], _v223PorVida = new int[3], _v223EnRegeneración = new int[3];
        private static readonly List<int>[] _v223GolpesEn = { new List<int>(), new List<int>(), new List<int>() };
        private static readonly string[] Muñecos223 = { "la presa", "el vecino", "el lejano" };
        // mientras corre el banco, el GlobalNPC del arnés apaga los nacimientos naturales
        internal static bool SinSpawns223;
        private static ModItem _v223Bolsa;
        private static List<(int tipo, int pila)> _v223EnLaBolsa = new List<(int, int)>();

        private delegate bool Auditora223(byte[] datos, int ancho, int alto, out string porQué);

        private static void C223(string que, bool bien, string detalle = "")
        {
            if (bien) _v223Bien++; else _v223Mal++;
            string linea = "[v6.223] METRONOMO223 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle);
            Registrar(linea);
        }

        /// <summary>El ojo del banco: cuenta cada golpe por la puerta por la
        /// que de verdad pasa el daño manual — GlobalNPC.HitEffect, que
        /// StrikeNPC llama. OnHitByProjectile (el patrón viejo de
        /// GolpesDelArnes6222) solo la abre el pipeline vanilla, y este
        /// proyectil lo tiene apagado.</summary>
        internal static void AnotarGolpe223(NPC npc, NPC.HitInfo hit)
        {
            if (npc == null || hit.Damage <= 0 || _v223Who < 0) return;   // fuera de las escenas no se cuenta
            for (int k = 0; k < 3; k++)
            {
                if (_v223Muñecos[k] != npc.whoAmI) continue;
                _v223PorGancho[k]++;
                _v223GolpesEn[k].Add(_tick);
                bool regenera = Main.GameUpdateCount % 60f == 0f;   // el muñeco recupera vida justo cada 60 ticks
                if (regenera) _v223EnRegeneración[k]++;
                Registrar("[v6.223] METRONOMO223 · golpe " + _v223PorGancho[k] + " a " + Muñecos223[k]
                    + " en el tick " + _tick + " de la escena " + _v223Escena + (regenera ? " (cae en el tick de regeneración)" : ""));
                break;
            }
        }

        private static void Avanzar223()
        {
            _v223Paso++;
            _v223PasoEn = _tick + 1;
        }

        private static void Volar223()
        {
            _v223Paso = 1;
            _v223PasoEn = _tick + 1;
        }

        internal static void PasoMetronomo223()
        {
            if (_v223Cerrado) return;
            try
            {
                int t = _tick - _v223PasoEn;
                if (_v223Paso == 0) { Preparar223(t); return; }
                if (_v223Paso == 1) { EnVuelo223(); return; }
                if (_v223Paso == 2) { Asentar223(t); return; }
                Cerrar223();
            }
            catch (Exception ex)
            {
                C223("el banco del metrónomo corre sin caerse (paso " + _v223Paso + ", escena " + _v223Escena + ")", false,
                    ex.GetType().Name + ": " + ex.Message);
                Cerrar223();
            }
        }

        // ══════════════════════════ LOS MUÑECOS Y LAS CUENTAS ══════════════════════════

        private static int Muñeco223(Vector2 centro)
        {
            // el muñeco negro de la casa (persiguible y no inmortal: EsHerible lo acepta)
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y + 22,
                ModContent.NPCType<global::AethonMod.Content.NPCs.MunecoNegroNPC>());
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null)
            {
                NPC n = Main.npc[idx];
                n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
                n.velocity = Vector2.Zero;
            }
            else idx = -1;
            return idx;
        }

        private static void QuitarMuñecos223()
        {
            for (int k = 0; k < 3; k++)
            {
                if (_v223Muñecos[k] >= 0 && _v223Muñecos[k] < Main.maxNPCs && Main.npc[_v223Muñecos[k]] != null)
                    Main.npc[_v223Muñecos[k]].active = false;
                _v223Muñecos[k] = -1;
            }
        }

        private static void ResetearCuenta223()
        {
            for (int k = 0; k < 3; k++)
            {
                _v223PorGancho[k] = _v223PorBamboleo[k] = _v223PorVida[k] = _v223EnRegeneración[k] = 0;
                _v223VidaAntes[k] = _v223BamboleoAntes[k] = 0;
                _v223GolpesEn[k].Clear();
            }
        }

        /// <summary>Clava a cada muñeco en su sitio y corre las otras dos
        /// cuentas del golpe: el bamboleo que nace en el HitEffect del propio
        /// muñeco (ai[0] salta a 24 y decae uno por tick) y la vida perdida.
        /// El muñeco negro recupera vida justo cada 60 ticks: un golpe que
        /// cae en ese tick puede esconderse de la cuenta de la vida (se
        /// anota para no culpar al arma).</summary>
        private static void Muestrear223()
        {
            for (int k = 0; k < 3; k++)
            {
                int idx = _v223Muñecos[k];
                if (idx < 0 || idx >= Main.maxNPCs) continue;
                NPC n = Main.npc[idx];
                if (n == null || !n.active) continue;
                n.position = _v223Sitio[k] - new Vector2(n.width / 2f, n.height / 2f);
                n.velocity = Vector2.Zero;
                int bamboleo = (int)n.ai[0];
                if (bamboleo > Math.Max(_v223BamboleoAntes[k] - 1, 0)) _v223PorBamboleo[k]++;
                _v223BamboleoAntes[k] = bamboleo;
                if (_v223VidaAntes[k] > 0 && n.life < _v223VidaAntes[k] - 1) _v223PorVida[k]++;
                _v223VidaAntes[k] = n.life;
            }
        }

        private static float DistanciaALaPresa223(Vector2 centro)
        {
            int idx = _v223Muñecos[0];
            if (idx < 0 || idx >= Main.maxNPCs) return -1f;
            NPC n = Main.npc[idx];
            if (n == null || !n.active) return -1f;
            return Vector2.Distance(centro, n.Center);
        }

        private static string Cuentas223(int k)
            => "gancho " + _v223PorGancho[k] + " · bamboleo " + _v223PorBamboleo[k] + " · vida " + _v223PorVida[k]
               + (_v223EnRegeneración[k] > 0 ? " (" + _v223EnRegeneración[k] + " en tick de regeneración)" : "");

        // ══════════════════════════ 0: LA PREPARACIÓN ══════════════════════════
        private static void Preparar223(int t)
        {
            if (t < 30) return;
            _v223FallosCasa = RegistroSistema.TotalFallos;

            // EL BANCO NO QUIERE ESPECTADORES: sin enemigos naturales (ni los
            // que ya andaban), nadie se cruza en la deriva de la esfera ni
            // recibe un estallido ajeno.
            SinSpawns223 = true;
            int retirados = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && !n.friendly && !n.townNPC && _v223Muñecos[0] != i && _v223Muñecos[1] != i && _v223Muñecos[2] != i)
                { n.active = false; retirados++; }
            }
            if (retirados > 0) Registrar("[v6.223] METRONOMO223 · " + retirados + " enemigos naturales que ya andaban se retiran de la pista");
            Player p = Main.player[0];
            p.active = true;
            p.dead = false;
            p.statLife = p.statLifeMax2 > 0 ? p.statLifeMax2 : 400;
            p.Center = _centro;
            p.velocity = Vector2.Zero;

            // (1) LAS SEIS TEXTURAS: sanas por píxeles, leídas del disco con la
            // decodificación de la casa (el servidor no tiene GPU)
            string content = _raizMod + "/Content/";
            (string ruta, string nombre, Auditora223 auditora)[] hojas =
            {
                ("Projectiles/Libreria/MetronomoTardioProyectil", "el núcleo solar", Nucleo223),
                ("Projectiles/Libreria/EspacioTardio", "la nebulosa", Nebulosa223),
                ("Projectiles/Libreria/EstrellasTardias", "las estrellas", Estrellas223),
                ("Projectiles/Libreria/MarcoTardio", "el marco", Marco223),
                ("Weapons/Libreria/MetronomoTardio", "el arma", Mascara223(40, 8, 40)),
                ("Dusts/PolvoChispaTardia", "el polvo", Mascara223(28, 10, 50)),
            };
            int sanas = 0;
            string detalle = "";
            foreach (var (ruta, nombre, auditora) in hojas)
            {
                byte[] datos = LeerPng223(content + ruta + ".png", out int w, out int h);
                if (auditora(datos, w, h, out string porQué)) sanas++;
                else detalle += nombre + " " + porQué + "; ";
            }
            C223("las seis texturas del Metrónomo Tardío existen y son sanas (radial, periódicas, alfa 0 en el borde)",
                sanas == hojas.Length, sanas + "/6 · " + (detalle == "" ? "60×60 · 96×96 · 96×96 · 36×36 · 40×40 · 28×28" : detalle));

            // (2) LA CARA: tres capas por su ruta, y la cara única ya no existe
            bool sinCaraVieja = !System.IO.File.Exists(content + "Projectiles/Libreria/CaraEspacialTardia.png");
            bool tresCapas = false;
            string capas = "";
            try
            {
                string fuente = System.IO.File.ReadAllText(content + "Projectiles/Libreria/MetronomoTardioProyectil.cs");
                tresCapas = fuente.Contains("AethonMod/Content/Projectiles/Libreria/EspacioTardio")
                    && fuente.Contains("AethonMod/Content/Projectiles/Libreria/EstrellasTardias")
                    && fuente.Contains("AethonMod/Content/Projectiles/Libreria/MarcoTardio");
                capas = tresCapas ? "nebulosa + estrellas + marco, cada una pedida por su ruta" : "FALTA alguna de las tres rutas en el fuente";
            }
            catch (Exception ex) { capas = ex.GetType().Name; }
            C223("cada cara son TRES capas de espacio (nebulosa, estrellas y marco) y la cara única de 42 px ya no existe",
                sinCaraVieja && tresCapas, capas + (sinCaraVieja ? " · sin CaraEspacialTardia.png" : " · la cara vieja VIVE"));

            // (3) EL ARMA Y EL CONTRATO DEL CUBO
            int tipoArma = ModContent.ItemType<MetronomoTardio>();
            int tipoProyectil = ModContent.ProjectileType<MetronomoTardioProyectil>();
            Item objeto = new Item(tipoArma);
            C223("el item MetronomoTardio dispara al proyectil MetronomoTardioProyectil y lo despacio lento (5 px por tick)",
                objeto.shoot == tipoProyectil && objeto.shootSpeed > 0f && objeto.shootSpeed <= 6f,
                "shoot " + objeto.shoot + " (= " + tipoProyectil + ") · velocidad " + objeto.shootSpeed.ToString("0.0") + " px/t");
            C223("el compás del arma: uso 22, maná 8, daño 26, mágica y Roja Clara (el arma única de la versión)",
                objeto.useTime == 22 && objeto.useAnimation == 22 && objeto.mana == 8 && objeto.damage == 26
                && objeto.DamageType == DamageClass.Magic && objeto.rare == ItemRarityID.LightRed,
                "uso " + objeto.useTime + " · maná " + objeto.mana + " · daño " + objeto.damage + " · rareza " + objeto.rare);
            C223("el contrato del cubo: deriva 145 · cierre 30 · brillo 18 · radio 160 · golpea cada 22 · hasta 3",
                MetronomoTardioProyectil.Deriva == 145 && MetronomoTardioProyectil.Cierra == 30 && MetronomoTardioProyectil.Brilla == 18
                && MetronomoTardioProyectil.RadioDelEstallido == 160 && MetronomoTardioProyectil.CadaCuantoGolpea == 22
                && MetronomoTardioProyectil.GolpesMaximos == 3,
                MetronomoTardioProyectil.Deriva + " · " + MetronomoTardioProyectil.Cierra + " · " + MetronomoTardioProyectil.Brilla + " · "
                + MetronomoTardioProyectil.RadioDelEstallido + " · " + MetronomoTardioProyectil.CadaCuantoGolpea + " · "
                + MetronomoTardioProyectil.GolpesMaximos);
            int dañoDelEstallido = Math.Max(1, (int)(objeto.damage * MetronomoTardioProyectil.DanoDelEstallido * 3f));
            C223("el estallido hiere con el 30 % del arma por cada uno de los tres golpes (23 de daño de área)",
                dañoDelEstallido == 23 && dañoDelEstallido < objeto.damage,
                "daño del arma " + objeto.damage + " × " + MetronomoTardioProyectil.DanoDelEstallido.ToString("0.0") + " × 3 = " + dañoDelEstallido);

            // (4) EsHerible, campo por campo, sobre un muñeco de verdad
            int idxSonda = Muñeco223(_centro + new Vector2(0f, -140f));
            NPC sonda = idxSonda >= 0 ? Main.npc[idxSonda] : null;
            bool herible = sonda != null && MetronomoTardioProyectil.EsHerible(sonda);
            bool inmortal = false, aSalvo = false, amistoso = false, noPersiguible = false;
            if (sonda != null)
            {
                bool chaseable = sonda.chaseable, immortal = sonda.immortal, dontTakeDamage = sonda.dontTakeDamage, friendly = sonda.friendly;
                sonda.immortal = true; inmortal = !MetronomoTardioProyectil.EsHerible(sonda); sonda.immortal = immortal;
                sonda.dontTakeDamage = true; aSalvo = !MetronomoTardioProyectil.EsHerible(sonda); sonda.dontTakeDamage = dontTakeDamage;
                sonda.friendly = true; amistoso = !MetronomoTardioProyectil.EsHerible(sonda); sonda.friendly = friendly;
                sonda.chaseable = false; noPersiguible = !MetronomoTardioProyectil.EsHerible(sonda); sonda.chaseable = chaseable;
            }
            bool nula = !MetronomoTardioProyectil.EsHerible(null);
            if (sonda != null) sonda.active = false;   // la sonda se despide: no estorba
            C223("EsHerible acepta al muñeco negro de la casa y rechaza a quien es inmortal, está a salvo, es amistoso, no persiguible o nulo",
                herible && inmortal && aSalvo && amistoso && noPersiguible && nula,
                "muñeco " + herible + " · rechaza inmortal " + inmortal + " · a salvo " + aSalvo + " · amistoso " + amistoso
                + " · no persiguible " + noPersiguible + " · nulo " + nula);

            // (5) LA BOLSA (por reflexión sobre Contenido, que es protected)
            MethodInfo contenido = typeof(BolsaCategoria).GetMethod("Contenido", BindingFlags.NonPublic | BindingFlags.Instance);
            ModItem maestra = null;
            foreach (ModItem it in ModContent.GetContent<ModItem>())
            {
                if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") _v223Bolsa = it;
                if (it.GetType().Name == "BolsaMaestra") maestra = it;
            }
            bool enLaBolsa = false, sinRepetir = true, enElCofre = false;
            int delArma = 0, deLaV6222 = 0;
            string detalleBolsa = "no se encontró la bolsa";
            if (_v223Bolsa != null && contenido != null)
            {
                _v223EnLaBolsa = (List<(int tipo, int pila)>)contenido.Invoke(_v223Bolsa, null);
                var vistas = new HashSet<int>();
                foreach (var par in _v223EnLaBolsa)
                {
                    if (!vistas.Add(par.tipo)) sinRepetir = false;
                    if (par.tipo == tipoArma && par.pila == 1) delArma++;
                    if (BolsaDeLasArmasDeEfectos.EsNuevaDeLaV6222(par.tipo)) deLaV6222++;
                }
                enLaBolsa = delArma == 1;
                detalleBolsa = "dentro " + _v223EnLaBolsa.Count + " · el Metrónomo " + delArma + " vez/veces · de la v6.222 " + deLaV6222
                    + " · repetidas " + (_v223EnLaBolsa.Count - vistas.Count);
                if (maestra != null)
                {
                    var cofre = (List<(int tipo, int pila)>)contenido.Invoke(maestra, null);
                    foreach (var par in cofre) if (par.tipo == _v223Bolsa.Type) enElCofre = true;
                }
            }
            C223("la Bolsa de las Armas de Efectos contiene al Metrónomo Tardío una sola vez y son 34 armas sin repetir (7 + 26 + 1)",
                enLaBolsa && _v223EnLaBolsa.Count == 34 && sinRepetir, detalleBolsa);
            C223("el arma única de la v6.223 es el Metrónomo (EsElArmaDeLaV6223) y ya no se cuenta entre las 26 de la v6.222",
                BolsaDeLasArmasDeEfectos.EsElArmaDeLaV6223(tipoArma) && !BolsaDeLasArmasDeEfectos.EsNuevaDeLaV6222(tipoArma)
                && deLaV6222 == 26,
                "EsElArmaDeLaV6223 " + BolsaDeLasArmasDeEfectos.EsElArmaDeLaV6223(tipoArma)
                + " · EsNuevaDeLaV6222(metrónomo) " + BolsaDeLasArmasDeEfectos.EsNuevaDeLaV6222(tipoArma)
                + " · armas de la v6.222 dentro " + deLaV6222 + "/26");
            C223("la bolsa viaja dentro de la Bolsa Maestra (el cofre de la casa)", enElCofre,
                maestra == null ? "no se encontró la Bolsa Maestra" : (enElCofre ? "está en la lista del cofre" : "FALTA en el cofre"));

            // (6) «LLEVA EL KIT» (la v6.223 lo aprieta): solo la bolsa o el Metrónomo
            if (_v223Bolsa != null)
            {
                Quitar222(p, _v223Bolsa.Type);
                foreach (var par in _v223EnLaBolsa) Quitar222(p, par.tipo);
                bool sinNada = !BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                p.inventory[30].SetDefaults(tipoArma);
                bool conElArmaNueva = BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                p.inventory[30].TurnToAir();
                bool conUnArmaVieja = false;
                if (_v223EnLaBolsa.Count > 1)
                {
                    p.inventory[30].SetDefaults(_v223EnLaBolsa[0].tipo);
                    conUnArmaVieja = BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                    p.inventory[30].TurnToAir();
                }
                // (el nombre lo dice todo: «sin nada» es NO llevar el kit)
                C223("«lleva el kit» quien trae la bolsa o el Metrónomo Tardío; un arma vieja de la v6.221 o de la v6.222 NO basta",
                    sinNada && conElArmaNueva && !conUnArmaVieja,
                    "sin nada " + sinNada + " (no lleva el kit) · con el Metrónomo " + conElArmaNueva + " · con un arma vieja " + conUnArmaVieja);

                // (7) LA REGLA R8 DE LA CASA CON EL GANCHO REAL: quien ya trae
                // las 33 armas viejas (y guardó la bolsa en un cofre) recibe la
                // bolsa al entrar al mundo y, al abrirla, SOLO el Metrónomo.
                int entregadas = 0;
                foreach (var par in _v223EnLaBolsa)
                {
                    if (par.tipo == tipoArma) continue;
                    if (entregadas < 58) p.inventory[entregadas++].SetDefaults(par.tipo);
                }
                int bolsas = -1, metronomoAntes = -1, metronomoDespues = -1, unaDeCada = 0, mal = 0;
                int myViejo = Main.myPlayer, redVieja = Main.netMode;
                var deLaCasa = p.GetModPlayer<global::AethonMod.Content.Players.JugadorDePruebas>();
                try
                {
                    Main.myPlayer = 0;
                    Main.netMode = 0;
                    deLaCasa.OnEnterWorld();
                    RecogerDelSuelo(p);
                    bolsas = Total222(p, _v223Bolsa.Type);
                    metronomoAntes = Total222(p, tipoArma);
                    if (bolsas == 1) _v223Bolsa.RightClick(p);
                    metronomoDespues = Total222(p, tipoArma);
                }
                finally { Main.myPlayer = myViejo; Main.netMode = redVieja; }
                foreach (var par in _v223EnLaBolsa)
                {
                    int n = Total222(p, par.tipo);
                    if (n == 1) unaDeCada++; else mal++;
                }
                C223("R8: quien ya trae las 33 armas viejas recibe la bolsa al entrar (una sola) y, al abrirla, le llega SOLO el Metrónomo Tardío — las 34, una de cada, nada duplicada",
                    bolsas == 1 && metronomoAntes == 0 && metronomoDespues == 1 && unaDeCada == _v223EnLaBolsa.Count && mal == 0,
                    "bolsas " + bolsas + " · el Metrónomo antes de abrir " + metronomoAntes + " y después " + metronomoDespues
                    + " · una de cada " + unaDeCada + "/" + _v223EnLaBolsa.Count + (mal > 0 ? " · mal contadas " + mal : ""));
                // el banco sigue con las manos limpias
                Quitar222(p, _v223Bolsa.Type);
                foreach (var par in _v223EnLaBolsa) Quitar222(p, par.tipo);
            }

            // (8) EL POLVO Y LA ESTELA. EL POLVO VA POR FUENTE: tML no expone
            // el contenido de OTRO mod al arnés (la lección del banco de las runas)
            bool polvoBien = false;
            string polvoDetalle = "sin fuente";
            try
            {
                string fuente = System.IO.File.ReadAllText(content + "Dusts/PolvosDeLaLibreria.cs");
                polvoBien = fuente.Contains("class PolvoChispaTardia : PolvoDeLaLibreria")
                    && fuente.Contains("Texture => \"AethonMod/Content/Dusts/PolvoChispaTardia\"");
                polvoDetalle = polvoBien ? "hereda de la tubería (vía fuente)" : "la clase no hereda o no apunta a la textura";
            }
            catch (Exception ex) { polvoDetalle = ex.GetType().Name; }
            C223("el polvo ChispaTardia está registrado (hereda de la tubería de la casa)", polvoBien, polvoDetalle);
            bool estela = SistemaDeEstelas.TieneEstela(tipoProyectil);
            C223("la esfera deja estela degradada ámbar→blanca (la 30.ª clase de estela)",
                estela, estela ? SistemaDeEstelas.Registradas + " clases registradas" : "SIN estela");

            // (9) LOS TEXTOS en los dos idiomas del mod
            string clave = "Mods.AethonMod.Items.MetronomoTardio.";
            bool espanol = CambiarIdioma222(GameCulture.CultureName.Spanish);
            string nombreEs = Language.GetTextValue(clave + "DisplayName"), consejoEs = Language.GetTextValue(clave + "Tooltip");
            bool ingles = CambiarIdioma222(GameCulture.CultureName.English);
            string nombreEn = Language.GetTextValue(clave + "DisplayName"), consejoEn = Language.GetTextValue(clave + "Tooltip");
            string bolsaEn = Language.GetTextValue("Mods.AethonMod.Items.BolsaDeLasArmasDeEfectos.Tooltip");
            CambiarIdioma222(GameCulture.CultureName.Spanish);   // el resto del banco corre en español (la base del mod)
            bool textos = espanol && ingles && nombreEs == "Metrónomo Tardío" && nombreEn == "Tardy Metronome"
                && consejoEs.Contains("tres veces") && consejoEn.Contains("three times")
                && bolsaEn.Contains("Tardy Metronome");
            C223("el arma tiene nombre y consejo en español (es-ES) y en inglés (en-US), y la bolsa anuncia al Metrónomo en inglés",
                textos, "es «" + nombreEs + "» · en «" + nombreEn + "» · la bolsa en inglés "
                + (bolsaEn.Contains("Tardy Metronome") ? "lo nombra" : "NO lo nombra"));

            Mod elMod = ModLoader.GetMod("AethonMod");
            C223("el mod dice ser la v6.223", elMod != null && elMod.Version.ToString().StartsWith("6.223", StringComparison.Ordinal),
                elMod == null ? "no se encontró el mod" : "versión " + elMod.Version);

            Disparar223(0);
        }

        // ══════════════════════════ EL USO REAL DEL ARMA ══════════════════════════
        private static void Disparar223(int escena)
        {
            _v223Escena = escena;
            _v223Who = -1;
            ResetearCuenta223();
            _v223EnCierre = _v223EnBrillo = _v223EnMuerte = -1;
            _v223EdadAlCerrar = _v223GolpesAlCerrar = _v223RelojAntes = 0;
            _v223PresaAlCerrar = -2;
            _v223CierreMaximo = _v223CierreAnterior = _v223VelocidadMaximaEnBrillo = _v223DistanciaAlMorir = _v223DistanciaAlCerrar = 0f;
            _v223CierreMonotono = true;
            _v223DistanciaDelPrimerGolpe = -1f;
            _v223MaximaTrasElGolpe = _v223MaximoDesvio = 0f;
            _v223MinimaTrasElGolpe = float.MaxValue;
            _v223MuestrasDeCurva = 0;
            _v223PresaMuerta = _v223Soltada = false;
            _v223CentroAntesDeMorir = Vector2.Zero;

            Player p = Main.player[0];
            p.active = true;
            p.dead = false;
            p.Center = _centro;
            p.velocity = Vector2.Zero;
            int tipoProyectil = ModContent.ProjectileType<MetronomoTardioProyectil>();
            Item objeto = new Item(ModContent.ItemType<MetronomoTardio>());
            // el rumbo: arriba a la derecha (la curva sube, los muñecos quedan en
            // el cielo); la escena sin presa va hacia el otro lado para no cruzarse
            // con los muñecos de la primera
            Vector2 dir = escena == 1 ? new Vector2(-0.970f, -0.243f)
                : new Vector2(MathF.Cos(-0.55f), MathF.Sin(-0.55f));
            dir.Normalize();
            Vector2 paso = dir * objeto.shootSpeed;
            Vector2 nace = p.MountedCenter;
            var antes = new HashSet<int>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile q = Main.projectile[i];
                if (q != null && q.active && q.type == tipoProyectil) antes.Add(i);
            }
            int mi = Main.myPlayer, nacidos = 0;
            try
            {
                Main.myPlayer = 0;
                bool naceElJuego = objeto.ModItem.Shoot(p, new EntitySource_ItemUse_WithAmmo(p, objeto, 1),
                    nace, paso, objeto.shoot, objeto.damage, objeto.knockBack);
                if (naceElJuego)
                    Projectile.NewProjectile(p.GetSource_ItemUse(objeto), nace, paso, objeto.shoot, objeto.damage, objeto.knockBack, 0);
            }
            finally { Main.myPlayer = mi; }
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile q = Main.projectile[i];
                if (q == null || !q.active || q.type != tipoProyectil || antes.Contains(i)) continue;
                _v223Who = i;
                nacidos++;
            }
            C223("el uso real del arma nace UNA esfera (el Shoot del ítem, la puerta del dueño) — escena " + escena,
                nacidos == 1, "nacidos " + nacidos + (nacidos > 0 ? " · casilla " + _v223Who : ""));
            if (nacidos != 1) { Cerrar223(); return; }

            Projectile esfera = Main.projectile[_v223Who];
            _v223TickNacio = _tick;
            _v223Nace = esfera.Center;
            _v223PasoDeNacimiento = esfera.velocity;

            // LOS MUÑECOS: la presa plantada SOBRE LA CURVA DE DERIVA de la esfera
            // (DerivaEn, la cuenta exacta de la IA) en su tick 40 — como un
            // jugador que apunta donde el cubo va a pasar
            if (escena != 1)
            {
                // la última escena repite el disparo de la primera: la presa
                // vieja se retira y estrena otra en el mismo sitio (el vecino
                // y el lejano de la primera escena se quedan de testigos)
                if (_v223Muñecos[0] >= 0 && _v223Muñecos[0] < Main.maxNPCs && Main.npc[_v223Muñecos[0]] != null)
                    Main.npc[_v223Muñecos[0]].active = false;
                Vector2 sitio = _v223Nace + MetronomoTardioProyectil.DerivaEn(40, _v223PasoDeNacimiento);
                _v223Muñecos[0] = Muñeco223(sitio);
                _v223Sitio[0] = sitio;
            }
            if (escena == 0)
            {
                Vector2 vecino = _v223Sitio[0] + Vector2.UnitY * -90f, lejos = _v223Sitio[0] + Vector2.UnitY * -260f;
                _v223Muñecos[1] = Muñeco223(vecino); _v223Sitio[1] = vecino;
                _v223Muñecos[2] = Muñeco223(lejos); _v223Sitio[2] = lejos;
            }

            if (escena == 0)
            {
                NPC presa = _v223Muñecos[0] >= 0 ? Main.npc[_v223Muñecos[0]] : null;
                C223("la presa quedó sobre la curva de deriva (donde el cubo pasa en su tick 40), con un vecino a 90 px y un lejano a 260 px",
                    _v223Muñecos[0] >= 0 && _v223Muñecos[1] >= 0 && _v223Muñecos[2] >= 0,
                    _v223Muñecos[0] >= 0
                        ? "presa en (" + ((int)_v223Sitio[0].X - (int)_v223Nace.X) + ", " + ((int)_v223Sitio[0].Y - (int)_v223Nace.Y) + " px del disparo · casillas "
                          + _v223Muñecos[0] + "/" + _v223Muñecos[1] + "/" + _v223Muñecos[2]
                        : "sin muñeco de práctica");
                C223("la esfera nace en fase deriva (ai[0]=0), atraviesa muros y no muere antes de su propio cierre (penetra −1, timeLeft 233)",
                    esfera.ai[0] == 0f && !esfera.tileCollide && esfera.penetrate == -1
                    && esfera.timeLeft == MetronomoTardioProyectil.Deriva + MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla + 40,
                    "ai[0]=" + esfera.ai[0] + " · tileCollide=" + esfera.tileCollide + " · penetra " + esfera.penetrate
                    + " · timeLeft " + esfera.timeLeft);
                C223("nace con el paso lento del arma (5 px/tick) sin desvío: la curva del banco y la del juego son la misma",
                    (esfera.velocity - paso).Length() < 0.01f && Math.Abs(esfera.velocity.Length() - 5f) < 0.01f,
                    "paso (" + esfera.velocity.X.ToString("0.00") + ", " + esfera.velocity.Y.ToString("0.00") + ") · rápido " + esfera.velocity.Length().ToString("0.00") + " px/t");
                C223("LA PUERTA VANILLA CERRADA: CanHitNPC dice que no a la presa (el daño pasa solo por el golpe manual, con su compás y su tope)",
                    presa != null && ProjectileLoader.CanHitNPC(esfera, presa) == false,
                    presa == null ? "sin presa para preguntarle" : "ProjectileLoader.CanHitNPC(presa) = " + ProjectileLoader.CanHitNPC(esfera, presa));
            }
            Volar223();
        }

        // ══════════════════════════ 1: LA ESFERA EN VUELO ══════════════════════════
        private static void EnVuelo223()
        {
            Muestrear223();
            Projectile esfera = _v223Who >= 0 ? Main.projectile[_v223Who] : null;
            if (esfera == null || !esfera.active)
            {
                // murió: ¿tras el cierre y el brillo? Entonces fue el estallido
                _v223DistanciaAlMorir = DistanciaALaPresa223(_v223CentroAntesDeMorir);
                if (_v223EnCierre >= 0 && _v223EnBrillo >= 0) _v223EnMuerte = _tick;
                Avanzar223();
                return;
            }
            int edad = _tick - _v223TickNacio;
            if (edad > MetronomoTardioProyectil.Deriva + MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla + 60)
            {
                C223("la esfera estalla a tiempo (a más tardar 145 + 30 + 18 ticks de vuelo) — escena " + _v223Escena,
                    false, "viva en el tick " + edad + " de su vuelo · fase ai[0]=" + esfera.ai[0]);
                esfera.Kill();
                Avanzar223();
                return;
            }

            // LOS GOLPES los anota el GlobalNPC del arnés (AnotarGolpe223) en
            // cada HitEffect; las fases se leen tick a tick de la máquina de
            // estados del proyectil (ai[0] = fase, ai[1] = reloj, ai[2] = cierre)
            float fase = esfera.ai[0];
            int reloj = (int)esfera.ai[1];
            var modulo = esfera.ModProjectile as MetronomoTardioProyectil;
            if (fase == 0f) _v223RelojAntes = reloj;
            if (fase == 1f || fase == 2f)
            {
                if (_v223EnCierre < 0)
                {
                    _v223EnCierre = _tick;
                    _v223EdadAlCerrar = _v223RelojAntes + 1;
                    _v223GolpesAlCerrar = modulo != null ? modulo.Golpes : -1;
                    _v223PresaAlCerrar = modulo != null ? modulo.Presa : -2;
                    _v223DistanciaAlCerrar = DistanciaALaPresa223(esfera.Center);
                    _v223CierreAnterior = esfera.ai[2];
                }
                if (esfera.ai[2] < _v223CierreAnterior - 0.0001f) _v223CierreMonotono = false;   // el easing no retrocede
                _v223CierreAnterior = esfera.ai[2];
                _v223CierreMaximo = Math.Max(_v223CierreMaximo, esfera.ai[2]);
            }
            if (fase == 2f)
            {
                if (_v223EnBrillo < 0) _v223EnBrillo = _tick;
                _v223VelocidadMaximaEnBrillo = Math.Max(_v223VelocidadMaximaEnBrillo, esfera.velocity.Length());
            }

            float distancia = DistanciaALaPresa223(esfera.Center);
            if (_v223PorGancho[0] > 0 && distancia >= 0f)
            {
                if (_v223DistanciaDelPrimerGolpe < 0f) _v223DistanciaDelPrimerGolpe = distancia;
                else
                {
                    _v223MaximaTrasElGolpe = Math.Max(_v223MaximaTrasElGolpe, distancia);
                    _v223MinimaTrasElGolpe = Math.Min(_v223MinimaTrasElGolpe, distancia);
                }
            }

            // la escena sin presa mide su curva: el centro contra DerivaEn tick a tick
            if (_v223Escena == 1 && fase == 0f && reloj >= 1)
            {
                float desvio = (esfera.Center - _v223Nace - MetronomoTardioProyectil.DerivaEn(reloj, _v223PasoDeNacimiento)).Length();
                _v223MaximoDesvio = Math.Max(_v223MaximoDesvio, desvio);
                _v223MuestrasDeCurva++;
            }

            // la escena de la presa que muere: al primer golpe la presa desaparece
            if (_v223Escena == 2)
            {
                if (!_v223PresaMuerta && _v223PorGancho[0] >= 1 && _v223Muñecos[0] >= 0)
                {
                    Main.npc[_v223Muñecos[0]].active = false;
                    _v223PresaMuerta = true;
                    _v223TickDeLaMuerte = _tick;
                    Registrar("[v6.223] METRONOMO223 · la presa muere tras el primer golpe (tick " + _tick
                        + ", edad " + edad + "): a ver si la esfera la suelta");
                }
                else if (_v223PresaMuerta && !_v223Soltada && modulo != null && modulo.Presa == -1)
                {
                    _v223Soltada = true;
                    Registrar("[v6.223] METRONOMO223 · la esfera soltó a su presa muerta " + (_tick - _v223TickDeLaMuerte)
                        + " ticks después (Presa = −1) y retoma la deriva");
                }
            }
            _v223CentroAntesDeMorir = esfera.Center;
        }

        // ══════════════════════════ 2: EL ASIENTO (40 ticks tras el estallido) ═══════
        private static void Asentar223(int t)
        {
            Muestrear223();
            if (t < 40) return;
            Evaluar223();
        }

        private static void Evaluar223()
        {
            // (si la esfera murió sin las fases, el estallido no fue: edad −1)
            if (_v223EnMuerte < 0) _v223EnMuerte = _tick - 40;
            int duracionDelCierre = _v223EnCierre >= 0 && _v223EnBrillo >= 0 ? _v223EnBrillo - _v223EnCierre : -1;
            int duracionDelBrillo = _v223EnBrillo >= 0 ? _v223EnMuerte - _v223EnBrillo : -1;
            bool fases = _v223EnCierre >= 0 && _v223EnBrillo >= 0;
            bool duracionesBien = duracionDelCierre >= MetronomoTardioProyectil.Cierra && duracionDelCierre <= MetronomoTardioProyectil.Cierra + 1
                && duracionDelBrillo >= MetronomoTardioProyectil.Brilla && duracionDelBrillo <= MetronomoTardioProyectil.Brilla + 1;
            string duraciones = "cierre " + duracionDelCierre + " ticks (30) · brillo " + duracionDelBrillo + " ticks (18) · ai[2] máximo "
                + _v223CierreMaximo.ToString("0.00") + (_v223CierreMonotono ? " · easing sin retrocesos" : " · EL EASING RETROCEDE");

            if (_v223Escena == 0)
            {
                var ticks = _v223GolpesEn[0];
                int compás1 = ticks.Count > 1 ? ticks[1] - ticks[0] : -1;
                int compás2 = ticks.Count > 2 ? ticks[2] - ticks[1] : -1;
                int hastaElEstallido = ticks.Count > 3 ? ticks[3] - ticks[2] : -1;
                string cuenta = "golpes a la presa " + ticks.Count + " en los ticks [" + string.Join(", ", ticks) + "] · compases "
                    + compás1 + " y " + compás2 + " ticks · nació en " + _v223TickNacio + " · la cuenta del cubo al cerrar "
                    + _v223GolpesAlCerrar + " · " + Cuentas223(0);

                C223("LA ESCENA COMPLETA — la esfera hiere por roce al llegar a su presa (el primer golpe a menos de 60 px de ella)",
                    ticks.Count >= 4 && _v223DistanciaDelPrimerGolpe >= 0f && _v223DistanciaDelPrimerGolpe <= 60f,
                    "el primer golpe a " + _v223DistanciaDelPrimerGolpe.ToString("0") + " px · " + cuenta);
                C223("tras el primer golpe la esfera queda COLGADA de su presa (nunca a más de 60 px, y llega a pegársele: a 20 px o menos)",
                    _v223MaximaTrasElGolpe <= 60f && _v223MinimaTrasElGolpe <= 20f,
                    "tras el golpe: lo más lejos " + _v223MaximaTrasElGolpe.ToString("0") + " px · lo más cerca "
                    + _v223MinimaTrasElGolpe.ToString("0") + " px · al cerrar " + _v223DistanciaAlCerrar.ToString("0") + " px");
                C223("EL MULTI-HIT DEL ORIGINAL: tres golpes de deriva a la misma presa, uno cada 22 ticks",
                    ticks.Count >= 3 && compás1 >= MetronomoTardioProyectil.CadaCuantoGolpea - 1 && compás1 <= MetronomoTardioProyectil.CadaCuantoGolpea + 1
                    && compás2 >= MetronomoTardioProyectil.CadaCuantoGolpea - 1 && compás2 <= MetronomoTardioProyectil.CadaCuantoGolpea + 1,
                    "medidos " + compás1 + " y " + compás2 + " ticks (22)");
                // LA CUENTA DE LOS TICKS: el reloj del arnés (_tick) avanza en
                // PostUpdateWorld, AL FINAL de cada actualización del mundo.
                // El gancho del golpe corre dentro de la actualización (durante
                // la IA del proyectil) y lee el _tick de antes: por eso el
                // golpe del cubo lleva UN tick menos que la muestra de su
                // fase. «El mismo tick» es: la primera muestra del cierre es
                // la muestra inmediata a la del golpe, y el reloj del cubo al
                // cerrar (ai[1]) es el del golpe: nació + (golpe + 1 − nació).
                int edadDelTercerGolpe = ticks.Count > 2 ? ticks[2] + 1 - _v223TickNacio : -1;
                C223("el TERCER golpe dispara el cierre (el mismo tick, mucho antes de los 145): el cubo va colgado de su presa y su cuenta dice 3",
                    ticks.Count >= 3 && _v223EnCierre == ticks[2] + 1 && _v223EdadAlCerrar == edadDelTercerGolpe
                    && _v223EdadAlCerrar < MetronomoTardioProyectil.Deriva && _v223GolpesAlCerrar == 3 && _v223PresaAlCerrar == _v223Muñecos[0],
                    "cerró en la muestra " + _v223EnCierre + " (la inmediata a la del tercer golpe, en " + (ticks.Count > 2 ? ticks[2] : -1) + ") con "
                    + _v223EdadAlCerrar + " ticks de vuelo (el reloj del golpe " + edadDelTercerGolpe + ") · Golpes " + _v223GolpesAlCerrar
                    + " · Presa " + _v223PresaAlCerrar + " (casilla " + _v223Muñecos[0] + ")");
                C223("el estallido hiere UNA vez más a la presa (3 de deriva + 1 de área = 4, tras el cierre y el brillo) y nunca más",
                    ticks.Count == 4 && hastaElEstallido >= MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla - 1
                    && hastaElEstallido <= MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla + 2,
                    "del tercer golpe al estallido " + hastaElEstallido + " ticks (48) · golpes en total " + ticks.Count + " (4)");
                C223("el estallido alcanza al vecino (a 90 px: dentro de los 160) y lo hiere una sola vez",
                    _v223PorGancho[1] == 1 && _v223PorBamboleo[1] == 1, Cuentas223(1));
                C223("el estallido respeta su radio: el muñeco lejano (a 260 px) no recibe nada",
                    _v223PorGancho[2] == 0 && _v223PorBamboleo[2] == 0 && _v223PorVida[2] == 0, Cuentas223(2));
                C223("el cubo estalla SOBRE su presa, suspendido en el aire (a 40 px o menos; en el brillo no se mueve)",
                    _v223DistanciaAlMorir <= 40f && _v223DistanciaAlCerrar <= 40f && _v223VelocidadMaximaEnBrillo <= 0.25f,
                    "al morir " + _v223DistanciaAlMorir.ToString("0") + " px de su presa · velocidad máxima en el brillo "
                    + _v223VelocidadMaximaEnBrillo.ToString("0.000") + " px/t");
                // LA CRUZ DE LAS TRES CUENTAS: la vida solo puede esconder un golpe que cayó en el tick de regeneración
                bool laVidaDice = true;
                for (int k = 0; k < 3; k++)
                    if (_v223PorGancho[k] != _v223PorBamboleo[k]
                        || _v223PorVida[k] > _v223PorGancho[k] || _v223PorVida[k] < _v223PorGancho[k] - _v223EnRegeneración[k]) laVidaDice = false;
                C223("las tres cuentas del banco dicen lo mismo (el gancho HitEffect, el bamboleo del muñeco y la vida que pierde)",
                    laVidaDice && _v223PorGancho[0] == 4,
                    Cuentas223(0) + " · vecino: " + Cuentas223(1) + " · lejano: " + Cuentas223(2));
                C223("las fases en orden: cierre (30 ticks, el easing llega a 1) → brillo (18 ticks) → estallido",
                    fases && duracionesBien && _v223CierreMaximo >= 0.99f && _v223CierreMonotono, duraciones);
                _v223Who = -1;
                Disparar223(1);
                return;
            }

            bool nadie = _v223PorGancho[0] == 0 && _v223PorGancho[1] == 0 && _v223PorGancho[2] == 0
                && _v223PorBamboleo[0] == 0 && _v223PorBamboleo[1] == 0 && _v223PorBamboleo[2] == 0
                && _v223PorVida[0] == 0 && _v223PorVida[1] == 0 && _v223PorVida[2] == 0;
            string nadieDetalle = "presa: " + Cuentas223(0) + " · vecino: " + Cuentas223(1) + " · lejano: " + Cuentas223(2);
            if (_v223Escena == 1)
            {
                C223("SIN PRESA la esfera deriva sobre su curva determinista (DerivaEn: desvío máximo de 2 px o menos, medido tick a tick)",
                    _v223MuestrasDeCurva >= MetronomoTardioProyectil.Deriva - 10 && _v223MaximoDesvio <= 2f,
                    _v223MuestrasDeCurva + " muestras · desvío máximo " + _v223MaximoDesvio.ToString("0.000") + " px");
                C223("sin presa la esfera cierra sola a los 145 ticks de deriva (sin un solo golpe)",
                    _v223EdadAlCerrar >= MetronomoTardioProyectil.Deriva && _v223EdadAlCerrar <= MetronomoTardioProyectil.Deriva + 1
                    && _v223GolpesAlCerrar == 0 && _v223PresaAlCerrar == -1,
                    "cerró con " + _v223EdadAlCerrar + " ticks de vuelo · Golpes " + _v223GolpesAlCerrar + " · Presa " + _v223PresaAlCerrar);
                C223("su cierre (30) y su brillo (18) terminan en el estallido, y el estallido no hiere a nadie",
                    fases && duracionesBien && _v223CierreMaximo >= 0.99f && _v223CierreMonotono && nadie, duraciones + " · " + nadieDetalle);
                _v223Who = -1;
                // los muñecos de la primera escena SE QUEDAN: la última escena
                // dispara por el mismo rumbo, así que el vecino y el lejano
                // siguen en su sitio y sirven de testigos
                Disparar223(2);
                return;
            }

            bool vecinosIntactos = _v223PorGancho[1] == 0 && _v223PorBamboleo[1] == 0 && _v223PorVida[1] == 0
                && _v223PorGancho[2] == 0 && _v223PorBamboleo[2] == 0 && _v223PorVida[2] == 0;
            C223("si la presa muere tras el primer golpe, la esfera la SUELTA (Presa = −1) y retoma su deriva",
                _v223PresaMuerta && _v223Soltada && _v223PorGancho[0] == 1 && _v223PorVida[0] <= 1,
                "presa muerta " + _v223PresaMuerta + " · soltada " + _v223Soltada + " · " + Cuentas223(0));
            C223("sin los tres golpes, cierra sola a los 145 ticks (no se queda colgada de un fantasma); su deriva pasa de largo junto al vecino y su estallido no hiere a nadie",
                _v223EdadAlCerrar >= MetronomoTardioProyectil.Deriva && _v223EdadAlCerrar <= MetronomoTardioProyectil.Deriva + 1
                && _v223GolpesAlCerrar == 1 && _v223PresaAlCerrar == -1
                && fases && duracionesBien && _v223CierreMaximo >= 0.99f && _v223CierreMonotono && vecinosIntactos,
                "cerró con " + _v223EdadAlCerrar + " ticks de vuelo · Golpes " + _v223GolpesAlCerrar + " · Presa " + _v223PresaAlCerrar
                + " · " + duraciones + " · vecino: " + Cuentas223(1) + " · lejano: " + Cuentas223(2));

            C223("el Registro de la casa no anota ni un fallo durante el banco",
                RegistroSistema.TotalFallos == _v223FallosCasa, RegistroSistema.TotalFallos - _v223FallosCasa + " fallos nuevos");
            Cerrar223();
        }

        private static void Cerrar223()
        {
            if (_v223Cerrado) return;
            _v223Cerrado = true;
            _v223Who = -1;
            QuitarMuñecos223();   // los muñecos del banco se retiran al cerrar
            SinSpawns223 = false;   // los nacimientos naturales vuelven
            Registrar("v6.223 · METRONOMO223 · RESUMEN: " + (_v223Bien + _v223Mal) + " comprobaciones · BIEN "
                + _v223Bien + " · MAL " + _v223Mal + " · resultado: " + (_v223Mal == 0 ? "VERDE" : "ROJO"));
            // el informe de siempre (NaN, violaciones del lote, el registro de
            // la casa) y la salida: el lanzador del arnés espera el ARNES_FIN
            try { Informe(null); } catch { }
            Terminar(_v223Mal == 0 ? 0 : 7);
        }

        // ══════════════════════════ LAS TEXTURAS, POR PÍXELES ══════════════════════════
        private static byte[] LeerPng223(string ruta, out int ancho, out int alto)
        {
            ancho = alto = 0;
            if (!System.IO.File.Exists(ruta)) return null;
            using (var ms = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(ruta)))
            {
                nint p = Fna3d.ReadImageStream(ms, out ancho, out alto, out int largo);
                if (p == nint.Zero) { ancho = alto = 0; return null; }
                var datos = new byte[largo];
                System.Runtime.InteropServices.Marshal.Copy(p, datos, 0, largo);
                Fna3d.FNA3D_Image_Free(p);
                return datos;
            }
        }

        private static int Alfa223(byte[] d, int w, int x, int y) => d[(y * w + x) * 4 + 3];

        /// <summary>El alfa máximo del marco exterior de «grosor» píxeles.</summary>
        private static int Borde223(byte[] d, int w, int h, int grosor)
        {
            int max = 0;
            for (int i = 0; i < w; i++)
                for (int g = 0; g < grosor; g++)
                    max = Math.Max(max, Math.Max(Alfa223(d, w, i, g), Alfa223(d, w, i, h - 1 - g)));
            for (int j = 0; j < h; j++)
                for (int g = 0; g < grosor; g++)
                    max = Math.Max(max, Math.Max(Alfa223(d, w, g, j), Alfa223(d, w, w - 1 - g, j)));
            return max;
        }

        /// <summary>
        /// El NÚCLEO SOLAR: 60×60, blanco en el centro y ámbar hacia afuera
        /// (el «sol» del original), el cuerpo se apaga antes del borde y el
        /// borde queda EXACTAMENTE en alfa 0. No es un disco liso: lleva TRES
        /// VETAS DE PLASMA en espiral, y por eso su fila central se extiende
        /// (un segundo lomo más allá del valle) mientras su columna cae.
        /// Los umbrales son los del PNG real (perfil_texturas_v6223.py).
        /// </summary>
        private static bool Nucleo223(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 60 || h != 60) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            int centro = Alfa223(d, w, 30, 30), cerca = Alfa223(d, w, 30, 38), media = Alfa223(d, w, 30, 46), lejos = Alfa223(d, w, 30, 58);
            int lomo = Alfa223(d, w, 14, 30), valle = Alfa223(d, w, 18, 30), borde = Borde223(d, w, h, 1);
            int r = d[(30 * w + 30) * 4], g = d[(30 * w + 30) * 4 + 1], b = d[(30 * w + 30) * 4 + 2];
            int g14 = d[(44 * w + 30) * 4 + 1], b14 = d[(44 * w + 30) * 4 + 2];      // a 14 px del centro: ámbar claro
            int g28 = d[(58 * w + 30) * 4 + 1], b28 = d[(58 * w + 30) * 4 + 2];      // a 28 px: naranja casi apagado
            bool cuerpo = centro >= 240 && cerca >= 225 && media >= 40 && media <= 110 && lejos <= 30 && borde == 0;
            bool color = r == 255 && g >= 250 && b >= 245 && g14 >= 225 && g14 <= 250 && b14 <= g14 - 40 && g28 >= 150 && b28 <= 100;
            bool vetas = lomo > valle + 20 && Math.Abs(lomo - Alfa223(d, w, 30, 44)) >= 30;
            bool bien = cuerpo && color && vetas;
            porQué = "60×60 · alfa centro " + centro + " · a 8 px " + cerca + " · a 16 px " + media + " · a 28 px " + lejos
                + " · lomo de las vetas " + lomo + " (valle " + valle + ") · rgb centro " + r + "/" + g + "/" + b
                + " · a 14 px " + d[(44 * w + 30) * 4] + "/" + g14 + "/" + b14 + " · a 28 px " + d[(58 * w + 30) * 4] + "/" + g28 + "/" + b28
                + " · borde " + borde + (cuerpo ? "" : " · EL CUERPO NO SE APAGA BIEN") + (color ? "" : " · EL COLOR NO VA DEL BLANCO AL ÁMBAR")
                + (vetas ? "" : " · SIN VETAS DE PLASMA");
            return bien;
        }

        /// <summary>LA NEBULOSA: 96×96 en escala de grises, toda opaca, con
        /// rango de luminancia amplio y PERIÓDICA (la última columna empalma
        /// con la primera: el recorte de la cara se desplaza sin salto).</summary>
        private static bool Nebulosa223(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 96 || h != 96) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            int minimo = 255, maximo = 0, alfaMinimo = 255, noGrises = 0;
            long costura = 0;
            var niveles = new HashSet<int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    int r = d[i], g = d[i + 1], b = d[i + 2];
                    if (d[i + 3] < alfaMinimo) alfaMinimo = d[i + 3];
                    if (r != g || g != b) noGrises++;
                    if (r < minimo) minimo = r;
                    if (r > maximo) maximo = r;
                    niveles.Add(r);
                    if (x == w - 1) costura += Math.Abs(r - d[(y * w) * 4]);   // última columna contra la primera
                    if (y == h - 1) costura += Math.Abs(r - d[x * 4]);           // última fila contra la primera
                }
            long costuraMedia = costura / (2L * w);
            bool bien = alfaMinimo == 255 && noGrises == 0 && maximo - minimo >= 120 && niveles.Count >= 64 && costuraMedia <= 10;
            porQué = "96×96 · alfa mínimo " + alfaMinimo + " · luminancia " + minimo + "–" + maximo + " · niveles " + niveles.Count
                + " · costura " + costuraMedia + " · píxeles no grises " + noGrises;
            return bien;
        }

        /// <summary>Las ESTRELLAS: 96×96 en alfa, blancas, con el borde de 2 px
        /// en alfa 0 y puntos brillantes entre el polvo de estrellas chicas.</summary>
        private static bool Estrellas223(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 96 || h != 96) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            int opacas = 0, brillantes = 0, noBlancas = 0, borde = Borde223(d, w, h, 2);
            for (int i = 0; i < w * h; i++)
            {
                int a = d[i * 4 + 3];
                if (a > 128) opacas++;
                if (a >= 250) brillantes++;
                if (a > 0 && (d[i * 4] != 255 || d[i * 4 + 1] != 255 || d[i * 4 + 2] != 255)) noBlancas++;
            }
            int porCiento = opacas * 100 / (w * h);
            bool bien = borde == 0 && noBlancas == 0 && porCiento >= 3 && porCiento <= 10 && brillantes >= 16;
            porQué = "96×96 · opaca " + porCiento + " % · brillantes " + brillantes + " · borde de 2 px " + borde + " · no blancas " + noBlancas;
            return bien;
        }

        /// <summary>El MARCO: 36×36, el aro de 30 px con sus esquineras, el
        /// CENTRO transparente (la ventana por la que se ve el espacio) y el
        /// borde en alfa 0.</summary>
        private static bool Marco223(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 36 || h != 36) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            int opacas = 0, noBlancas = 0, borde = Borde223(d, w, h, 1);
            for (int i = 0; i < w * h; i++)
            {
                int a = d[i * 4 + 3];
                if (a > 128) opacas++;
                if (a > 0 && (d[i * 4] != 255 || d[i * 4 + 1] != 255 || d[i * 4 + 2] != 255)) noBlancas++;
            }
            int porCiento = opacas * 100 / (w * h);
            bool bien = borde == 0 && noBlancas == 0 && porCiento >= 15 && porCiento <= 40
                && Alfa223(d, w, 4, 4) > 128 && Alfa223(d, w, 31, 31) > 128
                && Alfa223(d, w, 18, 4) > 128 && Alfa223(d, w, 4, 18) > 128 && Alfa223(d, w, 18, 18) == 0;
            porQué = "36×36 · opaca " + porCiento + " % · esquineras " + Alfa223(d, w, 4, 4) + "/" + Alfa223(d, w, 31, 31)
                + " · centro " + Alfa223(d, w, 18, 18) + " · borde " + borde + " · no blancas " + noBlancas;
            return bien;
        }

        /// <summary>Una MÁSCARA blanca de la casa (el arma y el polvo): su
        /// lado, el borde en alfa 0, algo de dibujo dentro y nada de color.</summary>
        private static Auditora223 Mascara223(int lado, int minimo, int maximo)
            => (byte[] d, int w, int h, out string porQué) =>
            {
                porQué = "";
                if (d == null || w != lado || h != lado) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
                int opacas = 0, noBlancas = 0, borde = Borde223(d, w, h, 1);
                for (int i = 0; i < w * h; i++)
                {
                    int a = d[i * 4 + 3];
                    if (a > 128) opacas++;
                    if (a > 0 && (d[i * 4] != 255 || d[i * 4 + 1] != 255 || d[i * 4 + 2] != 255)) noBlancas++;
                }
                int porCiento = opacas * 100 / (w * h);
                bool bien = borde == 0 && noBlancas == 0 && porCiento >= minimo && porCiento <= maximo;
                porQué = lado + "×" + lado + " · opaca " + porCiento + " % · borde " + borde + " · no blancas " + noBlancas;
                return bien;
            };
    }

    /// <summary>El ojo del banco del metrónomo: GlobalNPC.HitEffect — la
    /// puerta por la que pasa TODO golpe a un NPC (el manual también). Y el
    /// portero: mientras corre el banco, ningún enemigo natural nace.</summary>
    public class GolpesDelArnes6223 : GlobalNPC
    {
        public override void HitEffect(NPC npc, NPC.HitInfo hit) => ArnesSistema.AnotarGolpe223(npc, hit);

        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            if (!ArnesSistema.SinSpawns223) return;
            maxSpawns = 0;
            spawnRate = int.MaxValue;
        }
    }
}
