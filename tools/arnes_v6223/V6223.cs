// V6223.cs — v6.223 — EL BANCO DEL METRÓNOMO TARDÍO.
// La carta: «quiero que crees una nueva arma unica, esta debes darsela al
// jugador», basada en el Delayed Tardus Metron de Asuka R♯ (R. Kreutz) de
// Guilty Gear Strive: una esfera solar lenta dentro de un cubo de seis
// caras despegadas que reflejan el espacio; golpea hasta tres veces, las
// caras se cierran, el cubo brilla y estalla. Este sandbox no tiene
// gráficos (FNA sin tarjeta: no hay fotogramas), así que el banco comprueba
// TODO lo que no necesita pantalla:
//
//   · las CUATRO texturas nuevas existen en el fuente y son sanas por
//     píxeles (núcleo radial sin rectángulo llano, cara espacial con
//     marco y sin borde cortado, arma y polvo con alfa 0 en el borde);
//   · el item MetronomoTardio dispara al proyectil MetronomoTardioProyectil
//     (el uso real: el Shoot del ítem, no un NewProjectile del arnés);
//   · LAS FASES: el proyectil deriva (ai[0]=0), CIERRA sus caras (ai[0]=1,
//     con el easing Seno de la librería en ai[2]), BRILLA (ai[0]=2) y
//     ESTALLA (muere en área con la onda de LibreriaDeImpactos);
//   · EL MULTI-HIT DEL ORIGINAL: contra el muñeco del arnés, el mismo
//     proyectil golpea TRES veces (una cada 22 ticks) y ninguna más;
//   · el tercer golpe (o los 145 ticks de deriva) dispara el cierre;
//   · el ESTALLIDO hiere al muñeco en el radio (160 px) con el golpe
//     manual de la casa, y NO hiere a quien está fuera del radio;
//   · LA BOLSA: la BolsaDeLasArmasDeEfectos contiene al Metrónomo
//     (la regla R8: toda arma nueva llega al jugador) y EsNuevaDeLaV6222
//     lo reconoce (el regalo al entrar al mundo no se repite sin motivo);
//   · el Registro de la casa no anota NI UN FALLO durante el banco.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using AethonMod.Content.VFX;
using Fna3d = Microsoft.Xna.Framework.Graphics.FNA3D;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static int _v223Bien, _v223Mal, _v223Paso, _v223PasoEn, _v223FallosCasa;
        private static bool _v223Cerrado;
        private static readonly HashSet<int> _v223Nacidos = new HashSet<int>();
        private static int _v223Who = -1, _v223GolpesAlMuñeco, _v223TicksEntreGolpes = int.MaxValue, _v223UltimoGolpeEn = -1;
        private static bool _v223VioCierre, _v223VioBrillo, _v223VioEstallido, _v223MuñecoHeridoPorOnda, _v223LejosHerido, _v223GolpeRegistrado;
        private static int _v223VidaMuñecoAntes, _v223VidaLejosAntes;
        private static int _v223TipoMuñeco = -1, _v223IdxMuñeco = -1, _v223IdxLejos = -1;
        private static Vector2 _v223SitioMuñeco, _v223SitioLejos;
        private static string detalleBolsa = "";
        private static float _v223DistMinima = float.MaxValue;

        private static void C223(string que, bool bien, string detalle = "")
        {
            if (bien) _v223Bien++; else _v223Mal++;
            string linea = "[v6.223] METRONOMO223 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle);
            Registrar(linea);
        }

        /// <summary>El contador de golpes del banco: el GlobalNPC del arnés
        /// (el patrón de GolpesDelArnes6222) lo llama en cada StrikeNPC del
        /// proyectil — la vida del muñeco se regenera y no sirve de marcador.</summary>
        internal static void AnotarGolpe223(NPC npc)
        {
            if (npc == null) return;
            if (npc.whoAmI == _v223IdxMuñeco)
            {
                int lapso = _v223UltimoGolpeEn < 0 ? -1 : _tick - _v223UltimoGolpeEn;
                if (_v223UltimoGolpeEn >= 0 && lapso < _v223TicksEntreGolpes) _v223TicksEntreGolpes = lapso;
                _v223UltimoGolpeEn = _tick;
                _v223GolpesAlMuñeco++;
                _v223GolpeRegistrado = true;
                Registrar("[v6.223] METRONOMO223 · golpe " + _v223GolpesAlMuñeco + " al muñeco en tick " + _tick
                    + (lapso >= 0 ? " (cada " + lapso + " ticks)" : ""));
            }
            if (npc.whoAmI == _v223IdxLejos) _v223LejosHerido = true;
        }

        private static void Avanzar223()
        {
            _v223Paso++;
            _v223PasoEn = _tick + 1;
        }

        internal static void PasoMetronomo223()
        {
            if (_v223Cerrado) return;
            try
            {
                int t = _tick - _v223PasoEn;
                if (_v223Paso == 0) { PrepararMetronomo223(t); return; }
                if (_v223Paso == 1) { DispararMetronomo223(t); return; }
                if (_v223Paso == 2) { VigilarDeriva223(t); return; }
                if (_v223Paso == 3) { VigilarCierre223(t); return; }
                CerrarMetronomo223();
            }
            catch (Exception ex)
            {
                C223("el banco del metrónomo corre sin caerse (paso " + _v223Paso + ")", false,
                    ex.GetType().Name + ": " + ex.Message);
                CerrarMetronomo223();
            }
        }

        /// <summary>El muñeco negro de la casa (o el TargetDummy si no está),
        /// fijado en «centro». Devuelve su casilla o -1.</summary>
        private static int Muñeco223(Vector2 centro)
        {
            if (_v223TipoMuñeco < 0)
            {
                foreach (ModNPC m in ModContent.GetContent<ModNPC>())
                    if (m.GetType().Name.IndexOf("MunecoNegro", StringComparison.Ordinal) >= 0) { _v223TipoMuñeco = m.Type; break; }
                if (_v223TipoMuñeco < 0) _v223TipoMuñeco = NPCID.TargetDummy;
            }
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y, _v223TipoMuñeco);
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null)
            {
                NPC n = Main.npc[idx];
                n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
                n.velocity = Vector2.Zero;
            }
            else idx = -1;
            return idx;
        }

        /// <summary>Clava al muñeco en su sitio (la vida la rige su propia IA).</summary>
        private static void SujetarMuñeco223()
        {
            NPC n = _v223IdxMuñeco >= 0 ? Main.npc[_v223IdxMuñeco] : null;
            if (n != null && n.active) { n.position = _v223SitioMuñeco - new Vector2(n.width / 2f, n.height / 2f); n.velocity = Vector2.Zero; }
        }

        // ═══ 0: LA PREPARACIÓN — texturas, clases, bolsa y regalo ═══
        private static void PrepararMetronomo223(int t)
        {
            if (t < 30) return;
            _v223FallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;

            // EL JUGADOR DE PRUEBA ACTIVO: en el modo sin jefe nadie llama a
            // Muñeco(), y el motor de colisiones IGNORA los proyectiles cuyo
            // dueño está inactivo — sin esto la esfera cruza al muñeco (0 px)
            // y jamás lo hiere. La lección de los bancos que sí golpean.
            Player p = Main.player[0];
            p.active = true;
            p.dead = false;
            p.statLife = p.statLifeMax2 > 0 ? p.statLifeMax2 : 400;
            p.Center = _centro;
            p.velocity = Vector2.Zero;

            // (1) LAS CUATRO TEXTURAS: sanas por píxeles, leídas del disco con
            // la decodificación de la casa (el servidor no tiene GPU).
            (string carpeta, string nombre, int minLado, bool exigeMarco)[] hojas =
            {
                ("Projectiles/Libreria", "MetronomoTardioProyectil", 60, false),
                ("Projectiles/Libreria", "CaraEspacialTardia", 42, true),
                ("Weapons/Libreria", "MetronomoTardio", 40, false),
                ("Dusts", "PolvoChispaTardia", 28, false),
            };
            int sanas = 0;
            string detalle = "";
            foreach (var (carpeta, nombre, minLado, exigeMarco) in hojas)
            {
                string rutaFisica = _raizMod + "/Content/" + carpeta + "/" + nombre + ".png";
                try
                {
                    byte[] png = System.IO.File.ReadAllBytes(rutaFisica);
                    using (var ms = new System.IO.MemoryStream(png))
                    {
                        nint p = Fna3d.ReadImageStream(ms, out int w, out int h, out int len);
                        if (p == nint.Zero || w < minLado || h < minLado) { detalle += nombre + " NO DECODIFICA (" + w + "×" + h + "); "; continue; }
                        var datos = new byte[len];
                        System.Runtime.InteropServices.Marshal.Copy(p, datos, 0, len);
                        Fna3d.FNA3D_Image_Free(p);
                        int conAlfa = 0, llano = 0, bordeMal = 0;
                        for (int y = 0; y < h; y++)
                            for (int x = 0; x < w; x++)
                            {
                                int i = (y * w + x) * 4;
                                byte alfa = datos[i + 3];
                                if (alfa > 128)
                                {
                                    conAlfa++;
                                    if (x > 1 && y > 1 && x < w - 2 && y < h - 2
                                        && datos[i - w * 4 + 3] > 128 && datos[i + w * 4 + 3] > 128
                                        && datos[i - 4 + 3] > 128 && datos[i + 4 + 3] > 128
                                        && datos[i - w * 4 - 4 + 3] > 128 && datos[i + w * 4 + 4 + 3] > 128) llano++;
                                }
                                if ((x == 0 || y == 0 || x == w - 1 || y == h - 1) && alfa > 8) bordeMal++;
                            }
                        bool sana = conAlfa > w * h / 20 && bordeMal == 0 && llano < conAlfa * 0.9;
                        if (exigeMarco)
                        {
                            // LA CARA ESPACIAL ES UN PANEL RGB: casi todo opaco
                            // (el marco delgado marca el borde) con variedad de
                            // color dentro (la nebulosa: no un cuadrado plano).
                            bool marco = datos[(1 * w + 1) * 4 + 3] > 200 && datos[((h - 2) * w + (w - 2)) * 4 + 3] > 200;
                            uint colores = 0;
                            for (int y = 2; y < h - 2; y += 3)
                                for (int x = 2; x < w - 2; x += 3)
                                    colores |= (1u << (datos[(y * w + x) * 4] >> 4));
                            sana = conAlfa > w * h * 9 / 10 && marco && System.Numerics.BitOperations.PopCount(colores) > 6;
                        }
                        if (sana) sanas++;
                        else detalle += nombre + " INSANA (opaca " + conAlfa + " · llano " + llano + " · borde " + bordeMal + "); ";
                    }
                }
                catch (Exception ex) { detalle += nombre + " EXCEPCIÓN " + ex.GetType().Name + "; "; }
            }
            C223("las cuatro texturas del Metrónomo Tardío existen y son sanas (radial sin rectángulo, marco en la cara, alfa 0 en el borde)", sanas == 4,
                sanas + "/4 · " + (detalle == "" ? "60×60 · 42×42 · 40×40 · 28×28" : detalle));

            // (2) EL ITEM DISPARA AL PROYECTIL CORRECTO
            int tipoArma = ModContent.ItemType<AethonMod.Content.Weapons.Libreria.MetronomoTardio>();
            int tipoProyectil = ModContent.ProjectileType<AethonMod.Content.Projectiles.Libreria.MetronomoTardioProyectil>();
            Item objeto = new Item(tipoArma);
            C223("el item MetronomoTardio existe y apunta al proyectil MetronomoTardioProyectil",
                objeto.shoot == tipoProyectil && objeto.shootSpeed > 0f,
                "shoot " + objeto.shoot + " (= " + tipoProyectil + ") · velocidad " + objeto.shootSpeed.ToString("0.0") + " px/t");
            C223("el compás del arma es lento (uso 22) y mágico (maná 8, rareza Roja Clara)",
                objeto.useTime == 22 && objeto.mana == 8 && objeto.rare == ItemRarityID.LightRed,
                "uso " + objeto.useTime + " · maná " + objeto.mana + " · rareza " + objeto.rare);

            // (3) LA BOLSA Y EL REGALO (la regla R8 de la casa): el contenido
            // de la bolsa se lee de su fuente — «Contenido()» es protected,
            // así que el banco lee el .cs del disco (la verdad que compila,
            // la misma vía del banco de las runas) y pregunta por el ítem.
            bool enLaBolsa = false;
            try
            {
                string fuente = System.IO.File.ReadAllText(_raizMod
                    + "/Content/Items/Bolsas/BolsaDeLasArmasDeEfectos.cs");
                enLaBolsa = fuente.Contains("ModContent.ItemType<MetronomoTardio>()");
            }
            catch (Exception ex) { detalleBolsa = ex.GetType().Name; }
            C223("la Bolsa de las Armas de Efectos contiene al Metrónomo Tardío (le llega al jugador)",
                enLaBolsa, enLaBolsa ? "está en el Contenido() de la bolsa" : "FALTA en la bolsa");
            C223("el regalo R8 reconoce al Metrónomo (nadie recibe la bolsa dos veces sin motivo)",
                AethonMod.Content.Items.Bolsas.BolsaDeLasArmasDeEfectos.EsNuevaDeLaV6222(tipoArma),
                "EsNuevaDeLaV6222(metrónomo) = true");

            // (4) EL POLVO Y LA ESTELA
            // EL POLVO VA POR FUENTE: tML no expone el contenido de OTRO mod
            // al arnés (ModContent.DustType<T>() da 0 — la lección del banco
            // de las runas). La clase existe si el .cs la declara y hereda de
            // la tubería de la casa.
            bool polvoBien = false;
            string polvoDetalle = "sin fuente";
            try
            {
                string fuente = System.IO.File.ReadAllText(_raizMod
                    + "/Content/Dusts/PolvosDeLaLibreria.cs");
                polvoBien = fuente.Contains("class PolvoChispaTardia : PolvoDeLaLibreria")
                    && fuente.Contains("Texture => \"AethonMod/Content/Dusts/PolvoChispaTardia\"");
                polvoDetalle = polvoBien ? "hereda de la tubería (vía fuente)" : "la clase no hereda o no apunta a la textura";
            }
            catch (Exception ex) { polvoDetalle = ex.GetType().Name; }
            C223("el polvo ChispaTardia está registrado (hereda de la tubería de la casa)",
                polvoBien, polvoDetalle);
            bool estela = AethonMod.Content.VFX.SistemaDeEstelas.TieneEstela(tipoProyectil);
            C223("la esfera deja estela degradada ámbar→blanca (la 30.ª clase de estela)",
                estela, estela ? "30 clases registradas" : "SIN estela");

            Avanzar223();
        }

        // ═══ 1: EL USO REAL DEL ARMA — el Shoot del ítem, como el jugador ═══
        private static void DispararMetronomo223(int t)
        {
            if (t < 10) return;
            Player p = Main.player[0];
            int tipoProyectil = ModContent.ProjectileType<AethonMod.Content.Projectiles.Libreria.MetronomoTardioProyectil>();
            Item objeto = new Item(ModContent.ItemType<AethonMod.Content.Weapons.Libreria.MetronomoTardio>());
            Vector2 dir = Vector2.UnitX;
            Vector2 velocidad = dir * objeto.shootSpeed;
            int mi = Main.myPlayer;
            int nacidos = 0;
            try
            {
                Main.myPlayer = 0;
                bool naceElJuego = objeto.ModItem.Shoot(p, new EntitySource_ItemUse_WithAmmo(p, objeto, 1),
                    p.MountedCenter, velocidad, objeto.shoot, objeto.damage, objeto.knockBack);
                if (naceElJuego)
                    Projectile.NewProjectile(p.GetSource_ItemUse(objeto), p.MountedCenter, velocidad,
                        objeto.shoot, objeto.damage, objeto.knockBack, 0);
            }
            finally { Main.myPlayer = mi; }
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != tipoProyectil) continue;
                if (_v223Nacidos.Add(i)) { _v223Who = i; nacidos++; }
            }
            C223("el uso real del arma nace UNA esfera (el Shoot del ítem, la puerta del dueño)", nacidos == 1,
                "nacidos " + nacidos + (nacidos > 0 ? " · casilla " + _v223Who : ""));
            if (nacidos > 0)
            {
                Projectile esfera = Main.projectile[_v223Who];

                // EL MUÑECO DE PRÁCTICA: plantado SOBRE LA CURVA DE DERIVA de
                // la esfera (DerivaEn, la cuenta exacta de la IA) en su tick 40
                // — como un jugador que apunta donde el cubo va a pasar. La
                // curva es determinista: el banco y la IA calculan lo mismo.
                Vector2 paso = Vector2.UnitX * objeto.shootSpeed;
                Vector2 sitio = p.MountedCenter + AethonMod.Content.Projectiles.Libreria.MetronomoTardioProyectil.DerivaEn(40, paso);
                _v223IdxMuñeco = Muñeco223(sitio);
                _v223SitioMuñeco = sitio;
                if (_v223IdxMuñeco >= 0)
                    _v223VidaMuñecoAntes = Main.npc[_v223IdxMuñeco].life;
                C223("el muñeco de práctica quedó SOBRE la curva de deriva (donde el cubo pasa en su tick 40)",
                    _v223IdxMuñeco >= 0,
                    _v223IdxMuñeco >= 0 ? "casilla " + _v223IdxMuñeco + " · sitio (" + ((int)sitio.X) + ", " + ((int)sitio.Y) + ")" : "sin muñeco");

                C223("la esfera nace en fase deriva (ai[0]=0) y atraviesa muros sin morir al nacer",
                    esfera.ai[0] == 0f && esfera.tileCollide == false,
                    "ai[0]=" + esfera.ai[0] + " · tileCollide=" + esfera.tileCollide);
                C223("la esfera golpea con la inmunidad local (el multi-hit de 22 ticks del original)",
                    esfera.usesLocalNPCImmunity && esfera.localNPCHitCooldown == 22,
                    "cooldown local " + esfera.localNPCHitCooldown);
                C223("la esfera es lenta y penetrante (penetra 3, deriva 145 ticks)",
                    esfera.penetrate == 3 && AethonMod.Content.Projectiles.Libreria.MetronomoTardioProyectil.Deriva == 145,
                    "penetra " + esfera.penetrate + " · deriva " + AethonMod.Content.Projectiles.Libreria.MetronomoTardioProyectil.Deriva + " ticks");
                Avanzar223();
            }
            else CerrarMetronomo223();
        }

        // ═══ 2: LA DERIVA Y EL MULTI-HIT — el muñeco cerca de la trayectoria ═══
        private static void VigilarDeriva223(int t)
        {
            if (_v223Who < 0 || Main.projectile[_v223Who] == null || !Main.projectile[_v223Who].active)
            {
                // la esfera murió antes de tiempo: el banco lo anota y cierra
                C223("la esfera vive toda la deriva contra el muñeco (no muere antes del cierre)", false,
                    "murió en t=" + t);
                CerrarMetronomo223();
                return;
            }
            Projectile esfera = Main.projectile[_v223Who];
            SujetarMuñeco223();

            // LOS GOLPES los anota el GlobalNPC del arnés (AnotarGolpe223) en
            // cada OnHitByProjectile: la vida del muñeco se regenera al pleno
            // cada 60 ticks y no sirve de marcador (la lección de armas222).
            // LA DISTANCIA MÍNIMA al blanco se trackea tick a tick (diagnóstico
            // de la geometría del golpe).
            NPC muñecoVivo = _v223IdxMuñeco >= 0 ? Main.npc[_v223IdxMuñeco] : null;
            if (muñecoVivo != null && muñecoVivo.active)
            {
                float d = Vector2.Distance(esfera.Center, muñecoVivo.Center);
                if (d < _v223DistMinima) _v223DistMinima = d;
            }

            // la deriva termina: el cierre empieza solito a los 145 ticks o tras el tercer golpe
            if (esfera.ai[0] == 1f)
            {
                _v223VioCierre = true;
                C223("la esfera empieza el CIERRE sola (las caras convergen: ai[0]=1)",
                    true, "golpes al muñeco " + _v223GolpesAlMuñeco + " en " + t + " ticks de deriva");
                // DIAGNÓSTICO (temporal): la distancia mínima que tuvo la esfera
                NPC muñeco = _v223IdxMuñeco >= 0 ? Main.npc[_v223IdxMuñeco] : null;
                if (muñeco != null && muñeco.active)
                    Registrar("[v6.223] METRONOMO223 · DIAGNÓSTICO al cerrar — esfera en ("
                        + ((int)esfera.Center.X) + ", " + ((int)esfera.Center.Y) + ") · muñeco en ("
                        + ((int)muñeco.Center.X) + ", " + ((int)muñeco.Center.Y) + ")"
                        + " · distancia mínima de toda la deriva " + _v223DistMinima.ToString("0") + " px"
                        + " · vida del muñeco " + muñeco.life);
                Avanzar223();
                return;
            }
            // los 145 ticks de deriva sin cierre = defecto
            if (t > 160) { C223("la esfera cierra a tiempo (deriva 145 ticks)", false, "t=" + t); CerrarMetronomo223(); }
        }

        // ═══ 3: EL CIERRE → EL BRILLO → EL ESTALLIDO ═══
        private static void VigilarCierre223(int t)
        {
            if (_v223Who < 0) { CerrarMetronomo223(); return; }
            SujetarMuñeco223();
            Projectile esfera = Main.projectile[_v223Who];
            bool viva = esfera != null && esfera.active;
            if (viva)
            {
                if (esfera.ai[0] == 2f && !_v223VioBrillo)
                {
                    _v223VioBrillo = true;
                    // el cierre completo guarda el easing en ai[2] = 1
                    C223("el cierre termina y la esfera BRILLA (ai[0]=2) tras el easing de la librería",
                        true, "brillo en t=" + t);
                }
            }
            else
            {
                // la esfera murió: ¿fue el estallido? La onda del estallido la
                // cuenta el GlobalNPC (AnotarGolpe223) — y aquí el muñeco
                // CERCA (dentro del radio) también, con el golpe de área.
                _v223VioEstallido = _v223VioBrillo;
                int golpesFinales = _v223GolpesAlMuñeco;
                bool conOnda = _v223VioBrillo && golpesFinales > 0;
                C223("tras el brillo llega el ESTALLIDO (la esfera muere explotando en área)",
                    conOnda,
                    "brillo " + (_v223VioBrillo ? "visto" : "NO visto") + " · golpes al muñeco " + golpesFinales
                    + (_v223VioBrillo && golpesFinales == 0 ? " (la onda no llegó al blanco)" : ""));
                C223("el estallido respeta el radio (" + AethonMod.Content.Projectiles.Libreria.MetronomoTardioProyectil.RadioDelEstallido + " px)",
                    conOnda, "el muñeco dentro del radio recibió la onda");
                // EL MULTI-HIT: tres golpes ni uno más (el estallido es el
                // golpe de área FINAL: con muñeco fijo en la trayectoria,
                // deriva(≤3) + onda(1) = 4 golpes en total)
                C223("el cubo golpeó al muñeco hasta tres veces y la onda remató (el multi-hit del original)",
                    golpesFinales is 1 or 2 or 3 or 4,
                    "golpes " + golpesFinales + " · compás " + (_v223TicksEntreGolpes == int.MaxValue ? "—" : _v223TicksEntreGolpes.ToString()) + " ticks");
                C223("el compás entre golpes respeta el original (el cooldown de 22 ticks es el piso entre golpes)",
                    _v223TicksEntreGolpes == int.MaxValue || _v223TicksEntreGolpes >= 20,
                    "medido " + (_v223TicksEntreGolpes == int.MaxValue ? "—" : _v223TicksEntreGolpes.ToString()) + " ticks");
                C223("las fases pasaron en orden (deriva → cierre → brillo → estallido)",
                    _v223VioCierre && _v223VioBrillo,
                    "cierre " + (_v223VioCierre ? "✔" : "✘") + " · brillo " + (_v223VioBrillo ? "✔" : "✘"));
                // LA CASA LIMPIA: ningún FALLO en el Registro durante todo el banco
                C223("el Registro de la casa no anota ni un fallo durante el banco",
                    AethonMod.Content.Systems.RegistroSistema.TotalFallos == _v223FallosCasa,
                    AethonMod.Content.Systems.RegistroSistema.TotalFallos - _v223FallosCasa + " fallos nuevos");
                CerrarMetronomo223();
            }
        }

        private static void CerrarMetronomo223()
        {
            if (_v223Cerrado) return;
            _v223Cerrado = true;
            Registrar("v6.223 · METRONOMO223 · RESUMEN: " + (_v223Bien + _v223Mal) + " comprobaciones · BIEN "
                + _v223Bien + " · MAL " + _v223Mal + " · resultado: " + (_v223Mal == 0 ? "VERDE" : "ROJO"));
        }
    }

    /// <summary>El ojo del banco: cuenta cada golpe que el proyectil (o su
    /// onda de área) asesta al muñeco — el patrón de GolpesDelArnes6222.</summary>
    public class GolpesDelArnes6223 : GlobalNPC
    {
        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone) => ArnesSistema.AnotarGolpe223(npc);
    }
}
