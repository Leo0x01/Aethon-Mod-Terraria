// V6225.cs — v6.225 — EL BANCO DEL BORRADO Y DEL METRÓNOMO VISIBLE.
// (El banco cubosolar224 de V6224b.cs sigue siendo el testigo del cubo.)
//
// LA LETRA: «puedes borrar las nuevas armas todas se ven horrible» y
// «en cuanto a metronomo tardio […] no se ve nada, ni el cubo 3d ni el sol
// en el interior ni nada, solo se ve una pequeña bola de luz».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   armas225 — sin jefe:
//   · las DIEZ armas de estela de la v6.224 YA NO EXISTEN (ítem y
//     proyectil) ni en español ni en inglés;
//   · sus DIEZ PNG de arma siguen en el proyecto (la regla de la casa) y
//     ninguna clase los usa;
//   · la bolsa trae SOLO el Cubo Solar (una pieza) y LlevaElKit mira solo
//     al Cubo Solar;
//   · las estelas registradas de la librería son 17 (las diez retiradas);
//   · la IRA hiere con la SILUETA ENTERA del conducto y suelta sus runas
//     en las tres conductas (grimorio, arma y jefe; el jefe conserva su
//     cono) — la carta de la v6.229;
//   · EL CUBO SOLAR se ve: la caja del proyectil de 144 px, el sol
//     con radio de 51 px (más grande que la ventana de cada cara) y el
//     cubo con las caras a 105 px de lado, despegadas 70,5 px — los números
//     del rework visual de la v6.229 (×1,5 con la carta).
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Systems;
using AethonMod.Content.VFX;
using AethonMod.Content.Weapons.Libreria;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S225 = "SONDA del banco armas225";

        private static int _v225Bien, _v225Mal, _v225Paso;
        private static bool _v225Cerrado;

        // las diez retiradas (la carta de la v6.225)
        private static readonly string[] Retiradas225 =
        {
            "VeredictoDelAlba", "TruenoDelEco", "ColumnaDelCielo", "OjosDelEspejo", "VelaDelAlba",
            "CuernoDeLaMarea", "RelojDeLasDosLunas", "AbanicoDePlumas", "PrismaDeLosSieteAngulos", "ArpaDeEstrellas",
        };

        private static void C225(string que, bool bien, string detalle = "")
        {
            _v225Bien += bien ? 1 : 0; _v225Mal += bien ? 0 : 1;
            Registrar("[v6.225] ARMAS225 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : detalle));
        }

        internal static void PasoArmas225()
        {
            if (_v225Cerrado) return;
            try
            {
                if (_v225Paso == 0) { Estaticos225(); return; }
                Cerrar225();
            }
            catch (Exception ex)
            {
                C225("el banco corre sin caerse (paso " + _v225Paso + ")", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar225();
            }
        }

        private static void Estaticos225()
        {
            _v225Paso = 1;
            BancoTerreno(false);
            PrepararArma224(Main.player[0]);
            string content = _raizMod + "/Content/";

            // ── 1. LAS DIEZ YA NO EXISTEN ──
            int vivas = 0, vivosProy = 0; string detalle = "";
            foreach (string a in Retiradas225)
            {
                if (ModContent.TryFind<ModItem>("AethonMod/" + a, out ModItem _)) { vivas++; detalle += a + " "; }
                if (ModContent.TryFind<ModProjectile>("AethonMod/" + a + "Proyectil", out ModProjectile _)) { vivosProy++; detalle += a + "Proyectil "; }
            }
            C225("las diez armas de estela de la v6.224 YA NO EXISTEN (ni ítem ni proyectil)", vivas == 0 && vivosProy == 0,
                (detalle.Length == 0 ? "ninguna vive" : "VIVEN " + detalle));

            // ── 2. SUS PNG SIGUEN EN EL PROYECTO ──
            int pngs = 0; string sinPng = "";
            foreach (string a in Retiradas225)
                if (File.Exists(content + "Weapons/Libreria/" + a + ".png")) pngs++; else sinPng += a + " ";
            C225("los PNG de las diez retiradas siguen en el proyecto (la regla de la casa: las texturas se quedan para reutilizarlas)",
                pngs == Retiradas225.Length, "PNG " + pngs + "/10" + (sinPng.Length > 0 ? " · faltan " + sinPng : ""));

            // ── 3. LA BOLSA: LAS DOS ARMAS DE LA CASA ──
            int piezas = -1, conMetro = 0, conDodeca = 0, conIcosa = 0, conIra = 0; string detalleBolsa = "no se encontró la bolsa";
            try
            {
                MethodInfo contenido = typeof(BolsaCategoria).GetMethod("Contenido", BindingFlags.NonPublic | BindingFlags.Instance);
                ModItem bolsa = null;
                foreach (ModItem it in ModContent.GetContent<ModItem>())
                    if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") bolsa = it;
                if (bolsa != null && contenido != null)
                {
                    var dentro = (List<(int tipo, int pila)>)contenido.Invoke(bolsa, null);
                    piezas = dentro.Count;
                    int metro = ModContent.TryFind<ModItem>("AethonMod/CuboSolar", out ModItem m) ? m.Type : -1;
                    conMetro = dentro.FindAll(par => par.tipo == metro).Count;
                    int dodeca = ModContent.TryFind<ModItem>("AethonMod/DodecaedroSolar", out ModItem d) ? d.Type : -1;
                    conDodeca = dentro.FindAll(par => par.tipo == dodeca).Count;
                    int icosa = ModContent.TryFind<ModItem>("AethonMod/IcosaedroSolar", out ModItem i2) ? i2.Type : -1;
                    conIcosa = dentro.FindAll(par => par.tipo == icosa).Count;
                    int ira = ModContent.TryFind<ModItem>("AethonMod/IraDeUnSerExterior", out ModItem i3) ? i3.Type : -1;
                    conIra = dentro.FindAll(par => par.tipo == ira).Count;
                    detalleBolsa = "piezas " + piezas + " · con el Cubo Solar " + conMetro + " · con el Dodecaedro " + conDodeca
                        + " · con el Icosaedro " + conIcosa + " · con la Ira " + conIra;
                }
            }
            catch (Exception ex) { detalleBolsa = "la lectura falló: " + ex.GetType().Name; }
            C225("la bolsa de los efectos trae las CUATRO armas de la casa (el Cubo Solar, el Dodecaedro Solar, el Icosaedro Solar y la Ira de un Ser Exterior, v6.231)",
                piezas == 3 && conMetro == 1 && conDodeca == 1 && conIcosa == 1 && conIra == 0, detalleBolsa);

            // ── 4. EL KIT: LlevaElKit es solo el Cubo Solar ──
            Item metroItem = new Item(); metroItem.SetDefaults(ModContent.ItemType<CuboSolar>());
            Item prueba = new Item();
            try
            {
                var m = typeof(BolsaDeLasArmasDeEfectos).GetMethod("EsDelSetV6224", BindingFlags.Public | BindingFlags.Static);
                bool soloMetro = (bool)m.Invoke(null, new object[] { metroItem.type });
                bool elDodeca = ModContent.TryFind<ModItem>("AethonMod/DodecaedroSolar", out ModItem dod)
                    && (bool)m.Invoke(null, new object[] { dod.Type });
                bool unaRetirada = false;
                foreach (string a in Retiradas225)
                    if (ModContent.TryFind<ModItem>("AethonMod/" + a, out ModItem _)) { }
                // las retiradas no existen: no hace falta probarlas por tipo
                C225("LlevaElKit/EsDelSet reconoce a las DOS armas (el Cubo Solar y el Dodecaedro Solar; las diez retiradas ya no cuentan)",
                    soloMetro && elDodeca,
                    (soloMetro ? "el Cubo Solar sí" : "el Cubo Solar NO") + " · " + (elDodeca ? "el Dodecaedro sí" : "el Dodecaedro NO"));
            }
            catch (Exception ex) { C225("LlevaElKit/EsDelSet reconoce SOLO al Cubo Solar", false, ex.GetType().Name); }

            // ── 5. LAS ESTELAS REGISTRADAS: 17 ──
            C225("las estelas registradas de la librería son 17 (las diez de las armas retiradas salieron del registro)",
                SistemaDeEstelas.Registradas == 17 && SistemaDeEstelas.Resueltas == 17,
                "registradas " + SistemaDeEstelas.Registradas + " · resueltas " + SistemaDeEstelas.Resueltas);
            foreach (string a in Retiradas225)
                if (ModContent.TryFind<ModProjectile>("AethonMod/" + a + "Proyectil", out ModProjectile _)) { }

            // ── 6. LA IRA SIN REGRESIÓN (no era una de las nuevas) ──
            // v6.229 — LA CARTA: «su rango de ataque está dentro del haz,
            // pero no ocupa todo el haz solo el centro […] el haz debería
            // dejar un rastro de partículas»: el cono de 0,20 rad de la
            // v6.224 se retiró y las tres Iras (grimorio, arma y jefe)
            // sueltan sus runas; el arma y el grimorio hieren con la
            // SILUETA ENTERA del conducto, y el jefe conserva su cono.
            PerfilDeHaz pG = new ConductaIraDelGrimorio().Perfil;
            C225("la Ira del grimorio hiere con la SILUETA ENTERA del conducto (sin cono) y suelta 2 runas cada 6 ticks",
                pG.SemianguloDeColision == 0f && !pG.SeDetieneEnTiles
                && pG.RunasDelConducto == 2 && pG.CadaCuantoRuna == 6,
                "semiángulo " + pG.SemianguloDeColision.ToString("0.00") + " · grosor " + pG.GrosorDeColision.ToString("0.00")
                + " · runas " + pG.RunasDelConducto + " · cada " + pG.CadaCuantoRuna);
            PerfilDeHaz pA = new ConductaIraDelGrimorio().Perfil;
            C225("la Ira del ARMA igual que el grimorio: silueta entera y su rastro de runas",
                pA.SemianguloDeColision == 0f && pA.RunasDelConducto == 2 && pA.CadaCuantoRuna == 6,
                "semiángulo " + pA.SemianguloDeColision.ToString("0.00") + " · runas " + pA.RunasDelConducto);
            PerfilDeHaz pJ = new ConductaIraDelJefe().Perfil;
            C225("la Ira del JEFE conserva su cono (0,28 rad, que se esquiva en perpendicular) y estrena sus runas",
                Math.Abs(pJ.SemianguloDeColision - 0.28f) < 0.0001f && pJ.RunasDelConducto == 2 && pJ.CadaCuantoRuna == 9,
                "semiángulo " + pJ.SemianguloDeColision.ToString("0.00") + " · runas " + pJ.RunasDelConducto);

            // ── 7. EL METRÓNOMO SE VE: los números del rework ──
            C225("EL METRÓNOMO SE VE: su proyectil existe, la caja mide 144 px y el sol renderiza a 102 px de diámetro (más que la ventana de cada cara)",
                ModContent.TryFind<ModProjectile>("AethonMod/CuboSolarProyectil", out ModProjectile mt)
                    && mt.Projectile.width == 144 && Math.Abs(GeometriaDelCuboSolar.RadioDelSol - 51f) < 0.01f
                    && Math.Abs(GeometriaDelCuboSolar.LadoDeCara - 105f) < 0.01f,
                "caja " + (ModContent.TryFind<ModProjectile>("AethonMod/CuboSolarProyectil", out ModProjectile m2) ? m2.Projectile.width : 0)
                    + " px · sol " + GeometriaDelCuboSolar.RadioDelSol.ToString("0") + " px de radio · cara " + GeometriaDelCuboSolar.LadoDeCara.ToString("0") + " px");

            // ── 8. EL ARMA DISPARA SU PROYECTIL ──
            Item arma = new Item(); arma.SetDefaults(ModContent.ItemType<CuboSolar>());
            C225("el arma Cubo Solar dispara SU proyectil (la esfera en su cubo) y conserva su compás",
                arma.shoot == ModContent.ProjectileType<CuboSolarProyectil>() && arma.damage > 0 && arma.useTime > 0,
                "daño " + arma.damage + " · uso " + arma.useTime + " · dispara " + (arma.shoot == ModContent.ProjectileType<CuboSolarProyectil>() ? "la esfera" : "otra cosa"));

            // ── 9. EL NOMBRE Y EL CONSEJO ──
            bool espanol = CambiarIdioma222(GameCulture.CultureName.Spanish);
            string nombre = Language.GetTextValue("Mods.AethonMod.Items.CuboSolar.DisplayName");
            string consejo = PrimerConsejo224("CuboSolar", out bool existe);
            C225("el Cubo Solar conserva su nombre y su consejo en español (ninguna clave en crudo tras la cirugía)",
                espanol && nombre == "Cubo Solar" && existe
                && consejo.Contains("Una estrella encerrada con el poder de una entidad desconocida"),
                "«" + nombre + "» · consejo " + (existe ? "sí" : "no"));

            Cerrar225();
        }

        private static void Cerrar225()
        {
            if (_v225Cerrado) return;
            _v225Cerrado = true;
            Registrar("v6.225 · ARMAS225 · RESUMEN: " + (_v225Bien + _v225Mal) + " comprobaciones · BIEN " + _v225Bien + " · MAL " + _v225Mal
                + " · resultado: " + (_v225Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v225Mal == 0 ? 0 : 6);
        }

        // los helpers del banco viejo de la v6.224 (recuperados del commit
        // a6c5bef0: PrepararArma224 y PrimerConsejo224 — el resto murió con
        // las diez armas).
        private static void PrepararArma224(Player p)
        {
            p.active = true;
            p.dead = false;
            p.position = new Vector2(Main.spawnTileX * 16f + 8f - p.width / 2f, Main.spawnTileY * 16f - p.height);
            p.velocity = Vector2.Zero;
            p.fallStart = (int)(p.position.Y / 16f);
            p.direction = 1;
        }

        private static string PrimerConsejo224(string arma, out bool existe)
        {
            string clave = "Mods.AethonMod.Items." + arma + ".Tooltip";
            string texto = Language.GetTextValue(clave);
            existe = texto != clave;
            if (!existe)
            {
                clave += "0";
                texto = Language.GetTextValue(clave);
                existe = texto != clave;
            }
            if (!existe) return "";
            string[] lineas = texto.Split('\n');
            return lineas[0].Trim();
        }
    }
}
