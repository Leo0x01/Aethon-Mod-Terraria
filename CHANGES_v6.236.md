# v6.236 — LOS CAMBIOS

La carta trajo tres peticiones sobre el ataque definitivo de Aethon Sellado y el mundo interior: una **sala cerrada de verdad** para la pelea (aprendiendo de cómo lo hacen los mods conocidos), una **estela con las texturas de la Ira de un Ser Exterior** sobre el fondo de universo, y **como máximo once sombras de la página** en el fondo del mundo interior. Todo está implementado, compilado con 0 errores y 0 avisos, y medido por el arnés sobre el binario que se entrega.

## 1. La sala del universo

### Qué estaba mal

- **Los muros no cerraban el rectángulo.** Cada muro nacía 1200 px antes de su esquina y corría 4800 px: sobrepasaba su lado y se cruzaba con el vecino.
- **Eran bandas, no muros**: el perfil de la propia estela con un grosor de 0,05 (192 px de semiancho, cuatro veces y media el de ahora), sin núcleo.
- **Vivían en el borde de la pantalla**, porque la sala medía la mitad exacta de lo visible.
- **Fuera no se notaba nada**: el mundo se veía igual a los dos lados del muro.
- **La ley alcanzaba a todos los jugadores del mundo**: quien había muerto dentro y reaparecía en su cama quedaba clavado al borde de la sala; y el que quedaba fuera entraba de un salto, teletransportado al borde.

### Lo que hay ahora

- **La sala mide el 84 % de la mitad visible de la pantalla** (con el zoom del juego), nunca menos de 820 × 460 px ni más de 1000 × 560 px. En 1920 × 1080 los muros quedan a 140 px del borde lateral y a 80 px del superior; antes estaban pegados al borde.
- **Cuatro muros finos, nacidos cada uno en su esquina** y corridos enteros hasta la opuesta, con su corona rúnica en la esquina de nacimiento. Semiancho de 42 px (bruma dorada hasta 178 px, núcleo de 13), con la ventana del universo — espacio y estrellas con paralaje — debajo de la luz.
- **El velo**: fuera del rectángulo, el mundo se cubre con un degradado de la tinta oscura de la casa (hasta un 62 %), que nace en el eje de cada muro y se funde al entrar y al salir. La sala se lee como un espacio cerrado.
- **La ley de la sala**, para cada jugador en su propia máquina:
  - **alcance de 2600 px**: solo vive preso quien está cerca del ancla (la esquina más lejana de la sala está a 940 px);
  - **quien quedó fuera entra arrastrado**, no teletransportado: el 20 % de lo que le sobra cada tick, entre 8 y 64 px (700 px fuera del muro: 17 ticks);
  - **el muro es de verdad**: pegado a él el jugador no avanza, la velocidad que lo llevaba contra el muro muere ahí, y al primer roce saltan cinco chispas doradas con un temblor pequeño;
  - **el muro no hiere dentro de la sala**: su silueta de golpe llega a 66 px de su eje y el jugador pegado queda con el centro a 74 px. Solo puede herir a quien cruza desde fuera mientras la sala lo arrastra;
  - **la vena de los muros arde** (de 0,70 a 0,95 de alfa) mientras haya alguien fuera.

## 2. El estudio: cómo encierran al jugador los mods conocidos

Se leyeron las fuentes públicas de cuatro mods, solo para aprender. **Ninguna línea de su código ni ninguno de sus nombres entra en el mod**: las técnicas se reescribieron desde cero con el estilo de la casa.

