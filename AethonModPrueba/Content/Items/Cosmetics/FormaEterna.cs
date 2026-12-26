using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles;

namespace AethonModPrueba.Content.Items.Cosmetics
{
    // ======================================================================
    //  FormaEterna — v6.114/v6.143 — LA FORMA ETERNA: EL ACCESORIO
    //  DEL AURA DEL VACÍO (la letra v6.143: «Asegúrate que La Forma
    //  Eterna que sale en el despertar 112 sea el accesorio, ya que
    //  debe tener el efecto de aura de vacío… recuerda el efecto de
    //  aura del vacío, con su respectiva quemadura y los buff y
    //  debuff»).
    //
    //  LA LETRA DEL USUARIO: «es momento de crear el item cosmetico
    //  definitivo para este se tiene que usar los siguiente accesorios…
    //  la brasa del eclipse · el anillo runico dorsal · el sello del
    //  genesis · los anillos del sol runico · el brillo de los soles
    //  runicos · la forma ascendida · la forma ascendida 8 · aura del
    //  vacio… con esto tienes que hacer un unico accesorio».
    //
    //  EL UNO QUE VISTE LOS OCHO: LA FORMA ETERNA porta TODO el panteón
    //  de la casa EN UN SOLO CUERPO —
    //   · LAS DOS LUCES (la Forma Ascendida original y LAS OFANIM, la
    //     octava): el aura del portador con SUS dos patrones + el VUELO
    //     INFINITO de las formas.
    //   · LA BRASA DEL ECLIPSE (el aura de humo negro y oro).
    //   · EL ANILLO RÚNICO DORSAL (la triple corona de conjuro a la
    //     espalda).
    //   · EL BRILLO DE LOS SOLES RÚNICOS (los destellos de 4 puntas).
    //   · EL SELLO DEL GÉNESIS + LOS ANILLOS DEL SOL RÚNICO (las dos
    //     escrituras que rodean al portador + sus stats de sabio y de
    //     guerrero).
    //   · EL AURA DEL VACÍO (el campo invisible que viste a los impíos
    //     con la quemadura del vacío exterior).
    //  Los ocho originales VIAJAN con ella en LA BOLSA DE LA FORMA
    //  ETERNA (por si el portador quiere vestirlos por separado).
    // ======================================================================
    public class FormaEterna : ModItem
    {
        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 1;
            Item.accessory = true;      // funciona puesto Y en vanidad (el escaneo de la casa ve ambos)
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(platinum: 1);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // ==========================================================
            //  v6.120 — LAS OPCIONES DEL JUEGO MANDAN (la letra: «la forma
            //  eterna debe poder activarse y ocultarse con las opciones
            //  del juego»): el panteón visual SOLO se viste si la opción
            //  del menú está ENCENDIDA (MostrarFormaEterna) Y el OJO de
            //  vanilla del hueco NO lo esconde (hideVisual — el mismo
            //  respeto de las alas de la casa: AlasPrismaBase pasa el
            //  ojo a OcultarVisual). Los STATS y EL AURA DEL VACÍO son
            //  de juego: siguen vivos aunque el teatro se apague.
            // ==========================================================
            bool visible = !hideVisual &&
                global::AethonModPrueba.Content.ConfiguracionDeAethon.FormaEternaVisible();
            var visuales = player.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorCosmetico>();
            if (visible)
            {
                // (el comentario histórico vive en el escaneo de
                // JugadorCosmetico — v6.118, SOLO-VISUAL, sin vuelo)
                visuales.FormaAscendidaVisual = true;   // LA PRIMERA LUZ (el aura, sin vuelo)
                visuales.FormaAscendidaOchoVisual = true; // LAS OFANIM (la octava luz, sin vuelo)
                visuales.AnilloDorsal = true;         // la triple corona de conjuro
                visuales.BrasaDelEclipse = true;      // el aura de humo negro y oro
                visuales.BrilloSolar = true;          // los destellos de 4 puntas
            }

