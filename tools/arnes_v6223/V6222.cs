// AethonArnes/V6222.cs — EL BANCO DE LA v6.222 (solo sandbox; NUNCA se publica).
//
// LA LETRA: «crea nuevas armas al menos 20 con esta nueva libreria combinada
// y asegurate de que cada arma se comporte diferente e incluye la mayor
// cantidad de efectos posibles» · «todas las nuevas armas ponlas en la misma
// bolsa y daselas al jugador» · «analiza los mensajes de muerte causadas por
// el mod y arreglalos».
//
// Un modo, de servidor (este sandbox no tiene gráficos: el SpriteBatch de FNA
// no se crea, así que no hay fotogramas):
//   armas222 — sin jefe. (1) Lo estático: la referencia (la Ira de un Ser
//              Exterior del arma, del grimorio y del jefe), los textos de
//              muerte YA COMPUESTOS por el juego en español y en inglés, las
//              recetas, la bolsa de 34 (las 33 de la v6.222 más el Metrónomo
//              Tardío de la v6.223) y las 30 estelas. (2) La entrega real
//              al entrar al mundo. (3) La bolsa al abrirse. (4) Las 26 armas
//              una a una: nacen por el Shoot de su propio ítem y corren su IA
//              de verdad contra muñecos sujetos, con el daño resuelto por el
//              propio juego (la puerta del dueño: véase DanarComoDueno221).
//
// LO QUE ESTE BANCO NO PUEDE VER: en un servidor dedicado la conducta del
// haz no lee el cursor (MandaElCursor exige la máquina del dueño), así que
// las armas que persiguen al ratón corren aquí con el rumbo del nacimiento;
// el polvo, las luces, el sonido y el dibujo solo existen en el cliente.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonMod.Content.Items.Bolsas;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.Weapons.Libreria;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const string S222 = "SONDA de la v6.222";

        private static int _v222Bien, _v222Mal, _v222FallosCasa, _v222Paso, _v222PasoEn;
        private static bool _v222Cerrado;
        private static int _v222Fila, _v222Columna, _v222TipoBolsa, _v222TipoMuñeco = -1, _v222Arma;
        private static readonly int[] _v222TiposArma = new int[26], _v222TiposProyectil = new int[26];
        // la 34.ª arma de la bolsa: el Metrónomo Tardío, la única de la v6.223 (se cuenta, se quita y se vuelve a entregar como las demás)
        private static int _v223TipoMetronomo;

        // ── lo que se mide del arma que corre ahora ──
        private static readonly List<int> _v222Muñecos = new List<int>();
        private static readonly List<Vector2> _v222Fijo = new List<Vector2>();
        private static readonly int[] _v222Golpes = new int[8];          // golpes que recibió cada muñeco (todo StrikeNPC)
        private static readonly long[] _v222VidaAntes = new long[8], _v222MinDe = new long[8];
        private static readonly List<int> _v222Nacidos = new List<int>();   // casillas vivas de los proyectiles del arma
        private static readonly HashSet<PerfilDeHaz> _v222Perfiles = new HashSet<PerfilDeHaz>();
        private static readonly HashSet<uint> _v222Colores = new HashSet<uint>();
        private static readonly HashSet<int> _v222Notas = new HashSet<int>();
        private static Vector2 _v222Jugador, _v222Rumbo, _v222Cursor, _v222Boca, _v222NacioColumna, _v222Planta;
        private static int _v222NacidosTotal, _v222Encendidos, _v222Lunas, _v222VecesQueGolpeo, _v222Fase;
        private static bool _v222Encendido, _v222EstabaEncendido, _v222SinNaN, _v222Empujado, _v222Embistio, _v222Salpico, _v222Plantada, _v222Cortada, _v222AvisoNaN;
        private static bool _v222Murio;                       // algún proyectil del arma ya murió antes de la medida
        private static bool _v222SegundoCometa;               // el cometa: ya salió el segundo (el medido)
        private static Vector2 _v222Caida;                    // dónde murió el cometa (el centro de su salpicadura)
        private static float _v222RumboMin, _v222RumboMax, _v222BocaMin, _v222BocaMax, _v222Radio, _v222LargoActual;

        // ── el programa de las 26 armas ──
        private static readonly string[] Armas222 =
        {
            "IraDeUnSerExterior", "IraDeUnSerExteriorAlba", "IraDeUnSerExteriorEclipse", "IraDeUnSerExteriorMarea",
            "AgujaDelCometa", "PrismaDeLosSieteAngulos", "SerpienteDeTinta", "LatigoDeCometa", "OjosDelEspejo",
            "ColumnaDelCielo", "VeredictoDelAlba", "HiloQueCose", "TruenoDelEco", "PenduloEmpapado", "BrujulaQueFija",
            "RelojDeLasDosLunas", "ChispaRunica", "FuegoFatuo", "AbanicoDePlumas", "JabalinaDeEscarcha",
            "RelampagoEncadenado", "CometaDeTinta", "AnillosDelVacio", "VelaDelAlba", "CuernoDeLaMarea", "ArpaDeEstrellas",
        };
        private static readonly string[] Proyectiles222 =
        {
            "IraDeUnSerExteriorProyectil", "IraDeUnSerExteriorAlbaProyectil", "IraDeUnSerExteriorEclipseProyectil",
            "IraDeUnSerExteriorMareaProyectil", "AgujaDelCometaProyectil", "PrismaDeLosSieteAngulosProyectil",
            "SerpienteDeTintaProyectil", "LatigoDeCometaProyectil", "OjosDelEspejoProyectil", "ColumnaDelCieloProyectil",
            "VeredictoDelAlbaProyectil", "HiloQueCoseProyectil", "TruenoDelEcoProyectil", "PenduloEmpapadoProyectil",
            "BrujulaQueFijaProyectil", "RelojDeLasDosLunasProyectil", "ChispaRunicaProyectil", "FuegoFatuoProyectil",
            "AbanicoDePlumasProyectil", "JabalinaDeEscarchaProyectil", "RelampagoEncadenadoProyectil", "CometaDeTintaProyectil",
            "AnillosDelVacioProyectil", "VelaDelAlbaProyectil", "CuernoDeLaMareaProyectil", "ArpaDeEstrellasProyectil",
        };
        // El nombre español exacto que el juego debe dar a cada arma.
        private static readonly string[] Nombres222 =
        {
            "Ira de un Ser Exterior", "Ira de un Ser Exterior: Alba", "Ira de un Ser Exterior: Eclipse", "Ira de un Ser Exterior: Marea",
            "Aguja del Cometa", "Prisma de los Siete Ángulos", "Serpiente de Tinta", "Látigo de Cometa", "Ojos del Espejo",
            "Columna del Cielo", "Veredicto del Alba", "Hilo que Cose", "Trueno del Eco", "Péndulo Empapado", "Brújula que Fija",
            "Reloj de las Dos Lunas", "Chispa Rúnica", "Fuego Fatuo", "Abanico de Plumas", "Jabalina de Escarcha",
            "Relámpago Encadenado", "Cometa de Tinta", "Anillos del Vacío", "Vela del Alba", "Cuerno de la Marea", "Arpa de Estrellas",
        };
        // El mismo nombre, como se cita en el texto de una comprobación.
        private static readonly string[] Cita222 =
        {
            "la Ira de un Ser Exterior (el arma de referencia)", "la Ira de un Ser Exterior: Alba", "la Ira de un Ser Exterior: Eclipse",
            "la Ira de un Ser Exterior: Marea", "la Aguja del Cometa", "el Prisma de los Siete Ángulos", "la Serpiente de Tinta",
            "el Látigo de Cometa", "los Ojos del Espejo", "la Columna del Cielo", "el Veredicto del Alba", "el Hilo que Cose",
            "el Trueno del Eco", "el Péndulo Empapado", "la Brújula que Fija", "el Reloj de las Dos Lunas", "la Chispa Rúnica",
            "el Fuego Fatuo", "el Abanico de Plumas", "la Jabalina de Escarcha", "el Relámpago Encadenado", "el Cometa de Tinta",
            "los Anillos del Vacío", "la Vela del Alba", "el Cuerno de la Marea", "el Arpa de Estrellas",
        };
        // La conducta de haz de cada arma de haz (las 16 primeras); null en las estelas.
        private static readonly Type[] Conducta222 =
        {
            typeof(ConductaIraDelArma), typeof(ConductaIraDelAlba), typeof(ConductaIraDelEclipse), typeof(ConductaIraDelMarea),
            typeof(ConductaAgujaDelCometa), typeof(ConductaPrismaDeLosSieteAngulos), typeof(ConductaSerpienteDeTinta),
            typeof(ConductaLatigoDeCometa), typeof(ConductaOjosDelEspejo), typeof(ConductaColumnaDelCielo),
            typeof(ConductaVeredictoDelAlba), typeof(ConductaHiloQueCose), typeof(ConductaTruenoDelEco),
            typeof(ConductaPenduloEmpapado), typeof(ConductaBrujulaQueFija), typeof(ConductaRelojDeLasDosLunas),
            null, null, null, null, null, null, null, null, null, null,
        };
        // El tick en que se miden (el arma ya ha hecho lo suyo) y el tick en que ya debe estar muerta.
        private static readonly int[] Ventana222 =
            { 200, 200, 200, 200, 60, 200, 160, 70, 130, 60, 140, 160, 120, 140, 150, 160, 150, 90, 150, 40, 100, 120, 80, 260, 160, 170 };
        // EL FIN DE CADA UNA (con margen): el haz muere 50 ticks después de su
        // último disparo; las estelas, cuando se les acaba su tiempo (o antes,
        // si mueren al tocar algo: el cometa y la jabalina).
        private static readonly int[] Fin222 =
            { 790, 760, 930, 790, 210, 406, 490, 204, 410, 152, 410, 468, 222, 520, 370, 896, 201, 301, 162, 52, 112, 242, 92, 361, 241, 212 };
        // Las veces que el haz se enciende (las armas a ráfagas) durante su vida; 1 en las continuas.
        private static readonly int[] Encendidos222 = { 1, 1, 1, 1, 9, 1, 1, 4, 1, 3, 3, 2, 7, 1, 1, 6 };

        private static void C222(string que, bool bien, string detalle = "")
        {
            if (bien) _v222Bien++; else _v222Mal++;
            Registrar("v6.222 · " + _modo.ToUpper() + " · " + (bien ? "BIEN" : "MAL") + " — " + que
                + (detalle.Length > 0 ? " · " + detalle : ""));
            if (bien) return;
            FalloSonda(S222, que);
            // El aviso en el registro de la casa: así el veredicto de siempre
            // («registro de la casa: FALLOS=0») también se pone en rojo.
            AethonMod.Content.Systems.RegistroSistema.Fallo("ArnesBanco6222", new Exception(_modo + ": " + que));
        }

        private static void Avanzar222()
        {
            _v222Paso++;
            _v222PasoEn = _tick + 1;   // el siguiente paso empieza en t = 0 (su preparación)
        }

        internal static void AnotarGolpe222(NPC npc)
        {
            if (npc == null) return;
            int k = _v222Muñecos.IndexOf(npc.whoAmI);
            if (k >= 0 && k < _v222Golpes.Length) _v222Golpes[k]++;
        }

        private static bool EsNaN(Vector2 v)
            => float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsInfinity(v.X) || float.IsInfinity(v.Y);

        private static bool CambiarIdioma222(GameCulture.CultureName nombre)
        {
            try
            {
                LanguageManager.Instance.SetLanguage(GameCulture.FromCultureName(nombre));
                return Language.ActiveCulture.Name == GameCulture.FromCultureName(nombre).Name;
            }
            catch (Exception ex)
            {
                AvisoUnaVez("idioma222", "v6.222: el juego no cambió de idioma: " + ex.Message);
                return false;
            }
        }

        // ══════════════════════════ EL MODO «armas222» ══════════════════════════

        private static void PasoArmas222()
        {
            if (_v222Cerrado) return;
            try
            {
                int t = _tick - _v222PasoEn;
                if (_v222Paso == 0) { Estaticos222(); Avanzar222(); return; }
                if (_v222Paso == 1) { Entrega222(); Avanzar222(); return; }
                if (_v222Paso == 2) { Bolsa222(); Avanzar222(); return; }
                if (_v222Paso >= 3 && _v222Paso <= 28) { Arma222(_v222Paso - 3, t); return; }
                CerrarArmas222();
            }
            catch (Exception ex)
            {
                C222("el banco de las 26 armas corre sin caerse (paso " + _v222Paso + ")", false, ex.GetType().Name + ": " + ex.Message);
                CerrarArmas222();
            }
        }

        private static void Estaticos222()
        {
            _v222FallosCasa = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            BancoTerreno(false);   // la pista despejada: nada choca con bloques
            // La fila del suelo y la columna del jugador TAL COMO estaban al preparar (el juego
            // mueve su punto de aparición durante la corrida; la pista no se mueve).
            _v222Fila = Main.spawnTileY;
            _v222Columna = Main.spawnTileX;
            Registrar("v6.222 · ARMAS222 · AVISO — este sandbox no tiene gráficos (el SpriteBatch de FNA no se crea en servidor): "
                + "no hay fotogramas; el banco mide la lógica de cada arma en servidor");

            // ── EL IDIOMA: el español vive solo en es-ES ──
            bool espanol = CambiarIdioma222(GameCulture.CultureName.Spanish);
            C222("el juego cambia al español (es-ES, el único archivo en español que trae el mod)", espanol,
                "cultura activa " + Language.ActiveCulture.Name);
            string quemaduraEs = Language.GetTextValue("Mods.AethonMod.Buffs.QuemaduraVacioExterior.DisplayName");

            // ── LAS 26 ARMAS: tipo, receta, nombre y consejo en español ──
            int sanas = 0, conReceta = 0, conNombre = 0, conConsejo = 0;
            string faltan = "", detalles = "", nombresMal = "", consejosMal = "";
            for (int i = 0; i < 26; i++)
            {
                if (!ModContent.TryFind<ModItem>("AethonMod/" + Armas222[i], out ModItem it)) { faltan += Armas222[i] + " "; continue; }
                if (!ModContent.TryFind<ModProjectile>("AethonMod/" + Proyectiles222[i], out ModProjectile mp)) { faltan += Proyectiles222[i] + " "; continue; }
                _v222TiposArma[i] = it.Type;
                _v222TiposProyectil[i] = mp.Type;
                Item prueba = new Item();
                prueba.SetDefaults(it.Type);
                bool sana = prueba.shoot == mp.Type && prueba.damage > 0 && prueba.useTime > 0 && prueba.mana >= 0
                    && prueba.noMelee && prueba.DamageType == DamageClass.Magic;
                if (sana) sanas++; else detalles += Armas222[i] + " ";
                for (int r = 0; r < Recipe.numRecipes; r++)
                {
                    Recipe rec = Main.recipe[r];
                    if (rec == null || rec.createItem == null || rec.createItem.type != it.Type) continue;
                    foreach (Item ing in rec.requiredItem)
                        if (ing.type == ItemID.Wood && ing.stack == 10) conReceta++;
                }
                string claveNombre = "Mods.AethonMod.Items." + Armas222[i] + ".DisplayName";
                if (Language.GetTextValue(claveNombre) == Nombres222[i]) conNombre++; else nombresMal += Armas222[i] + " ";
                string claveConsejo = "Mods.AethonMod.Items." + Armas222[i] + ".Tooltip";
                string consejo = Language.GetTextValue(claveConsejo);
                if (consejo != claveConsejo && consejo.Trim().Length > 3) conConsejo++; else consejosMal += Armas222[i] + " ";
            }
            C222("las 26 armas nuevas existen en el contenido del mod (ítem + proyectil)", sanas == 26 && faltan.Length == 0,
                "sanas " + sanas + "/26" + (faltan.Length > 0 ? " · faltan " + faltan : "") + (detalles.Length > 0 ? " · mal definidas " + detalles : ""));
            C222("las 26 armas son mágicas, disparan SU proyectil con daño y cadencia propios y cuestan maná", sanas == 26, "armas " + sanas + "/26");
            C222("las 26 armas tienen su receta de 10 madera (la vía de repuesto de la casa)", conReceta == 26, "recetas " + conReceta + "/26");
            C222("las 26 armas tienen su nombre en español dentro del juego", conNombre == 26,
                "nombres " + conNombre + "/26" + (nombresMal.Length > 0 ? " · distintos " + nombresMal : ""));
            C222("las 26 armas tienen su consejo en español (ninguna clave en crudo)", conConsejo == 26,
                "consejos " + conConsejo + "/26" + (consejosMal.Length > 0 ? " · en crudo " + consejosMal : ""));

            // ── CADA ARMA ES DISTINTA: 17 conductas de haz y 10 clases de estela ──
            // (Los Ojos del Espejo no tienen conducta propia: disparan las dos de sus ojos.)
            int distintos = 0;
            var numeros = new HashSet<int>();
            var clasesDeEstela = new HashSet<string>();
            for (int i = 0; i < 16; i++)
            {
                int numero = Efectos.Conducto.NumeroDe(Conducta222[i]);
                if (numero >= 0 && numeros.Add(numero)) distintos++;
            }
            numeros.Add(Efectos.Conducto.NumeroDe(typeof(ConductaOjoIzquierdoDelEspejo)));
            numeros.Add(Efectos.Conducto.NumeroDe(typeof(ConductaOjoDerechoDelEspejo)));
            for (int i = 16; i < 26; i++) clasesDeEstela.Add(Proyectiles222[i]);
            C222("las 16 armas de haz tienen 17 conductas distintas (cada ojo del espejo la suya) y las 10 estelas, 10 clases distintas",
                distintos == 15 && numeros.Count == 17 && clasesDeEstela.Count == 10,
                "conductas de arma " + distintos + "/15 + los dos ojos · números de conducta distintos " + numeros.Count + "/17 · clases de estela " + clasesDeEstela.Count + "/10");

            // ── LA REFERENCIA: la Ira de un Ser Exterior del arma, del jefe y del grimorio ──
            PerfilDeHaz pArma = new ConductaIraDelArma().Perfil, pJefe = new ConductaIraDelJefe().Perfil, pGrimorio = new ConductaIraDelGrimorio().Perfil;
            bool mismoNombre = pArma.Nombre == "Ira de un Ser Exterior" && pJefe.Nombre == "Ira de un Ser Exterior" && pGrimorio.Nombre == "Ira de un Ser Exterior";
            bool mismaPaleta = pArma.Paleta.Length == pJefe.Paleta.Length && pJefe.Paleta.Length == pGrimorio.Paleta.Length;
            for (int i = 0; mismaPaleta && i < pArma.Paleta.Length; i++)
                if (pArma.Paleta[i] != pJefe.Paleta[i] || pArma.Paleta[i] != pGrimorio.Paleta[i]) mismaPaleta = false;
            C222("la Ira de un Ser Exterior del arma, la del jefe Aethon Sellado y la del grimorio son el mismo haz (nombre y paleta)", mismoNombre && mismaPaleta,
                "arma «" + pArma.Nombre + "» · jefe «" + pJefe.Nombre + "» · grimorio «" + pGrimorio.Nombre + "» · paleta igual " + (mismaPaleta ? "sí" : "no"));
            string nombreHazHostil = Language.GetTextValue("Mods.AethonMod.Projectiles.HazHostilDeEfectosProyectil.DisplayName");
            string nombreHazAmigo = Language.GetTextValue("Mods.AethonMod.Projectiles.HazDeEfectosProyectil.DisplayName");
            string nombreDelArma = Language.GetTextValue("Mods.AethonMod.Projectiles.IraDeUnSerExteriorProyectil.DisplayName");
            C222("el haz del jefe, el haz de la librería y el proyectil del arma de referencia se llaman «Ira de un Ser Exterior»",
                nombreHazHostil == "Ira de un Ser Exterior" && nombreHazAmigo == "Ira de un Ser Exterior" && nombreDelArma == "Ira de un Ser Exterior",
                "hostil «" + nombreHazHostil + "» · librería «" + nombreHazAmigo + "» · arma «" + nombreDelArma + "»");
            int numeroDelJefe = Efectos.Conducto.NumeroDe(typeof(ConductaIraDelJefe));
            PerfilDeHaz perfilDelJefe = (Efectos.Conducto.Crear(numeroDelJefe) ?? new ConductaIraDelGrimorio()).Perfil;
            C222("la conducta del jefe se construye por su número y trae el conducto largo (6000 px) que llega a 4560 px",
                perfilDelJefe.Nombre == "Ira de un Ser Exterior" && perfilDelJefe.Largo == 6000f && Math.Abs(perfilDelJefe.AlcanceDeColision - 0.76f) < 0.0001f,
                "largo " + perfilDelJefe.Largo.ToString("0") + " · alcance de colisión " + perfilDelJefe.AlcanceDeColision.ToString("0.00"));
            PerfilDeHaz alba = new ConductaIraDelAlba().Perfil, eclipse = new ConductaIraDelEclipse().Perfil, marea = new ConductaIraDelMarea().Perfil;
            bool versiones = alba.Nombre != pArma.Nombre && eclipse.Nombre != pArma.Nombre && marea.Nombre != pArma.Nombre
                && !MismaPaleta222(alba, pArma) && !MismaPaleta222(eclipse, pArma) && !MismaPaleta222(marea, pArma)
                && !MismaPaleta222(alba, eclipse) && !MismaPaleta222(alba, marea) && !MismaPaleta222(eclipse, marea);
            C222("las tres versiones nuevas de la Ira (Alba, Eclipse, Marea) tienen nombre y luz propios", versiones,
                "«" + alba.Nombre + "» · «" + eclipse.Nombre + "» · «" + marea.Nombre + "» · relámpagos del eclipse " + eclipse.Relampagos);

            // ── LOS POLVOS Y LAS ESTELAS DE LA BIBLIOTECA ──
            // v6.223 — 30 clases: las 19 de siempre + las 10 armas de estela + el Metrónomo Tardío (la única arma nueva de esa versión)
            C222("el mod apunta 30 clases de proyectil con estela y ninguna queda sin resolver",
                SistemaDeEstelas.Registradas == 30 && SistemaDeEstelas.Resueltas == 30 && SistemaDeEstelas.ClasesSinResolver().Length == 0,
                "registradas " + SistemaDeEstelas.Registradas + " · resueltas " + SistemaDeEstelas.Resueltas);
            int conEstela = 0; string sinEstela = "";
            for (int i = 16; i < 26; i++)
            {
                if (SistemaDeEstelas.TieneEstela(_v222TiposProyectil[i]) && Efectos.Mascaras.Ficha(SistemaDeEstelas.PinturaDe(_v222TiposProyectil[i]).Mascara) != null) conEstela++;
                else sinEstela += Proyectiles222[i] + " ";
            }
            C222("las 10 estelas nuevas nacen con la máscara del catálogo de la librería única", conEstela == 10,
                "con estela " + conEstela + "/10" + (sinEstela.Length > 0 ? " · sin estela " + sinEstela : ""));

            // ── LOS BUFFS QUE YA NO EXISTEN ──
            bool cosmica = ModContent.TryFind<ModBuff>("AethonMod/QuemaduraCosmica", out ModBuff _);
            bool juicio = ModContent.TryFind<ModBuff>("AethonMod/JuicioDelAlba", out ModBuff _);
            bool vacio = ModContent.TryFind<ModBuff>("AethonMod/QuemaduraVacioExterior", out ModBuff quemadura);
            _v222TipoQuemadura = vacio ? quemadura.Type : 0;   // la quemadura que deben dejar el fuego fatuo, el cometa y la vela
            C222("la Quemadura Cósmica ya no existe: la única quemadura del mod es la del vacío exterior", !cosmica && vacio,
                "quemadura cósmica " + (cosmica ? "VIVE" : "borrada") + " · quemadura del vacío exterior " + (vacio ? "vive" : "FALTA"));
            C222("el Juicio del Alba ya no existe como estado (nadie lo aplicaba desde la v6.100)", !juicio, juicio ? "todavía vive" : "borrado");

            // ── LA 34.ª ARMA DE LA BOLSA: el Metrónomo Tardío, la única de la v6.223 ──
            _v223TipoMetronomo = ModContent.TryFind<ModItem>("AethonMod/MetronomoTardio", out ModItem metronomoTardio) ? metronomoTardio.Type : 0;
            C222("el Metrónomo Tardío (la única arma nueva de la v6.223) existe y la bolsa lo cuenta como tal, aparte de las 26",
                _v223TipoMetronomo > 0 && BolsaDeLasArmasDeEfectos.EsElArmaDeLaV6223(_v223TipoMetronomo)
                && !BolsaDeLasArmasDeEfectos.EsNuevaDeLaV6222(_v223TipoMetronomo),
                "tipo " + _v223TipoMetronomo + " · EsElArmaDeLaV6223 "
                + (_v223TipoMetronomo > 0 && BolsaDeLasArmasDeEfectos.EsElArmaDeLaV6223(_v223TipoMetronomo))
                + " · EsNuevaDeLaV6222 " + (_v223TipoMetronomo > 0 && BolsaDeLasArmasDeEfectos.EsNuevaDeLaV6222(_v223TipoMetronomo)));

            // ── LA BOLSA Y EL COFRE (por reflexión sobre Contenido, que es protected) ──
            MethodInfo contenido = typeof(BolsaCategoria).GetMethod("Contenido", BindingFlags.NonPublic | BindingFlags.Instance);
            ModItem bolsa = null, maestra = null;
            foreach (ModItem it in ModContent.GetContent<ModItem>())
            {
                if (it.GetType().Name == "BolsaDeLasArmasDeEfectos") bolsa = it;
                if (it.GetType().Name == "BolsaMaestra") maestra = it;
            }
            bool dentroBien = false, enElCofre = false;
            string detalle = "no se encontró la bolsa";
            if (bolsa != null && contenido != null)
            {
                _v222TipoBolsa = bolsa.Type;
                var dentro = (List<(int tipo, int pila)>)contenido.Invoke(bolsa, null);
                int propias = 0, repetidas = 0, deLaV6223 = 0;
                var vistas = new HashSet<int>();
                foreach (var par in dentro)
                {
                    if (!vistas.Add(par.tipo)) repetidas++;
                    if (Array.IndexOf(_v222TiposArma, par.tipo) >= 0 && par.pila == 1) propias++;
                    if (par.tipo == _v223TipoMetronomo && par.pila == 1) deLaV6223++;
                }
                dentroBien = dentro.Count == 34 && propias == 26 && deLaV6223 == 1 && repetidas == 0;
                detalle = "dentro " + dentro.Count + " · las 26 de la v6.222 " + propias + " · el Metrónomo de la v6.223 " + deLaV6223
                    + " · repetidas " + repetidas;
                if (maestra != null)
                {
                    var cofre = (List<(int tipo, int pila)>)contenido.Invoke(maestra, null);
                    foreach (var par in cofre) if (par.tipo == bolsa.Type) enElCofre = true;
                }
            }
            C222("la Bolsa de las Armas de Efectos contiene 34 armas (las 7 de la v6.221 + las 26 de la v6.222 + el Metrónomo Tardío de la v6.223), cada una una sola vez", dentroBien, detalle);
            C222("la bolsa viaja dentro de la Bolsa Maestra (el cofre de la casa)", enElCofre, maestra == null ? "no se encontró la Bolsa Maestra" : "en la lista " + (enElCofre ? "sí" : "no"));

            // ── LOS MENSAJES DE MUERTE, YA COMPUESTOS POR EL JUEGO ──
            MensajesDeMuerte222(true);

            bool ingles = CambiarIdioma222(GameCulture.CultureName.English);
            string quemaduraEn = Language.GetTextValue("Mods.AethonMod.Buffs.QuemaduraVacioExterior.DisplayName");
            C222("al cambiar de idioma el juego recarga los textos del mod (es-ES y en-US)", espanol && ingles && quemaduraEs != quemaduraEn && quemaduraEs.Length > 0,
                "es-ES «" + quemaduraEs + "» · en-US «" + quemaduraEn + "»");
            MensajesDeMuerte222(false);
            CambiarIdioma222(GameCulture.CultureName.Spanish);   // el resto del banco corre en español (la base del mod)
        }

        private static bool MismaPaleta222(PerfilDeHaz a, PerfilDeHaz b)
        {
            if (a.Paleta.Length != b.Paleta.Length) return false;
            for (int i = 0; i < a.Paleta.Length; i++) if (a.Paleta[i] != b.Paleta[i]) return false;
            return true;
        }

        private static readonly Regex Tecnico222 = new Regex("[a-z][A-Z]|Projectile|Proj\\b|^NPC", RegexOptions.Compiled);

        /// <summary>
        /// Todo proyectil hostil del mod mata con su nombre de juego: aquí se
        /// comprueba que ese nombre es un nombre de verdad y se compone el
        /// mensaje real con la misma función que usa el juego al morir.
        /// </summary>
        private static void MensajesDeMuerte222(bool espanol)
        {
            string idioma = espanol ? "español" : "inglés";
            string mensajeDelHaz = "", nombreDelHaz = "", mensajeDelDios = "", mensajeDelSello = "", aviso = "";
            int hostiles = 0, conNombre = 0, crudos = 0, tecnicos = 0, conMensaje = 0;
            string sinNombre = "", crudeza = "", tecnico = "";
            foreach (ModProjectile mp in ModContent.GetContent<ModProjectile>())
            {
                if (!mp.Projectile.hostile) continue;
                hostiles++;
                string clave = "Mods.AethonMod.Projectiles." + mp.Name + ".DisplayName";
                string nombre = Language.GetTextValue(clave);
                if (nombre == clave || string.IsNullOrWhiteSpace(nombre)) { crudos++; crudeza += mp.Name + " "; }
                else if (Tecnico222.IsMatch(nombre) || nombre == mp.Name) { tecnicos++; tecnico += nombre + " "; }
                else conNombre++;
                // LA COMPOSICIÓN REAL: es la función a la que llega PlayerDeathReason.ByProjectile.
                string mensaje = Lang.CreateDeathMessage("Jugador", -1, -1, 0, -1, mp.Type, 0).ToString();
                if (nombre.Length > 0 && mensaje.Contains(nombre)) conMensaje++;
                if (mp.GetType() == typeof(HazHostilDeEfectosProyectil)) { nombreDelHaz = nombre; mensajeDelHaz = mensaje; }
                // v6.222 — el rayo del dios Aethon Recuerdo TAMBIÉN es la Ira de un
                // Ser Exterior (la carta): ya no existe un proyectil propio que
                // medir; el mismo haz hostil de la librería es su rayo.
                if (mp.Name == "JefeRC2Proj") mensajeDelDios = mensaje;   // retirado en la v6.222: queda vacío a propósito
                if (mp.Name == "HazDelSelloProyectil" || mp.Name == "HazSolarSelladoProyectil") mensajeDelSello += " ‹" + mensaje + "›";
            }
            string clavePlantilla = "DeathSource.Projectile";
            bool plantilla = Language.GetTextValue(clavePlantilla) != clavePlantilla;
            // El español es la base del mod: allí un nombre técnico de clase
            // también es un fallo. El inglés se audita al terminar el mod
            // (decisión del autor): allí solo falla una clave en crudo, y los
            // nombres técnicos quedan anotados como medida.
            C222("los " + hostiles + " proyectiles hostiles del mod tienen nombre de juego en " + idioma
                + (espanol ? " (ninguna clave en crudo ni un nombre técnico de clase)" : " (ninguna clave en crudo)"),
                crudos == 0 && hostiles > 0 && (!espanol || tecnicos == 0), "con nombre " + conNombre + "/" + hostiles
                + (crudos > 0 ? " · en crudo " + crudeza : "") + (tecnicos > 0 ? " · técnicos " + tecnico : ""));
            if (!espanol && tecnicos > 0)
                Registrar("v6.222 · ARMAS222 · MEDIDA — nombres de proyectil pendientes de la auditoría final del inglés (" + tecnicos + "): " + tecnico);
            C222("el mensaje de muerte de un proyectil del mod se compone en " + idioma + " con el nombre de ese proyectil",
                plantilla && conMensaje == hostiles, "compuestos " + conMensaje + "/" + hostiles);
            if (espanol)
                C222("el haz del jefe Aethon Sellado mata como «Ira de un Ser Exterior» (ya no como rayo concentrado)",
                    nombreDelHaz == "Ira de un Ser Exterior" && mensajeDelHaz.Contains("Ira de un Ser Exterior")
                    && !mensajeDelHaz.Contains("Rayo Concentrado"), "mensaje " + mensajeDelHaz);
            else
                C222("en inglés el haz del jefe Aethon Sellado mata como «Wrath of an Outer Being» (ya no como «Concentrated»)",
                    mensajeDelHaz.Contains("Wrath of an Outer Being") && !mensajeDelHaz.Contains("Concentrated"), "mensaje " + mensajeDelHaz);
            aviso = "en " + idioma + " — el haz del jefe (Aethon Sellado y Aethon Recuerdo, el mismo de la librería): " + mensajeDelHaz + " · " + mensajeDelSello;
            Registrar("v6.222 · ARMAS222 · MEDIDA — mensajes de muerte reales " + aviso);

            // Los jefes que matan por contacto: su nombre entra en el mensaje de contacto.
            string[] clases = { "AethonRecuerdo", "AethonRecuerdoCompleto", "AethonRecuerdoOscuro", "AethonSellado", "ElCronista", "GrimorioDormido", "SirvienteDeOjoDelSello", "SirvienteDeOjoSellado" };
            int bien = 0;
            string nombres = "";
            foreach (string c in clases)
            {
                if (!ModContent.TryFind<ModNPC>("AethonMod/" + c, out ModNPC mn)) continue;
                string clave = "Mods.AethonMod.NPCs." + c + ".DisplayName";
                string nombre = Language.GetTextValue(clave);
                string mensaje = Language.GetText("DeathSource.NPC").WithFormatArgs("Jugador", nombre).Value;
                nombres += " ‹" + mensaje + "›";
                if (nombre != clave && mensaje.Contains(nombre)) bien++;
            }
            C222("los 8 monstruos del mod que matan por contacto tienen nombre de juego en " + idioma + " y entran en el mensaje de contacto", bien == clases.Length,
                bien + "/" + clases.Length);
            Registrar("v6.222 · ARMAS222 · MEDIDA — mensajes de muerte por contacto en " + idioma + ":" + nombres);
        }

        private static void Quitar222(Player p, int tipo)
        {
            for (int i = 0; i < 58; i++)
                if (p.inventory[i] != null && p.inventory[i].type == tipo) p.inventory[i].TurnToAir();
            for (int i = 0; i < Main.maxItems; i++)
                if (Main.item[i] != null && Main.item[i].active && Main.item[i].type == tipo) Main.item[i].active = false;
        }

        private static int Total222(Player p, int tipo) => CuentaEnInventario221(p, tipo) + CuentaEnElSuelo221(tipo);

        private static void Entrega222()
        {
            Player p = Main.player[0];
            int tipo = _v222TipoBolsa;
            // el jugador de prueba empieza SIN la bolsa, SIN ninguna de las 26 armas y SIN el Metrónomo
            for (int i = 0; i < 26; i++) Quitar222(p, _v222TiposArma[i]);
            Quitar222(p, _v223TipoMetronomo);
            Quitar222(p, tipo);
            var deLaCasa = p.GetModPlayer<global::AethonMod.Content.Players.JugadorDePruebas>();
            bool llevaNada = !BolsaDeLasArmasDeEfectos.LlevaElKit(p);
            int hueco = -1;
            for (int i = 10; i < 58 && hueco < 0; i++) if (p.inventory[i] == null || p.inventory[i].IsAir) hueco = i;
            int trasEntrar = -1, enInventario = -1, trasSegunda = -1, conUnArma = -1, trasTercera = -1, conElMetrónomo = -1, trasCuarta = -1;
            bool llevaBolsa = false, llevaArma = false, llevaMetrónomo = false;
            int myViejo = Main.myPlayer, redVieja = Main.netMode;
            try
            {
                Main.myPlayer = 0;
                Main.netMode = 0;
                deLaCasa.OnEnterWorld();
                trasEntrar = Total222(p, tipo);
                RecogerDelSuelo(p);
                enInventario = CuentaEnInventario221(p, tipo);
                llevaBolsa = BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                deLaCasa.OnEnterWorld();
                trasSegunda = Total222(p, tipo);
                // la v6.223 apretó la regla: un arma de las 26 de la v6.222 ya NO basta para «llevar el kit»
                Quitar222(p, tipo);
                if (hueco >= 0) p.inventory[hueco].SetDefaults(_v222TiposArma[0]);
                llevaArma = BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                deLaCasa.OnEnterWorld();
                conUnArma = Total222(p, tipo);
                if (hueco >= 0) p.inventory[hueco].TurnToAir();
                // la bolsa que le nació al que solo traía un arma sigue en el
                // suelo: «quedarse sin nada» es sin bolsa, sin arma y sin nada
                // a los pies (v6.223: el paso anterior ya sí le nace una bolsa)
                Quitar222(p, tipo);
                deLaCasa.OnEnterWorld();
                trasTercera = Total222(p, tipo);
                // y quien solo trae el Metrónomo Tardío (la única de la v6.223) sí «lleva el kit»
                Quitar222(p, tipo);
                if (hueco >= 0) p.inventory[hueco].SetDefaults(_v223TipoMetronomo);
                llevaMetrónomo = BolsaDeLasArmasDeEfectos.LlevaElKit(p);
                deLaCasa.OnEnterWorld();
                conElMetrónomo = Total222(p, tipo);
                if (hueco >= 0) p.inventory[hueco].TurnToAir();
                deLaCasa.OnEnterWorld();
                trasCuarta = Total222(p, tipo);
            }
            finally { Main.myPlayer = myViejo; Main.netMode = redVieja; }
            C222("quien no lleva la bolsa ni ninguna de las armas nuevas no «lleva el kit»", llevaNada);
            C222("la Bolsa de las Armas de Efectos nace al entrar al mundo por el gancho real de la casa (una sola)", trasEntrar == 1 && hueco >= 0,
                "nacen " + trasEntrar + " · hueco libre para el arma " + hueco);
            C222("tras la recogida del juego la bolsa está en el inventario (una)", enInventario == 1, "en inventario " + enInventario);
            C222("con la bolsa en el inventario el jugador «lleva el kit»", llevaBolsa);
            C222("entrar al mundo una segunda vez no duplica la bolsa", trasSegunda == 1, "total " + trasSegunda);
            C222("quien solo trae un arma de las 26 de la v6.222 (sin la bolsa) ya NO «lleva el kit»: desde la v6.223 la bolsa le vuelve a nacer al entrar (una)",
                !llevaArma && conUnArma == 1, "lleva el kit " + llevaArma + " · bolsas " + conUnArma);
            C222("quien solo trae el Metrónomo Tardío de la v6.223 (sin la bolsa) «lleva el kit» y NO recibe otra bolsa",
                llevaMetrónomo && conElMetrónomo == 0, "lleva el kit " + llevaMetrónomo + " · bolsas " + conElMetrónomo);
            C222("al quedarse sin nada, la bolsa vuelve a nacer al entrar (una)", trasTercera == 1, "total " + trasTercera);
            C222("y al quedarse sin nada otra vez, la bolsa vuelve a nacer (una)", trasCuarta == 1, "total " + trasCuarta);
        }

        private static int[] ConteoDeLas34(Player p)
        {
            int[] conteo = new int[34];   // 0–25 las de la v6.222 · 26–32 las de la v6.221 · 33 el Metrónomo Tardío de la v6.223
            for (int i = 0; i < 58; i++)
            {
                if (p.inventory[i] == null) continue;
                int k = Array.IndexOf(_v222TiposArma, p.inventory[i].type);
                if (k >= 0) conteo[k] += p.inventory[i].stack;
                k = Array.IndexOf(_v221TiposArma, p.inventory[i].type);
                if (k >= 0) conteo[26 + k] += p.inventory[i].stack;
                if (p.inventory[i].type == _v223TipoMetronomo && _v223TipoMetronomo > 0) conteo[33] += p.inventory[i].stack;
            }
            for (int i = 0; i < Main.maxItems; i++)
            {
                Item it = Main.item[i];
                if (it == null || !it.active) continue;
                int k = Array.IndexOf(_v222TiposArma, it.type);
                if (k >= 0) conteo[k] += it.stack;
                k = Array.IndexOf(_v221TiposArma, it.type);
                if (k >= 0) conteo[26 + k] += it.stack;
                if (it.type == _v223TipoMetronomo && _v223TipoMetronomo > 0) conteo[33] += it.stack;
            }
            return conteo;
        }

        private static string Junto222(int[] conteo)
        {
            int total = 0, unas = 0;
            foreach (int c in conteo) { total += c; if (c == 1) unas++; }
            return "armas " + total + "/" + conteo.Length + " · una de cada " + unas + "/" + conteo.Length;
        }

        private static void Bolsa222()
        {
            Player p = Main.player[0];
            // las siete de la v6.221, para contarlas también
            for (int i = 0; i < 7; i++)
                if (ModContent.TryFind<ModItem>("AethonMod/" + Armas221[i], out ModItem vieja)) _v221TiposArma[i] = vieja.Type;
            ModItem bolsa = ModContent.Find<ModItem>("AethonMod/BolsaDeLasArmasDeEfectos");
            Quitar222(p, _v222TipoBolsa);
            for (int i = 0; i < 26; i++) Quitar222(p, _v222TiposArma[i]);
            for (int i = 0; i < 7; i++) Quitar222(p, _v221TiposArma[i]);
            Quitar222(p, _v223TipoMetronomo);

            bolsa.RightClick(p);
            int[] primera = ConteoDeLas34(p);
            bool todas = true;
            foreach (int c in primera) if (c != 1) todas = false;
            C222("abrir la bolsa entrega exactamente las 34 armas (las 26 de la v6.222, las 7 anteriores y el Metrónomo Tardío), una de cada", todas, Junto222(primera));

            bolsa.RightClick(p);
            int[] segunda = ConteoDeLas34(p);
            bool sinDuplicar = true;
            foreach (int c in segunda) if (c != 1) sinDuplicar = false;
            C222("abrir la bolsa otra vez no duplica ninguna arma", sinDuplicar, Junto222(segunda));

            int cual = 15;   // el Reloj de las Dos Lunas
            Quitar222(p, _v222TiposArma[cual]);
            bolsa.RightClick(p);
            int[] tercera = ConteoDeLas34(p);
            bool soloEsa = tercera[cual] == 1;
            for (int i = 0; i < 34; i++) if (i != cual && tercera[i] != 1) soloEsa = false;
            C222("al perder una de las armas nuevas, la bolsa devuelve solo esa", soloEsa, Junto222(tercera));

            // el jugador se queda con las 34 (las armas se prueban luego una a una por su propio ítem)
        }

        // ══════════════════════════ LAS 26 ARMAS, UNA A UNA ══════════════════════════

        private static void Limpiar222()
        {
            foreach (int i in _v222Muñecos)
                if (i >= 0 && i < Main.maxNPCs && Main.npc[i] != null) Main.npc[i].active = false;
            _v222Muñecos.Clear();
            _v222Fijo.Clear();
            _v222Nacidos.Clear();
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i] != null && Main.projectile[i].active) Main.projectile[i].active = false;
        }

        private static int Muñeco222(Vector2 centro)
        {
            // El muñeco negro de la casa, con su CENTRO en «centro».
            if (_v222TipoMuñeco < 0)
            {
                foreach (ModNPC m in ModContent.GetContent<ModNPC>())
                    if (m.GetType().Name.IndexOf("MunecoNegro", StringComparison.Ordinal) >= 0) { _v222TipoMuñeco = m.Type; break; }
                if (_v222TipoMuñeco < 0) _v222TipoMuñeco = NPCID.TargetDummy;
            }
            int idx = NPC.NewNPC(Main.player[0].GetSource_FromThis(), (int)centro.X, (int)centro.Y + 22, _v222TipoMuñeco);
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx] != null)
            {
                NPC n = Main.npc[idx];
                n.position = new Vector2(centro.X - n.width / 2f, centro.Y - n.height / 2f);
                _v222Muñecos.Add(idx);
                _v222Fijo.Add(n.position);
            }
            else idx = -1;
            return idx;
        }

        // La vida del muñeco la clava su propia IA (9.999.999, y se regenera
        // cada segundo): se cuenta la vida PERDIDA tick a tick contra la que
        // tenía justo antes del golpe, además de los golpes que anota el
        // GlobalNPC del arnés (GolpesDelArnes6222).
        private static void SujetarMuñecos222()
        {
            for (int k = 0; k < _v222Muñecos.Count && k < _v222VidaAntes.Length; k++)
            {
                NPC n = Main.npc[_v222Muñecos[k]];
                if (n == null || !n.active) continue;
                n.position = _v222Fijo[k];
                n.velocity = Vector2.Zero;
                if (_v222VidaAntes[k] > 0 && n.life < _v222VidaAntes[k] - 1) _v222MinDe[k] = Math.Min(_v222MinDe[k], n.life);
                _v222VidaAntes[k] = n.life;
            }
        }

        private static bool PerdioVida222(int k)
        {
            if (k < 0 || k >= _v222Muñecos.Count || k >= _v222Golpes.Length) return false;
            NPC n = Main.npc[_v222Muñecos[k]];
            return _v222Golpes[k] > 0 || _v222MinDe[k] < long.MaxValue || (n != null && n.active && n.life < n.lifeMax - 1);
        }

        private static int Heridos222(int cuantos)
        {
            int n = 0;
            for (int k = 0; k < cuantos; k++) if (PerdioVida222(k)) n++;
            return n;
        }

        private static string GolpesTexto222(int cuantos)
        {
            string s = "";
            for (int k = 0; k < cuantos; k++) s += (k > 0 ? " " : "") + _v222Golpes[k];
            return s;
        }

        private static NPC MuñecoN222(int k)
        {
            if (k < 0 || k >= _v222Muñecos.Count) return null;
            int i = _v222Muñecos[k];
            return i >= 0 && i < Main.maxNPCs ? Main.npc[i] : null;
        }

        private static bool Quemado222(int k, int buff)
        {
            NPC n = MuñecoN222(k);
            return n != null && buff > 0 && n.HasBuff(buff);
        }

        private static List<Projectile> Vivos222()
        {
            var vivos = new List<Projectile>();
            foreach (int i in _v222Nacidos)
                if (i >= 0 && i < Main.maxProjectiles && Main.projectile[i] != null && Main.projectile[i].active
                    && Main.projectile[i].type == _v222TiposProyectil[_v222Arma])
                    vivos.Add(Main.projectile[i]);
            return vivos;
        }

        /// <summary>
        /// EL USO REAL DEL ARMA: el ratón del juego se pone en «mira» y se
        /// llama al Shoot del propio ítem (la puerta del dueño abierta: véase
        /// Nacer221). Si el ítem deja que el juego nazca el proyectil (el
        /// Shoot de siempre), lo nace el arnés como lo haría el jugador.
        /// Devuelve cuántos proyectiles nuevos nacieron.
        /// </summary>
        private static int UsarElArma222(int arma, Player p, Vector2 dir, Vector2 mira)
        {
            Item objeto = new Item(_v222TiposArma[arma]);
            Vector2 velocidad = dir * objeto.shootSpeed;
            int mi = Main.myPlayer;
            try
            {
                Main.myPlayer = 0;
                Main.mouseX = (int)(mira.X - Main.screenPosition.X);
                Main.mouseY = (int)(mira.Y - Main.screenPosition.Y);
                bool naceElJuego = objeto.ModItem.Shoot(p, new EntitySource_ItemUse_WithAmmo(p, objeto, 1),
                    p.MountedCenter, velocidad, objeto.shoot, objeto.damage, objeto.knockBack);
                if (naceElJuego)
                    Projectile.NewProjectile(p.GetSource_ItemUse(objeto), p.MountedCenter, velocidad, objeto.shoot, objeto.damage, objeto.knockBack, 0);
            }
            finally { Main.myPlayer = mi; }
            int nacidos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || pr.type != _v222TiposProyectil[arma] || pr.owner != 0) continue;
                if (!_v222Nacidos.Contains(i)) { _v222Nacidos.Add(i); nacidos++; }
            }
            _v222NacidosTotal += nacidos;
            return nacidos;
        }

        private static void Arma222(int arma, int t)
        {
            Player p = Main.player[0];
            if (t == 0) { PrepararArma222(arma, p); return; }

            // el jugador de pie y quieto (varias armas empujan a su dueño: se mira antes de sujetarlo)
            if (p.velocity.Length() > 3f) _v222Empujado = true;
            p.position = _v222Jugador;
            p.velocity = Vector2.Zero;
            p.fallStart = (int)(p.position.Y / 16f);

            // el arpa se tañe siete veces (cada 20 ticks)
            if (arma == 25 && t >= 20 && t <= 120 && t % 20 == 0) UsarElArma222(arma, p, _v222Rumbo, _v222Cursor);

            SujetarMuñecos222();
            SistemaDeEstelas.Actualizar();

            List<Projectile> vivos = Vivos222();
            // LOS OJOS DEL ESPEJO: los muñecos se ponen sobre cada haz real, ya nacido.
            if (arma == 8 && t == 2)
                foreach (Projectile pr in vivos)
                    if (pr.ModProjectile is HazDeLaLibreria hazOjo && hazOjo.Conducta != null)
                        Muñeco222(hazOjo.Conducta.Boca + hazOjo.Conducta.Rumbo.ToRotationVector2() * 260f);

            foreach (Projectile pr in vivos)
            {
                RevisarNaN222(pr);
                if (!pr.hostile) DanarComoDueno221(pr);   // la puerta del dueño
                if (pr.ModProjectile is HazDeLaLibreria haz && haz.Conducta != null)
                {
                    ConductaDeHaz c = haz.Conducta;
                    if (haz.Encendido && !_v222EstabaEncendido) _v222Encendidos++;
                    if (haz.Encendido) _v222Encendido = true;
                    _v222EstabaEncendido = haz.Encendido;
                    _v222RumboMin = Math.Min(_v222RumboMin, c.Rumbo);
                    _v222RumboMax = Math.Max(_v222RumboMax, c.Rumbo);
                    _v222BocaMin = Math.Min(_v222BocaMin, c.Boca.Y);
                    _v222BocaMax = Math.Max(_v222BocaMax, c.Boca.Y);
                    _v222Perfiles.Add(c.Perfil);
                    if (arma == 5) _v222Colores.Add(c.Perfil.ColorEn(pr.ai[0]).PackedValue);
                    if (arma == 15 && ConductaRelojDeLasDosLunas.LunaActual(pr.ai[0]) > _v222Lunas)
                        _v222Lunas = ConductaRelojDeLasDosLunas.LunaActual(pr.ai[0]);
                }
                if (pr.ModProjectile is AbanicoDePlumasProyectil pluma && pluma.Embistio) _v222Embistio = true;
                if (pr.ModProjectile is RelampagoEncadenadoProyectil rayo && rayo.SaltosDados > _v222Fase) _v222Fase = rayo.SaltosDados;
                if (pr.ModProjectile is CometaDeTintaProyectil cometa && cometa.Salpico) _v222Salpico = true;
                if (arma == 17)
                {
                    NPC cerca = MuñecoN222(0);
                    if (cerca != null) _v222DistanciaMin = Math.Min(_v222DistanciaMin, Vector2.Distance(pr.Center, cerca.Center));
                }
                if (pr.ModProjectile is AnillosDelVacioProyectil anillo)
                {
                    _v222Radio = Math.Max(_v222Radio, anillo.Radio);
                    _v222VecesQueGolpeo = Math.Max(_v222VecesQueGolpeo, anillo.VecesQueGolpeo);
                }
                if (pr.ModProjectile is VelaDelAlbaProyectil vela)
                {
                    if (vela.Plantada) _v222Plantada = true;
                    _v222LargoActual = Math.Max(_v222LargoActual, vela.LargoActual);
                    _v222VecesQueGolpeo = Math.Max(_v222VecesQueGolpeo, vela.VecesQueGolpeo);
                    if (vela.LargoActual > 1f && vela.LargoActual < VelaDelAlbaProyectil.Largo - 1f) _v222Cortada = true;
                    if (vela.Plantada) _v222Planta = pr.Center;
                }
                if (pr.ModProjectile is CuernoDeLaMareaProyectil cuerno)
                {
                    if (cuerno.SaltosDados > _v222Fase) _v222Fase = cuerno.SaltosDados;
                    _v222VecesQueGolpeo = Math.Max(_v222VecesQueGolpeo, cuerno.VecesQueGolpeo);
                }
                if (pr.ModProjectile is ArpaDeEstrellasProyectil estrella) _v222Notas.Add(estrella.Nota);
            }
            // LOS QUE YA MURIERON (en el turno del juego o en el de este tick):
            // su bandera se lee en la casilla antes de soltarla. El cometa
            // salpica justo al morir, así que de vivo nunca se le ve la marca.
            foreach (int i in _v222Nacidos)
            {
                Projectile muerto = Main.projectile[i];
                if (muerto == null || muerto.active || muerto.type != _v222TiposProyectil[arma]) continue;
                _v222Murio = true;
                if (muerto.ModProjectile is CometaDeTintaProyectil cometaMuerto)
                {
                    _v222Caida = muerto.Center;
                    if (cometaMuerto.Salpico) _v222Salpico = true;
                }
            }
            _v222Nacidos.RemoveAll(i => i < 0 || i >= Main.maxProjectiles || Main.projectile[i] == null
                || !Main.projectile[i].active || Main.projectile[i].type != _v222TiposProyectil[arma]);

            // EL COMETA: el primero sale solo, para medir dónde cae de verdad;
            // cuando ya ha muerto se colocan los dos muñecos respecto de SU
            // caída (el de la caída y el que está 170 px más allá) y sale el
            // segundo, que recorre el mismo arco y es el que se mide.
            if (arma == 21 && !_v222SegundoCometa && _v222Caida != Vector2.Zero)
            {
                _v222SegundoCometa = true;
                _v222Salpico = false;
                float sueloDePie = _v222Fila * 16f - 22f;
                Muñeco222(new Vector2(_v222Caida.X, sueloDePie));
                Muñeco222(new Vector2(_v222Caida.X + 170f, sueloDePie));
                UsarElArma222(arma, p, _v222Rumbo, _v222Cursor);
            }

            if (t == 1 && arma == 9)
            {
                // LA COLUMNA: nace 900 px por encima del cursor, mirando al suelo.
                Projectile columna = vivos.Count > 0 ? vivos[0] : null;
                _v222NacioColumna = columna != null ? columna.Center : Vector2.Zero;
            }

            if (t == Ventana222[arma]) { MedirArma222(arma, t); return; }
            if (t >= Fin222[arma]) { CierreDelArma222(arma, t); return; }
        }

        private static void RevisarNaN222(Projectile pr)
        {
            bool mal = EsNaN(pr.position) || EsNaN(pr.velocity) || float.IsNaN(pr.rotation) || float.IsNaN(pr.ai[0])
                || float.IsNaN(pr.ai[1]) || float.IsNaN(pr.ai[2]) || float.IsNaN(pr.scale);
            if (!mal && pr.ModProjectile is HazDeLaLibreria haz && haz.Conducta != null)
            {
                mal = EsNaN(haz.Conducta.Boca) || float.IsNaN(haz.Conducta.Rumbo);
                if (!mal && haz.Conducta.Camino != null)
                    for (int i = 0; i < haz.Conducta.Camino.Length && !mal; i++) mal = EsNaN(haz.Conducta.Camino[i]);
            }
            if (!mal) return;
            _v222SinNaN = false;
            if (_v222AvisoNaN) return;
            _v222AvisoNaN = true;
            Registrar("v6.222 · ARMAS222 · MEDIDA — NaN en " + Armas222[_v222Arma] + " · posición " + pr.position + " · velocidad " + pr.velocity
                + " · rotación " + pr.rotation + " · ai " + pr.ai[0] + "/" + pr.ai[1] + "/" + pr.ai[2]);
        }

        private static void PrepararArma222(int arma, Player p)
        {
            Limpiar222();
            _v222Arma = arma;
            _v222NacidosTotal = 0; _v222Encendidos = 0; _v222Lunas = 0; _v222VecesQueGolpeo = 0; _v222Fase = 0;
            _v222Encendido = _v222EstabaEncendido = false; _v222SinNaN = true; _v222AvisoNaN = false;
            _v222Empujado = _v222Embistio = _v222Salpico = _v222Plantada = _v222Cortada = false;
            _v222Murio = false; _v222DistanciaMin = float.MaxValue; _v222Caida = Vector2.Zero; _v222SegundoCometa = false;
            _v222RumboMin = float.MaxValue; _v222RumboMax = float.MinValue;
            _v222BocaMin = float.MaxValue; _v222BocaMax = float.MinValue;
            _v222Radio = 0f; _v222LargoActual = 0f;
            _v222Perfiles.Clear(); _v222Colores.Clear(); _v222Notas.Clear();
            _v222NacioColumna = Vector2.Zero; _v222Planta = Vector2.Zero;
            for (int k = 0; k < _v222Golpes.Length; k++) { _v222Golpes[k] = 0; _v222MinDe[k] = long.MaxValue; _v222VidaAntes[k] = 0; }

            // EL JUGADOR DE PIE sobre la pista, y ahí se le sujeta.
            p.position = new Vector2(_v222Columna * 16f + 8f - p.width / 2f, _v222Fila * 16f - p.height);
            p.velocity = Vector2.Zero;
            p.fallStart = (int)(p.position.Y / 16f);
            p.direction = 1;
            _v222Jugador = p.position;

            Vector2 centro = p.MountedCenter;
            Vector2 dir = Vector2.UnitX;                       // el cometa y el cuerno corren por el suelo
            if (arma == 5) dir = -Vector2.UnitY;               // el prisma barre el cielo alrededor del dueño
            else if (arma != 21 && arma != 24) dir = RumboLibre221(centro);   // el rumbo despejado (arriba a la derecha)
            Vector2 perp = dir.RotatedBy(MathHelper.PiOver2);
            Vector2 mano = centro + new Vector2(13f, -20f);    // la boca de la Ira: 13 px a la derecha y 20 arriba del centro
            Vector2 cursor = mano + dir * 600f;
            float suelo = _v222Fila * 16f - 22f;               // el centro de un muñeco de pie en la pista
            switch (arma)
            {
                case 0: case 1: case 2: case 3: Muñeco222(mano + dir * 260f); break;
                case 4: Muñeco222(mano + dir * 200f); break;
                case 5:   // tres muñecos en el cielo, a ambos lados del rumbo inicial
                    Muñeco222(centro + dir.RotatedBy(-1.2f) * 200f);
                    Muñeco222(centro + dir * 200f);
                    Muñeco222(centro + dir.RotatedBy(1.2f) * 200f);
                    break;
                case 6: Muñeco222(mano + dir * 300f); break;
                case 7: Muñeco222(mano + dir * 240f); break;
                case 8: break;                                  // los muñecos del espejo nacen con sus dos haces (t = 2)
                case 9:   // LA COLUMNA: el cursor en la pista, 320 px a la derecha; el muñeco de pie debajo.
                    cursor = new Vector2(_v222Columna * 16f + 320f, _v222Fila * 16f - 6f);
                    Muñeco222(new Vector2(cursor.X, suelo));
                    break;
                case 10:  // EL VEREDICTO: la lente nace 300 px sobre la pista y baja escaneando.
                    cursor = new Vector2(_v222Columna * 16f + 320f, _v222Fila * 16f - 300f);
                    Muñeco222(new Vector2(cursor.X, _v222Fila * 16f - 150f));
                    break;
                case 11:  // EL HILO: cinco muñecos, a uno y otro lado del eje.
                    for (int k = 0; k < 5; k++) Muñeco222(mano + dir * (180f + 80f * k) + perp * (k % 2 == 0 ? 30f : -30f));
                    break;
                case 12: case 13: case 15: Muñeco222(mano + dir * 240f); break;
                case 14: Muñeco222(mano + dir * 300f); break;
                case 16: Muñeco222(mano + dir * 250f); Muñeco222(mano + dir * 420f); break;
                case 17: Muñeco222(mano + dir * 280f); break;
                case 18:   // las tres plumas: una a cada lado y una en medio
                    Muñeco222(mano + dir.RotatedBy(-AbanicoDePlumas.Abre) * 260f);
                    Muñeco222(mano + dir * 260f);
                    Muñeco222(mano + dir.RotatedBy(AbanicoDePlumas.Abre) * 260f);
                    break;
                case 19: Muñeco222(mano + dir * 330f); break;
                case 20:   // la cadena: tres cuerpos, cada uno a menos de 360 px del anterior
                    Muñeco222(mano + dir * 280f); Muñeco222(mano + dir * 400f); Muñeco222(mano + dir * 530f);
                    break;
                case 21:
                    // el cometa: sin muñecos todavía — nacen cuando el primer
                    // cometa ya ha caído (véase Arma222)
                    break;
                case 22:   // el anillo hueco: dos muñecos por los que pasa el borde
                    Muñeco222(centro + dir * 90f); Muñeco222(centro + perp * 70f + dir * 20f);
                    break;
                case 23:  // LA VELA: se planta donde apunta el cursor y gira el haz a su alrededor.
                    cursor = centro + dir * 260f;
                    Muñeco222(centro + dir * 410f);
                    Muñeco222(centro + dir * 260f + perp * 150f);
                    break;
                case 24:   // la ola corre por la pista
                    Muñeco222(new Vector2(centro.X + 200f, suelo)); Muñeco222(new Vector2(centro.X + 330f, suelo));
                    break;
                case 25: Muñeco222(mano + dir * 240f); break;
            }
            _v222Rumbo = dir;
            _v222Cursor = cursor;
            _v222Boca = mano;
            int nacidos = UsarElArma222(arma, p, dir, cursor);
            Registrar("v6.222 · ARMAS222 · MEDIDA — " + Cita222[arma] + " · uso real: nacen " + nacidos + " proyectil(es) · rumbo ("
                + dir.X.ToString("0.00") + ", " + dir.Y.ToString("0.00") + ") · muñecos " + _v222Muñecos.Count);
        }

        private static void MedirArma222(int arma, int t)
        {
            string nombre = Cita222[arma];
            bool esHaz = arma < 16;
            List<Projectile> vivos = Vivos222();
            int fallosAhora = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            int esperados = _v222FallosCasa + _v222Mal;   // los avisos que este banco ha puesto él mismo no cuentan
            C222(nombre + " corre sin avisar al registro de la casa y sin NaN", fallosAhora == esperados && _v222SinNaN,
                "fallos " + fallosAhora + " · esperados " + esperados + " · NaN " + (_v222SinNaN ? "ninguno" : "SÍ"));
            // LAS ESTELAS QUE MUEREN AL TOCAR (las plumas, la jabalina, el cometa)
            // ya no están vivas al medir: lo que se exige es que hayan nacido
            // (el abanico pare tres plumas, el arpa siete notas y un acorde de
            // siete estrellas, y el espejo dos ojos).
            C222(nombre + " nace por el Shoot real de su ítem",
                _v222NacidosTotal == Nacidos222(arma) && (vivos.Count > 0 || _v222Murio),
                "nacidos " + _v222NacidosTotal + " · vivos al medir " + vivos.Count + (_v222Murio ? " · ya murió al tocar" : ""));

            ConductaDeHaz conducta = null;
            foreach (Projectile pr in vivos)
                if (pr.ModProjectile is HazDeLaLibreria hazC && hazC.Conducta != null) { conducta = hazC.Conducta; break; }
            if (esHaz)
            {
                Type propia = conducta == null ? null : arma == 8 ? conducta.GetType().BaseType : conducta.GetType();
                C222(nombre + " corre con SU conducta de la librería", propia == Conducta222[arma],
                    "conducta " + (conducta == null ? "—" : conducta.GetType().Name) + " · esperada " + Conducta222[arma].Name);
            }
            string golpes = "golpes " + GolpesTexto222(_v222Muñecos.Count) + " · muñecos " + _v222Muñecos.Count
                + " · posición " + (vivos.Count > 0 ? vivos[0].Center.ToString() : "—");
            switch (arma)
            {
                case 0:
                    C222(nombre + " se enciende y golpea al blanco una y otra vez (cada 6 ticks)", _v222Encendido && _v222Golpes[0] >= 6,
                        "encendida " + _v222Encendido + " · " + golpes);
                    C222(nombre + " trae el perfil de la Ira de un Ser Exterior", conducta != null && conducta.Perfil.Nombre == "Ira de un Ser Exterior"
                        && conducta.Carga == 120f && conducta.Laser == 600f && conducta.CadaCuantoGolpea == 6,
                        "perfil «" + (conducta == null ? "—" : conducta.Perfil.Nombre) + "» · carga " + (conducta == null ? 0 : conducta.Carga)
                        + " · láser " + (conducta == null ? 0 : conducta.Laser) + " · cada " + (conducta == null ? 0 : conducta.CadaCuantoGolpea));
                    break;
                case 1:
                    C222(nombre + " carga más deprisa (90 ticks) y golpea más menudo (cada 5)", _v222Encendido && _v222Golpes[0] >= 10
                        && conducta != null && conducta.Carga == 90f && conducta.CadaCuantoGolpea == 5, "encendida " + _v222Encendido + " · " + golpes);
                    break;
                case 2:
                    C222(nombre + " carga más despacio (140 ticks), dispara más largo (720) y trae cinco relámpagos",
                        _v222Encendido && _v222Golpes[0] >= 2 && conducta != null && conducta.Laser == 720f && conducta.Perfil.Relampagos == 5,
                        "encendida " + _v222Encendido + " · " + golpes);
                    break;
                case 3:
                    C222(nombre + " es más ancha (1,2) y golpea cada 5 ticks", _v222Encendido && _v222Golpes[0] >= 6
                        && conducta != null && Math.Abs(conducta.Perfil.Ancho - 1.2f) < 0.0001f && conducta.CadaCuantoGolpea == 5,
                        "encendida " + _v222Encendido + " · ancho " + (conducta == null ? 0 : conducta.Perfil.Ancho.ToString("0.00")) + " · " + golpes);
                    break;
                case 4:
                    C222(nombre + " dispara agujas a ráfagas y empuja al dueño hacia atrás con cada una", _v222Encendido && _v222Golpes[0] >= 1 && _v222Empujado,
                        "encendida " + _v222Encendido + " · dueño empujado " + _v222Empujado + " · " + golpes);
                    break;
                case 5:
                    C222(nombre + " barre alrededor del dueño y hiere a los tres cuerpos que lo rodean", Heridos222(3) == 3 && _v222RumboMax - _v222RumboMin >= 3f,
                        "heridos " + Heridos222(3) + "/3 · rumbo recorrido " + (_v222RumboMax - _v222RumboMin).ToString("0.00") + " rad · " + golpes);
                    C222(nombre + " cambia de color mientras gira (la paleta de siete colores recorre el haz)", _v222Colores.Count >= 3
                        && conducta != null && conducta.Perfil.Paleta.Length == 7, "colores vistos " + _v222Colores.Count
                        + " · paleta " + (conducta == null ? 0 : conducta.Perfil.Paleta.Length));
                    break;
                case 6:
                    C222(nombre + " ondula por un camino de 35 puntos, busca a su presa y la hiere", _v222Encendido && _v222Golpes[0] >= 1
                        && conducta != null && conducta.Camino != null && conducta.Camino.Length == 35,
                        "encendida " + _v222Encendido + " · puntos del camino " + (conducta == null || conducta.Camino == null ? 0 : conducta.Camino.Length) + " · " + golpes);
                    break;
                case 7:
                    C222(nombre + " azota y hiere al blanco en el primer latigazo", _v222Encendido && _v222Golpes[0] >= 1, "encendida " + _v222Encendido + " · " + golpes);
                    break;
                case 8:
                {
                    bool izquierda = false, derecha = false;
                    foreach (Projectile pr in vivos)
                        if (pr.ModProjectile is HazDeLaLibreria hazOjo && hazOjo.Conducta != null)
                        {
                            if (hazOjo.Conducta is ConductaOjoIzquierdoDelEspejo) izquierda = true;
                            if (hazOjo.Conducta is ConductaOjoDerechoDelEspejo) derecha = true;
                        }
                    C222(nombre + " son dos haces a la vez: el ojo izquierdo y el derecho, cada uno con su conducta", izquierda && derecha && vivos.Count == 2,
                        "izquierdo " + izquierda + " · derecho " + derecha + " · haces vivos " + vivos.Count);
                    C222(nombre + " hieren con los dos ojos", _v222Encendido && Heridos222(2) == 2, "encendida " + _v222Encendido + " · " + golpes);
                    break;
                }
                case 9:
                    C222(nombre + " nace 900 px por encima del cursor y cae mirando al suelo",
                        Math.Abs(_v222NacioColumna.X - _v222Cursor.X) <= 4f && Math.Abs(_v222NacioColumna.Y - (_v222Cursor.Y - ConductaColumnaDelCielo.Altura)) <= 4f
                        && conducta != null && Math.Abs(conducta.Rumbo - MathHelper.PiOver2) < 0.001f,
                        "nace en (" + _v222NacioColumna.X.ToString("0") + ", " + _v222NacioColumna.Y.ToString("0") + ") · esperado ("
                        + _v222Cursor.X.ToString("0") + ", " + (_v222Cursor.Y - ConductaColumnaDelCielo.Altura).ToString("0") + ")");
                    C222(nombre + " hiere a quien está debajo y muere en los bloques", _v222Encendido && _v222Golpes[0] >= 1
                        && conducta != null && conducta.Perfil.SeDetieneEnTiles, "encendida " + _v222Encendido + " · " + golpes);
                    break;
                case 10:
                    // La lente baja 0,9 px por cada tick de disparo: al medir ya
                    // pasó su primera sentencia (90 ticks = 81 px).
                    C222(nombre + " baja escaneando mientras dispara y hiere a quien está debajo",
                        _v222Encendido && _v222Golpes[0] >= 1 && _v222BocaMax - _v222BocaMin >= 80f,
                        "encendida " + _v222Encendido + " · la lente bajó " + (_v222BocaMax - _v222BocaMin).ToString("0") + " px · " + golpes);
                    break;
                case 11:
                    C222(nombre + " cose por lo menos a cuatro de los cinco cuerpos con un hilo de 81 puntos",
                        _v222Encendido && Heridos222(5) >= 4 && conducta != null && conducta.Camino != null && conducta.Camino.Length == 81,
                        "encendida " + _v222Encendido + " · heridos " + Heridos222(5) + "/5 · puntos " + (conducta == null || conducta.Camino == null ? 0 : conducta.Camino.Length) + " · " + golpes);
                    break;
                case 12:
                    C222(nombre + " truena por ecos y hiere al blanco", _v222Encendido && _v222Golpes[0] >= 1, "encendida " + _v222Encendido + " · " + golpes);
                    break;
                case 13:
                    C222(nombre + " oscila a uno y otro lado y hiere al blanco", _v222Encendido && _v222Golpes[0] >= 1 && _v222RumboMax - _v222RumboMin >= 0.5f,
                        "encendida " + _v222Encendido + " · oscilación " + (_v222RumboMax - _v222RumboMin).ToString("0.00") + " rad · " + golpes);
                    break;
                case 14:
                {
                    // AL CLAVARSE: el rumbo apunta justo a la presa.
                    NPC presa = MuñecoN222(0);
                    float error = float.NaN;
                    if (presa != null && conducta != null) error = Math.Abs(MathHelper.WrapAngle(conducta.Rumbo - conducta.Boca.AngleTo(presa.Center)));
                    C222(nombre + " gira mientras carga y luego se clava en su presa (el rumbo apunta al muñeco)", _v222Encendido && _v222Golpes[0] >= 1
                        && !float.IsNaN(error) && error < 0.01f, "encendida " + _v222Encendido + " · error de puntería " + error.ToString("0.0000")
                        + " rad · rumbo recorrido " + (_v222RumboMax - _v222RumboMin).ToString("0.00") + " rad · " + golpes);
                    break;
                }
                case 15:
                    C222(nombre + " se enciende seis veces alternando la luna violeta y la dorada", _v222Encendido && _v222Golpes[0] >= 1
                        && _v222Lunas >= 1 && _v222Perfiles.Count == 2 && ConductaRelojDeLasDosLunas.EsVioleta(0) && !ConductaRelojDeLasDosLunas.EsVioleta(1),
                        "encendida " + _v222Encendido + " · lunas vistas " + (_v222Lunas + 1) + " · perfiles " + _v222Perfiles.Count + " · " + golpes);
                    break;
                case 16:
                {
                    float fase = vivos.Count > 0 ? vivos[0].ai[0] : -1f;
                    C222("la Chispa Rúnica vuela, busca al enemigo y entra en órbita a su alrededor (fase 2) golpeándolo",
                        fase >= 2f && _v222Golpes[0] + _v222Golpes[1] >= 1, "fase " + fase + " · " + golpes);
                    break;
                }
                case 17:
                    C222("el Fuego Fatuo quema con su aura y deja la quemadura del vacío exterior (la única del mod)",
                        PerdioVida222(0) && Quemado222(0, _v222TipoQuemadura), "con la quemadura "
                        + Quemado222(0, _v222TipoQuemadura) + " · lo más cerca que pasó " + (_v222DistanciaMin == float.MaxValue ? -1f : _v222DistanciaMin).ToString("0")
                        + " px (el aura llega a " + (FuegoFatuoProyectil.RadioDelAura + 22f).ToString("0") + ") · " + golpes);
                    break;
                case 18:
                    C222("las tres plumas del Abanico frenan, esperan, eligen a su presa y se lanzan sobre ella", _v222Embistio && Heridos222(3) == 3,
                        "embistieron " + _v222Embistio + " · heridos " + Heridos222(3) + "/3 · " + golpes);
                    break;
                case 19:
                    C222("la Jabalina de Escarcha atraviesa al blanco y le deja Escarcha", _v222Golpes[0] >= 1 && Quemado222(0, BuffID.Frostburn),
                        "con Escarcha " + Quemado222(0, BuffID.Frostburn) + " · " + golpes);
                    break;
                case 20:
                    C222("el Relámpago Encadenado atraviesa un cuerpo y salta a los otros dos (cadena de 2 saltos)", _v222Fase >= 2 && Heridos222(3) == 3,
                        "saltos " + _v222Fase + " · heridos " + Heridos222(3) + "/3 · " + golpes);
                    break;
                case 21:
                {
                    // LA SALPICADURA se prueba por lo que deja: el que está en la
                    // caída, herido y con la quemadura; el que está 170 px más
                    // allá, sin daño ni quemadura (el radio mide 110 px). La
                    // marca y la posición del cometa se leen cuando ya ha muerto.
                    NPC enLaCaida = MuñecoN222(0), masAlla = MuñecoN222(1);
                    float dCerca = enLaCaida == null ? -1f : Vector2.Distance(enLaCaida.Center, _v222Caida);
                    float dLejos = masAlla == null ? -1f : Vector2.Distance(masAlla.Center, _v222Caida);
                    float alcance = CometaDeTintaProyectil.Radio + 22f;   // más la mitad del muñeco (44 de alto)
                    C222("el Cometa de Tinta salpica al caer: hiere y quema al que está en la caída y no alcanza al que está 170 px más allá",
                        _v222Salpico && PerdioVida222(0) && Quemado222(0, _v222TipoQuemadura) && !PerdioVida222(1) && !Quemado222(1, _v222TipoQuemadura)
                        && dCerca <= alcance && dLejos > alcance,
                        "salpicó " + _v222Salpico + " · cayó a " + (_v222Caida.X - Main.player[0].MountedCenter.X).ToString("0") + " px del jugador · el de la caída, a "
                        + dCerca.ToString("0") + " px (herido " + PerdioVida222(0) + " · quemadura " + Quemado222(0, _v222TipoQuemadura) + ") · el lejano, a "
                        + dLejos.ToString("0") + " px (herido " + PerdioVida222(1) + " · quemadura " + Quemado222(1, _v222TipoQuemadura) + ") · la salpicadura llega a "
                        + alcance.ToString("0") + " px · " + golpes);
                    break;
                }
                case 22:
                    C222("los Anillos del Vacío crecen de 16 a 150 px y solo hieren a quien está sobre su borde",
                        _v222Radio > 100f && _v222VecesQueGolpeo >= 1 && PerdioVida222(0) && PerdioVida222(1),
                        "radio " + _v222Radio.ToString("0") + " · golpes del borde " + _v222VecesQueGolpeo + " · heridos " + Heridos222(2) + "/2 · " + golpes);
                    break;
                case 23:
                    C222("la Vela del Alba vuela hasta el cursor, se planta y gira a su alrededor un haz que se corta en los bloques",
                        _v222Plantada && _v222VecesQueGolpeo >= 1 && Vector2.Distance(_v222Planta, _v222Cursor) < 24f,
                        "plantada " + _v222Plantada + " · en (" + _v222Planta.X.ToString("0") + ", " + _v222Planta.Y.ToString("0") + ") · golpeó "
                        + _v222VecesQueGolpeo + " veces · haz más largo " + _v222LargoActual.ToString("0") + " px · se cortó en los bloques " + _v222Cortada);
                    C222("el haz de la vela hiere al que tiene delante y al que está de lado, y les deja la quemadura del vacío exterior",
                        PerdioVida222(0) && PerdioVida222(1) && Quemado222(0, _v222TipoQuemadura) && Quemado222(1, _v222TipoQuemadura) && _v222Cortada,
                        "heridos " + Heridos222(2) + "/2 · quemadura " + Quemado222(0, _v222TipoQuemadura) + "/" + Quemado222(1, _v222TipoQuemadura)
                        + " · cortado " + _v222Cortada + " · " + golpes);
                    break;
                case 24:
                    C222("el Cuerno de la Marea corre por el suelo, salta y empuja a los dos muñecos de su camino",
                        _v222Fase >= 1 && _v222VecesQueGolpeo >= 2 && PerdioVida222(0) && PerdioVida222(1),
                        "saltos " + _v222Fase + " · golpes " + _v222VecesQueGolpeo + " · heridos " + Heridos222(2) + "/2 · " + golpes);
                    break;
                case 25:
                    C222("el Arpa de Estrellas canta las siete notas (la séptima tañida es un acorde de siete estrellas)",
                        _v222Notas.Count == 7 && _v222Golpes[0] >= 1, "notas vistas " + _v222Notas.Count + "/7 · " + golpes);
                    break;
            }
            if (esHaz)
            {
                Item objeto = new Item(_v222TiposArma[arma]);
                bool sePuede = objeto.ModItem.CanUseItem(Main.player[0]);
                C222(nombre + " no se puede volver a usar mientras su haz vive (un haz por dueño)", !sePuede,
                    "se puede usar " + sePuede + " · haz vivo " + (vivos.Count > 0));
            }
        }

        private static int _v222TipoQuemadura;
        private static float _v222DistanciaMin;   // lo más cerca que el fuego fatuo pasó del muñeco

        /// <summary>Los proyectiles que nacen de UN uso de cada arma.</summary>
        private static int Nacidos222(int arma)
            => arma == 8 ? 2 : arma == 18 ? 3 : arma == 21 ? 2 : arma == 25 ? 13 : 1;

        private static void CierreDelArma222(int arma, int t)
        {
            string nombre = Cita222[arma];
            List<Projectile> vivos = Vivos222();
            Item objeto = new Item(_v222TiposArma[arma]);
            bool esHaz = arma < 16;
            bool usable = !esHaz || objeto.ModItem.CanUseItem(Main.player[0]);
            C222(nombre + " se apaga cuando termina su programa y el arma vuelve a estar lista", vivos.Count == 0 && usable,
                "al tick " + t + " · vivos " + vivos.Count + " · arma lista " + usable);
            if (esHaz && arma != 8)
            {
                // el rumbo del nacimiento se conservó (en servidor el haz no persigue el cursor)
                int encendidos = _v222Encendidos;
                C222(nombre + " se enciende " + Encendidos222[arma] + (Encendidos222[arma] == 1 ? " vez" : " veces") + " durante su vida", encendidos == Encendidos222[arma],
                    "encendidas " + encendidos + " · golpes en total " + GolpesTexto222(_v222Muñecos.Count));
            }
            if (arma == 10)
                C222(nombre + " recorre su camino completo (tres sentencias de 90 ticks: la lente baja 243 px y se detiene)",
                    _v222BocaMax - _v222BocaMin >= 230f, "bajó " + (_v222BocaMax - _v222BocaMin).ToString("0")
                    + " px de los 243 de su programa · nació a " + _v222BocaMin.ToString("0") + " de altura en el mundo");
            Avanzar222();
        }

        private static void CerrarArmas222()
        {
            if (_v222Cerrado) return;
            _v222Cerrado = true;
            try { Limpiar222(); } catch { }
            int fallos = AethonMod.Content.Systems.RegistroSistema.TotalFallos;
            C222("el registro de la casa solo tiene los avisos de este banco (ninguna prueba hizo saltar el suyo)",
                fallos == _v222FallosCasa + _v222Mal, "fallos " + fallos + " · al empezar " + _v222FallosCasa + " · avisos del banco " + _v222Mal);
            Registrar("RESUMEN: " + (_v222Bien + _v222Mal) + " comprobaciones · BIEN " + _v222Bien + " · MAL " + _v222Mal
                + " · resultado: " + (_v222Mal == 0 ? "VERDE" : "ROJO"));
            Informe(null);
            Terminar(_v222Mal == 0 ? 0 : 6);
        }
    }

    /// <summary>
    /// EL CONTADOR DE GOLPES DEL BANCO DE LA v6.222: cuenta los golpes de
    /// choque que el juego resuelve sobre un muñeco (proyectil o ítem). El
    /// golpe manual de las estelas no pasa por aquí: ese se ve por la vida
    /// que pierde el muñeco (PerdioVida222).
    /// </summary>
    public class GolpesDelArnes6222 : GlobalNPC
    {
        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone) => ArnesSistema.AnotarGolpe222(npc);
        public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone) => ArnesSistema.AnotarGolpe222(npc);
    }
}
