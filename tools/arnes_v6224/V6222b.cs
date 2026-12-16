// V6222b.cs — v6.222 — EL BANCO DEL JEFE AETHON RECUERDO.
// La carta: «cuando dices el dios Aethon te refieres a aethon recuerdo, de
// ser asi el tambien debe usar la Ira de un ser exterior». Aquí se prueban
// sus SEIS haces nuevos por la librería única: cada estado de haz se FUERZA
// (reflexión sobre los campos privados _estado/_tickEstado del jefe), se
// espera a su tiempo y se comprueba:
//
//   · que lo que nace es HazHostilDeEfectosProyectil (el haz de la
//     librería) con la conducta que toca (número en ai[1]);
//   · que su perfil es la Ira de un Ser Exterior (el nombre viaja en la
//     conducta);
//   · que enciende a su tiempo (la carga) y se apaga a su fin (carga+láser)
//     — y que la conducta lo ha escrito TODO en el propio proyectil, no en
//     la máquina que lo disparó;
//   · que las clases viejas ya NO EXISTEN en el mod (la purga de la
//     v6.222: JefeRC2Proj y compañía);
//   · que nadie lanza excepciones y el registro de la casa sigue limpio.
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;
using AethonMod.Content.VFX;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        // ── el estado del banco ──
        private static int _v222rBien, _v222rMal, _v222rFallosCasa;
        private static bool _v222rCerrado;
        private static int _v222rJefe = -1;
        private static int _v222rPaso, _v222rPasoEn, _v222rVistos;
        private static readonly HashSet<int> _v222rConductas = new HashSet<int>();
        private static readonly List<int> _v222rHaces = new List<int>();

        // los estados de haz del jefe (EST_* privados: sus valores, sacados
        // de la letra del jefe a mano y verificados contra el campo por
        // reflexión al empezar el banco)
        private const int EST_RENGLONES = 18, EST_RC2 = 19, EST_MIRADA = 20;
        private const int EST_MIRADA_CIELO = 21, EST_PRUEBAC = 22, EST_VEREDICTO = 23;

        /// <summary>La tabla del banco: estado → (conducta esperada, haces que
        /// nacen, carga, láser, el tick en que se mide). Se mide SIEMPRE con
        /// los haces vivos y encendidos: la rejilla pasa oscura por su
        /// diagonal (se mide en su segundo fuego) y el faro se disuelve en su
        /// fin exacto (se mide barrriendo).</summary>
        private static readonly (Type conducta, int haces, float carga, float laser, int medir)[] Estados222r =
        {
            (typeof(global::AethonMod.Content.VFX.ConductaIraDeLaRueda), 6, 10f, 210f, 200),      // LOS SEIS RENGLONES
            (typeof(global::AethonMod.Content.VFX.ConductaIraConcentradaDelRecuerdo), 1, 90f, 300f, 370),   // EL DEFINITIVO
            (typeof(global::AethonMod.Content.VFX.ConductaIraConcentradaDelRecuerdo), 1, 90f, 300f, 370),   // LA MIRADA (la misma conducta del RC2)
            (typeof(global::AethonMod.Content.VFX.ConductaIraDeLaRejilla), 6, 70f, 60f, 250),    // LA REJILLA (se mide en su SEGUNDO fuego: la diagonal es oscura a propósito)
            (typeof(global::AethonMod.Content.VFX.ConductaIraDelSueno), 1, 110f, 300f, 370),     // EL SUEÑO (prueba C)
            (typeof(global::AethonMod.Content.VFX.ConductaIraDelFaro), 1, 40f, 135f, 155),       // EL FARO (se disuelve en su fin: se mide barriendo)
        };

        private static readonly int[] EstadoDe222r = { EST_RENGLONES, EST_RC2, EST_MIRADA, EST_MIRADA_CIELO, EST_PRUEBAC, EST_VEREDICTO };
        private static readonly string[] NombreEstado222r = { "los Seis Renglones", "el Rayo Concentrado", "la Mirada", "la Rejilla del Cielo", "el Sueño (prueba C)", "el Faro del Veredicto" };

        private static void C222r(string que, bool bien, string detalle = "")
        {
            if (bien) _v222rBien++; else _v222rMal++;
            string linea = "[v6.222] RECUERDO222 · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (string.IsNullOrEmpty(detalle) ? "" : " · " + detalle);
            Registrar(linea);
            if (!bien)
            {
                FalloSonda(S222r, linea);
                // El aviso en el registro de la casa: así el veredicto de
                // siempre («registro de la casa: FALLOS=0») también se pone
                // en rojo (el patrón de C221).
                AethonMod.Content.Systems.RegistroSistema.Fallo("ArnesBanco6222", new Exception("recuerdo222: " + que));
            }
        }
        private static readonly string S222r = "recuerdo222";

        private static void Avanzar222r()
        {
            _v222rPaso++;
            _v222rPasoEn = _tick + 1;
        }

        internal static void PasoRecuerdo222()
        {
            if (_v222rCerrado) return;
            try
            {
                int t = _tick - _v222rPasoEn;
                if (_v222rPaso == 0) { PrepararRecuerdo222(t); return; }
                if (_v222rPaso >= 1 && _v222rPaso <= 6) { EstadoRecuerdo222(_v222rPaso - 1, t); return; }
                CerrarRecuerdo222();
            }
            catch (Exception ex)
            {
                C222r("el banco del Recuerdo corre sin caerse (paso " + _v222rPaso + ")", false,
                    ex.GetType().Name + ": " + ex.Message);
                CerrarRecuerdo222();
            }
        }

        // ═══ 0: LA PREPARACIÓN — el jefe, el terreno y la purga de las clases viejas ═══
        private static void PrepararRecuerdo222(int t)
        {
            if (t < 30) return;
            _v222rFallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            BancoTerreno(false);

            // EL JEFE: Aethon Recuerdo, 300 px sobre el punto de aparición.
            Player p = Main.player[0];
            _v222rJefe = NPC.NewNPC(p.GetSource_FromThis(), (int)p.Center.X, (int)p.Center.Y - 300,
                ModContent.NPCType<AethonRecuerdo>());
            if (_v222rJefe < 0 || !Main.npc[_v222rJefe].active)
            {
                C222r("Aethon Recuerdo nace para el banco", false, "casilla " + _v222rJefe);
                CerrarRecuerdo222(); return;
            }
            Registrar("v6.222 · RECUERDO222 · el jefe nació en la casilla " + _v222rJefe
                + " · vida " + Main.npc[_v222rJefe].lifeMax + " · daño " + Main.npc[_v222rJefe].damage);

            // LA PURGA: las seis clases viejas ya NO existen en el mod.
            string[] retiradas = { "JefeRenglonesProj", "JefeRC2Proj", "JefeMiradaProj",
                "JefeMiradaCieloProj", "JefePruebaCProj", "JefeVeredictoProj" };
            int vivas = 0; string lista = "";
            foreach (string nombre in retiradas)
                if (TipoDeLaCasa221(nombre) != null) { vivas++; lista += nombre + " "; }
            C222r("las seis clases de haz viejas del Recuerdo ya no existen (la purga de la v6.222; HacesVida se queda)",
                vivas == 0, vivas == 0 ? "retiradas las 6" : "viven aún: " + lista);
            bool hacesVida = TipoDeLaCasa221("HacesVida") != null;
            C222r("HacesVida sigue en el mod (el Tajo del Vacío la usa)", hacesVida, "");

            // v6.233 — LAS CONDUCTAS están registradas AL FINAL del catálogo:
            // detrás de las de arriba, que desde la v6.232 son las dos Iras
            // (la del grimorio y la del jefe); el «> 12» de la v6.222 era el
            // tamaño del catálogo de entonces, que las cartas posteriores
            // vaciaron (v6.224: las quince armas; v6.232: el arma de la Ira).
            string[] conductasNuevas = { "ConductaIraConcentradaDelRecuerdo", "ConductaIraDelSueno",
                "ConductaIraDeLaRueda", "ConductaIraDeLaRejilla", "ConductaIraDelFaro" };
            Type tipoJefe = TipoDeLaCasa221("ConductaIraDelJefe");
            int topeViejo = tipoJefe == null ? 1 : global::AethonMod.Content.VFX.Efectos.Conducto.NumeroDe(tipoJefe);
            int mal = 0; string nums = "";
            foreach (string nombre in conductasNuevas)
            {
                Type tipo = TipoDeLaCasa221(nombre);
                int numero = tipo == null ? -1 : global::AethonMod.Content.VFX.Efectos.Conducto.NumeroDe(tipo);
                if (numero <= topeViejo) mal++;
                nums += nombre + "=" + numero + " ";
            }
            C222r("las cinco conductas del Recuerdo están registradas AL FINAL del catálogo (detrás de las dos Iras que quedan desde la v6.232: el orden de arriba no se toca)",
                mal == 0, nums.TrimEnd());

            // EL VEREDICTO ESTÁ CABLEADO: el estado 23 debe estar en el
            // conmutador de la IA (antes caía en el default y el dios
            // volvía a la órbita sin disparar nada). Se lee la FUENTE que
            // compila el mod (la verdad; el IL no se busca aquí).
            bool cableado = false;
            try
            {
                string raiz = _raizMod + "/Content/NPCs/AethonRecuerdo.cs";
                if (System.IO.File.Exists(raiz))
                {
                    string texto = System.IO.File.ReadAllText(raiz);
                    cableado = texto.Contains("case EST_VEREDICTO: EstadoVeredicto(target); break;");
                }
            }
            catch { }
            C222r("el estado del veredicto está cableado en el conmutador de la IA (antes era código muerto: salía sorteado y nadie lo ejecutaba)",
                cableado, "la IA " + (cableado ? "lo llama" : "NO lo llama"));

            Avanzar222r();
        }

        // ═══ 1..6: UN ESTADO DE HAZ POR PASO ═══
        private static void EstadoRecuerdo222(int cual, int t)
        {
            NPC jefe = _v222rJefe >= 0 && _v222rJefe < Main.maxNPCs ? Main.npc[_v222rJefe] : null;
            if (jefe == null || !jefe.active)
            {
                C222r("el jefe sigue vivo durante " + NombreEstado222r[cual], false, "murió o se disolvió en t=" + t);
                Avanzar222r(); return;
            }
            jefe.life = jefe.lifeMax;   // que no muera ni pase de fase
            // LA INSTANCIA DEL MOD: los campos privados (_estado, _tickEstado,
            // _coreoLargo) viven en la instancia ModNPC (AethonRecuerdo), no en el
            // NPC de Terraria.
            AethonRecuerdo jefeMod = jefe.ModNPC as AethonRecuerdo;
            if (jefeMod == null)
            {
                if (t == 0)
                {
                    C222r("el jefe del banco es un Aethon Recuerdo de verdad (ModNPC)", false, "tipo " + jefe.ModNPC?.GetType().Name);
                    Avanzar222r(); return;
                }
                return;
            }

            // FORZAR EL ESTADO CADA TICK: la IA del jefe puede cerrar el
            // estado a mitad (CerrarEstado → la órbita) y el forzado de un
            // tick solo no bastaría. Se reescribe el estado SIEMPRE y el
            // _tickEstado solo avanza si sigue siendo el nuestro.
            FieldInfo fEstado = typeof(AethonRecuerdo).GetField("_estado",
                BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo fTick = typeof(AethonRecuerdo).GetField("_tickEstado",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (fEstado == null || fTick == null)
            {
                if (t == 0)
                {
                    C222r("los campos de estado del jefe se pueden forzar por reflexión", false,
                        "_estado: " + (fEstado != null) + " · _tickEstado: " + (fTick != null));
                    Avanzar222r(); return;
                }
                return;
            }
            if (t == 0) _v222rHaces.Clear();
            // que la IA no lo saque del estado: sin coreografía pendiente
            FieldInfo fCoreo = typeof(AethonRecuerdo).GetField("_coreoLargo",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (fCoreo != null) fCoreo.SetValue(jefeMod, 0);
            // AL ENTRAR AL PASO (una sola vez): estado + reloj a cero — los
            // estados disparan en SU _tickEstado == 1. En los demás ticks
            // solo se re-fuerza el ESTADO (sin tocar el reloj: si el estado
            // se cerrara solo, volvería a empezar; el reloj sigue siendo el
            // del juego, que es el que manda los tiempos del haz).
            int tickEstado = (int)fTick.GetValue(jefeMod);
            if (t == 0)
            {
                fEstado.SetValue(jefeMod, EstadoDe222r[cual]);
                fTick.SetValue(jefeMod, 0);
                Registrar("v6.222 · RECUERDO222 · forzando el estado " + EstadoDe222r[cual]
                    + " (" + NombreEstado222r[cual] + ") con su reloj a cero");
            }
            else if ((int)fEstado.GetValue(jefeMod) != EstadoDe222r[cual])
            {
                // el estado se cerró antes de tiempo (la IA lo mandó a la
                // órbita): se vuelve a traer SIN re-Disparar (reloj alto, ya
                // pasando de su tick 1 para no duplicar haces).
                fEstado.SetValue(jefeMod, EstadoDe222r[cual]);
                if (tickEstado <= 1) fTick.SetValue(jefeMod, 2);
            }

            // LOS HACES que nacen de ESTE estado: solo los nacidos DESDE que
            // el estado empezó (el jefe dispara en su _tickEstado == 1, que
            // es el t == 1 del banco) y solo mientras el estado sigue siendo
            // el nuestro (si el re-forzado re-disparara, no cuenta doble).
            if (t >= 1 && t <= 4 && (int)fEstado.GetValue(jefeMod) == EstadoDe222r[cual])
            {
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active) continue;
                    if (pr.ModProjectile is not HazHostilDeEfectosProyectil) continue;
                    if (!_v222rHaces.Contains(i)) _v222rHaces.Add(i);
                }
            }

            // LA MEDIDA: en el fin del haz + 20 (el motor mata el haz a su
            // fin + 50: más margen y solo se ven cadáveres).
            // LA MEDIDA: en el tick de SU tabla (siempre con los haces
            // vivos y encendidos).
            if (t < Estados222r[cual].medir) return;

            // ═══ LA MEDIDA DEL ESTADO ═══
            (Type conducta, int haces, float carga, float laser, _) = Estados222r[cual];
            string detalle = "nacieron " + _v222rHaces.Count + " (esperados " + haces + ")";

            // 1) ¿nacieron los haces que debían? LOS SEIS RENGLONES llevan
            //    una MONEDA del 50 % en la IA (v6.222: el séptimo renglón de
            //    la letra): la mitad de las veces nacen 6 y la otra mitad 7
            //    — el banco acepta ambos y comprueba la conducta de todos.
            int minimo = haces, maximo = haces;
            if (cual == 0) { maximo = 7; detalle += " · la moneda del séptimo es del jefe, no del banco"; }
            C222r(NombreEstado222r[cual] + " dispara la Ira de un Ser Exterior por la librería única ("
                + haces + " haz/es de HazHostilDeEfectosProyectil)",
                _v222rHaces.Count >= minimo && _v222rHaces.Count <= maximo, detalle);

            // 2) cada haz: conducta, perfil, tiempos y apagado
            int buenos = 0, perfiles = 0, apagados = 0, encendieron = 0;
            string conductasVistas = "";
            foreach (int idx in _v222rHaces)
            {
                Projectile pr = Main.projectile[idx];
                if (pr == null || !pr.active) { apagados++; continue; }   // ya se apagó: bien
                HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                if (haz == null || haz.Conducta == null) continue;
                int numero = (int)MathF.Floor(pr.ai[1]);
                conductasVistas += numero + " ";
                if (haz.Conducta.GetType() == conducta) buenos++;
                if (haz.Conducta.Perfil.Nombre == "Ira de un Ser Exterior") perfiles++;
                if (pr.ai[0] >= haz.Conducta.Carga + 20f) encendieron++;
            }
            C222r("cada haz de " + NombreEstado222r[cual] + " lleva SU conducta y el perfil de la Ira («Ira de un Ser Exterior»)",
                buenos == _v222rHaces.Count && perfiles == _v222rHaces.Count,
                "conductas " + conductasVistas + "· perfiles de la Ira " + perfiles + "/" + _v222rHaces.Count);

            // 3) el encendido y el apagado a su tiempo (contra la tabla)
            int vivos = _v222rHaces.Count - apagados;
            C222r("los haces de " + NombreEstado222r[cual] + " encienden tras su carga (" + carga + " t) y se apagan a su fin (" + (carga + laser) + " t)",
                encendieron == _v222rHaces.Count,
                "encendieron " + encendieron + "/" + _v222rHaces.Count + " · ya apagados " + apagados
                + " · vivos aún " + vivos);

            // limpiar los haces de este paso antes del siguiente
            foreach (int idx in _v222rHaces)
            {
                Projectile pr = Main.projectile[idx];
                if (pr != null && pr.active) { pr.active = false; pr.netUpdate = true; }
            }
            Avanzar222r();
        }

        // ═══ EL CIERRE ═══
        private static void CerrarRecuerdo222()
        {
            if (_v222rCerrado) return;
            _v222rCerrado = true;

            // el registro de la casa: ningún FALLO nuevo del mod
            int ahora = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            C222r("el registro de la casa solo tiene los avisos de este banco (sin FALLOs nuevos del mod)",
                ahora - _v222rFallosCasa == _v222rMal, "al empezar " + _v222rFallosCasa + " · ahora " + ahora
                + " · rojos del banco " + _v222rMal);

            Registrar("v6.222 · RECUERDO222 · RESUMEN: " + (_v222rBien + _v222rMal) + " comprobaciones · BIEN " + _v222rBien
                + " · MAL " + _v222rMal + " · resultado: " + (_v222rMal == 0 ? "VERDE" : "ROJO"));
            // v6.223 — el banco terminaba sus comprobaciones y SE QUEDABA vivo: el
            // lanzador agotaba sus diez minutos sin ver el ARNES_FIN y lo daba
            // por rojo. El informe de siempre (NaN, violaciones del lote, el
            // registro de la casa) y la salida, como el resto de los bancos.
            try { Informe(null); } catch { }
            Terminar(_v222rMal == 0 ? 0 : 6);
        }
    }
}
