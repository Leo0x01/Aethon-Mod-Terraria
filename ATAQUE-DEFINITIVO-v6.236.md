# EL ATAQUE DEFINITIVO DE AETHON SELLADO — LA SALA DEL UNIVERSO (v6.236)

Documento técnico de la casa. Describe el ataque tal como está en el código de la versión 6.236, qué cambió respecto a la v6.235 (la sala que encierra al jugador, la estela y las sombras del telón), de dónde salieron las técnicas, y qué midió el arnés sobre el binario que se entrega.

## 1. Qué es

La Ira de un Ser Exterior del dios es un **ataque definitivo de once fases** que dura **1830 ticks (30,5 segundos)** y lleva dentro las tres geometrías del sello: el cubo, el dodecaedro y el icosaedro. Todo vive en `AethonSelladoDefinitivo.cs` (la lógica) y `AethonSelladoDefinitivoDibujo.cs` (el dibujo).

Sale **solo en la fase 3**: al cruzar el 33 % de la vida, tras el rugido. Como máximo hay **uno por pelea**. El cruce del 66 % no sentencia nada.

La v6.236 no toca la coreografía: las once fases, sus ticks y su orden son los de la v6.235. Cambia **dónde ocurre** (una sala cerrada con ley propia, la sección 6), **cómo luce la estela** (la sección 4) y **cuántas sombras de la página llenan el fondo del mundo interior** (la sección 9).

## 2. La atracción: las sombras de la página

La fase que abre el ataque (150 t):

| Tick de la fase | Lo que pasa |
| --- | --- |
| 0 | La corona de sombras de la página **asoma en espiral** hacia el jugador; suena el latigazo doble. |
| 0 – 59 | Las sombras bajan hacia la presa mientras el dios flota hacia su ancla. |
| 60 | **La abrazan** y empieza el arrastre. |
| 60 – 149 | Las sombras **arrastran** al jugador hasta el punto debajo del dios y ahí lo sujetan. |
| 149 | Las sombras **se pliegan** y empieza la preparación del definitivo. |

El punto de destino es `MetaDeLaAtraccion`: el ancla del definitivo más 210 px hacia abajo, donde luego convergen los rayos de los once ojos y nace el cubo. El arrastre lo firma `JugadorPresoDelDefinitivo` en `PreUpdateMovement`: tira de la posición a hasta 24 px por tick y le roba la velocidad de fuga.

## 3. La línea de tiempo

Cada fase dura exactamente su constante: el reloj de cada fase va de 0 a duración − 1.

| Fase | Ticks del ataque | Duración | Segundos | Lo que pasa |
| --- | --- | --- | --- | --- |
| Atracción | 0 – 149 | 150 t | 2,500 | Las sombras asoman, abrazan y arrastran al jugador hasta debajo del dios. |
| Preparación | 150 – 239 | 90 t | 1,500 | El dios se termina de colocar en el centro; la cámara queda fija en él. |
| Cerco | 240 – 299 | 60 t | 1,000 | Nacen los cuatro muros de la sala, cada uno en su esquina; cae el velo fuera de la sala; el jugador queda preso del rectángulo. |
| Ojos | 300 – 449 | 150 t | 2,500 | Los once ojos miran abajo y disparan sus rayos (nacen en el tick 30 de la fase y mueren en el 110); el cubo se ensambla bajo el dios desde el tick 60. |
| Cubo | 450 – 819 | 370 t | 6,167 | El cubo crece, brilla, vuelta larga y barrido corto, implosión. |
| Dodecaedro | 820 – 1009 | 190 t | 3,167 | Nace, brilla, solo el barrido corto, implosión. |
| Icosaedro | 1010 – 1304 | 295 t | 4,917 | Nace, brilla, la vuelta larga, implosión violenta. |
| Explosión | 1305 – 1454 | 150 t | 2,500 | Cuatro haces girando; en el tick 90 de la fase estalla todo. |
| Cámara | 1455 – 1499 | 45 t | 0,750 | La cámara vuelve a la normalidad. |
| Grimorio | 1500 – 1709 | 210 t | 3,500 | El grimorio persigue, aprisiona y lanza la Ira que deja en 1 de vida. |
| Aturdido | 1710 – 1829 | 120 t | 2,000 | El dios deja de ser de hierro y queda aturdido. |

