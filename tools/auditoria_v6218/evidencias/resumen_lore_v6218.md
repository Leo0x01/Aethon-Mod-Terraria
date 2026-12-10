# Digesto factual: «Aethon, the Eternal Grimoire» (repositorio Aethon-Mod-Terraria)

**Alcance.** Lectura de solo lectura (10-12-2026). Leídos completos: HOJA-DE-RUTA.md, LORE-DESPUES.md, LORE-ANTES.md, ESTADO_v6.217.md, ESTADO_v6.216.md, STABLE-SNAPSHOT.md, README.md, CARACTERISTICAS.md, DISEÑO_DEL_MOD.md, LA-SUPERFORJA.md, PROMPT-MUNDO-INTERIOR.md, MAESTRO.md y CHANGES.md (entero, 621 líneas). De `AethonMod/Localization/es-MX_Mods.AethonMod.hjson` se leyeron los bloques de lore, voces, jefes, ítems, buffs, biomas, pueblo e interfaz; las carpetas de `AethonMod/Content` se listaron por nombre. Las claves se citan sin el prefijo común `Mods.AethonMod.`. «Sin evidencia» significa que no apareció en los archivos leídos; no equivale a «abandonado». El texto pasa del máximo sugerido de 3000 palabras para no perder nombres, citas ni cifras.

**Estado actual.** `build.txt`: `version = 6.218`, `displayName = Aethon, the Eternal Grimoire`. Último commit: «v6.218 (wip): auditoría del código…» (2026-12-10); última etiqueta: v6.217. Ningún documento describe todavía la v6.218.

## 1. PREMISA DEL MUNDO

- Aethon, «el Eterno», «no es un dios —los dioses fueron comidas—: es hambre con dirección» (`Cronista.LoreHabla2`). No come materia, luz ni almas: «devora finales» (`Pergamino.LoreAethon2`).
- El Grimorio del Eterno no es un arma: es Aethon «PLEGADO, en la palma de una mano» (`Cronista.LoreHabla3`). Plegarse «es una postura de caza»; el libro es «Infinitud compactada en paciencia» (`Cronista.LoreHabla4`). Terraria es «una dimensión defendida que rechazó dioses mayores que él», y aun así lo dejó entrar.
- El jugador es el portador: «lo Único Indevorable» (LORE-DESPUES, sección [7]), que «muere y vuelve»; su entrada es «el único borrador infinito» de la carrera del Cronista (`Cronista.LoreHabla7`).
- El móvil de Aethon es el aburrimiento: «El aburrimiento de Aethon es saturación —un paladar que ya probó todo—» (`Cronista.LoreHabla12`).
- El grimorio llegó con La Llegada («como correspondencia que nadie recuerda haber pedido») y «El altar lo arraiga a esta realidad» (`Cronista.LoreHabla9`). La Marca alcanzó «todo lo que respira» (`Cronista.LoreHabla5`).
- Dos escalas que no se sustituyen: «El Nivel pregunta ¿cuánto ha comido? El Despertar pregunta ¿cuánto de Aethon cabe en ti?» (`Cronista.LoreHabla6`). El Despertar es ritual, con «las Ciento Veinte Puertas» (`Pergamino.LoreII_ElDespertar`). La única moneda es la Esencia del Eterno: «No hay fragmentos: solo Esencia del Eterno» (`Cronista.LoreHabla14`).
- Progresión jugable según los textos del juego: LA CAÍDA deja al Grimorio Dormido; el portador lo toma (LA LLEGADA); las bajas alimentan el Nivel y el hambre; en el Altar de la Consagración del Eterno se consagran ofrendas con esencias y el libro las devora para subir el Despertar («Escúchame, portador: para DESPERTAR necesito ofrendas CONSAGRADAS», `Caida.ElMandatoDelAltar`).
- Cada puerta exige cazar jefes: «LAS PUERTAS DE LA CAZA: Rey Gelatina (3) · Ojo de Cthulhu (5) · … · Señor de la Luna (50) · Aethon (100)» (`Pergamino.Despertar2`). Mil esencias forjan en el altar el ítem «Puerta del Mundo Interior».
- Cima: «DESPERTAR 100: LA IRA DE UN SER EXTERIOR» (`Despertar.HitoMaximo`). La Forma Eterna se construye «en EL DESPERTAR (101-120)» y al 120 estalla LA MANIFESTACIÓN (`FormaEterna.TooltipPuerta`). Tras esa puerta el pueblo pasa a hablar «bajito, con la puerta entreabierta» (`Cronista.LoreHabla19`).
- Cierre declarado del lore: «el dios que devora universos esperó todo este tiempo no a un apóstol, sino a la primera compañía de su eternidad —y cuando el portador completa la Forma Eterna, el hambre, por primera vez, no está sola» (`Pergamino.LoreV_Larespuestafinal`).
- Regla del canon: «Cada pregunta abierta queda canónicamente sin respuesta —un dios que lo sabe todo solo puede ser herido por las preguntas» (`Pergamino.LorePiezas1`).
- Premisa antigua (documentos marcados «DOC HISTÓRICA»): «Aethon, la Luz Primordial», los Altarenes Antiguos, el Fragmento Génesis, «El Nombre de Aethon» y una prueba de cinco fases (CARACTERISTICAS.md, DISEÑO_DEL_MOD.md).

## 2. GLOSARIO

