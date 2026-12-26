using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using AethonModPrueba.Content.Globals;
using AethonModPrueba.Content.Projectiles.Grimorio;

namespace AethonModPrueba.Content.Weapons.Investigaciones
{
    // ======================================================================
    //  v6.232 — EL ARSENAL DEL GRIMORIO: la mecánica del Trío del Eterno,
    //  TRANSFERIDA AL LIBRO (la carta: «es momento de borrar el arma trío
    //  del eterno, pero solo el arma, la mecánica se queda y será
    //  transferida al grimorio del eterno […] la mecánica no debes
    //  tocarla, justo como está ahora está bien»).
    //
    //  El arma murió (TrioDelEterno ya no existe). LO QUE VIVE: las tres
    //  ranuras de armas MÁGICAS consagradas, la marca de disparo por
    //  ranura, el albedrío (Original · Presa · Cursor), el cañón de
    //  vanilla, la brasa de respaldo y sus voces — palabra por palabra.
    //  El estado vive en el ALMA de cada Grimorio del Eterno
    //  (AlmaEternoGlobalItem.Arsenal): viaja con el libro al disco, a la
    //  red y a sus clones.
    //
    //  EL DISPARO: con el CLIC IZQUIERDO del grimorio, las ranuras
    //  marcadas disparan SUS armas además de la estrella del libro
    //  (GrimorioEterno.Shoot llama a Disparar).
    //
    //  LAS PUERTAS (la carta): la primera ranura abre al DESPERTAR 40, la
    //  segunda al 80 y la tercera al 120; con cada desbloqueo el grimorio
    //  HABLA y manda al altar a asentar un arma mágica (AvisarDesbloqueos,
    //  una vez por ranura).
    //
    //  v6.233 — TRES CAMBIOS DE LA CARTA:
    //  · «las 3 armas geométricas se deben poder usar en los 3 slots del
    //    Arsenal del Grimorio, ya que ese será el objetivo real de su
    //    creación»: las tres figuras solares son armas mágicas y entran
    //    en las ranuras. (En la v6.233 entraban SIN consagrar; la v6.237
    //    las devolvió a la regla común: se consagran en el altar.)
    //  · «una opción para modificar la inteligencia del ataque original
    //    del grimorio que solo se desbloquee a nivel 120 del despertar;
    //    solo dos opciones: la original y la otra seguir al cursor»: el
    //    estado vive aquí (InteligenciaDelLibro) y lo aplica
    //    GrimorioEterno.Shoot al nacer SU estrella, con el mismo vuelo del
    //    albedrío en modo Cursor (TrioGuiado).
    //  · «en el altar el nombre será Arsenal del Grimorio»: el título de
    //    la página ya no lleva el nombre viejo del mueble.
    //  · «todos los proyectiles lanzados por el grimorio incluyendo los
    //    nuevos que se agreguen con el trío del eterno deben golpear al
    //    muñeco de pruebas negro»: las armas de las ranuras nacen con el
    //    LINAJE del libro (LineajeDelGrimorio: la captura abierta alrededor
    //    del disparo), y con él el resguardo del muñeco negro.
    // ======================================================================
    public class ArsenalDelGrimorio
    {
        public const int Total = 3;

        /// <summary>El nivel de despertar que abre cada ranura (40 · 80 · 120).</summary>
        public static readonly int[] DespertarDeLaRanura = new int[Total] { 40, 80, 120 };

        /// <summary>v6.233 — EL DESPERTAR que abre LA INTELIGENCIA DEL ATAQUE
        /// PROPIO del libro (la carta: «que solo se desbloquee a nivel 120
        /// del despertar»): 120, el nivel máximo.</summary>
        public const int DespertarDeLaInteligencia = 120;

        /// <summary>LAS TRES RANURAS — las armas asentadas (air = libre).</summary>
        public Item[] Ranuras;

        /// <summary>LA MARCA DE DISPARO: disparan SOLO las ranuras marcadas.</summary>
        public bool[] Selecciones;

        /// <summary>EL ALBEDRÍO de cada ranura: 0 Original · 1 Presa · 2 Cursor.</summary>
        public int[] Inteligencia;

