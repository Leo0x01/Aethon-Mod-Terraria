// AethonArnes/V6219.cs — EL BANCO DE LA v6.219: LA VIDA DEL DIOS (solo sandbox; NUNCA se publica).
//
//   modo «vidadios»: el incremento del grimorio en la vida de Aethon Sellado.
//     HECHO VERIFICADO EN EL IL DEL MOTOR: vanilla solo invoca el gancho
//     ApplyDifficultyAndPlayerScaling desde NPC.ScaleStats, y esa función se
//     retira al primer vistazo para un NPC que no es townNPC ni lleva el flag
//     del set de vanilla — el caso de TODO jefe de mod. El gancho del mod
//     NUNCA corría: la vida del dios nacía SIEMPRE en la tabla desnuda
//     (52.136.000 en mundo normal), con incremento presente o ausente.
//     La v6.219 suma el incremento en VidaTotalDeidad (que SetDefaults sí
//     ejecuta al nacer), tomando al portador con MÁS Despertar conectado.
//     Este banco lo comprueba tres veces, naciendo al jefe de verdad:
//       A) SIN grimorio en la sala → la vida es la tabla desnuda.
//       B) CON un grimorio de Despertar 60 en la bolsa del muñeco → la vida
//          es la tabla + el incremento, calculado AQUÍ con las MISMAS stats
//          vivas leídas justo antes de nacer al jefe (vida+maná)×defensa÷60.
//       C) DOS muñecos (Despertar 60 y 20) → el dios coge al de MÁS
//          Despertar: la vida es la misma que en B (el de 20 no cuenta).
using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Globals;
using AethonMod.Content.Systems;
using AethonMod.Content.Weapons;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S219 = "SONDA de la v6.219";
        private static bool _v219Cerrado;
        private static int _v219Bien, _v219Mal;

        private static void Comprobar219(string que, bool bien, string detalle)
        {
            if (bien) _v219Bien++; else _v219Mal++;
            Registrar("v6.219 · VIDADIOS · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle));
            if (!bien) FalloSonda(S219, que + (string.IsNullOrEmpty(detalle) ? "" : " (" + detalle + ")"));
        }

        private static void CerrarVidaDios219()
        {
            // v6.221 — ARREGLADO EL CIERRE: antes miraba «if (_v219Cerrado) return;»,
            // pero PasoVidaDios219 ya lo había puesto en true ANTES de correr el banco
            // → el informe nunca se escribía, ARNES_FIN nunca llegaba y el guion
            // esperaba 10 minutos y mataba al servidor. Las tres mediciones sí eran
            // buenas; solo faltaba cerrar.
            _v219Cerrado = true;
            // v6.233 — la convención del guion: el RESUMEN con el veredicto
            Registrar("v6.219 · VIDADIOS · RESUMEN: " + (_v219Bien + _v219Mal) + " comprobaciones · BIEN " + _v219Bien
                + " · MAL " + _v219Mal + " · resultado: " + (_v219Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); }
            catch (Exception ex)
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("AETHON — ARNÉS v6.219 · banco vidadios");
                sb.AppendLine("NaN=" + _nan + " · VIOLACIONES DEL LOTE: " + _firmasViolacion.Count);
                sb.AppendLine("registro de la casa: FALLOS=" + AethonMod.Content.Systems.RegistroSistema.TotalFallos
                    + " · el informe común no se pudo escribir: " + ex.Message);
                foreach (string linea in _lineas) sb.AppendLine(linea);
                File.WriteAllText(Path.Combine(Salida, _nombre + "_informe.txt"), sb.ToString());
            }
            Terminar(0);
        }

        // ── LA TABLA DE LA CASA (la misma que VidaTotalDeidad; se recalcula aquí
        //    para que el banco no dependa del número que va a medir) ──
        private static int TablaDeLaCasa219()
        {
            if (Main.expertMode) return 55_860_000;   // maestro también es experto
            return 52_136_000;
        }

        /// <summary>Nace UN dios y mide su vida. Si «despertar» > 0, pone un
        /// grimorio de ese Despertar en la bolsa del muñeco 0 y espera la tabla
        /// + el incremento calculado con las stats VIVAS leídas justo antes de
        /// nacer — las mismas que lee el mod un instante después.</summary>
        private static void NacerYMedir219(string nombre, int tabla, int despertar)
        {
            Player p = Main.player[0];
            Item libro = null;
            if (despertar > 0)
            {
                int eterno = ModContent.ItemType<GrimorioEterno>();
                libro = new Item(); libro.SetDefaults(eterno);
                libro.GetGlobalItem<AlmaEternoGlobalItem>().NivelDespertar = despertar;
                p.inventory[58 - 1] = libro;      // la última ranura de la bolsa (Activo mira HeldItem y LUEGO la bolsa)
            }
            try
            {
                // LO ESPERADO: leído del muñeco VIVO, con la MISMA fórmula del mod
                int vidaJ = p.statLifeMax2, manaJ = p.statManaMax2, defJ = (int)p.statDefense;
                int nivelJ = despertar > 0 ? System.Math.Max(1, despertar) : 1;
                long inc = ((long)vidaJ + manaJ) * defJ / nivelJ;
                int esperada = despertar > 0 ? tabla + (int)inc : tabla;
                int idx = NPC.NewNPC(p.GetSource_FromThis(), (int)p.Center.X, (int)p.Center.Y - 300,
                    ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
                int medida = Main.npc[idx].lifeMax;
                // EL DIOS SE RETIRA SIN PELEAR (el banco mide el nacer, no la pelea)
                Main.npc[idx].active = false;
                Main.npc[idx].life = 0;
                // La tolerancia ±2: las stats VIVAS del muñeco pueden moverse una
                // unidad entre la lectura del banco y la del mod (redondeos del
                // motor); lo que el banco EXIGE es que el incremento esté ahí.
                bool bien = System.Math.Abs(medida - esperada) <= (despertar > 0 ? 2 : 0);
                Comprobar219(nombre + " — la vida del dios", bien,
                    "medida " + medida + " · esperada " + esperada + " (tabla " + tabla + (despertar > 0
                        ? " + incremento " + inc + " = (vida " + vidaJ + " + maná " + manaJ + ") × defensa " + defJ + " ÷ despertar " + despertar
                        : " desnuda — sin grimorio en la sala") + ")");
            }
            catch (Exception ex)
            {
                Comprobar219(nombre + " — la vida del dios", false, ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                p.inventory[58 - 1] = new Item();
            }
        }

        private static void BancoVidaDios219()
        {
            Player p = Main.player[0];
            Registrar("v6.219 · VIDADIOS · el muñeco " + p.name + " · mundo "
                + (Main.expertMode ? "experto" : "normal") + (Main.masterMode ? " (maestro)" : "")
                + (Main.zenithWorld ? " (zenit)" : ""));

            int tabla = TablaDeLaCasa219();

            // A) SIN GRIMORIO: la tabla desnuda (sin portador no hay incremento)
            NacerYMedir219("A (sin grimorio)", tabla, 0);

            // B) CON GRIMORIO DE DESPERTAR 60: la tabla + el incremento del muñeco.
            //    LA DEFENSA DEL MUÑECO: la propiedad Player.statDefense es de solo
            //    lectura y su DefenseStat también (init-only). La casa ya usa
            //    reflexión (Lee217); el CAMPO real del jugador se busca por
            //    reflexión, se hace BOX, se le escribe el backing field
            //    «Positive», y el box vuelve AL CAMPO — la única manera de
            //    cambiar un struct tras una propiedad de solo lectura.
            p.statLifeMax2 = 500; p.statManaMax2 = 200;
            {
                var fp = typeof(Player).GetField("statDefense",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic);
                object caja = fp.GetValue(p);
                foreach (var f2 in caja.GetType().GetFields(
                             System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                    if (f2.Name.Contains("Positive")) { f2.SetValue(caja, 80); break; }
                fp.SetValue(p, caja);
            }
            NacerYMedir219("B (despertar 60)", tabla, 60);

            // C) DOS MUÑECOS: el de Despertar 20 al lado — el dios coge al de 60.
            //    El segundo no tiene stats (vida, maná y defensa a 0): si el dios
            //    lo cogiera a él, la vida volvería a la tabla y el banco lo cantaría.
            Player segundo = Main.player[1];
            segundo.active = true;
            try
            {
                int eterno = ModContent.ItemType<GrimorioEterno>();
                Item libro2 = new Item(); libro2.SetDefaults(eterno);
                libro2.GetGlobalItem<AlmaEternoGlobalItem>().NivelDespertar = 20;
                segundo.inventory[58 - 1] = libro2;
                NacerYMedir219("C (dos portadores: 60 y 20)", tabla, 60);
            }
            finally
            {
                segundo.inventory[58 - 1] = new Item();
                segundo.active = false;
            }
        }

        // ── EL PASO DEL BANCO (lo llama Sistema.Paso cada tick) ──
        private static void PasoVidaDios219()
        {
            if (_v219Cerrado || _tick < 90) return;
            _v219Cerrado = true;
            try { BancoVidaDios219(); }
            catch (Exception ex) { Comprobar219("el banco de la vida del dios termina sin caerse", false, ex.GetType().Name + ": " + ex.Message); }
            CerrarVidaDios219();
        }
    }
}
