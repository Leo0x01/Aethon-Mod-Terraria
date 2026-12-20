# EL ATAQUE DEFINITIVO DE AETHON SELLADO — EL ARO DEL UNIVERSO (v6.237)

Documento técnico de la casa. Describe el ataque tal como está en el código de la versión 6.237, qué cambió respecto a la v6.236 (el límite circular que nace del grito, la Ira fundida con el universo, el dios que se funde en bruma, el Arsenal de las consagradas y las sombras del paisaje), de dónde salió la técnica, y qué midió el arnés sobre el binario que se entrega.

## 1. Qué es

La Ira de un Ser Exterior del dios es un **ataque definitivo de diez fases** que dura **1830 ticks (30,5 segundos)** y lleva dentro las tres geometrías del sello: el cubo, el dodecaedro y el icosaedro. Todo vive en `AethonSelladoDefinitivo.cs` (la lógica), `AethonSelladoDefinitivoBruma.cs` (las brumas) y `AethonSelladoDefinitivoDibujo.cs` (el dibujo).

Sale **solo en la fase 3**: al cruzar el 33 % de la vida, tras el rugido. Como máximo hay **uno por pelea**. El cruce del 66 % no sentencia nada.

La v6.237 cambia la forma del límite. Hasta la v6.236 la pelea ocurría dentro de un **rectángulo de cuatro muros** que medía el 84 % de la mitad de la pantalla: el jugador lo tenía siempre encima y se leía pequeño. Ahora el límite es **UN ARO de 2000 px de radio** alrededor del jefe, nacido de su grito, y el ataque entero sigue midiendo lo mismo: la preparación (90 t) y el cerco (60 t) se fundieron en una sola fase, **el grito (150 t)**. La línea de las figuras no se movió.

## 2. La atracción: las sombras de la página

La fase que abre el ataque (150 t):

| Tick de la fase | Lo que pasa |
| --- | --- |
| 0 | La corona de sombras de la página **asoma en espiral** hacia el jugador; suena el latigazo doble. |
| 0 – 59 | Las sombras bajan hacia la presa mientras el dios flota hacia su ancla. |
| 60 | **La abrazan** y empieza el arrastre. |
| 60 – 149 | Las sombras **arrastran** al jugador hasta el punto debajo del dios y ahí lo sujetan. |

El punto de destino es `MetaDeLaAtraccion`: el ancla del definitivo más 210 px hacia abajo, donde luego convergen los rayos de los once ojos y nace el cubo. El arrastre lo firma `JugadorPresoDelDefinitivo` en `PreUpdateMovement`: tira de la posición a hasta 24 px por tick (más fuerte cuanto más lejos está el jugador) y le quita el 60 % de su velocidad de fuga. **Aprisionado** quiere decir que su velocidad queda amortiguada al 8 % y nunca pasa de 2,5 px por tick.

**Cambio de la v6.237**: las sombras **ya no se pliegan al final de la atracción**. Se quedan arrastrándolo y aprisionándolo durante el grito hasta que el dios lo suelta, en el tick 120 del grito, y ahí se pliegan.

## 3. La línea de tiempo

Cada fase dura exactamente su constante: el reloj de cada fase va de 0 a duración − 1.

| Fase | Ticks del ataque | Duración | Segundos | Lo que pasa |
| --- | --- | --- | --- | --- |
| Atracción | 0 – 149 | 150 t | 2,500 | Las sombras asoman, abrazan y arrastran al jugador hasta debajo del dios. |
| Grito | 150 – 299 | 150 t | 2,500 | El dios, clavado en el ancla, grita: tres ondas de 11, la ola de bruma y el **nacimiento del aro**; cámara sujeta y jugador aprisionado hasta el tick 120. |
| Ojos | 300 – 449 | 150 t | 2,500 | El dios se funde en bruma; los once ojos miran abajo y disparan sus rayos (del tick 30 al 110); el cubo se ensambla bajo el dios desde el tick 60. |
| Cubo | 450 – 819 | 370 t | 6,167 | Crece, brilla, vuelta larga y barrido corto, implosión. |
| Dodecaedro | 820 – 1009 | 190 t | 3,167 | Nace, brilla, solo el barrido corto, implosión. |
| Icosaedro | 1010 – 1304 | 295 t | 4,917 | Nace, brilla, la vuelta larga, implosión violenta. |
| Explosión | 1305 – 1454 | 150 t | 2,500 | Cuatro haces girando; en el tick 90 de la fase estalla todo y el aro empieza a apagarse. |
| Cámara | 1455 – 1499 | 45 t | 0,750 | La bruma devuelve al dios; la cámara ya es del jugador. |
| Grimorio | 1500 – 1709 | 210 t | 3,500 | El grimorio persigue, aprisiona y lanza la Ira que deja en 1 de vida. |
| Aturdido | 1710 – 1829 | 120 t | 2,000 | El dios deja de ser de hierro y queda aturdido. |