La sala vive desde el tick 240 hasta el estallido: 60 + 150 + 855 + 90 = **1155 t**.

## 4. La línea de cada figura y la estela

Las figuras comparten el esquema: nacer (40 t), brillar (30 t), el o los barridos y la implosión (45 t al final).

| Figura | Vida | Vuelta larga (360° horarios, 150 t) | Barrido corto (90° al revés, 45 t) | Implosión (empieza en el tick…) |
| --- | --- | --- | --- | --- |
| Cubo | 370 t | Sí, enciende en el 90 | Sí, enciende en el 270 | 325 |
| Dodecaedro | 190 t | No | Sí, enciende en el 90 | 145 |
| Icosaedro | 295 t | Sí, enciende en el 90 | No | 250 |

Cada barrido **nace 40 ticks antes** de lo que nacía y **carga 60 ticks** con la animación de la Ira (la línea del radar, el temblor que crece, la campanilla cada 36 ticks y la puntería siguiendo a la presa), y enciende en el mismo momento de siempre. Eso es de la v6.235 y no cambia.

**Lo que cambia es cómo luce encendida.** La carta: «el ataque de barrido … se ve plano, que tenga las texturas del ataque ira de un ser exterior, pero con el fondo de universo como está ahora». La estela de la v6.235 era una banda de bruma con un resplandor y un alma sobre la ventana del universo: no tenía cuerpo de plasma, ni núcleo, ni perlin. Ahora hereda **todas las capas de la Ira de un Ser Exterior** y solo cambia el color:

| Capa | Estela de la v6.235 | Estela de la v6.236 |
| --- | --- | --- |
| Bruma (la sombra luminosa) | ×3,2 | ×3,6 |
| Resplandor | ×1,7 | ×2,5 |
| Segundo resplandor | no | ×1,9 |
| Cuerpo de plasma con el shader de la casa | no | sí, en ámbar |
| Alma | ×1,0 | ×0,96 |
| Núcleo | no | ×0,28 |
| Perlin (el ruido que recorre el cuerpo) | no | ×1,0 |
| Soles de carga (los destellos que anuncian el encendido) | no | sí |
| Polvo de la Ira, temblor sostenido y golpe de encendido | sí (2,4 y 5) | sí (2,4 y 5) |
| Fondo del universo (espacio y estrellas con paralaje) | sí | sí |

El fondo sigue siendo la ventana del universo de las caras de las figuras, pintada por `Efectos.Conducto.CapaUniverso`. Encima va el cuerpo de plasma del shader `HazConcentrado` — **el mismo shader, sin tocar**. El shader tiñe el cuerpo con el color que recibe en cada vértice, así que la estela le manda el suyo (`PerfilDeHaz.Plasma = (255, 240, 60)`), y el resultado es un cuerpo ámbar con venas naranjas, en vez del violeta de la Ira. Calculado con las fórmulas del propio shader: el cuerpo sale en `(0,42, 0,28, 0,17)` y las venas en `(1,00, 0,38, 0,22)`.

## 5. Cuándo sale: la fase 3

Hay una sola entrada: al cruzar el 33 % de la vida, el motor del dios anuncia la fase 3 con el rugido (180 t) y, al terminarlo, firma la sentencia del umbral: el definitivo nace y corre su primera fase en ese mismo tick. El arnés lo midió: nace **181 ticks** después de bajar la vida al 33 %.

