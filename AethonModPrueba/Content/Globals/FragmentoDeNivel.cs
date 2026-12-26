using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Globals
{
    /// <summary>
    /// GlobalItem — guarda el nivel y XP de CADA arma Aethon individualmente.
    ///
    /// Esto permite que cada arma tenga su propio progreso independiente:
    /// - El Grimorio del Eterno del jugador sube de nivel comiendo XP.
    /// - v6.50.117 — LA PURGA DEL GÉNESIS: el fragmento material murió;
    ///   ahora suben los DOS libros (el Eterno y el Nervioso de prueba).
    /// - Si el jugador consigue otra copia del mismo item, esa copia
    ///   empieza en nivel 1 con su propio progreso.
    /// </summary>
    public class FragmentoDeNivel : GlobalItem
    {
        public override bool InstancePerEntity => true;

        /// <summary>Nivel actual del arma (1 = sin XP todavía).</summary>
        public int Level = 1;
        /// <summary>XP acumulada hacia el próximo nivel.</summary>
        public int XP = 0;

        /// <summary>
        /// v5.2: Flag que alterna la vista del tooltip del Grimorio.
        /// false = tooltip básico (solo nivel + XP + próximo hito)
        /// true  = tooltip completo (todas las estadísticas)
        /// Se alterna haciendo click derecho en el item dentro del inventario.
        /// Como la bolsa de vacio (Void Bag) que abre/cierra con click derecho.
        /// </summary>
        public bool ShowExtendedTooltip = false;

        /// <summary>
        /// v6.47: ¿ya se comió este libro su primera criatura 5★? La
        /// primera merece su línea en LibreriaDeEcos ("Lo más raro que ha
        /// comido jamás") — una sola vez en la vida del libro.
        /// </summary>
        public bool PrimeraCincoEstrellas = false;

        /// <summary>
        /// Solo aplica a los libros Aethon (el Eterno y el Nervioso).
        /// v6.50.94 — EL NERVIOSO TAMBIÉN: la letra del usuario («el libro
        /// debe ser egoista y comer toda la criatura loot incluido por eso
        /// el libro recibe la exp y el jugador nada») — la XP de las presas
        /// de LA SOMBRA sube el nivel DEL GRIMORIO NERVIOSO (el festín
        /// compartido con el Grimorio del Eterno murió: cada libro come
        /// para SÍ).
        /// DEFENSIVO: envuelto en try/catch porque se llama durante la carga del mod
        /// y ModContent.ItemType puede fallar si los items aún no están registrados.
        /// </summary>
        public override bool AppliesToEntity(Item item, bool lateInstantiation)
        {
            try
            {
                return item.type == ModContent.ItemType<Weapons.GrimorioEterno>() ||
                       item.type == ModContent.ItemType<Weapons.GrimorioHambrientoNervioso>();
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// v6.50.3 — El tope de nivel de la config del SERVER (0 = sin
        /// tope). Se lee directo en cada GrantXP: es un diccionario vivo de
        /// tML (sin caching manual — la config puede cambiar en caliente).
        /// DEFENSIVO: sin config (carga temprana) = 0.
        /// </summary>
        private static int NivelTope()
        {
            try { return ModContent.GetInstance<ConfiguracionServidorDeAethon>()?.MaxShardLevel ?? 0; }
            catch { return 0; }
        }

        /// <summary>
        /// XP necesaria para subir al próximo nivel.
        /// v6.45: coste inicial 100 y sube desde ahí — 100 * nivel^1.5.
        /// Nivel 1→2: 100 XP. Nivel 10→11: ~3.162 XP. Nivel 20→21: ~8.944 XP.
        /// La XP ahora es REAL (rareza del bestiario, no kills): un jefe
        /// pre-hardmode (5.000+) paga ~un tercio del camino al nivel 20.
        /// </summary>
        public int XPForNextLevel()
        {
            return (int)(100 * System.Math.Pow(Level, 1.5));
        }

        /// <summary>
        /// Otorga XP a ESTE item específico. Si sube de nivel, dispara
        /// OnLevelUp UNA VEZ con el total de niveles ganados.
        /// DEFENSIVO: envuelto en try/catch para que un error NUNCA corrompa el kill.
        /// </summary>
        public void GrantXP(Item item, int amount)
        {
            try
            {
                // Solo suben de nivel los LIBROS (v6.50.117: el Fragmento
                // Génesis ya no existe — la exclusión murió con él).

                // v6.50.3 — MAXSHARDLEVEL CONECTADO (la config fantasma por
                // fin respira): la opción existía desde el inicio y nadie la
                // leía. 0 = sin tope (el default de siempre).
                int tope = NivelTope();
                if (tope > 0 && Level >= tope)
                {
                    // Tope alcanzado: la XP se SATURA en el umbral del
                    // siguiente nivel (el tooltip no promete lo que no hay).
                    int umbral = XPForNextLevel();
                    if (XP >= umbral) XP = System.Math.Max(0, umbral - 1);
                    return;
                }

                XP += amount;
                int nivelesGanados = 0;
                bool cruzoHito = false;
                int nivelHito = 0;
                while (XP >= XPForNextLevel())
                {
                    XP -= XPForNextLevel();
                    Level++;
                    nivelesGanados++;
                    if (Level % 50 == 0) { cruzoHito = true; nivelHito = Level; }
                    // v6.50.3 — el tope también corta DENTRO de una subida
                    // múltiple (un jefe a nivel bajo saltaba 15 niveles de
                    // golpe: el tope frena la escalera en el peldaño justo) y
                    // SATURA la XP en el umbral (mismo criterio que el
                    // early-return: la barra se pinta llena pero no engaña).
                    if (tope > 0 && Level >= tope)
                    {
                        XP = System.Math.Max(0, XPForNextLevel() - 1);
                        break;
                    }
                }

                // v6.46: una sola derrota de jefe a nivel bajo salta 10–15
                // niveles de golpe — TODA la subida se anuncia en UN
                // mensaje condensado (el spam de 15 "alcanzó el nivel N"
                // seguidos era ruido, no información).
                if (nivelesGanados > 0)
                    OnLevelUp(item, nivelesGanados, cruzoHito, nivelHito);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FragmentoDeNivel", exRegistro); }
        }

        /// <summary>
        /// Se llama cuando ESTE item sube de nivel (v6.46: UNA vez por
        /// cobro de XP, con el total de niveles ganados).
        /// DEFENSIVO: envuelto en try/catch para que un error NUNCA corrompa el kill.
        /// v6.46: respeta las banderas de la config
        /// (ShowLevelUpNotifications / ShowMilestoneNotifications) — antes
        /// eran promesas muertas: existían y nadie las leía.
        /// v6.50: los FX viven SOLO donde hay pantalla (en MP el server
        /// sube SU copia y EcoRed.MsgLibro trae el delta al portador,
        /// que celebra en SU cliente — Main.LocalPlayer ya no se usa en
        /// contexto de servidor).
        /// v6.50.2 — FIX (Host&Play sin fiesta propia): el gate
        /// netMode==Server callaba al HOST del listen server (netMode 1 CON
        /// pantalla): SU propia subida no mostraba nada. Main.dedServ separa
        /// al DEDICADO (sin pantalla) del host — y el chequeo de pertenencia
        /// evita pintar en la pantalla del host las subidas de libros AJENOS
        /// (las copias de la réplica de un remoto que el server acaba de
        /// cobrar).
        /// </summary>
        private void OnLevelUp(Item item, int nivelesGanados, bool cruzoHito, int nivelHito)
        {
            try
            {
                // v6.50.2 — FIX (Host&Play): Main.dedServ (no netMode==Server):
                // el host del listen server TIENE pantalla y ES Main.myPlayer
                // — su propia subida se celebra. El DEDICADO sigue sin fiesta.
                if (Main.dedServ) return; // sin pantalla
                // ... y solo la subida de UN LIBRO PROPIO: en el host, el
                // server-side OnKill también sube las copias de los REMOTOS
                // — sin este chequeo, la pantalla del host pintaría las
                // subidas ajenas (el remoto ya las celebra en SU cliente vía
                // MsgLibro). La lógica de DATOS (GrantXP) corre igual en
                // todas partes — esto es puro FX.
                if (!PerteneceAlJugadorLocal(item)) return;

                var config = ModContent.GetInstance<Content.ConfiguracionDeAethon>();
                bool notificar = config == null || config.ShowLevelUpNotifications;
                bool notificarHitos = config == null || config.ShowMilestoneNotifications;

                // Efectos visuales en la posición del jugador (mantenidos por request del usuario):
                // - mensaje dorado con el nivel alcanzado (CONDENSADO si hubo salto múltiple)
                // - sonido corto
                // - partículas doradas en torno al jugador
                // (Los eventos cinematográficos — temblor de pantalla, grano, time-skip, lore —
                //  fueron eliminados por request del usuario. Ver commit de eliminación de
                //  LevelUpEventSystem.)
                Player owner = Main.LocalPlayer;
                if (owner != null && notificar && nivelesGanados > 0)
                {
                    string salto = nivelesGanados > 1 ? $" (+{nivelesGanados} niveles de golpe)" : "";
                    Main.NewText($"✦ {item.Name} alcanzó el nivel {Level}{salto}!",
                        new Microsoft.Xna.Framework.Color(245, 196, 81));
                    Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.Item4);
                    for (int i = 0; i < 40; i++)
                        Dust.NewDustPerfect(owner.Center, Terraria.ID.DustID.GoldFlame,
                            new Microsoft.Xna.Framework.Vector2(Main.rand.NextFloat(-6, 6), Main.rand.NextFloat(-6, 6)),
                            100, new Microsoft.Xna.Framework.Color(245, 196, 81), 1.5f);
                }

                // Hito especial cada 50 niveles (infinito) — v6.46: el hito
                // también se anuncia si la subida múltiple LO CRUZÓ sin
                // aterrizar exactamente en él (nivelHito = el cruzado, no
                // el nivel final del salto).
                if (cruzoHito && notificarHitos && nivelHito > 0)
                {
                    Main.NewText($"✦✦ Hito nivel {nivelHito}! {item.Name} resuena con poder. ✦✦",
                        new Microsoft.Xna.Framework.Color(245, 196, 81));
                    Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.DD2_EtherianPortalOpen);
                }

                // v6.51.0 — EL ANUNCIO DE CADA OJO NUEVO (la letra:
                // «cada vez que puede invocar un nuevo minion este debe
                // ser anunciado al jugador»): la escalera del escuadrón —
                // nivel 5 el PRIMERO, nivel 10 el SEGUNDO y cada 10
                // niveles uno nuevo (5 · 10 · 20 · 30 · … · 100).
                int nivelAnterior = Level - nivelesGanados;
                foreach (int umbral in new[] { 5, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 })
                {
                    if (nivelAnterior < umbral && Level >= umbral && notificar)
                    {
                        int numero = umbral == 5 ? 1 : (umbral == 10 ? 2 : 2 + (umbral - 10) / 10);
                        Main.NewText(
                            Terraria.Localization.Language.GetTextValue(
                                "Mods.AethonModPrueba.Despertar.NuevoOjo", numero),
                            new Microsoft.Xna.Framework.Color(196, 138, 255));
                        Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.Item113);
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FragmentoDeNivel", exRegistro); }
        }

        /// <summary>
        /// v6.50.2 — ¿El ítem vive en el inventario del jugador LOCAL?
        /// Búsqueda por REFERENCIA en los 59 slots (0..58 — el 58 es el
        /// mouse item de tML): distingue los libros propios de las copias
        /// de la réplica del server (las de los remotos) en el host.
        /// </summary>
        private static bool PerteneceAlJugadorLocal(Item item)
        {
            if (item == null) return false;
            Player yo = Main.LocalPlayer;
            if (yo == null) return false;
            for (int i = 0; i < 59; i++)
            {
                if (ReferenceEquals(yo.inventory[i], item))
                    return true;
            }
            return false;
        }

        // === Persistencia ===

        /// <summary>
        /// v6.50.1 — LA RED: el nivel/XP del libro viaja con el ITEM cuando
        /// vanilla sincroniza el inventario (al entrar sin SSC el cliente
        /// manda sus slots al server con ItemIO — que solo transporta datos
        /// de mod si el GlobalItem implementa esto). Sin él, la copia del
        /// SERVER nacía fresca (nivel 1) en cada sesión y EcoRed.MsgLibro
        /// pisoteaba la progresión real del cliente. Con esto la autoridad
        /// cuenta desde los datos verdaderos.
        /// </summary>
        public override void NetSend(Item item, BinaryWriter writer)
        {
            try
            {
                writer.Write(Level);
                writer.Write(XP);
                writer.Write(PrimeraCincoEstrellas);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FragmentoDeNivel", exRegistro); }
        }

        public override void NetReceive(Item item, BinaryReader reader)
        {
            try
            {
                Level = System.Math.Max(1, reader.ReadInt32());
                XP = reader.ReadInt32();
                PrimeraCincoEstrellas = reader.ReadBoolean();
            }
            catch
            {
                Level = 1;
                XP = 0;
                PrimeraCincoEstrellas = false;
            }
        }

        /// <summary>
        /// v6.50 — LA CELEBRACIÓN DEL DELTA: cuando EcoRed.MsgLibro trae el
        /// nivel nuevo del servidor, el cliente aplica la copia local y
        /// celebra SOLO lo subido (mismo mensaje condensado, mismo sonido,
        /// mismas partículas doradas de la subida local — una sola fiesta
        /// aunque el server y el cliente cuenten por separado).
        /// </summary>
        public void CelebrarSubida(Item item, int nivelesGanados)
        {
            try
            {
                if (nivelesGanados <= 0) return;
                bool cruzoHito = false;
                int nivelHito = 0;
                for (int l = Level - nivelesGanados + 1; l <= Level; l++)
                    if (l % 50 == 0) { cruzoHito = true; nivelHito = l; }
                OnLevelUp(item, nivelesGanados, cruzoHito, nivelHito);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FragmentoDeNivel", exRegistro); }
        }

        /// <summary>
        /// v6.48 — LA ESENCIA DEL GUARDIÁN: sube UN nivel COMPLETO al libro
        /// (la vía directa de las esencias de los jefes de oleada — no
        /// pasa por la XP: el alma ES el nivel). Anuncia como una subida
        /// normal (condensada, con hitos y config respetadas).
        /// v6.50.3 — FIX (hallazgo V-4: el BYPASS del tope): la esencia no
        /// consultaba MaxShardLevel — con el libro en el tope, un alma lo
        /// saltaba por encima (server-side, difundido por MsgLibro). El
        /// tope de la config ahora TAMBIÉN manda aquí (al tope: la esencia
        /// no hace nada — el alma no se desperdicia silenciosamente: el
        /// announce cuenta solo lo subido DE VERDAD).
        /// </summary>
        public void SubirNivelDirecto(Item item, int niveles = 1)
        {
            try
            {
                if (niveles <= 0) return;

                int tope = NivelTope();
                if (tope > 0 && Level >= tope) return; // ya EN el tope: nada que subir
                if (tope > 0 && Level + niveles > tope)
                    niveles = tope - Level;            // el tope corta la escalera
                if (niveles <= 0) return;

                Level += niveles;
                bool cruzoHito = false;
                int nivelHito = 0;
                int limite = Level;
                for (int l = Level - niveles + 1; l <= limite; l++)
                {
                    if (l % 50 == 0) { cruzoHito = true; nivelHito = l; }
                }
                OnLevelUp(item, niveles, cruzoHito, nivelHito);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FragmentoDeNivel", exRegistro); }
        }

        public override void SaveData(Item item, TagCompound tag)
        {
            // v6.50.10 — ARMADURA: ItemIO.SaveGlobals llama a
            // GlobalItem.SaveData SIN try/catch (IL-verificado contra el
            // tML 2026.07.3.0 — a diferencia del ModPlayer/ModSystem) y
            // corre en la cadena de guardado del jugador: una excepción
            // aquí abortaría el guardado entero. El cuerpo no puede
            // lanzar hoy (3 escalares + 1 bool) pero la armadura es
            // gratis (el patrón de LoadData/NetSend de este mismo archivo).
            try
            {
                if (Level > 1 || XP > 0)
                {
                    tag["aethonLevel"] = Level;
                    tag["aethonXP"] = XP;
                }
                if (PrimeraCincoEstrellas)
                    tag["aethonPrimera5"] = true;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FragmentoDeNivel", exRegistro); }
        }

        public override void LoadData(Item item, TagCompound tag)
        {
            try
            {
                Level = tag.GetInt("aethonLevel");
                if (Level < 1) Level = 1;
                XP = tag.GetInt("aethonXP");
                PrimeraCincoEstrellas = tag.GetBool("aethonPrimera5");
            }
            catch
            {
                Level = 1;
                XP = 0;
                PrimeraCincoEstrellas = false;
            }
        }
    }
}