        /// <summary>v6.233 — LA INTELIGENCIA DEL ATAQUE PROPIO DEL LIBRO (la
        /// estrella del clic): 0 Original · 1 Seguir al cursor. Solo se puede
        /// cambiar al despertar <see cref="DespertarDeLaInteligencia"/>; viaja
        /// con el alma al disco, a la red y a los clones.</summary>
        public int InteligenciaDelLibro;

        /// <summary>¿Ya habló el libro por ESTA ranura al desbloquearse? (una vez por ranura.)</summary>
        private bool[] Avisado;

        /// <summary>El conteo del aviso «ninguna ranura marcada» (no spamea).</summary>
        private int _usosSinMarca;

        /// <summary>v6.237 — LA VOZ DEL ARSENAL VACÍO SE OYE UNA VEZ POR
        /// PARTIDA (la carta: «el mensaje este sale muchas veces, que solo
        /// salga 1 vez por partida y que sea solo después del despertar 40
        /// cuando se desbloquea el primer slot»). Es de la sesión, no del
        /// libro: no viaja al disco; la borra <see cref="OlvidarElAvisoDeVacio"/>
        /// al entrar y al salir del mundo (el sistema del altar la llama).</summary>
        private static bool _avisoDeVacioDado;

        /// <summary>v6.237 — devuelve la voz del Arsenal vacío (lo llama el
        /// sistema del Arsenal al cargar y al descargar el mundo).</summary>
        internal static void OlvidarElAvisoDeVacio() => _avisoDeVacioDado = false;

        private static readonly Color ChatOro = new(214, 152, 70);