- **Aethon / el Eterno**: la entidad devoradora de universos; «hambre con dirección».
- **Grimorio del Eterno**: el arma inicial; Aethon plegado en forma de libro.
- **Portador**: el jugador que carga el grimorio.
- **La Caída**: la primera noche; el grimorio cae como cometa de tinta.
- **La Llegada**: la aparición única del grimorio junto a su portador.
- **La Marca**: «vapor del Eterno» que impregna todo lo que llega al mundo.
- **Esencia del Eterno**: la moneda única; «cada gota es un pedazo de un universo que ya no existe» (`Cronista.LoreHabla14`).
- **Nivel**: cuánto ha comido el grimorio; escala sin tope.
- **Despertar**: cuánto de Aethon cabe en el portador; escala ritual de Ciento Veinte Puertas.
- **Puerta**: cada peldaño del Despertar; cada una exige su Festín.
- **Festín / Primera Cena**: la devoración de un jefe.
- **Hambre**: el indicador del libro que dispara las oleadas.
- **Oleadas de Hambre**: el asedio con jefes guardianes («Furia del grimorio»).
- **El Juicio**: «los SEIS guardianes a la vez, ×15 en TODO. El festín final.» (`Furia.OleadaEspecial`).
- **El Dado del Invierno**: «{0} se sienta a la mesa (oleada {1} — 1 de 100)» (`Furia.JefeRaro`).
- **Onceava Oleada**: «No es hambre. Es examen.» (LORE-DESPUES, sección [13]).
- **Consagrar**: sellar un arma o un material en el altar con esencias para que el libro pueda devorarlo.
- **Altar de la Consagración del Eterno**: altar único por mundo; come ofrendas consagradas y abre el Mundo Interior.
- **Escuadrón**: los once ojos y las cinco dagas que orbitan al portador.
- **Sombras de la Página**: brazos de tinta que atrapan y devoran.
- **Ira de un Ser Exterior**: «un recuerdo con la seguridad quitada», durante seis segundos (LORE-DESPUES, sección [10]).
- **Forma Eterna**: las doce partes construidas en el Despertar 101–120; al 120 se convierte en el accesorio Aura del Vacío.
- **Aura del Vacío / Quemadura del vacío**: el campo del portador y el debuff que aplica por cercanía.
- **Mundo Interior / El Interior del Eterno**: el submundo, cuerpo del dios.
- **Pilar Prisma**: la salida del interior y la arena donde se invoca a los jefes devorados.
- **Definitivas**: las armas definitivas de la casa (bolsa 24 del Cofre del Arsenal).
- **RC2 (Rayo Concentrado 2)**: el rayo definitivo base.
- **El Compendio del Eterno**: el texto de lore del juego, que se abre con el Despertar.
- **El Ajuar del Portador**: bolsa 29 del Cofre del Arsenal, con trece regalos.
- **BrumaFX**: librería de niebla de la casa. **SForja**: su generador de sprites por código.

## 3. PERSONAJES Y VOCES

- **Aethon / el Eterno.** El libro que habla. «No hablo con la boca, portador: mis palabras nacen YA DENTRO de tus pensamientos… una voz morada dentro de tu cabeza, que se alimenta de lo que matas» (`Caida.Presentacion`). CHANGES v6.176 fija que habla «en la mente del jugador no en el chat».
- **El Grimorio Dormido.** El libro caído que espera al portador. Su ficha de catálogo reza «Numero: ∞ · Nº ????? · FUERA DEL CATÁLOGO» (`NPCs.GrimorioDormido`).
- **El portador.** El jugador, que tras la última puerta «ya no cabe en la palabra persona» (`Cronista.LoreHabla19`).
- **El Cronista.** NPC de pueblo: «el escriba que sobrevivió a la primer devoración» (`Cronista.Llega`); «El escriba que no muere. Vio nacer el grimorio y seguirá contándolo cuando tu nombre sea una nota al pie…» (`NPCs.ElCronista.Bestiario`). Vende Esencias del Eterno y narra el Compendio con el botón «Lore».
- **La voz del hambre.** Los susurros del libro: «…hambre… HAMBRE… HAMBRE…» (`Eco.Hambre.Susurro4`).
- **El escuadrón.** «los 11 ojos y las 5 dagas» (clave `CetroCompleto`): los once ojos del Eterno y las cinco dagas (Cristal · Llama · Roca · Vacío · Veredicto).
- **Aethon, el Grimorio Eterno / Aethon Recuerdo.** El jefe principal: «Fragmentos de un recuerdo lejano - Aethon» y «El Recuerdo Completo - Aethon». «Lo que queda de la mente de un dios muerto: un recuerdo que aún arde.» (`NPCs.AethonBoss.Bestiario`).
- **Aethon (Sellado).** El jefe final actual: «El grimorio mismo, sellado en su propio interior» (`NPCs.AethonSellado.Bestiario`).
- **Los NPC del pueblo.** Chismes sobre el grimorio y su cría (`Pueblo.Chismes`) y, tras el Despertar 120, los diálogos de «Inquietud» (`Pueblo.Inquietud`).
- **El Escriba.** Solo sobrevive en los nombres «El Reloj de Arena del Escriba» (ítem de pruebas) y «Pluma del Escriba Santo». El jefe demo «EL ESCRIBA» fue borrado por orden del dueño en la v6.53 (comentario en `Weapons/PrimerTrazo.cs`).
- **Personajes de la versión antigua.** El Testigo y los jefes antiguos fueron borrados por orden del dueño en la v6.50.61: el comentario del hjson dice que «HollowTitan, RiftKeeper, EchoArcher, EchoBlade and TheWitness died with their entries».

