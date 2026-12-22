// AethonArnes/V6244.cs — EL BANCO DE LA v6.244: LA CIMA DEL DIOS (solo sandbox; NUNCA se publica).
//
//   modo «cima244»: lo de esta versión, medido con los muñecos del servidor:
//     A) LA PUERTA 120: exige Aethon Sellado ×2, con SU contador (el 6), SU
//        clave y SU miniatura; la puerta 100 no cambió.
//     B) EL CRÉDITO: al morir el dios cobran las pantallas VIVAS (ni el
//        muerto ni el ausente) y la puerta 120 se abre con la segunda muerte.
//     C) EL BOTÍN (A5, regla de la v6.245): las tres geometrías, la mascota Y
//        LA MONTURA para cada jugador activo que no las lleve (una copia
//        independiente por jugador; hasta la v6.244 la montura era UNA sola,
//        para el objetivo del dios); la derrota (la presa cayó) no entrega
//        nada.
//     D) EL RECUERDO SIN CORONA: sus tres formas ya no registran cabeza de
//        jefe ni barra de vida, y conservan la etiqueta interna de clase jefe.
//     E) LOS RELOJES del cazador viajan al dueño (EcoRed 21): el servidor los
//        manda, el cliente los ASIGNA (no los suma) y solo si es el dueño.
//     F) EL ENCUENTRO DE DOS ETERNOS: cinco líneas con las cuentas de CADA
//        uno, una vez por pareja, guardadas en el mundo, sin tocar el avance ajeno.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using AethonMod.Content.Globals;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.NPCs;
using AethonMod.Content.Players;
using AethonMod.Content.Systems;
using AethonMod.Content.Weapons;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const BindingFlags Banderas244 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        private static bool _v244Cerrado;
        private static int _v244Bien, _v244Mal;

        private static void C244(string que, bool bien, string detalle = "")
        {
            _v244Bien += bien ? 1 : 0;
            _v244Mal += bien ? 0 : 1;
            Registrar("[v6.244] CIMA244 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        private static void PasoCima244()
        {
            if (_v244Cerrado || _tick < 120) return;
            _v244Cerrado = true;
            try { BancoCima244(); }
            catch (Exception ex) { C244("el banco de la cima corre sin caerse", false, ex.GetType().Name + ": " + ex.Message); }
            CerrarCima244();
        }

        private static void CerrarCima244()
        {
            Registrar("v6.244 · CIMA244 · RESUMEN: " + (_v244Bien + _v244Mal) + " comprobaciones · BIEN "
                + _v244Bien + " · MAL " + _v244Mal + " · resultado: " + (_v244Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v244Mal == 0 ? 0 : 7);
        }

        // ── LOS MUÑECOS ────────────────────────────────────────────────────────
        // El servidor no tiene clientes: Main.player[1..] son casillas vacías
        // (sus arreglos vienen vacíos y sus ModPlayer también: GetModPlayer
        // muere). El banco las vuelve «jugadores» un instante — como el que
        // monta el juego cuando un cliente se conecta de verdad (new Player) —
        // y les crea sus ModPlayer PROPIOS, uno nuevo de cada clase, amarrado
        // a ese jugador: nada se comparte con el muñeco 0. Al final las apaga.
        private static Player Muneco244(int i, string nombre, bool activo, bool vivo)
        {
            Player p = Main.player[i];
            if (i != 0)
            {
                p = new Player();
                p.whoAmI = i;
                Main.player[i] = p;
                DarModPlayers244(p, Main.player[0]);
            }
            p.name = nombre;
            p.active = activo;
            p.dead = !vivo;
            for (int k = 0; k < 58; k++) p.inventory[k] = new Item();
            return p;
        }

        private static void DarModPlayers244(Player p, Player molde)
        {
            var banderas = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            FieldInfo campoMP = typeof(Player).GetField("modPlayers", banderas);
            if (campoMP == null) throw new MissingFieldException("Player.modPlayers");
            if (campoMP.GetValue(p) is ModPlayer[] ya && ya.Length > 0) return;   // ya tiene los suyos
            if (!(campoMP.GetValue(molde) is ModPlayer[] delMolde) || delMolde.Length == 0)
                throw new InvalidOperationException("el muñeco 0 no tiene ModPlayer que copiar");
            // El jugador de un ModPlayer es su «Entity» (ModPlayer.Player la
            // lee): se amarra por el descriptor de la clase base (un setter
            // interno del motor; la reflexión sí alcanza a escribirlo).
            PropertyInfo propEntidad = null;
            FieldInfo campoRespaldo = null;
            for (Type t = typeof(ModPlayer); t != null && propEntidad == null; t = t.BaseType)
                propEntidad = t.GetProperty("Entity", banderas);
            for (Type t = typeof(ModPlayer); t != null && campoRespaldo == null; t = t.BaseType)
                campoRespaldo = t.GetField("<Entity>k__BackingField", banderas);
            var propios = new ModPlayer[delMolde.Length];
            for (int i = 0; i < delMolde.Length; i++)
            {
                if (delMolde[i] == null) continue;
                ModPlayer nuevo = (ModPlayer)Activator.CreateInstance(delMolde[i].GetType());
                if (propEntidad != null) propEntidad.SetValue(nuevo, p);
                else if (campoRespaldo != null) campoRespaldo.SetValue(nuevo, p);
                else throw new MissingMemberException("ModPlayer.Entity");
                if (!ReferenceEquals(nuevo.Player, p)) throw new InvalidOperationException("el ModPlayer " + nuevo.GetType().Name + " no quedó amarrado a su jugador");
                propios[i] = nuevo;
            }
            campoMP.SetValue(p, propios);
        }

        private static void ApagarMunecos244()
        {
            for (int i = 1; i < 4; i++)
            {
                Player p = Main.player[i];
                for (int k = 0; k < 58; k++) p.inventory[k] = new Item();
                p.active = false;
                p.dead = false;
            }
        }

        /// <summary>A cuántos píxeles se pone a un muñeco para que esté LEJOS
        /// (500 tiles), sin salirse del mundo.</summary>
        private static float Lejos244(Player de)
        {
            float lejos = 8000f;
            if (de.position.X + lejos > Main.maxTilesX * 16f - 2000f) lejos = -lejos;
            return de.position.X + lejos;
        }

        /// <summary>Nace UN dios y lo retira sin pelear: el banco mide el
        /// morir (los ganchos de la muerte), no la pelea.</summary>
        private static NPC NacerDios244(int objetivo)
        {
            Player presa = Main.player[objetivo];
            int idx = NPC.NewNPC(presa.GetSource_FromThis(), (int)presa.Center.X, (int)presa.Center.Y - 300,
                ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), 0, 0f, 0f, 0f, 0);
            if (idx < 0 || idx >= Main.maxNPCs) return null;
            NPC dios = Main.npc[idx];
            dios.active = false;
            dios.life = 0;
            dios.target = objetivo;
            return dios;
        }

        // ── EL BOTÍN ────────────────────────────────────────────────────────────
        private static int Cubo244 => ModContent.ItemType<global::AethonMod.Content.Weapons.Libreria.CuboSolar>();
        private static int Ico244 => ModContent.ItemType<global::AethonMod.Content.Weapons.Libreria.IcosaedroSolar>();
        private static int Dode244 => ModContent.ItemType<global::AethonMod.Content.Weapons.Libreria.DodecaedroSolar>();
        private static int Mascota244 => ModContent.ItemType<global::AethonMod.Content.Items.Llamados.AethonMenor>();
        private static int Montura244 => ModContent.ItemType<global::AethonMod.Content.Mounts.AndarEstelar>();

        private static int[] TodoElBotin244()
        {
            return new[] { Cubo244, Ico244, Dode244, Mascota244, Montura244 };
        }

        private static int EnElSuelo244(params int[] tipos)
        {
            int n = 0;
            for (int i = 0; i < Main.maxItems; i++)
            {
                Item it = Main.item[i];
                if (it == null || !it.active) continue;
                foreach (int t in tipos) if (it.type == t) { n++; break; }
            }
            return n;
        }

        private static void LimpiarElSuelo244()
        {
            int[] tipos = TodoElBotin244();
            for (int i = 0; i < Main.maxItems; i++)
            {
                Item it = Main.item[i];
                if (it == null || !it.active) continue;
                foreach (int t in tipos) if (it.type == t) { it.active = false; break; }
            }
        }

        private static void LimpiarLaBolsa244(Player p)
        {
            for (int k = 0; k < 58; k++) p.inventory[k] = new Item();
        }

        /// <summary>La recogida del juego (Player.GrabItems) no corre en el
        /// servidor; el banco hace de recogida: cada pieza nacida va a la
        /// primera bolsa de la lista que todavía no la lleve.</summary>
        private static void RecogerElBotin244(params Player[] jugadores)
        {
            int[] tipos = TodoElBotin244();
            for (int i = 0; i < Main.maxItems; i++)
            {
                Item it = Main.item[i];
                if (it == null || !it.active) continue;
                bool esDelBotin = false;
                foreach (int t in tipos) if (it.type == t) { esDelBotin = true; break; }
                if (!esDelBotin) continue;
                foreach (Player p in jugadores)
                {
                    if (BolsaCategoria.Tiene(p, it.type)) continue;
                    for (int k = 0; k < 50; k++)
                    {
                        if (!p.inventory[k].IsAir) continue;
                        p.inventory[k] = it;
                        it.active = false;
                        break;
                    }
                    break;
                }
            }
        }

        /// <summary>¿Lleva el jugador las cinco piezas del botín?</summary>
        private static bool LlevaLasCinco244(Player p)
        {
            foreach (int t in TodoElBotin244())
                if (!BolsaCategoria.Tiene(p, t)) return false;
            return true;
        }

        /// <summary>El jugador «pierde» una pieza (la copia de una sola
        /// bolsa): el banco comprueba que la muerte siguiente le devuelve
        /// SOLO lo que le falta.</summary>
        private static void QuitarDeLaBolsa244(Player p, int tipo)
        {
            for (int k = 0; k < 58; k++)
                if (p.inventory[k] != null && p.inventory[k].type == tipo) p.inventory[k] = new Item();
        }

        /// <summary>Cuántas monturas nacidas en el suelo tienen a «dueño»
        /// como el jugador más cercano de la lista (una copia nace a los
        /// pies de su dueño, no donde mira el dios).</summary>
        private static int MonturasPara244(Player dueno, params Player[] candidatos)
        {
            int montura = Montura244, n = 0;
            for (int i = 0; i < Main.maxItems; i++)
            {
                Item it = Main.item[i];
                if (it == null || !it.active || it.type != montura) continue;
                Player masCerca = null;
                float mejor = float.MaxValue;
                foreach (Player p in candidatos)
                {
                    float d = Vector2.Distance(it.position, p.position);
                    if (d < mejor) { mejor = d; masCerca = p; }
                }
                if (masCerca == dueno) n++;
            }
            return n;
        }

        // ── EL BANCO ────────────────────────────────────────────────────────────
        private static void BancoCima244()
        {
            Registrar("[v6.244] CIMA244 · el mundo " + (Main.expertMode ? "experto" : "normal")
                + (Main.masterMode ? " (maestro)" : "") + " · netMode " + Main.netMode + " · dedServ " + Main.dedServ);

            // Los cuatro muñecos del banco
            Player alfa = Muneco244(0, "Alfa", true, true);
            Player beta = Muneco244(1, "Beta", true, true);
            Player gama = Muneco244(2, "Gama", true, false);    // activo pero MUERTO
            Player dalt = Muneco244(3, "Delta", false, true);   // ausente
            var cAlfa = alfa.GetModPlayer<JugadorCazaJefes>();
            var cBeta = beta.GetModPlayer<JugadorCazaJefes>();
            var cGama = gama.GetModPlayer<JugadorCazaJefes>();
            var cDalt = dalt.GetModPlayer<JugadorCazaJefes>();

            try
            {
                Puerta244();
                Credito244(alfa, beta, gama, dalt, cAlfa, cBeta, cGama, cDalt);
                Botin244(alfa, beta, gama);
                Recuerdo244(alfa);
                Relojes244(alfa, cAlfa);
                Encuentro244(alfa, beta, gama);
            }
            finally
            {
                ApagarMunecos244();
                LimpiarElSuelo244();
                for (int i = 0; i < 4; i++)
                {
                    JugadorCazaJefes c = Main.player[i].GetModPlayer<JugadorCazaJefes>();
                    c.VecesMoonLord = 0; c.VecesEmperatriz = 0; c.VecesAethon = 0; c.VecesAethonSellado = 0;
                    c.PuertasPagas.Clear();
                }
                ModContent.GetInstance<EncuentroDeEternosSistema>().ClearWorld();
            }
        }

        // ── A) LA PUERTA 120 ────────────────────────────────────────────────────
        private static void Puerta244()
        {
            var cima = DespertarGrimorio.JefeDeNivel(120);
            C244("la puerta 120 tiene jefe", cima != null);
            if (cima == null) return;
            DespertarGrimorio.JefeDelCamino j = cima.Value;
            C244("la puerta 120 exige a Aethon Sellado (clave nueva)", j.Clave == "Mods.AethonMod.Despertar.JefeAethonSellado", j.Clave);
            C244("la puerta 120 lo exige dos veces", j.Veces == 2, "veces " + j.Veces);
            C244("la puerta 120 lee su propio contador (el 6)", j.Contador == 6, "contador " + j.Contador);
            C244("la miniatura de la puerta 120 es Aethon Sellado",
                j.Miniatura == ModContent.NPCType<global::AethonMod.Content.NPCs.AethonSellado>(), "miniatura " + j.Miniatura);
            string texto = Language.GetTextValue(j.Clave);
            C244("la clave nueva tiene nombre en el idioma del servidor",
                !string.IsNullOrEmpty(texto) && texto != j.Clave && !texto.StartsWith("Mods."), texto);

            var cien = DespertarGrimorio.JefeDeNivel(100);
            C244("la puerta 100 sigue siendo la cima compuesta del Recuerdo (sin cambiar)",
                cien != null && cien.Value.Contador == 3 && cien.Value.Clave == "Mods.AethonMod.Despertar.JefeAethon",
                cien == null ? "sin fila 100" : "contador " + cien.Value.Contador + " · " + cien.Value.Clave);
        }

        // ── B) EL CRÉDITO ───────────────────────────────────────────────────────
        private static void Credito244(Player alfa, Player beta, Player gama, Player dalt,
            JugadorCazaJefes cAlfa, JugadorCazaJefes cBeta, JugadorCazaJefes cGama, JugadorCazaJefes cDalt)
        {
            cAlfa.VecesAethonSellado = 0; cBeta.VecesAethonSellado = 0; cGama.VecesAethonSellado = 0; cDalt.VecesAethonSellado = 0;
            cAlfa.VecesAethon = 0; cAlfa.VecesMoonLord = 0; cAlfa.VecesEmperatriz = 0;

            NPC dios = NacerDios244(0);
            C244("el dios nace para el banco", dios != null);
            if (dios == null) return;

            var regla = new CazaJefesGlobalNPC();
            regla.OnKill(dios);   // la PRIMERA muerte: la regla de la casa, la misma que llama el juego al morir
            C244("primera muerte: el vivo de la pantalla cobra", cAlfa.VecesAethonSellado == 1, "Alfa " + cAlfa.VecesAethonSellado);
            C244("primera muerte: el segundo vivo también cobra", cBeta.VecesAethonSellado == 1, "Beta " + cBeta.VecesAethonSellado);
            C244("primera muerte: el muerto no cobra", cGama.VecesAethonSellado == 0, "Gama " + cGama.VecesAethonSellado);
            C244("primera muerte: el ausente no cobra", cDalt.VecesAethonSellado == 0, "Delta " + cDalt.VecesAethonSellado);
            C244("con una sola derrota la puerta 120 sigue cerrada", !DespertarGrimorio.JefeYaCaido(alfa, 120));
            C244("la puerta 120 manda al que no ha matado al dios", !DespertarGrimorio.JefeYaCaido(gama, 120));

            regla.OnKill(dios);   // la SEGUNDA muerte
            C244("segunda muerte: Alfa va por 2", cAlfa.VecesAethonSellado == 2, "Alfa " + cAlfa.VecesAethonSellado);
            C244("segunda muerte: la puerta 120 se abre", DespertarGrimorio.JefeYaCaido(alfa, 120));
            C244("segunda muerte: el muerto sigue sin cobrar", cGama.VecesAethonSellado == 0, "Gama " + cGama.VecesAethonSellado);
            C244("el contador del dios no toca los demás relojes del cazador",
                cAlfa.VecesAethon == 0 && cAlfa.VecesMoonLord == 0 && cAlfa.VecesEmperatriz == 0,
                "recuerdo " + cAlfa.VecesAethon + " · ml " + cAlfa.VecesMoonLord + " · eol " + cAlfa.VecesEmperatriz);
        }

        // ── C) EL BOTÍN ─────────────────────────────────────────────────────────
        private static void Botin244(Player alfa, Player beta, Player gama)
        {
            int cubo = Cubo244, ico = Ico244, dode = Dode244, mascota = Mascota244, montura = Montura244;
            C244("las cinco piezas del botín existen en el mod", cubo > 0 && ico > 0 && dode > 0 && mascota > 0 && montura > 0,
                "cubo " + cubo + " · icosaedro " + ico + " · dodecaedro " + dode + " · mascota " + mascota + " · montura " + montura);
            try
            {
                // CASO 1 — UN SOLO JUGADOR VIVO
                beta.active = false; gama.active = false;
                LimpiarElSuelo244(); LimpiarLaBolsa244(alfa);
                NPC d1 = NacerDios244(0);
                ((AethonSellado)d1.ModNPC).OnKill();
                C244("un jugador: nace un Cubo Solar", EnElSuelo244(cubo) == 1, "en el suelo " + EnElSuelo244(cubo));
                C244("un jugador: nace un Icosaedro Solar", EnElSuelo244(ico) == 1, "en el suelo " + EnElSuelo244(ico));
                C244("un jugador: nace un Dodecaedro Solar", EnElSuelo244(dode) == 1, "en el suelo " + EnElSuelo244(dode));
                C244("un jugador: nace la mascota Pequeño Recuerdo de Aethon", EnElSuelo244(mascota) == 1, "en el suelo " + EnElSuelo244(mascota));
                C244("un jugador: nace la montura Andar Estelar (el dios lo miraba)", EnElSuelo244(montura) == 1, "en el suelo " + EnElSuelo244(montura));
                RecogerElBotin244(alfa);
                C244("tras recogerlo, el jugador lleva las cinco piezas",
                    BolsaCategoria.Tiene(alfa, cubo) && BolsaCategoria.Tiene(alfa, ico) && BolsaCategoria.Tiene(alfa, dode)
                    && BolsaCategoria.Tiene(alfa, mascota) && BolsaCategoria.Tiene(alfa, montura));
                NPC d1b = NacerDios244(0);
                ((AethonSellado)d1b.ModNPC).OnKill();
                C244("la muerte siguiente no duplica lo que ya se lleva", EnElSuelo244(cubo, ico, dode, mascota, montura) == 0,
                    "en el suelo " + EnElSuelo244(cubo, ico, dode, mascota, montura));

                // CASO 2 — DOS JUGADORES: el dios mira a Beta, que está lejos.
                //         Regla de la v6.245: cada jugador recibe SU copia.
                beta.active = true; beta.dead = false;
                gama.active = false;                       // Gama no está en la sala (su caso es el siguiente)
                beta.position = new Vector2(Lejos244(alfa), alfa.position.Y);
                LimpiarElSuelo244(); LimpiarLaBolsa244(alfa); LimpiarLaBolsa244(beta);
                NPC d2 = NacerDios244(1);
                ((AethonSellado)d2.ModNPC).OnKill();
                C244("dos jugadores: cada geometría nace dos veces (una por cabeza)",
                    EnElSuelo244(cubo) == 2 && EnElSuelo244(ico) == 2 && EnElSuelo244(dode) == 2,
                    "cubo " + EnElSuelo244(cubo) + " · icosaedro " + EnElSuelo244(ico) + " · dodecaedro " + EnElSuelo244(dode));
                C244("dos jugadores: la mascota nace dos veces", EnElSuelo244(mascota) == 2, "en el suelo " + EnElSuelo244(mascota));
                C244("dos jugadores: la montura nace dos veces (una copia por cabeza)", EnElSuelo244(montura) == 2, "en el suelo " + EnElSuelo244(montura));
                C244("cada montura nace a los pies de su dueño (una para Alfa y otra para Beta)",
                    MonturasPara244(alfa, alfa, beta) == 1 && MonturasPara244(beta, alfa, beta) == 1,
                    "para Alfa " + MonturasPara244(alfa, alfa, beta) + " · para Beta " + MonturasPara244(beta, alfa, beta));
                RecogerElBotin244(alfa, beta);
                C244("tras recoger, los DOS jugadores llevan las cinco piezas cada uno",
                    LlevaLasCinco244(alfa) && LlevaLasCinco244(beta),
                    "Alfa " + LlevaLasCinco244(alfa) + " · Beta " + LlevaLasCinco244(beta));
                NPC d2b = NacerDios244(1);
                ((AethonSellado)d2b.ModNPC).OnKill();
                C244("cuando los dos lo llevan todo, la muerte no entrega nada",
                    EnElSuelo244(cubo, ico, dode, mascota, montura) == 0, "en el suelo " + EnElSuelo244(cubo, ico, dode, mascota, montura));
                QuitarDeLaBolsa244(beta, montura);        // Beta perdió SOLO la montura
                NPC d2c = NacerDios244(1);
                ((AethonSellado)d2c.ModNPC).OnKill();
                C244("a cada jugador solo lo que le falta: nace la montura de Beta, y solo la suya",
                    EnElSuelo244(cubo, ico, dode, mascota) == 0 && EnElSuelo244(montura) == 1
                    && MonturasPara244(beta, alfa, beta) == 1,
                    "geometrías y mascota " + EnElSuelo244(cubo, ico, dode, mascota) + " · montura " + EnElSuelo244(montura)
                    + " · para Beta " + MonturasPara244(beta, alfa, beta));
                RecogerElBotin244(alfa, beta);

                // CASO 3 — QUIEN CAYÓ EN LA PELEA TAMBIÉN RECIBE SU PARTE
                //         (le espera donde cayó, las cinco piezas)
                gama.active = true;
                gama.position = alfa.position;
                LimpiarElSuelo244(); LimpiarLaBolsa244(gama);
                NPC d3 = NacerDios244(0);
                ((AethonSellado)d3.ModNPC).OnKill();
                C244("quien cayó en la pelea recibe las geometrías y la mascota",
                    EnElSuelo244(cubo) == 1 && EnElSuelo244(ico) == 1 && EnElSuelo244(dode) == 1 && EnElSuelo244(mascota) == 1,
                    "cubo " + EnElSuelo244(cubo) + " · mascota " + EnElSuelo244(mascota));
                C244("quien cayó en la pelea también recibe SU montura", EnElSuelo244(montura) == 1, "en el suelo " + EnElSuelo244(montura));
                RecogerElBotin244(gama);
                C244("tras recoger, quien cayó lleva las cinco piezas", LlevaLasCinco244(gama), "Gama " + LlevaLasCinco244(gama));

                // CASO 4 — LA MONTURA ES UNA COPIA POR JUGADOR: va a quien NO
                //         la lleva, aunque el dios mire a otro (Alfa ya la lleva;
                //         Gama, lejos, perdió la suya)
                beta.active = false;                        // Beta se va: quedan Alfa y Gama
                gama.dead = false;
                gama.position = new Vector2(Lejos244(alfa), alfa.position.Y);
                QuitarDeLaBolsa244(gama, montura);
                LimpiarElSuelo244();
                NPC d4 = NacerDios244(0);                  // el dios mira a Alfa
                ((AethonSellado)d4.ModNPC).OnKill();
                C244("quien ya lleva la montura no recibe otra aunque el dios lo mire: la copia va a quien no la lleva",
                    EnElSuelo244(montura) == 1 && MonturasPara244(gama, alfa, gama) == 1,
                    "en el suelo " + EnElSuelo244(montura) + " · para Gama " + MonturasPara244(gama, alfa, gama));
                C244("esa copia no repite las piezas que Gama ya lleva", EnElSuelo244(cubo, ico, dode, mascota) == 0,
                    "geometrías y mascota " + EnElSuelo244(cubo, ico, dode, mascota));
                RecogerElBotin244(alfa, gama);
                NPC d5 = NacerDios244(2);                  // el dios mira a Gama
                ((AethonSellado)d5.ModNPC).OnKill();
                C244("cuando todos la llevan, la muerte no entrega montura", EnElSuelo244(montura) == 0, "en el suelo " + EnElSuelo244(montura));

                // CASO 5 — LA DERROTA NO ES VICTORIA: la presa cayó y el dios se
                //         disolvió sin morir por daño → sin botín
                LimpiarElSuelo244(); LimpiarLaBolsa244(gama);
                NPC d6 = NacerDios244(2);
                FieldInfo bandera = typeof(AethonSellado).GetField("_cayoLaPresa", Banderas244);
                C244("la bandera de la derrota existe en el dios", bandera != null);
                if (bandera != null)
                {
                    bandera.SetValue(d6.ModNPC, true);
                    ((AethonSellado)d6.ModNPC).OnKill();
                    C244("si la presa cayó, el dios no entrega nada", EnElSuelo244(cubo, ico, dode, mascota, montura) == 0,
                        "en el suelo " + EnElSuelo244(cubo, ico, dode, mascota, montura));
                }

                beta.active = true; beta.dead = false;
                gama.dead = true;
                LimpiarElSuelo244();
            }
            catch (Exception ex)
            {
                C244("el bloque del botín corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
            }
        }

        // ── D) EL RECUERDO SIN CORONA ───────────────────────────────────────────
        private static void Recuerdo244(Player alfa)
        {
            string textura = "AethonMod/Content/NPCs/AethonRecuerdo_Head_Boss";
            C244("la cabeza de jefe del Recuerdo ya no está registrada", NPCHeadLoader.GetBossHeadSlot(textura) == -1,
                "slot " + NPCHeadLoader.GetBossHeadSlot(textura));
            string[] formas = { "Aethon Recuerdo", "Aethon Recuerdo Oscuro", "Aethon Recuerdo Completo" };
            int[] tipos = {
                ModContent.NPCType<AethonRecuerdo>(), ModContent.NPCType<AethonRecuerdoOscuro>(), ModContent.NPCType<AethonRecuerdoCompleto>() };
            for (int f = 0; f < tipos.Length; f++)
            {
                try
                {
                    int idx = NPC.NewNPC(alfa.GetSource_FromThis(), (int)alfa.Center.X, (int)alfa.Center.Y - 300, tipos[f], 0, 0f, 0f, 0f, 0);
                    if (idx < 0 || idx >= Main.maxNPCs) { C244(formas[f] + ": nace para el banco", false, "sin hueco en el mundo"); continue; }
                    NPC n = Main.npc[idx];
                    n.active = false; n.life = 0;
                    C244(formas[f] + ": sin cabeza de jefe", n.GetBossHeadTextureIndex() == -1, "índice " + n.GetBossHeadTextureIndex());
                    C244(formas[f] + ": sin barra de vida propia", n.BossBar == null, n.BossBar == null ? "sin barra" : "con barra");
                    C244(formas[f] + ": conserva la etiqueta interna de clase jefe", n.boss, "boss " + n.boss);
                }
                catch (Exception ex)
                {
                    C244(formas[f] + ": nace sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        // ── E) LOS RELOJES DEL CAZADOR VIAJAN AL DUEÑO ──────────────────────────
        private static byte[] MensajeDeRelojes244(byte aQuien, int ml, int eol, int recuerdo, int dios)
        {
            using (var flujo = new MemoryStream())
            {
                using (var escritor = new BinaryWriter(flujo, System.Text.Encoding.UTF8, true))
                {
                    escritor.Write(EcoRed.MsgRelojesDeCaza);
                    escritor.Write(aQuien);
                    escritor.Write(ml); escritor.Write(eol); escritor.Write(recuerdo); escritor.Write(dios);
                }
                return flujo.ToArray();
            }
        }

        private static void Relojes244(Player alfa, JugadorCazaJefes cAlfa)
        {
            cAlfa.CopiarRelojes(7, 3, 1, 2);
            C244("la copia de los relojes asigna los cuatro", cAlfa.VecesMoonLord == 7 && cAlfa.VecesEmperatriz == 3
                && cAlfa.VecesAethon == 1 && cAlfa.VecesAethonSellado == 2,
                "ml " + cAlfa.VecesMoonLord + " · eol " + cAlfa.VecesEmperatriz + " · recuerdo " + cAlfa.VecesAethon + " · dios " + cAlfa.VecesAethonSellado);
            cAlfa.CopiarRelojes(7, 3, 1, 2);
            C244("recibir la copia otra vez no suma (es idempotente)", cAlfa.VecesAethonSellado == 2 && cAlfa.VecesMoonLord == 7);
            cAlfa.CopiarRelojes(5000, -5, 0, 0);
            C244("la copia respeta los topes (0..999)", cAlfa.VecesMoonLord == 999 && cAlfa.VecesEmperatriz == 0,
                "ml " + cAlfa.VecesMoonLord + " · eol " + cAlfa.VecesEmperatriz);
            cAlfa.CopiarRelojes(7, 3, 1, 2);

            // EL CAMINO DE RED, de verdad: el mensaje 21 tal como lo escribe el
            // servidor, leído por la MISMA función que usa el juego — con el
            // banco prestando al servidor un instante el modo de red del cliente.
            int redVieja = Main.netMode, miViejo = Main.myPlayer;
            try
            {
                cAlfa.CopiarRelojes(0, 0, 0, 0);
                JugadorCazaJefes cBeta = Main.player[1].GetModPlayer<JugadorCazaJefes>();
                cBeta.CopiarRelojes(0, 0, 0, 0);
                Main.netMode = NetmodeID.MultiplayerClient;
                Main.myPlayer = 1;                     // «mi jugador» es Beta
                using (var lector = new BinaryReader(new MemoryStream(MensajeDeRelojes244(1, 11, 4, 2, 5))))
                    EcoRed.Recibir(lector, -1);
                C244("red: el dueño recibe los cuatro relojes del servidor",
                    cBeta.VecesMoonLord == 11 && cBeta.VecesEmperatriz == 4 && cBeta.VecesAethon == 2 && cBeta.VecesAethonSellado == 5,
                    "ml " + cBeta.VecesMoonLord + " · eol " + cBeta.VecesEmperatriz + " · recuerdo " + cBeta.VecesAethon + " · dios " + cBeta.VecesAethonSellado);

                // Un mensaje 21 que va a OTRO jugador: se lee y se descarta
                using (var lector = new BinaryReader(new MemoryStream(MensajeDeRelojes244(9, 1, 1, 1, 1))))
                    EcoRed.Recibir(lector, -1);
                C244("red: un mensaje 21 ajeno se descarta sin tocar los relojes",
                    cBeta.VecesMoonLord == 11 && cBeta.VecesAethonSellado == 5,
                    "ml " + cBeta.VecesMoonLord + " · dios " + cBeta.VecesAethonSellado);
                C244("red: quien no es el dueño no cambia (Alfa sigue a cero)",
                    cAlfa.VecesMoonLord == 0 && cAlfa.VecesAethonSellado == 0,
                    "ml " + cAlfa.VecesMoonLord + " · dios " + cAlfa.VecesAethonSellado);
            }
            catch (Exception ex)
            {
                C244("el camino de red de los relojes corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                Main.netMode = redVieja; Main.myPlayer = miViejo;
            }
            cAlfa.CopiarRelojes(7, 3, 1, 2);

            // EL SERVIDOR MANDA SUS RELOJES: sin clientes no hay a quién enviar,
            // pero la función no debe caerse
            try
            {
                EcoRed.AvisarRelojesDeCaza(alfa);
                C244("el servidor avisa los relojes sin caerse (sin clientes conectados)", true);
            }
            catch (Exception ex)
            {
                C244("el servidor avisa los relojes sin caerse (sin clientes conectados)", false, ex.GetType().Name + ": " + ex.Message);
            }
        }

        // ── F) EL ENCUENTRO DE DOS ETERNOS ──────────────────────────────────────
        private static void MedioSegundo244(EncuentroDeEternosSistema sistema)
        {
            for (int i = 0; i < 30; i++) sistema.PostUpdateWorld();   // el gancho del juego, 30 ticks
        }

        private static void Encuentro244(Player alfa, Player beta, Player gama)
        {
            var sistema = ModContent.GetInstance<EncuentroDeEternosSistema>();
            int eterno = ModContent.ItemType<GrimorioEterno>();
            var fAlfa = alfa.GetModPlayer<JugadorDeFragmentos>();
            var fBeta = beta.GetModPlayer<JugadorDeFragmentos>();
            var fGama = gama.GetModPlayer<JugadorDeFragmentos>();
            var cAlfa = alfa.GetModPlayer<JugadorCazaJefes>();
            var cBeta = beta.GetModPlayer<JugadorCazaJefes>();
            try
            {
                sistema.ClearWorld();
                C244("mundo sin saludos previos: nadie se ha saludado",
                    EncuentroDeEternosSistema.ParejasSaludadas() == 0 && !EncuentroDeEternosSistema.SeSaludaron("Alfa", "Beta"),
                    "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());

                // EL AVANCE DE CADA UNO (distinto y hecho a mano)
                fAlfa.CronicaJefes = new List<int> { 4, 13, 50 };
                fAlfa.JefesDevorados = new List<int> { 4, 50 };
                fBeta.CronicaJefes = new List<int>();
                fBeta.JefesDevorados = new List<int> { 113 };
                fGama.CronicaJefes = new List<int> { 113 };
                fGama.JefesDevorados = new List<int>();
                cAlfa.PuertasPagas.Clear();
                foreach (int puerta in new[] { 3, 5, 8, 10, 100 }) cAlfa.PuertasPagas.Add(puerta);
                cBeta.PuertasPagas.Clear();
                cAlfa.CopiarRelojes(7, 3, 1, 2);        // el dios: 2 derribos
                cBeta.CopiarRelojes(0, 0, 0, 0);

                Item libroAlfa = new Item(); libroAlfa.SetDefaults(eterno);
                libroAlfa.GetGlobalItem<AlmaEternoGlobalItem>().NivelDespertar = 87;
                Item libroBeta = new Item(); libroBeta.SetDefaults(eterno);
                libroBeta.GetGlobalItem<AlmaEternoGlobalItem>().NivelDespertar = 120;
                alfa.inventory[0] = libroAlfa;          // despertar 87
                beta.inventory[0] = libroBeta;          // despertar 120
                C244("lleva un Eterno: quien tiene el libro",
                    EncuentroDeEternosSistema.LlevaUnEterno(alfa) == 1 && EncuentroDeEternosSistema.LlevaUnEterno(gama) == 0,
                    "Alfa " + EncuentroDeEternosSistema.LlevaUnEterno(alfa) + " · Gama " + EncuentroDeEternosSistema.LlevaUnEterno(gama));

                // LAS CIFRAS DE CADA UNO
                object[] aA = EncuentroDeEternosSistema.ArgumentosDeLaLinea(alfa);
                object[] aB = EncuentroDeEternosSistema.ArgumentosDeLaLinea(beta);
                C244("la línea de Alfa trae SU crónica (3), SU despertar (87) y SUS devorados (2)",
                    (string)aA[0] == "Alfa" && (int)aA[1] == 3 && (int)aA[2] == 87 && (int)aA[3] == 2,
                    "crónica " + aA[1] + " · despertar " + aA[2] + " · devorados " + aA[3]);
                C244("la línea de Beta trae SU crónica (0), SU despertar (120) y SUS devorados (1)",
                    (string)aB[0] == "Beta" && (int)aB[1] == 0 && (int)aB[2] == 120 && (int)aB[3] == 1,
                    "crónica " + aB[1] + " · despertar " + aB[2] + " · devorados " + aB[3]);
                object[] kA = EncuentroDeEternosSistema.ArgumentosDeLaCuriosidad(alfa);
                object[] kB = EncuentroDeEternosSistema.ArgumentosDeLaCuriosidad(beta);
                C244("la curiosidad de Alfa trae SUS puertas (5) y SUS derribos del dios (2)",
                    (int)kA[1] == 5 && (int)kA[2] == 2 && (int)kA[3] >= 0 && (int)kA[3] <= 100,
                    "puertas " + kA[1] + " · dios " + kA[2] + " · hambre " + kA[3]);
                C244("la curiosidad de Beta trae las suyas (0 puertas, 0 derribos)",
                    (int)kB[1] == 0 && (int)kB[2] == 0, "puertas " + kB[1] + " · dios " + kB[2]);

                // EL DIÁLOGO COMPLETO
                string[] dialogo = EncuentroDeEternosSistema.ComponerDialogo(alfa, beta);
                C244("el diálogo tiene cinco líneas", dialogo != null && dialogo.Length == 5, "líneas " + (dialogo == null ? 0 : dialogo.Length));
                if (dialogo != null && dialogo.Length == 5)
                {
                    bool sinClaves = true;
                    foreach (string linea in dialogo) if (linea.Contains("Mods.AethonMod") || linea.Contains("{")) sinClaves = false;
                    C244("ninguna línea queda con la clave o el hueco sin rellenar", sinClaves, dialogo[0]);
                    C244("el saludo nombra a los dos Eternos", dialogo[0].Contains("Alfa") && dialogo[0].Contains("Beta"), dialogo[0]);
                    C244("la línea de Alfa es la de Alfa", dialogo[1] == Language.GetTextValue("Mods.AethonMod.EncuentroEterno.Linea", aA), dialogo[1]);
                    C244("la curiosidad de Alfa es la de Alfa", dialogo[2] == Language.GetTextValue("Mods.AethonMod.EncuentroEterno.Curiosidad", kA), dialogo[2]);
                    C244("la línea de Beta es la de Beta", dialogo[3] == Language.GetTextValue("Mods.AethonMod.EncuentroEterno.Linea", aB), dialogo[3]);
                    C244("cada uno cuenta lo suyo (las dos líneas no son la misma)", dialogo[1] != dialogo[3]);
                }

                // EL CAMINO REAL: el servidor mira cada medio segundo. El banco
                // llama al mismo gancho con los dos Eternos pegados.
                beta.position = alfa.position;
                beta.dead = false; beta.active = true;
                gama.position = new Vector2(Lejos244(alfa), alfa.position.Y);
                MedioSegundo244(sistema);
                C244("a medio segundo de estar cerca, la pareja queda saludada",
                    EncuentroDeEternosSistema.SeSaludaron("Alfa", "Beta") && EncuentroDeEternosSistema.ParejasSaludadas() == 1,
                    "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());
                C244("el saludo no depende del orden de los nombres", EncuentroDeEternosSistema.SeSaludaron("Beta", "Alfa"));
                MedioSegundo244(sistema);
                MedioSegundo244(sistema);
                C244("seguir cerca no repite el saludo (una vez por pareja)", EncuentroDeEternosSistema.ParejasSaludadas() == 1,
                    "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());

                // LEJOS NO SE SALUDAN: Gama, con libro, a 500 tiles
                Item libroGama = new Item(); libroGama.SetDefaults(eterno);
                gama.inventory[0] = libroGama;
                gama.active = true; gama.dead = false;
                MedioSegundo244(sistema);
                C244("lejos no se saludan (Gama está a 500 tiles)",
                    !EncuentroDeEternosSistema.SeSaludaron("Alfa", "Gama") && EncuentroDeEternosSistema.ParejasSaludadas() == 1,
                    "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());

                // PEGADO, PERO SIN LIBRO: no es un Eterno
                gama.position = alfa.position;
                gama.inventory[0] = new Item();
                MedioSegundo244(sistema);
                C244("quien no lleva el grimorio no entra en el encuentro",
                    !EncuentroDeEternosSistema.SeSaludaron("Alfa", "Gama") && EncuentroDeEternosSistema.ParejasSaludadas() == 1,
                    "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());

                // CON LIBRO PERO MUERTO: no habla
                gama.inventory[0] = libroGama;
                gama.dead = true;
                MedioSegundo244(sistema);
                C244("un Eterno muerto no habla",
                    !EncuentroDeEternosSistema.SeSaludaron("Alfa", "Gama") && EncuentroDeEternosSistema.ParejasSaludadas() == 1,
                    "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());

                // LA TERCERA PAREJA: Gama vivo y pegado a Alfa; Beta lejos
                gama.dead = false;
                beta.position = new Vector2(Lejos244(alfa), alfa.position.Y);
                MedioSegundo244(sistema);
                C244("cada pareja se saluda por separado (Alfa–Gama sí; Beta–Gama aún no)",
                    EncuentroDeEternosSistema.SeSaludaron("Alfa", "Gama") && !EncuentroDeEternosSistema.SeSaludaron("Beta", "Gama")
                    && EncuentroDeEternosSistema.ParejasSaludadas() == 2, "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());

                // EL AVANCE DE NADIE CAMBIA (la regla del usuario: los grimorios
                // no se relacionan entre sí)
                C244("el diálogo no toca el avance de nadie",
                    fAlfa.CronicaJefes.Count == 3 && fAlfa.JefesDevorados.Count == 2
                    && fBeta.CronicaJefes.Count == 0 && fBeta.JefesDevorados.Count == 1
                    && fGama.CronicaJefes.Count == 1 && fGama.JefesDevorados.Count == 0
                    && cAlfa.PuertasPagas.Count == 5 && cBeta.PuertasPagas.Count == 0
                    && cAlfa.VecesAethonSellado == 2 && cBeta.VecesAethonSellado == 0
                    && libroAlfa.GetGlobalItem<AlmaEternoGlobalItem>().NivelDespertar == 87
                    && libroBeta.GetGlobalItem<AlmaEternoGlobalItem>().NivelDespertar == 120
                    && libroGama.GetGlobalItem<AlmaEternoGlobalItem>().NivelDespertar == 0,
                    "Alfa " + fAlfa.CronicaJefes.Count + "/" + fAlfa.JefesDevorados.Count + " · Beta " + fBeta.CronicaJefes.Count + "/"
                    + fBeta.JefesDevorados.Count + " · Gama " + fGama.CronicaJefes.Count + "/" + fGama.JefesDevorados.Count);

                // LA PERSISTENCIA: el guardado del mundo se lleva la lista
                var tag = new TagCompound();
                sistema.SaveWorldData(tag);
                sistema.ClearWorld();
                C244("mundo limpio: nadie se ha saludado",
                    EncuentroDeEternosSistema.ParejasSaludadas() == 0 && !EncuentroDeEternosSistema.SeSaludaron("Alfa", "Beta"));
                sistema.LoadWorldData(tag);
                C244("el guardado del mundo devuelve las parejas saludadas",
                    EncuentroDeEternosSistema.ParejasSaludadas() == 2 && EncuentroDeEternosSistema.SeSaludaron("Alfa", "Beta")
                    && EncuentroDeEternosSistema.SeSaludaron("Gama", "Alfa") && !EncuentroDeEternosSistema.SeSaludaron("Beta", "Gama"));

                // EL TOPE: la lista no crece para siempre
                sistema.ClearWorld();
                int tope = EncuentroDeEternosSistema.TopeParejas;
                for (int i = 0; i < tope + 40; i++) EncuentroDeEternosSistema.RegistrarSaludo("J" + i, "Alfa");
                C244("la lista respeta el tope y suelta lo más viejo",
                    EncuentroDeEternosSistema.ParejasSaludadas() == tope
                    && !EncuentroDeEternosSistema.SeSaludaron("J0", "Alfa") && EncuentroDeEternosSistema.SeSaludaron("J" + (tope + 39), "Alfa"),
                    "parejas " + EncuentroDeEternosSistema.ParejasSaludadas());
                sistema.ClearWorld();
            }
            catch (Exception ex)
            {
                C244("el bloque del encuentro corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                alfa.inventory[0] = new Item();
                beta.inventory[0] = new Item();
                gama.inventory[0] = new Item();
                sistema.ClearWorld();
            }
        }
    }
}