El máximo es **uno por pelea** (`MAXIMO_DE_DEFINITIVOS = 1`). El banco esperó pasado el enfriamiento de 1500 ticks y comprobó que no nace un segundo.

## 6. La sala del universo

La carta: «la versión actual deja mucho que desear y los muros no se ven bien».

### 6.1. Qué estaba mal en la v6.235

- **Los muros no cerraban el rectángulo.** Cada muro nacía 1200 px ANTES de su esquina y corría 4800 px: sobrepasaba su lado y se cruzaba con el vecino.
- **Eran bandas, no muros.** Partían del perfil de la propia estela con un grosor de `0,05` (192 px de semiancho: cuatro veces y media el de ahora), sin núcleo ni plasma: cuatro franjas planas.
- **Vivían en el borde de la pantalla.** La sala medía la mitad exacta de la pantalla: los muros quedaban pegados al borde y se cortaban.
- **Fuera no se notaba nada.** El mundo se veía igual de claro a los dos lados.
- **La ley no tenía alcance.** La regla del jugador agarraba a TODOS los jugadores del mundo: quien había muerto dentro y reaparecía en su cama era clavado al borde de la sala.
- **El que quedaba fuera entraba de un salto.** La regla lo teleportaba al borde en un tick.

### 6.2. El estudio: cómo encierran al jugador los mods conocidos

La carta pidió investigar sus técnicas y su código. Se leyeron las fuentes públicas de cuatro mods (solo lectura, para aprender; en el mod no entra ni una línea ni un nombre de ellos):

