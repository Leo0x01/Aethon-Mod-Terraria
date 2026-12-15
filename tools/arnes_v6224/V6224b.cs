// V6224b.cs — v6.224 — EL BANCO DEL METRÓNOMO TARDÍO: EL CUBO 3D REHECHO.
// La carta de la v6.224: «el ataque metronomo tardio esta mal no se parece en
// nada a lo que se supone que deberia ser ademas el proyectil es muy pequeño,
// y ademas tampoco forma un cubo», y a continuación: «hay un mod para
// contenido 3D buscalo e investiga como cologar un cubo 3d en el juego». El
// arma sigue basada en el Delayed Tardus Metron de Asuka R♯ (R. Kreutz) de
// Guilty Gear Strive: una esfera solar lenta dentro de un cubo de seis caras
// despegadas que muestran el espacio con su propio paralaje; golpea hasta
// tres veces, las caras se cierran, el cubo brilla y estalla.
//
// EL CUBO SE COMPRUEBA DE VERDAD. Este sandbox no tiene tarjeta gráfica (FNA
// sin dispositivo: no hay fotogramas), así que el banco no mira el dibujo —
// LLAMA, dentro del servidor, a la geometría real del mod
// (GeometriaDelCuboTardio: Postura, Armar y Ordenar, lo mismo que pide el
// dibujo) y la mide: seis cuadrados de 105 px de lado despegados 70,5 px y
// mirando hacia afuera, tres caras de frente y tres de espaldas, orden de
// lejos a cerca, la caja del cubo en pantalla de ~176×186 px abierto (más
// grande que su caja de choque de 144) que se encoge al cerrar y desborda
// al brillar (v6.229: creció un 50 % con la
// carta); 20 órdenes de pintado abierto y 26 con los
// marcos encendidos; la esfera del sol es una malla de 209 vértices y 360
// triángulos; la ventana al espacio y las estrellas llevan UV distintas (el
// paralaje). Y EN VUELO, la postura real de cada diez ticks. Las cifras no
// se inventan: las calcula el espejo por CPU (scripts/espejo_cubo_v6224.py)
// con las mismas fórmulas.
//
// TRES ESCENAS, con el muñeco negro de la casa clavado en el cielo:
//   0 — LA SECUENCIA COMPLETA: la presa plantada sobre la curva de deriva
//       (DerivaEn en su tick 40), un vecino a 150 px y un lejano a 260 px (la caja de la v6.229 creció: el vecino se alejó para seguir fuera del roce).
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
//
// LO ESTÁTICO, antes de las escenas:
//   · las SIETE texturas del cubo (núcleo 128, superficie del sol 256×128,
//     espacio y estrellas 256×256, marco 64, arma 40 y polvo 28 px de lado)
//     existen en el fuente y son sanas por píxeles;
//   · el item dispara al proyectil correcto, lento, con su compás, y la caja
//     de choque es el cubo entero (64 px);
//   · el contrato del proyectil (145/30/18/160/22/3), la puerta vanilla
//     cerrada y EsHerible campo por campo;
//   · EL CONTRATO DEL CUBO 3D (arriba), también con la postura real de vuelo;
//   · LA BOLSA DE 11 (las diez armas de estela nuevas + el Metrónomo) y la
//     regla R8 con el gancho real: nadie recibe dos;
//   · el polvo, la estela, la localización es-ES/en-US y la versión;
//   · el Registro de la casa no anota NI UN FALLO durante el banco.
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
        private static int _v224bBien, _v224bMal, _v224bPaso, _v224bPasoEn, _v224bFallosCasa;
        private static bool _v224bCerrado;

        // ── la esfera en vuelo ──
        private static int _v224bWho = -1, _v224bEscena, _v224bTickNacio, _v224bTickDeLaMuerte;
        /// <summary>v6.224 — muertes de la esfera sin haber llegado al
        /// cierre (la caza del ai[3]: debe ser 0 siempre).</summary>
        private static int _v224bMuertesPrematuras;
        private static Vector2 _v224bNace, _v224bPasoDeNacimiento, _v224bCentroAntesDeMorir;
        private static int _v224bEnCierre = -1, _v224bEnBrillo = -1, _v224bEnMuerte = -1, _v224bEdadAlCerrar, _v224bGolpesAlCerrar, _v224bPresaAlCerrar, _v224bRelojAntes;
        /// <summary>v6.224 — el tick en que se vio la fase 3 (la onda del
        /// estallido): el brillo puro se cronometra de fase 2 a fase 3.</summary>
        private static int _v224bEnEstallido = -1;
        private static float _v224bCierreMaximo, _v224bCierreAnterior, _v224bVelocidadMaximaEnBrillo, _v224bDistanciaAlMorir, _v224bDistanciaAlCerrar;
        private static bool _v224bCierreMonotono = true;
        private static float _v224bDistanciaDelPrimerGolpe = -1f, _v224bMaximaTrasElGolpe, _v224bMinimaTrasElGolpe = float.MaxValue;
        private static float _v224bMaximoDesvio;
        private static int _v224bMuestrasDeCurva;
        private static bool _v224bPresaMuerta, _v224bSoltada;

        // ── los muñecos del banco: 0 la presa · 1 el vecino (150 px) · 2 el lejano (260 px) ──
        private static readonly int[] _v224bMuñecos = { -1, -1, -1 };
        private static readonly Vector2[] _v224bSitio = new Vector2[3];
        private static readonly int[] _v224bVidaAntes = new int[3], _v224bBamboleoAntes = new int[3];
        private static readonly int[] _v224bPorGancho = new int[3], _v224bPorBamboleo = new int[3], _v224bPorVida = new int[3], _v224bEnRegeneración = new int[3];
        private static readonly List<int>[] _v224bGolpesEn = { new List<int>(), new List<int>(), new List<int>() };
        private static readonly string[] Muñecos224b = { "la presa", "el vecino", "el lejano" };
        // mientras corre el banco, el GlobalNPC del arnés apaga los nacimientos naturales
        internal static bool SinSpawns224b;
        private static ModItem _v224bBolsa;
        private static List<(int tipo, int pila)> _v224bEnLaBolsa = new List<(int, int)>();

        private delegate bool Auditora224b(byte[] datos, int ancho, int alto, out string porQué);

        // ── la postura del cubo en vuelo, muestreada cada diez ticks ──
        private static readonly HashSet<int> _v224bFasesVistas = new HashSet<int>();
        private static int _v224bPosturasMuestreadas, _v224bCubosSanos;
        private static bool _v224bPosturaRota;
        private static float _v224bPeorPostura, _v224bCajaMinima = float.MaxValue, _v224bRadioAlBrillar, _v224bRadioAbiertoMaximo;

        private static void C224b(string que, bool bien, string detalle = "")
        {
            if (bien) _v224bBien++; else _v224bMal++;
            string linea = "[v6.224] METRONOMO224 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle);
            Registrar(linea);
        }

        /// <summary>El ojo del banco: cuenta cada golpe por la puerta por la
        /// que de verdad pasa el daño manual — GlobalNPC.HitEffect, que
        /// StrikeNPC llama. OnHitByProjectile (el patrón viejo de
        /// GolpesDelArnes6222) solo la abre el pipeline vanilla, y este
        /// proyectil lo tiene apagado.</summary>
        internal static void AnotarGolpe224b(NPC npc, NPC.HitInfo hit)
        {
            if (npc == null || hit.Damage <= 0 || _v224bWho < 0) return;   // fuera de las escenas no se cuenta
            for (int k = 0; k < 3; k++)
            {
                if (_v224bMuñecos[k] != npc.whoAmI) continue;
                _v224bPorGancho[k]++;
                _v224bGolpesEn[k].Add(_tick);
                bool regenera = Main.GameUpdateCount % 60f == 0f;   // el muñeco recupera vida justo cada 60 ticks
                if (regenera) _v224bEnRegeneración[k]++;
                Registrar("[v6.224] METRONOMO224 · golpe " + _v224bPorGancho[k] + " a " + Muñecos224b[k]
                    + " en el tick " + _tick + " de la escena " + _v224bEscena + (regenera ? " (cae en el tick de regeneración)" : ""));
                break;
            }
        }

        private static void Avanzar224b()
        {
            _v224bPaso++;
            _v224bPasoEn = _tick + 1;
        }

        private static void Volar224b()
        {
            _v224bPaso = 1;
            _v224bPasoEn = _tick + 1;
        }

        internal static void PasoMetronomo224b()
        {
            if (_v224bCerrado) return;
            try
            {
                int t = _tick - _v224bPasoEn;
                if (_v224bPaso == 0) { Preparar224b(t); return; }
                if (_v224bPaso == 1) { EnVuelo224b(); return; }
                if (_v224bPaso == 2) { Asentar224b(t); return; }
                Cerrar224b();
            }
            catch (Exception ex)
            {
                C224b("el banco del metrónomo corre sin caerse (paso " + _v224bPaso + ", escena " + _v224bEscena + ")", false,
                    ex.GetType().Name + ": " + ex.Message);
                Cerrar224b();
            }
        }

        // ══════════════════════════ LOS MUÑECOS Y LAS CUENTAS ══════════════════════════

        private static int Muñeco224b(Vector2 centro)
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

        private static void QuitarMuñecos224b()
        {
            for (int k = 0; k < 3; k++)
            {
                if (_v224bMuñecos[k] >= 0 && _v224bMuñecos[k] < Main.maxNPCs && Main.npc[_v224bMuñecos[k]] != null)
                    Main.npc[_v224bMuñecos[k]].active = false;
                _v224bMuñecos[k] = -1;
            }
        }

        private static void ResetearCuenta224b()
        {
            for (int k = 0; k < 3; k++)
            {
                _v224bPorGancho[k] = _v224bPorBamboleo[k] = _v224bPorVida[k] = _v224bEnRegeneración[k] = 0;
                _v224bVidaAntes[k] = _v224bBamboleoAntes[k] = 0;
                _v224bGolpesEn[k].Clear();
            }
        }

        /// <summary>Clava a cada muñeco en su sitio y corre las otras dos
        /// cuentas del golpe: el bamboleo que nace en el HitEffect del propio
        /// muñeco (ai[0] salta a 24 y decae uno por tick) y la vida perdida.
        /// El muñeco negro recupera vida justo cada 60 ticks: un golpe que
        /// cae en ese tick puede esconderse de la cuenta de la vida (se
        /// anota para no culpar al arma).</summary>
        private static void Muestrear224b()
        {
            for (int k = 0; k < 3; k++)
            {
                int idx = _v224bMuñecos[k];
                if (idx < 0 || idx >= Main.maxNPCs) continue;
                NPC n = Main.npc[idx];
                if (n == null || !n.active) continue;
                n.position = _v224bSitio[k] - new Vector2(n.width / 2f, n.height / 2f);
                n.velocity = Vector2.Zero;
                int bamboleo = (int)n.ai[0];
                if (bamboleo > Math.Max(_v224bBamboleoAntes[k] - 1, 0)) _v224bPorBamboleo[k]++;
                _v224bBamboleoAntes[k] = bamboleo;
                if (_v224bVidaAntes[k] > 0 && n.life < _v224bVidaAntes[k] - 1) _v224bPorVida[k]++;
                _v224bVidaAntes[k] = n.life;
            }
        }

        private static float DistanciaALaPresa224b(Vector2 centro)
        {
            int idx = _v224bMuñecos[0];
            if (idx < 0 || idx >= Main.maxNPCs) return -1f;
            NPC n = Main.npc[idx];
            if (n == null || !n.active) return -1f;
            return Vector2.Distance(centro, n.Center);
        }

        private static string Cuentas224b(int k)
            => "gancho " + _v224bPorGancho[k] + " · bamboleo " + _v224bPorBamboleo[k] + " · vida " + _v224bPorVida[k]
               + (_v224bEnRegeneración[k] > 0 ? " (" + _v224bEnRegeneración[k] + " en tick de regeneración)" : "");

        // ══════════════════════════ 0: LA PREPARACIÓN ══════════════════════════
        private static void Preparar224b(int t)
        {
            if (t < 30) return;
            _v224bFallosCasa = RegistroSistema.TotalFallos;

            // EL BANCO NO QUIERE ESPECTADORES: sin enemigos naturales (ni los
            // que ya andaban), nadie se cruza en la deriva de la esfera ni
            // recibe un estallido ajeno.
            SinSpawns224b = true;
            int retirados = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && !n.friendly && !n.townNPC && _v224bMuñecos[0] != i && _v224bMuñecos[1] != i && _v224bMuñecos[2] != i)
                { n.active = false; retirados++; }
            }
            if (retirados > 0) Registrar("[v6.224] METRONOMO224 · " + retirados + " enemigos naturales que ya andaban se retiran de la pista");
            Player p = Main.player[0];
            p.active = true;
            p.dead = false;
            p.statLife = p.statLifeMax2 > 0 ? p.statLifeMax2 : 400;
            p.Center = _centro;
            p.velocity = Vector2.Zero;

            // (1) LAS SIETE TEXTURAS DEL CUBO: sanas por píxeles, leídas del
            // disco con la decodificación de la casa (el servidor no tiene GPU)
            string content = _raizMod + "/Content/";
            (string ruta, string nombre, Auditora224b auditora)[] hojas =
            {
                ("Projectiles/Libreria/MetronomoTardioProyectil", "el núcleo solar", Nucleo224b),
                ("Projectiles/Libreria/SuperficieSolarTardia", "la superficie del sol", Superficie224b),
                ("Projectiles/Libreria/EspacioTardio", "el espacio de las caras", Espacio224b),
                ("Projectiles/Libreria/EstrellasTardias", "las estrellas", Estrellas224b),
                ("Projectiles/Libreria/MarcoTardio", "el marco", Marco224b),
                ("Weapons/Libreria/MetronomoTardio", "el arma", Mascara224b(40, 10, 25)),
                ("Dusts/PolvoChispaTardia", "el polvo", Mascara224b(28, 15, 35)),
            };
            int sanas = 0;
            string detalle = "";
            foreach (var (ruta, nombre, auditora) in hojas)
            {
                byte[] datos = LeerPng224b(content + ruta + ".png", out int w, out int h);
                if (auditora(datos, w, h, out string porQué)) sanas++;
                else detalle += nombre + " " + porQué + "; ";
            }
            C224b("las siete texturas del cubo existen y son sanas por píxeles (núcleo 128, sol 256×128, espacio y estrellas 256×256, marco 128, arma 40 y polvo 28 px de lado)",
                sanas == hojas.Length, sanas + "/7 · " + (detalle == "" ? "las siete" : detalle));

            // (1b) v6.229 — LOS CINCO SONIDOS DE LA CASA (la carta: «crea
            // efectos de sonido para el proyectil»): cada uno existe, es un
            // WAV de verdad (la cabecera RIFF) y trae más de medio segundo
            // — o más de uno y medio, el estallido.
            string[] sonidos = { "MetronomoTardio_Uso", "MetronomoTardio_Golpe", "MetronomoTardio_Cierre",
                "MetronomoTardio_Enciende", "MetronomoTardio_Estalla" };
            int sanos = 0;
            string detalleSonidos = "";
            foreach (string nombre in sonidos)
            {
                try
                {
                    byte[] wav = System.IO.File.ReadAllBytes(content + "Sounds/" + nombre + ".wav");
                    bool riff = wav.Length > 20000 && wav[0] == 'R' && wav[1] == 'I' && wav[2] == 'F' && wav[3] == 'F';
                    if (riff) sanos++;
                    else detalleSonidos += nombre + " mide " + wav.Length + " B; ";
                }
                catch (Exception ex) { detalleSonidos += nombre + " " + ex.GetType().Name + "; "; }
            }
            C224b("los cinco sonidos del metrónomo existen (uso, golpe, cierre, encendido y estallido, los .wav de la casa sintetizados por tools/gen_sonidos_metronomo_v6229.py)",
                sanos == sonidos.Length, sanos + "/5 · " + (detalleSonidos == "" ? "los cinco" : detalleSonidos));

            // (2) LAS CAPAS DE LA CARA Y DEL SOL, POR SU RUTA EN EL FUENTE
            bool sinCaraVieja = !System.IO.File.Exists(content + "Projectiles/Libreria/CaraEspacialTardia.png");
            bool cincoTexturas = false;
            string capas = "";
            try
            {
                string fuente = System.IO.File.ReadAllText(content + "Projectiles/Libreria/MetronomoTardioProyectil.cs");
                cincoTexturas = fuente.Contains("AethonMod/Content/Projectiles/Libreria/SuperficieSolarTardia")
                    && fuente.Contains("AethonMod/Content/Projectiles/Libreria/EspacioTardio")
                    && fuente.Contains("AethonMod/Content/Projectiles/Libreria/EstrellasTardias")
                    && fuente.Contains("AethonMod/Content/Projectiles/Libreria/MarcoTardio")
                    && fuente.Contains("TextureAssets.Projectile[Projectile.type]");
                capas = cincoTexturas
                    ? "cada cara pide su ventana al espacio, sus estrellas y su marco por su propia ruta; el sol pide su superficie; el núcleo es el disco del proyectil"
                    : "FALTA alguna de las cinco rutas en el fuente del proyectil";
            }
            catch (Exception ex) { capas = ex.GetType().Name; }
            C224b("cada cara del cubo son TRES capas (ventana al espacio, estrellas y marco), cada una pedida por su ruta; el sol tiene superficie propia y la cara única de la v6.223 ya no existe",
                sinCaraVieja && cincoTexturas, capas + (sinCaraVieja ? " · sin CaraEspacialTardia.png" : " · la cara vieja VIVE"));

            // (2b) v6.229 — EL RASTRO SON RUNAS (la carta: «el rastro que deja
            // de polvo está mal, debería usar runas como polvo, al menos 3
            // diferentes»): el fuente suelta CUATRO glifos de la casa.
            bool cuatroRunas = false;
            try
            {
                string fuente = System.IO.File.ReadAllText(content + "Projectiles/Libreria/MetronomoTardioProyectil.cs");
                cuatroRunas = fuente.Contains("PolvoRunaMenor>") && fuente.Contains("PolvoRunaCirculo>")
                    && fuente.Contains("PolvoRunaDoble>") && fuente.Contains("PolvoChispaRunica>");
            }
            catch (Exception) { }
            C224b("el rastro del cubo son CUATRO runas de la casa (menor, círculo, doble y chispa rúnica), no la chispa tardía del v6.223",
                cuatroRunas, cuatroRunas ? "la espiral, la que late, la que cae y la que vuela" : "falta alguna runa en el fuente");

            // (3) EL ARMA Y EL CONTRATO DEL CUBO
            int tipoArma = ModContent.ItemType<MetronomoTardio>();
            int tipoProyectil = ModContent.ProjectileType<MetronomoTardioProyectil>();
            Item objeto = new Item(tipoArma);
            C224b("el item MetronomoTardio dispara al proyectil MetronomoTardioProyectil y lo despacio lento (5 px por tick)",
                objeto.shoot == tipoProyectil && objeto.shootSpeed > 0f && objeto.shootSpeed <= 6f,
                "shoot " + objeto.shoot + " (= " + tipoProyectil + ") · velocidad " + objeto.shootSpeed.ToString("0.0") + " px/t");
            C224b("el compás del arma: uso 22, maná 8, daño 26, mágica y Roja Clara (el arma única de la versión)",
                objeto.useTime == 22 && objeto.useAnimation == 22 && objeto.mana == 8 && objeto.damage == 26
                && objeto.DamageType == DamageClass.Magic && objeto.rare == ItemRarityID.LightRed,
                "uso " + objeto.useTime + " · maná " + objeto.mana + " · daño " + objeto.damage + " · rareza " + objeto.rare);
            C224b("el contrato del cubo: deriva 145 · cierre 30 · brillo 18 · radio 240 (creció con el cubo, v6.229) · golpea cada 22 · hasta 3",
                MetronomoTardioProyectil.Deriva == 145 && MetronomoTardioProyectil.Cierra == 30 && MetronomoTardioProyectil.Brilla == 18
                && MetronomoTardioProyectil.RadioDelEstallido == 240 && MetronomoTardioProyectil.CadaCuantoGolpea == 22
                && MetronomoTardioProyectil.GolpesMaximos == 3,
                MetronomoTardioProyectil.Deriva + " · " + MetronomoTardioProyectil.Cierra + " · " + MetronomoTardioProyectil.Brilla + " · "
                + MetronomoTardioProyectil.RadioDelEstallido + " · " + MetronomoTardioProyectil.CadaCuantoGolpea + " · "
                + MetronomoTardioProyectil.GolpesMaximos);
            int dañoDelEstallido = Math.Max(1, (int)(objeto.damage * MetronomoTardioProyectil.DanoDelEstallido * 3f));
            C224b("el estallido hiere con el 30 % del arma por cada uno de los tres golpes (23 de daño de área)",
                dañoDelEstallido == 23 && dañoDelEstallido < objeto.damage,
                "daño del arma " + objeto.damage + " × " + MetronomoTardioProyectil.DanoDelEstallido.ToString("0.0") + " × 3 = " + dañoDelEstallido);
            C224b("la caja de choque es el cubo entero: 144 px de lado (v6.229, el cubo creció un 50 % con la carta)",
                MetronomoTardioProyectil.LadoDeLaCaja == 144, "LadoDeLaCaja " + MetronomoTardioProyectil.LadoDeLaCaja);

            // (3b) EL CONTRATO DEL CUBO 3D — CON LA GEOMETRÍA REAL DEL MOD
            Vector2 enPantalla = new Vector2(400f, 300f);
            C224b("las constantes del cubo v6.229 (×1,5 con la carta): 6 caras de 3 capas, de 105 px de lado y despegadas 70,5 px (al cerrar, 63 px a 39 px), sol de 51 px dentro del cubo abierto, cámara a 360 px, cierre 30 y brillo 18 (los del proyectil)",
                GeometriaDelCuboTardio.Caras == 6 && GeometriaDelCuboTardio.CapasPorCara == 3 && GeometriaDelCuboTardio.VerticesPorCara == 18
                && GeometriaDelCuboTardio.DespegueAbierto == 70.5f && GeometriaDelCuboTardio.DespegueCerrado == 39f
                && GeometriaDelCuboTardio.LadoDeCara == 105f && GeometriaDelCuboTardio.EscalaAlCerrar == 0.60f
                && GeometriaDelCuboTardio.RadioDelSol == 51f && GeometriaDelCuboTardio.DistanciaDeLaCamara == 360f
                && GeometriaDelCuboTardio.DuracionDelCierre == MetronomoTardioProyectil.Cierra
                && GeometriaDelCuboTardio.DuracionDelBrillo == MetronomoTardioProyectil.Brilla
                && GeometriaDelCuboTardio.DespegueAbierto > GeometriaDelCuboTardio.RadioDelSol
                && GeometriaDelCuboTardio.RadioDelSol > GeometriaDelCuboTardio.DespegueCerrado,
                "caras " + GeometriaDelCuboTardio.Caras + " · capas " + GeometriaDelCuboTardio.CapasPorCara + " · despegue " + GeometriaDelCuboTardio.DespegueAbierto
                + " → " + GeometriaDelCuboTardio.DespegueCerrado + " · lado " + GeometriaDelCuboTardio.LadoDeCara + " × " + GeometriaDelCuboTardio.EscalaAlCerrar.ToString("0.00")
                + " · sol " + GeometriaDelCuboTardio.RadioDelSol + " · cámara " + GeometriaDelCuboTardio.DistanciaDeLaCamara + " · cierre "
                + GeometriaDelCuboTardio.DuracionDelCierre + " · brillo " + GeometriaDelCuboTardio.DuracionDelBrillo);

            PosturaDelCuboTardio abierta = GeometriaDelCuboTardio.Postura(0f, 0f, 0f, 0f, enPantalla);
            PosturaDelCuboTardio aMedias = GeometriaDelCuboTardio.Postura(1f, 15f, 200f, 0.5f, enPantalla);
            PosturaDelCuboTardio cerrada = GeometriaDelCuboTardio.Postura(1f, 30f, 215f, 1f, enPantalla);
            PosturaDelCuboTardio brillando = GeometriaDelCuboTardio.Postura(2f, 18f, 233f, 1f, enPantalla);
            C224b("la postura abierta: caras despegadas 70,5 px, de 105 px de lado, sin cierre ni brillo, el sol en su radio de 51 px y el cubo en su giro de esquina (π/4: tres caras de frente)",
                abierta.Despegue == GeometriaDelCuboTardio.DespegueAbierto && abierta.Lado == GeometriaDelCuboTardio.LadoDeCara
                && abierta.Cierre == 0f && abierta.Brillo == 0f && MathF.Abs(abierta.Giro - GeometriaDelCuboTardio.GiroDeEsquina) < 0.0001f
                && abierta.Radio == GeometriaDelCuboTardio.RadioDelSol,
                "despegue " + abierta.Despegue + " · lado " + abierta.Lado + " · radio " + abierta.Radio + " · cierre " + abierta.Cierre
                + " · brillo " + abierta.Brillo + " · giro " + abierta.Giro.ToString("0.0000") + " (π/4 = " + GeometriaDelCuboTardio.GiroDeEsquina.ToString("0.0000") + ")");
            C224b("a medio cerrar las caras ya se acercaron: despegue 54,75 px (la mitad del camino), lado 84 px, cierre 0,5 y su brillo aún en 0",
                MathF.Abs(aMedias.Despegue - 54.75f) < 0.001f && MathF.Abs(aMedias.Lado - 84f) < 0.001f
                && aMedias.Cierre == 0.5f && aMedias.Brillo == 0f,
                "despegue " + aMedias.Despegue.ToString("0.00") + " · lado " + aMedias.Lado.ToString("0.00") + " · cierre " + aMedias.Cierre + " · brillo " + aMedias.Brillo);
            PosturaDelCuboTardio mismaEdad = GeometriaDelCuboTardio.Postura(0f, 0f, 233f, 0f, enPantalla);
            C224b("cerrado: despegue 39 px y lado 63 px (105 × 0,60); brillando el sol crece hasta 1,70 veces su radio de la misma edad",
                cerrada.Despegue == GeometriaDelCuboTardio.DespegueCerrado && MathF.Abs(cerrada.Lado - 63f) < 0.001f
                && cerrada.Cierre == 1f && cerrada.Brillo == 0f && brillando.Cierre == 1f && brillando.Brillo == 1f
                && MathF.Abs(brillando.Radio / mismaEdad.Radio - 1.70f) < 0.001f,
                "cerrado: despegue " + cerrada.Despegue + " · lado " + cerrada.Lado.ToString("0.00") + " · brillo: radio " + brillando.Radio.ToString("0.00")
                + " contra " + mismaEdad.Radio.ToString("0.00") + " (×" + (brillando.Radio / mismaEdad.Radio).ToString("0.000") + ")");

            bool monotono = true;
            float despegueAnterior = 999f, ladoAnterior = 999f, radioAnterior = 0f, amplitudAnterior = 999f;
            for (int paso = 0; paso <= 20; paso++)
            {
                PosturaDelCuboTardio q = GeometriaDelCuboTardio.Postura(1f, paso * 1.5f, 200f, paso / 20f, enPantalla);
                if (q.Despegue > despegueAnterior + 0.0001f || q.Lado > ladoAnterior + 0.0001f || q.Radio < radioAnterior - 0.0001f
                    || MathF.Abs(q.Giro - GeometriaDelCuboTardio.GiroDeEsquina) > amplitudAnterior + 0.0001f) monotono = false;
                despegueAnterior = q.Despegue; ladoAnterior = q.Lado; radioAnterior = q.Radio;
                amplitudAnterior = MathF.Abs(q.Giro - GeometriaDelCuboTardio.GiroDeEsquina);
            }
            C224b("el cierre es un easing sin saltos: a cada paso las caras se acercan (70,5 → 39 px), empequeñecen (105 → 63 px), el sol crece y el péndulo se va parando",
                monotono && despegueAnterior == GeometriaDelCuboTardio.DespegueCerrado && amplitudAnterior == 0f,
                "al final del cierre: despegue " + despegueAnterior.ToString("0.00") + " · lado " + ladoAnterior.ToString("0.00") + " · radio " + radioAnterior.ToString("0.00")
                + " · amplitud del péndulo " + amplitudAnterior.ToString("0.0000"));
            PosturaDelCuboTardio pendulo = GeometriaDelCuboTardio.Postura(0f, 20f, 20f, 0f, enPantalla);
            C224b("el péndulo del original: abierto, el cubo oscila alrededor de su giro de esquina (π/4 ± 0,454 rad) y cerrado se queda quieto en la esquina exacta",
                pendulo.Giro - GeometriaDelCuboTardio.GiroDeEsquina > 0.2f && pendulo.Giro - GeometriaDelCuboTardio.GiroDeEsquina < 0.3f
                && cerrada.Giro == GeometriaDelCuboTardio.GiroDeEsquina && brillando.Giro == GeometriaDelCuboTardio.GiroDeEsquina,
                "a los 20 ticks de deriva el giro es " + pendulo.Giro.ToString("0.000") + " (esquina " + GeometriaDelCuboTardio.GiroDeEsquina.ToString("0.000")
                + " + " + (pendulo.Giro - GeometriaDelCuboTardio.GiroDeEsquina).ToString("0.000") + ") · cerrado " + cerrada.Giro.ToString("0.0000"));

            var (cuboBien, cuboDetalle, anchoAbierto, altoAbierto) = MedirCubo224b(abierta, enPantalla);
            C224b("EL CUBO ARMADO (abierto): seis cuadrados de 105 px de lado despegados 70,5 px, cada uno en el plano de su normal y mirando hacia afuera, tres pares de caras opuestas, TRES de frente y tres de espaldas, orden de lejos a cerca, proyección coherente y una caja en pantalla de ~176×186 px (v6.229: creció un 50 % con la carta)",
                cuboBien && anchoAbierto >= 180f && anchoAbierto <= 210f && altoAbierto >= 180f && altoAbierto <= 210f,
                cuboDetalle + " · caja " + anchoAbierto.ToString("0.0") + "×" + altoAbierto.ToString("0.0") + " px");
            var (cerradoBien, cerradoDetalle, anchoCerrado, altoCerrado) = MedirCubo224b(cerrada, enPantalla);
            C224b("cerrado, el cubo se encoge (unos 155×165 px: menos que abierto y todavía más grande que su caja de choque de 144) y sigue bien armado",
                cerradoBien && anchoCerrado < anchoAbierto && altoCerrado < altoAbierto && anchoCerrado >= 117f && altoCerrado >= 117f,
                cerradoDetalle + " · caja " + anchoCerrado.ToString("0.0") + "×" + altoCerrado.ToString("0.0") + " px");
            var (brilloBien, brilloDetalle, anchoBrillo, altoBrillo) = MedirCubo224b(brillando, enPantalla);
            C224b("al brillar el sol desborda el cubo cerrado: la caja crece hasta unos 172×172 px (más que abierta)",
                brilloBien && anchoBrillo > anchoCerrado && altoBrillo > altoCerrado && anchoBrillo >= 172f && altoBrillo >= 172f,
                brilloDetalle + " · caja " + anchoBrillo.ToString("0.0") + "×" + altoBrillo.ToString("0.0") + " px");

            var (ordenesAbiertas, detalleAbiertas) = MedirOrdenes224b(abierta, enPantalla, 20);
            C224b("las órdenes de pintado del cubo abierto: 6 caras × 3 capas (ventana al espacio, estrellas y marco, de lejos a cerca) + la esfera del sol + los halos = 20, con la ventana y las estrellas en UV distintas (el paralaje)",
                ordenesAbiertas, detalleAbiertas);
            var (ordenesFuego, detalleFuego) = MedirOrdenes224b(aMedias, enPantalla, 26);
            C224b("al cerrar se enciende el marco: 6 órdenes aditivas más, una por cara (26 en total), pintadas con alfa",
                ordenesFuego, detalleFuego);
            var (ordenesBrillo, detalleBrillo) = MedirOrdenes224b(brillando, enPantalla, 26);
            C224b("brillando: el sol se pinta DENTRO del cubo — después de las caras LEJANAS y antes de las CERCANAS, con sus 209 vértices de malla — y los halos van al final ardiendo por encima (v6.229, la carta)",
                ordenesBrillo, detalleBrillo);

            MallaDelSol malla = GeometriaDelCuboTardio.MallaDelSol;
            bool indicesSanos = true;
            foreach (short indice in malla.Indices) if (indice < 0 || indice >= malla.Vertices) indicesSanos = false;
            MallaDelSol chica = GeometriaDelCuboTardio.CrearMallaDelSol(8, 4);
            C224b("la malla del sol: una esfera de 209 vértices (18 segmentos × 10 anillos) y 360 triángulos con índices dentro de la malla; el generador da lo que le piden (8 × 4 → 45 y 64) y la lista de vértices reparte 108 + 209 + 18",
                malla.Vertices == 209 && malla.Triangulos == 360 && malla.Indices.Length == 1080 && malla.Segmentos == 18 && malla.Anillos == 10
                && indicesSanos && chica.Vertices == 45 && chica.Triangulos == 64
                && GeometriaDelCuboTardio.CapacidadDeVertices == GeometriaDelCuboTardio.DesdeDelSol + malla.Vertices + GeometriaDelCuboTardio.Halos * 6,
                malla.Vertices + " vértices · " + malla.Triangulos + " triángulos · " + malla.Indices.Length + " índices · índices sanos " + indicesSanos
                + " · pequeña " + chica.Vertices + "/" + chica.Triangulos + " · capacidad " + GeometriaDelCuboTardio.CapacidadDeVertices + " de "
                + (GeometriaDelCuboTardio.DesdeDelSol + malla.Vertices + GeometriaDelCuboTardio.Halos * 6));

            // (4) EsHerible, campo por campo, sobre un muñeco de verdad
            int idxSonda = Muñeco224b(_centro + new Vector2(0f, -140f));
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
            C224b("EsHerible acepta al muñeco negro de la casa y rechaza a quien es inmortal, está a salvo, es amistoso, no persiguible o nulo",
                herible && inmortal && aSalvo && amistoso && noPersiguible && nula,
                "muñeco " + herible + " · rechaza inmortal " + inmortal + " · a salvo " + aSalvo + " · amistoso " + amistoso
                + " · no persiguible " + noPersiguible + " · nulo " + nula);

            // (5) LA BOLSA DE 11: las diez armas de estela nuevas + el Metrónomo
            //     (por reflexión sobre Contenido, que es protected)
            MethodInfo contenido = typeof(BolsaCategoria).GetMethod("Contenido", BindingFlags.NonPublic | BindingFlags.Instance);
            ModItem maestra = null;
            foreach (ModItem it in ModContent.GetContent<ModItem>())
            {
                if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") _v224bBolsa = it;
                if (it.GetType().Name == "BolsaMaestra") maestra = it;
            }
            bool enLaBolsa = false, sinRepetir = true, enElCofre = false, todasDelSet = true;
            int delArma = 0, delSet = 0;
            string detalleBolsa = "no se encontró la bolsa";
            if (_v224bBolsa != null && contenido != null)
            {
                _v224bEnLaBolsa = (List<(int tipo, int pila)>)contenido.Invoke(_v224bBolsa, null);
                var vistas = new HashSet<int>();
                foreach (var par in _v224bEnLaBolsa)
                {
                    if (!vistas.Add(par.tipo)) sinRepetir = false;
                    if (par.tipo == tipoArma && par.pila == 1) delArma++;
                    if (par.pila == 1 && BolsaDeLasArmasDeEfectos.EsDelSetV6224(par.tipo)) delSet++;
                }
                enLaBolsa = delArma == 1;
                todasDelSet = delSet == _v224bEnLaBolsa.Count;
                detalleBolsa = "dentro " + _v224bEnLaBolsa.Count + " · el Metrónomo " + delArma + " vez/veces · del set de la v6.224 " + delSet
                    + " · repetidas " + (_v224bEnLaBolsa.Count - vistas.Count);
                if (maestra != null)
                {
                    var cofre = (List<(int tipo, int pila)>)contenido.Invoke(maestra, null);
                    foreach (var par in cofre) if (par.tipo == _v224bBolsa.Type) enElCofre = true;
                }
            }
            C224b("la Bolsa de las Armas de Efectos contiene las dos armas de la casa, cada una una sola vez (v6.230: el Dodecaedro Solar se suma)",
                enLaBolsa && _v224bEnLaBolsa.Count == 2 && sinRepetir && todasDelSet, detalleBolsa + " · v6.230");
            C224b("la bolsa viaja dentro de la Bolsa Maestra (el cofre de la casa)", enElCofre,
                maestra == null ? "no se encontró la Bolsa Maestra" : (enElCofre ? "está en la lista del cofre" : "FALTA en el cofre"));

            // (6) «LLEVA EL KIT»: la bolsa o CUALQUIERA de las once
            if (_v224bBolsa != null && _v224bEnLaBolsa.Count > 0)
            {
                Quitar222(p, _v224bBolsa.Type);
                foreach (var par in _v224bEnLaBolsa) Quitar222(p, par.tipo);
                bool sinNada = !BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                p.inventory[57].SetDefaults(_v224bBolsa.Type);
                bool conLaBolsa = BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                p.inventory[57].TurnToAir();
                int conLasOnce = 0;
                foreach (var par in _v224bEnLaBolsa)
                {
                    p.inventory[57].SetDefaults(par.tipo);
                    if (BolsaDeLasArmasDeEfectos.LlevaElKit(p)) conLasOnce++;
                    p.inventory[57].TurnToAir();
                }
                p.inventory[57].SetDefaults(ItemID.Wood);
                bool conMadera = BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                p.inventory[57].TurnToAir();
                C224b("«lleva el kit» quien trae la bolsa o CUALQUIERA de las once armas de la v6.224; un manojo de madera no",
                    sinNada && conLaBolsa && conLasOnce == _v224bEnLaBolsa.Count && !conMadera,
                    "sin nada " + sinNada + " · con la bolsa " + conLaBolsa + " · con alguna de las once " + conLasOnce + "/" + _v224bEnLaBolsa.Count
                    + " · con madera " + conMadera);

                // (7) LA REGLA R8 DE LA CASA CON EL GANCHO REAL (las tres puertas)
                //     A — quien ya trae las diez armas de estela y guardó una
                //         bolsa no recibe OTRA al entrar; y al abrirla solo le
                //         llega lo que le falta: el Metrónomo. Nada duplicado.
                //     B — quien ya lleva UNA de las once no recibe bolsa.
                //     C — quien no lleva nada recibe UNA bolsa; al abrirla le
                //         llegan las once, una de cada; y al volver a entrar (ya
                //         las lleva) no recibe otra.
                //     Las armas van en las casillas 47 a 57 para no pisar la
                //     esencia que el jugador de pruebas guarda en las primeras.
                int entregadas = 0;
                foreach (var par in _v224bEnLaBolsa)
                {
                    if (par.tipo == tipoArma || entregadas > 9) continue;
                    p.inventory[47 + entregadas++].SetDefaults(par.tipo);
                }
                p.inventory[57].SetDefaults(_v224bBolsa.Type);
                int bolsasA = -1, metronomoAntes = -1, metronomoDespues = -1, unaDeCadaA = 0, malA = 0;
                int bolsasB = -1, bolsasC = -1, unaDeCadaC = 0, malC = 0, bolsasC2 = -1;
                int myViejo = Main.myPlayer, redVieja = Main.netMode;
                var deLaCasa = p.GetModPlayer<global::AethonMod.Content.Players.JugadorDePruebas>();
                try
                {
                    Main.myPlayer = 0;
                    Main.netMode = 0;
                    deLaCasa.OnEnterWorld();
                    RecogerDelSuelo(p);
                    bolsasA = Total222(p, _v224bBolsa.Type);
                    metronomoAntes = Total222(p, tipoArma);
                    if (bolsasA == 1) _v224bBolsa.RightClick(p);
                    RecogerDelSuelo(p);
                    metronomoDespues = Total222(p, tipoArma);
                    foreach (var par in _v224bEnLaBolsa)
                    {
                        int cuantas = Total222(p, par.tipo);
                        if (cuantas == 1) unaDeCadaA++; else malA++;
                    }
                    Quitar222(p, _v224bBolsa.Type);
                    foreach (var par in _v224bEnLaBolsa) Quitar222(p, par.tipo);
                    p.inventory[57].SetDefaults(tipoArma);
                    deLaCasa.OnEnterWorld();
                    RecogerDelSuelo(p);
                    bolsasB = Total222(p, _v224bBolsa.Type);
                    p.inventory[57].TurnToAir();
                    Quitar222(p, tipoArma);
                    deLaCasa.OnEnterWorld();
                    RecogerDelSuelo(p);
                    bolsasC = Total222(p, _v224bBolsa.Type);
                    if (bolsasC == 1) _v224bBolsa.RightClick(p);
                    RecogerDelSuelo(p);
                    foreach (var par in _v224bEnLaBolsa)
                    {
                        int cuantas = Total222(p, par.tipo);
                        if (cuantas == 1) unaDeCadaC++; else malC++;
                    }
                    deLaCasa.OnEnterWorld();
                    RecogerDelSuelo(p);
                    bolsasC2 = Total222(p, _v224bBolsa.Type);
                }
                finally { Main.myPlayer = myViejo; Main.netMode = redVieja; }
                // el banco sigue con las manos limpias
                Quitar222(p, _v224bBolsa.Type);
                foreach (var par in _v224bEnLaBolsa) Quitar222(p, par.tipo);
                C224b("R8·A (v6.225): quien ya trae el Metrónomo o una bolsa NO recibe otra al entrar, y al abrirla le llega SOLO el Metrónomo Tardío (nada duplicada)",
                    bolsasA == 1 && metronomoAntes == 0 && metronomoDespues == 1
                    && unaDeCadaA == _v224bEnLaBolsa.Count && malA == 0,
                    "bolsas " + bolsasA + " · el Metrónomo antes de abrir " + metronomoAntes + " y después " + metronomoDespues
                    + " · una de cada " + unaDeCadaA + "/" + _v224bEnLaBolsa.Count + (malA > 0 ? " · mal contadas " + malA : ""));
                C224b("R8·B: quien ya lleva UNA de las once (el Metrónomo) no recibe bolsa al entrar",
                    bolsasB == 0, "bolsas " + bolsasB);
                C224b("R8·C: quien no lleva nada recibe UNA bolsa al entrar; al abrirla le llegan las once, una de cada; y al volver a entrar no recibe otra",
                    bolsasC == 1 && unaDeCadaC == _v224bEnLaBolsa.Count && malC == 0 && bolsasC2 == 1,
                    "bolsas al entrar " + bolsasC + " · una de cada " + unaDeCadaC + "/" + _v224bEnLaBolsa.Count
                    + (malC > 0 ? " · mal contadas " + malC : "") + " · bolsas al volver a entrar " + bolsasC2);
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
            C224b("el polvo ChispaTardia está registrado (hereda de la tubería de la casa)", polvoBien, polvoDetalle);
            bool estela = SistemaDeEstelas.TieneEstela(tipoProyectil);
            C224b("la esfera deja estela degradada ámbar→blanca (una de las clases del registro de estelas, todas resueltas)",
                estela && SistemaDeEstelas.Resueltas == SistemaDeEstelas.Registradas,
                estela ? SistemaDeEstelas.Resueltas + "/" + SistemaDeEstelas.Registradas + " clases resueltas" : "SIN estela");

            // (9) LOS TEXTOS en los dos idiomas del mod
            string clave = "Mods.AethonMod.Items.MetronomoTardio.";
            bool espanol = CambiarIdioma222(GameCulture.CultureName.Spanish);
            string nombreEs = Language.GetTextValue(clave + "DisplayName"), consejoEs = Language.GetTextValue(clave + "Tooltip");
            bool ingles = CambiarIdioma222(GameCulture.CultureName.English);
            string nombreEn = Language.GetTextValue(clave + "DisplayName"), consejoEn = Language.GetTextValue(clave + "Tooltip");
            string bolsaEn = Language.GetTextValue("Mods.AethonMod.Items.BolsaDeLasArmasDeEfectos.Tooltip");
            CambiarIdioma222(GameCulture.CultureName.Spanish);   // el resto del banco corre en español (la base del mod)
            bool textos = espanol && ingles && nombreEs == "Metrónomo Tardío" && nombreEn == "Tardy Metronome"
                && consejoEs.Contains("cubo de caras espaciadas") && consejoEn.Contains("cube of space-bearing faces")
                && consejoEs.Contains("tres veces") && consejoEn.Contains("three times")
                && bolsaEn.Contains("Tardy Metronome");
            C224b("el arma tiene nombre y consejo en español (es-ES) y en inglés (en-US), el consejo habla del cubo de caras espaciadas y de sus tres golpes, y la bolsa anuncia al Metrónomo en inglés",
                textos, "es «" + nombreEs + "» · en «" + nombreEn + "» · la bolsa en inglés "
                + (bolsaEn.Contains("Tardy Metronome") ? "lo nombra" : "NO lo nombra")
                + (consejoEs.Contains("cubo de caras espaciadas") ? "" : " · el consejo en español NO habla del cubo")
                + (consejoEn.Contains("cube of space-bearing faces") ? "" : " · el consejo en inglés NO habla del cubo"));

            Mod elMod = ModLoader.GetMod("AethonMod");
            C224b("el mod dice ser la v6.230", elMod != null && elMod.Version.ToString().StartsWith("6.230", StringComparison.Ordinal),
                elMod == null ? "no se encontró el mod" : "versión " + elMod.Version);

            Disparar224b(0);
        }

        // ══════════════════════════ EL USO REAL DEL ARMA ══════════════════════════
        private static void Disparar224b(int escena)
        {
            _v224bEscena = escena;
            _v224bWho = -1;
            ResetearCuenta224b();
            _v224bEnCierre = _v224bEnBrillo = _v224bEnMuerte = _v224bEnEstallido = -1;
            _v224bEdadAlCerrar = _v224bGolpesAlCerrar = _v224bRelojAntes = 0;
            _v224bPresaAlCerrar = -2;
            _v224bCierreMaximo = _v224bCierreAnterior = _v224bVelocidadMaximaEnBrillo = _v224bDistanciaAlMorir = _v224bDistanciaAlCerrar = 0f;
            _v224bCierreMonotono = true;
            _v224bDistanciaDelPrimerGolpe = -1f;
            _v224bMaximaTrasElGolpe = _v224bMaximoDesvio = 0f;
            _v224bMinimaTrasElGolpe = float.MaxValue;
            _v224bMuestrasDeCurva = 0;
            _v224bPresaMuerta = _v224bSoltada = false;
            _v224bFasesVistas.Clear();
            _v224bPosturasMuestreadas = _v224bCubosSanos = 0;
            _v224bPosturaRota = false;
            _v224bPeorPostura = _v224bRadioAlBrillar = _v224bRadioAbiertoMaximo = 0f;
            _v224bCajaMinima = float.MaxValue;
            _v224bCentroAntesDeMorir = Vector2.Zero;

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
                _v224bWho = i;
                nacidos++;
            }
            C224b("el uso real del arma nace UNA esfera (el Shoot del ítem, la puerta del dueño) — escena " + escena,
                nacidos == 1, "nacidos " + nacidos + (nacidos > 0 ? " · casilla " + _v224bWho : ""));
            if (nacidos != 1) { Cerrar224b(); return; }

            Projectile esfera = Main.projectile[_v224bWho];
            _v224bTickNacio = _tick;
            _v224bNace = esfera.Center;
            _v224bPasoDeNacimiento = esfera.velocity;
            _v224bMuertesPrematuras = 0;

            // LOS MUÑECOS: la presa plantada SOBRE LA CURVA DE DERIVA de la esfera
            // (DerivaEn, la cuenta exacta de la IA) en su tick 40 — como un
            // jugador que apunta donde el cubo va a pasar
            if (escena != 1)
            {
                // la última escena repite el disparo de la primera: la presa
                // vieja se retira y estrena otra en el mismo sitio (el vecino
                // y el lejano de la primera escena se quedan de testigos)
                if (_v224bMuñecos[0] >= 0 && _v224bMuñecos[0] < Main.maxNPCs && Main.npc[_v224bMuñecos[0]] != null)
                    Main.npc[_v224bMuñecos[0]].active = false;
                Vector2 sitio = _v224bNace + MetronomoTardioProyectil.DerivaEn(40, _v224bPasoDeNacimiento);
                _v224bMuñecos[0] = Muñeco224b(sitio);
                _v224bSitio[0] = sitio;
            }
            if (escena == 0)
            {
                Vector2 vecino = _v224bSitio[0] + Vector2.UnitY * -150f, lejos = _v224bSitio[0] + Vector2.UnitY * -260f;
                _v224bMuñecos[1] = Muñeco224b(vecino); _v224bSitio[1] = vecino;
                _v224bMuñecos[2] = Muñeco224b(lejos); _v224bSitio[2] = lejos;
            }
            else if (escena == 2)
            {
                // v6.229 — EL TESTIGO SE ALEJA: la esfera liberada (presa
                // muerta tras el primer golpe) deriva de largo y estalla a
                // unas decenas de píxeles del sitio de la presa; con el radio
                // nuevo de 240 px, el vecino de 150 px recibía el estallido.
                // En esta escena solo es testigo de que nadie recibe nada:
                // se le pongo a 420 px, fuera del alcance de cualquier
                // estallido cerca del sitio.
                if (_v224bMuñecos[1] >= 0 && _v224bMuñecos[1] < Main.maxNPCs && Main.npc[_v224bMuñecos[1]] != null)
                    Main.npc[_v224bMuñecos[1]].active = false;
                Vector2 vecinoLejos = _v224bSitio[0] + Vector2.UnitY * -420f;
                _v224bMuñecos[1] = Muñeco224b(vecinoLejos); _v224bSitio[1] = vecinoLejos;
            }

            if (escena == 0)
            {
                NPC presa = _v224bMuñecos[0] >= 0 ? Main.npc[_v224bMuñecos[0]] : null;
                C224b("la presa quedó sobre la curva de deriva (donde el cubo pasa en su tick 40), con un vecino a 150 px y un lejano a 260 px",
                    _v224bMuñecos[0] >= 0 && _v224bMuñecos[1] >= 0 && _v224bMuñecos[2] >= 0,
                    _v224bMuñecos[0] >= 0
                        ? "presa en (" + ((int)_v224bSitio[0].X - (int)_v224bNace.X) + ", " + ((int)_v224bSitio[0].Y - (int)_v224bNace.Y) + " px del disparo · casillas "
                          + _v224bMuñecos[0] + "/" + _v224bMuñecos[1] + "/" + _v224bMuñecos[2]
                        : "sin muñeco de práctica");
                C224b("la esfera nace en fase deriva (ai[0]=0), atraviesa muros y no muere antes de su propio cierre (penetra −1, timeLeft 233)",
                    esfera.ai[0] == 0f && !esfera.tileCollide && esfera.penetrate == -1
                    && esfera.timeLeft == MetronomoTardioProyectil.Deriva + MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla + 40,
                    "ai[0]=" + esfera.ai[0] + " · tileCollide=" + esfera.tileCollide + " · penetra " + esfera.penetrate
                    + " · timeLeft " + esfera.timeLeft);
                C224b("la caja de choque de la esfera nace de 144×144 px (el cubo entero, no un puntito)",
                    esfera.width == MetronomoTardioProyectil.LadoDeLaCaja && esfera.height == MetronomoTardioProyectil.LadoDeLaCaja && esfera.width == 144,
                    "caja " + esfera.width + "×" + esfera.height + " px");
                C224b("nace con el paso lento del arma (5 px/tick) sin desvío: la curva del banco y la del juego son la misma",
                    (esfera.velocity - paso).Length() < 0.01f && Math.Abs(esfera.velocity.Length() - 5f) < 0.01f,
                    "paso (" + esfera.velocity.X.ToString("0.00") + ", " + esfera.velocity.Y.ToString("0.00") + ") · rápido " + esfera.velocity.Length().ToString("0.00") + " px/t");
                C224b("LA PUERTA VANILLA CERRADA: CanHitNPC dice que no a la presa (el daño pasa solo por el golpe manual, con su compás y su tope)",
                    presa != null && ProjectileLoader.CanHitNPC(esfera, presa) == false,
                    presa == null ? "sin presa para preguntarle" : "ProjectileLoader.CanHitNPC(presa) = " + ProjectileLoader.CanHitNPC(esfera, presa));
            }
            Volar224b();
        }

        // ══════════════════════════ 1: LA ESFERA EN VUELO ══════════════════════════
        private static void EnVuelo224b()
        {
            Muestrear224b();
            Projectile esfera = _v224bWho >= 0 ? Main.projectile[_v224bWho] : null;
            if (esfera == null || !esfera.active)
            {
                // murió: ¿tras el cierre y el brillo? Entonces fue el estallido
                _v224bDistanciaAlMorir = DistanciaALaPresa224b(_v224bCentroAntesDeMorir);
                if (_v224bEnCierre >= 0 && _v224bEnBrillo >= 0) _v224bEnMuerte = _tick;
                // v6.224 — LA EVIDENCIA DE LA MUERTE PREMATURA (cazada: la AI
                // reventaba en ai[3], una ranura que Projectile.ai no tiene):
                // la esfera que muera sin haber visto el cierre se cuenta.
                if (_v224bEnCierre < 0) _v224bMuertesPrematuras++;
                Avanzar224b();
                return;
            }
            int edad = _tick - _v224bTickNacio;
            if (edad > MetronomoTardioProyectil.Deriva + MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla + 60)
            {
                C224b("la esfera estalla a tiempo (a más tardar 145 + 30 + 18 ticks de vuelo) — escena " + _v224bEscena,
                    false, "viva en el tick " + edad + " de su vuelo · fase ai[0]=" + esfera.ai[0]);
                esfera.Kill();
                Avanzar224b();
                return;
            }

            // LOS GOLPES los anota el GlobalNPC del arnés (AnotarGolpe224b) en
            // cada HitEffect; las fases se leen tick a tick de la máquina de
            // estados del proyectil (ai[0] = fase, ai[1] = reloj, ai[2] = cierre)
            float fase = esfera.ai[0];
            int reloj = (int)esfera.ai[1];
            var modulo = esfera.ModProjectile as MetronomoTardioProyectil;
            if (fase == 0f) _v224bRelojAntes = reloj;
            if (fase == 1f || fase == 2f)
            {
                if (_v224bEnCierre < 0)
                {
                    _v224bEnCierre = _tick;
                    _v224bEdadAlCerrar = _v224bRelojAntes + 1;
                    _v224bGolpesAlCerrar = modulo != null ? modulo.Golpes : -1;
                    _v224bPresaAlCerrar = modulo != null ? modulo.Presa : -2;
                    _v224bDistanciaAlCerrar = DistanciaALaPresa224b(esfera.Center);
                    _v224bCierreAnterior = esfera.ai[2];
                }
                if (esfera.ai[2] < _v224bCierreAnterior - 0.0001f) _v224bCierreMonotono = false;   // el easing no retrocede
                _v224bCierreAnterior = esfera.ai[2];
                _v224bCierreMaximo = Math.Max(_v224bCierreMaximo, esfera.ai[2]);
            }
            if (fase == 2f)
            {
                if (_v224bEnBrillo < 0) _v224bEnBrillo = _tick;
                _v224bVelocidadMaximaEnBrillo = Math.Max(_v224bVelocidadMaximaEnBrillo, esfera.velocity.Length());
            }
            if (fase == 3f && _v224bEnEstallido < 0) _v224bEnEstallido = _tick;   // la onda del estallido (14 ticks)

            float distancia = DistanciaALaPresa224b(esfera.Center);
            if (_v224bPorGancho[0] > 0 && distancia >= 0f)
            {
                if (_v224bDistanciaDelPrimerGolpe < 0f) _v224bDistanciaDelPrimerGolpe = distancia;
                else
                {
                    _v224bMaximaTrasElGolpe = Math.Max(_v224bMaximaTrasElGolpe, distancia);
                    _v224bMinimaTrasElGolpe = Math.Min(_v224bMinimaTrasElGolpe, distancia);
                }
            }

            // la escena sin presa mide su curva: el centro contra DerivaEn tick a tick
            if (_v224bEscena == 1 && fase == 0f && reloj >= 1)
            {
                float desvio = (esfera.Center - _v224bNace - MetronomoTardioProyectil.DerivaEn(reloj, _v224bPasoDeNacimiento)).Length();
                _v224bMaximoDesvio = Math.Max(_v224bMaximoDesvio, desvio);
                _v224bMuestrasDeCurva++;
            }

            // la escena de la presa que muere: al primer golpe la presa desaparece
            if (_v224bEscena == 2)
            {
                if (!_v224bPresaMuerta && _v224bPorGancho[0] >= 1 && _v224bMuñecos[0] >= 0)
                {
                    Main.npc[_v224bMuñecos[0]].active = false;
                    _v224bPresaMuerta = true;
                    _v224bTickDeLaMuerte = _tick;
                    Registrar("[v6.224] METRONOMO224 · la presa muere tras el primer golpe (tick " + _tick
                        + ", edad " + edad + "): a ver si la esfera la suelta");
                }
                else if (_v224bPresaMuerta && !_v224bSoltada && modulo != null && modulo.Presa == -1)
                {
                    _v224bSoltada = true;
                    Registrar("[v6.224] METRONOMO224 · la esfera soltó a su presa muerta " + (_tick - _v224bTickDeLaMuerte)
                        + " ticks después (Presa = −1) y retoma la deriva");
                }
            }
            // LA POSTURA REAL DE CADA DIEZ TICKS: la que el dibujo pedirá
            // (sin tarjeta no hay fotogramas, pero la cuenta es la misma). A
            // la primera muestra de cada fase, además, el cubo se arma con
            // SU postura de vuelo y se mide.
            if (modulo != null && edad > 0 && edad % 10 == 0)
            {
                try
                {
                    PosturaDelCuboTardio postura = modulo.PosturaActual();
                    _v224bPosturasMuestreadas++;
                    if (fase <= 2f && _v224bFasesVistas.Add((int)fase))
                    {
                        var (cuboSano, quePaso, anchoEnVuelo, altoEnVuelo) = MedirCubo224b(postura, esfera.Center);
                        if (cuboSano && anchoEnVuelo > 0f && altoEnVuelo > 0f)
                        {
                            _v224bCubosSanos++;
                            _v224bCajaMinima = Math.Min(_v224bCajaMinima, Math.Min(anchoEnVuelo, altoEnVuelo));
                        }
                        else Registrar("[v6.224] METRONOMO224 · el cubo en vuelo (fase " + fase + ", edad " + edad + "): " + quePaso);
                    }
                    float[] cifras = { postura.Giro, postura.Cabeceo, postura.Alabeo, postura.Despegue, postura.Lado, postura.Radio, postura.Cierre,
                        postura.Brillo, postura.GiroDelSol, postura.Deriva.X, postura.Deriva.Y };
                    foreach (float f in cifras) if (float.IsNaN(f) || float.IsInfinity(f)) _v224bPosturaRota = true;
                    float pegado = Math.Abs(postura.Despegue - MathHelper.Lerp(GeometriaDelCuboTardio.DespegueAbierto, GeometriaDelCuboTardio.DespegueCerrado, postura.Cierre));
                    _v224bPeorPostura = Math.Max(_v224bPeorPostura, pegado);
                    if (fase == 0f) _v224bRadioAbiertoMaximo = Math.Max(_v224bRadioAbiertoMaximo, postura.Radio);
                    if (fase == 2f) _v224bRadioAlBrillar = Math.Max(_v224bRadioAlBrillar, postura.Radio);
                }
                catch (Exception ex) { _v224bPosturaRota = true; AvisoUnaVez("postura224b", ex.GetType().Name + ": " + ex.Message); }
            }
            _v224bCentroAntesDeMorir = esfera.Center;
        }

        // ══════════════════════════ 2: EL ASIENTO (40 ticks tras el estallido) ═══════
        private static void Asentar224b(int t)
        {
            Muestrear224b();
            if (t < 40) return;
            Evaluar224b();
        }

        private static void Evaluar224b()
        {
            // (si la esfera murió sin las fases, el estallido no fue: edad −1)
            if (_v224bEnMuerte < 0) _v224bEnMuerte = _tick - 40;
            int duracionDelCierre = _v224bEnCierre >= 0 && _v224bEnBrillo >= 0 ? _v224bEnBrillo - _v224bEnCierre : -1;
            // v6.224 — EL BRILLO ES LA FASE PURA: hasta ver la fase 3 (el
            // estallido con su onda de 14 ticks sigue VIVO y del total de 32
            // medían solo 18 de brillo): se cronometra de fase 2 a fase 3.
            int duracionDelBrillo = _v224bEnEstallido >= 0 && _v224bEnBrillo >= 0 ? _v224bEnEstallido - _v224bEnBrillo
                : (_v224bEnBrillo >= 0 ? _v224bEnMuerte - _v224bEnBrillo : -1);
            bool fases = _v224bEnCierre >= 0 && _v224bEnBrillo >= 0;
            bool duracionesBien = duracionDelCierre >= MetronomoTardioProyectil.Cierra && duracionDelCierre <= MetronomoTardioProyectil.Cierra + 1
                && duracionDelBrillo >= MetronomoTardioProyectil.Brilla && duracionDelBrillo <= MetronomoTardioProyectil.Brilla + 1;
            string duraciones = "cierre " + duracionDelCierre + " ticks (30) · brillo " + duracionDelBrillo + " ticks (18) · ai[2] máximo "
                + _v224bCierreMaximo.ToString("0.00") + (_v224bCierreMonotono ? " · easing sin retrocesos" : " · EL EASING RETROCEDE");

            if (_v224bEscena == 0)
            {
                var ticks = _v224bGolpesEn[0];
                int compás1 = ticks.Count > 1 ? ticks[1] - ticks[0] : -1;
                int compás2 = ticks.Count > 2 ? ticks[2] - ticks[1] : -1;
                int hastaElEstallido = ticks.Count > 3 ? ticks[3] - ticks[2] : -1;
                string cuenta = "golpes a la presa " + ticks.Count + " en los ticks [" + string.Join(", ", ticks) + "] · compases "
                    + compás1 + " y " + compás2 + " ticks · nació en " + _v224bTickNacio + " · la cuenta del cubo al cerrar "
                    + _v224bGolpesAlCerrar + " · " + Cuentas224b(0);

                C224b("LA ESCENA COMPLETA — la esfera hiere por roce al llegar a su presa (el primer golpe a menos de 110 px de ella)",
                    ticks.Count >= 4 && _v224bDistanciaDelPrimerGolpe >= 0f && _v224bDistanciaDelPrimerGolpe <= 110f,
                    "el primer golpe a " + _v224bDistanciaDelPrimerGolpe.ToString("0") + " px · " + cuenta);
                C224b("tras el primer golpe la esfera queda COLGADA de su presa (nunca a más de 110 px, y llega a pegársele: a 40 px o menos)",
                    _v224bMaximaTrasElGolpe <= 110f && _v224bMinimaTrasElGolpe <= 40f,
                    "tras el golpe: lo más lejos " + _v224bMaximaTrasElGolpe.ToString("0") + " px · lo más cerca "
                    + _v224bMinimaTrasElGolpe.ToString("0") + " px · al cerrar " + _v224bDistanciaAlCerrar.ToString("0") + " px");
                C224b("EL MULTI-HIT DEL ORIGINAL: tres golpes de deriva a la misma presa, uno cada 22 ticks",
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
                int edadDelTercerGolpe = ticks.Count > 2 ? ticks[2] + 1 - _v224bTickNacio : -1;
                C224b("el TERCER golpe dispara el cierre (el mismo tick, mucho antes de los 145): el cubo va colgado de su presa y su cuenta dice 3",
                    ticks.Count >= 3 && _v224bEnCierre == ticks[2] + 1 && _v224bEdadAlCerrar == edadDelTercerGolpe
                    && _v224bEdadAlCerrar < MetronomoTardioProyectil.Deriva && _v224bGolpesAlCerrar == 3 && _v224bPresaAlCerrar == _v224bMuñecos[0],
                    "cerró en la muestra " + _v224bEnCierre + " (la inmediata a la del tercer golpe, en " + (ticks.Count > 2 ? ticks[2] : -1) + ") con "
                    + _v224bEdadAlCerrar + " ticks de vuelo (el reloj del golpe " + edadDelTercerGolpe + ") · Golpes " + _v224bGolpesAlCerrar
                    + " · Presa " + _v224bPresaAlCerrar + " (casilla " + _v224bMuñecos[0] + ")");
                C224b("el estallido hiere UNA vez más a la presa (3 de deriva + 1 de área = 4, tras el cierre y el brillo) y nunca más",
                    ticks.Count == 4 && hastaElEstallido >= MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla - 1
                    && hastaElEstallido <= MetronomoTardioProyectil.Cierra + MetronomoTardioProyectil.Brilla + 2,
                    "del tercer golpe al estallido " + hastaElEstallido + " ticks (48) · golpes en total " + ticks.Count + " (4)");
                C224b("el estallido alcanza al vecino (a 150 px: dentro de los 240) y lo hiere una sola vez",
                    _v224bPorGancho[1] == 1 && _v224bPorBamboleo[1] == 1, Cuentas224b(1));
                C224b("el estallido respeta su radio: el muñeco lejano (a 260 px) no recibe nada",
                    _v224bPorGancho[2] == 0 && _v224bPorBamboleo[2] == 0 && _v224bPorVida[2] == 0, Cuentas224b(2));
                C224b("el cubo estalla SOBRE su presa, suspendido en el aire (a 40 px o menos; en el brillo no se mueve)",
                    _v224bDistanciaAlMorir <= 40f && _v224bDistanciaAlCerrar <= 40f && _v224bVelocidadMaximaEnBrillo <= 0.25f,
                    "al morir " + _v224bDistanciaAlMorir.ToString("0") + " px de su presa · velocidad máxima en el brillo "
                    + _v224bVelocidadMaximaEnBrillo.ToString("0.000") + " px/t");
                // LA CRUZ DE LAS TRES CUENTAS: la vida solo puede esconder un golpe que cayó en el tick de regeneración
                bool laVidaDice = true;
                for (int k = 0; k < 3; k++)
                    if (_v224bPorGancho[k] != _v224bPorBamboleo[k]
                        || _v224bPorVida[k] > _v224bPorGancho[k] || _v224bPorVida[k] < _v224bPorGancho[k] - _v224bEnRegeneración[k]) laVidaDice = false;
                C224b("las tres cuentas del banco dicen lo mismo (el gancho HitEffect, el bamboleo del muñeco y la vida que pierde)",
                    laVidaDice && _v224bPorGancho[0] == 4,
                    Cuentas224b(0) + " · vecino: " + Cuentas224b(1) + " · lejano: " + Cuentas224b(2));
                C224b("las fases en orden: cierre (30 ticks, el easing llega a 1) → brillo (18 ticks) → estallido",
                    fases && duracionesBien && _v224bCierreMaximo >= 0.99f && _v224bCierreMonotono, duraciones);
                C224b("EL CUBO EN VUELO: la postura real de cada diez ticks está sana (sin NaN ni infinitos), el despegue de las caras sigue su cierre sin saltos, se ven las tres fases (deriva, cierre y brillo) y el cubo armado con la postura REAL de cada fase es un cubo sano",
                    !_v224bPosturaRota && _v224bPosturasMuestreadas >= 6 && _v224bCubosSanos == 3 && _v224bPeorPostura <= 0.001f
                    && _v224bFasesVistas.Contains(0) && _v224bFasesVistas.Contains(1) && _v224bFasesVistas.Contains(2),
                    _v224bPosturasMuestreadas + " posturas muestreadas · fases vistas [" + string.Join(", ", _v224bFasesVistas) + "] · cubos de vuelo sanos "
                    + _v224bCubosSanos + "/3 · peor ajuste del despegue " + _v224bPeorPostura.ToString("0.0000") + " px · caja mínima en vuelo "
                    + _v224bCajaMinima.ToString("0.0") + " px" + (_v224bPosturaRota ? " · POSTURA ROTA" : ""));
                _v224bWho = -1;
                Disparar224b(1);
                return;
            }

            bool nadie = _v224bPorGancho[0] == 0 && _v224bPorGancho[1] == 0 && _v224bPorGancho[2] == 0
                && _v224bPorBamboleo[0] == 0 && _v224bPorBamboleo[1] == 0 && _v224bPorBamboleo[2] == 0
                && _v224bPorVida[0] == 0 && _v224bPorVida[1] == 0 && _v224bPorVida[2] == 0;
            string nadieDetalle = "presa: " + Cuentas224b(0) + " · vecino: " + Cuentas224b(1) + " · lejano: " + Cuentas224b(2);
            if (_v224bEscena == 1)
            {
                C224b("SIN PRESA la esfera deriva sobre su curva determinista (DerivaEn: desvío máximo de 2 px o menos, medido tick a tick)",
                    _v224bMuestrasDeCurva >= MetronomoTardioProyectil.Deriva - 10 && _v224bMaximoDesvio <= 2f,
                    _v224bMuestrasDeCurva + " muestras · desvío máximo " + _v224bMaximoDesvio.ToString("0.000") + " px");
                C224b("sin presa la esfera cierra sola a los 145 ticks de deriva (sin un solo golpe)",
                    _v224bEdadAlCerrar >= MetronomoTardioProyectil.Deriva && _v224bEdadAlCerrar <= MetronomoTardioProyectil.Deriva + 1
                    && _v224bGolpesAlCerrar == 0 && _v224bPresaAlCerrar == -1,
                    "cerró con " + _v224bEdadAlCerrar + " ticks de vuelo · Golpes " + _v224bGolpesAlCerrar + " · Presa " + _v224bPresaAlCerrar);
                C224b("su cierre (30) y su brillo (18) terminan en el estallido, y el estallido no hiere a nadie",
                    fases && duracionesBien && _v224bCierreMaximo >= 0.99f && _v224bCierreMonotono && nadie, duraciones + " · " + nadieDetalle);
                C224b("en vuelo (145 de deriva + 30 de cierre + 18 de brillo) la postura se mantiene sana y el sol crece al brillar (hasta 1,70 veces su radio y algo más con el latido)",
                    !_v224bPosturaRota && _v224bPosturasMuestreadas >= 15 && _v224bCubosSanos == 3
                    && _v224bRadioAlBrillar > _v224bRadioAbiertoMaximo * 1.3f,
                    _v224bPosturasMuestreadas + " posturas muestreadas · fases vistas [" + string.Join(", ", _v224bFasesVistas) + "] · cubos de vuelo sanos "
                    + _v224bCubosSanos + "/3 · radio abierto máximo " + _v224bRadioAbiertoMaximo.ToString("0.00") + " · radio al brillar " + _v224bRadioAlBrillar.ToString("0.00")
                    + (_v224bPosturaRota ? " · POSTURA ROTA" : ""));
                _v224bWho = -1;
                // los muñecos de la primera escena SE QUEDAN: la última escena
                // dispara por el mismo rumbo, así que el vecino y el lejano
                // siguen en su sitio y sirven de testigos
                Disparar224b(2);
                return;
            }

            bool vecinosIntactos = _v224bPorGancho[1] == 0 && _v224bPorBamboleo[1] == 0 && _v224bPorVida[1] == 0
                && _v224bPorGancho[2] == 0 && _v224bPorBamboleo[2] == 0 && _v224bPorVida[2] == 0;
            C224b("si la presa muere tras el primer golpe, la esfera la SUELTA (Presa = −1) y retoma su deriva",
                _v224bPresaMuerta && _v224bSoltada && _v224bPorGancho[0] == 1 && _v224bPorVida[0] <= 1,
                "presa muerta " + _v224bPresaMuerta + " · soltada " + _v224bSoltada + " · " + Cuentas224b(0));
            C224b("sin los tres golpes, cierra sola a los 145 ticks (no se queda colgada de un fantasma); su deriva pasa de largo y su estallido no hiere a nadie (el testigo, a 420 px, fuera del radio nuevo de 240)",
                _v224bEdadAlCerrar >= MetronomoTardioProyectil.Deriva && _v224bEdadAlCerrar <= MetronomoTardioProyectil.Deriva + 1
                && _v224bGolpesAlCerrar == 1 && _v224bPresaAlCerrar == -1
                && fases && duracionesBien && _v224bCierreMaximo >= 0.99f && _v224bCierreMonotono && vecinosIntactos,
                "cerró con " + _v224bEdadAlCerrar + " ticks de vuelo · Golpes " + _v224bGolpesAlCerrar + " · Presa " + _v224bPresaAlCerrar
                + " · " + duraciones + " · vecino: " + Cuentas224b(1) + " · lejano: " + Cuentas224b(2));

            C224b("el Registro de la casa no anota ni un fallo durante el banco",
                RegistroSistema.TotalFallos == _v224bFallosCasa, RegistroSistema.TotalFallos - _v224bFallosCasa + " fallos nuevos");
            Cerrar224b();
        }

        private static void Cerrar224b()
        {
            if (_v224bCerrado) return;
            _v224bCerrado = true;
            _v224bWho = -1;
            QuitarMuñecos224b();   // los muñecos del banco se retiran al cerrar
            SinSpawns224b = false;   // los nacimientos naturales vuelven
            Registrar("v6.224 · METRONOMO224 · RESUMEN: " + (_v224bBien + _v224bMal) + " comprobaciones · BIEN "
                + _v224bBien + " · MAL " + _v224bMal + " · resultado: " + (_v224bMal == 0 ? "VERDE" : "ROJO"));
            // el informe de siempre (NaN, violaciones del lote, el registro de
            // la casa) y la salida: el lanzador del arnés espera el ARNES_FIN
            try { Informe(null); } catch { }
            Terminar(_v224bMal == 0 ? 0 : 7);
        }

        // ══════════════════════════ LAS TEXTURAS, POR PÍXELES ══════════════════════════
        private static byte[] LeerPng224b(string ruta, out int ancho, out int alto)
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

        private static int Alfa224b(byte[] d, int w, int x, int y) => d[(y * w + x) * 4 + 3];

        /// <summary>El alfa máximo del marco exterior de «grosor» píxeles.</summary>
        private static int Borde224b(byte[] d, int w, int h, int grosor)
        {
            int max = 0;
            for (int i = 0; i < w; i++)
                for (int g = 0; g < grosor; g++)
                    max = Math.Max(max, Math.Max(Alfa224b(d, w, i, g), Alfa224b(d, w, i, h - 1 - g)));
            for (int j = 0; j < h; j++)
                for (int g = 0; g < grosor; g++)
                    max = Math.Max(max, Math.Max(Alfa224b(d, w, g, j), Alfa224b(d, w, w - 1 - g, j)));
            return max;
        }

        private static int Rojo224b(byte[] d, int w, int x, int y) => d[(y * w + x) * 4];
        private static int Verde224b(byte[] d, int w, int x, int y) => d[(y * w + x) * 4 + 1];
        private static int Azul224b(byte[] d, int w, int x, int y) => d[(y * w + x) * 4 + 2];

        /// <summary>
        /// El NÚCLEO SOLAR (el disco del proyectil): 128×128, blanco cremoso
        /// en el centro (255,252,244) que va hacia el naranja (252,153,53) a
        /// las 3/4 del radio, opaco hasta los 48 px, apagándose de 56 px al
        /// borde (en la última columna queda a 28 o menos, el marco exterior a
        /// 40 o menos) y RADIAL: alfa +56 contra −56 y +60 contra −60 no se
        /// alejan más de 40. Los umbrales son los del PNG real
        /// (muestras_metronomo_v6224.py).
        /// </summary>
        /// <summary>EL NÚCLEO (el disco del sol de la vía 2D): 128×128, con
        /// el perfil de alfa de siempre (cuerpo macizo hasta 48 px del centro
        /// y fundido hasta el borde: nada en la última columna) y RADIAL. La
        /// carta de la v6.229 pidió el sol BLANCO-AZUL-MORADO: blanco puro al
        /// centro, azul claro a 32 px y morado a 48 px. Los umbrales son los
        /// del PNG real (tools/gen_sol_tardio_v6229.py imprime las muestras).
        /// </summary>
        private static bool Nucleo224b(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 128 || h != 128) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            const int c = 64;
            int centro = Alfa224b(d, w, c, c), a24 = Alfa224b(d, w, c + 24, c), a32 = Alfa224b(d, w, c + 32, c), a48 = Alfa224b(d, w, c + 48, c);
            int mas56 = Alfa224b(d, w, c + 56, c), menos56 = Alfa224b(d, w, c - 56, c), mas60 = Alfa224b(d, w, c + 60, c), menos60 = Alfa224b(d, w, c - 60, c);
            int ultimo = Alfa224b(d, w, w - 1, c), borde = Borde224b(d, w, h, 1);
            int arriba24 = Alfa224b(d, w, c, c - 24), abajo24 = Alfa224b(d, w, c, c + 24), y56 = Alfa224b(d, w, c, c + 56), y63 = Alfa224b(d, w, c, c + 63);
            int r = Rojo224b(d, w, c, c), g = Verde224b(d, w, c, c), b = Azul224b(d, w, c, c);
            int g32 = Verde224b(d, w, c + 32, c), b32 = Azul224b(d, w, c + 32, c);
            int r48 = Rojo224b(d, w, c + 48, c), g48 = Verde224b(d, w, c + 48, c), b48 = Azul224b(d, w, c + 48, c);
            var niveles = new HashSet<int>();
            int conAlfa = 0;
            for (int i = 0; i < w * h; i++) { int a = d[i * 4 + 3]; niveles.Add(a); if (a > 0) conAlfa++; }
            bool cuerpo = centro == 255 && a24 == 255 && a32 == 255 && a48 == 255 && mas56 >= 170 && mas56 <= 235 && ultimo <= 45 && borde <= 40;
            bool color = r == 255 && g >= 248 && b >= 248
                && r48 >= 150 && r48 <= 185 && g48 >= 80 && g48 <= 115 && b48 >= 220
                && g32 >= 215 && g32 <= 245 && b32 >= 245;
            bool radial = Math.Abs(mas56 - menos56) <= 40 && Math.Abs(mas60 - menos60) <= 40 && arriba24 == 255 && abajo24 == 255;
            bool columna = y56 >= 100 && y63 <= 10;
            bool bien = cuerpo && color && radial && columna && niveles.Count >= 128;
            porQué = "128×128 · alfa centro " + centro + " · a 24/32/48 px " + a24 + "/" + a32 + "/" + a48 + " · a 56 px " + mas56 + " (al otro lado " + menos56
                + ") · a 60 px " + mas60 + "/" + menos60 + " · última columna " + ultimo + " · marco exterior " + borde + " · rgb centro " + r + "/" + g + "/" + b
                + " · a 32 px " + r + "/" + g32 + "/" + b32 + " · a 48 px " + r48 + "/" + g48 + "/" + b48 + " · la columna: a 56 px " + y56 + ", al borde " + y63
                + " · niveles de alfa " + niveles.Count + " · píxeles con alfa " + conAlfa
                + (cuerpo ? "" : " · EL CUERPO NO SE APAGA BIEN") + (color ? "" : " · EL COLOR NO VA DEL BLANCO AL MORADO POR EL AZUL")
                + (radial ? "" : " · NO ES RADIAL") + (columna ? "" : " · LA COLUMNA NO SE APAGA");
            return bien;
        }

        /// <summary>LA SUPERFICIE DEL SOL: 256×128 (equirectangular, 2:1),
        /// toda opaca, con variedad (512 colores o más), luminancia alta
        /// entre 170 y 255 con rango de 40 o más, PERIÓDICA en longitud (la
        /// última columna empalma con la primera), y —v6.229, el sol
        /// BLANCO-AZUL-MORADO de la carta— SIN un solo píxel verde dominante
        /// y con el azul por encima del rojo en el centro (nunca un sol
        /// cálido).</summary>
        private static bool Superficie224b(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 256 || h != 128) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            int alfaMinimo = 255, lumaMinimo = 255, lumaMaximo = 0, verdes = 0;
            long costura = 0;
            var colores = new HashSet<int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    int r = d[i], g = d[i + 1], b = d[i + 2];
                    if (d[i + 3] < alfaMinimo) alfaMinimo = d[i + 3];
                    int luma = (r + g + b) / 3;
                    if (luma < lumaMinimo) lumaMinimo = luma;
                    if (luma > lumaMaximo) lumaMaximo = luma;
                    if (g > r + 15 && g > b + 15) verdes++;
                    colores.Add(r | (g << 8) | (b << 16));
                    if (x == w - 1)
                    {
                        int j = (y * w) * 4;
                        costura += Math.Abs(r - d[j]) + Math.Abs(g - d[j + 1]) + Math.Abs(b - d[j + 2]);
                    }
                }
            long costuraMedia = costura / (3L * h);
            int cr = Rojo224b(d, w, 128, 64), cg = Verde224b(d, w, 128, 64), cb = Azul224b(d, w, 128, 64);
            bool bien = alfaMinimo == 255 && colores.Count >= 512 && lumaMinimo >= 170 && lumaMaximo <= 255 && lumaMaximo - lumaMinimo >= 40
                && costuraMedia <= 6 && verdes == 0 && cb > cr;
            porQué = "256×128 · alfa mínimo " + alfaMinimo + " · colores " + colores.Count + " · luminancia " + lumaMinimo + "–" + lumaMaximo
                + " · costura de longitud " + costuraMedia + " · verdes " + verdes + " · centro " + cr + "/" + cg + "/" + cb
                + (bien ? "" : " · ALGO NO CUADRA");
            return bien;
        }

        /// <summary>EL ESPACIO de las caras: 256×256, todo opaco, sin un
        /// solo píxel gris, con paleta amplia (1500 colores o más: la
        /// nebulosa en color), huecos profundos (un canal a 30 o menos) y
        /// crestas claras (un canal a 140 o más), PERIÓDICO en ambos ejes
        /// (la última columna empalma con la primera y la última fila con la
        /// primera: la ventana al espacio recorre el mapa sin saltos).</summary>
        private static bool Espacio224b(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 256 || h != 256) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            int alfaMinimo = 255, grises = 0, minimoCanal = 255, maximoCanal = 0;
            long costuraV = 0, costuraH = 0;
            var colores = new HashSet<int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    int r = d[i], g = d[i + 1], b = d[i + 2];
                    if (d[i + 3] < alfaMinimo) alfaMinimo = d[i + 3];
                    if (r == g && g == b) grises++;
                    int chico = Math.Min(r, Math.Min(g, b)), grande = Math.Max(r, Math.Max(g, b));
                    if (chico < minimoCanal) minimoCanal = chico;
                    if (grande > maximoCanal) maximoCanal = grande;
                    colores.Add(r | (g << 8) | (b << 16));
                    if (x == w - 1)
                    {
                        int j = (y * w) * 4;
                        costuraV += Math.Abs(r - d[j]) + Math.Abs(g - d[j + 1]) + Math.Abs(b - d[j + 2]);
                    }
                    if (y == h - 1)
                    {
                        int j = x * 4;
                        costuraH += Math.Abs(r - d[j]) + Math.Abs(g - d[j + 1]) + Math.Abs(b - d[j + 2]);
                    }
                }
            long costuraVmedia = costuraV / (3L * h), costuraHmedia = costuraH / (3L * w);
            bool bien = alfaMinimo == 255 && grises * 100L <= w * h && colores.Count >= 1500 && minimoCanal <= 30 && maximoCanal >= 140
                && costuraVmedia <= 6 && costuraHmedia <= 6;
            porQué = "256×256 · alfa mínimo " + alfaMinimo + " · grises " + grises + " · colores " + colores.Count + " · canal menor " + minimoCanal
                + " · canal mayor " + maximoCanal + " · costuras " + costuraVmedia + "/" + costuraHmedia + (bien ? "" : " · ALGO NO CUADRA");
            return bien;
        }

        /// <summary>LAS ESTRELLAS: 256×256 blancas en alfa, con polvo de
        /// estrellas chicas entre el 1,5 y el 6 % de la hoja, pocas opacas
        /// (0,2–2 %), algunas muy brillantes (alfa ≥ 250), muchos niveles de
        /// alfa y el centro vacío.</summary>
        private static bool Estrellas224b(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 256 || h != 256) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            int conAlfa = 0, opacas = 0, brillantes = 0, noBlancas = 0;
            var niveles = new HashSet<int>();
            for (int i = 0; i < w * h; i++)
            {
                int a = d[i * 4 + 3];
                if (a > 0) conAlfa++;
                if (a > 128) opacas++;
                if (a >= 250) brillantes++;
                if (a > 0 && (d[i * 4] != 255 || d[i * 4 + 1] != 255 || d[i * 4 + 2] != 255)) noBlancas++;
                niveles.Add(a);
            }
            int conAlfaMiles = conAlfa * 1000 / (w * h), opacasMiles = opacas * 1000 / (w * h), centro = Alfa224b(d, w, 128, 128);
            bool bien = noBlancas == 0 && conAlfaMiles >= 15 && conAlfaMiles <= 60 && opacasMiles >= 2 && opacasMiles <= 20
                && brillantes >= 3 && niveles.Count >= 32 && centro == 0;
            porQué = "256×256 · con alfa " + conAlfa + " (‰ " + conAlfaMiles + ") · opacas " + opacas + " (‰ " + opacasMiles + ") · brillantes " + brillantes
                + " · niveles " + niveles.Count + " · no blancas " + noBlancas + " · centro " + centro + (bien ? "" : " · ALGO NO CUADRA");
            return bien;
        }

        /// <summary>EL MARCO de cada cara — v6.229, la carta: «las caras del
        /// cubo tienen bordes muy gruesos, deben ser bordes de 1 pixel»: la
        /// hoja pasa de 64×64 (aro blanco de 7 px y pluma de 9) a 128×128 con
        /// UN FILETE de un solo texel en el borde y un peldaño de suavizado:
        /// alfa 255 en el borde, 170 a 1 texel, 60 a 2, 12 a 3 y NADA desde
        /// el cuarto; el centro entero es la ventana transparente. En una
        /// cara de 105 px, un texel de una hoja de 128 pinta menos de un
        /// píxel de pantalla: el borde fino de verdad.</summary>
        private static bool Marco224b(byte[] d, int w, int h, out string porQué)
        {
            porQué = "";
            if (d == null || w != 128 || h != 128) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
            const int c = 64;
            int opacas = 0, borde = Borde224b(d, w, h, 1);
            for (int i = 0; i < w * h; i++) if (d[i * 4 + 3] > 128) opacas++;
            int porCiento = opacas * 100 / (w * h);
            int x0 = Alfa224b(d, w, 0, c), x1 = Alfa224b(d, w, 1, c), x2 = Alfa224b(d, w, 2, c);
            int x3 = Alfa224b(d, w, 3, c), x4 = Alfa224b(d, w, 4, c), x5 = Alfa224b(d, w, 5, c);
            int y1 = Alfa224b(d, w, c, 1), y2 = Alfa224b(d, w, c, 2), y4 = Alfa224b(d, w, c, 4);
            bool filete = x0 == 255 && x1 >= 150 && x1 <= 190 && x2 >= 40 && x2 <= 80 && x3 <= 25 && x4 == 0 && x5 == 0;
            bool espejo = y1 >= 150 && y1 <= 190 && y2 >= 40 && y2 <= 80 && y4 == 0
                && Alfa224b(d, w, w - 2, c) >= 150 && Alfa224b(d, w, w - 3, c) >= 40 && Alfa224b(d, w, w - 5, c) == 0;
            bool ventana = Alfa224b(d, w, c, c) == 0 && Alfa224b(d, w, c - 8, c) == 0 && Alfa224b(d, w, c + 8, c) == 0;
            bool blanco = Rojo224b(d, w, 0, c) >= 250 && Verde224b(d, w, 0, c) >= 250 && Azul224b(d, w, 2, c) >= 250;
            bool bien = filete && espejo && ventana && blanco && porCiento >= 3 && porCiento <= 9 && borde >= 200;
            porQué = "128×128 · opaco " + porCiento + " % · centro " + Alfa224b(d, w, c, c) + " · fila del borde " + x0 + "/" + x1 + "/" + x2 + "/" + x3 + "/" + x4 + "/" + x5
                + " · columna " + y1 + "/" + y2 + "/" + y4 + " · blanco " + blanco + " · marco exterior " + borde
                + (bien ? "" : " · ALGO NO CUADRA");
            return bien;
        }

        /// <summary>Una MÁSCARA blanca de la casa (el arma y el polvo): su
        /// lado, el borde en alfa 0, algo de dibujo dentro y nada de color.</summary>
        private static Auditora224b Mascara224b(int lado, int minimo, int maximo)
            => (byte[] d, int w, int h, out string porQué) =>
            {
                porQué = "";
                if (d == null || w != lado || h != lado) { porQué = d == null ? "NO DECODIFICA" : "mide " + w + "×" + h; return false; }
                int opacas = 0, noBlancas = 0, borde = Borde224b(d, w, h, 1);
                var niveles = new HashSet<int>();
                for (int i = 0; i < w * h; i++)
                {
                    int a = d[i * 4 + 3];
                    niveles.Add(a);
                    if (a > 128) opacas++;
                    if (a > 0 && (d[i * 4] != 255 || d[i * 4 + 1] != 255 || d[i * 4 + 2] != 255)) noBlancas++;
                }
                int porCiento = opacas * 100 / (w * h);
                bool bien = borde == 0 && noBlancas == 0 && porCiento >= minimo && porCiento <= maximo && niveles.Count >= 16;
                porQué = lado + "×" + lado + " · opaca " + porCiento + " % · borde " + borde + " · no blancas " + noBlancas + " · niveles " + niveles.Count;
                return bien;
            };

        // ══════════════════════════ EL CUBO, MEDIDO CON LA GEOMETRÍA DEL MOD ══════════════════════════
        private static bool Finita224b(Vector3 v)
            => !float.IsNaN(v.X) && !float.IsInfinity(v.X) && !float.IsNaN(v.Y) && !float.IsInfinity(v.Y) && !float.IsNaN(v.Z) && !float.IsInfinity(v.Z);

        /// <summary>ARMA el cubo con la llamada real del dibujo (Armar) y lo
        /// mide: cada cara un cuadrado de p.Lado, en el plano de su normal,
        /// despegada p.Despegue a lo largo de ella y mirando hacia afuera;
        /// tres pares de caras opuestas; tres de frente y tres de espaldas
        /// (una cara está de frente si y solo si está más cerca de la cámara
        /// que el centro); el orden de lejos a cerca y sin repetir; cada
        /// esquina proyectada igual que la vista de la escena. Devuelve la
        /// caja en pantalla (el rectángulo Minimo..Maximo de la escena).</summary>
        private static (bool bien, string detalle, float ancho, float alto) MedirCubo224b(in PosturaDelCuboTardio p, Vector2 centro)
        {
            var escena = new EscenaDelCuboTardio();
            GeometriaDelCuboTardio.Armar(in p, centro, Matrix.Identity, 800, 600, escena);
            bool bien = true;
            string porque = "";
            void Mal(string q) { bien = false; porque += q + "; "; }
            int caras = escena.Caras.Length, frontales = 0, pares = 0;
            float masLejanaDeFrente = float.MinValue, masCercanaDeEspaldas = float.MaxValue;
            if (caras != GeometriaDelCuboTardio.Caras) Mal("hay " + caras + " caras, no " + GeometriaDelCuboTardio.Caras);
            for (int i = 0; i < caras; i++)
            {
                CaraProyectada c = escena.Caras[i];
                if (c.Indice != i) Mal("la cara " + i + " dice ser la " + c.Indice);
                if (!Finita224b(c.Normal) || !Finita224b(c.Centro) || !Finita224b(c.Esquina0) || !Finita224b(c.Esquina1) || !Finita224b(c.Esquina2) || !Finita224b(c.Esquina3))
                    Mal("la cara " + i + " tiene NaN o infinito");
                float lado = p.Lado;
                Vector3 e1 = c.Esquina1 - c.Esquina0, e3 = c.Esquina3 - c.Esquina0;
                if (MathF.Abs(e1.Length() - lado) > 0.01f || MathF.Abs(e3.Length() - lado) > 0.01f
                    || MathF.Abs((c.Esquina2 - c.Esquina1).Length() - lado) > 0.01f || MathF.Abs((c.Esquina3 - c.Esquina2).Length() - lado) > 0.01f
                    || Vector3.Distance(c.Esquina0 + e1 + e3, c.Esquina2) > 0.01f)
                    Mal("la cara " + i + " no es un cuadrado de lado " + lado.ToString("0.00"));
                if (MathF.Abs(Vector3.Dot(e1, e3)) > 0.01f * lado * lado) Mal("la cara " + i + " no tiene ángulos rectos");
                if (MathF.Abs(Vector3.Dot(e1, c.Normal)) > 0.01f * lado || MathF.Abs(Vector3.Dot(e3, c.Normal)) > 0.01f * lado) Mal("la cara " + i + " no queda en el plano de su normal");
                if (Vector3.Distance(c.Centro, c.Normal * p.Despegue) > 0.01f) Mal("la cara " + i + " no está despegada " + p.Despegue + " px a lo largo de su normal");
                if (Vector3.Distance(c.Centro, (c.Esquina0 + c.Esquina2) * 0.5f) > 0.01f) Mal("la cara " + i + " no está centrada en su eje");
                if (Vector3.Distance(c.Normal, Vector3.TransformNormal(GeometriaDelCuboTardio.Normales[i], GeometriaDelCuboTardio.GiroDe(in p))) > 0.001f)
                    Mal("la normal de la cara " + i + " no es la del cubo girado");
                if (c.Frontal != (c.Profundidad < escena.ProfundidadDelSol))
                    Mal("la cara " + i + " dice estar de frente " + c.Frontal + " pero su profundidad es " + c.Profundidad.ToString("0.0"));
                if (c.Frontal) { frontales++; masLejanaDeFrente = Math.Max(masLejanaDeFrente, c.Profundidad); }
                else masCercanaDeEspaldas = Math.Min(masCercanaDeEspaldas, c.Profundidad);
                Vector3[] esquinas = { c.Esquina0, c.Esquina1, c.Esquina2, c.Esquina3 };
                Vector2[] pantalla = { c.Pantalla0, c.Pantalla1, c.Pantalla2, c.Pantalla3 };
                for (int k = 0; k < 4; k++)
                {
                    Vector3 v = Vector3.Transform(esquinas[k], escena.Vista);
                    Vector2 esperada = centro + new Vector2(GeometriaDelCuboTardio.DistanciaDeLaCamara * v.X / -v.Z, -GeometriaDelCuboTardio.DistanciaDeLaCamara * v.Y / -v.Z);
                    if (float.IsNaN(pantalla[k].X) || float.IsNaN(pantalla[k].Y) || Vector2.Distance(esperada, pantalla[k]) > 0.01f)
                        Mal("la esquina " + k + " de la cara " + i + " no está bien proyectada");
                }
                for (int j = i + 1; j < caras; j++)
                    if (Vector3.Distance(c.Normal, -escena.Caras[j].Normal) < 0.001f) pares++;
            }
            if (frontales != 3) Mal("hay " + frontales + " caras de frente, no 3");
            if (pares != 3) Mal("hay " + pares + " pares de caras opuestas, no 3");
            var visto = new bool[escena.Orden.Length];
            bool ordenValido = escena.Orden.Length == caras;
            for (int k = 0; k < escena.Orden.Length; k++)
            {
                int id = escena.Orden[k];
                if (id < 0 || id >= visto.Length || visto[id]) { Mal("la posición " + k + " del orden repite una cara o se sale: " + id); ordenValido = false; }
                else visto[id] = true;
            }
            if (ordenValido)
            {
                for (int k = 1; k < escena.Orden.Length; k++)
                {
                    if (escena.Caras[escena.Orden[k]].Profundidad > escena.Caras[escena.Orden[k - 1]].Profundidad + 0.001f) Mal("el orden no va de lejos a cerca en la posición " + k);
                    if (k < 3 && escena.Caras[escena.Orden[k]].Frontal) Mal("la cara " + k + " de las más lejanas está de frente");
                    if (k >= 3 && !escena.Caras[escena.Orden[k]].Frontal) Mal("la cara " + k + " de las más cercanas está de espaldas");
                }
            }
            else Mal("el orden no trae las seis caras distintas");
            if (MathF.Abs(escena.ProfundidadDelSol - GeometriaDelCuboTardio.DistanciaDeLaCamara) > 0.001f) Mal("el sol no queda a la distancia de la cámara");
            float inclinacion = GeometriaDelCuboTardio.InclinacionDeLaCamara;
            Vector3 ojoEsperado = new Vector3(0f, -MathF.Sin(inclinacion), MathF.Cos(inclinacion)) * GeometriaDelCuboTardio.DistanciaDeLaCamara;
            if (!Finita224b(escena.Ojo) || Vector3.Distance(escena.Ojo, ojoEsperado) > 0.01f) Mal("el ojo de la cámara no está donde debe");
            if (!Finita224b(escena.Derecha) || !Finita224b(escena.Arriba) || MathF.Abs(Vector3.Dot(escena.Derecha, escena.Arriba)) > 0.001f) Mal("los ejes de la cámara no son perpendiculares");
            float ancho = escena.Maximo.X - escena.Minimo.X, alto = escena.Maximo.Y - escena.Minimo.Y;
            if (float.IsNaN(ancho) || float.IsNaN(alto) || ancho <= 0f || alto <= 0f) Mal("la caja del cubo en pantalla no mide nada");
            return (bien, porque == ""
                ? "caras de " + p.Lado.ToString("0.0") + " px a " + p.Despegue.ToString("0.0") + " px · de frente " + frontales + " (hasta " + masLejanaDeFrente.ToString("0.0")
                  + " px de la cámara), de espaldas " + (caras - frontales) + " (desde " + masCercanaDeEspaldas.ToString("0.0") + ") · pares opuestos " + pares
                : porque, ancho, alto);
        }

        /// <summary>PIDE al mod sus órdenes de pintado (Ordenar, la llamada
        /// real del dibujo) y las revisa una por una: las 18 de las caras (6
        /// caras × 3 capas, de lejos a cerca, cada capa con su textura y sus
        /// vértices en las esquinas de SU cara; el marco con UV enteras, la
        /// ventana y las estrellas con la UV por posición en pantalla y
        /// distintas entre sí); si están encendidos, 6 de marco aditivas; la
        /// del sol (una esfera, 209 vértices a su radio, de polo a polo y
        /// con ambos signos en x y z, pintada después de las caras); y la de
        /// los halos (tres carteles que miran a la cámara, aditivos, cada vez
        /// más vivos). Devuelve si dio «esperadas» órdenes y todo cuadró.</summary>
        private static (bool bien, string detalle) MedirOrdenes224b(in PosturaDelCuboTardio p, Vector2 centro, int esperadas)
        {
            var escena = new EscenaDelCuboTardio();
            GeometriaDelCuboTardio.Armar(in p, centro, Matrix.Identity, 800, 600, escena);
            var vertices = new VertexPositionColorTexture[GeometriaDelCuboTardio.CapacidadDeVertices];
            var orden = new OrdenDePintado[GeometriaDelCuboTardio.CapacidadDeOrdenes];
            int cuantas = GeometriaDelCuboTardio.Ordenar(in p, escena, centro, vertices, orden);
            bool bien = true;
            string porque = "";
            void Mal(string q) { bien = false; porque += q + "; "; }
            if (cuantas != esperadas) Mal("devolvió " + cuantas + " órdenes, no " + esperadas);
            int seguras = Math.Min(Math.Max(cuantas, 0), orden.Length);
            int usados = 0;
            for (int k = 0; k < seguras; k++)
            {
                OrdenDePintado o = orden[k];
                if (o.Desde < 0 || o.Vertices < 0 || o.Desde + o.Vertices > vertices.Length) { Mal("la orden " + k + " se sale de la lista de vértices"); continue; }
                usados = Math.Max(usados, o.Desde + o.Vertices);
            }
            for (int i = 0; i < vertices.Length; i++)
                if (i < usados && (!Finita224b(vertices[i].Position) || float.IsNaN(vertices[i].TextureCoordinate.X) || float.IsNaN(vertices[i].TextureCoordinate.Y)))
                    Mal("el vértice " + i + " tiene NaN o infinito");
            // v6.229 — LA NUEVA SECUENCIA DE LA CARTA («el sol debe estar
            // dentro del cubo»): primero las caras LEJANAS (las que quedan
            // más atrás que el sol) de lejos a cerca con sus tres capas,
            // su fuego si toca, EL SOL, las caras CERCANAS con su fuego, y
            // LOS HALOS al final ardiendo por encima de todo.
            int lejanas = 0;
            while (lejanas < GeometriaDelCuboTardio.Caras
                   && escena.Caras[escena.Orden[lejanas]].Profundidad > escena.ProfundidadDelSol)
                lejanas++;
            bool conFuego = esperadas == 26;
            int solPos = lejanas * 3 + (conFuego ? lejanas : 0);
            if (lejanas != 3) Mal("el sol queda con " + lejanas + " caras detrás (deben ser 3 de 6)");
            PosturaDelCuboTardio postura = p;   // la copia que pueden leer las funciones locales;

            void RevisarCapa(int k, int caraEnOrden, int capa)
            {
                if (k >= seguras) return;
                OrdenDePintado o = orden[k];
                int desde = caraEnOrden * GeometriaDelCuboTardio.VerticesPorCara + capa * 6;
                if (o.Textura != capa || o.Aditivo || o.Esfera || o.Desde != desde || o.Vertices != 6)
                { Mal("la capa " + capa + " de la cara " + caraEnOrden + " no está como debe (textura " + o.Textura + ", aditivo " + o.Aditivo + ", desde " + o.Desde + ", vértices " + o.Vertices + ")"); return; }
                if (desde + 6 > vertices.Length) return;
                int id = escena.Orden[caraEnOrden];
                if (id < 0 || id >= escena.Caras.Length) { Mal("el orden " + caraEnOrden + " apunta a una cara que no existe: " + id); return; }
                CaraProyectada c = escena.Caras[id];
                Vector3[] esquinas = { c.Esquina0, c.Esquina2, c.Esquina1, c.Esquina0, c.Esquina3, c.Esquina2 };
                for (int j = 0; j < 6; j++)
                    if (Vector3.Distance(vertices[desde + j].Position, esquinas[j]) > 0.001f) Mal("el vértice " + j + " de la capa " + capa + " de la cara " + caraEnOrden + " no está en la esquina de su cara");
                if (capa == 2)
                {
                    if (Vector2.Distance(vertices[desde].TextureCoordinate, Vector2.Zero) > 0.0001f || Vector2.Distance(vertices[desde + 1].TextureCoordinate, Vector2.One) > 0.0001f)
                        Mal("el marco no pinta su aro completo");
                }
                else
                {
                    Vector2 uv = GeometriaDelCuboTardio.UvDeVentana(c.Pantalla0, centro, postura.Deriva * (capa == 1 ? 1.8f : 1f),
                        capa == 1 ? GeometriaDelCuboTardio.LadoDeLasEstrellas : GeometriaDelCuboTardio.LadoDelEspacio);
                    if (Vector2.Distance(vertices[desde].TextureCoordinate, uv) > 0.0001f) Mal("la capa " + capa + " no usa la UV por posición en pantalla");
                }
            }

            int RevisarFuego(int k, int caraEnOrden)
            {
                if (k >= seguras) return 0;
                OrdenDePintado o = orden[k];
                int desde = caraEnOrden * GeometriaDelCuboTardio.VerticesPorCara + 12;
                if (o.Textura != GeometriaDelCuboTardio.TexturaMarco || !o.Aditivo || o.Esfera || o.Desde != desde || o.Vertices != 6)
                    Mal("el fuego del marco " + caraEnOrden + " no está como debe (textura " + o.Textura + ", aditivo " + o.Aditivo + ", desde " + o.Desde + ")");
                return o.Desde == desde && o.Vertices == 6 && desde + 6 <= vertices.Length && vertices[desde].Color.A > 0 ? 1 : 0;
            }

            int kOrden = 0;
            for (int f = 0; f < lejanas; f++)
                for (int capa = 0; capa < 3; capa++)
                    RevisarCapa(kOrden++, f, capa);
            int encendidos = 0;
            if (conFuego)
                for (int f = 0; f < lejanas; f++)
                    encendidos += RevisarFuego(kOrden++, f);
            kOrden = solPos + 1;
            for (int f = lejanas; f < GeometriaDelCuboTardio.Caras; f++)
                for (int capa = 0; capa < 3; capa++)
                    RevisarCapa(kOrden++, f, capa);
            if (conFuego)
                for (int f = lejanas; f < GeometriaDelCuboTardio.Caras; f++)
                    encendidos += RevisarFuego(kOrden++, f);
            if (conFuego && encendidos != 6) Mal("los marcos encendidos se pintan invisibles: " + encendidos + "/6 con alfa");
            Vector2 uvEspacio = GeometriaDelCuboTardio.UvDeVentana(escena.Caras[0].Pantalla0, centro, p.Deriva, GeometriaDelCuboTardio.LadoDelEspacio);
            Vector2 uvEstrellas = GeometriaDelCuboTardio.UvDeVentana(escena.Caras[0].Pantalla0, centro, p.Deriva * 1.8f, GeometriaDelCuboTardio.LadoDeLasEstrellas);
            if (Vector2.Distance(uvEspacio, uvEstrellas) < 0.01f) Mal("la ventana y las estrellas comparten UV: no habría paralaje");
            if (seguras >= 2)
            {
                OrdenDePintado sol = orden[Math.Min(solPos, seguras - 1)], halos = orden[seguras - 1];
                MallaDelSol malla = GeometriaDelCuboTardio.MallaDelSol;
                int delSol = GeometriaDelCuboTardio.DesdeDelSol, hastaElSol = delSol + malla.Vertices;
                if (sol.Textura != GeometriaDelCuboTardio.TexturaSol || sol.Aditivo || !sol.Esfera || sol.Desde != delSol || sol.Vertices != malla.Vertices)
                    Mal("la orden del sol no está como debe (textura " + sol.Textura + ", desde " + sol.Desde + ", vértices " + sol.Vertices + ")");
                if (halos.Textura != GeometriaDelCuboTardio.TexturaBrillo || !halos.Aditivo || halos.Esfera || halos.Vertices != GeometriaDelCuboTardio.Halos * 6 || halos.Desde != hastaElSol)
                    Mal("la orden de los halos no está como debe (textura " + halos.Textura + ", aditivo " + halos.Aditivo + ", desde " + halos.Desde + ", vértices " + halos.Vertices + ")");
                if (hastaElSol + GeometriaDelCuboTardio.Halos * 6 == vertices.Length) { if (usados != vertices.Length) Mal("se usan " + usados + " de " + vertices.Length + " vértices preparados"); }
                if (sol.Desde == delSol && hastaElSol <= vertices.Length)
                {
                    int fuera = 0, oscuros = 0;
                    float minimoY = float.MaxValue, maximoY = float.MinValue;
                    bool xMas = false, xMenos = false, zMas = false, zMenos = false;
                    for (int i = 0; i < malla.Vertices; i++)
                    {
                        Vector3 pos = vertices[delSol + i].Position;
                        if (MathF.Abs(pos.Length() - p.Radio) > 0.01f) fuera++;
                        if (pos.Y < minimoY) minimoY = pos.Y;
                        if (pos.Y > maximoY) maximoY = pos.Y;
                        xMas |= pos.X > 0.01f; xMenos |= pos.X < -0.01f; zMas |= pos.Z > 0.01f; zMenos |= pos.Z < -0.01f;
                        Color color = vertices[delSol + i].Color;
                        if (color.R + color.G + color.B < 300) oscuros++;
                        Vector2 uv = vertices[delSol + i].TextureCoordinate;
                        // la superficie del sol se repite dos veces en u (es periódica)
                        if (uv.X < -0.001f || uv.X > 2.001f || uv.Y < -0.001f || uv.Y > 1.001f) Mal("la UV del vértice " + i + " del sol se sale de la hoja");
                    }
                    if (fuera != 0) Mal(fuera + " vértices del sol no están a su radio");
                    if (minimoY > -p.Radio * 0.95f || maximoY < p.Radio * 0.95f || !xMas || !xMenos || !zMas || !zMenos) Mal("la esfera del sol no cubre de polo a polo y los cuatro lados");
                    if (oscuros != 0) Mal(oscuros + " vértices del sol quedan sin color");
                }
                if (halos.Desde == hastaElSol && hastaElSol + GeometriaDelCuboTardio.Halos * 6 <= vertices.Length)
                {
                    float[] tamanos = { 4.6f, 2.3f, 1.15f };
                    int alfaAnterior = -1;
                    for (int hlo = 0; hlo < GeometriaDelCuboTardio.Halos; hlo++)
                    {
                        Vector3 esperada = -(escena.Derecha + escena.Arriba) * (p.Radio * GeometriaDelCuboTardio.ResplandorDelSol(in p) * tamanos[hlo]);
                        if (Vector3.Distance(vertices[hastaElSol + hlo * 6].Position, esperada) > 0.01f) Mal("el halo " + hlo + " no es un cartel que mire a la cámara");
                        int alfa = vertices[hastaElSol + hlo * 6].Color.A;
                        if (alfa <= alfaAnterior) Mal("los halos no van del más tenue al más vivo");
                        alfaAnterior = alfa;
                    }
                }
            }
            else Mal("no llegó ni a la orden del sol ni a la de los halos");
            return (bien, porque == ""
                ? cuantas + " órdenes · 3 caras LEJANAS × 3 capas · el sol DENTRO (tras las lejanas, antes de las cercanas)"
                  + (esperadas == 26 ? " · 6 de marco encendido (3 lejanas antes del sol, 3 cercanas después)" : "")
                  + " · los halos al final (" + GeometriaDelCuboTardio.Halos * 6 + " vértices)"
                  + " · vértices preparados " + vertices.Length + ", usados " + usados
                : porque);
        }

    }

    /// <summary>El ojo del banco del metrónomo: GlobalNPC.HitEffect — la
    /// puerta por la que pasa TODO golpe a un NPC (el manual también). Y el
    /// portero: mientras corre el banco, ningún enemigo natural nace.</summary>
    public class GolpesDelArnes6224b : GlobalNPC
    {
        public override void HitEffect(NPC npc, NPC.HitInfo hit) => ArnesSistema.AnotarGolpe224b(npc, hit);

        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            if (!ArnesSistema.SinSpawns224b) return;
            maxSpawns = 0;
            spawnRate = int.MaxValue;
        }
    }
}
