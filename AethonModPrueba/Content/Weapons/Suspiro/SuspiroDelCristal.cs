using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Projectiles.Grimorio;

namespace AethonModPrueba.Content.Weapons.Suspiro
{
    /// <summary>
    /// SuspiroDelCristal — v6.189 — EL ARMA SIMPLE CON EL SONIDO RELAJANTE (T9).
    ///
    /// LA LETRA: «crea una nueva arma simple que dispare el mismo proyectil
    /// basico que el grimorio del eterno, pero para esta nueva arma crea un
    /// efecto de sonido al dispaarar, el efecto de sonido debe ser uno que a
    /// la larga no sea molesto, ni tedioso, ni aburrido, y debe ser relajanta,
    /// es un efecto de sonido que se debe escuchar con cada disparo de esta
    /// nueva arma».
    ///
    /// EL PROYECTIL: EXACTAMENTE EstrellaGrimorioProyectil, el básico del
    /// Grimorio — el mismo cable que GrimorioEterno.Shoot: ai[0] = 0 (el
    /// despertar 0: la estrella violeta de corazón claro, sin anillo, sin
    /// estallido, sin arcos), ai[1] = la semilla del disparo, velocidad 12,
    /// cadencia 22 ticks. El proyectil NO se toca: solo se le dispara.
    ///
    /// EL DAÑO: fijo. El Grimorio nace en 7 y crece con el nivel, el despertar
    /// y la reforja (ModifyWeaponDamage); esta arma NO tiene ese árbol, así que
    /// su número es el de un arma mágica de pre-hardmode (Báculo de Agua 17,
    /// Bastón de Rubí 17) ajustado a su cadencia más lenta y a que su única
    /// estrella muere en la pared o en el primer enemigo: 16 cada 22 ticks.
    ///
    /// EL SONIDO: SuspiroDisparo1..5.wav, QUINTA generación (v6.195, T6,
    /// la letra: «regenera esos sonidos y cámbialos por otros, pero que
    /// todos sean cercanos entre sí» — la Forja, tools/
    /// sonido_suspiro_v6195.py): LA FAMILIA DEL CRISTAL QUE EXHALA — UNA
    /// SOLA VOZ en cinco alturas vecinas (784 · 831 · 880 · 932 · 988 Hz,
    /// de sol5 a si5): un tono vítreo que SE VA (la altura baja 2-4 %
    /// mientras el cuerpo se apaga), cinco parciales armónicos que se
    /// apagan antes cuanto más agudos, un aliento rosa cálido por debajo
    /// (500-2600 Hz, a −14 dB) y una campanilla breve en el ataque. Las
    /// cinco comparten timbre (centroides 2256-2364 Hz, banda del 5 %;
    /// perfil de parciales idéntico) y se distinguen por la altura y el
    /// aliento: son la MISMA voz respirando distinto. TODO VERDE en el QC
    /// de la casa (pico −10 dBFS · 420-460 ms), el de la familia y el de
    /// la diferencia (cinco archivos distintos, alturas a un semitono).
    /// Las cinco voces de la v6.194 (el viento entre cristales: silbido,
    /// lámina, caverna, vapor, astilla — centroides 1285-5059 Hz, cinco
    /// familias distintas) murieron TODAS.
    /// (HISTÓRICO — la TERCERA versión de la v6.191 era:
    /// tools/sonido_suspiro_v6191.py): LA CUERDA DE CRISTAL, un arpa de hielo
    /// — cuerda pulsada a 300 Hz con 10 armónicos exactos cuyo brillo se apaga
    /// en ~70 ms (τ_n = τ₁/n^1,25), una quinta abierta a 450 Hz a −9 dB (solo
    /// armónicos impares), vibrato tardío (4,6 Hz, ±0,5 %, entra de 60 a
    /// 200 ms) y un aliento cálido (rosa 300–1.200 Hz a −16 dB); ataque de
    /// coseno 30 ms, cuerpo 0,42 s, pico −10 dBFS, sin sala. Distinto de los
    /// dos anteriores (v6.189: campana FM 220 Hz + soplo · v6.190: gota
    /// 440→330 con glissando + octava): sin glissando y sin parciales
    /// inarmónicos. Puertas: QC del archivo + timbre (tono fijo, brillo que
    /// cae ≥ 12 dB, ninguna línea no armónica sostenida) + anti-fatiga (16
    /// disparos a la cadencia real: monotonía 100 %, centroide 338 Hz).
    /// PitchVariance 0,03: la variación mínima que quita el «cubo solar» sin
    /// desafinar; MaxInstances 3: la lección de la v6.152 (sin saturar).
    /// </summary>
    public class SuspiroDelCristal : ModItem
    {
        /// <summary>La cadencia del Grimorio (useTime 22). El sonido y su
        /// anti-fatiga la leen de aquí (tools/sonido_suspiro_v6195.py).</summary>
        public const int CadenciaTicks = 22;

