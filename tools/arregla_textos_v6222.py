#!/usr/bin/env python3
"""arregla_textos_v6222.py — EL ARREGLO DE LOS TEXTOS DEL MOD (v6.222).

La letra: «todo el texto en español estará en es-ES_Mods.AethonMod.hjson, por
lo tanto debes borrar es-MX […] analiza que los textos en español estén
correctos y no haya textos en crudo» y «analiza los mensajes de muerte
causadas por el mod y arreglalos, he visto a algunos mal hechos o mal
escritos».

Terraria escribe el mensaje de muerte de un proyectil con su nombre
(«… por {1}»): si ese nombre es el de la clase técnica, o lleva un
«Projectile» / «Proj» al final, el mensaje sale mal en cualquier idioma.
Aquí viven los nombres propios de TODOS los proyectiles del mod — el
español es el idioma base y el inglés es su traducción — y lo demás:

  1. borra los bloques de texto de QuemaduraCosmica y JuicioDelAlba
     (los dos buffs retirados en la v6.222);
  2. pone en inglés los nombres y las descripciones de los buffs que en-US
     todavía traía en crudo (el nombre de la clase, o el texto en español);
  3. corrige las descripciones en español con falta de ortografía;
  4. escribe el nombre de cada proyectil en los dos archivos (en es-ES
     descomenta la línea si estaba comentada y la añade si faltaba);
  5. borra las claves de proyectiles que ya no existen en el código;
  6. reemplaza «quemadura cósmica» por «quemadura del vacío exterior» en
     los textos (la única quemadura del mod);
  7. borra es-MX_Mods.AethonMod.hjson (Terraria solo trae es-ES).

Es idempotente. Uso:  python3 tools/arregla_textos_v6222.py
"""
import os
import pathlib
import re
import sys

RAIZ = pathlib.Path(__file__).resolve().parent.parent / "AethonMod"
LOC = RAIZ / "Localization"
EN = LOC / "en-US_Mods.AethonMod.hjson"
ES = LOC / "es-ES_Mods.AethonMod.hjson"
MX = LOC / "es-MX_Mods.AethonMod.hjson"