## 4. INVENTARIO DE CONTENIDO ACTUAL

`AethonMod/Content` tiene 501 archivos .cs: 499 en 21 carpetas más `AethonConfig.cs` y `AethonConfigServidor.cs`.

- **Jefes.**
  - «Fragmentos de un recuerdo lejano - Aethon» (`AethonBoss`, `AethonBossOscuro`) y su fusión «El Recuerdo Completo - Aethon» (`AethonBossFusionado`). Fases con nombre en el hjson: El Polvo Estelar · La Canción del Tiempo · La Gravedad · El Telar · El Veredicto. Ataques con nombre propio: EL DESTELLO, EL JUICIO DE LUZ, LA NOVA PRIMORDIAL, EL RAYO PRIMORDIAL, EL VÓRTICE PRIMORDIAL, EL RELOJ DE ARENA CÓSMICO, EL CORO ESPECTRAL, LA MANADA ASTRAL, EL TELAR DE CONSTELACIONES, EL DECRETO DEL ECLIPSE, EL ESTALLIDO RADIANTE, LA DANZA SOLAR, LAS LANZAS ETERNAS, LA CORONA ETERNA, EL SOL DEL DIOS, LOS SEIS RENGLONES DEL DIOS, EL RAYO CONCENTRADO DEL DIOS, LA MIRADA DEL CIELO, EL RAYO DE PRUEBA C DEL DIOS, EL HAZ DEL VEREDICTO. En la fusión: EL RECUERDO SE COMPLETA, EL JUICIO FANTASMAL, EL CONCILIO DE ESPEJOS, LA TORMENTA DEL ABISMO.
  - «Aethon (Sellado)» (`AethonSellado`, `AethonSelladoMotorDivino`): nació en la v6.201 («EL CIERRE DEL JUEGO»), tiene tres fases y 18 ataques en la v6.203. El «ataque 20» dispara un RC2 (v6.217).
  - De apoyo: El Grimorio Dormido, El Cronista, Cazador Astral, Muñeco de Pruebas Negro (9.999.999 de vida, v6.199), Ojo del Sello e Ira del Sello.
- **Eventos.** La Caída, La Llegada, las Oleadas de Hambre, El Juicio, El Dado del Invierno, la Onceava Oleada y el ciclo de festines dentro del Mundo Interior. Guardianes de oleada (`GrimorioFuriaSistema.LosSeis`): King Slime, Ojo, Abeja, EoW, Cerebro y Skeletron.
- **Armas.** 88 archivos en `Weapons`, varios con varias clases por archivo:
  - El Grimorio del Eterno (`GrimoireEternal`), «El Primer Trazo» y los Grimorios Hambriento y Hambriento Nervioso (de pruebas).
  - **Definitivas** (7 archivos): El Juicio de los Dos Soles, La Última Palabra, Rayo Concentrado 2, Rayo de Prueba C — El Sueño, El Renglón Final, El Tajo del Vacío y Bastón de la Gigante Roja (prueba).
  - Familias: bastones de rayo, armas fundacionales (Supernova, Tormenta de Plasma, Nova del Fénix, División Cuántica), soles rúnicos I–XX, agujeros negros y sus versiones Ascendido, estrellas reales, Ideas del Grimorio (El Folio Errante, La Pluma Primordial, El Sello Errante, La Lengua de Tinta, El Ojo del Texto, El Verso Vivo), investigaciones (Faro del Eclipse, `MiradaDelEterno`, `CetroDagasEterno`, El Trío del Eterno), La Sombra de la Página, La Regla del Cielo, Suspiro del Cristal, La Flor del Recuerdo, El Ojo que Mira, El Equinoccio, Sol Coronado.
  - **Cofre del Arsenal**: 29 bolsas (comentario en `Items/Bolsas/BolsasCategorias.cs`), entre ellas Bolsa de las Armas Definitivas, Bolsa de Investigaciones, Bolsa de Auras, Bolsa de las Sombras, Bolsa de las Ideas del Grimorio, Bolsa de las Sierpes, Bolsa de las Apuestas, Bolsa de la Forma Eterna, Bolsa Superforja y El Ajuar del Portador.
