using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Items.Altar
{
    // ======================================================================
    //  LibroCorrupto — v6.86 — EL LIBRO CORRUPTO (la letra del peldaño 20
    //  del Despertar): « sera un libro con el mismo sprite que los libros
    //  normales de la mazmorra pero de color negro, y este solo se
    //  consigue con una probabilidad del 1% rompiendo libros en la
    //  mazmorra, o con una probabilidad de 1% abriendo cofres o que
    //  directamente lo suelte la muralla de carne con una probabilidad
    //  del 50% y solo se puede conseguir 1 por jugador, asi que una vez
    //  que un jugador consigue un libro ya no puede conseguir mas, ademas
    //  a penas el libro entre al inventario el grimorio debe decir un
    //  comentario sobre eso, y pedir al jugador que lo deje caer al
    //  suelo, una vez el libro este en el suelo el grimorio lo comera
    //  siempre que este por debajo del nivel 20 de despertar y con esto
    //  el requisito del despertar el nivel 20 sera marcado como valido
    //  sin importar en que nivel este su despertar actual».
    //
    //  v6.186 — LA ÚNICA FUENTE (la letra: «lo volvamos solo la consecuencia
    //  de consagrar un Tomo de hechizos: si el jugador pone un Tomo de
    //  hechizos en el altar y lo consagra entonces saldrá el libro
    //  consagrado»): el ALTAR (IUAltarDeOfrendas.ConsagrarElTomo) transforma el
    //  Tomo de Hechizos (531) en este libro. TODO lo demás murió — los jefes
    //  (50 % de la v6.185, la Muralla de la v6.86), la carta de las
    //  criaturas, los cofres, los libros de la mazmorra y la víspera del 19.
    //  EL SELLO DEL INVENTARIO: OnPickup rebota el libro a quien ya lleva
    //  uno o ya consumió el suyo.
    //
    //  v6.189 — LA RESTRICCIÓN MURIÓ (la letra: «debes quitar la restriccion
    //  sobre el libro consagrado, actualmente como ahora hay que fabricarlo,
    //  la restriccion sobre el es innecesaria, por lo tanto se debe poder
    //  fabricar siempre que se dese»). La «fabricación» del libro es
    //  CONSAGRAR UN TOMO en el altar (IUAltarDeOfrendas.ConsagrarElTomo): sus
    //  dos puertas — «ya llevas uno» y «ya lo consumiste» — y el rebote del
    //  OnPickup murieron. El libro se consagra SIEMPRE que se quiera (el
    //  coste de esencias del Tomo queda tal cual); el grimorio solo se come
    //  el que le sirve (por debajo del 20 y sin haberlo devorado ya).
    // ======================================================================
    public class LibroCorrupto : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 30;
            Item.maxStack = 1;
            Item.rare = ItemRarityID.Quest;
            Item.value = 0;
            Item.noMelee = true;
            Item.noUseGraphic = true;
        }

        // El PNG (mismo sprite que los libros de la mazmorra, negro):
        // lo genera tools/gen_libro_corrupto_v686.py.
    }

        /// <summary>v6.189 — LA RECOGIDA DEL LIBRO SIN SELLO (la letra: «se
        /// debe poder fabricar siempre que se dese»): el libro se recoge
        /// SIEMPRE — el rebote de las v6.86/v6.97/v6.185 (quien ya llevaba
        /// uno o ya consumió el suyo) murió con la restricción. Lo que
        /// queda: el sello del cazador (informativo) y la palabra del
        /// grimorio cuando el libro entra al inventario.</summary>
        public class LibroCorruptoGlobalItem : GlobalItem
    {
        /// <summary>El campo del dueño viaja POR INSTANCIA (la regla del
        /// tML para los GlobalItem con campos: cada ejemplar del libro,
        /// SU dueño).</summary>
        public override bool InstancePerEntity => true;

        /// <summary>v6.97 — ¿QUIÉN recibió ESTE ejemplar? (el nombre del
        /// cazador que lo levantó — viaja con el item para que pueda
        /// recoger SU libro arrojado del suelo sin que le cuente como
        /// segunda caída).</summary>
        public string RecibidoPor = null;

        public override bool AppliesToEntity(Item entity, bool lateInstantiation)
            => entity.type == ModContent.ItemType<LibroCorrupto>();

        public override bool OnPickup(Item item, Player player)
        {
            try
            {
                // v6.189 — EL SELLO MURIÓ (la letra: «debes quitar la restriccion
                //     sobre el libro consagrado […] se debe poder fabricar siempre
                //     que se dese»): el libro ya NO rebota — ni a quien lleva uno
                //     (v6.91), ni a quien ya devoró el suyo (v6.185). El altar lo
                //     fabrica sin límite y este pickup lo recoge SIEMPRE.
                var cazador = player.GetModPlayer<Players.JugadorCazaJefes>();
                if (cazador != null) cazador.LibroRecibido = true;
                RecibidoPor = player.name;

                // EL COMENTARIO DEL GRIMORIO (la letra: «a penas el libro
                // entre al inventario el grimorio debe decir un comentario
                // sobre eso, y pedir al jugador que lo deje caer al suelo»)
                // — EcoRed resuelve el texto con SU hjson y lo dice en la
                // pantalla del portador (SP directo, MP empaquetado).
                Systems.EcoRed.HablarAlPortador(player,
                    "Mods.AethonModPrueba.Despertar.LibroEnInventario",
                    new Color(178, 110, 236));
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LibroCorrupto", exRegistro); }
            return true;
        }

        // === LA PERSISTENCIA DEL DUEÑO (viaja con el item) ===

        public override void SaveData(Item item, TagCompound tag)
        {
            try { if (!string.IsNullOrEmpty(RecibidoPor)) tag["recibidoPor"] = RecibidoPor; }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("LibroCorrupto", exRegistro); }
        }

        public override void LoadData(Item item, TagCompound tag)
        {
            try { RecibidoPor = tag.GetString("recibidoPor"); }
            catch { RecibidoPor = null; }
        }

        /// <summary>v6.189 — YA NO ES UNA PUERTA (la letra: «se debe poder
        /// fabricar siempre que se dese»): el altar ya NO la pregunta; la
        /// consulta se conserva como utilidad pública.
        /// <br/>v6.186 — LA CONSULTA PÚBLICA del «ya lo lleva encima»
        /// (el altar la pregunta antes de consagrar el Tomo: no se paren dos
        /// libros al mismo portador — el límite de 1 por inventario).</summary>
        public static bool LlevaElLibroPublica(Player p) => LlevaElLibro(p);

        /// <summary>¿El jugador ya lleva UN Libro Consagrado encima? (el
        /// límite de la letra: 1 por inventario).</summary>
        private static bool LlevaElLibro(Player p)
        {
            if (p == null) return false;
            int tipoLibro = ModContent.ItemType<LibroCorrupto>();
            for (int k = 0; k < 58; k++)
            {
                Item it = p.inventory[k];
                if (it != null && !it.IsAir && it.type == tipoLibro) return true;
            }
            return false;
        }
    }

    // (v6.186 — LOS LIBROS DE LA MAZMORRA Y LA REGLA DEL CAZADOR HAMBRIENTO MURIERON:
    //  el libro no cae del mundo. Nace del Tomo de Hechizos consagrado en el altar.)
}
