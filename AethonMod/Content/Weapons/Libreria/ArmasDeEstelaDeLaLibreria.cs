using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// ArmaDeEstelaDeLaLibreria — v6.222 — LA BASE DE LAS DIEZ ARMAS DE
    /// ESTELA de la librería combinada.
    ///
    /// A diferencia de las armas de haz (que nacen una sola vez y viven
    /// mientras su conducta las mantenga), estas disparan un proyectil de la
    /// casa en cada uso, y cada proyectil lleva la estela que la librería le
    /// tiene registrada en SistemaDeEstelas. Cada arma hija dice qué dispara
    /// y sus números; las que disparan de una forma especial (tres plumas, el
    /// arpa de siete notas…) lo hacen en su Shoot.
    /// </summary>
    public abstract class ArmaDeEstelaDeLaLibreria : ModItem
    {
        /// <summary>El proyectil de la casa que dispara.</summary>
        protected abstract int TipoDeProyectil { get; }

        /// <summary>El daño de cada golpe.</summary>
        protected abstract int Daño { get; }

        /// <summary>Los ticks de la animación de uso.</summary>
        protected abstract int Uso { get; }

        /// <summary>El retroceso de cada golpe.</summary>
        protected abstract float Retroceso { get; }

        /// <summary>La velocidad de salida (px por tick).</summary>
        protected abstract float Velocidad { get; }

        /// <summary>El maná que cuesta cada uso.</summary>
        protected virtual int Mana => 5;

        /// <summary>El sonido de cada uso.</summary>
        protected virtual SoundStyle Sonido => SoundID.Item122.WithPitchOffset(0.35f);

        public override void SetDefaults()
        {
            Item.width = 40;
            Item.height = 40;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = Uso;
            Item.useAnimation = Uso;
            Item.shoot = TipoDeProyectil;
            Item.shootSpeed = Velocidad;
            Item.damage = Daño;
            Item.knockBack = Retroceso;
            Item.mana = Mana;
            Item.DamageType = DamageClass.Magic;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(0, 1, 0, 0);
            Item.UseSound = Sonido;
        }

        public override void AddRecipes()
        {
            // LA VÍA DE REPUESTO de la casa: madera de siempre, para practicar gratis.
            CreateRecipe().AddIngredient(ItemID.Wood, 10).Register();
        }
    }

    /// <summary>La Chispa Rúnica: el glifo que entra en órbita alrededor de su presa.</summary>
    public class ChispaRunica : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<ChispaRunicaProyectil>();
        protected override int Daño => 22;
        protected override int Uso => 16;
        protected override float Retroceso => 2f;
        protected override float Velocidad => 15f;
        protected override int Mana => 5;
    }

    /// <summary>El Fuego Fatuo: la llama lenta que quema con la quemadura del vacío exterior.</summary>
    public class FuegoFatuo : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<FuegoFatuoProyectil>();
        protected override int Daño => 28;
        protected override int Uso => 24;
        protected override float Retroceso => 1f;
        protected override float Velocidad => 6f;
        protected override int Mana => 8;
        protected override SoundStyle Sonido => SoundID.Item122.WithPitchOffset(-0.3f);
    }

    /// <summary>El Abanico de Plumas: tres plumas que frenan, esperan y se lanzan.</summary>
    public class AbanicoDePlumas : ArmaDeEstelaDeLaLibreria
    {
        /// <summary>La separación de las tres plumas (radianes).</summary>
        public const float Abre = 0.16f;

        protected override int TipoDeProyectil => ModContent.ProjectileType<AbanicoDePlumasProyectil>();
        protected override int Daño => 20;
        protected override int Uso => 22;
        protected override float Retroceso => 2f;
        protected override float Velocidad => 20f;
        protected override int Mana => 7;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockBack)
        {
            float rumbo = velocity.ToRotation();
            Vector2 boca = position + rumbo.ToRotationVector2() * 20f;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 paso = (rumbo + i * Abre).ToRotationVector2() * Item.shootSpeed;
                Projectile.NewProjectile(source, boca, paso, type, damage, knockBack, player.whoAmI);
            }
            return false;
        }
    }

    /// <summary>La Jabalina de Escarcha: el dardo rapidísimo que hiela y congela el golpe.</summary>
    public class JabalinaDeEscarcha : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<JabalinaDeEscarchaProyectil>();
        protected override int Daño => 34;
        protected override int Uso => 18;
        protected override float Retroceso => 3f;
        protected override float Velocidad => 32f;
        protected override int Mana => 6;
        protected override SoundStyle Sonido => SoundID.Item1.WithPitchOffset(0.2f);
    }

    /// <summary>El Relámpago Encadenado: el rayo viaja de cuerpo en cuerpo.</summary>
    public class RelampagoEncadenado : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<RelampagoEncadenadoProyectil>();
        protected override int Daño => 30;
        protected override int Uso => 22;
        protected override float Retroceso => 2f;
        protected override float Velocidad => 20f;
        protected override int Mana => 8;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockBack)
        {
            // El rumbo general del zigzag vive en ai[2]: se fija al nacer.
            Vector2 boca = position + velocity.SafeNormalize(Vector2.UnitX) * 20f;
            Projectile rayo = Projectile.NewProjectileDirect(source, boca, velocity, type, damage,
                knockBack, player.whoAmI);
            rayo.ai[2] = velocity.ToRotation();
            return false;
        }
    }

    /// <summary>El Cometa de Tinta: el arco que salpica tinta al caer.</summary>
    public class CometaDeTinta : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<CometaDeTintaProyectil>();
        protected override int Daño => 40;
        protected override int Uso => 30;
        protected override float Retroceso => 3f;
        protected override float Velocidad => 13f;
        protected override int Mana => 9;
        protected override SoundStyle Sonido => SoundID.Item122.WithPitchOffset(-0.45f);
    }

    /// <summary>Los Anillos del Vacío: el anillo hueco que crece golpeando con su borde.</summary>
    public class AnillosDelVacio : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<AnillosDelVacioProyectil>();
        protected override int Daño => 26;
        protected override int Uso => 26;
        protected override float Retroceso => 2.5f;
        protected override float Velocidad => 5f;
        protected override int Mana => 9;
        protected override SoundStyle Sonido => SoundID.Item122.WithPitchOffset(-0.6f);
    }

    /// <summary>La Vela del Alba: se planta donde apunta el cursor y gira un haz a su alrededor.</summary>
    public class VelaDelAlba : ArmaDeEstelaDeLaLibreria
    {
        /// <summary>Lo más cerca que se planta del jugador (px).</summary>
        public const float Minimo = 40f;

        /// <summary>Lo más lejos que se planta del jugador (px).</summary>
        public const float Maximo = 420f;

        protected override int TipoDeProyectil => ModContent.ProjectileType<VelaDelAlbaProyectil>();
        protected override int Daño => 18;
        protected override int Uso => 30;
        protected override float Retroceso => 0f;
        protected override float Velocidad => 16f;
        protected override int Mana => 12;
        protected override SoundStyle Sonido => SoundID.Item122.WithPitchOffset(-0.2f);

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockBack)
        {
            // La distancia hasta el cursor vive en ai[2]: la vela vuela justo
            // hasta allí y se planta.
            Vector2 boca = position + velocity.SafeNormalize(Vector2.UnitX) * 20f;
            float distancia = System.Math.Clamp(Vector2.Distance(boca, Main.MouseWorld), Minimo, Maximo);
            Projectile vela = Projectile.NewProjectileDirect(source, boca, velocity, type, damage,
                knockBack, player.whoAmI);
            vela.ai[2] = distancia;
            return false;
        }
    }

    /// <summary>El Cuerno de la Marea: la ola que corre, salta y rebota empujando.</summary>
    public class CuernoDeLaMarea : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<CuernoDeLaMareaProyectil>();
        protected override int Daño => 44;
        protected override int Uso => 30;
        protected override float Retroceso => 9f;
        protected override float Velocidad => 11f;
        protected override int Mana => 10;
        protected override SoundStyle Sonido => SoundID.Item122.WithPitchOffset(-0.5f);
    }

    /// <summary>El Arpa de Estrellas: siete notas de siete colores; cada séptimo uso, un acorde.</summary>
    public class ArpaDeEstrellas : ArmaDeEstelaDeLaLibreria
    {
        /// <summary>La separación de las siete estrellas del acorde (radianes).</summary>
        public const float SeparaElAcorde = 0.13f;

        // La nota que toca cada jugador: una cuenta por jugador (whoAmI).
        private static readonly int[] _nota = new int[256];

        /// <summary>La nota que le toca a un jugador (de 0 a 6) y su cuenta avanza.</summary>
        public static int NotaSiguiente(int jugador)
        {
            if (jugador < 0 || jugador >= _nota.Length) return 0;
            _nota[jugador]++;
            return (_nota[jugador] - 1) % ArpaDeEstrellasProyectil.Notas;
        }

        /// <summary>El sonido de cada nota: más aguda cuanto más alta la nota.</summary>
        public static SoundStyle SonidoDeLaNota(int nota)
            => SoundID.Item26.WithPitchOffset(-0.3f + (nota % ArpaDeEstrellasProyectil.Notas) * 0.1f);

        protected override int TipoDeProyectil => ModContent.ProjectileType<ArpaDeEstrellasProyectil>();
        protected override int Daño => 24;
        protected override int Uso => 14;
        protected override float Retroceso => 2f;
        protected override float Velocidad => 19f;
        protected override int Mana => 5;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockBack)
        {
            int nota = NotaSiguiente(player.whoAmI);
            bool acorde = nota == ArpaDeEstrellasProyectil.Notas - 1;
            float rumbo = velocity.ToRotation();
            Vector2 boca = position + rumbo.ToRotationVector2() * 20f;
            int cuantas = acorde ? ArpaDeEstrellasProyectil.Notas : 1;

            for (int i = 0; i < cuantas; i++)
            {
                // El acorde reparte las siete notas en abanico; la nota sola va derecha.
                int cual = acorde ? i : nota;
                float desvio = acorde ? (i - 3) * SeparaElAcorde : 0f;
                float hacia = rumbo + desvio;
                Vector2 paso = hacia.ToRotationVector2() * Item.shootSpeed;
                Projectile estrella = Projectile.NewProjectileDirect(source, boca, paso, type, damage,
                    knockBack, player.whoAmI);
                estrella.ai[1] = cual;      // la nota (su color y su onda)
                estrella.ai[2] = hacia;     // el rumbo general de la onda
            }

            Terraria.Audio.SoundEngine.PlaySound(SonidoDeLaNota(nota), boca);
            return false;
        }
    }

    /// <summary>
    /// MetronomoTardio — v6.223 — EL METRÓNOMO TARDÍO: el arma única de la
    /// v6.223, basada en el Delayed Tardus Metron de Asuka R♯ (R. Kreutz)
    /// de Guilty Gear Strive. La varita-reloj dispara la esfera solar que
    /// viaja lenta dentro de su cubo de caras espaciales abiertas; al
    /// herir a alguien la esfera queda colgada de su presa y la golpea
    /// hasta tres veces (una cada 22 ticks), luego las caras se cierran
    /// sobre la esfera, el conjunto brilla y estalla en área sobre ella.
    ///
    /// La regla R8 de la casa: toda arma nueva llega al jugador (la bolsa
    /// de los efectos y el regalo al entrar al mundo).
    /// </summary>
    public class MetronomoTardio : ArmaDeEstelaDeLaLibreria
    {
        protected override int TipoDeProyectil => ModContent.ProjectileType<MetronomoTardioProyectil>();
        protected override int Daño => 26;
        protected override int Uso => 22;               // el compás del metrónomo
        protected override float Retroceso => 2.5f;
        protected override float Velocidad => 5f;       // LENTA: la deriva del original
        protected override int Mana => 8;
        protected override SoundStyle Sonido => SoundID.Item122.WithPitchOffset(-0.25f);

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.rare = ItemRarityID.LightRed;          // el arma única de la versión
            Item.value = Item.buyPrice(0, 2, 0, 0);
        }
    }
}