# ---------------------------------------------------------------------------
# LOS NOMBRES DE LOS PROYECTILES: clase → (español, inglés).
# Los hostiles son los que escriben los mensajes de muerte.
# ---------------------------------------------------------------------------
NOMBRES = {
    # ── LA LIBRERÍA COMBINADA (v6.221 y v6.222) ──────────────────────────
    "HazDeEfectosProjectile": ("Ira de un Ser Exterior", "Wrath of an Outer Being"),
    "HazHostilDeEfectosProjectile": ("Ira de un Ser Exterior", "Wrath of an Outer Being"),
    "IraDeUnSerExteriorProyectil": ("Ira de un Ser Exterior", "Wrath of an Outer Being"),
    "IraDeUnSerExteriorAlbaProyectil": ("Ira del Alba", "Wrath of the Dawn"),
    "IraDeUnSerExteriorEclipseProyectil": ("Ira del Eclipse", "Wrath of the Eclipse"),
    "IraDeUnSerExteriorMareaProyectil": ("Ira de la Marea", "Wrath of the Tide"),
    "AgujaDelCometaProyectil": ("Aguja del Cometa", "Needle of the Comet"),
    "PrismaDeLosSieteAngulosProyectil": ("Prisma de los Siete Ángulos", "Prism of the Seven Angles"),
    "SerpienteDeTintaProyectil": ("Serpiente de Tinta", "Serpent of Ink"),
    "LatigoDeCometaProyectil": ("Látigo de Cometa", "Whip of the Comet"),
    "OjosDelEspejoProyectil": ("Ojo del Espejo", "Eye of the Mirror"),
    "ColumnaDelCieloProyectil": ("Columna del Cielo", "Pillar of the Sky"),
    "VeredictoDelAlbaProyectil": ("Veredicto del Alba", "Verdict of Dawn"),
    "HiloQueCoseProyectil": ("Hilo que Cose", "Thread that Sews"),
    "TruenoDelEcoProyectil": ("Trueno del Eco", "Thunder of the Echo"),
    "PenduloEmpapadoProyectil": ("Péndulo Empapado", "Drenched Pendulum"),
    "BrujulaQueFijaProyectil": ("Brújula que Fija", "Compass that Fixes"),
    "RelojDeLasDosLunasProyectil": ("Reloj de las Dos Lunas", "Clock of the Two Moons"),
    "ChispaRunicaProyectil": ("Chispa Rúnica", "Runic Spark"),
    "FuegoFatuoProyectil": ("Fuego Fatuo", "Will-o'-the-Wisp"),
    "AbanicoDePlumasProyectil": ("Pluma del Abanico", "Feather of the Fan"),
    "JabalinaDeEscarchaProyectil": ("Jabalina de Escarcha", "Javelin of Frost"),
    "RelampagoEncadenadoProyectil": ("Relámpago Encadenado", "Chained Lightning"),
    "CometaDeTintaProyectil": ("Cometa de Tinta", "Comet of Ink"),
    "AnillosDelVacioProyectil": ("Anillo del Vacío", "Ring of the Void"),
    "VelaDelAlbaProyectil": ("Vela del Alba", "Candle of Dawn"),
    "CuernoDeLaMareaProyectil": ("Cuerno de la Marea", "Horn of the Tide"),
    "ArpaDeEstrellasProyectil": ("Estrella del Arpa", "Star of the Harp"),
    "AgujaDelAlbaProyectil": ("Aguja del Alba", "Needle of Dawn"),
    "BarridoDeCometaProyectil": ("Barrido de Cometa", "Comet Sweep"),
    "DardoDelTruenoProyectil": ("Dardo del Trueno", "Thunder Dart"),
    "FaroDePlasmaProyectil": ("Faro de Plasma", "Plasma Beacon"),
    "FarolDeLavaProyectil": ("Farol de Lava", "Lava Lantern"),
    "SilabaSueltaProyectil": ("Sílaba Suelta", "Loose Syllable"),
    # ── EL ARSENAL DE AETHON SELLADO Y DEL DIOS (HOSTILES) ───────────────
    "RayoSolarSelladoProjectile": ("Rayo Solar del Sello", "Solar Ray of the Seal"),
    "HazSolarSelladoProjectile": ("Haz Solar Concentrado del Sello", "Concentrated Solar Beam of the Seal"),
    "BrumaDeLaMuerteProjectile": ("Bruma de la Última Página", "Mist of the Last Page"),
    "TelegrafoSelladoProjectile": ("Telégrafo Sellado", "Sealed Telegraph"),
    "GiganteEsclavaSelladaProjectile": ("Gigante Esclava Sellada", "Sealed Enslaved Giant"),
    "ChispaSelladaProjectile": ("Chispa Sellada", "Sealed Spark"),
    "EstrellaHijaSelladaProjectile": ("Estrella Hija Sellada", "Sealed Daughter Star"),
    "TormentaSolarSelladoProjectile": ("Tormenta Solar del Sellado", "Solar Storm of the Seal"),
    "ColumnaNebularSelladoProjectile": ("Columna Nebular del Sellado", "Nebular Pillar of the Seal"),
    "SolNebularSelladoProjectile": ("Sol Nebular Sellado", "Sealed Nebular Sun"),
    "AnilloPruebasSelladoProjectile": ("Anillo de Pruebas del Sellado", "Test Ring of the Seal"),
    "DimensionNegraSelladaProjectile": ("Dimensión Negra Sellada", "Sealed Black Dimension"),
    "CometaEclipseSelladoProjectile": ("Cometa del Eclipse Sellado", "Comet of the Sealed Eclipse"),
    "MiradaSelladaProjectile": ("Mirada Sellada", "Sealed Gaze"),
    "OchoSelladoProjectile": ("Ocho Ojos Sellados", "Eight Sealed Eyes"),
    "SelloInvertidoSelladoProjectile": ("Sello Invertido", "Inverted Seal"),
    "RunaSpiralSelladaProjectile": ("Runa en Espiral Sellada", "Sealed Spiral Rune"),
    "PaginaArrancadaSelladaProjectile": ("Página Arrancada del Sellado", "Torn Page of the Seal"),
    "ParejaSelladoProjectile": ("Pareja Dorada y Violeta del Sello", "Golden-Violet Pair of the Seal"),
    "EstallidoSelladoProjectile": ("Estallido de Luz Sellado", "Sealed Light Burst"),
    "SombraDeLaPaginaJefeProjectile": ("Sombra de la Página del Jefe", "Shadow of the Boss's Page"),
    # ── LA FAMILIA DEL SELLO (las hijas de ProyectilDelSello, HOSTILES) ───
    "RunaDelSelloProjectile": ("Runa del Sello", "Rune of the Seal"),
    "LanzaRunicaProjectile": ("Lanza Rúnica", "Runic Spear"),
    "RunaPesadaProjectile": ("Runa Pesada", "Heavy Rune"),
    "PalabraCortadaDelSelloProjectile": ("Palabra Cortada del Sello", "Severed Word of the Seal"),
    "RunaFiguradaProjectile": ("Runa Figurada", "Figured Rune"),
    "EstrellaDeRunasProjectile": ("Estrella de Runas", "Star of Runes"),
    "PortalRunicoProjectile": ("Portal Rúnico", "Runic Portal"),
    "SelloDeRunasProjectile": ("Sello de Runas", "Seal of Runes"),
    "HazDelSelloProjectile": ("Haz del Sello", "Beam of the Seal"),
    "SolDelJuicioProjectile": ("Sol del Juicio", "Sun of Judgment"),
    "JefeRenglonesProj": ("Seis Renglones del Dios", "Six Lines of the God"),
    "JefeRC2Proj": ("Rayo Concentrado del Dios", "Concentrated Ray of the God"),
    "JefeMiradaProj": ("Mirada del Dios", "Gaze of the God"),
    "JefeMiradaCieloProj": ("Mirada del Cielo del Dios", "Gaze from the Sky"),
    "JefePruebaCProj": ("Rayo de Prueba del Dios", "God's Test Beam"),
    "JefeVeredictoProj": ("Haz del Veredicto del Dios", "Verdict Beam of the God"),
    "JefeInteriorVoleaProjectile": ("Volea del Mundo Interior", "Inner World Volley"),
    "ProyectilDivinoProjectile": ("Proyectil del Divino", "Divine Projectile"),
    "AtaqueFusionProjectile": ("Dientes del Recuerdo", "Teeth of the Memory"),
    "AtaqueOleadaProjectile": ("Ataque de la Oleada", "Wave Attack"),
    "AtaqueJefeProjectile": ("Ataque del Arsenal del Jefe", "Boss Arsenal Attack"),
    # ── EL GRIMORIO DEL ETERNO ────────────────────────────────────────────
    "IraSerExteriorCeremoniaProjectile": ("Ceremonia de la Ira de un Ser Exterior",
                                          "Ceremony of the Wrath of an Outer Being"),
    "EstrellaGrimorioProjectile": ("Estrella del Grimorio", "Grimoire Star"),
    "PalabraCortadaProjectile": ("Palabra Cortada", "Severed Word"),
    "GiganteRojaProjectile": ("Gigante Roja", "Red Giant"),
    "ZonaEstallidoGiganteProjectile": ("Zona de Estallido de la Gigante", "Burst Zone of the Red Giant"),
    "LlegadaBrumaProjectile": ("Bruma de la Llegada", "Arrival Mist"),
    "BrumaNacimientoFX": ("Bruma del Nacimiento", "Birth Mist"),
    "BrumaNacimientoIraProjectile": ("Bruma del Nacimiento de la Ira", "Birth Mist of the Wrath"),
    "EscupidizoProjectile": ("Escupidizo", "Spit-Out"),
    "BocadoDelSueloProjectile": ("Bocado del Suelo", "Bite from the Ground"),
    "CaidaDevoradaProjectile": ("Caída Devorada", "Devoured Fall"),
    "FauceDevoradorProjectile": ("Fauce Devorador", "Devouring Maw"),
    "DevoracionEterna": ("Devoración Eterna", "Eternal Devouring"),
    "PrimeraCenaProjectile": ("Primera Cena", "First Feast"),
    "SombraPaginaProjectile": ("La Sombra de la Página", "The Shadow of the Page"),
    "SombraPaginaEterno": ("Sombra de la Página del Eterno", "Shadow of the Eternal's Page"),
    "GrimorioNerviosoFlotante": ("Grimorio Nervioso", "Restless Grimoire"),
    "SombraPaginaCaza": ("Sombra de la Página Cazadora", "Hunting Page Shadow"),
    "GrietaDeTintaProjectile": ("Grieta de Tinta", "Ink Rift"),
    "ManchaDeTinta": ("Mancha de Tinta", "Ink Stain"),
    "SombraEspiralGuardianProjectile": ("Sombra en Espiral del Guardián", "Guardian's Spiral Shadow"),
    "DignosFXProjectile": ("Teatro de los Dignos", "Theater of the Worthy"),
    "ArcaneBolt": ("Dardo Arcano del Grimorio", "Arcane Bolt of the Grimoire"),
    "AuraJuicio2Ancla": ("Ancla del Aura del Vacío", "Void Aura Anchor"),
    "AuraPortadorHalo": ("Portador del Aura", "Aura Bearer"),
    # ── LAS ARMAS DEFINITIVAS Y DE INVESTIGACIÓN ──────────────────────────
    "LaUltimaPalabraProjectile": ("La Última Palabra", "The Last Word"),
    "JuicioDosSolesProj": ("Juicio de los Dos Soles", "Judgment of the Two Suns"),
    "RenglonCargaProj": ("Citación del Reglón", "Line Citation"),
    "RenglonLineaProj": ("Reglón Final", "Final Line"),
    "MiradaCargaProj": ("Carga de la Mirada", "Gaze Charge"),
    "MiradaRayoProj": ("Rayo de la Mirada del Eterno", "Gaze Ray of the Eternal"),
    "LaMiradaProyectil": ("Ojo de la Mirada", "Eye of the Gaze"),
    "LaMiradaRayo": ("Rayo de la Mirada", "Gaze Ray"),
    "TajoDelVacioProj": ("Tajo del Vacío", "Slash of the Void"),
    "FaroDelEclipseHaz": ("Haz del Faro del Eclipse", "Eclipse Beacon Beam"),
    "PrimerTrazoHeld": ("Primer Trazo", "First Stroke"),
    "PrimerTrazoFajo": ("Fajo del Primer Trazo", "First Stroke Bundle"),
    "PortalTrioProjectile": ("Gatillo del Trío", "Trio Trigger"),
    "TrioRescoldoProjectile": ("Rescoldo del Trío", "Trio Ember"),
    "TresCasasProjectile": ("Fuego de las Tres Casas", "Fire of the Three Houses"),
    "SakugaDelCielo": ("Sakuga del Cielo", "Sakuga from the Sky"),
    "ArcoSobretensionProjectile": ("Arco de Sobretensión", "Arc Surge Beam"),
    "RayoConvergenteProjectile": ("Rayo Convergente", "Convergent Ray"),
    "VerboPrimordialProjectile": ("Verbo Primordial", "Primordial Word"),
    "VerboDetonacionProjectile": ("Detonación del Verbo", "Detonation of the Word"),
    "RencorPrimordialProjectile": ("Rencor Primordial", "Primordial Grudge"),
    "SinfoniaPrimordialProjectile": ("Chispa de la Sinfonía Primordial",
                                     "Spark of the Primordial Symphony"),
    "EclipsePrimordialProjectile": ("Eclipse Primordial", "Primordial Eclipse"),
    "TentaculoEquinoccioProjectile": ("Equinoccio de la Apatía", "Equinox of Apathy"),
    # ── LAS INVESTIGACIONES DE AURAS Y LA ÉGIDA ───────────────────────────
    "CoronaDePlumasProjectile": ("Corona de Plumas", "Crown of Feathers"),
    "DerrameDeTintaProjectile": ("Derrame de Tinta", "Ink Spill"),
    "GuardiaNovaProjectile": ("Guardia de Nova", "Nova Guard"),
    "AnilloEnfriamientoProjectile": ("Anillo del Enfriamiento", "Cooldown Ring"),
    "NovaParryProjectile": ("Nova del Parry", "Parry Nova"),
    "EmbestidaNovaProjectile": ("Embestión de la Égida", "Aegis Charge"),
    "PulsoEcoProjectile": ("Pulso del Eco Cuántico", "Quantum Echo Pulse"),
    "SolCoronadoProjectile": ("Sol Coronado", "Crowned Sun"),
    "SolCoronadoNovaProjectile": ("Nova del Sol Coronado", "Nova of the Crowned Sun"),
    # ── LAS ESTRELLAS Y LOS AGUJEROS NEGROS ───────────────────────────────
    "SunProjectile": ("Sol de Plasma", "Plasma Sun"),
    "CosmicShockwaveProjectile": ("Onda de Choque Cósmica", "Cosmic Shockwave"),
    "SupernovaProjectile": ("Supernova", "Supernova"),
    "NeutronStarProjectile": ("Estrella de Neutrones", "Neutron Star"),
    "WhiteDwarfProjectile": ("Enana Blanca", "White Dwarf"),
    "DeadStarProjectile": ("Estrella Muerta", "Dead Star"),
    "RedSupergiantProjectile": ("Supergigante Roja", "Red Supergiant"),
    "PulsarProjectile": ("Púlsar", "Pulsar"),
    "MagnetarProjectile": ("Magnetar", "Magnetar"),
    "NovaEncadenadaProjectile": ("Nova Encadenada", "Chained Nova"),
    "ColapsoMagnetarProjectile": ("Estrella del Colapso del Magnetar", "Star of the Magnetar Collapse"),
    "CosmicBlackHoleProjectile": ("Agujero Negro Cósmico", "Cosmic Black Hole"),
    "CosmicAscendidoBlackHoleProjectile": ("Agujero Negro Cósmico Ascendido", "Ascended Cosmic Black Hole"),
    "AgujeroRunicoPuroProjectile": ("Agujero Rúnico Puro", "Pure Runic Black Hole"),
    "BrumaBlackHoleProjectile": ("Agujero Negro de la Bruma", "Mist Black Hole"),
    "BrumaAscendidoBlackHoleProjectile": ("Agujero Negro de la Bruma Ascendido", "Ascended Mist Black Hole"),
    "UmbralBlackHoleProjectile": ("Agujero Negro del Umbral", "Threshold Black Hole"),
    "UmbralAscendidoBlackHoleProjectile": ("Agujero Negro del Umbral Ascendido", "Ascended Threshold Black Hole"),
    "OlvidoBlackHoleProjectile": ("Agujero Negro del Olvido", "Black Hole of Oblivion"),
    "OlvidoAscendidoBlackHoleProjectile": ("Agujero Negro del Olvido Ascendido", "Ascended Oblivion Black Hole"),
    "SupremoBlackHoleProjectile": ("Agujero Negro Supremo", "Supreme Black Hole"),
    "SupremoAuroraBlackHoleProjectile": ("Agujero Negro Supremo Aurora", "Supreme Aurora Black Hole"),
    "FiloHorizonteProjectile": ("Filo del Horizonte", "Edge of the Horizon"),
    "GargantaVacioProjectile": ("Garganta del Vacío", "Throat of the Void"),
    "CorazonColapsoProjectile": ("Corazón del Colapso", "Heart of the Collapse"),
    "CoroEspectralProjectile": ("Coro Espectral", "Spectral Choir"),
    "UmbralRotoProjectile": ("Umbral Roto", "Broken Threshold"),
    "RelojArenaProjectile": ("Reloj de Arena Cósmico", "Cosmic Hourglass"),
    "MareaGravitatoriaProjectile": ("Marea Gravitatoria", "Gravitational Tide"),
    "MareaChicaProjectile": ("Ola Menor de la Marea", "Minor Tide Wave"),
    "LluviaMeteorosProjectile": ("Lluvia de Meteoros", "Meteor Rain"),
    "MeteoroProjectile": ("Meteoro", "Meteor"),
    "CometaErranteProjectile": ("Cometa Errante", "Wandering Comet"),
    "LagrimaSolarProjectile": ("Lágrima del Sol Moribundo", "Tear of the Dying Sun"),
    "DecretoEclipseProjectile": ("Círculo del Decreto del Eclipse", "Circle of the Eclipse Decree"),
    "SembradorPulsarProjectile": ("Púlsar del Sembrador", "Sower's Pulsar Anchor"),
    "PlasmaStormProjectile": ("Tormenta de Plasma", "Plasma Storm"),
    "PhoenixNovaProjectile": ("Nova del Fénix", "Phoenix Nova"),
    "QuantumSplitProjectile": ("Escisión Cuántica", "Quantum Split"),
    "RuneSunProjectile": ("Sol Rúnico", "Runic Sun"),
    "SolVivoProjectile": ("Sol Vivo", "Living Sun"),
    "RafagaSolarProjectile": ("Ráfaga de la Vela Solar", "Solar Sail Burst"),
    "VelaSolarProjectile": ("Vela Solar", "Solar Sail"),
    "PulsoPulsarProjectile": ("Pulso del Metrónomo", "Metronome Pulse"),
    "TajoGuadanaProjectile": ("Tajo de la Guadaña", "Scythe Slash"),
    "FisuraDesgarroProjectile": ("Fisura del Desgarro", "Tear Fissure"),
    "RayoPrimordialProjectile": ("Impacto del Rayo Primordial", "Primordial Lightning Impact"),
    "RunicLightning": ("Rayo Rúnico", "Runic Lightning"),
    "VenaTruenoProjectile": ("Caída del Dragón de Vena Trueno", "Fall of the Thunder-Vein Dragon"),
    "TormentaNebularProjectile": ("Tormenta Nebular", "Nebular Storm"),
    "TruenoPerlinProjectile": ("Arco Eléctrico de Perlin", "Perlin Lightning Arc"),
    "NebulaLightning": ("Látigo Eléctrico de la Medusa", "Jellyfish's Electric Whip"),
    "CicloEstelarProjectile": ("Ciclo Estelar", "Stellar Cycle"),
    "DanzaOrbesProjectile": ("Danza de los Orbes", "Dance of the Orbs"),
    "LenteAbismoProjectile": ("Lente del Abismo", "Lens of the Abyss"),
    "SierpeEstelarProjectile": ("Sierpe Estelar", "Stellar Serpent"),
    "OuroborosAstralProjectile": ("Ouroboros Astral", "Astral Ouroboros"),
    "CaravanaEspectralProjectile": ("Caravana Espectral", "Spectral Caravan"),
    "AnguilaSolarProjectile": ("Anguila Solar", "Solar Eel"),
    "CienpiesRunicoProjectile": ("Ciempiés Rúnico", "Runic Centipede"),
    "FlageloEstelarProjectile": ("Flágelo Estelar", "Stellar Scourge"),
    "ViboraGenesiacaProjectile": ("Víbora Genesíaca", "Genesiac Viper"),
    "BoaEclipseProjectile": ("Boa del Eclipse", "Eclipse Boa"),
    "FarolGuardianProjectile": ("Farol Guardián", "Guardian Lantern"),
    "CintaAuroraProjectile": ("Cinta Aurora", "Aurora Ribbon"),
    "ManadaAstralProjectile": ("Manada Astral", "Astral Pack"),
    "TelarEstrellaProjectile": ("Estrella del Telar", "Loom Star"),
    "TajoAstralProjectile": ("Tajo Astral", "Astral Slash"),
    "FlorQueFloreceProjectile": ("Flor que Florece", "Blooming Flower"),
    "PetaloCortanteProjectile": ("Pétalo Cortante", "Cutting Petal"),
    "LanzaAlbaProjectile": ("Lanza del Alba", "Spear of Dawn"),
    "PenduloJuicioProjectile": ("Péndulo del Juicio", "Pendulum of Judgment"),
    "EminenciaAtrozProjectile": ("Congregación de Espíritus", "Congregation of Spirits"),
    "EnjambrePrismaticoProjectile": ("Enjambre Prismático", "Prismatic Swarm"),
    "AbrazoNebulosaProjectile": ("Abrazo de la Nebulosa", "Embrace of the Nebula"),
    "DesgarroCuanticoProjectile": ("Desgarro Cuántico", "Quantum Tear"),
    "PortalDimensionalProjectile": ("Portal Dimensional", "Dimensional Portal"),
    "PliegueEspacioProjectile": ("Pliegue del Espacio", "Space Fold"),
    "HeridaElectricaProjectile": ("Herida Eléctrica", "Electric Wound"),
    "LeviatanEspectralProjectile": ("Leviatán Espectral", "Spectral Leviathan"),
    "RafagaNovaProjectile": ("Ráfaga Nova", "Nova Burst"),
    "FolioErranteProjectile": ("Folio Errante", "Wandering Folio"),
    "PlumaPrimordialProjectile": ("Pluma Primordial", "Primordial Feather"),
    "SelloErranteProjectile": ("Sello Errante", "Wandering Seal"),
    "LenguaTintaProjectile": ("Lengua de Tinta", "Ink Tongue"),
    "OjoTextoProjectile": ("Ojo del Texto", "Eye of the Text"),
    "VersoVivoProjectile": ("Verso Vivo", "Living Verse"),
    "TentaculoCosmicoProjectile": ("Tentáculo del Vacío", "Tentacle of the Void"),
    "BrumaNovaGiganteProjectile": ("Nova de Bruma de la Gigante", "Mist Nova of the Red Giant"),
    # ── LAS MASCOTAS Y LAS INVOCACIONES ───────────────────────────────────
    "AethonMenorPet": ("Aethon Menor", "Lesser Aethon"),
    "AethonMenorOscuroPet": ("Aethon Menor Oscuro", "Dark Lesser Aethon"),
    "GrimorioMenorPet": ("Grimorio Menor", "Lesser Grimoire"),
    "MiniEstallidoPet": ("Mini Estallido", "Mini Burst"),
    "VastagoDelEternoPet": ("Vástago del Eterno", "Offshoot of the Eternal"),
    "CriaEstelarMinion": ("Cría Estelar", "Stellar Hatchling"),
    "DagaEternaMinion": ("Daga Eterna", "Eternal Dagger"),
    "OjoEternoMinion": ("Ojo Eterno", "Eternal Eye"),
    "LivingPulsarMinion": ("Púlsar Vivo", "Living Pulsar"),
    "NebulaJellyfishMinion": ("Medusa Nebular", "Nebula Jellyfish"),
    "StellarCometMinion": ("Cometa Estelar", "Stellar Comet"),
    "FragmentoSupernovaMinion": ("Fragmento de Supernova", "Supernova Fragment"),
    # ── LOS ADORNOS (halos y efectos sin daño) ────────────────────────────
    "AlasAuroraHalo": ("Alas de Aurora", "Aurora Wings"),
    "AnilloRunicoDorsalHalo": ("Círculo Rúnico Dorsal", "Dorsal Runic Circle"),
    "AnillosSolRunicoHalo": ("Anillos del Sol Rúnico", "Runic Sun Rings"),
    "AnillosSolaresHalo": ("Anillos Solares", "Solar Rings"),
    "BrilloSolarHalo": ("Brillo Solar", "Solar Glow"),
    "MetronomoPulsarHalo": ("Metrónomo de Púlsar", "Pulsar Metronome"),
    "SelloGenesisHalo": ("Sellos del Génesis", "Genesis Seals"),
}

