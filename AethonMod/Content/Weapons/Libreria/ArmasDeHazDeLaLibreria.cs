using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Weapons.Libreria
{
    /// <summary>
    /// Las dieciséis ARMAS DE HAZ de la librería combinada de la v6.222.
    ///
    /// LA LETRA: «usa el ataque Ira de un Ser Exterior y crea una nueva arma
    /// con ese nombre para que sea usado siempre como referencia de ataque de
    /// haz del jefe y del grimorio del eterno […] con los nuevos efectos crea
    /// 3 nuevas versiones de Ira de un Ser Exterior […] crea nuevas armas al
    /// menos 20 con esta nueva librería combinada».
    ///
    /// La primera es EL ARMA DE REFERENCIA (la Ira de un Ser Exterior: la
    /// misma conducta que dispara el jefe Aethon Sellado y el grimorio del
    /// Eterno). Las tres siguientes son sus versiones con los efectos nuevos
    /// (alba, eclipse, marea). Las otras doce son armas de haz propias, cada
    /// una con su conducta y su forma de comportarse.
    ///
    /// Los números de cada arma viven aquí; el comportamiento, en la conducta.
    /// </summary>

    /// <summary>
    /// EL ARMA DE REFERENCIA DEL MOD: la Ira de un Ser Exterior del jugador.
    /// Es el mismo haz del jefe y del grimorio (misma conducta, mismo
    /// perfil, mismos sonidos): lo que hace esta arma es lo que hace el jefe.
    /// </summary>
    public class IraDeUnSerExterior : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<IraDeUnSerExteriorProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaIraDelArma();
        protected override int Daño => 48;
        protected override int Uso => 30;
        protected override float Retroceso => 2f;
        protected override int Mana => 8;
    }

    /// <summary>La Ira del Alba: oro y blanco, con soles corriendo por el haz.</summary>
    public class IraDeUnSerExteriorAlba : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<IraDeUnSerExteriorAlbaProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaIraDelAlba();
        protected override int Daño => 44;
        protected override int Uso => 30;
        protected override float Retroceso => 2f;
        protected override int Mana => 8;
    }

    /// <summary>La Ira del Eclipse: morado oscuro, con relámpagos y humo de tinta.</summary>
    public class IraDeUnSerExteriorEclipse : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<IraDeUnSerExteriorEclipseProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaIraDelEclipse();
        protected override int Daño => 70;
        protected override int Uso => 34;
        protected override float Retroceso => 3f;
        protected override int Mana => 12;
    }

    /// <summary>La Ira de la Marea: azul y turquesa, con anillos de onda.</summary>
    public class IraDeUnSerExteriorMarea : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<IraDeUnSerExteriorMareaProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaIraDelMarea();
        protected override int Daño => 40;
        protected override int Uso => 30;
        protected override float Retroceso => 1.5f;
        protected override int Mana => 8;
    }

    /// <summary>La Aguja del Cometa: nueve agujas de oro disparadas a ráfagas.</summary>
    public class AgujaDelCometa : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<AgujaDelCometaProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaAgujaDelCometa();
        protected override int Daño => 30;
        protected override int Uso => 24;
        protected override float Retroceso => 0f;
        protected override int Mana => 6;
    }

    /// <summary>El Prisma de los Siete Ángulos: el haz gira alrededor del dueño cambiando de color.</summary>
    public class PrismaDeLosSieteAngulos : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<PrismaDeLosSieteAngulosProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaPrismaDeLosSieteAngulos();
        protected override int Daño => 42;
        protected override int Uso => 30;
        protected override float Retroceso => 2f;
        protected override int Mana => 8;
    }

    /// <summary>La Serpiente de Tinta: el conducto que ondula y busca al enemigo.</summary>
    public class SerpienteDeTinta : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<SerpienteDeTintaProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaSerpienteDeTinta();
        protected override int Daño => 34;
        protected override int Uso => 30;
        protected override float Retroceso => 2f;
        protected override int Mana => 7;
    }

    /// <summary>El Látigo de Cometa: cuatro latigazos anchos alternados.</summary>
    public class LatigoDeCometa : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<LatigoDeCometaProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaLatigoDeCometa();
        protected override int Daño => 46;
        protected override int Uso => 28;
        protected override float Retroceso => 1f;
        protected override int Mana => 7;
    }

    /// <summary>Los Ojos del Espejo: dos ojos flotan a los lados del dueño y disparan al cursor.</summary>
    public class OjosDelEspejo : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<OjosDelEspejoProyectil>();

        /// <summary>Cada ojo nace con su propia conducta (ver Disparar).</summary>
        protected override ConductaDeHaz CrearConducta() => new ConductaOjoIzquierdoDelEspejo();

        protected override int Daño => 30;
        protected override int Uso => 30;
        protected override float Retroceso => 1.5f;
        protected override int Mana => 10;

        /// <summary>El arma de dos haces: el ojo izquierdo y el ojo derecho.</summary>
        protected override void Disparar(IEntitySource fuente, Vector2 boca, float rumbo,
            int daño, float retroceso, Player jugador)
        {
            NacerElOjo(fuente, boca, rumbo, daño, retroceso, jugador, new ConductaOjoIzquierdoDelEspejo());
            NacerElOjo(fuente, boca, rumbo, daño, retroceso, jugador, new ConductaOjoDerechoDelEspejo());
        }

        private void NacerElOjo(IEntitySource fuente, Vector2 boca, float rumbo, int daño,
            float retroceso, Player jugador, ConductaDeHaz conducta)
        {
            Projectile ojo = HazDeLaLibreria.Nacer(fuente, TipoDeHaz, boca, rumbo, daño, retroceso,
                jugador.whoAmI, conducta);
            if (ojo != null) ojo.DamageType = Item.DamageType;
        }
    }

    /// <summary>La Columna del Cielo: tres columnas verticales que mueren en los bloques.</summary>
    public class ColumnaDelCielo : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<ColumnaDelCieloProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaColumnaDelCielo();
        protected override int Daño => 55;
        protected override int Uso => 30;
        protected override float Retroceso => 3f;
        protected override int Mana => 9;

        /// <summary>
        /// EL ARMA QUE CAE DEL CIELO: el haz no nace en la mano, nace ya en su
        /// columna (sobre el cursor). El cursor solo lo conoce la máquina del
        /// dueño; la posición de nacimiento del proyectil sí viaja a todas las
        /// demás (es el mensaje de siempre), así que el servidor y los otros
        /// jugadores ven la primera columna donde cae de verdad.
        /// </summary>
        protected override void Disparar(IEntitySource fuente, Vector2 boca, float rumbo,
            int daño, float retroceso, Player jugador)
        {
            Vector2 columna = new Vector2(Main.MouseWorld.X, Main.MouseWorld.Y - ConductaColumnaDelCielo.Altura);
            Projectile haz = HazDeLaLibreria.Nacer(fuente, TipoDeHaz, columna, MathHelper.PiOver2, daño, retroceso,
                jugador.whoAmI, CrearConducta());
            if (haz != null) haz.DamageType = Item.DamageType;
        }
    }

    /// <summary>El Veredicto del Alba: la lente baja escaneando el suelo y congela el golpe.</summary>
    public class VeredictoDelAlba : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<VeredictoDelAlbaProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaVeredictoDelAlba();
        protected override int Daño => 60;
        protected override int Uso => 34;
        protected override float Retroceso => 3f;
        protected override int Mana => 11;

        /// <summary>
        /// LA LENTE NACE SOBRE EL CURSOR (no en la mano): por la misma razón que
        /// la Columna del Cielo — la posición de nacimiento viaja a todas las
        /// máquinas y el cursor no.
        /// </summary>
        protected override void Disparar(IEntitySource fuente, Vector2 boca, float rumbo,
            int daño, float retroceso, Player jugador)
        {
            Projectile haz = HazDeLaLibreria.Nacer(fuente, TipoDeHaz, Main.MouseWorld, MathHelper.PiOver2, daño,
                retroceso, jugador.whoAmI, CrearConducta());
            if (haz != null) haz.DamageType = Item.DamageType;
        }
    }

    /// <summary>El Hilo que Cose: el conducto pasa por hasta cinco enemigos, cosiéndolos.</summary>
    public class HiloQueCose : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<HiloQueCoseProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaHiloQueCose();
        protected override int Daño => 36;
        protected override int Uso => 30;
        protected override float Retroceso => 2f;
        protected override int Mana => 8;
    }

    /// <summary>El Trueno del Eco: seis ecos crecientes y el trueno final.</summary>
    public class TruenoDelEco : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<TruenoDelEcoProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaTruenoDelEco();
        protected override int Daño => 38;
        protected override int Uso => 30;
        protected override float Retroceso => 2f;
        protected override int Mana => 9;
    }

    /// <summary>El Péndulo Empapado: el haz oscila y se empuja con cada golpe.</summary>
    public class PenduloEmpapado : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<PenduloEmpapadoProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaPenduloEmpapado();
        protected override int Daño => 40;
        protected override int Uso => 30;
        protected override float Retroceso => 2f;
        protected override int Mana => 7;
    }

    /// <summary>La Brújula que Fija: gira mientras carga y se clava en su presa.</summary>
    public class BrujulaQueFija : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<BrujulaQueFijaProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaBrujulaQueFija();
        protected override int Daño => 46;
        protected override int Uso => 30;
        protected override float Retroceso => 2.5f;
        protected override int Mana => 8;
    }

    /// <summary>El Reloj de las Dos Lunas: seis lunas alternan violeta y oro.</summary>
    public class RelojDeLasDosLunas : ArmaDeHazDeLaLibreria
    {
        protected override int TipoDeHaz => ModContent.ProjectileType<RelojDeLasDosLunasProyectil>();
        protected override ConductaDeHaz CrearConducta() => new ConductaRelojDeLasDosLunas();
        protected override int Daño => 58;
        protected override int Uso => 30;
        protected override float Retroceso => 3f;
        protected override int Mana => 12;
    }
}