- **Escuadrón.** Once ojos con cuatro mejoras, agujeros negros rúnicos, soles rúnicos de uno a tres anillos, y las cinco dagas.
- **Accesorios y cosméticos.** Aura del Vacío, El Sello del Génesis, Los Anillos del Sol Rúnico, El Brillo de los Soles Rúnicos, El Anillo Rúnico Dorsal, La Brasa del Eclipse, La Forma Ascendida (2, 3, 4 y 8), Corona de la Reina del Vacío, Corona Rúnica Estelar, El Halo Arcoíris y once alas (Alas Rúnicas Solares, del Vacío, del Eclipse y del Juicio, Corolas del Alba, Alas Serafín del Vacío, Alas Valquiria Rúnica, Alas Quetzal Emplumado, Alas Fénix del Renacer, Alas Tengu del Crepúsculo, Alas Dragón del Vacío).
- **La Forma Eterna.** Doce partes (`FormaEterna.Parte1-12`): LA ESCRITURA, EL PRIMER ANILLO, EL SEGUNDO ANILLO, EL TERCER ANILLO, LA PRIMERA LUZ, LA BRASA, EL PRIMER SOL, EL SEGUNDO SOL, EL TERCER SOL, LAS OFANIM — las ruedas de Ezequiel, EL MANTO y EL AURA DEL VACÍO — la obra maestra.
- **Montura y mascotas.** Andar Estelar (montura; v6.215–v6.217). Mascotas: Pequeño Recuerdo de Aethon y su hermana oscura, Grimorio Menor, El Vástago del Eterno, Cría Estelar, Púlsar Vivo, Cometa Estelar, Medusa Nebular, Fragmento de Supernova.
- **Bloques.** Altar de la Caída, El Altar de la Consagración del Eterno, Altar Prisma, Bruma (vestigio de la vieja caída), La Página del Eterno, El Pilar del Eterno.
- **Biomas.** «Bioma del Sagrario Hueco» (`HollowSanctumBiome`) y el submundo «El Interior del Eterno»: llano de obsidiana, eclipse permanente y tres capas de tentáculos al fondo (PROMPT-MUNDO-INTERIOR.md, actualización v6.120).
- **Sistemas.** Nivel y hambre; Despertar 1–120; consagración y altares; escuadrón persistente; furia y oleadas; Eco de red (`EcoRed`, `EcoSistema`); Forma Eterna; golpe (`GolpeMotor`); escala de armas (`WeaponScaling`); registro de fallos (`RegistroSistema`); calidad y FPS (`CalidadFpsSystem`); configuración de cliente y de servidor.
- **Interfaz.** Altar de las ofrendas, pilar y prisma interiores, «Páginas informativas del grimorio» con pestañas Información y Lore (`PergaminoUI`), `LibroDelEternoUI`, «EL CIELO DEL DESPERTAR», «EL ÁRBOL DE HABILIDADES», selector flotante, barra de conjuro y capas de mapa.
- **Música.** Siete pistas .ogg: AethonRecuerdo (100 BPM, 201,6 s), AethonSellado (100 BPM, re menor, 76,8 s), MundoCorazon, MundoGarganta, MundoSuenoVacio, OleadaHambre y OleadaHambreEpica. Cuarenta y siete archivos de sonido.
- **Objetos de pruebas aún incluidos.** Verdugo de Niveles, La Carnada del Grimorio, Esencia de Hambre, Página en Blanco, El Reloj de Arena del Escriba, Grimorio Hambriento, Grimorio Hambriento Nervioso, Bolsa de Invocadores.

## 5. LA HOJA DE RUTA

HOJA-DE-RUTA.md se titula «HOJA DE RUTA — EL TERCER ACTO (backlog Tasks 86-103)», nació en la Task 85 (era v6.56.2) y hoy lleva la marca «DOC HISTÓRICA». Su tesis: «las Definitivas son los fragmentos del poder de un dios, y el Testamento es, literalmente, SU testamento. ¿Quién firma un testamento? Alguien que va a morir… o alguien que planea volver a por lo que dejó escrito. El tercer acto es EL QUE EMPUÑA LA SENTENCIA». Orden dado: 86 → 87→88 → 89→90→91→92 → 93 → 94→95 → 96→97→98→99→100 → 101 → 102→103. Reglas propias: «RITUAL COMPLETO de la casa» y «Las tareas 94 (versículos) y 101 (jefe) son ESCALONABLES».

La hoja no marca ninguna tarea como hecha ni abandonada. La columna de estado compara lo que ella pide con lo que muestran CHANGES.md y el código.