# Las clases base abstractas no se disparan nunca: no llevan nombre.
SIN_NOMBRE = {"HazDeLaLibreria", "ProyectilDeLaLibreria", "ProyectilDelSello"}

# ---------------------------------------------------------------------------
# LOS BUFFS: clase → {idioma: {"Campo": "texto"}}.
# en-US traía el nombre técnico y las descripciones en español; es-ES solo
# necesita tres retoques de escritura.
# ---------------------------------------------------------------------------
BUFFS = {
    "AethonMenorBuff": {
        "en": {"DisplayName": "Memory of Aethon",
               "Description": "A small memory of something greater lights your way"},
    },
    "AuraVacioBuff": {
        "en": {"DisplayName": "Void Aura",
               "Description": "The void power of an Outer Being surrounds you, hurting everything that comes close",
               "Trabajando": "✦ The void is claiming prey"},
        "es": {"Description": "El poder del vacío de un Ser Exterior te rodea y daña a todo el que se acerca"},
    },
    "CriaEstelarBuff": {
        "en": {"DisplayName": "Stellar Hatchling",
               "Description": "A hatchling stellar serpent swims at your side and hunts your enemies"},
    },
    "DagaEternaBuff": {
        "en": {"DisplayName": "Eternal Dagger",
               "Description": "The devoured dagger orbits its prey"},
    },
    "FragmentoSupernovaBuff": {
        "en": {"DisplayName": "Supernova Fragment",
               "Description": "A winged singularity floats at your shoulder, firing bursts and rays at your enemies"},
    },
    "GrimorioMenorBuff": {
        "en": {"DisplayName": "Lesser Grimoire",
               "Description": "A small grimoire, mischievous and curious"},
    },
    "LivingPulsarBuff": {
        "en": {"DisplayName": "Living Pulsar",
               "Description": "A neutron star spins at your side, its beams raking your enemies"},
    },
    "NebulaJellyfishBuff": {
        "en": {"DisplayName": "Nebula Jellyfish",
               "Description": "A nebula jellyfish drifts at your side in pulses of gravity"},
    },
    "OjoEternoBuff": {
        "en": {"DisplayName": "Eyes of the Eternal",
               "Description": "The grimoire's eyes float in a crown and fire their black mist ray"},
    },
    "QuemaduraVacioExterior": {
        "en": {"DisplayName": "Outer Void Burn",
               "Description": "The black flames of the void consume you: inside the aura, 1 to {0} damage per tick "
                              "depending on how close you are to its bearer — and when the aura lets go of you, "
                              "you KEEP BURNING for 5 more seconds with 1% of your max life every half second"},
        "es": {"DisplayName": "Quemadura del vacío exterior"},
    },
    "StellarCometBuff": {
        "en": {"DisplayName": "Stellar Comet",
               "Description": "A living comet orbits you and dives onto your enemies"},
    },
    "VastagoDelEternoBuff": {
        "en": {"DisplayName": "Offshoot of the Eternal",
               "Description": "An offshoot of the cosmos shaped like a book: it breathes, blinks and follows you as you fly"},
    },
    "LaMarcaSilenciosa": {
        "en": {"Description": "The eye marked you: the void's burn finds you"},
    },
    "VacioExterior": {
        "en": {"DisplayName": "Outer Void",
               "Description": "The Void Fire recognizes its master and grants a small improvement"},
        "es": {"Description": "El Fuego del Vacío reconoce a su dueño y da una pequeña mejora"},
    },
    "MundoInteriorBuff": {
        "en": {"DisplayName": "Inner World"},
    },
    "AndarEstelarBuff": {
        "es": {"Description": "En este punto solo eres energía"},
    },
    "PresenciaEstelarBuff": {
        "es": {"Description": "Te encuentras ante algo no humano, pero amistoso"},
    },
}