        // ── EL CAÑÓN: `Player.ItemCheck_Shoot(int i, Item sItem, int
        //    weaponDamage)` — el disparo de vanilla, palabra por palabra ──
        private static readonly MethodInfo Canon = typeof(Player).GetMethod("ItemCheck_Shoot",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly PropertyInfo UsosDeLaAnimacion =
            typeof(Player).GetProperty("ItemUsesThisAnimation");

        public ArsenalDelGrimorio()
        {
            Ranuras = new Item[Total];
            for (int i = 0; i < Total; i++) Ranuras[i] = new Item();
            Selecciones = new bool[Total] { true, true, true };   // nacen ENCENDIDAS
            Inteligencia = new int[Total];
            Avisado = new bool[Total];
        }

        // ================================================================
        //  LAS PUERTAS DEL DESPERTAR
        // ================================================================
        public static int RanurasDesbloqueadas(Item grimorio)
        {
            int nivel = AlmaEternoGlobalItem.NivelDe(grimorio);
            int abiertas = 0;
            for (int i = 0; i < Total; i++)
                if (nivel >= DespertarDeLaRanura[i]) abiertas++;
            return abiertas;
        }

        public static int RanurasDesbloqueadas(Player p)
            => RanurasDesbloqueadas(AlmaEternoGlobalItem.Activo(p));

        /// <summary>v6.233 — ¿EL LIBRO ya puede elegir la inteligencia de su
        /// propio ataque? Al despertar 120 (el nivel máximo).</summary>
        public static bool InteligenciaDelLibroAbierta(Item grimorio)
            => AlmaEternoGlobalItem.NivelDe(grimorio) >= DespertarDeLaInteligencia;

        public static bool InteligenciaDelLibroAbierta(Player p)
            => InteligenciaDelLibroAbierta(AlmaEternoGlobalItem.Activo(p));

        /// <summary>v6.233 — ¿El ataque propio del portador sigue al cursor?
        /// Solo cuenta si la puerta del 120 está abierta: en «Original», o con
        /// la puerta cerrada, la estrella vuela tal como nace.</summary>
        public static bool AtaqueDelLibroAlCursor(Player p)
        {
            ArsenalDelGrimorio arsenal = Del(p);
            return arsenal != null && arsenal.InteligenciaDelLibro == 1 && InteligenciaDelLibroAbierta(p);
        }

        /// <summary>EL ARSENAL DEL GRIMORIO ACTIVO del portador (en la mano
        /// primero; si no, el primero del inventario) — o null sin libro.</summary>
        public static ArsenalDelGrimorio Del(Player p)
        {
            try
            {
                if (p == null || !p.active) return null;
                AlmaEternoGlobalItem alma = AlmaEternoGlobalItem.De(AlmaEternoGlobalItem.Activo(p));
                return alma != null ? alma.Arsenal : null;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ArsenalDelGrimorio", exRegistro); }
            return null;
        }

        /// <summary>
        /// LA VOZ DEL DESBLOQUEO (la carta: «con cada desbloqueo el grimorio
        /// habla e indica que hay que ir al altar para añadir un arma mágica
        /// en uno de los slots»): una vez por ranura abierta. Los libros que
        /// ya dormían por encima del 40 (o del 80, o del 120) oyen la voz que
        /// les faltaba la primera vez que la revisan.
        /// </summary>
        public void AvisarDesbloqueos(Player p, Item libro)
        {
            if (p == null || !p.active || libro == null || p.whoAmI != Main.myPlayer || Main.dedServ) return;
            int abiertas = RanurasDesbloqueadas(libro);
            for (int i = 0; i < abiertas && i < Total; i++)
            {
                if (Avisado[i]) continue;
                Avisado[i] = true;
                global::AethonModPrueba.Content.Systems.EcoRed.HablarAlPortador(p, "Mods.AethonModPrueba.Despertar.Arsenal" + (i + 1),
                    new Color(178, 110, 236), rugido: true, escala: 0.62f, prioridad: true);
            }
        }

        // ================================================================
        //  LA ADMISIÓN (las reglas de siempre del Arsenal del Grimorio)
        // ================================================================
        /// <summary>¿ES UN ARMA para el Arsenal del Grimorio? daño > 0, clase Mágica — y
        /// jamás el propio grimorio.</summary>
        public static bool EsArmaValida(Item it)
            => it != null && !it.IsAir && it.damage > 0 && it.DamageType == DamageClass.Magic &&
               it.ModItem is not GrimorioEterno;

        /// <summary>¿PUEDE ENTRAR en una ranura? Arma mágica Y consagrada (el
        /// sello del altar). v6.237 — SIN EXENCIONES: la carta de la v6.233
        /// dejaba entrar a las tres figuras de la casa sin consagrar; la de
        /// hoy («estas armas que se deben colocar y vincular en el altar para
        /// el arsenal del grimorio deben estar consagradas, solo se pueden
        /// vincular armas mágicas consagradas») las devuelve a la regla
        /// común — las tres figuras se consagran en el altar como cualquier
        /// otra arma. `razon` lleva la voz del rechazo.</summary>
        public static bool PuedeEntrar(Item it, out string razon)
        {
            razon = "";
            if (it == null || it.IsAir)
            {
                razon = Language.GetTextValue("Mods.AethonModPrueba.Items.TrioNoArma");
                return false;
            }
            if (!EsArmaValida(it))
            {
                razon = Language.GetTextValue("Mods.AethonModPrueba.Items.TrioNoArma");
                return false;
            }
            bool sello = false;
            try
            {
                sello = it.GetGlobalItem<CorruptoGlobalItem>().Corrompido;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ArsenalDelGrimorio", exRegistro); }
            if (!sello)
            {
                razon = Language.GetTextValue("Mods.AethonModPrueba.Items.TrioRequiereConsagrada");
                return false;
            }
            return true;
        }

        /// <summary>¿ESTA ranura está marcada para disparar?</summary>
        public bool Seleccionada(int i)
            => i >= 0 && i < Total && Selecciones != null && i < Selecciones.Length
               ? Selecciones[i] : false;

        /// <summary>Marca/apaga la ranura (con defensa de tabla).</summary>
        public void PonerSeleccion(int i, bool v)
        {
            if (i < 0 || i >= Total) return;
            if (Selecciones == null || Selecciones.Length < Total) Selecciones = new bool[Total];
            Selecciones[i] = v;
        }

        /// <summary>¿La ranura `i` lleva un arma? (con o sin proyectil: la
        /// brasa responde por las mudas).</summary>
        private bool RanuraArmada(int i)
            => i >= 0 && i < Total && Ranuras != null && Ranuras[i] != null && !Ranuras[i].IsAir &&
               Ranuras[i].damage > 0;

        // ================================================================
        //  EL ATAQUE (la mecánica del Trío, intacta)
        // ================================================================
        public void Disparar(Player player)
        {
            if (player == null || Ranuras == null) return;

            bool alguna = RanuraArmada(0) || RanuraArmada(1) || RanuraArmada(2);
            if (!alguna)
            {
                // SIN ARMAS (v6.237): la voz del libro lo dice UNA vez por
                // partida, y solo si el Arsenal ya tiene alguna ranura abierta
                // (el despertar 40 abre la primera): antes sonaba hasta tres
                // veces y sin mirar el despertar, con el libro recién nacido.
                if (Main.myPlayer == player.whoAmI && !_avisoDeVacioDado
                    && RanurasDesbloqueadas(AlmaEternoGlobalItem.Activo(player)) >= 1)
                {
                    _avisoDeVacioDado = true;
                    Main.NewText(Language.GetTextValue("Mods.AethonModPrueba.Items.TrioVacio"), ChatOro);
                }
                return;
            }

            // Disparan SOLO las ranuras MARCADAS (el clic izquierdo del
            // altar las enciende). Sin NINGUNA marcada no dispara nada — y
            // la voz del libro lo dice (nada de clics mudos).
            bool algunaMarcada = (RanuraArmada(0) && Seleccionada(0)) ||
                                 (RanuraArmada(1) && Seleccionada(1)) ||
                                 (RanuraArmada(2) && Seleccionada(2));
            if (!algunaMarcada)
            {
                if (Main.myPlayer == player.whoAmI && ++_usosSinMarca % 4 == 1)
                    Main.NewText(Language.GetTextValue("Mods.AethonModPrueba.Items.TrioSinMarca"), ChatOro);
                return;
            }
            for (int idx = 0; idx < Total; idx++)
            {
                if (!RanuraArmada(idx) || !Seleccionada(idx)) continue;
                try { DispararLaRanura(player, idx); }
                catch
                {
                    // un arma rota NO tumba a las otras
                    if (Main.myPlayer == player.whoAmI)
                        Main.NewText(Language.GetTextValue("Mods.AethonModPrueba.Items.TrioNoDispara",
                            Ranuras[idx].Name), ChatOro);
                }
            }
        }

        /// <summary>LA RANURA DISPARA: el maná de SU arma y EL CAÑÓN DE
        /// VANILLA con esa arma en la mano. Solo en la máquina del dueño.</summary>
        private void DispararLaRanura(Player player, int idx)
        {
            if (Main.myPlayer != player.whoAmI) return;
            Item arma = Ranuras[idx];
            if (arma == null || arma.IsAir) return;

            // EL MANÁ DEL ARMA: sin él, ESA arma no dispara (como en la mano)
            if (arma.mana > 0)
            {
                if (!player.CheckMana(arma, pay: false)) return;
                player.CheckMana(arma, pay: true);
                player.manaRegenDelay = (int)player.maxRegenDelay;   // ItemCheck_ApplyManaRegenDelay
            }

            int modo = (Inteligencia != null && idx < Inteligencia.Length)
                ? Math.Clamp(Inteligencia[idx], 0, 2) : 0;
            int dano = Math.Max(1, player.GetWeaponDamage(arma));
            float kb = player.GetWeaponKnockback(arma, arma.knockBack);
            int nacidos = 0;

            if (arma.shoot > 0)
            {
                int antes = ContarProyectiles(player.whoAmI);
                int anim = player.itemAnimation, animMax = player.itemAnimationMax;
                int tiempo = player.itemTime, tiempoMax = player.itemTimeMax;
                int usos = player.ItemUsesThisAnimation;
                TrioGuiado.Capturando = true;
                TrioGuiado.ModoCaptura = modo;
                TrioGuiado.Nacidos = 0;
                // v6.233 — EL LINAJE: todo lo que nazca aquí es DEL GRIMORIO.
                LineajeDelGrimorio.AbrirCaptura();
                try
                {
                    bool porCanon = false;
                    try { porCanon = DispararPorElCanon(player, arma, dano, kb); }
                    catch { porCanon = false; }
                    if (!porCanon) DispararPorLaCadena(player, arma, dano, kb);
                }
                finally
                {
                    // EL TIEMPO DEL LIBRO SE RESTAURA: el cañón aplica el
                    // tiempo de USO DEL ARMA de la ranura — el grimorio
                    // conserva SU cadencia.
                    player.itemAnimation = anim;
                    player.itemAnimationMax = animMax;
                    player.itemTime = tiempo;
                    player.itemTimeMax = tiempoMax;
                    try { UsosDeLaAnimacion?.SetValue(player, usos); }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("ArsenalDelGrimorio", exRegistro); }
                    LineajeDelGrimorio.CerrarCaptura();
                    TrioGuiado.Capturando = false;
                }
                nacidos = Math.Max(TrioGuiado.Nacidos, ContarProyectiles(player.whoAmI) - antes);
            }

            if (nacidos == 0)
            {
                // LA BRASA: el arma no creó nada — el Arsenal del Grimorio responde por ella
                Vector2 mira = Mira(player);
                var src = new EntitySource_ItemUse_WithAmmo(player, arma, 0);
                LineajeDelGrimorio.Nacer(() => Projectile.NewProjectile(src, player.MountedCenter + mira * 24f,
                    mira * 14f, ModContent.ProjectileType<TrioRescoldoProyectil>(), dano, kb, player.whoAmI));
            }
        }

        /// <summary>EL CAÑÓN DE VANILLA: `Player.ItemCheck_Shoot` con el
        /// arma de la ranura. False si el cañón no existe en esta versión.</summary>
        private static bool DispararPorElCanon(Player player, Item arma, int dano, float kb)
        {
            MethodInfo m = Canon;
            if (m == null) return false;
            ParameterInfo[] p = m.GetParameters();
            object[] args;
            if (p.Length == 4) args = new object[] { player.whoAmI, arma, dano, kb };
            else if (p.Length == 3) args = new object[] { player.whoAmI, arma, dano };
            else return false;
            m.Invoke(player, args);
            return true;
        }

        /// <summary>LA CADENA (el respaldo sin cañón): el hook de mods con
        /// los números del arma y — si pide el disparo por defecto — el
        /// proyectil nacido LIMPIO, sin ningún `ai` inventado.</summary>
        private static void DispararPorLaCadena(Player player, Item arma, int dano, float kb)
        {
            Vector2 mira = Mira(player);
            float vel = MathHelper.Clamp(arma.shootSpeed, 1f, 40f);
            Vector2 pos = player.MountedCenter + mira * 24f;
            var src = new EntitySource_ItemUse_WithAmmo(player, arma, 0);
            bool quiereDefault = true;
            try
            {
                quiereDefault = CombinedHooks.Shoot(player, arma, src, pos, mira * vel,
                    arma.shoot, dano, kb);
            }
            catch { quiereDefault = true; }
            if (quiereDefault)
                Projectile.NewProjectile(src, pos, mira * vel, arma.shoot, dano, kb, player.whoAmI);
        }

        private static Vector2 Mira(Player player)
        {
            Vector2 mira = Main.MouseWorld - player.MountedCenter;
            if (mira.HasNaNs() || mira.LengthSquared() < 1f) return new Vector2(player.direction, 0f);
            return Vector2.Normalize(mira);
        }

        private static int ContarProyectiles(int dueno)
        {
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.owner == dueno) n++;
            }
            return n;
        }