El aro vive desde el tick 235 del ataque (el 85 del grito) hasta el 1425 (el aro se apaga en los 30 ticks que siguen al estallido): **1190 t**, casi 20 segundos.

## 4. La línea de cada figura y la Ira del universo

Las figuras comparten el esquema: nacer (40 t), brillar (30 t), el o los barridos y la implosión (45 t al final).

| Figura | Vida | Vuelta larga (360° horarios, 150 t) | Barrido corto (90° al revés, 45 t) | Implosión (empieza en el tick…) |
| --- | --- | --- | --- | --- |
| Cubo | 370 t | Sí, enciende en el 70 | Sí, enciende en el 250 | 325 |
| Dodecaedro | 190 t | No | Sí, enciende en el 70 | 145 |
| Icosaedro | 295 t | Sí, enciende en el 70 | No | 250 |

Cada barrido **nace 40 ticks antes** de encender y **carga 60 ticks** con la animación de la Ira (la línea del radar, el temblor que crece, la campanilla cada 36 ticks y la puntería siguiendo a la presa). Eso es de la v6.235 y no cambia.

**Lo que cambia es qué es el haz.** En la v6.236 el barrido era una estela propia: un perfil delgado con plasma ámbar **encima** de la ventana del universo. Eran dos cosas una sobre otra y nacían en sitios distintos: el barrido nacía del ancla y el fondo de universo se dibujaba corrido hacia abajo, así que se veían como **dos ataques**. La carta: «el shader de universo debe estar aplicado sobre el ataque de ira no que sean dos ataques, o sea tomas el ataque de ira y fusiones el shader para que solo ocupe el contorno del ataque de ira».

Ahora los barridos, el estallido y los haces de la explosión disparan **UN solo perfil**, `PerfilDeHaz.IraDelUniverso()`:

| | Estela de la v6.236 | Ira del universo (v6.237) |
| --- | --- | --- |
| Qué es | Un perfil propio de estela | **LA IRA ENTERA del dios**, con su cono (ancho 0,85), su plasma que hierve, su alma, su núcleo, sus runas y su polvo |
| El golpe | El del perfil de estela | **El del cono del dios**: hiere en un cono estrecho de 0,28 rad (16° a cada lado) hasta el 76 % del conducto |
| El universo | Un rectángulo de espacio y estrellas debajo del plasma | **Solo en el contorno del conducto**: dos bandas de estrellas en sus bordes (`UniversoDeFondo`) |
| Color | Plasma ámbar (255, 240, 60) | Paleta dorada entera, con el mismo plasma ámbar |
| Dónde nace | El ancla | El centro exacto de la geometría (el ancla) — **el mismo sitio para el haz y su contorno** |
| Largo | El del ancla | 6000 px de conducto; **hiere hasta 4560 px**, 2,28 veces el radio del aro |

La carta: «el ataque de ira no llega hasta los bordes del muro, el ataque de ira debe ir mas alla de eso». Medido: la Ira hiere a 1900 y a 2500 px del ancla (fuera del aro, que está a 2000) y ya no a 5000.

## 5. Cuándo sale: la fase 3

Hay una sola entrada: al cruzar el 33 % de la vida, el motor del dios anuncia la fase 3 con el rugido (180 t) y, al terminarlo, firma la sentencia del umbral: el definitivo nace y corre su primera fase en ese mismo tick. El arnés lo midió: nace **181 ticks** después de bajar la vida al 33 %.