BUFFS_RETIRADOS = ("QuemaduraCosmica", "JuicioDelAlba")

# Los ítems cuyo Tooltip vacío estaba comentado en es-ES.
TOOLTIPS_VACIOS = ("BolsaAjuarPortador", "BolsaFormaEterna", "BolsaMaestra", "CodiceHabilidades",
                   "CoroDeLosProfundos", "ElOjoQueMira", "MundoInteriorEternoItem", "PlumaDelEscribaSanto")

CLASE_PROYECTIL = re.compile(
    r"class\s+([A-Za-z0-9_]+)\s*:\s*(?:ModProjectile|ProyectilDeLaLibreria|ProyectilDelSello|"
    r"HazDeEfectosProjectile|HazDeLaLibreria|HazHostilDeEfectosProjectile)\b")


def entre_comillas(texto):
    return '"' + texto.replace("\\", "\\\\").replace('"', '\\"') + '"'


def leer(ruta):
    with open(ruta, encoding="utf-8", newline="") as archivo:
        return archivo.read().split("\n")


def guardar(ruta, lineas):
    with open(ruta, "w", encoding="utf-8", newline="") as archivo:
        archivo.write("\n".join(lineas))


def limites(lineas, seccion):
    """Los índices de «Seccion: {» y de su «}» de cierre (los dos en el borde izquierdo)."""
    inicio = next(i for i, linea in enumerate(lineas) if linea == seccion + ": {")
    fin = next(i for i in range(inicio + 1, len(lineas)) if lineas[i] == "}")
    return inicio, fin