| Mod (licencia) | Archivo leído | La técnica |
| --- | --- | --- |
| Calamity Overhaul (MIT) | [`EmpressArena.cs`](https://github.com/hocha113/CalamityOverhaul/blob/main/Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/EmpressArena.cs) | Frontera **blanda**: el servidor calcula el centro y el radio; en la máquina del jugador, quien está fuera recibe un tirón hacia dentro proporcional a lo que se ha salido; el anillo brilla más cuantos más jugadores hay fuera. |
| TheSanity (GPL) | [`PlutoArenaBorder.cs`](https://github.com/EmeraldXD-official/TheSanity/blob/main/GlobalNPC/Bosses/Pluto/PlutoProjectile/PlutoArenaBorder.cs) · [`ArenaBombDash.cs`](https://github.com/EmeraldXD-official/TheSanity/blob/main/GlobalNPC/Bosses/Pluto/PlutoPattern/ArenaBombDash.cs) | Borde **animado a segmentos**, tirón de arranque al nacer la arena y confinación suave tick a tick. |
| The Stars Above (AGPL-3.0) | [`VagrantWalls.cs`](https://github.com/ThePaperLuigi/The-Stars-Above/blob/main/NPCs/Vagrant/VagrantWalls.cs) | Muros de **escenario** (NPCs que no hieren) con una baldosa sólida e invisible detrás; teletransporte del jugador a la arena. |
| tsorcRevamp | [`DarkCloud.cs`](https://github.com/timhjersted/tsorcRevamp/blob/1.4.4-tracked/NPCs/Bosses/SuperHardMode/DarkCloud.cs) | Teletransporte a la arena, baldosas de verdad y **solo alcanza a los jugadores cercanos**. |

| Lección | De dónde | Cómo vive en Aethon |
| --- | --- | --- |
| La arena tiene alcance | tsorcRevamp | Solo vive preso quien está a menos de 2600 px del ancla. |
| Quien queda fuera entra arrastrado | Calamity Overhaul, TheSanity | El tirón de la ley de la sala. |
| El muro es de verdad | Los cuatro | Pegado a la pared no se avanza y la velocidad de fuga muere. |
| El muro sabe si alguien anda fuera | Calamity Overhaul | La vena de los muros arde mientras alguien esté fuera. |
| Lo de fuera se distingue de lo de dentro | Los cuatro | El velo sobre el mundo exterior. |

Lo que **no** se copió: la baldosa sólida y el teletransporte (dejarían huecos en el terreno del jugador y lo moverían de un salto); el cerco de Aethon sigue siendo un haz de la casa, y sigue siendo hostil.

## 3. La estela con las texturas de la Ira de un Ser Exterior

La carta: «el ataque de barrido … se ve plano, que tenga las texturas del ataque ira de un ser exterior, pero con el fondo de universo como está ahora». La estela de la v6.235 era una banda de bruma con un resplandor y un alma sobre la ventana del universo: **no tenía cuerpo de plasma, ni núcleo, ni perlin**. Ahora hereda todas las capas de la Ira y solo cambia el color:

| Capa | Estela de la v6.235 | Estela de la v6.236 |
| --- | --- | --- |
| Bruma | ×3,2 | ×3,6 |
| Resplandor | ×1,7 | ×2,5 |
| Segundo resplandor | no | ×1,9 |
| Cuerpo de plasma con el shader de la casa | no | sí, en ámbar |
| Alma | ×1,0 | ×0,96 |
| Núcleo | no | ×0,28 |
| Perlin (el ruido que recorre el cuerpo) | no | ×1,0 |
| Soles de carga (los destellos que anuncian el encendido) | no | sí |
| Polvo de la Ira, temblor sostenido y golpe de encendido | sí (2,4 y 5) | sí (2,4 y 5) |
| Fondo del universo (espacio y estrellas con paralaje) | sí | sí |

El **shader `HazConcentrado` no se tocó**: la estela le manda su propio color de vértice (ámbar) y el resultado es un cuerpo ámbar con venas naranjas sobre el fondo del universo. Los **muros no llevan plasma** a propósito: quedan más sobrios y la estela sigue siendo lo más brillante de la sala.

## 4. Las sombras del telón del mundo interior

La carta: «debes eliminar casi todas las sombras de la página que están en el fondo del mundo interior en el mapa, solo deja un máximo de 11».

- La población **nunca pasa de 11**: nace con una sombra en el nivel 0 del despertar y llega a las 11 en el nivel 120 (antes llegaba a 30).
- **Lo que hay en pantalla es la población entera.** Antes cada capa repetía su población en cada período del ancho de la pantalla: calculado con aquellos bucles, en una pantalla de 1920 px se dibujaban unas 50 sombras ya desde la sexta de población, unas 84 con veinte y unas 126 con las treinta del despertar completo (cifras estimadas con los bucles de la v6.235, no medidas en pantalla).
- El reparto por capas respeta la jerarquía de la casa (primero la manada del fondo, después la media, al final los titanes): de 1 → 1·0·0 a 11 → 6·3·2.
- El brillo húmedo de las sombras cercanas sigue ahora a su sombra.

## 5. Lo que midió el arnés

Sobre el binario que se entrega (md5 `d62b8534beada9935a3c92b9a8d7b4da`, compilado con 0 errores y 0 avisos):

| Banco | Comprobaciones | Resultado |
| --- | --- | --- |
| `definitivo234` (el ataque cinematográfico, con la sala nueva) | 49 | BIEN 49 · MAL 0 |
| `figuras233` (las figuras del Arsenal y el linaje del muñeco) | 44 | BIEN 44 · MAL 0 |
| `recuerdo222` (los seis haces nuevos del jefe Aethon Recuerdo) | 23 | BIEN 23 · MAL 0 |
| `densidad` (las letras por ataque y el haz del dios) | 19 | BIEN 19 · MAL 0 |
| `guardado` (lo guardado vuelve íntegro) | 17 | BIEN 17 · MAL 0 |
| `red` (lo escrito es lo leído) | 11 | BIEN 11 · MAL 0 |
| `vacio` (el banco sin mundo, de la v6.217) | 5 | BIEN 5 · MAL 0 |
| `vidadios` (el incremento del grimorio en la vida del dios) | 3 | BIEN 3 · MAL 0 |

Sin ninguna excepción ajena a la sonda en el servidor. Auditorías: texturas 0 fallos · paridad de localización 0 fallos.

Los valores del definitivo sobre este binario: el cruce del 66 % deja 900 ticks sin nacer nada; el del 33 % arranca el ataque solo 181 ticks después de bajar la vida; las once fases duran 90·60·150·370·190·295·150·45·210·119·150 (el aturdido entrega su último tick a la vuelta a la coreografía normal); los cuatro muros nacen en sus esquinas y viven cuatro hasta el estallido; quien quedó 700 px fuera del muro entra arrastrado en 17 llamadas de la ley; la vena de los muros pasa a 0,95 tras el tirón y vuelve a 0,70; a 3000 px del muro la ley no toca al jugador; en el servidor la sala mide 820 × 460; el jugador pegado al muro no es tocado por ningún muro en su sitio de reposo, del reloj 30 al 150 de la fase del cubo; la atracción de las sombras arrastra al muñeco 89 ticks con 7 sombras vivas y lo deja, en esta corrida, a 46 px del punto bajo el dios; la lluvia hace 396 runas con 75 a la vez; los barridos son dos vueltas largas y dos cortas; la Ira final vive 171 ticks sin herir; el jugador queda en 1 de vida; y pasado el enfriamiento no nace un segundo (usos 1).

El documento técnico del ataque, con la sala, el estudio, la línea de tiempo y qué mirar en el juego, es `ATAQUE-DEFINITIVO-v6.236.md`.