        // ================================================================
        //  LA PERSISTENCIA (las claves de siempre del Trío: «trio…»)
        // ================================================================
        public ArsenalDelGrimorio Clonar()
        {
            var copia = new ArsenalDelGrimorio();
            for (int i = 0; i < Total; i++)
            {
                copia.Ranuras[i] = (Ranuras != null && i < Ranuras.Length && Ranuras[i] != null &&
                    !Ranuras[i].IsAir) ? (Item)Ranuras[i].Clone() : new Item();
                copia.Inteligencia[i] = (Inteligencia != null && i < Inteligencia.Length)
                    ? Math.Clamp(Inteligencia[i], 0, 2) : 0;
                copia.Selecciones[i] = (Selecciones != null && i < Selecciones.Length) ? Selecciones[i] : true;
                copia.Avisado[i] = Avisado != null && i < Avisado.Length && Avisado[i];
            }
            copia.InteligenciaDelLibro = Math.Clamp(InteligenciaDelLibro, 0, 1);   // v6.233
            return copia;
        }

        public void Guardar(TagCompound tag)
        {
            for (int i = 0; i < Total; i++)
                if (Ranuras[i] != null && !Ranuras[i].IsAir)
                    tag["trio" + i] = ItemIO.Save(Ranuras[i]);
            for (int i = 0; i < Total; i++)
                tag["trioSel" + i] = Seleccionada(i);
            for (int i = 0; i < Total; i++)
                if (Inteligencia != null && i < Inteligencia.Length && Inteligencia[i] != 0)
                    tag["trioAlb" + i] = Inteligencia[i];
            for (int i = 0; i < Total; i++)
                if (Avisado != null && i < Avisado.Length && Avisado[i])
                    tag["trioAviso" + i] = true;
            if (InteligenciaDelLibro != 0)
                tag["trioLibro"] = InteligenciaDelLibro;   // v6.233 — la inteligencia del ataque del libro
        }