            // ==========================================================
            //  EL STATS DEL PANTEÓN — lo que los sellos daban, juntos:
            //   · EL SELLO DEL GÉNESIS (el sabio): +40 maná, +8% daño
            //     mágico, +4% crítico mágico.
            //   · LOS ANILLOS DEL SOL RÚNICO (el guerrero): +2 regen,
            //     +8% daño cuerpo a cuerpo, +3% crítico melee, +3 defensa.
            //  (Los visuales viven por el ESCANEO: JugadorCosmetico y
            //  JugadorDeSellos encienden SUS banderas al ver la Forma
            //  Eterna en cualquier hueco — puesto o vanidad.)
            // ==========================================================
            player.statManaMax2 += 40;
            player.GetDamage(DamageClass.Magic) += 0.08f;
            player.GetCritChance(DamageClass.Magic) += 4f;
            player.lifeRegen += 2;
            player.GetDamage(DamageClass.Melee) += 0.08f;
            player.GetCritChance(DamageClass.Melee) += 3f;
            player.statDefense += 3;

            // ==========================================================
            //  v6.144 — LAS ALAS RÚNICAS DE LA FORMA FINAL (la letra:
            //  «donde todos los requisitos se unen creando asi La Forma
            //  Eterna que contara tambien con las Alas Runicas, por lo
            //  tanto da inmunidad a las caidas y vuelo infinito, ademas
            //  del resto de buff»): la 12ª parte del hito 120 SON las
            //  alas — el accesorio completo da la INMUNIDAD A LAS CAÍDAS
            //  y el VUELO INFINITO (el patrón del VueloDivino de las
            //  formas: física Mothron con wingTime SIEMPRE lleno — y si
            //  el portador ya lleva alas, estas solo le PROHÍBEN caer).
            // ==========================================================
            player.noFallDmg = true;
            if (player.wingsLogic == 0)
            {
                player.wingsLogic = 27;              // la física Mothron de las alas
                player.empressBrooch = true;         // el arranque vertical
            }
            player.wingTimeMax = System.Math.Max(player.wingTimeMax, 240);
            player.wingTime = player.wingTimeMax;    // el vuelo INFINITO