El máximo es **uno por pelea** (`MAXIMO_DE_DEFINITIVOS = 1`). El banco esperó pasado el enfriamiento de 1500 ticks y comprobó que no nace un segundo.

## 6. El aro del universo

La carta: «los muros son bastante pequeños, mejor usar el mismo sistema que usa El Muro de Carne en [el mod estudiado], pero con el shader de universo».

### 6.1. Qué estaba mal en la v6.236

- **La sala era pequeña.** Medía el 84 % de la mitad visible de la pantalla (entre 820 × 460 y 1000 × 560 px): el jugador tenía los muros siempre delante.
- **Era un rectángulo** en un ataque cuyo jefe, cuyas figuras y cuyo sello son circulares.
- **El jefe y la cámara no quedaban bien centrados** dentro del cuadrado que formaban los muros (la carta lo señala), y la cámara se quedaba fija casi todo el ataque: solo volvía al jugador en la fase de cámara.

### 6.2. El estudio: cómo encierra el jefe de referencia

La carta pidió investigar ese jefe y su muro. Se leyó su fuente pública, solo para aprender (en el mod no entra ni una línea ni un nombre de él; la técnica se reescribió desde cero con el estilo de la casa):

| Mod (licencia) | Archivo leído | La técnica |
| --- | --- | --- |
| [Fargo's Souls Mod](https://github.com/Fargo-Team/FargosSoulsMod) (MIT) | [`WallofFlesh.cs`](https://github.com/Fargo-Team/FargosSoulsMod/blob/master/Content/Bosses/VanillaEternity/WallofFlesh.cs) | **El límite es un círculo alrededor del jefe.** Cada 16 ticks, si el jugador de esa máquina está a una distancia del jefe entre 2000 y 2800 px, recibe durante 10 ticks el estado «La Lengua» de Terraria, que le bloquea el movimiento. Alrededor del jefe se dibuja **un anillo de luz de 2000 px de radio**, con un sombreado propio y una textura de ruido ondulado. |

Lo que se aprovechó, **reescribiéndolo desde cero**:

| Lección | Cómo vive en Aethon |
| --- | --- |
| El límite es un círculo alrededor del jefe | El aro: 2000 px de radio, centrado en el ancla del definitivo. |
| Se sujeta a quien se aleja demasiado, no a todos | La ley del aro solo alcanza a menos de 2600 px del ancla (la banda del jefe de referencia va de 2000 a 2800 px). |
| El círculo se ve | El aro se pinta con el universo de la casa: noche, espacio, estrellas y bordes dorados. |
| El límite nace con el jefe y muere con él | El aro nace del grito y se apaga tras el estallido. |

Lo que **no** se copió: el estado que congela al jugador (la casa tira del jugador hacia el centro con una fuerza y lo detiene en el aro, sin bloquearlo en seco); y allí el anillo es solo dibujo, mientras que aquí el aro **es** el límite y lleva su ley.

### 6.3. El grito y sus ondas

La carta: «quiero que los limites que se creen se creen con un grito del jefe Aethon Sellado, el jefe grita y de el salen ondas expansivas que hacen 11 de daño al jugador por onda pero nunca matan al jugador».

En la fase del grito el dios queda **clavado en el ancla**. Al arrancar (tick 0) suena el rugido, la pantalla tiembla, hay un flash dorado y una viñeta. Salen **tres ondas**: nacen en los ticks 10, 40 y 70, avanzan a 60 px por tick y mueren a los 2600 px (más allá del aro y de la pantalla).

Cada onda **hiere una sola vez a cada jugador**, al pasarle por encima: se mira quién está entre el frente del tick anterior y el de ahora. El daño:

| Vida del jugador | Lo que quita la onda | Ejemplo |
| --- | --- | --- |
| 12 o más | 11 (nunca lo deja por debajo de 1) | de 100 pasa a 89; de 12 pasa a 1 |
| Menos de 12 | 0 | con 11 de vida se queda en 11 |

El golpe va **directo a la vida**, sin pasar por el cálculo de daño del juego, para que ninguna otra cosa pueda convertirlo en un golpe mortal. Por eso las ondas **nunca matan**.

### 6.4. La ola de bruma y el nacimiento del aro

La carta: «del centro del jefe una onda densa de bruma se expande hasta mas alla de los bordes de la pantalla y es esta onda de bruma densa la que creara los limites circulares».

| Tick del grito | Lo que pasa |
| --- | --- |
| 0 – 20 | La bruma densa nace en el centro del dios y gana cuerpo. |
| 0 – 110 | Su frente **crece linealmente** hasta 2600 px (23,6 px por tick): más allá de los bordes de la pantalla. |
| 85 | El frente pasa por los 2000 px: **ahí nace el aro**, fundido desde cero. |
| 100 | El aro está a la mitad de su presencia. |
| 110 | El frente llega a los 2600 px y se detiene; empieza a disiparse. |
| 115 | **El aro está entero.** |
| 120 | **El dios suelta al jugador y devuelve la cámara** (las sombras se pliegan). |
| 150 | La bruma de la ola se ha disipado (40 ticks después de llegar al borde). |

### 6.5. El aro y el velo

El aro lo pinta `AroDelUniverso` (160 segmentos, banda de 64 px de semiancho, un resuello de 3 px) en cuatro pasadas con la misma geometría:

1. **La noche** (mezcla multiplicativa): la banda baja el mundo a su tinte violeta oscuro, fundida en sus dos bordes.
2. **La luz del espacio** (aditiva): la misma textura de espacio de las caras del cubo, quieta en el mundo, para que las estrellas no «naden» al moverse la cámara.
3. **Las estrellas** (aditivo), derivando 1,8 veces más rápido.
4. **Los bordes dorados** (aditivo): dos filas de luz en los hombros de la banda; **arden más mientras alguien anda fuera** del aro.

Los fundidos van por el **brillo del color de los vértices** y por una mezcla multiplicativa, no por el alfa de los vértices (esta versión de la biblioteca gráfica no entrega ese alfa de forma fiable). Por eso el aro se funde sin cortes.

El **velo** (`SalaDelUniverso`, en `PostDrawTiles`) cubre con la tinta más oscura de la casa todo lo que queda **fuera del círculo**, con un degradado que nace en el eje del aro y llega a su tinte pleno 240 px más allá. Entra fundido cuando nace el aro y sale fundido cuando el estallido lo apaga.

El aro **no hiere**: solo detiene. Hieren las ondas del grito y la Ira.

### 6.6. La ley del aro

Vive en `Players/JugadorPresoDelDefinitivo.cs`, en `PreUpdateMovement` (mover a un jugador es cosa de su propia máquina). Mientras vive el aro:

1. **Alcance.** Solo se aplica a los jugadores a menos de **2600 px** del ancla: quien murió dentro y reapareció en su cama no queda agarrado.
2. **El tirón.** Si el jugador quedó FUERA del círculo, entra arrastrado hacia el centro: cada tick recorre el 20 % de lo que le sobra, con un mínimo de 8 px y un techo de 64 px, y pierde la mitad de su velocidad de fuga. Sus bordes arden mientras tanto.
3. **El aro.** Dentro, el centro del jugador no pasa de 72 px por dentro del aro (el respiro). Al llegar, la velocidad que lo llevaba hacia fuera muere, un empujoncito de 2 px lo separa, y el roce suelta cinco chispas doradas y un temblor pequeño (como mucho una vez cada 24 ticks), en la pantalla de ese jugador solamente.

Medido con una simulación de la regla, llamada a llamada:

| Distancia al aro al quedar fuera | Llamadas en entrar | Queda clavado en la llamada… | Dónde queda |
| --- | --- | --- | --- |
| 80 px | 5 | 6 | 1926 px del ancla |
| 200 px | 9 | 10 | ídem |
| 400 px | 12 | 13 | ídem |
| 596 px | 15 | 16 | ídem |
| 700 px | 16 | 17 | ídem |
| 1200 px | 24 | 25 | ídem |

El arnés midió el caso de 596 px (al alcance de la ley: 2596 px del ancla) llamando a la regla a mano: **entra en 15 llamadas y queda clavado en la 16**, igual que la simulación. A 2601 px del ancla la ley no toca al jugador.

### 6.7. La cámara y el aprisionamiento

La carta: «la camara solo debe centrarse al momento de iniciar la cinematica de ataque, cuando los muros son creados la camara vuelve a ser del jugador» y «durante todo este proceso la camara estara sujeta al jefe y el jugador estara aprisionado por las sombras de la pagina del jefe».

Al nacer el definitivo la cámara queda **fija en el ancla**: el sitio del dios, acercado hasta 420 px del jugador si este estaba lejos, para que la cámara nunca lo abandone. Las sombras de la página tienen al jugador aprisionado desde que lo abrazan, y siguen aprisionándolo durante el grito. En el **tick 120 del grito** — el aro ya está entero y las ondas han pasado — el dios ordena a las sombras plegarse y **suelta la cámara**: desde ahí la cámara es del jugador. El aro, la cámara y el dios comparten el mismo centro mientras la cámara está sujeta.

## 7. El dios se funde en bruma y los ojos se quedan

La carta: «cuando el jefe se oculta dentro de la geometria este debe desaparecer en bruma densa, la bruma lo oculta y cuando se va la bruma ya no esta ahi, solo esta la geometria» y «los ojos del jefe se quedan rodeando la geometria y son estos los que provocan que de la geometria salga el ataque de ira con shader de universo».

**El dios se funde** entre los ticks 30 y 60 de la fase de los ojos: la bruma densa del centro lo tapa mientras el cubo nace bajo él y sube. Cuando la bruma se va (del tick 100 al 130) solo queda la geometría. El dios permanece hundido mientras viven las figuras y la explosión; la bruma lo entrega de nuevo en la fase de cámara.

**Los ojos** cambian de órbita fundidos: entre los ticks 60 y 110 de la fase de los ojos pasan de los 92 px con que giran alrededor del dios a **180 px del ancla**, fuera del circunradio de la figura (122,8 px): la rodean sin tocarla. Vuelven a la órbita del dios en los 30 primeros ticks de la fase de cámara. Mientras viven las figuras, **cargan el ataque**: miran al centro de la figura y sus rayos corren hasta ella desde que nace cada haz hasta que se apaga.

| Figura | Los ojos cargan | Duración |
| --- | --- | --- |
| Ojos (los rayos hieren donde convergen) | del tick 30 al 110 | 80 t |
| Cubo | del tick 30 al 315 | 285 t |
| Dodecaedro | del tick 30 al 135 | 105 t |
| Icosaedro | del tick 30 al 240 | 210 t |
| Explosión | hasta el estallido (tick 90) | 90 t |

En la fase de los ojos los rayos hieren donde convergen (bajo el dios, donde nace el cubo) cada 15 ticks.

**Las brumas** acompañan cada cambio: la ola del grito, el dios que se funde, cada figura que nace entre brumas y muere entre brumas (la bruma de una muerte es la del nacimiento siguiente), el estallido de la explosión, el regreso del dios y el grimorio. Todo es dibujo: sale del reloj de la fase, así que se ve igual en todas las máquinas de una partida.

## 8. El final: grimorio, 1 de vida y aturdido

En la fase del grimorio (210 t) el libro persigue al jugador. En el tick 60 las sombras de la página lo abrazan; en el 75 nace la Ira final, carga 45 t y se enciende en el 120, dejando al jugador **en 1 de vida**. La Ira final conserva el aspecto clásico de la Ira y no puede herir. El grimorio lo suelta en el 170 y se pliega en el 180.

Después vienen los 120 t de aturdido: el dios vuelve a recibir daño y devuelve su daño de contacto desde el primer tick del aturdido.

Durante todo el definitivo el dios es **de hierro** (no recibe daño) **y no hiere con el contacto** (su daño de contacto baja a 0 desde el tick en que nace el ataque y vuelve a su valor al aturdirse).

## 9. En red

La fase, el reloj, los usos y el ancla viajan en `SendExtraAI` del dios. Las ondas del grito hieren solo en la máquina que manda (el servidor, o el anfitrión), que es la que corrige la vida de los jugadores. El aro, el velo, la ola de bruma, la fundición del dios, la órbita de los ojos y su carga salen del reloj de la fase, así que se ven iguales en todas las máquinas de la partida; la Ira que sale de la geometría son proyectiles, que el juego sincroniza solos. La ley del aro corre en la máquina de cada jugador sobre su propio jugador, y la cámara se sujeta y se suelta en cada máquina leyendo el estado que llegó.

**Un límite que ya traía el ataque.** El temblor, el flash, la viñeta, los frentes visibles de las ondas y los rugidos se disparan desde la lógica del jefe, y esa lógica solo corre en la máquina que manda. En partida de un jugador se ven y se oyen en la pantalla del jugador. En red con servidor dedicado, los invitados no ven ese eco de pantalla del grito (sí la bruma y el aro) ni oyen sus rugidos; jugando con anfitrión, solo los ve y los oye el anfitrión. Lo mismo ocurre con el temblor del estallido final y con los demás gestos de pantalla del ataque.

## 10. Las sombras del paisaje y el Arsenal

**Las sombras del paisaje** (`CieloInteriorEterno`). La carta: «cada sombra que aparezca represente a un jefe que el jugador a derrotado y el grimorio a devorado y eso se le suma 1 sombra de la pagina por cada 20 niveles de despertar siendo un total de 6 sombras de la pagina de fondo en el paisaje del mundo interior con despertar 120».

- **Una sombra por cada jefe devorado** por el grimorio, más **una por cada 20 niveles de despertar** (nivel 120: seis).
- **Nunca menos de una** y nunca más de **33**: el techo de seguridad de la casa, para que el paisaje no crezca sin fin en manos de quien ha devorado a muchos jefes.
- El reparto por capas sigue la jerarquía de la casa (once partes: seis para la manada del fondo, tres para la media y dos para los titanes).

| Despertar | Jefes devorados | Sombras |
| --- | --- | --- |
| 0 | 0 | 1 |
| 39 | 0 | 1 |
| 40 | 0 | 2 |
| 119 | 0 | 5 |
| 120 | 0 | **6** |
| 120 | 4 | 10 |
| 120 | 30 | 33 (el techo) |

**El Arsenal del Grimorio** (`ArsenalDelGrimorio.cs`). La carta pidió tres cosas y las tres están:

- el mensaje del Arsenal vacío dice **«El Arsenal del Grimorio está vacío — vincula armas mágicas desde el altar»** (en inglés: *The Grimoire's Arsenal is empty — bind magic weapons to it at the altar*);
- **solo se pueden vincular armas mágicas consagradas**: una mágica sin consagrar no entra y el altar dice por qué («Esa arma no está consagrada — conságala primero en el altar de la ofrenda para poder vincularla al Arsenal del Grimorio»); una consagrada que no es mágica tampoco entra; las tres figuras solares entran solo consagradas;
- el aviso **suena una sola vez por partida y solo desde el despertar 40** (cuando se abre la primera ranura): al 39 calla; al 40 suena una vez; el disparo siguiente ya no lo repite. La voz vuelve a nacer al entrar en un mundo y al salir de él.

La ranura segunda abre al despertar 80 y la tercera al 120.

## 11. Los archivos de la casa

- `AethonMod/Content/NPCs/AethonSelladoDefinitivo.cs` — las diez fases, el grito y sus ondas, el aro y sus constantes, la carga de los ojos, el hierro.
- `AethonMod/Content/NPCs/AethonSelladoDefinitivoBruma.cs` — las brumas del definitivo (la ola del grito, el centro, las figuras, el estallido, el regreso).
- `AethonMod/Content/NPCs/AethonSelladoDefinitivoDibujo.cs` — el dibujo de las figuras, el dios que se funde y las órbitas de los ojos.
- `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs` — la sentencia del umbral y la sincronización por red.
- `AethonMod/Content/VFX/Libreria/AroDelUniverso.cs` — el pintor del aro (noche, espacio, estrellas y bordes dorados).
- `AethonMod/Content/Systems/SalaDelUniverso.cs` — el velo fuera del círculo.
- `AethonMod/Content/Players/JugadorPresoDelDefinitivo.cs` — la ley del aro, el aprisionamiento y el arrastre de la atracción.
- `AethonMod/Content/VFX/Libreria/PerfilDeHaz.cs` — `IraDelUniverso()` (la Ira fundida con el contorno de universo).
- `AethonMod/Content/VFX/Libreria/ConductasDelUniverso.cs` — las tres conductas del universo: el barrido largo, la vuelta corta y el estallido (los cuatro haces de la explosión).
- `AethonMod/Content/VFX/Libreria/Efectos.Conducto.cs` — el conducto cerrado y la capa del universo en el contorno.
- `AethonMod/Content/Weapons/Investigaciones/ArsenalDelGrimorio.cs` — el Arsenal: solo consagradas y el aviso de una vez.
- `AethonMod/Content/Systems/AltarUnicoSistema.cs` — devuelve la voz del Arsenal vacío al entrar en un mundo y al salir de él.
- `AethonMod/Content/Effects/CieloInteriorEterno.cs` — el paisaje del mundo interior y sus sombras.
- `AethonMod/Content/Projectiles/Jefes/ProyectilesDelSello.cs` — la runa de la lluvia y la sombra de la página del jefe.
- `AethonMod/Content/Projectiles/Libreria/HazDeLaSentenciaFinal.cs` — la Ira final, sin daño.
- `AethonMod/Content/Coreografia/CamaraCine.cs` — la cámara fija.
- `tools/arnes_v6224/V6237.cs` — el banco del arnés que mide el ataque.

## 12. Cómo se midió: el banco DEFINITIVO237

Se lanza así, desde la raíz del repositorio:

```
bash tools/arnes_v6227.sh definitivo237 definitivo237 170
```

El banco baja la vida del dios al 66 % y comprueba que no nace nada; la baja al 33 % y espera a que el definitivo nazca solo; mide las diez fases, la atracción, el grito, el aro, la ley, los ojos, los barridos, la explosión, el grimorio y el aturdido; y tras el definitivo espera pasado el enfriamiento para comprobar que no nace un segundo. En total hace **56 comprobaciones** (el banco anterior hacía 49) y el binario final las pasa todas. Lo nuevo de la v6.237:

| Lo que se comprueba | Valor medido |
| --- | --- |
| El grito: tres ondas | nacen en los ticks 10, 40 y 70 · 60 px por tick |
| Las ondas hieren una sola vez y hacen 11 | de 100 a 89 tras la primera onda |
| Con menos de 12 de vida la onda hace 0 | con 11 de vida, tras la segunda onda: 11 |
| Las ondas nunca matan | con 12 de vida, tras la tercera onda: 1 · al final del grito: 1 |
| La ola de bruma pasa por el radio del aro en el tick 85 | a los 85 ticks: 2009 px |
| El aro nace fundido y vive sin parpadear | 84: 0,00 · 85: 0,00 · 100: 0,50 · 115: 1,00 |
| El aro se pinta con el shader del universo | 160 segmentos · banda de 64 px de semiancho |
| La Ira fundida | un solo perfil · ancho 0,85 (el cono del dios) · el universo solo en el contorno |
| La Ira llega más allá del aro | hiere a 1900 y a 2500 px del ancla, y no a 5000 |
| Los ojos rodean la geometría y cargan el ataque | órbita de 180 px · cargas de 80 · 285 · 105 · 210 · 90 t |
| El dios se funde en bruma | los rayos hieren donde convergen: el muñeco pasa de 100 a 3 |
| La cámara y el aprisionamiento | sujeta y aprisionado los 120 ticks de la creación del aro |
| La ley del aro | respiro 72 px · alcance 2600 px · tirón del 20 % entre 8 y 64 px |
| El tirón y el clavado | 596 px fuera del aro: 64 px en la primera llamada · dentro en 15 · clavado en 16 |
| El alcance | a 2601 px del ancla la ley no toca al jugador; a 2599 lo arrastra |
| El aro no hiere | pegado al aro la vida del jugador no baja |
| El dios es de hierro y no hiere con el contacto | daño de contacto 0 durante el ataque · 488 devuelto al aturdirse |
| El cerco rectangular ya no existe | ni su conducta ni el perfil de sus muros |

Y lo que ya medía de antes: el 66 % deja 900 ticks sin nacer nada; el 33 % arranca el ataque solo 181 ticks después; las diez fases duran exactamente sus constantes (el aturdido entrega su último tick a la vuelta a la coreografía normal, así que el arnés lo ve de 119); la atracción arrastra al muñeco 89 ticks con 7 sombras vivas y, en esta corrida, lo deja a 17 px del punto bajo el dios; la lluvia hace 396 runas con 75 a la vez; los barridos son dos vueltas largas y dos cortas; la explosión enciende cuatro haces (dos a cada sentido) y los apaga en el tick 90; la Ira final vive 171 ticks sin herir; el jugador queda en 1 de vida sin morir; y tras el enfriamiento no nace un segundo (usos 1).

## 13. Cómo probarlo en el juego

El arnés corre en un servidor sin ventana gráfica ni audio, así que mide la lógica y no los píxeles. Lo que hay que mirar a mano, en este orden:

1. **El grito.** Al cruzar el 33 % (tras el rugido y la atracción de las sombras) el dios debe quedarse clavado en su sitio, gritar y lanzar tres ondas visibles; cada una quita 11 de vida si tienes 12 o más, y nada si tienes menos.
2. **La ola de bruma y el aro.** Del centro del dios sale una bruma densa que se expande más allá de la pantalla; cuando su frente llega al límite, nace el aro circular con el universo dentro, y se vuelve entero.
3. **La cámara.** Mientras nace el aro la cámara está en el jefe y el jugador no puede escapar de las sombras; en cuanto el aro está hecho, la cámara vuelve al jugador.
4. **El límite.** Camina contra el aro: no debes pasar, el impulso debe morir ahí y, en el primer roce, saltar chispas doradas y la pantalla tiembla un poco. Si te alejas más (con un gancho o una montura rápida), debes entrar arrastrado y los bordes del aro deben arder mientras tanto.
5. **La Ira con el universo.** Cuando cada figura brilla, el barrido carga (radar, temblor, campanilla) y al encender debe verse **un solo ataque**: el cono de la Ira, dorado, con el universo solo en sus bordes, nacido del centro de la figura y llegando mucho más allá del aro.
6. **El dios en bruma.** Cuando el cubo nace, el dios desaparece dentro de la bruma; al irse la bruma solo queda la geometría, rodeada por los once ojos que cargan el ataque.
7. **Las sombras del paisaje.** En el mundo interior, el fondo debe tener una sombra por cada jefe devorado más una por cada 20 niveles de despertar (seis al 120 si no has devorado a ningún jefe), nunca menos de una.
8. **El Arsenal.** Con el Arsenal vacío y el despertar 40 alcanzado, dispara el grimorio: el mensaje debe salir una sola vez y decir «vincula armas mágicas desde el altar». Intenta vincular un arma mágica sin consagrar: no entra y el altar explica por qué.
9. **Lo de siempre**: la atracción, el ensamblaje del cubo, la lluvia de runas, la onda del estallido, el grimorio, la Ira que deja en 1 de vida y el aturdido.

## 14. Lo que sigue igual a propósito y lo que se decidió

- **El aro no hiere.** La carta pidió el daño para las ondas del grito (11, sin matar), no para el límite. El límite solo detiene.
- **La ley alcanza hasta 2600 px del ancla.** El jefe de referencia sujeta a quien está entre 2000 y 2800 px; aquí el aro está a 2000 y la ley lo agarra hasta 600 px más allá. Quien reaparece en su cama o se teletransporta más lejos queda libre.
- **La Ira final del grimorio conserva el aspecto clásico** y sigue sin herir: la Ira fundida con el universo es la que sale de la geometría.
- **Nunca hay cero sombras en el paisaje**: con el despertar 0 y ningún jefe devorado queda una.
- **El shader de la casa (`HazConcentrado`) no se recompiló**: los fundidos del aro y del velo van por el brillo del color de los vértices y por una mezcla multiplicativa, porque esta versión de la biblioteca gráfica no entrega de forma fiable el alfa de los vértices.
- **La coreografía no se movió**: el ataque sigue midiendo 1830 ticks; solo la preparación y el cerco se fundieron en el grito.