        public void Cargar(TagCompound tag)
        {
            if (Ranuras == null || Ranuras.Length < Total) Ranuras = new Item[Total];
            if (Inteligencia == null || Inteligencia.Length < Total) Inteligencia = new int[Total];
            if (Avisado == null || Avisado.Length < Total) Avisado = new bool[Total];
            for (int i = 0; i < Total; i++)
            {
                Ranuras[i] = tag.ContainsKey("trio" + i)
                    ? ItemIO.Load(tag.Get<TagCompound>("trio" + i)) : new Item();
                if (Ranuras[i] == null) Ranuras[i] = new Item();
                Inteligencia[i] = tag.ContainsKey("trioAlb" + i)
                    ? Math.Clamp(tag.GetInt("trioAlb" + i), 0, 2) : 0;
                Avisado[i] = tag.GetBool("trioAviso" + i);
            InteligenciaDelLibro = tag.ContainsKey("trioLibro") ? Math.Clamp(tag.GetInt("trioLibro"), 0, 1) : 0;
            }
            // La marca: los libros de la era del arma disparaban TODAS —
            // nacen ENCENDIDAS; los nuevos guardan la SUYA.
            for (int i = 0; i < Total; i++)
                PonerSeleccion(i, tag.ContainsKey("trioSel" + i) ? tag.GetBool("trioSel" + i) : true);
        }

