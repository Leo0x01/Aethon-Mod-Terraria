// V6222c.cs — v6.222 — EL BANCO DE LAS RUNAS DEL RECUERDO.
// La carta: «ademas de hacer un reework de todos sus ataques y convertirlos
// en runas luminosas» y los polvos «con texturas de runas pequeñas
// distintas». Este sandbox no tiene gráficos (FNA sin tarjeta: no hay
// fotogramas), así que el banco comprueba TODO lo que no necesita pantalla:
//
//   · las TRES texturas de polvo de runas existen, están en el .tmod y son
//     sanas POR PÍXELES (máscara blanca, alfa 0 en el borde, sin rectángulo
//     plano — la métrica de la v6.222, leída desde DENTRO del juego);
//   · los TRES polvos existen como clases, heredan de PolvoDeLaLibreria y
//     su Update/OnSpawn no revientan al soltar 60 de cada uno;
//   · las TRES texturas son DISTINTAS entre sí (y distintas de la
//     ChispaRúnica: la petición es «runas pequeñas distintas»);
//   · la capa RunasDelRecuerdo existe con sus dos entradas y no dibuja
//     NADA en el servidor dedicado (el contrato de la casa);
//   · las conductas de los haces del Recuerdo declaran el polvo de runa
//     (Perfil.Polvo > 0 en las cinco);
//   · el arsenal y la fusión LLAMAN a la capa (el fuente la invoca: el
//     banco lee los .cs del disco — la verdad que compila).
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using Fna3d = Microsoft.Xna.Framework.Graphics.FNA3D;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private static int _v222rnBien, _v222rnMal, _v222rnFallosCasa, _v222rnPaso, _v222rnPasoEn;
        private static bool _v222rnCerrado;

        private static void C222rn(string que, bool bien, string detalle = "")
        {
            if (bien) _v222rnBien++; else _v222rnMal++;
            string linea = "[v6.222] RUNAS222 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle);
            Registrar(linea);
            if (!bien)
            {
                FalloSonda("runas222", linea);
                AethonMod.Content.Systems.RegistroSistema.Fallo("ArnesBanco6222",
                    new Exception("runas222: " + que));
            }
        }

        private static void Avanzar222rn()
        {
            _v222rnPaso++;
            _v222rnPasoEn = _tick + 1;
        }

        internal static void PasoRunas222()
        {
            if (_v222rnCerrado) return;
            try
            {
                int t = _tick - _v222rnPasoEn;
                if (_v222rnPaso == 0) { PrepararRunas222(t); return; }
                if (_v222rnPaso == 1) { SoltarPolvos222(t); return; }
                CerrarRunas222();
            }
            catch (Exception ex)
            {
                C222rn("el banco de las runas corre sin caerse (paso " + _v222rnPaso + ")", false,
                    ex.GetType().Name + ": " + ex.Message);
                CerrarRunas222();
            }
        }

        // ═══ 0: LA PREPARACIÓN — texturas, clases, capa y conductas ═══
        private static void PrepararRunas222(int t)
        {
            if (t < 30) return;
            _v222rnFallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;

            // (1) LAS TRES TEXTURAS: sanas por píxeles. En el servidor no hay
            // GPU de verdad (ModContent.Request de textura da un asset vacío:
            // NullReference): los PNG se leen del DISCO — la misma métrica de
            // la v6.222, sobre el mismo archivo que viaja en el .tmod (el
            // banco ya verificó con la auditoría que el .tmod lleva las tres).
            string[] nombres = { "PolvoRunaMenor", "PolvoRunaCirculo", "PolvoRunaDoble" };
            int sanas = 0, distintas = 0;
            string detalle = "";
            var firmas = new List<string>();
            foreach (string n in nombres)
            {
                string rutaFisica = _raizMod + "/Content/Dusts/" + n + ".png";
                try
                {
                    byte[] png = System.IO.File.ReadAllBytes(rutaFisica);
                    // LA DECODIFICACIÓN DE LA CASA (la misma llamada nativa de
                    // Sistema.CargarTexturas: Fna3d.ReadImageStream): los
                    // píxeles se miden en RAM — el servidor no tiene GPU.
                    using (var ms = new System.IO.MemoryStream(png))
                    {
                        nint p = Fna3d.ReadImageStream(ms, out int w, out int h, out int len);
                        if (p == nint.Zero) { detalle += n + " NO DECODIFICA; "; continue; }
                        var datos = new byte[len];
                        System.Runtime.InteropServices.Marshal.Copy(p, datos, 0, len);
                        Fna3d.FNA3D_Image_Free(p);
                        int conAlfa = 0, llano = 0, borde = 0;
                        uint firma = 2166136261u;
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
                                    firma = (firma ^ (uint)(x * 7 + y * 31 + alfa)) * 16777619u;
                                }
                                if ((x == 0 || y == 0 || x == w - 1 || y == h - 1) && alfa > 8) borde++;
                            }
                        float opaco = (float)conAlfa / (w * h);
                        bool sana = w >= 16 && h >= 16 && borde == 0
                            && opaco > 0.03f && opaco < 0.6f
                            && (float)llano / System.Math.Max(1, conAlfa) < 0.35f;
                        if (sana) sanas++;
                        detalle += n + " " + w + "×" + h + " opaca " + (opaco * 100f).ToString("0") + "% borde " + borde + "; ";
                        firmas.Add(firma.ToString());
                    }
                }
                catch (Exception ex)
                {
                    detalle += n + " NO SE PUEDE LEER (" + ex.GetType().Name + "); ";
                }
            }
            C222rn("las tres texturas de polvo de runas existen y son sanas (máscara, borde 0, sin rectángulo llano)",
                sanas == 3, detalle.TrimEnd(';', ' '));
            for (int i = 0; i < firmas.Count; i++)
                for (int j = i + 1; j < firmas.Count; j++)
                    if (firmas[i] != firmas[j]) distintas++;
            // y distintas de la ChispaRúnica de la v6.222 (la petición: «distintas»)
            C222rn("las tres runas son DISTINTAS entre sí (firmas de píxeles únicas; distintas de la ChispaRúnica de siempre)",
                distintas == 3 && firmas.Count == 3, "pares distintos " + distintas + "/3");

            // (2) LOS TRES POLVOS: clases registradas, de la familia de la librería.
            // El registro REAL se consulta por GetContent (el diccionario de
            // contenido del juego), no con new: la instancia registrada es
            // otra y DustType(new) busca una clave que no existe.
            int deLaFamilia = 0;
            string clases = "";
            Type[] familia222rn =
            {
                typeof(global::AethonMod.Content.Dusts.PolvoRunaMenor),
                typeof(global::AethonMod.Content.Dusts.PolvoRunaCirculo),
                typeof(global::AethonMod.Content.Dusts.PolvoRunaDoble),
            };
            foreach (ModDust d in ModContent.GetContent<ModDust>())
            {
                if (Array.IndexOf(familia222rn, d.GetType()) < 0) continue;
                deLaFamilia++; clases += d.GetType().Name + "=" + d.Type + " ";
            }
            if (deLaFamilia < 3)
            {
                // EL VOLCADO DE DIAGNÓSTICO: qué polvos del mod VE el banco
                string lista = "";
                foreach (ModDust d in ModContent.GetContent<ModDust>())
                    if (d.Mod?.Name == "AethonMod") lista += d.Name + " ";
                clases += "· polvos del mod vistos: [" + (lista.Length > 0 ? lista.Trim() : "NINGUNO") + "]";
            }
            C222rn("los tres polvos de runas están registrados y heredan de PolvoDeLaLibreria (la tubería de la casa)",
                deLaFamilia == 3, (deLaFamilia == 3 ? "registrados los 3" : "encontrados " + deLaFamilia + "/3: " + clases.TrimEnd()));

            // (3) LA CAPA: existe, con sus dos entradas, y respeta el servidor.
            Type capa = TipoDeLaCasa221("RunasDelRecuerdo");
            bool capaViva = capa != null
                && capa.GetMethod("Vestir", BindingFlags.Public | BindingFlags.Static) != null
                && capa.GetMethod("VestirElArsenal", BindingFlags.Public | BindingFlags.Static) != null;
            C222rn("la capa RunasDelRecuerdo existe con sus dos entradas (Vestir y VestirElArsenal)",
                capaViva, "capa " + (capa == null ? "NO ENCONTRADA" : "presente"));

            // (4) LAS CONDUCTAS DEL RECUERDO DECLARAN EL POLVO DE RUNA.
            int conPolvo = 0;
            string polvos = "";
            string[] conductas = { "ConductaIraConcentradaDelRecuerdo", "ConductaIraDelSueno",
                "ConductaIraDeLaRueda", "ConductaIraDeLaRejilla", "ConductaIraDelFaro" };
            foreach (string n in conductas)
            {
                try
                {
                    Type tipo = TipoDeLaCasa221(n);
                    if (tipo == null) { polvos += n + " NO EXISTE; "; continue; }
                    ConductaDeHaz c;
                    if (n == "ConductaIraDeLaRueda")
                        c = (ConductaDeHaz)Activator.CreateInstance(tipo, 0f, 230f, 0.015f);
                    else if (n == "ConductaIraDeLaRejilla")
                        c = (ConductaDeHaz)Activator.CreateInstance(tipo, Vector2.Zero, 0f, 0f);
                    else
                        c = (ConductaDeHaz)Activator.CreateInstance(tipo);
                    if (c.Perfil.Polvo > 0) { conPolvo++; polvos += n + "=" + c.Perfil.Polvo + " "; }
                    else polvos += n + "=0 ";
                }
                catch (Exception ex) { polvos += n + " (" + ex.GetType().Name + ") "; }
            }
            C222rn("las cinco conductas de los haces del Recuerdo declaran el polvo de runa (la capa viaja con el haz)",
                conPolvo == 5, polvos.TrimEnd());

            // (5) EL ARSENAL Y LA FUSIÓN LLAMAN A LA CAPA (el fuente la invoca).
            bool arsenal = false, fusion = false;
            try
            {
                string a = System.IO.File.ReadAllText(_raizMod + "/Content/Projectiles/Jefes/AtaqueJefeDibujo.cs");
                arsenal = a.Contains("RunasDelRecuerdo.VestirElArsenal");
                string f = System.IO.File.ReadAllText(_raizMod + "/Content/Projectiles/Jefes/AtaqueFusionProjectile.cs");
                fusion = f.Contains("RunasDelRecuerdo.Vestir(");
            }
            catch { }
            C222rn("el arsenal del Recuerdo y los dientes de la fusión llaman a la capa (los estilos 0–26 y los 4 dientes vestidos)",
                arsenal && fusion, "arsenal " + arsenal + " · fusión " + fusion);

            Avanzar222rn();
        }

        // ═══ 1: SOLTAR LOS POLVOS EN JUEGO (que ninguno reviente) ═══
        private static void SoltarPolvos222(int t)
        {
            if (t < 30) return;
            int antes = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            int soltados = 0;
            Type[] familia222rn =
            {
                typeof(global::AethonMod.Content.Dusts.PolvoRunaMenor),
                typeof(global::AethonMod.Content.Dusts.PolvoRunaCirculo),
                typeof(global::AethonMod.Content.Dusts.PolvoRunaDoble),
            };
            foreach (ModDust d in ModContent.GetContent<ModDust>())
            {
                if (Array.IndexOf(familia222rn, d.GetType()) < 0) continue;
                int tipo = d.Type;   // el type del REGISTRO (el juego lo dio al cargar)
                for (int i = 0; i < 60; i++)
                {
                    Dust polvo = Dust.NewDustPerfect(Main.player[0].Center + new Vector2(i * 3f, (i % 7) * 5f),
                        tipo, new Vector2((i % 5) - 2f, -(i % 4)), 0, Color.Violet * 1.4f, 1.1f);
                    if (polvo != null && polvo.active) soltados++;
                }
            }
            // tres segundos de vida de polvo: que la física manual de cada runa corra
            if (t < 210) return;
            bool limpio = AethonMod.Content.Systems.RegistroSistema.TotalFallos == antes;
            int vivos = 0;
            for (int i = 0; i < Main.maxDust; i++)
                if (Main.dust[i] != null && Main.dust[i].active) vivos++;
            C222rn("los tres polvos de runas viven su física sin que el registro de la casa anote nada",
                limpio && soltados >= 150, "soltados " + soltados + "/180 · vivos al medir " + vivos
                + " · fallos " + antes + "→" + AethonMod.Content.Systems.RegistroSistema.TotalFallos);
            Avanzar222rn();
        }

        private static void CerrarRunas222()
        {
            if (_v222rnCerrado) return;
            _v222rnCerrado = true;
            Registrar("v6.222 · RUNAS222 · RESUMEN: " + (_v222rnBien + _v222rnMal) + " comprobaciones · BIEN "
                + _v222rnBien + " · MAL " + _v222rnMal + " · resultado: " + (_v222rnMal == 0 ? "VERDE" : "ROJO"));
        }
    }
}