        /// <summary>El daño fijo de la estrella.</summary>
        public const int DanoFijo = 16;

        /// <summary>La velocidad de la estrella: la del Grimorio (12).</summary>
        public const float VelocidadEstrella = 12f;

        public override string Texture => "AethonModPrueba/Content/Weapons/Suspiro/SuspiroDelCristal";

        public override void SetDefaults()
        {
            Item.damage = DanoFijo;
            Item.DamageType = DamageClass.Magic;
            Item.width = 26;
            Item.height = 30;
            Item.useTime = CadenciaTicks;
            Item.useAnimation = CadenciaTicks;
            Item.useStyle = ItemUseStyleID.HoldUp;      // como el Grimorio
            Item.knockBack = 3f;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.mana = 4;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 50, 0, 0);
            Item.shoot = ModContent.ProjectileType<EstrellaGrimorioProyectil>();
            Item.shootSpeed = VelocidadEstrella;
            // v6.192 (T3) — LAS CINCO VOCES DEL SUSPIRO (la letra: «es raro y
            //     aburrido, ademas siempre es el mismo, hacer que esa arma
            //     tenga al menos 5 sonidos diferentes que vaya siendo usados
            //     de forma aleatoria»): el UseSound FIJO de UN archivo MUERE
            //     — el sonido se elige AL AZAR en cada disparo (UseItem,
            //     abajo). SuspiroDisparo1..5.wav: la cuerda, la campana de
            //     hielo, el arpa eólica, la gota y la triada rota — TODAS
            //     pasaron el mismo QC y la anti-fatiga de la casa (tools/
            //     sonido_suspiro_v6192.py: TODO VERDE, 5 voces distintas).
        }

        /// <summary>v6.192 (T3) — LA VOZ DE ESTE DISPARO: una de las CINCO al
        /// azar (cada disparo puede sonar distinto — la cadencia es 22 t y el
        /// oido descansa; PitchVariance pequeño porque la voz YA es suya).</summary>
        public override bool? UseItem(Player player)
        {
            if (Main.dedServ) return null;
            try
            {
                Terraria.Audio.SoundStyle voz = new Terraria.Audio.SoundStyle(
                    "AethonModPrueba/Content/Sounds/SuspiroDisparo" + (1 + Main.rand.Next(5)),
                    Terraria.Audio.SoundType.Sound)
                {
                    Volume = 0.9f,
                    PitchVariance = 0.03f,
                    MaxInstances = 3,
                };
                Terraria.Audio.SoundEngine.PlaySound(voz, player.Center);
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SuspiroDelCristal", exRegistro); }
            return null;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo fuente,
            Vector2 posicion, Vector2 velocidad, int tipo, int dano, float retroceso)
        {
            if (tipo <= 0) return false;
            // El rumbo de vanilla ya trae la velocidad (dirección × shootSpeed); sin
            // ella (un disparo sin puntero) sale hacia el cursor a la velocidad del Grimorio.
            Vector2 rumbo = velocidad.LengthSquared() > 0.01f
                ? velocidad
                : player.DirectionTo(Main.MouseWorld) * VelocidadEstrella;
            // LA ESTRELLA BÁSICA DEL GRIMORIO (GrimorioEterno.Shoot — el cable del paquete 27):
            // ai[0] = el nivel de despertar (0 = la básica) · ai[1] = la semilla · ai[2] = libre.
            Projectile.NewProjectile(fuente, posicion, rumbo, tipo, dano, retroceso,
                player.whoAmI, 0f, Main.rand.Next(1, 999999), 0f);
            return false;   // el spawn es nuestro: UNA estrella por uso
        }

        public override void AddRecipes()
        {
            // LA RECETA SENCILLA (la letra: madera + esencias/estrellas): madera, cristal
            // (el nombre) y estrellas fugaces — todo pre-hardmode, sin mesa (como los soles).
            CreateRecipe()
                .AddIngredient(ItemID.Wood, 10)
                .AddIngredient(ItemID.Glass, 8)
                .AddIngredient(ItemID.FallenStar, 6)
                .Register();
        }
    }
}