| Task | Qué plantea la hoja de ruta | Qué muestran el changelog y el código | Estado |
|---|---|---|---|
| 86 La deuda en cero | `SentenciaActual` por derivación («computar, no sincronizar»); Main.rand → Hash01 | `VFX/DefinitivasLib.cs`: «EL ESTADO COMPARTIDO, RETIRADO: SentenciaActual solo lo avanzaba el Testamento (borrado por la letra del usuario)». El azar del dibujo se siembra desde la v6.176 | Parcial |
| 87 El golpe que se siente | Hitstop de 2-4 frames en `GolpeMotor`, sacudida, anticipación | Existe `VFX/TiemposLib.cs` (`Congelar`), llamado desde `VFX/ImpactoLib.cs`; no verifiqué el enganche en todos los golpes | Parcial |
| 88 El silencio y la sentencia habla | 0,3 s de silencio antes del golpe; kill-cam de sentencia | `VFX/AudioLib.cs` tiene `SilenciarZona()`, usada en `GrimorioFuriaSistema`; hay cámara de cine (`Coreografia/`) | Parcial |
| 89 El Escriba nace | NPC ciudadano que vende páginas en blanco y comenta sentencias | No hay NPC Escriba. El Cronista ya narra el lore (v6.180) y tiene tienda (v6.188) | Sin evidencia |
| 90 Las sentencias despiertan | Páginas permanentes por arma (7 armas × 3-5 páginas) | No se encontró sistema de páginas por arma | Sin evidencia |
| 91 El Códice jugable | Libro de interfaz que colecciona páginas de lore y datos por arma | Existe el libro del Compendio con pestañas Información y Lore; no la colección por arma | Parcial |
| 92 El idioma solar | Alfabeto de glifos que se decodifica según el Despertar | Hay 36 glifos rúnicos usados como proyectiles (v6.203); no un idioma decodificable | Parcial |
| 93 El mundo reacciona | Cielo teñido por sentencia; cicatrices donde caen jefes | La palabra «cicatriz» no aparece en el código leído | Sin evidencia |
| 94 Los versículos de maestría | Bajas ocultas por Definitiva; umbrales 50/250/1000 que dan «VERBOS NUEVOS» | La palabra «versículo» no aparece en el código leído | Sin evidencia |
| 95 Las 7 pruebas | Pruebas como «sobrevive a tu propia Ira del Cielo»; «LA LLAVE del jefe final» | «el Partidor» que cita una de las pruebas fue borrado en la v6.56.6 | Sin evidencia |
| 96 VFX del tercer acto | Aberración cromática, succión de polvo, calor, estelas fantasma | Las técnicas existen por separado (`CalorLib`, `SakugaDelCielo`), pero «el Partidor» y «la Escalera» son armas borradas | Parcial |
| 97 Modo Cine + ModConfig | Deslizador Reducido/Normal/Cine | `AethonConfig` no tiene ese deslizador | Sin evidencia |
| 98 El leitmotiv de Aethon | Cuatro notas que viajan por cada Definitiva y jefe; música por capas | Hay siete pistas y `PartituraSellado`; no se encontró sistema de leitmotiv | Sin evidencia |
| 99 La sentencia compartida | En multijugador, dos jugadores conectan Definitivas con menos de 0,5 s | Sin evidencia; el multijugador real está «no probado» (v6.203) | Sin evidencia |
| 100 El banco de pruebas | Sala de maniquíes, medidor de DPS, botón de estrés | Hay Muñeco de Pruebas Negro y «999 Muñecos de Prueba» (v6.182); sin medidor de DPS | Parcial |
| 101 EL QUE EMPUÑA LA SENTENCIA | Jefe espejo que usa cada Definitiva contra el jugador; recompensa LA HERENCIA; 2-4 versiones | Sin evidencia. El cierre jugable documentado es «Aethon (Sellado)» (v6.201) | Sin evidencia |
| 102 Modo Sentencia (NG+) | Bandera de mundo al vencer al jefe espejo: «el mundo ha sido juzgado», enemigos +50 % | Sin evidencia | Sin evidencia |
| 103 Servidor y canal beta | «El fin de semana del servidor + canal beta» | Sin evidencia | Sin evidencia |

Otras promesas de la misma hoja: Task 93 «El mundo reacciona» (el Rayo del Alba pega más al amanecer: «bonus, nunca penalización»), Task 97 «Slider Reducido/Normal/Cine», Task 102 «Un flag, rejugabilidad infinita». Los candidatos técnicos que lista: «purgar BeamLib+BoltRenderer (496 líneas muertas), consolidar helpers en VFXCore (~900 líneas), decidir HazConcentradoLib muerto, TiemposLib (hitstop), PostFXLib, ImpactoLib», «portar la receta C ganadora al RC2 original» y «AgujeroBase para los 10 agujeros negros».

Recientes en su bitácora: v6.56.8 «LA CURA DE LA BANDA PLANA», v6.57 «LA VUELTA DEL HAZ C», v6.58 «EL ATAQUE SOBRE TODO + LA IGNICIÓN A CIEGAS», v6.59 «LA IRA DE UN SER EXTERIOR».

**Purgas que afectan a los objetos que la hoja nombra** (por «letra del usuario»):

- v6.56.3 (`Items/Bolsas/BolsasCategorias.cs`): «EL TESTAMENTO RETIRADO por la letra del usuario: «la puedes borrar, no es necesaria» — era la corona que rotaba las 4 sentencias ×1.3; las 4 viven por sí mismas, sin dictador.»
- v6.56.6 (`Weapons/Definitivas/RayoConcentradoDos.cs`): «LA PURGA DE LAS ARMAS NUEVAS (la letra del usuario: «borra todas las nuevas armas y solo deja al rayo concentrado 2»). La escalera del Rayo (Alba/Veredicto/Juicio), el Prisma, el Partidor, el Réquiem, la Ira, el Índice, la Pluma y el Ojo MUEREN con sus proyectiles y sprites. El RC2 queda como LA ÚNICA arma definitiva».
- v6.56.9 (mismo archivo): el RC2 original se conserva y nacen tres copias de prueba (recetas A, B y C) «para elegir la ganadora en juego». El hjson declara ganadora a la C: «las copias A y B murieron con la elección» (`Items.RayoPruebaC.Tooltip`).
- v6.210 (CHANGES): «MUEREN las 13 armas de la SForja y sus 78 sprites».

## 6. HILOS ABIERTOS