def borrar_bloque(lineas, seccion, clave):
    """Borra el bloque «\tClave: { … \t}» de una sección (y el renglón en blanco previo)."""
    inicio, fin = limites(lineas, seccion)
    for i in range(inicio + 1, fin):
        if lineas[i] == "\t" + clave + ": {":
            j = i
            while lineas[j] != "\t}":
                j += 1
            if i - 1 > inicio and lineas[i - 1].strip() == "":
                i -= 1
            del lineas[i:j + 1]
            return True
    return False


def poner_campo(lineas, seccion, clave, campo, valor):
    """Escribe «\t\tCampo: "valor"» dentro del bloque «\tClase: { … }»
    (o corrige la línea suelta «\tClase.Campo: …» cuando el texto va en una sola línea)."""
    inicio, fin = limites(lineas, seccion)
    suelta = "\t" + clave + "." + campo + ":"
    for i in range(inicio + 1, fin):
        if lineas[i].startswith(suelta):
            lineas[i] = suelta + " " + valor
            return "corregido"
        if lineas[i] == "\t" + clave + ": {":
            j = i + 1
            while lineas[j] != "\t}":
                if lineas[j].startswith("\t\t" + campo + ":"):
                    lineas[j] = "\t\t" + campo + ": " + valor
                    return "corregido"
                j += 1
            lineas.insert(j, "\t\t" + campo + ": " + valor)
            return "añadido"
    raise SystemExit("no existe el bloque {0}.{1}".format(seccion, clave))


