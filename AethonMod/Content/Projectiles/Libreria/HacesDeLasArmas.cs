using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// Los proyectiles de las armas de haz de la v6.222.
    ///
    /// LA LETRA: «crea nuevas armas al menos 20 con esta nueva librería
    /// combinada y asegúrate de que cada arma se comporte diferente». Un haz
    /// de la librería es un proyectil de la casa (<see cref="HazDeLaLibreria"/>)
    /// que lleva dentro una CONDUCTA (lo que hace) y un PERFIL (cómo luce).
    /// Estas clases son el soporte de cada arma: no traen lógica propia,
    /// porque todo el comportamiento vive en la conducta que el ítem le
    /// entrega al nacer (Content/VFX/Libreria/ConductasDeLasArmas.cs y
    /// ConductasDeLasArmas2.cs). El dibujo es el del motor (SoftGlow).
    /// </summary>

    /// <summary>EL ARMA DE REFERENCIA: la Ira de un Ser Exterior del jugador.</summary>
    public class IraDeUnSerExteriorProyectil : HazDeEfectosProyectil { }

    /// <summary>La Ira del Alba: oro y blanco, con soles corriendo por el haz.</summary>
    public class IraDeUnSerExteriorAlbaProyectil : HazDeEfectosProyectil { }

    /// <summary>La Ira del Eclipse: morado oscuro, con relámpagos y humo de tinta.</summary>
    public class IraDeUnSerExteriorEclipseProyectil : HazDeEfectosProyectil { }

    /// <summary>La Ira de la Marea: azul y turquesa, con anillos de onda.</summary>
    public class IraDeUnSerExteriorMareaProyectil : HazDeEfectosProyectil { }

    /// <summary>La Aguja del Cometa: nueve agujas de oro a ráfagas.</summary>
    public class AgujaDelCometaProyectil : HazDeEfectosProyectil { }

    /// <summary>El Prisma de los Siete Ángulos: el haz que barre alrededor del dueño.</summary>
    public class PrismaDeLosSieteAngulosProyectil : HazDeEfectosProyectil { }

    /// <summary>La Serpiente de Tinta: el conducto que ondula y busca al enemigo.</summary>
    public class SerpienteDeTintaProyectil : HazDeEfectosProyectil { }

    /// <summary>El Látigo de Cometa: cuatro latigazos anchos alternados.</summary>
    public class LatigoDeCometaProyectil : HazDeEfectosProyectil { }

    /// <summary>Los Ojos del Espejo: dos ojos que disparan al cursor.</summary>
    public class OjosDelEspejoProyectil : HazDeEfectosProyectil { }

    /// <summary>La Columna del Cielo: tres columnas verticales que mueren en los bloques.</summary>
    public class ColumnaDelCieloProyectil : HazDeEfectosProyectil { }

    /// <summary>El Veredicto del Alba: la lente que baja escaneando.</summary>
    public class VeredictoDelAlbaProyectil : HazDeEfectosProyectil { }

    /// <summary>El Hilo que Cose: el conducto que pasa por hasta cinco enemigos.</summary>
    public class HiloQueCoseProyectil : HazDeEfectosProyectil { }

    /// <summary>El Trueno del Eco: seis ecos crecientes y el trueno final.</summary>
    public class TruenoDelEcoProyectil : HazDeEfectosProyectil { }

    /// <summary>El Péndulo Empapado: el haz que oscila y se empuja con cada golpe.</summary>
    public class PenduloEmpapadoProyectil : HazDeEfectosProyectil { }

    /// <summary>La Brújula que Fija: gira al cargar y se clava en su presa.</summary>
    public class BrujulaQueFijaProyectil : HazDeEfectosProyectil { }

    /// <summary>El Reloj de las Dos Lunas: seis lunas alternando violeta y oro.</summary>
    public class RelojDeLasDosLunasProyectil : HazDeEfectosProyectil { }
}