        public void Enviar(BinaryWriter writer)
        {
            for (int i = 0; i < Total; i++)
            {
                bool viva = Ranuras[i] != null && !Ranuras[i].IsAir;
                writer.Write(viva);
                if (viva) ItemIO.Send(Ranuras[i], writer, true);
            }
            for (int i = 0; i < Total; i++) writer.Write(Seleccionada(i));
            for (int i = 0; i < Total; i++)
                writer.Write((byte)((Inteligencia != null && i < Inteligencia.Length)
                    ? Math.Clamp(Inteligencia[i], 0, 2) : 0));
            for (int i = 0; i < Total; i++)
                writer.Write(Avisado != null && i < Avisado.Length && Avisado[i]);
            writer.Write((byte)Math.Clamp(InteligenciaDelLibro, 0, 1));   // v6.233 — la inteligencia del ataque del libro
        }

        public void Recibir(BinaryReader reader)
        {
            if (Ranuras == null || Ranuras.Length < Total) Ranuras = new Item[Total];
            if (Inteligencia == null || Inteligencia.Length < Total) Inteligencia = new int[Total];
            if (Avisado == null || Avisado.Length < Total) Avisado = new bool[Total];
            for (int i = 0; i < Total; i++)
            {
                bool viva = reader.ReadBoolean();
                Ranuras[i] = viva ? ItemIO.Receive(reader, true, false) : new Item();
                if (Ranuras[i] == null) Ranuras[i] = new Item();
            }
            for (int i = 0; i < Total; i++) PonerSeleccion(i, reader.ReadBoolean());
            for (int i = 0; i < Total; i++) Inteligencia[i] = Math.Clamp((int)reader.ReadByte(), 0, 2);
            for (int i = 0; i < Total; i++) Avisado[i] = reader.ReadBoolean();
            InteligenciaDelLibro = Math.Clamp((int)reader.ReadByte(), 0, 1);   // v6.233
        }
    }
}