def poner_nombre_proyectil(lineas, clase, nombre):
    """Reemplaza la línea del nombre del proyectil (activa o comentada) o la añade al final."""
    inicio, fin = limites(lineas, "Projectiles")
    activa = re.compile(r"^\t*" + re.escape(clase) + r"\.DisplayName\s*:.*$")
    comentada = re.compile(r"^\t*//\s*" + re.escape(clase) + r"\.DisplayName\s*:.*$")
    for i in range(inicio + 1, fin):
        if activa.match(lineas[i]):
            lineas[i] = "\t\t{0}.DisplayName: {1}".format(clase, entre_comillas(nombre))
            return "corregido"
        if comentada.match(lineas[i]):
            lineas[i] = "\t\t{0}.DisplayName: {1}".format(clase, entre_comillas(nombre))
            return "descomentado"
    fin = limites(lineas, "Projectiles")[1]
    while lineas[fin - 1].strip() == "":
        fin -= 1
    lineas.insert(fin, "\t\t{0}.DisplayName: {1}".format(clase, entre_comillas(nombre)))
    return "añadido"


def clases_del_codigo():
    clases = set()
    for dirpath, _, archivos in os.walk(RAIZ / "Content"):
        if os.sep + "obj" + os.sep in dirpath + os.sep:
            continue
        for nombre in archivos:
            if nombre.endswith(".cs"):
                with open(os.path.join(dirpath, nombre), encoding="utf-8", errors="replace") as archivo:
                    clases.update(m.group(1) for m in CLASE_PROYECTIL.finditer(archivo.read()))
    return clases


