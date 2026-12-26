using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Globals
{
    // ======================================================================
    //  CORRUPTO GLOBAL ITEM (v6.50.129) — LA ESTADÍSTICA CORRUPTA de la
    //  letra: «entonces cualquier arma que caiga ahi o directamente
    //  desde el menu de creacion, se pueden corromper con la estadistica
    //  corrupto, al ser corrompida ya no puede tener etiquetas como
    //  superior, mitica, rota y cualquier otra etiqueta y el duende debe
    //  decir algo como esta arma esta corrompida no puedo hacer nada con
    //  ella».
    //
    //  EL SELLLO: un bool POR INSTANCIA (InstancePerEntity — viaja con el
    //  item: TagCompound al .plr, NetSend/NetReceive por el cable). El
    //  altar de la bruma lo pone (AltarDevoradorSistema.CorromperArma:
    //  además PELA el prefijo con Prefix(-3) — «ya no puede tener
    //  etiquetas»)… y NADIE lo quita: CanReforge le niega el yunque para
    //  SIEMPRE (el duende lo confiesa al hablarle — PuebloChismesNPC).
    //
    //  EL ARMA SIGUE SIENDO UN ARMA (sus stats intactos): la corrupción
    //  no la rompe — la MARCA. Y marcada es COMIDA: el Eterno la devora
    //  en la bruma (EXP por rareza + un stat por clase + el alma única
    //  si es especial).
    // ======================================================================
    public class CorruptoGlobalItem : GlobalItem
    {
        public override bool InstancePerEntity => true;

        /// <summary>¿Esta instancia lleva LA ESTADÍSTICA CORRUPTA?</summary>
        public bool Corrompido;

        // === LA PERSISTENCIA (viaja con el item a donde él vaya) ===

        public override void SaveData(Item item, TagCompound tag)
        {
            if (Corrompido) tag["corrompido"] = true;
        }

        /// <summary>v6.218 — el doble de la poción consagrada no viaja ni en el
        /// guardado ni por red (el juego no guarda esos campos): se vuelve a
        /// aplicar sobre el ítem recién nacido, que trae sus valores de fábrica.</summary>
        private static void VolverADoblarLaPocion(Item item)
        {
            if (item == null) return;
            try
            {
                if (item.healLife > 0) item.healLife *= 2;
                if (item.healMana > 0) item.healMana *= 2;
                if (item.buffType > 0 && item.buffTime > 0) item.buffTime *= 2;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }
        }

        public override void LoadData(Item item, TagCompound tag)
        {
            Corrompido = tag.GetBool("corrompido");
            // v6.89 — LA RAREZA VUELVE A VESTIRSE (rare no viaja en el save:
            //     SetDefaults lo devuelve a su rareza ORIGINAL al cargar —
            //     aquí se re-aplica la corrupta para que el nombre tenga SU
            //     color en TODAS partes (tooltip Y barra rápida).
            if (Corrompido) { VestirLaRareza(item); VolverADoblarLaPocion(item); }
        }

        public override void NetSend(Item item, BinaryWriter writer)
        {
            writer.Write(Corrompido);
        }

        public override void NetReceive(Item item, BinaryReader reader)
        {
            try { Corrompido = reader.ReadBoolean(); }
            catch { Corrompido = false; }
            if (Corrompido) { VestirLaRareza(item); VolverADoblarLaPocion(item); }
        }

        // ================================================================
        //  v6.158 — LA CONSAGRACIÓN CENTRAL + LA POCIÓN DOBLE.
        //
        //  LA LETRA: «veo que las pociones tambien salen consagradas,
        //  hagamos que cuando se consagra una pocion sin importar el
        //  que sea su efecto o duracion se duplica dependiendo de lo
        //  que haga la pocion» — UNA SOLA CONSAGRACIÓN para TODO el
        //  que consagra (el altar, las recetas, la tienda del
        //  Cronista), y si lo consagrado es UNA POCIÓN (o cualquier
        //  consumible que cure vida, cure maná o dé un buff), LO QUE
        //  HACE SE DUPLICA:
        //    · healLife  ×2 (la vida que devuelve),
        //    · healMana  ×2 (el maná que devuelve),
        //    · buffTime  ×2 (la duración del efecto).
        //  La duplicación vive EN EL ITEM (no en un hook de uso): el
        //  flujo vanilla ApplyLifeAndOrMana/AddBuff lee los campos
        //  del item directamente — duplicados ahí, TODO consumo
        //  (uso, QuickHeal, QuickBuff) los aplica doblados, en
        //  singleplayer Y multiplayer, sin tocar un solo hook.
        // ================================================================

        /// <summary>LA CONSAGRACIÓN DE LA CASA: marca el item y (si es
        /// poción) duplica lo que hace. Todos los que consagran
        /// llaman AQUÍ — un solo camino, una sola ley.</summary>
        public static void Consagrar(Item item)
        {
            if (item == null || item.IsAir) return;
            var sello = item.GetGlobalItem<CorruptoGlobalItem>();
            if (sello == null) return;
            if (sello.Corrompido)
            {
                // ya consagrado: solo re-vestir (idempotente)
                VestirLaRareza(item);
                return;
            }
            sello.Corrompido = true;

            // LA POCIÓN DOBLE: lo que la poción HACE, ×2 (la cura, el
            // maná que DEVUELVE y la duración del efecto — cualquier
            // poción, vanilla o de mods: los campos son del item).
            // OJO: item.mana (el COSTO de maná de las armas) JAMÁS se
            // toca — duplicarlo castigaría al portador.
            try
            {
                if (item.healLife > 0) item.healLife *= 2;
                if (item.healMana > 0) item.healMana *= 2;
                if (item.buffType > 0 && item.buffTime > 0) item.buffTime *= 2;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }

            VestirLaRareza(item);
        }

        /// <summary>v6.89 — EL ARMA CORRUPTA VISTE SU RAREZA: el color de
        /// su nombre es el MISMO en el inventario y en la barra de acceso
        /// rápido (la letra: «el color del nombre es diferente en el
        /// inventario que en la barra de acceso rapido» — ya no: UNA sola
        /// fuente, la ModRarity corrupta, negro tinta (30,30,40)).</summary>
        public static void VestirLaRareza(Item item)
        {
            try
            {
                if (item == null || item.IsAir) return;
                int corrupta = ModContent.RarityType
                    <global::AethonModPrueba.Content.Rarities.RarityCorrupta>();
                if (item.rare != corrupta) item.rare = corrupta;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }
        }

        // === EL YUNQUE CERRADO («ya no puede tener etiquetas») ===

        public override bool CanReforge(Item item) => !Corrompido;

        // ================================================================
        //  v6.89 — EL PRECIO DE LA CORRUPCIÓN (la letra: «para corromper
        //  algo necesita esencia corrupta en dependencia de la calidad
        //  del arma, el tipo de arma, el daño del arma y sus
        //  estadisticas o efecto, no es lo mismo corromper una espada de
        //  cobre que una espada de adamantita, la de cobre pide menos
        //  esencia corrupta»): EL ALTAR y LA RECETA cobran LO MISMO —
        //  Esencias del Eterno según:
        //   · LA CALIDAD (la rareza: 5 lo más barato · 340 en la púrpura);
        //   · EL DAÑO (+1 esencia por cada 10 de daño);
        //   · EL TIPO (el grimorio es magia: melee ×1,0 · rango ×1,1 ·
        //     magia ×1,2 · invocación ×1,3);
        //   · SUS ESTADÍSTICAS (crítico alto, empuje alto o uso rápido
        //     suman su prima).
        // ================================================================

        /// <summary>CUÁNTAS ESENCIAS DEL ETERNO cuesta corromper ESTA
        /// arma (la fórmula única del altar y de las recetas).</summary>
        public static int CosteCorrupcion(Item item)
        {
            try
            {
                if (item == null || item.IsAir) return 1;
                // LA CALIDAD — la columna de la rareza (de vanilla −1..10).
                int[] porCalidad = { 5, 8, 15, 25, 40, 60, 80, 110, 150, 200, 260, 340 };
                int calidad = Math.Clamp(item.rare + 1, 0, 11);
                int coste = porCalidad[calidad];
                // EL DAÑO — la de adamantita pega más que la de cobre.
                coste += Math.Max(0, item.damage) / 10;
                // SUS ESTADÍSTICAS — la prima del filo fino.
                if (item.crit >= 8) coste += 10;
                if (item.knockBack >= 6f) coste += 10;
                if (item.useTime > 0 && item.useTime <= 10) coste += 15;
                // EL TIPO — el Eterno es magia: lo mágico cuesta más.
                float tipo = 1.0f;
                if (item.DamageType == DamageClass.Magic) tipo = 1.2f;
                else if (item.DamageType == DamageClass.Summon) tipo = 1.3f;
                else if (item.DamageType == DamageClass.Ranged) tipo = 1.1f;
                return Math.Max(1, (int)(coste * tipo));
            }
            catch { return 20; }
        }

        /// <summary>¿Cuántas Esencias del Eterno lleva el jugador encima?</summary>
        public static int EsenciasEnLaBolsa(Player p)
        {
            if (p == null) return 0;
            int tipo = ModContent.ItemType
                <global::AethonModPrueba.Content.Items.Altar.ObjetoCorrupto>();
            int total = 0;
            for (int k = 0; k < 58; k++)
            {
                Item it = p.inventory[k];
                if (it == null || it.IsAir || it.type != tipo) continue;
                total += it.stack;
            }
            return total;
        }

        /// <summary>EL COBRO DEL ALTAR: quita las esencias del inventario
        /// del portador (de la pila que sea). Devuelve false si no llega.</summary>
        public static bool PagarCorrupcion(Player p, int coste)
        {
            if (p == null || coste <= 0) return true;
            if (EsenciasEnLaBolsa(p) < coste) return false;
            int tipo = ModContent.ItemType
                <global::AethonModPrueba.Content.Items.Altar.ObjetoCorrupto>();
            int falta = coste;
            for (int k = 0; k < 58 && falta > 0; k++)
            {
                Item it = p.inventory[k];
                if (it == null || it.IsAir || it.type != tipo) continue;
                int quita = Math.Min(falta, it.stack);
                it.stack -= quita;
                falta -= quita;
                if (it.stack <= 0) it.TurnToAir();
            }
            return true;
        }

        // ================================================================
        //  v6.51.0 — LOS STATS EN % DE LAS ARMAS CORRUPTAS (la letra:
        //  «las armas corruptas obtienen un 5% de daño extra, además de
        //  otras estadísticas en porcentaje pero ya no pueden ser
        //  modificables ni mejorables»): +5 % de daño, +5 % de empuje,
        //  +2 % de crítico y 5 % MÁS RÁPIDAS — el precio de la eternidad
        //  (sin reforge, sin prefijos, sin mejora alguna: para siempre).
        // ================================================================

        public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
        {
            if (!Corrompido) return;
            damage *= 1.05f;                 // +5 % de daño (la letra)
        }

        public override void ModifyWeaponKnockback(Item item, Player player, ref StatModifier knockback)
        {
            if (!Corrompido) return;
            knockback *= 1.05f;              // +5 % de empuje
        }

        public override void ModifyWeaponCrit(Item item, Player player, ref float crit)
        {
            if (!Corrompido) return;
            crit *= 1.05f;                   // +5 % de crítico (TODAS las estadísticas en 5 %)
        }

        public override float UseTimeMultiplier(Item item, Player player)
        {
            if (!Corrompido) return 1f;
            return 0.95f;                    // 5 % más rápida
        }

        // === v6.50.130 — EL SELLO DEL APARTADO CREACIÓN: lo pone la
        //     RECETA misma (RecetasCorrupcionSistema.MarcarCorrupta, vía
        //     Recipe.AddOnCraftCallback — ESTE tML 2026.08 no trae el
        //     hook OnCraft en GlobalItem: el callback vive en la receta,
        //     firma (Recipe, Item, List<Item>, Item) verificada al IL). ===

        // === v6.103 — LA ETIQUETA EN LA BARRA RÁPIDA (la letra: «me di
        //     cuenta que la etiqueta de consagrado solo aparece en el
        //     inventario y no el barra de acceso rapido del inventario») ===
        //
        // LA CAUSA RAÍZ (verificada en el decompile del tML 2026.09.3.1
        // real — Main.GUIHotbarDrawInner): la barra rápida dibuja el
        // nombre del ítem seleccionado con AffixName() + DrawString
        // PLANO — NO pasa por los tooltips, así que la etiqueta que
        // ModifyTooltips añadía a la línea ItemName JAMÁS llegaba ahí
        // (y los tags [c/] del degradado se verían como texto crudo).
        //
        // LA CURA: Item.SetNameOverride — el NOMBRE mismo de la
        // instancia lleva la etiqueta «(Consagrado)» en TEXTO PLANO, y
        // como Name es LA FUENTE ÚNICA (HoverName del tooltip ·
        // AffixName de la barra rápida · el hover del cursor), la
        // etiqueta aparece EN TODAS PARTES. El degradado del tooltip
        // sigue vivo: ModifyTooltips detecta que la etiqueta ya viaja
        // en el nombre y NO la duplica — viste el degradado sobre el
        // nombre completo. UpdateInventory corre cada tick por cada
        // ítem del inventario (slots 0-9 incluidos: LA BARRA) — el
        // override se re-apaga solo tras cargar la partida (el campo
        // _nameOverride no viaja en el save) y aquí vuelve a vestirse.
        public override void UpdateInventory(Item item, Player player)
        {
            if (!Corrompido || item == null || item.IsAir || Main.gameMenu) return;
            try
            {
                string etiqueta = Language.GetTextValue("Mods.AethonModPrueba.Items.ArmaCorruptaTag");
                // EL NOMBRE LIMPIO: jamás se reconstruye desde item.Name
                // (devolvería el override → la etiqueta se duplicaría
                // cada tick) — el nombre base viene de Lang + el prefijo
                // (los consagrados no llevan — el altar los pela — pero
                // el cálculo es el AffixName de siempre, sin override).
                string limpio = Lang.GetItemNameValue(item.type);
                if (item.prefix >= 0 && item.prefix < Lang.prefix.Length)
                {
                    string pref = Lang.prefix[item.prefix].Value;
                    if (!string.IsNullOrEmpty(pref))
                        limpio = pref.StartsWith("(") ? limpio + " " + pref : pref + " " + limpio;
                }
                string vestido = limpio + " " + etiqueta;
                if (item.Name != vestido)
                    item.SetNameOverride(vestido);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }
        }

        // === LA ETIQUETA Y EL LORE (donde vivía el prefijo) ===

        public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
        {
            if (!Corrompido) return;
            try
            {
                // v6.89 — LA RAREZA VISTE EL NOMBRE (la letra: «el color del
                //     nombre es diferente en el inventario que en la barra
                //     de acceso rapido»): ya NO se fuerza un OverrideColor
                //     que solo vive en el tooltip — el arma corrupta lleva
                //     SU PROPIA ModRarity (negro tinta) y vanilla pinta el
                //     nombre con ELLA en el tooltip, en la barra rápida y
                //     en todas partes: UN color, UNA fuente.
                VestirLaRareza(item);
                int idxNombre = -1;
                for (int i = 0; i < tooltips.Count; i++)
                {
                    if (tooltips[i].Name == "ItemName") { idxNombre = i; break; }
                }
                var tenue = new Color(158, 108, 200);
                var bruma = new Color(122, 216, 182);
                if (idxNombre >= 0)
                {
                    string etiqueta = Language.GetTextValue("Mods.AethonModPrueba.Items.ArmaCorruptaTag");
                    string nombre = tooltips[idxNombre].Text;
                    // v6.103 — LA ETIQUETA YA VIAJA EN EL NOMBRE
                    //     (SetNameOverride en UpdateInventory: la barra
                    //     rápida la necesita EN EL NOMBRE, texto plano):
                    //     si ya está, NO se duplica.
                    // v6.104 — EL DEGRADADO MURIÓ (la letra: «el color con
                    //     los efectos A VECES no coincide el de la barra de
                    //     acceso rapido con el que se muestra en el
                    //     inventario»): los tags [c/] del degradado SOLO
                    //     viven en el tooltip — la barra rápida dibuja el
                    //     nombre con EL COLOR DE LA RAREZA y plano: DOS
                    //     colores distintos para el mismo nombre. LA CURA:
                    //     UNA SOLA FUENTE — el nombre va en TEXTO PLANO y el
                    //     color lo pone LA RAREZA (RarityCorrupta, el gris
                    //     humo de la consagración) en el tooltip, en la
                    //     barra rápida, en el chat y en TODAS partes:
                    //     idéntico, siempre.
                    // v6.158 — EL STACK CON DOBLE ETIQUETA (la letra:
                    //     «el texto dice pocion de mana (consagrado) (3)
                    //     (consagrado), el segundo consagrado esta de
                    //     mas, estoy seguro que este bug esta en todos
                    //     los items apilables»): el nombre del tooltip
                    //     es HoverName = «nombre (N)» (Item.cs del
                    //     decompile: AffixName + " (" + stack + ")") —
                    //     el EndsWith viejo NO veía la etiqueta (el
                    //     «(3)» queda AL FINAL, después de ella) y la
                    //     añadía OTRA VEZ: «pocion (consagrado) (3)
                    //     (consagrado)». LA CURA: pelar el contador del
                    //     stack del FINAL, chequear la etiqueta en el
                    //     nombre LIMPIO, y devolver el contador al
                    //     final — UNA sola etiqueta, siempre.
                    string nombreLimpio = nombre;
                    string cola = "";
                    int cierra = nombre.LastIndexOf(')');
                    if (cierra > 0)
                    {
                        string antes = nombre.Substring(0, cierra);
                        int abre = antes.LastIndexOf('(');
                        // ¿el último paréntesis ES el contador (un número)?
                        if (abre > 0 && int.TryParse(antes.Substring(abre + 1), out _))
                        {
                            nombreLimpio = antes.Substring(0, abre).TrimEnd();
                            cola = nombre.Substring(nombreLimpio.Length);
                        }
                    }
                    if (!nombreLimpio.EndsWith(etiqueta))
                        tooltips[idxNombre].Text = nombreLimpio + " " + etiqueta + cola;
                }

                // v6.90 — LA LETRA NUEVA: «si lo que corrompes es un arma
                //     salen estadisticas, pero si se corrompe otro item
                //     como un lingote de oro, entonces SOLO sale la
                //     etiqueta al lado del nombre» — el ARMA consagrada
                //     cuenta SUS estadísticas y su lore; el MATERIAL
                //     (lingote, gema, cera…) lleva SOLO la etiqueta y la
                //     línea del porqué (la ofrenda del despertar).
                bool esArma = item.damage > 0;
                if (esArma)
                {
                    tooltips.Add(new TooltipLine(Mod, "CorruptoLinea1",
                        Language.GetTextValue("Mods.AethonModPrueba.Items.ArmaCorrupta1"))
                    { OverrideColor = tenue });
                    tooltips.Add(new TooltipLine(Mod, "CorruptoLinea2",
                        Language.GetTextValue("Mods.AethonModPrueba.Items.ArmaCorrupta2"))
                    { OverrideColor = tenue });
                    tooltips.Add(new TooltipLine(Mod, "CorruptoLinea3",
                        Language.GetTextValue("Mods.AethonModPrueba.Items.ArmaCorrupta3"))
                    { OverrideColor = bruma });
                }
                else
                {
                    tooltips.Add(new TooltipLine(Mod, "CorruptoLinea3",
                        Language.GetTextValue("Mods.AethonModPrueba.Items.ArmaCorrupta3"))
                    { OverrideColor = bruma });
                }

                // v6.158 — LA POCIÓN DOBLE SE ANUNCIA (la letra: «cuando
                //     se consagra una pocion… se duplica dependiendo de lo
                //     que haga»): la línea de la duplicación — vida ×2,
                //     maná ×2, duración ×2 (lo que la poción TOCA).
                if (item.healLife > 0 || item.healMana > 0 ||
                    (item.buffType > 0 && item.buffTime > 0))
                {
                    var oro = new Color(255, 214, 130);
                    string queDuplica =
                        (item.healLife > 0 ? Language.GetTextValue(
                            "Mods.AethonModPrueba.Items.PocionVidaDoble") : "") +
                        (item.healMana > 0 ? (item.healLife > 0 ? " " : "") +
                            Language.GetTextValue("Mods.AethonModPrueba.Items.PocionManaDoble") : "") +
                        (item.buffType > 0 && item.buffTime > 0 ? " " +
                            Language.GetTextValue("Mods.AethonModPrueba.Items.PocionBuffDoble") : "");
                    tooltips.Add(new TooltipLine(Mod, "PocionConsagrada",
                        Language.GetTextValue("Mods.AethonModPrueba.Items.PocionConsagrada") +
                        " " + queDuplica.Trim())
                    { OverrideColor = oro });
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }
        }

        // (v6.97 — EL NOMBRE CONSAGRADO degradado MURIÓ en la v6.104: los
        //  tags [c/] solo vivían en el tooltip mientras la barra rápida
        //  dibujaba plano — DOS colores. Ahora el color es UNO solo y
        //  vive en RarityCorrupta: el GRIS HUMO (145,145,155), el tono
        //  medio del degradado que era — legible sobre cualquier fondo.)

        // === v6.88 — EL VELO DEL INVENTARIO (la letra: «se cubren con
        //     un brillo morado negro, este brillo podria ser un shader
        //     que cubra el item» — v6.97: LA LETRA NUEVA lo pide NEGRO:
        //     «todo item consagrado debe tener un aura negra con bordes
        //     difuminados en una gradiente y el aura debe ser negra
        //     clara»): el velo ahora es NEGRO CLARO (la tinta de la
        //     consagración) y el glow que respira por detrás viste el
        //     mismo gris humo. En el suelo ya vive su aura (abajo); el
        //     inventario la pedía a gritos. ===
        public override void PostDrawInInventory(Item item, SpriteBatch spriteBatch,
            Vector2 position, Rectangle frame, Color drawColor, Color itemColor,
            Vector2 origin, float scale)
        {
            if (!Corrompido || Main.gameMenu) return;
            try
            {
                Texture2D tex = Terraria.GameContent.TextureAssets.Item[item.type].Value;
                if (tex == null) return;
                // EL VELO: el sprite encima de sí mismo, teñido NEGRO CLARO
                // (pulso 2,4 Hz — la misma respiración del aura del suelo).
                float pulso = 0.42f + 0.16f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2.4f);
                spriteBatch.Draw(tex, position, frame,
                    new Color(24, 22, 32, (int)(255f * pulso)) * (pulso * 0.55f),
                    0f, origin, scale, SpriteEffects.None, 0f);
                // EL GLOW: la bruma gris humo que respira por detrás del slot.
                Texture2D glow = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave").Value;
                if (glow != null)
                    spriteBatch.Draw(glow, position, null,
                        new Color(70, 68, 82) * (0.16f + 0.07f * pulso), 0f,
                        glow.Size() * 0.5f, new Vector2(34f, 34f) / glow.Size(),
                        SpriteEffects.None, 0f);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }
        }

        // === v6.97 — EL AURA NEGRA DEL CONSAGRADO CAÍDO (la letra: «todo
        //     item consagrado debe tener un aura negra con bordes
        //     difuminados en una gradiente y el aura debe ser negra clara
        //     y con la forma del item en cuestion o similar»): EL PROPIO
        //     SPRITE del item dibujado en NEGRO CLARO, capa sobre capa
        //     detrás de él — cada capa MÁS GRANDE y MÁS TENUE: los bordes
        //     se difuminan en la gradiente y el aura lleva LA FORMA del
        //     item (nada de círculos genéricos). El viejo glow morado de
        //     la v6.88 murió con la letra nueva. ===

        public override bool PreDrawInWorld(Item item, SpriteBatch spriteBatch,
            Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            if (!Corrompido || Main.gameMenu || Main.netMode == NetmodeID.Server) return true;
            try
            {
                Texture2D tex = Terraria.GameContent.TextureAssets.Item[item.type].Value;
                if (tex != null)
                {
                    Vector2 pos = item.Center - Main.screenPosition;
                    // LA RESPIRACIÓN: el aura late despacio (2,4 Hz — la
                    //     misma del velo del inventario: UNA sola alma).
                    float pulso = 0.72f + 0.28f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2.4f);
                    Rectangle frame = tex.Frame();
                    Vector2 orig = frame.Size() * 0.5f;
                    // LAS CAPAS DE LA GRADIENTE: negra clara cerca, casi
                    //     humo lejos — los BORDES DIFUMINADOS de la letra.
                    float[] escalas = { 1.14f, 1.32f, 1.54f, 1.80f };
                    float[] alfas = { 0.36f, 0.22f, 0.13f, 0.07f };
                    for (int k = 0; k < escalas.Length; k++)
                    {
                        float a = alfas[k] * pulso;
                        if (a <= 0f) continue;
                        spriteBatch.Draw(tex, pos, frame,
                            new Color(26, 24, 34) * a, rotation, orig,
                            scale * escalas[k], SpriteEffects.None, 0f);
                    }
                }
                // LA BRUMA OSCURA que se deshace hacia arriba (el alma del
                //     aura — ahora humo negro, no violeta).
                if (Main.rand.NextBool(16))
                {
                    Dust d = Dust.NewDustPerfect(
                        item.Center + new Vector2(Main.rand.NextFloat(-8f, 8f),
                            Main.rand.NextFloat(-9f, 3f)),
                        DustID.Shadowflame, new Vector2(0f, -0.5f), 140,
                        new Color(38, 32, 52), 0.5f);
                    d.noGravity = true;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }
            return true;
        }
    }
}