            // v6.147 — LAS ALAS SE VEN (la letra del usuario: «no veo
            //  la fusion, o sea las alas runicas no se ven al equipar
            //  la Forma Eterna»): la v6.145 dio la FÍSICA (Mothron +
            //  vuelo infinito) pero NADIE encendió el VISUAL — las alas
            //  de la casa se dibujan por el HALO (AureolaAlasAurora lee
            //  JugadorDeAlasAurora.AlaEstilo), y solo los ítems
            //  AlasPrismaBase lo marcan. La Forma Eterna LAS TRAE
            //  FUSIONADAS: marca el estilo 14 (ALAS RÚNICAS) como si
            //  llevara el ítem puesto — el halo nace, las runas se ven.
            //  (Respeta hideVisual y la opción del menú: el teatro se
            //  apaga, el vuelo NO.)
            // ==========================================================
            try
            {
                if (visible)
                {
                    var aurora = player.GetModPlayer
                        <global::AethonModPrueba.Content.Players.JugadorDeAlasAurora>();
                    if (aurora != null)
                    {
                        aurora.Equipada = true;
                        aurora.OcultarVisual = hideVisual;
                        aurora.AlaEstilo = 14;        // LAS ALAS RÚNICAS
                    }
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FormaEterna", exRegistro); }

            // ==========================================================
            //  EL AURA DEL VACÍO (la octava gracia): el campo invisible
            //  que viste a los impíos — el ancla nace igual que en el
            //  ítem original (AuraJuicio2Ancla, el efecto del viejo
            //  estandarte: nada sobre el portador, el teatro vive en
            //  los enemigos). (v6.115 — LlevaElAura ya la RECONOCE:
            //  antes el ancla MORÍA al instante porque su vínculo solo
            //  sabía ver el ítem original — el aura jamás encendía.)
            // ==========================================================
            int tipoAncla = ModContent.ProjectileType<AuraJuicio2Ancla>();
            if (player.ownedProjectileCounts[tipoAncla] < 1 &&
                !player.dead && !Main.gameMenu)
            {
                Projectile.NewProjectile(player.GetSource_FromThis(),
                    player.MountedCenter, Vector2.Zero, tipoAncla, 0, 0f,
                    player.whoAmI);
            }
        }

        public override void UpdateVanity(Player player)
        {
            // v6.118 — EL PANTEÓN TAMBIÉN EN VANIDAD, SOLO-VISUAL (la regla
            // de la casa: «un cosmético es un cosmético viva donde lo
            // pongas» — y la letra nueva: NINGUNA de las dos luces de la
            // Forma Eterna inyecta vuelo, ni del hueco funcional ni del de
            // vanidad: el cielo es cosa de las alas).
            // v6.120 — y LA OPCIÓN DEL MENÚ manda aquí también (la letra:
            // «la forma eterna debe poder activarse y ocultarse con las
            // opciones del juego»): la vanidad es puro teatro y el teatro
            // se apaga con el interruptor.
            if (!global::AethonModPrueba.Content.ConfiguracionDeAethon.FormaEternaVisible()) return;
            var visuales = player.GetModPlayer<global::AethonModPrueba.Content.Players.JugadorCosmetico>();
            visuales.FormaAscendidaVisual = true;
            visuales.FormaAscendidaOchoVisual = true;
            visuales.AnilloDorsal = true;
            visuales.BrasaDelEclipse = true;
            visuales.BrilloSolar = true;

            // v6.147 — LAS ALAS TAMBIÉN EN VANIDAD (la fusión es del
            // ítem, viva donde lo pongan): el halo visual de las ALAS
            // RÚNICAS (estilo 14) — sin física (el cielo es cosa de las
            // alas de verdad / el hueco funcional).
            try
            {
                var aurora = player.GetModPlayer
                    <global::AethonModPrueba.Content.Players.JugadorDeAlasAurora>();
                if (aurora != null && aurora.AlaEstilo == 0)
                    aurora.AlaEstilo = 14;
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("FormaEterna", exRegistro); }
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            // v6.115 — EL PERGAMINO COMPLETO (el fix de la ventana de
            // información: en la v6.114 estas claves NO existían en el
            // hjson y la ventana mostraba las claves CRUDAS — «Mods.
            // AethonModPrueba.Items.FormaEterna.Titulo» línea por línea.
            // Ahora las claves viven ×3 idiomas y, si alguna faltara,
            // el respaldo la calla en vez de enseñar la llave).
            void Linea(string clave, string respaldo)
            {
                string texto = Language.GetTextValue("Mods.AethonModPrueba.Items.FormaEterna." + clave);
                if (string.IsNullOrEmpty(texto) || texto.StartsWith("Mods."))
                    texto = respaldo;
                if (!string.IsNullOrEmpty(texto))
                    tooltips.Add(new TooltipLine(Mod, clave, texto));
            }
            Linea("Titulo", "[c/B96EEA:═══ LA FORMA ETERNA ═══]");
            Linea("Linea1", "");
            Linea("Linea2", "");
            Linea("Linea3", "");
            Linea("Linea4", "");
            Linea("Linea5", "");
            Linea("Linea6", "");   // v6.142 — la descripción de verdad (lo que es + qué significa usarlo)
            Linea("Linea7", "");
            Linea("Linea8", "");
            Linea("Linea9", "");
            Linea("Linea10", "");
            Linea("Linea11", "");
            Linea("Linea12", "");   // v6.143 — EL ACCESORIO DE VERDAD: el aura del vacío con su quemadura y sus buffs/debuffs
            Linea("Linea13", "");
        }
    }
}