def arreglar(identificador, ruta, clases):
    lineas = leer(ruta)
    informe = {"corregido": 0, "descomentado": 0, "añadido": 0}
    for jubilado in BUFFS_RETIRADOS:
        borrar_bloque(lineas, "Buffs", jubilado)
    for clave, idiomas in BUFFS.items():
        for campo, texto in idiomas.get(identificador, {}).items():
            poner_campo(lineas, "Buffs", clave, campo, entre_comillas(texto))
    if identificador == "es":
        for item in TOOLTIPS_VACIOS:
            poner_campo(lineas, "Items", item, "Tooltip", '""')
        for i, linea in enumerate(lineas):
            lineas[i] = linea.replace("quemadura cósmica", "quemadura del vacío exterior")
    for clase, nombres in sorted(NOMBRES.items()):
        if clase not in clases:
            raise SystemExit("la clase {0} de la tabla no existe en el código".format(clase))
        informe[poner_nombre_proyectil(lineas, clase, nombres[0 if identificador == "es" else 1])] += 1

    # Las claves de proyectiles que ya no tienen clase en el código.
    muertas = []
    inicio, fin = limites(lineas, "Projectiles")
    for i in range(fin - 1, inicio, -1):
        m = re.match(r"^\t*(?://\s*)?([A-Za-z0-9_]+)\.DisplayName\s*:", lineas[i])
        if m and m.group(1) not in clases:
            muertas.append(m.group(1))
            del lineas[i]
    guardar(ruta, lineas)
    return informe, sorted(muertas)


def main():
    clases = clases_del_codigo()
    print("clases de proyectil en el código: {0} · con nombre propio en la tabla: {1}".format(
        len(clases - SIN_NOMBRE), len(NOMBRES)))
    sin_tabla = sorted(clase for clase in clases - SIN_NOMBRE if clase not in NOMBRES)
    if sin_tabla:
        raise SystemExit("faltan en la tabla: {0}".format(", ".join(sin_tabla)))
    for identificador, ruta in (("en", EN), ("es", ES)):
        informe, muertas = arreglar(identificador, ruta, clases)
        print("{0}: nombres {1} · claves de proyectiles retiradas: {2}".format(
            ruta.name, informe, ", ".join(muertas) or "ninguna"))
    if MX.exists():
        os.remove(MX)
        print("borrado: {0}".format(MX.name))


if __name__ == "__main__":
    main()