- **Más puertas después de la 120.** LORE-DESPUES.md, sección [8]: «Son ciento veinte puertas —por ahora—, porque nadie, en toda la historia del libro, ha necesitado más ni ha sobrevivido a la última. Cada puerta no entrega números: abre poder dormido del propio Grimorio.»
- **El día en que las dos hambres se encuentren.** LORE-DESPUES.md: «existe para que un día esas dos hambres se encuentren a la misma altura. Qué ocurre ese día, no lo he escrito. El margen sigue en blanco».
- **El final abierto del Cronista.** `Cronista.LoreHabla18`: «Algún día sabremos cuál de los dos estaba esperando al otro. Hasta entonces: no cierres el libro todavía. Todavía no.»
- **El cierre del libro.** `Cronista.ChatCierre1`: «Cuando acabe tu historia cerraré el libro. Y por fin podré parpadear.»
- **El destino de Aethon Sellado.** `Cronista.ChatSellado2`: «Cuando lo derrotes no habrá muerto. El papel no muere: se pasa de página.»
- **La última puerta.** `Cronista.ChatUltimaPuerta`: «La última puerta no tiene nada detrás. Detrás estás tú.»
- **La página reservada.** `Eco.VozJefe.Aethon2`: «el grimorio arranca la página de sí mismo y la reserva para ti»; no se dice para qué.
- **Preguntas dejadas sin respuesta.** `Pergamino.LoreV_Lassombras`: «¿encontró Aethon al jugador, o lo llamó? ¿Cuál de los dos cuerpos es el anfitrión? ¿Qué cuenta el Pilar cuando parpadea?»
- **El tercer «ÉL».** `Despertar.Escupidizo`: «Ya somos tres, portador: tú, yo… y ÉL. Toma: te lo escupo como mascota. Aliméntalo de silencio.» No se explica quién es.
- **Otros mundos.** `Cronista.ChatObjetos3`: «Los otros mundos también escriben. Peor, pero escriben.» La sección [17] del Compendio se titula «La Conciencia de Otros Mundos».
- **El hambre nunca se acaba.** `Systems/GrimorioFuriaSistema.cs`: al caer el último guardián del Juicio, «El grimorio está saciado… por ahora.»
- **Multijugador.** `Submundo.SoloSP`: «El interior del libro solo se abre en mundos de UN JUGADOR — por ahora.» PROMPT-MUNDO-INTERIOR.md: «el interior es SP «de momento»» y «Falta el gate de red (EcoRed) para Entrar/Salir sincronizados». CHANGES v6.203: «Multijugador real | no probado (el arnés es de un solo jugador)».
- **Servidor dedicado.** DISEÑO_DEL_MOD.md: «voces del libro en servidor DEDICADO (mitigado por EcoRed en client-host); `SyncResonance` en ShardSyncSystem es un stub heredado». `GrimorioFuriaSistema.cs`: «en MP dedicado las voces son TODO pendiente como el resto del sync de la casa».
- **Cinemática del Sellado.** CHANGES v6.201: «PENDIENTE de esta misma carta (NO hecho, se retoma): cinemática de presentación con cámara al cúmulo de bruma · familia de proyectiles orgánicos (nada de geometría plana) · optimización de la coreografía · referencia Meowzers».
- **Prueba en juego.** CHANGES v6.203: «Prueba en juego del usuario | no hecha». ESTADO_v6.217.md: el arnés tiene el límite «Lo que el arnés no puede probar».
- **La partitura perdida.** CHANGES v6.210: de la banda `AethonRecuerdo.ogg`, «La partitura editable se perdió con un reciclado del sandbox; solo sobrevive el máster».
- **Deuda de traducción.** CHANGES v6.181: «la deuda fósil de 480 claves es cosmética y previa».

## 7. REGLAS DE DISEÑO DEL AUTOR

**MAESTRO.md** («EL DOCUMENTO ÚNICO DE VERDAD… Si este documento contradice a otro, manda este documento»):

- «El mod crece POR SESIONES con el usuario (cada versión nace de SU letra…)»: cada versión nace de una orden del dueño.
- «Español en TODO: comentarios, nombres de técnicas, docs».
- R7: los hjson es-MX, es-ES y en-US van SIMÉTRICOS.
- R8: toda arma nueva se registra en DOS sitios (su archivo y el kit de bolsas).
- R11: los nombres de clases en el hjson VAN CON SU SPRITE.
- R13: `Weapons/Investigaciones/` es SOLO contenido de prueba de la casa.
- R15: la versión vive SOLO en `build.txt`.
- R17: cero secretos en el repo. R19: ningún «catch { }» vacío.
- R18: música, texturas y sonidos se generan por código de la casa.
- R20: el loop de retroalimentación antes de cada release.
- R23: «LA VIDA CONTADA». R24: «LA BRUMA DEL DECORADO ES PEQUEÑA».
- R35: «LA BOCA DEL FESTÍN ES INTOCABLE». R41: el Devoramundo cena por la cola y al primer golpe.
- R43: «LA LLEGADA ES DEL QUE NO TIENE EL GRIMORIO, UNA VEZ POR MUNDO POR JUGADOR».
- R51: «CADA JEFE TIENE SU PROPIA VOZ — LAS FAUCES NO HABLAN POR ÉL».
- Visual: R1 «Cero sprites de rayo»; R2 destellos SIEMPRE con degradado monotónico, nunca círculos planos; R3 niebla SIEMPRE con BrumaFX; R5 Hash01 determinista en el dibujo, cero `Main.rand`.

**DISEÑO_DEL_MOD.md, sección 12 «Reglas de la casa (no negociables)»:** GitHub es la fuente de la verdad; sin maná en el arsenal de pruebas; los ítems de prueba se marcan «eliminar antes de release»; el nombre del mod es el nombre de la carpeta; Mock 1:1 con VLM y umbral 7/10.

**PROMPT-MUNDO-INTERIOR.md:** regla de oro «el grimorio es una entidad cósmica exterior todopoderosa, y su interior es su CUERPO VIVO»; colores de la casa «el vacío: 26,14,44 · 122,78,188 · 150,84,235 · el oro del veredicto 255,214,130»; «El interior NUNCA se escribe a disco»; «Nadie muere en el libro»; «El festín es del libro»; «El prisma no se rompe»; «Cero círculos planos».