| Mod (licencia) | Archivo leído | Técnica |
| --- | --- | --- |
| Calamity Overhaul (MIT) | [`EmpressArena.cs`](https://github.com/hocha113/CalamityOverhaul/blob/main/Content/NPCs/BrutalNPCs/BrutalEmpressOfLight/Core/EmpressArena.cs) | Frontera **blanda**: el servidor calcula el centro y el radio; en la máquina del jugador, quien está fuera recibe un tirón hacia dentro proporcional a lo que se ha salido, y el anillo brilla más cuantos más jugadores hay fuera. |
| TheSanity (GPL) | [`PlutoArenaBorder.cs`](https://github.com/EmeraldXD-official/TheSanity/blob/main/GlobalNPC/Bosses/Pluto/PlutoProjectile/PlutoArenaBorder.cs) y [`ArenaBombDash.cs`](https://github.com/EmeraldXD-official/TheSanity/blob/main/GlobalNPC/Bosses/Pluto/PlutoPattern/ArenaBombDash.cs) | Borde **animado a segmentos**, un tirón de arranque al nacer la arena y una confinación suave tick a tick. |
| The Stars Above (AGPL-3.0) | [`VagrantWalls.cs`](https://github.com/ThePaperLuigi/The-Stars-Above/blob/main/NPCs/Vagrant/VagrantWalls.cs) | Muros de **escenario** (NPCs que no hieren) con una baldosa sólida e invisible detrás, y teletransporte del jugador a la arena. |
| tsorcRevamp | [`DarkCloud.cs`](https://github.com/timhjersted/tsorcRevamp/blob/1.4.4-tracked/NPCs/Bosses/SuperHardMode/DarkCloud.cs) | Teletransporte a la arena, baldosas de verdad, y **solo alcanza a los jugadores cercanos**. |

Lo que se aprovechó, **reescribiéndolo desde cero con el estilo de la casa**:

| Lección | De dónde | Cómo vive en Aethon |
| --- | --- | --- |
| La arena tiene alcance | tsorcRevamp | Solo vive preso quien está a menos de 2600 px del ancla. |
| Quien queda fuera entra arrastrado, no de un salto | Calamity Overhaul, TheSanity | El tirón de la ley de la sala (sección 6.6). |
| El muro es de verdad | Los cuatro | Pegado a la pared el jugador no avanza y su velocidad de fuga muere. |
| El muro sabe si alguien anda fuera | Calamity Overhaul | La vena de los muros arde mientras alguien está fuera. |
| Lo de fuera se distingue de lo de dentro | Los cuatro (su anillo o su borde) | El velo que oscurece el mundo fuera de la sala. |

### 6.3. La sala

La sala es un rectángulo centrado en el ancla del definitivo (donde la cámara queda fija). Sus semilados se calculan al nacer el ataque (`AethonSellado.MedidasDelCerco`):

- en el **servidor dedicado** no hay pantalla: mide **820 × 460 px**;
- en una pantalla mide el **84 % de la mitad visible**, con el zoom del juego, y nunca baja de 820 × 460 ni sube de 1000 × 560.

| Pantalla (zoom 100 %) | Semilados de la sala | Los muros quedan a… |
| --- | --- | --- |
| 1920 × 1080 | 820 × 460 px | 140 px del borde lateral y 80 px del superior |
| 2560 × 1440 | 1000 × 560 px | 280 px del borde lateral y 160 px del superior |
| 3840 × 2160 | 1000 × 560 px | 920 px del borde lateral y 520 px del superior |

Hasta la v6.235 la sala era la mitad exacta de la pantalla (acotada a 820–1180 por 460–660): en 1080p los muros estaban pegados al borde de la pantalla.

### 6.4. Los muros

Son cuatro haces hostiles de la librería con la conducta del cerco del universo (`ConductaCercoDelUniverso`) y un perfil propio, `PerfilDeHaz.MuroDelUniverso()`:

- **cada muro nace en una esquina** y corre entero hasta la opuesta (el de arriba nace en la esquina superior izquierda y va hacia la derecha, y así dando la vuelta). En la esquina de nacimiento queda su **corona rúnica**: el sello de la esquina. Su largo lo rehace cada tick la conducta con los semilados del dios, más 43 px de solape en cada punta: en el servidor, **1726 px** los de arriba y abajo y **1006 px** los de los lados;
- **delgado**: semiancho de 42 px (45 px cuando respira), con bruma dorada hasta 178 px, un resplandor de 110 px, un segundo de 76, el alma de 42 y un núcleo de 13;
- **cerrado**: sin puntas, sin aguja y sin cola (el perfil `SinPuntas`), para que no se afine en las esquinas ni se deshaga en la punta;
- **con la ventana del universo** (espacio y estrellas) debajo de la luz, como la estela, pero **sin plasma ni perlin**: los muros quedan así más sobrios y la estela sigue siendo lo más brillante de la sala;
- **hiere de verdad** (`DañoDivino(0,6)`), pero su silueta solo llega a 66 px de su eje (45 px de muro en el pulso más el radio del jugador), y el jugador pegado a la pared queda con el centro a 74 px: **dentro de la sala ningún muro lo toca**. Solo puede herir a quien quedó fuera y cruza el muro mientras la sala lo arrastra hacia dentro;
- **arda si alguien anda fuera**: la vena del muro (su núcleo) pasa de una alfa de 0,70 a 0,95 mientras dure, y vuelve a su calma dos ticks después.

### 6.5. El velo

`SalaDelUniverso` (un `ModSystem` nuevo) pinta, mientras vive la sala, **un velo sobre todo lo que queda fuera del rectángulo**: el fondo y el terreno se cubren con la tinta más oscura de la casa `(12, 6, 22)`. El velo nace en el eje del muro y llega a su tinte pleno 240 px más allá, en doce escalones; oscurece hasta un 62 % y se funde: al nacer la sala cubre cada tick un décimo de lo que le falta (más de la mitad en unos siete ticks), y al apagarse se retira al 4 % por tick, despacio. Sigue a los muros píxel a píxel con el zoom y el temblor de la cámara.

Se pinta en `PostDrawTiles` (sobre las baldosas, debajo de las entidades) con el contrato de lote de la casa: el gancho llega con el lote de vanilla cerrado, el sistema abre el suyo y **sale siempre cerrado**. Solo existe en el cliente: en el servidor no se dibuja nada.

### 6.6. La ley de la sala

Vive en `Players/JugadorPresoDelDefinitivo.cs`, en `PreUpdateMovement` (mover a un jugador es cosa de su propia máquina). Mientras vive la sala:

1. **Alcance.** Solo se aplica a los jugadores a menos de **2600 px** del ancla.
2. **El tirón.** Si el jugador quedó FUERA del rectángulo, entra arrastrado: cada tick recorre el 20 % de lo que le sobra, con un mínimo de 8 px y un techo de 64 px por tick, hacia el punto interior más cercano, y pierde la mitad de su velocidad de fuga.
3. **El muro.** Dentro, el centro del jugador no pasa de 72 px por dentro del muro (el respiro). Al llegar, la velocidad que lo llevaba contra el muro muere, un empujoncito de 2 px lo separa, y el primer roce suelta cinco chispas doradas y un temblor pequeño, en la pantalla de ese jugador solamente.

Medido con la regla sola (una simulación de la ley, tick a tick):

| Distancia al muro al quedar fuera | Ticks en entrar | Dónde queda |
| --- | --- | --- |
| 80 px | 6 | pegado al muro, por dentro |
| 200 px | 10 | ídem |
| 400 px | 13 | ídem |
| 700 px | 17 | ídem |
| 1200 px | 25 | ídem |
| 2000 px | 38 | ídem |

Del ancla a la esquina más lejana hay 940 px en la sala del servidor; el alcance de 2600 px deja 1660 px de margen para agarrar a quien esté justo fuera.

## 7. El final: grimorio, 1 de vida y aturdido

En la fase del grimorio (210 t) el libro persigue al jugador. En el tick 60 las sombras de la página lo abrazan; en el 75 nace la Ira final, carga 45 t y se enciende en el 120, dejando al jugador **en 1 de vida**. La Ira final se dibuja como la Ira del dios pero no puede herir. El grimorio lo suelta en el 170 y se pliega en el 180.

Después vienen los 120 t de aturdido: el dios vuelve a recibir daño y devuelve su daño de contacto (en red, los clientes lo guardan al empezar y lo devuelven al acabar).

## 8. En red

La fase, el reloj, los usos, el ancla y **los semilados de la sala** (`_mDefCerco`) viajan en `SendExtraAI` del dios. La sala mide lo mismo en todas las máquinas de una partida: el servidor la calcula y los clientes la reciben. La ley de la sala corre en la máquina de cada jugador sobre su propio jugador; el velo y el temblor de las chispas son solo del cliente.

## 9. Las sombras del telón del mundo interior

La carta: «debes eliminar casi todas las sombras de la página que están en el fondo del mundo interior en el mapa, solo deja un máximo de 11».

El fondo del mundo interior (`CieloInteriorEterno`) dibuja sombras de la página en tres capas: lejos (la manada del fondo), medio y cerca (los titanes). Hasta la v6.235 la población crecía con el despertar del grimorio **hasta 30** y, además, **cada capa repetía su población entera en cada período del ancho de la pantalla** (períodos de 900, 760 y 640 px): calculado con aquellos bucles en una pantalla de 1920 px, se dibujaban unas 50 sombras ya desde la sexta de población, unas 84 con veinte y unas 126 con las treinta del despertar completo.

Ahora:

- **la población nunca pasa de 11** (`MAXIMO_DE_SOMBRAS = 11`): nace con una sombra en el nivel 0 del despertar y llega a las 11 en el nivel 120;
- **lo que hay en pantalla es la población entera**: ya no hay períodos ni repeticiones; cada sombra tiene su sitio en el ancho de la pantalla y una deriva suave de 26 px;
- el reparto por capas respeta la jerarquía de la casa (primero la manada del fondo, después la media, al final los titanes):

| Población | Lejos | Medio | Cerca |
| --- | --- | --- | --- |
| 1 | 1 | 0 | 0 |
| 2 | 1 | 1 | 0 |
| 3 | 2 | 1 | 0 |
| 4 | 2 | 1 | 1 |
| 5 | 3 | 1 | 1 |
| 6 | 3 | 2 | 1 |
| 7 | 4 | 2 | 1 |
| 8 | 4 | 2 | 2 |
| 9 | 5 | 2 | 2 |
| 10 | 5 | 3 | 2 |
| 11 | 6 | 3 | 2 |

El «brillo húmedo» de las sombras cercanas usa ahora el mismo sitio y la misma deriva que sus cuerpos, así que el brillo sigue a la sombra en vez de quedarse en su período.

## 10. Los archivos de la casa

- `AethonMod/Content/NPCs/AethonSelladoDefinitivo.cs` — las once fases, sus constantes, la atracción, los umbrales y el enfriamiento; `MedidasDelCerco` y el nacimiento de los muros en las esquinas.
- `AethonMod/Content/NPCs/AethonSelladoDefinitivoDibujo.cs` — el dibujo de las figuras y el vaivén del aturdido.
- `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs` — la sentencia del umbral y `PasoDelDefinitivo`.
- `AethonMod/Content/VFX/Libreria/PerfilDeHaz.cs` — `Universo()` (la estela con las capas de la Ira y el plasma ámbar) y `MuroDelUniverso()` (el perfil del muro).
- `AethonMod/Content/VFX/Libreria/Efectos.Conducto.cs` — el conducto cerrado (`SinPuntas`), el color de plasma del perfil y la capa del universo.
- `AethonMod/Content/VFX/Libreria/ConductasDelUniverso.cs` — el Barrido del Universo en sus cuatro conductas; el cerco rehace su largo cada tick.
- `AethonMod/Content/Systems/SalaDelUniverso.cs` — el velo fuera de la sala (nuevo).
- `AethonMod/Content/Players/JugadorPresoDelDefinitivo.cs` — la ley de la sala, el aprisionamiento y el arrastre de la atracción.
- `AethonMod/Content/Effects/CieloInteriorEterno.cs` — el telón del mundo interior y sus sombras (máximo 11).
- `AethonMod/Content/Projectiles/Jefes/ProyectilesDelSello.cs` — la runa de la lluvia y la sombra de la página del jefe.
- `AethonMod/Content/Projectiles/Libreria/HazDeLaSentenciaFinal.cs` — la Ira final, sin daño.
- `AethonMod/Content/Coreografia/CamaraCine.cs` — la cámara fija.
- `tools/arnes_v6224/V6234.cs` — el banco del arnés que mide el ataque.

## 11. Cómo se midió: el banco DEFINITIVO234

Se lanza así, desde la raíz del repositorio:

```
bash tools/arnes_v6227.sh definitivo234 definitivo234 100
```

El banco baja la vida del dios al 66 % y comprueba que no nace nada; la baja al 33 % y espera a que el definitivo nazca solo; mide las once fases, la atracción, la sala, los barridos, la explosión, el grimorio y el aturdido; y tras el definitivo espera pasado el enfriamiento para comprobar que no nace un segundo. En total hace **49 comprobaciones** (eran 37) y el binario final las pasa todas. Lo nuevo de la v6.236:

| Lo que se comprueba | Valor medido |
| --- | --- |
| La estela lleva las mismas capas que la Ira | perlin ×1 · núcleo ×0,28 · bruma ×3,6 |
| La estela prende el plasma en ámbar con el fondo del universo | plasma (255, 240, 60) |
| El muro es delgado y cerrado | semiancho 42,35 px · bruma ×4,2 · sin plasma ni perlin |
| La sala ocupa el 84 % de la mitad de la pantalla | 0,84 |
| La ley de la sala | respiro 72 px · alcance 2600 px · tirón del 20 % entre 8 y 64 px |
| Los cuatro muros nacen en sus esquinas y viven hasta el estallido | 4 nacidos · 4 vivos |
| El tirón | 700 px fuera del muro: 64 px en la primera llamada y dentro en 17 llamadas |
| La vena de los muros | 0,95 tras el tirón; vuelve a 0,70 |
| El alcance | a 3000 px del muro la ley no toca al jugador |
| El largo de los muros | hieren de esquina a esquina, no más allá |
| El jugador pegado al muro | ningún muro lo toca en su sitio de reposo, del reloj 30 al 150 de la fase del cubo (mientras el muro respira) |
| La sala en el servidor | 820 × 460 px |
| Las sombras del telón | máximo 11; el reparto por capas suma la población de 1 a 11 y nunca pasa de 6 · 3 · 2 |

Y lo que ya medía de antes: el 66 % deja 900 ticks sin nacer nada; el 33 % arranca el ataque solo 181 ticks después; las once fases duran exactamente sus constantes (el aturdido, la última en correr, entrega su último tick a la vuelta a la coreografía normal, así que el arnés lo ve de 119); la atracción arrastra al muñeco durante 89 ticks con 7 sombras vivas y, en esta corrida, lo deja a 46 px del punto bajo el dios (a lo sumo se lo ha visto a 250 px mientras lo llevan); la lluvia hace 396 runas con 75 a la vez; los barridos son dos vueltas largas y dos cortas; la Ira final vive 171 ticks sin herir; el jugador queda en 1 de vida sin morir; y tras el enfriamiento no nace un segundo (usos 1).

## 12. Cómo probarlo en el juego

El arnés corre en un servidor sin ventana gráfica ni audio, así que mide la lógica y no los píxeles. Lo que hay que mirar a mano, en este orden:

1. **La sala.** Al cruzar el 33 % (tras el rugido y la atracción de las sombras) deben verse cuatro muros finos y dorados con estrellas dentro, cada uno nacido en una esquina (con su corona rúnica) y corriendo hasta la opuesta, dejando un margen hasta el borde de la pantalla.
2. **El velo.** Fuera de los muros el mundo debe quedar oscurecido y teñido, con un degradado suave al ras de cada muro; la sala se lee como un espacio cerrado.
3. **El muro.** Camina contra un muro: no debes pasar, el impulso debe morir ahí y, en el primer roce, saltan chispas doradas y la pantalla tiembla un poco.
4. **El tirón.** Si quedas fuera al cerrarse la sala (por ejemplo, con un gancho o una montura rápida), debes entrar arrastrado en menos de medio segundo, sin teleportarte, y los muros deben arder mientras tanto.
5. **La estela.** Cuando cada figura brilla, el barrido carga (radar, temblor, campanilla) y al encender debe verse con el cuerpo de plasma de la Ira de un Ser Exterior, pero ámbar con venas naranjas, sobre el fondo de universo.
6. **Las sombras del telón.** En el mundo interior, el fondo debe tener como máximo once sombras de la página, sin repetirse por tramos iguales.
7. **Lo de siempre**: la atracción, el ensamblaje del cubo, la lluvia de runas, la onda del estallido, el grimorio, la Ira que deja en 1 de vida y el aturdido.

## 13. Lo que sigue igual a propósito

- **El shader `HazConcentrado` no se tocó.** Su herramienta de compilación ya no está en este entorno; el color ámbar se obtiene con el color de vértice que el propio shader ya sabía usar.
- **Los muros siguen siendo hostiles.** La carta no pidió quitarles el daño; dentro de la sala no alcanzan al jugador, y fuera solo hieren a quien cruza mientras es arrastrado.
- **La coreografía no se movió**: las once fases, sus ticks y la carga de la estela son los de la v6.235.
- El rayo que lanza el dios fuera del definitivo sigue la decisión de la v6.222: dibuja un conducto enorme y hiere con un cono estrecho.
