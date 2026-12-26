using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Players
{
    /// <summary>
    /// JugadorCosmetico — v6.03 — EL RASTREADOR DE COSMÉTICOS DEL JUGADOR.
    ///
    /// Mantiene las banderas de qué coronas lleva puestas el jugador
    /// (escaneando TANTO los huecos de accesorio funcionales como los de
    /// VANIDAD — un cosmético es un cosmético viva donde lo pongas) y hace
    /// que vivan en el mundo:
    ///   - La CORONA DE ARCOS suelta ascuas rosas sobre sus ápices.
    ///   - La CORONA RÚNICA emite chispas ascendentes desde las perlas.
    ///   - EL ANILLO RÚNICO DORSAL (v6.37): invoca su halo proyectil (la
    ///     TRIPLE CORONA DE CONJURO de los agujeros negros, dibujada por
    ///     RenderizadorDeAnilloDorsal con LibreriaDeOrbitas — runas de pie y perlas
    ///     detrás del cuerpo) y suelta chispas DORADAS desde las runas
    ///     exactas del círculo de oro.
    ///   - Ambas coronas iluminan suavemente la noche con su color.
    ///
    /// (v6.28: la CORONA DE ANILLOS RÚNICOS y el ANILLO RÚNICO ESTELAR
    /// fueron BORRADOS por petición del usuario — quedan las dos coronas.)
    /// </summary>
    public class JugadorCosmetico : ModPlayer
    {
        /// <summary>¿Lleva la Corona de la Reina del Vacío (arcos de neón)?</summary>
        public bool VoidCrown;

        /// <summary>¿Lleva la Corona Rúnica Estelar (glifos flotantes)?</summary>
        public bool RuneCrown;

        /// <summary>¿Lleva EL ANILLO RÚNICO DORSAL (v6.37 — la triple
        /// corona de conjuro del vacío colgada de la espalda)?</summary>
        public bool AnilloDorsal;

        /// <summary>¿Lleva LA FORMA ASCENDIDA (v6.48 — el aura de la Luz
        /// Primordial, el drop cumplido de Aethon; v6.50.44 — LA CORONA
        /// RÚNICA DE AURA murió fusionada en ella: un solo cosmético
        /// divino)?</summary>
        public bool FormaAscendida;

        /// <summary>¿Lleva LA BRASA DEL ECLIPSE (v6.50.23 — el cuarto tipo
        /// de aura: el patrón Bruma de LibreriaDeAuras, humo negro en los bordes,
        /// oro en el medio y núcleo rojo, por el portador aditivo+alfa)?</summary>
        public bool BrasaDelEclipse;

        /// <summary>¿Lleva LA FORMA ASCENDIDA 2 (v6.50.48 — la APOTEOSIS
        /// ABSOLUTA: un ítem NUEVO junto al original, «más divino, más
        /// sagrado» — las once capas de la .47 elevadas, las alas del
        /// serafín con el DOBLE de plumas y el vuelo completo de arriba
        /// a abajo, más la MANDORLA, la corona de doce estrellas, los
        /// siete candeleros y el río de luz del arte sacro)?</summary>
        public bool FormaAscendidaDos;

        /// <summary>¿Lleva LA FORMA ASCENDIDA 3 (v6.50.49 — EL TRONO: la
        /// tercera luz, «que se vea aún más divino» — la iconografía
        /// del trono del Apocalipsis: el ARCOÍRIS alrededor del trono,
        /// el MAR DE VIDRIO bajo los pies, LAS SIETE LÁMPARAS DE FUEGO,
        /// LAS RUEDAS DE OFANIM girando en contra y la CRUZ DE LUZ de la
        /// Maiestas Domini detrás del portador — la divinidad celestial
        /// canonica, prismatic de punta a punta)?</summary>
        public bool FormaAscendidaTres;

        /// <summary>¿Lleva LA FORMA ASCENDIDA 4 (v6.50.53 — EL SERAFÍN:
        /// la cuarta luz, «crea una 4 forma ascendida, asegurate de que
        /// sea algo divino, alas, halo, corona, aura celestial, luz,
        /// bruma, mas luz y destello, mejor iluminacion» — la
        /// iconografía del serafín de Isaías 6: LAS SEIS ALAS, EL CUERPO
        /// QUE ARDE, EL HALO TRIPLE con el trisagión, LA CORONA DEL REY
        /// DE GLORIA, LOS RAYOS DE DIOS y LA BRUMA SANTA del templo)?</summary>
        public bool FormaAscendidaCuatro;

        // v6.112 — LAS LUCES 5, 6, 7, 9 Y 10 MURIERON por la letra del
        // usuario («las otras formas 5, 6, 7, 9, 10 pueden ser borradas»):
        // la casa de las luces queda con la 1, la 2, la 3, la 4 y la 8
        // (LAS OFANIM — la que el usuario conservó junto a la primera).

        /// <summary>¿Lleva LA FORMA ASCENDIDA 8 (v6.110 — nacida LA ESPADA
        /// DEL JUICIO; v6.111 — RE-CREADA como LAS OFANIM, la octava luz
        /// que el usuario CONSERVÓ en la v6.112: LAS RUEDAS DENTRO DE
        /// RUEDAS de la visión de Ezequiel — tres aros girando cada uno
        /// en su plano con OJOS DE LUZ que parpadean y miran, LAS RUNAS
        /// sobre las llantas y el pie del trono bajo los pies; paleta:
        /// blanco fuego → oro vivo → brasa violeta)?</summary>
        public bool FormaAscendidaOcho;

        // v6.118 — LA SEPARACIÓN VISUAL/VUELO (la letra: «la forma eterna
        // no debe volar, eso es algo que tienen que hacer las alas»): la
        // Forma Eterna enciende estas DOS banderas de SOLO-VISUAL — el aura
        // de la Primera Luz y LAS OFANIM visten al portador SIN inyectar
        // vuelo (VueloDivino solo lee las banderas REALES, que encienden
        // los ítems de las formas por sí mismos). Con una forma REAL
        // puesta, la bandera real manda (vuelo legítimo); la Forma Eterna
        // sola viste el panteón y camina.
        /// <summary>¿Viste el AURA de la Primera Luz SIN vuelo (la Forma
        /// Eterna)?</summary>
        public bool FormaAscendidaVisual;

        /// <summary>¿Viste el AURA de LAS OFANIM SIN vuelo (la Forma Eterna)?</summary>
        public bool FormaAscendidaOchoVisual;

        /// <summary>v6.149 — ¿Cuántas partes de LA FORMA ETERNA están
        /// construidas? (la letra: «no puedo ver La forma Eterna
        /// construyendose a medida que avanza el despertar del grimorio
        /// del eterno»): el vestido crece PARTE POR PARTE — el anillo
        /// dorsal se hace más denso con cada parte construida y EL
        /// MANTO (parte 11) tiene su propio velo. Lo escribe
        /// JugadorDeFormaEterna cada tick (0 = sin forma en construcción).</summary>
        public int PartesFormaEterna;

        /// <summary>v6.150 — LOS ANILLOS DE SOLES RÚNICOS de la
        /// construcción (la letra: «que se muestren los anillos de
        /// soles runicos mientras lo hace»): 1..7 — cada peldaño del
        /// despertar 113-119 enciende UN anillo más del sol rúnico
        /// alrededor del portador (el mismo sistema de LibreriaDeSigilos que
        /// viste a los soles de verdad). Lo escribe JugadorDeFormaEterna
        /// cada tick (0 = todavía no llegó a los anillos).</summary>
        public int AnillosSolRunico;

        /// <summary>¿Lleva EL HALO ARCOÍRIS (v6.50.54 — el arcoíris de la
        /// Forma 3 destilado a adorno: «toma el arcoiris de la forma
        /// ascendida 3 y crea un nuevo item solo con ese arcoiris, que
        /// sea pequeño y rodee la cabeza del jugador» — la banda de
        /// siete franjas girando alrededor de la cabeza, SIN el resto
        /// del trono)?</summary>
        public bool HaloArcoiris;

        /// <summary>¿Lleva EL BRILLO DE LOS SOLES RÚNICOS (v6.51.3 — la
        /// letra: «me acabo de dar cuenta que los soles runicos tienen
        /// como un brillo especial… crea un item cosmetico que sea solo
        /// ese brillo especial de los soles runicos, este brilo esta en
        /// los soles runicos de 3 anillos en adelante»)? Los DESTELLOS
        /// DE 4 PUNTAS de DrawTwinkles (blanco incandescente + corazón
        /// dorado) flotando en la banda de la estrella alrededor del
        /// portador — SOLO eso (AureolaBrilloSolar).</summary>
        public bool BrilloSolar;

        /// <summary>
        /// v6.50.48 — EL VUELO INFINITO (la letra: «ademas la forma
        /// ascendida y la forma ascendida 2 deben dar vuelo infinito») ·
        /// v6.50.49 — EL FIX DEL TIMING: las banderas las encienden los
        /// PROPIOS ítems en UpdateAccessory/UpdateVanity (DENTRO de
        /// Player.UpdateEquips, ANTES de PostUpdateEquips — el orden
        /// real del decompile: ResetEffects 24723 ·· UpdateEquips ··
        /// PostUpdateEquips 24914 ·· WingMovement 25856 ·· PostUpdate
        /// 27293). En la .48 el escaneo vivía en PostUpdate: las banderas
        /// llegaban CERO a PostUpdateEquips y el vuelo NUNCA corrió (el
        /// «no tienen vuelo infinito» del usuario). Ahora cualquiera de
        /// las tres formas enciende el empressBrooch de vanilla (la
        /// Insignia del Alba: wingTime = wingTimeMax cada tick — y su
        /// aceleración de dios en el aire y en el suelo) y, si el
        /// portador NO lleva alas puestas, las alas del aura SON las
        /// alas: la FÍSICA de alas se inyecta (wingsLogic) sin el sprite
        /// vanilla (wings queda 0 — el sprite de alas dibuja con
        /// Player.wings, verificado en el decompile de PlayerDrawLayers:
        /// «if (drawPlayer.wings <= 0) return») — el serafín vuela con
        /// SUS plumas de luz.
        /// </summary>
        public bool VueloDivino => FormaAscendida || FormaAscendidaDos || FormaAscendidaTres ||
            FormaAscendidaCuatro || FormaAscendidaOcho;

        public override void ResetEffects()
        {
            VoidCrown = false;
            RuneCrown = false;
            AnilloDorsal = false;
            FormaAscendida = false;
            FormaAscendidaDos = false;
            FormaAscendidaTres = false;
            FormaAscendidaCuatro = false;
            FormaAscendidaOcho = false;
            FormaAscendidaVisual = false;
            FormaAscendidaOchoVisual = false;
            HaloArcoiris = false;
            BrasaDelEclipse = false;
            BrilloSolar = false;
            // v6.150 — LA CONSTRUCCIÓN TAMBIÉN SE APAGA (los anillos de
            // soles rúnicos solo viven mientras el grimorio viste).
            PartesFormaEterna = 0;
            AnillosSolRunico = 0;
        }

        public override void PostUpdate()
        {
            // === ESCANEO DE HUECOS: accesorios funcionales (3..9) + de
            // vanidad (13..19) — en cualquier lado cuenta.
            int voidType = ModContent.ItemType<Items.Cosmetics.CoronaDelVacio>();
            int runeType = ModContent.ItemType<Items.Cosmetics.CoronaRunica>();
            int anilloType = ModContent.ItemType<Items.Cosmetics.AnilloRunicoDorsal>();
            int ascendidaType = ModContent.ItemType<Items.Cosmetics.FormaAscendida>();
            int ascendidaDosType = ModContent.ItemType<Items.Cosmetics.FormaAscendidaDos>();
            int ascendidaTresType = ModContent.ItemType<Items.Cosmetics.FormaAscendidaTres>();
            int ascendidaCuatroType = ModContent.ItemType<Items.Cosmetics.FormaAscendidaCuatro>();
            int ascendidaOchoType = ModContent.ItemType<Items.Cosmetics.FormaAscendidaOcho>();
            int haloArcoirisType = ModContent.ItemType<Items.Cosmetics.AureolaArcoiris>();
            int brasaType = ModContent.ItemType<Items.Cosmetics.BrasaDelEclipse>();
            int brilloSolarType = ModContent.ItemType<Items.Cosmetics.BrilloSolar>();
            // v6.114 — LA FORMA ETERNA (el cosmético definitivo): vista
            // en cualquier hueco, enciende TODO el panteón de una vez.
            int formaEternaType = ModContent.ItemType<Items.Cosmetics.FormaEterna>();

            for (int i = 3; i <= 19; i++)
            {
                // Salto los huecos de armadura/vanidad de armadura (9..12 no
                // existen como tales: 0-2 armadura, 3-9 accesorios,
                // 10-12 vanidad de armadura, 13-19 vanidad de accesorios).
                if (i >= 10 && i <= 12) continue;

                Item item = Player.armor[i];
                if (item == null || item.IsAir) continue;
                if (item.type == voidType) VoidCrown = true;
                else if (item.type == runeType) RuneCrown = true;
                else if (item.type == anilloType) AnilloDorsal = true;
                else if (item.type == ascendidaType) FormaAscendida = true;
                else if (item.type == ascendidaDosType) FormaAscendidaDos = true;
                else if (item.type == ascendidaTresType) FormaAscendidaTres = true;
                else if (item.type == ascendidaCuatroType) FormaAscendidaCuatro = true;
                else if (item.type == ascendidaOchoType) FormaAscendidaOcho = true;
                else if (item.type == haloArcoirisType) HaloArcoiris = true;
                else if (item.type == brasaType) BrasaDelEclipse = true;
                else if (item.type == brilloSolarType) BrilloSolar = true;
                // v6.114 — LA FORMA ETERNA: el UNO que viste los CINCO de
                // este escaneo (el anillo dorsal, las dos luces vivas, la
                // brasa y el brillo) — los otros tres (los sellos y el
                // aura) viven en JugadorDeSellos y en su propio
                // UpdateAccessory.
                // v6.120 — LAS OPCIONES DEL JUEGO MANDAN (la letra: «la
                // forma eterna debe poder activarse y ocultarse con las
                // opciones del juego»): el escaneo respeta EL INTERRUPTOR
                // DEL MENÚ (MostrarFormaEterna) y, en el hueco FUNCIONAL,
                // también EL OJO de vanilla (hideVisibleAccessory — la
                // misma señal que UpdateAccessory recibe como hideVisual;
                // el array es de 10, índices 3..9 = los accesorios). En
                // la VANIDAD (13..19) solo manda el interruptor — la
                // vanidad de esta era del tML no tiene ojo (leído en el
                // decompile: UpdateVisibleAccessories no pasa bandera
                // para los huecos sociales).
                else if (item.type == formaEternaType &&
                    global::AethonModPrueba.Content.ConfiguracionDeAethon.FormaEternaVisible() &&
                    (i >= 10 || !Player.hideVisibleAccessory[i]))
                {
                    // v6.118 — SOLO-VISUAL (la letra: «la forma eterna no
                    // debe volar»): el escaneo viste el panteón con las
                    // banderas VISUALES — el vuelo vive en las alas.
                    AnilloDorsal = true;
                    FormaAscendidaVisual = true;
                    FormaAscendidaOchoVisual = true;
                    BrasaDelEclipse = true;
                    BrilloSolar = true;
                }
            }

            // v6.50.2 — FIX (host sin sus visuales en Host&Play): mismo error
            // raíz que JugadorDeSellos — `netMode == Server` también devolvía en
            // el LISTEN SERVER (netMode 1 CON pantalla): el host perdía las
            // chispas/luz de las coronas. "Sin pantalla" es Main.dedServ. El
            // resto del bloque es polvo/luz por pantalla y los halos ya están
            // gateados a whoAmI == Main.myPlayer.
            if (Main.dedServ) return;
            if (Player.dead) return;

            // Centro de la cabeza (respeta la gravedad invertida).
            Vector2 head = Player.Center - new Vector2(0f, Player.height * 0.22f * Player.gravDir);
            float scale = Player.height / 42f;

            // === LA CORONA DE ARCOS VIVE: ascuas rosas que se alzan sobre
            // los ápices (la corona es energía, no un adorno estático).
            if (VoidCrown)
            {
                float horizonPx = Player.width * 0.55f;
                if (Main.rand.NextBool(18))
                {
                    Vector2 emberPos = head + new Vector2(
                        Main.rand.NextFloat(-1.3f, 1.3f) * horizonPx,
                        -horizonPx * (1.1f + Main.rand.NextFloat(0.8f, 2.2f)) * Player.gravDir);
                    Dust d = Dust.NewDustPerfect(emberPos, DustID.Enchanted_Pink,
                        new Vector2(Main.rand.NextFloat(-0.5f, 0.5f),
                                    -Main.rand.NextFloat(0.7f, 1.5f) * Player.gravDir),
                        180, new Color(255, 175, 215), 0.8f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }

                // Luz carmesí suave de la corona.
                Lighting.AddLight(head, new Vector3(0.30f, 0.06f, 0.12f));
            }

            // === LA CORONA RÚNICA ESTELAR (revertida a v6.23 — la que
            //     estaba bien) respira luz: chispas ascendentes desde
            //     las perlas de los glifos.
            if (RuneCrown)
            {
                if (Main.rand.NextBool(28))
                {
                    int g = Main.rand.Next(RenderizadorDeCoronaRunica.GlyphCount);
                    Vector2 pearl = RenderizadorDeCoronaRunica.GetPearlPosition(
                        head, scale, Main.GlobalTimeWrappedHourly, g);
                    Dust d = Dust.NewDustPerfect(pearl, DustID.Enchanted_Pink,
                        new Vector2(Main.rand.NextFloat(-0.3f, 0.3f),
                                    -Main.rand.NextFloat(0.5f, 1.1f) * Player.gravDir),
                        160, new Color(255, 200, 220), 0.7f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }

                // Luz rosa tenue del arco rúnico.
                Lighting.AddLight(head - new Vector2(0f, 18f * Player.gravDir),
                    new Vector3(0.22f, 0.04f, 0.14f));
            }

            // === EL ANILLO RÚNICO DORSAL (v6.37): LA CORONA DE CONJURO
            //     de los agujeros negros DETRÁS del cuerpo — el halo
            //     proyectil la dibuja (el dueño local lo invoca; tML lo
            //     sincroniza) y la escritura DORADA respira: chispas que
            //     escapan de las runas EXACTAS del círculo de oro.
            if (AnilloDorsal)
            {
                // EL HALO (la triple corona + el anillo de fotones).
                if (Player.whoAmI == Main.myPlayer && !EspiarHaloDorsal())
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("AnilloRunicoDorsal"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAnilloRunicoDorsal>(),
                        0, 0f, Player.whoAmI);
                }

                // Chispas doradas desde las runas del círculo de oro (la
                // misma ancla y la misma geometría del halo).
                if (Main.rand.NextBool(36))
                {
                    Vector2 espalda = Player.Center -
                        new Vector2(0f, Player.height * 0.04f * Player.gravDir);
                    int g = Main.rand.Next(LibreriaDeOrbitas.RunasMedias);
                    Vector2 runa = RenderizadorDeAnilloDorsal.RunaWorld(espalda,
                        Player.height, Main.GlobalTimeWrappedHourly, g);
                    Dust d = Dust.NewDustPerfect(runa, DustID.Enchanted_Pink,
                        new Vector2(Main.rand.NextFloat(-0.4f, 0.4f),
                                    -Main.rand.NextFloat(0.4f, 1.0f) * Player.gravDir),
                        160, new Color(255, 214, 140), 0.7f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }
            }
            // === LA FORMA ASCENDIDA (v6.48; v6.50.44 la corona rúnica
            //     murió fusionada en ella): vive por el PORTADOR
            //     (AureolaAuraPortador) — el camino aditivo del
            //     halo-proyectil. El dueño local lo invoca; tML lo
            //     sincroniza.
            if (Player.whoAmI == Main.myPlayer)
            {
                if ((FormaAscendida || FormaAscendidaVisual) && !EspiarPortador(2))
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("FormaAscendida"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>(),
                        0, 0f, Player.whoAmI, 2f);
                }
                if (FormaAscendidaDos && !EspiarPortador(4))
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("FormaAscendidaDos"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>(),
                        0, 0f, Player.whoAmI, 4f);
                }
                if (FormaAscendidaTres && !EspiarPortador(5))
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("FormaAscendidaTres"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>(),
                        0, 0f, Player.whoAmI, 5f);
                }
                if (FormaAscendidaCuatro && !EspiarPortador(6))
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("FormaAscendidaCuatro"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>(),
                        0, 0f, Player.whoAmI, 6f);
                }
                // v6.110 — LA FORMA ASCENDIDA 8 (el modo 11 del portador:
                // LAS OFANIM — la octava luz, las ruedas de Ezequiel).
                if ((FormaAscendidaOcho || FormaAscendidaOchoVisual) && !EspiarPortador(11))
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("FormaAscendidaOcho"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>(),
                        0, 0f, Player.whoAmI, 11f);
                }
                // v6.50.54 — EL HALO ARCOÍRIS (el modo 7 del portador).
                if (HaloArcoiris && !EspiarPortador(7))
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("HaloArcoiris"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>(),
                        0, 0f, Player.whoAmI, 7f);
                }
                if (BrasaDelEclipse && !EspiarPortador(3))
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("BrasaDelEclipse"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>(),
                        0, 0f, Player.whoAmI, 3f);
                }
                // v6.51.3 — EL BRILLO DE LOS SOLES RÚNICOS (los destellos de
                // 4 puntas de los soles de 3 anillos+ — su propio halo).
                if (BrilloSolar && !EspiarBrilloSolar())
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("BrilloSolar"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaBrilloSolar>(),
                        0, 0f, Player.whoAmI);
                }
                // v6.150 — LOS ANILLOS DE SOLES RÚNICOS DE LA CONSTRUCCIÓN
                // (la letra: «que se muestren los anillos de soles runicos
                // mientras lo hace»): 1..7 anillos del sol rúnico alrededor
                // del portador, uno por peldaño del despertar 113-119.
                if (AnillosSolRunico > 0 && !EspiarAnillosSol())
                {
                    Projectile.NewProjectile(Player.GetSource_Misc("AnillosSolRunico"),
                        Player.Center, Vector2.Zero,
                        ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAnillosSolRunico>(),
                        0, 0f, Player.whoAmI);
                }
            }

            // === LA FORMA ASCENDIDA — v6.50.45, EL PATRÓN DIVINO ===
            //     «se sigue viendo simple, no es nada divina, además tiene
            //     2 círculos de color plano semitransparentes»: el aura
            //     vive por el PORTADOR (arriba) con el patrón Divino NUEVO
            //     de LibreriaDeAuras (EL HALO DORADO de perlas sobre la cabeza,
            //     el CÍRCULO RÚNICO bajo los pies, LOS RAYOS DIVINOS, los
            //     ECOS y las CHISPAS — y CERO discos planos: los 2 círculos
            //     murieron). v6.110 — LAS ALAS DE LUZ MURIERON por la
            //     letra del usuario: «a la forma ascendida 1 quitale las
            //     alas» — la primera luz es el aura PURA.
            //     Aquí solo quedan los DOS milagros de SUELO que el patrón
            //     no cubre: la HUELLA y el PULSO.
            if (FormaAscendida || FormaAscendidaVisual || FormaAscendidaDos || FormaAscendidaTres ||
                FormaAscendidaCuatro || FormaAscendidaOcho || FormaAscendidaOchoVisual)
            {
                Vector2 centro = Player.Center;

                // v6.50.45 — LA CORONA DEL ASCENSO y EL RAYO DIVINO
                //     (los milagros de polvo de la .44) MURIERON aquí: el
                //     patrón Divino de LibreriaDeAuras ya dibuja EL HALO DE PERLAS
                //     sobre la cabeza y LOS RAYOS DIVINOS del cielo — dos
                //     capas encima era RUIDO, no divinidad.

                // --- LA HUELLA DE LUZ: al moverse, el suelo queda sembrado
                //     de motas doradas (el rastro del tránsito). ---
                if (Player.velocity.LengthSquared() > 2.2f && Main.rand.NextBool(5))
                {
                    Dust d = Dust.NewDustPerfect(
                        centro + new Vector2(Main.rand.NextFloat(-14f, 14f), Player.height * 0.42f),
                        DustID.GoldFlame,
                        new Vector2(-Player.velocity.X * 0.12f, -Main.rand.NextFloat(0.4f, 1.2f)),
                        150, new Color(255, 236, 160), 0.8f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }

                // --- EL PULSO: cada ~150 t la divinidad RESPIRA — un anillo
                //     de 24 motas expandiéndose desde el portador. ---
                if ((Main.GameUpdateCount % 150u) == 0u)
                {
                    for (int o = 0; o < 24; o++)
                    {
                        float ang = o * MathHelper.TwoPi / 24f;
                        Dust d = Dust.NewDustPerfect(centro, DustID.GoldFlame,
                            new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 3.2f,
                            160, new Color(255, 240, 180), 1.0f);
                        d.noGravity = true;
                        d.fadeIn = 0f;
                    }
                }

                // --- LA LUZ de la forma ascendida: la luz primordial,
                //     TIBIA y ANCHA (más que nunca — un dios alumbra).
                //     v6.50.47 — LA APOTEOSIS: la luz también crece
                //     (0.34/0.27/0.13 → 0.46/0.36/0.17 — el portador
                //     de la Forma es un FARO de santidad). ---
                // v6.50.48 — la Forma 2 es un FARO aún mayor: la
                // apoteosis absoluta alumbra el doble. v6.50.49 — la
                // Forma 3 es EL TRONO: la luz del arcoíris, BLANCA
                // entera (el blanco que contiene TODOS los colores).
                Vector3 luz = (FormaAscendidaOcho || FormaAscendidaOchoVisual)
                    ? new Vector3(0.96f, 0.92f, 1.02f)   // LAS OFANIM: la luz de acero del trono
                    : FormaAscendidaCuatro
                    ? new Vector3(1.55f, 1.38f, 1.02f)
                    : FormaAscendidaTres
                        ? new Vector3(1.15f, 1.05f, 0.95f)
                        : FormaAscendidaDos
                            ? new Vector3(0.92f, 0.72f, 0.34f)
                            : new Vector3(0.46f, 0.36f, 0.17f);
                Lighting.AddLight(centro - new Vector2(0f, 10f), luz);
            }
        }

        /// <summary>
        /// v6.50.48 — EL VUELO INFINITO · v6.50.49 — EL FIX DEL TIMING
        /// (la causa raíz del «no tienen vuelo infinito» y del salto
        /// sin alas del portador): las banderas ya viven DESDE
        /// UpdateEquips (las encienden los ítems en UpdateAccessory y
        /// UpdateVanity — el mismo patrón que vanilla usa para sus
        /// accesorios: empressBrooch se enciende EXACTAMENTE así), así
        /// que AQUÍ ya son verdaderas. La Insignia del Alba prestada
        /// (wingTime = wingTimeMax mientras no llegue a 0) MÁS el
        /// relleno DURO (wingTime = wingTimeMax SIEMPRE: ni siquiera el
        /// 0 lo detiene — vuelo INFINITO de verdad, sin la ventana
        /// muerta de la insignia). Sin alas puestas y sin montura: la
        /// física de alas se INYECTA (wingsLogic 27, las alas de
        /// Mothron — velocidad de dios, sin las penalidades de hover de
        /// las 22/28/30/31/37/45) con SU tiempo de vuelo — y SIN el
        /// sprite vanilla (Player.wings queda 0: el dibujado de alas
        /// lee Player.wings, no wingsLogic — verificado en el
        /// decompile): las alas que se VEN son las del aura.
        /// </summary>
        public override void PostUpdateEquips()
        {
            if (!VueloDivino) return;
            try
            {
                Player.empressBrooch = true; // la Insignia del Alba prestada (aceleración ×1.75 en el aire)
                if (Player.wingsLogic <= 0 && !Player.mount.Active)
                {
                    Player.wingsLogic = 27;                                   // la física de unas alas (las de Mothron)
                    Player.wingTimeMax = Player.GetWingStats(27).FlyTime;    // su tiempo de vuelo
                }
                if (Player.wingTimeMax > 0)
                    Player.wingTime = Player.wingTimeMax;                    // RELLENO DURO: infinito DE VERDAD
                // Player.wings queda 0: el sprite vanilla NO — las alas del aura SON el visual
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JugadorCosmetico", exRegistro); }
        }

        /// <summary>¿Ya vive mi portador de aura con este modo?</summary>
        private bool EspiarPortador(int modo)
        {
            int tipo = ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAuraPortador>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.type == tipo &&
                    (int)p.ai[0] == modo)
                    return true;
            }
            return false;
        }

        /// <summary>¿Ya vive mi halo de la corona rúnica dorsal?</summary>
        private bool EspiarHaloDorsal()
        {
            int tipo = ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAnilloRunicoDorsal>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.type == tipo)
                    return true;
            }
            return false;
        }

        /// <summary>v6.51.3 — ¿Ya vive mi halo de destellos solares?</summary>
        private bool EspiarBrilloSolar()
        {
            int tipo = ModContent.ProjectileType<Projectiles.Cosmetic.AureolaBrilloSolar>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.type == tipo)
                    return true;
            }
            return false;
        }

        /// <summary>v6.150 — ¿YA vive el halo de los ANILLOS DE SOLES
        /// RÚNICOS de la construcción? (el patrón de EspiarBrilloSolar).</summary>
        private bool EspiarAnillosSol()
        {
            int tipo = ModContent.ProjectileType<Projectiles.Cosmetic.AureolaAnillosSolRunico>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.type == tipo)
                    return true;
            }
            return false;
        }
    }
}