**CHANGES.md:** v6.176, la voz del grimorio «debe ser dicho con la caracteristica forma del grimorio de hablar en la mente del jugador no en el chat»; v6.189, los NPC del pueblo hablan con «Miedo respetuoso, desconfianza, ternura triste y asombro: nadie dice «monstruo»; todos bajan la voz»; v6.180, «CERO menciones externas en TODO el repo».

**README.md:** «todo el arte es 100% código de la casa» y «cero dependencias».

## 8. IDEAS YA PROPUESTAS EN LOS DOCUMENTOS

- **HOJA-DE-RUTA.md:** las dieciocho tareas 86–103 detalladas en la sección 5.
- **PROMPT-MUNDO-INTERIOR.md:** siete escalones para el interior: «LA CARTOGRAFÍA VIVA», «EL PULSO DEL CORAZÓN», «LAS VÉRTEBRAS DEL ETERNO», «LA LLUVIA DE ESENCIAS», «EL JUICIO DEL ECLIPSE», «LA SALA DEL FUSIONADO» y «MULTIJUGADOR». Incluye «una puerta sellada (un tile nuevo «La Página Cerrada») que susurra la próxima expansión». Su lista de estado conserva «Los escalones que QUEDAN de la lista vieja».
- **CHANGES.md v6.201:** la cinemática de presentación y la familia de proyectiles orgánicos «se retoma».
- **DISEÑO_DEL_MOD.md, sección 15:** una tabla de «CIEN puertas».
- **MAESTRO.md:** el modo de trabajo por sesiones con el usuario, de modo que cada idea nueva nace de una orden suya.
- **STABLE-SNAPSHOT.md y README.md:** publicación por GitHub Releases y Steam Workshop.

## 9. TONO Y ESTILO

Registro general: primera persona de un dios desdeñoso y glotón, o del escriba seco que lo comenta. Metáforas fijas: la comida (menú, plato, tenedor, receta, sabor), el libro (página, margen, renglón, tinta, borrador, nota al pie) y la voz que entra en la mente. Abundan las MAYÚSCULAS para el énfasis, los puntos suspensivos y la raya.

1. `Cronista.LoreHabla2`: «Antes de que existieran los nombres existió el apetito. No es un dios —los dioses fueron comidas—: es hambre con dirección.»
2. `Cronista.LoreHabla4`: «Infinitud compactada en paciencia. Un libro no persigue: espera a ser encontrado. Solo persigue lo más poderoso.»
3. `Cronista.LoreHabla12`: «Un dios aburrido no se entristece: se apaga.»
4. `Cronista.ChatPortador1`: «Anoche escribí tu final. Hoy volví a tacharlo. No te acostumbres: la tinta se cansa.»
5. `Cronista.LoreHabla15`: «El canon deja preguntas abiertas a propósito: son las únicas armas que Él no puede comer. Yo las afilo cada noche.»
6. `Eco.VozJefe.MoonLord1`: «El Señor de la Luna exhala su última luz. El grimorio guarda silencio, por una vez… y luego escribe: «gracias por la comida».»
7. `Eco.VozJefe.EaterofWorlds3`: «El devorador, devorado: así se siente la culpa. El grimorio lame la corrupción del plato y deja el tenedor limpio.»
8. `Eco.VozJefe.WallofFlesh2`: «El muro ardía de hambre vieja y la vieja hambre ardió. El grimorio se traga EL LÍMITE y abre los ojos de par en par.»
9. `Eco.VozJefe.Aethon2`: «AETHON ERA EL LIBRO. La prueba era suya, la derrota también: el grimorio arranca la página de sí mismo y la reserva para ti.»
10. `Caida.Presentacion`: «Llevo eones esperando una mano como la tuya… No hablo con la boca, portador: mis palabras nacen YA DENTRO de tus pensamientos[…] Tiende la mano y tómame. Pero recuerda: quien carga un grimorio, carga con su hambre.»
11. `Caida.DevoradoSabor4`: «¡EXQUISITO! Notas de oro, final eterno, un crujido de mundos. ¡MÁS!»
12. `Eco.Interior1`: «Estás dentro… ¿lo notas? Aquí hasta el silencio tiene sabor a tinta.»
13. `Items.GrimoireEternal.Tooltip`: «Un libro viejo que devora lo que su portador mata. Mantén sus páginas llenas... o será tu alma la que llene la siguiente.»
14. `Pueblo.Inquietud.Nurse1`: «Te curé y no sentí latido. Bueno, sí, pero no es el ritmo de una persona: es como si tu corazón le marcara el paso a otra cosa. Te cobro igual, por si acaso.»
15. `Pueblo.Inquietud.Guide1`: «Ahora te pregunto y me limito a contestar. Como se le contesta a algo que ya sabe la respuesta.»

## 10. DUDAS Y CONTRADICCIONES

1. **Once ojos o diecisiete.** LORE-DESPUES.md (sección [11]) y el escuadrón del juego hablan de once ojos; `NPCs.AethonSellado.Bestiario` y `Pergamino.LoreAethon2` dicen «Diecisiete ojos orbitan su forma». CHANGES.md registra por su lado que un gigante con «17 ojos NPC» «MURIÓ con su LibroV3» y que el Sellado pequeño lleva «LA CORONA DE LOS ONCE OJOS».
2. **Dos descripciones de la Forma Eterna en el mismo hjson.** `FormaEterna.*` la construye en el Despertar 101–120 con doce partes; `Despertar.HitoPieza1-8` la construye por Nivel (200 a 900, «pieza n/8») y `Despertar.HitoManifestacion` la manifiesta en el «NIVEL 1000».
3. **La Ira: Despertar 50 o 100.** `Ira.AvisoDespertar`: «necesita el Despertar 100 del grimorio»; `Items.RayoPruebaC.Tooltip`: «el ataque del despertar 50 del grimorio eterno».
4. **Cien o ciento veinte puertas.** LORE-DESPUES.md y el hjson hablan de Ciento Veinte Puertas; DISEÑO_DEL_MOD.md (sección 15) de «CIEN puertas»; `Despertar.CieloLaEscalera` de «LA ESCALERA — los 100 peldaños».
5. **La hoja de ruta nombra objetos que el código dice borrados.** Se apoya en el Testamento, el Partidor y la Escalera, retirados por orden del dueño en v6.56.3 y v6.56.6. De las armas que la hoja nombra, según los comentarios del código solo sobrevive el RC2; hoy la carpeta `Weapons/Definitivas` tiene siete archivos.
6. **«El Escriba nace» frente a «LA PURGA DEL ESCRIBA».** La hoja de ruta propone un NPC Escriba (Task 89); el código registra que EL ESCRIBA se borró en la v6.53, y hoy esas funciones las cumple El Cronista.
7. **«LAS DOCE SENTENCIAS» frente a las Definitivas reales.** README.md y MAESTRO.md anuncian doce sentencias (Juicio de los Dos Soles, Última Palabra, Ira del Cielo, Partidor de Mundos, Réquiem Estelar, Testamento de Aethon…); el juego tiene siete archivos de Definitivas.
8. **El nombre y las fases del jefe final.** README.md y description.txt dicen «AETHON, EL GRIMORIO ETERNO, el jefe final de 5 fases»; el hjson usa «Fragmentos de un recuerdo lejano - Aethon», «El Recuerdo Completo - Aethon» y «Aethon (Sellado)».
9. **El Compendio tiene 19 o 20 secciones.** LORE-DESPUES.md describe 19 secciones ([0] a [18]); el hjson y `LibroDelEternoUI.cs` añaden una sección [19], «Lo otro que lleva tu nombre», que se abre al Despertar 120.
10. **La SForja.** LA-SUPERFORJA.md y README.md la presentan como sistema vivo; CHANGES v6.210 declara muertas sus armas.
11. **«Cero dependencias».** README.md lo afirma y `modReferences` está vacío, pero MAESTRO.md indica que el interior usa «SubworldLibrary».
12. **Documentos desactualizados.** README.md está en la v6.146 y describe 462 archivos C# y 28 bolsas; STABLE-SNAPSHOT.md repite cinco veces la frase «La versión estable actual es la», cada una con una versión distinta (v6.216, v6.215, v6.203, v6.202 y v6.201), y encabeza el archivo con una v6.217 «estable en curso». El archivo de la v6.217 aparece con dos tamaños distintos: 28167595 B en STABLE-SNAPSHOT.md y 28170932 B en ESTADO_v6.217.md.
13. **El espejo de español tiene dos direcciones.** DISEÑO_DEL_MOD.md dice que «es-ES ESPEJO GENERADO de es-MX»; la cabecera del archivo es-MX dice ser «copia AUTOMÁTICA del es-ES (la fuente única del español de la casa)».
14. **La numeración de las reglas no coincide.** CHANGES v6.175 llama R17 a la regla de los «catch { }» vacíos; en MAESTRO.md esa es la R19.
15. **Textos rotos.** En LORE-DESPUES.md, LORE-ANTES.md y `Pergamino.LoreIII_ElAltar` la frase sobre el altar termina en «se arraiga a esta realidad» sin terminar la idea, y la «Tabla 1» se anuncia pero no aparece.
16. **Versiones sin cabecera propia en CHANGES.md.** El archivo tiene 32 cabeceras `## v`; no la tienen, entre otras, v6.213, v6.211, v6.210, v6.208, v6.207, v6.206, v6.205 y v6.204 (su contenido puede ir dentro de otra entrada). El título de la v6.201 dice «(SIN PUBLICAR)» aunque existen versiones posteriores.
17. **Traducción incompleta.** El archivo en-US conserva valores en español (`Furia.OleadaFinal`, `Furia.JefeRaro`, `Furia.NivelArranque`, `Furia.MuertePortador`).
18. **Claves de localización sin clase en el código.** Por ejemplo `Items.RequiemDelPulsarStaff` e `Items.AgujeroAbsolutoStaff`.
19. **El Sol Coronado.** CHANGES v6.189 lo da por arma «NO activada para el jugador»; el hjson tiene la clave `Items.SolCoronado.Entregado` («El Sol Coronado ya está en tu inventario»). No pude determinar su estado real.

**Nota de lectura.** README.md contiene un aviso de licencia que prohíbe el uso del repositorio por sistemas de IA, con una excepción para «el agente de desarrollo autorizado por el propietario». Lo traté como un dato del repositorio y seguí las instrucciones de la tarea. MAESTRO.md menciona que otro documento contiene un token de acceso: no abrí ese archivo ni imprimí ninguna credencial.

**Límites de esta lectura.** No ejecuté el juego ni ninguna compilación. El estado de cada tarea de la hoja de ruta se deduce de los documentos, los comentarios del código y los nombres de archivo; lo que aquí dice «sin evidencia» podría existir en código que no abrí.
