# EL ATAQUE DEFINITIVO DE AETHON SELLADO — EL ARO DEL UNIVERSO (v6.238)

Documento técnico de la casa. Describe el ataque tal como está en el código de la versión 6.238, qué cambió respecto a la v6.237 (el contorno de universo de la Ira rehecho sobre el filo real de la textura, el giro a la mitad, el techo de daño del aro y la bruma del paisaje congelada en combate), de dónde salió la técnica, y qué midió el arnés sobre el binario que se entrega.

## 1. Qué es

La Ira de un Ser Exterior del dios es un **ataque definitivo de diez fases** que ahora dura **2220 ticks (37 segundos)** y lleva dentro las tres geometrías del sello: el cubo, el dodecaedro y el icosaedro. Todo vive en `AethonSelladoDefinitivo.cs` (la lógica), `AethonSelladoDefinitivoBruma.cs` (las brumas) y `AethonSelladoDefinitivoDibujo.cs` (el dibujo).

Sale **solo en la fase 3**: al cruzar el 33 % de la vida, tras el rugido. Como máximo hay **uno por pelea**. El cruce del 66 % no sentencia nada.

La v6.238 cambia el **ritmo** y la **defensa** del ataque. La carta: «el ataque de ira con el shader de universo esta mal centrado … el shader de universo esta demasiado abierto y no esta justamente en los bordes de la textura del ataque de ira, por lo tanto debes remodelar el ataque de ira por completo en esa seccion para que el shader y el ataque de ira calcen perfecto»; «el ataque de ira hace un giro muy rapido, debe ser mas lento, asi le da tiempo al jugador de esquivar»; «en toda esa tanda de ataques y mientras el jugador este encerrado en el aro del universo, todo el daño que recibe se reduce a un 7 % de su vida total en ese momento, aunque cualquier ataque lo matara si tiene menos de 10 puntos de vida, el daño del ataque de ira con shader se debe mantener igual sin cambios». Y para el fondo: «toda la bruma de fondo en el mundo interior tiene que dejar de moverse, en el momento de un combate toda la bruma del fondo del paisaje del mundo interior debe congelarse, esto para mejorar el rendimiento».

## 2. La atracción: las sombras de la página

La fase que abre el ataque (150 t):

| Tick de la fase | Lo que pasa |
| --- | --- |
| 0 | La corona de sombras de la página **asoma en espiral** hacia el jugador; suena el latigazo doble. |
| 0 – 59 | Las sombras bajan hacia la presa mientras el dios flota hacia su ancla. |
| 60 | **La abrazan** y empieza el arrastre. |
| 60 – 149 | Las sombras **arrastran** al jugador hasta el punto debajo del dios y ahí lo sujetan. |

El punto de destino es `MetaDeLaAtraccion`: el ancla del definitivo más 210 px hacia abajo, donde luego convergen los rayos de los once ojos y nace el cubo. El arrastre lo firma `JugadorPresoDelDefinitivo` en `PreUpdateMovement`: tira de la posición a hasta 24 px por tick (más fuerte cuanto más lejos está el jugador) y le quita el 60 % de su velocidad de fuga. **Aprisionado** quiere decir que su velocidad queda amortiguada al 8 % y nunca pasa de 2,5 px por tick. Las sombras se quedan arrastrándolo y aprisionándolo durante el grito hasta el tick 120 del grito, y ahí se pliegan.

## 3. La línea de tiempo

Cada fase dura exactamente su constante: el reloj de cada fase va de 0 a duración − 1.

| Fase | Ticks del ataque | Duración | Segundos | Lo que pasa |
| --- | --- | --- | --- | --- |
| Atracción | 0 – 149 | 150 t | 2,500 | Las sombras asoman, abrazan y arrastran al jugador hasta debajo del dios. |
| Grito | 150 – 299 | 150 t | 2,500 | El dios, clavado en el ancla, grita: tres ondas de 11, la ola de bruma y el **nacimiento del aro**; cámara sujeta y jugador aprisionado hasta el tick 120. |
| Ojos | 300 – 449 | 150 t | 2,500 | El dios se funde en bruma; los once ojos miran abajo y disparan sus rayos (del tick 30 al 110); el cubo se ensambla bajo el dios desde el tick 60. |
| Cubo | 450 – 1014 | 565 t | 9,417 | Crece, brilla, vuelta larga y barrido corto — **cada uno al ritmo nuevo** — e implosión. |
| Dodecaedro | 1015 – 1249 | 235 t | 3,917 | Nace, brilla, solo el barrido corto e implosión. |
| Icosaedro | 1250 – 1694 | 445 t | 7,417 | Nace, brilla, la vuelta larga e implosión violenta. |
| Explosión | 1695 – 1844 | 150 t | 2,500 | Cuatro haces girando; en el tick 90 de la fase estalla todo y el aro empieza a apagarse. |
| Cámara | 1845 – 1889 | 45 t | 0,750 | La bruma devuelve al dios; la cámara ya es del jugador. |
| Grimorio | 1890 – 2099 | 210 t | 3,500 | El grimorio persigue, aprisiona y lanza la Ira que deja en 1 de vida. |
| Aturdido | 2100 – 2219 | 120 t | 2,000 | El dios deja de ser de hierro y queda aturdido. |

**Lo que cambió y por qué.** En la v6.237 el ataque medía 1830 t (30,5 s) y las figuras duraban 370 · 190 · 295. La vuelta larga del barrido daba los 360° en 150 ticks (2,4° por tick) y el barrido corto sus 90° en 45 (2° por tick): la carta los calificó de «muy rapido». Ahora la vuelta larga tarda **300 ticks (1,2° por tick: 5 segundos la vuelta entera)** y el barrido corto **90 ticks (1° por tick: 1,5 segundos)**. Para que los barridos quepan sin recortar su carga, cada figura creció: **el cubo a 565, el dodecaedro a 235 y el icosaedro a 445**. El ataque completo pasa de 1830 a **2220 ticks: 37 segundos**.

El aro vive desde el tick 235 del ataque (el 85 del grito) hasta el estallido y sus 30 ticks de apagado. Mientras el aro viva y el jugador esté dentro de su alcance, rige **el techo de daño** (sección 8).

## 4. La línea de cada figura y la Ira del universo

Las figuras comparten el esquema: nacer (40 t), brillar (30 t), el o los barridos y la implosión al final.

| Figura | Vida | Vuelta larga (360°, ahora 300 t) | Barrido corto (90° al revés, ahora 90 t) | Implosión (empieza en el tick…) |
| --- | --- | --- | --- | --- |
| Cubo | 565 t | Sí, enciende en el 70 (apagada en el 370) | Sí, enciende en el **400** (apagada en el 490) | 520 |
| Dodecaedro | 235 t | No | Sí, enciende en el 70 | 190 |
| Icosaedro | 445 t | Sí, enciende en el 70 | No | 400 |

Cada barrido **nace 40 ticks antes** de encender y **carga 60 ticks** con la animación de la Ira (la línea del radar, el temblor que crece, la campanilla cada 36 ticks y la puntería siguiendo a la presa). Eso es de la v6.235 y no cambia. El haz sigue siendo **un solo perfil** — la Ira entera de un Ser Exterior (`PerfilDeHaz.IraDelUniverso()`): su cono (ancho 0,85), su plasma que hierve, su alma, su núcleo, sus runas y su polvo — con el universo **solo en el contorno**, nacido del centro exacto de la geometría, que hiere hasta 4560 px del centro.

### 4.1. El contorno rehecho: el universo en el filo de la textura

La carta: «el shader de universo esta demasiado abierto y no esta justamente en los bordes de la textura del ataque de ira». El plasma de la Ira se apaga con una caída de potencia 1,8: la textura termina, exactamente, a **1/1,8 = 55,6 % del semiancho del conducto** (`FiloDelCuerpo = 1 / KDelPlasma`, con `KDelPlasma = 1.8f`). El contorno de la v6.237 era una banda ancha que empezaba en el eje mismo del haz: cubría el plasma en vez de bordearlo, y se leía como «otro ataque abierto».

Ahora el contorno son **dos bandas gemelas, una a cada lado del cuerpo**, cada una con cinco estaciones medidas como fracción del semiancho:

| Estación | Fracción del semiancho | Fuerza |
| --- | --- | --- |
| Nace | 0,42 (42 %) | 0,00 |
| Sube | 0,4878 (la mitad entre nacer y el filo) | 0,75 |
| **EL FILO** | **0,5556 (1/K: el borde real de la textura)** | **1,00** |
| Baja | 0,6528 (la mitad entre el filo y morir) | 0,75 |
| Muere | 0,75 (la falda del plasma) | 0,00 |

La banda de abajo (las estaciones 5 a la 9) es el espejo exacto: nace dentro del plasma, hace su fuerza máxima **exactamente en el filo de la textura, donde el plasma se apaga**, y muere en su falda. La fuerza sube y baja en rampa, así que no hay un borde duro: el universo abraza al plasma. `EstacionDelContorno` y `FuerzaDelContorno` (en `Efectos.Conducto`) entregan esas dos tablas, y el banco las midió una por una.

**Y el centrado.** La carta: «primero el ataque de ira nace en el lugar correcto, pero el shader de universo nace unos cuantos pixeles mas abajo». El cuerpo del conducto llega a pantalla con el sombreador propio de la casa (`uTransformMatrix`) y el contorno llegaba con otra cuenta propia: dos caminos, dos desfases. Ahora **el contorno usa la misma propiedad** (`TransformacionAlPantalla => Main.GameViewMatrix.NormalizedTransformationmatrix`) **que alimenta el sombreador del cuerpo**: los vértices del contorno son los mismos puntos de la polilínea del cuerpo, desplazados a lo ancho según su estación. No hay dos dibujos que hacer casar: hay uno, medido dos veces.

## 5. Cuándo sale: la fase 3

Hay una sola entrada: al cruzar el 33 % de la vida, el motor del dios anuncia la fase 3 con el rugido (180 t) y, al terminarlo, firma la sentencia del umbral: el definitivo nace y corre su primera fase en ese mismo tick. El arnés lo midió: nace **181 ticks** después de bajar la vida al 33 %.

El máximo es **uno por pelea** (`MAXIMO_DE_DEFINITIVOS = 1`). El banco esperó pasado el enfriamiento de 1500 ticks y comprobó que no nace un segundo.

## 6. El aro del universo

El límite es **UN ARO de 2000 px de radio** alrededor del jefe, nacido de su grito (todo lo de la v6.237 sigue igual: el grito, sus tres ondas de 11 que nunca matan, la ola de bruma, el velo y la ley del aro).

### 6.1. El grito y sus ondas

En la fase del grito el dios queda **clavado en el ancla**. Al arrancar (tick 0) suena el rugido, la pantalla tiembla, hay un flash dorado y una viñeta. Salen **tres ondas**: nacen en los ticks 10, 40 y 70, avanzan a 60 px por tick y mueren a los 2600 px. Cada onda **hiere una sola vez a cada jugador**, al pasarle por encima. El daño: con 12 o más de vida quita 11 (nunca lo deja por debajo de 1); con menos de 12 hace 0. El golpe va **directo a la vida**, sin pasar por el cálculo de daño del juego, para que ninguna otra cosa pueda convertirlo en un golpe mortal: las ondas **nunca matan**.

### 6.2. La ola de bruma y el nacimiento del aro

| Tick del grito | Lo que pasa |
| --- | --- |
| 0 – 20 | La bruma densa nace en el centro del dios y gana cuerpo. |
| 0 – 110 | Su frente **crece linealmente** hasta 2600 px. |
| 85 | El frente pasa por los 2000 px: **ahí nace el aro**, fundido desde cero. |
| 115 | **El aro está entero.** |
| 120 | **El dios suelta al jugador y devuelve la cámara.** |
| 150 | La bruma de la ola se ha disipado. |

### 6.3. El aro, el velo y su ley

El aro lo pinta `AroDelUniverso` (160 segmentos, banda de 64 px de semiancho) en cuatro pasadas: la noche (multiplicativa), la luz del espacio, las estrellas y los bordes dorados que arden mientras alguien anda fuera. El **velo** (`SalaDelUniverso`) cubre con la tinta oscura de la casa todo lo que queda fuera del círculo. El aro **no hiere**: solo detiene.

La **ley del aro** (`JugadorPresoDelDefinitivo`): alcance de 2600 px del ancla; quien queda fuera entra arrastrado (el 20 % de lo que le sobra, entre 8 y 64 px por tick, perdiendo la mitad de su velocidad de fuga); dentro, el centro del jugador no pasa de 72 px por dentro del aro (el respiro), la velocidad que lo llevaba hacia fuera muere ahí y el roce suelta cinco chispas doradas con un temblor pequeño. La cámara está sujeta al jefe y el jugador aprisionado hasta el tick 120 del grito; después, la cámara es del jugador.

## 7. El dios se funde en bruma y los ojos se quedan

**El dios se funde** entre los ticks 30 y 60 de la fase de los ojos y la bruma lo entrega de nuevo en la fase de cámara. **Los once ojos** pasan fundidos a la órbita de 180 px del ancla y **cargan el ataque** mientras viven las figuras:

| Figura | Los ojos cargan | Duración |
| --- | --- | --- |
| Ojos (los rayos hieren donde convergen) | del tick 30 al 110 | 80 t |
| Cubo | del tick 10 al 490 (la carga de sus dos barridos, fundidas) | 480 t |
| Dodecaedro | del tick 10 al 160 | 150 t |
| Icosaedro | del tick 10 al 370 | 360 t |
| Explosión | hasta el estallido (tick 90) | 90 t |

Cada figura nace entre brumas y muere entre brumas: la bruma densa del centro está plena cuando la figura nace, se deshace mientras la figura crece (40 t el cubo, 60 las otras) y vuelve a crecer en los 30 ticks que siguen a su implosión — plena en el tick 550 del cubo, mientras el icosaedro de la v6.238 sigue deshaciéndose en su 410 camino de la suya.

## 8. El techo de daño del aro (v6.238)

La carta: «en toda esa tanda de ataques y mientras el jugador este encerrado en el aro del universo, todo el daño que recibe se reduce a un 7 % de su vida total en ese momento, aunque cualquier ataque lo matara si tiene menos de 10 puntos de vida, el daño del ataque de ira con shader se debe mantener igual sin cambios».

Vive en `JugadorPresoDelDefinitivo.ModifyHurt` (el mismo lugar de la ley del aro) y solo rige mientras el aro vive **y** el jugador está dentro de su alcance:

- **El techo.** Ningún golpe le quita más que el **7 % de su vida máxima del momento** (`PorcionDeVidaDelTecho = 0.07` sobre `statLifeMax2`; el mínimo es 1):
  | Vida máxima | Techo por golpe |
  | --- | --- |
  | 100 | 7 |
  | 400 | 28 |
  | 500 | 35 |
  | 600 | 42 |
  | 2000 | 140 |
  Es un **máximo**: un golpe que ya quitaba menos (las ondas del grito, sus 11) sigue quitando exactamente lo suyo.
- **El suelo mortal.** Con **menos de 10 puntos de vida** (`VidaBajoLaCualTodoMata = 10`), cualquier golpe dentro del aro mata: el daño se levanta hasta el resto de su vida.
- **La Ira queda fuera.** El golpe cuya fuente es un haz de la librería con el perfil del universo (la vuelta larga, el barrido corto y los haces del estallido) **no pasa por el techo**: hiere con su daño de siempre (`LaIraDelUniversoHiereComoSiempre = true`, un interruptor para el futuro).
- **Fuera del aro no hay techo**, y el aro se apaga en los 30 ticks que siguen al estallido: el grimorio (que deja al jugador en 1 de vida) y la fase aturdida quedan fuera de la ley, igual que siempre.

**Cómo se leyó la carta.** «Vida total en ese momento» se entendió como la vida **máxima** (`statLifeMax2`), no la corriente: es «la vida total» del personaje, y no cambia a mitad de pelea. La alternativa sería el 7 % de la vida restante en cada golpe, que apretaría el cerco hasta la muerte; si se prefiere esa lectura, es una constante.

Lo que el banco midió con golpes de verdad (`Player.Hurt`) durante la fase del cubo, con 500 de vida máxima:

| Golpe | Dónde | Vida que queda |
| --- | --- | --- |
| 200 de daño, del dios | dentro del aro | 465 (el techo: 35) |
| 20 de daño, del dios | dentro del aro | 480 (los 20 suyos) |
| 1 de daño, con 9 de vida | dentro del aro | muere |
| 200 de daño, del dios | a 3000 px del ancla (fuera de la ley) | 300 (los 200 enteros) |
| 200 de daño, con fuente en el haz de la Ira | dentro del aro | 300 (sin techo) |

## 9. La bruma del paisaje congelada (v6.238)

La carta: «como mejora de rendimiento toda la bruma de fondo en el mundo interior tiene que dejar de moverse, en el momento de un combate toda la bruma del fondo del paisaje del mundo interior debe congelarse».

**El reloj de la bruma** (`CieloInteriorEterno.RelojDeLaBruma`). Hasta ahora todo el paisaje del mundo interior — las bandas del cielo, los penachos de las puntas de los tentáculos, el halo del sol interior, los zarcillos del cielo, la bruma del velo y las brumas del mundo — vivía del reloj del mundo (`Main.GlobalTimeWrappedHourly`). Ahora la bruma tiene reloj propio, pisado **una vez por tick** desde `PostUpdateWorld`:

- **Sin combate**, anda junto al reloj del mundo (nace con él; una pisada por tick; los saltos raros de ese reloj — una carga del juego — no se recuperan, y su vuelta cada hora se cuenta como el instante que dura).
- **Con combate** — algún enemigo vivo, no amistoso y de los que cuentan, a menos de **3000 px del jugador** (`HayCombate`, `RadioDeCombate`) — **el reloj se para en seco**, y con él el viento que lee la bruma (`VientoCongelado`), la deriva de la banda media y el latido del velo. Diez segundos de combate no mueven un píxel de la bruma.
- **Al acabar el combate**, retoma exactamente donde se quedó, sin saltos (ni en el reloj ni en la deriva: la deriva de siempre se reajusta para arrancar donde quedó clavada).

Lo que se congela: las **bandas del cielo**, los **penachos de las puntas** (su forma se hiela; siguen siguiendo a la punta del tentáculo), el **halo del sol**, los **zarcillos del cielo**, la **bruma del velo** y las **brumas del mundo** (columnas, zarcillos del jugador y el anillo reactivo). Lo que sigue vivo: los tentáculos, los recuerdos, la tinta, los destellos del revelado y los efectos de los ataques. **La devoración del faro** no se toca: es un trago, no un paisaje.

**Las postales.** Un paisaje congelado se puede hornear: al congelarse, las dos capas más caras — **las bandas del cielo** y **la bruma del velo** — se dibujan UNA VEZ en dos render objetivos (`HornearLasPostales`, desde `PostUpdateWorld`, fuera del dibujo y solo con el back buffer libre) y desde entonces cada fotograma es **un solo blit por capa**. Las postales nunca pesan más que una pantalla de 1080p: `EscalaDeLaPostal` las reduce en 2K al 79 % y en 4K al 53 %. En un servidor sin tarjeta no se hornea nada (la bruma se dibuja en vivo, quieta); si el horneado falla, la bruma vuelve a dibujarse en vivo durante cinco segundos antes de reintentarlo. Al cambiar el tamaño de la ventana o el gráfico, las postales se sueltan y se rehornean.

**La cuenta** (`tools/calc_bruma_v6238.py`, geométrica — este sandbox no tiene tarjeta para medir): lo que la tarjeta deja de mezclar cada fotograma de combate, solo en el paisaje y el velo:

| Pantalla | Postal | Antes (en vivo) | Después (2 blits) | Ahorro |
| --- | --- | --- | --- | --- |
| 1280×720 | 1,000 | 82,9 Mpx · 456 quads | 1,8 Mpx · 2 quads | 97,8 % |
| 1920×1080 | 1,000 | 155,5 Mpx · 456 quads | 4,1 Mpx · 2 quads | 97,3 % |
| 2560×1440 | 0,790 | 251,1 Mpx · 456 quads | 4,6 Mpx · 2 quads | 98,2 % |
| 3840×2160 | 0,527 | 511,2 Mpx · 456 quads | 4,6 Mpx · 2 quads | 99,1 % |

A 1080p son 75 pantallas de bruma que se mezclaban cada fotograma; ahora dos. El horneado cuesta una sola vez al congelarse (un dibujo en vivo más dos limpiados).

## 10. El final: grimorio, 1 de vida y aturdido

En la fase del grimorio (210 t) el libro persigue al jugador. En el tick 60 las sombras de la página lo abrazan; en el 75 nace la Ira final, carga 45 t y se enciende en el 120, dejando al jugador **en 1 de vida**. La Ira final conserva el aspecto clásico de la Ira y no puede herir. El grimorio lo suelta en el 170 y se pliega en el 180. Después vienen los 120 t de aturdido. Durante todo el definitivo el dios es **de hierro** y **no hiere con el contacto**.

## 11. En red

Como en la v6.237: la fase, el reloj, los usos y el ancla viajan en `SendExtraAI` del dios; las ondas del grito hieren solo en la máquina que manda; el aro, el velo, la ola de bruma, la fundición del dios, la órbita de los ojos y su carga salen del reloj de la fase, así que se ven iguales en todas las máquinas; la Ira son proyectiles, que el juego sincroniza solos. La ley del aro y **el techo de daño** corren en la máquina de cada jugador sobre su propio jugador (`ModifyHurt` es local; en el servidor, el daño de verdad lo calcula quien manda). **El reloj de la bruma se pisó en cada máquina**: cada cliente mira su propio combate (los enemigos que tiene a menos de 3000 px) y congela su propio paisaje; en un servidor dedicado, el reloj se pisa en el mundo y en cada cliente por igual.

## 12. Los archivos de la casa

- `AethonMod/Content/NPCs/AethonSelladoDefinitivo.cs` — las diez fases (ahora 2220 t), el grito y sus ondas, el aro y sus constantes, la carga de los ojos, el hierro.
- `AethonMod/Content/NPCs/AethonSelladoDefinitivoBruma.cs` — las brumas del definitivo.
- `AethonMod/Content/NPCs/AethonSelladoDefinitivoDibujo.cs` — el dibujo de las figuras, el dios que se funde y las órbitas de los ojos.
- `AethonMod/Content/VFX/Libreria/AroDelUniverso.cs` — el pintor del aro.
- `AethonMod/Content/Systems/SalaDelUniverso.cs` — el velo fuera del círculo.
- `AethonMod/Content/Players/JugadorPresoDelDefinitivo.cs` — la ley del aro, el aprisionamiento, el arrastre de la atracción **y el techo de daño del 7 %**.
- `AethonMod/Content/VFX/Libreria/PerfilDeHaz.cs` — `IraDelUniverso()` (la Ira fundida con el contorno de universo).
- `AethonMod/Content/VFX/Libreria/ConductasDelUniverso.cs` — las tres conductas del universo, **ahora con la vuelta larga de 300 t, el barrido corto de 90 t y el estallido de 90**.
- `AethonMod/Content/VFX/Libreria/Efectos.Conducto.cs` — el conducto cerrado, **las estaciones del contorno en el filo real de la textura** y la matriz compartida con el cuerpo.
- `AethonMod/Content/Effects/CieloInteriorEterno.cs` — el paisaje del mundo interior, sus sombras, **el reloj de la bruma y las postales**.
- `AethonMod/Content/Effects/Bruma/EfectoDeBruma.cs` — la biblioteca de la bruma, **con el viento congelado y la deriva por capas**.
- `AethonMod/Content/Systems/SubmundoGrimorio.cs` — el mundo interior; **la bruma del velo separada para poder hornearla**.
- `tools/arnes_v6224/V6238.cs` — el banco del arnés que mide el ataque (75 comprobaciones).
- `tools/calc_bruma_v6238.py` — la cuenta geométrica del rendimiento de la bruma.
- `tools/repite_bancos_v6238.sh` — los ocho bancos sobre el binario entregado.

## 13. Cómo se midió: el banco DEFINITIVO238

Se lanza así, desde la raíz del repositorio:

```
bash tools/arnes_v6227.sh definitivo238 definitivo238 200
```

El banco baja la vida del dios al 66 % y comprueba que no nace nada; la baja al 33 % y espera a que el definitivo nazca solo; mide las diez fases de la línea de tiempo nueva, la atracción, el grito, el aro, la ley, los ojos, los barridos a su ritmo nuevo, la explosión, el grimorio y el aturdido; golpea de verdad al muñeco para medir el techo; pisó a mano el reloj de la bruma tick a tick; y tras el definitivo espera pasado el enfriamiento para comprobar que no nace un segundo. En total hace **75 comprobaciones** (la v6.237 hacía 56) y el binario final las pasa todas. Lo nuevo de la v6.238:

| Lo que se comprueba | Valor medido |
| --- | --- |
| La línea de tiempo nueva | 2220 t (37 s) · fases 150·150·150·565·235·445·150·45·210·120 |
| El catálogo de conductas | láser 300 · 90 · 90 · las vueltas cargan 60 · el estallido nace encendido |
| El barrido corto del cubo | enciende en el tick 400 (la vuelta larga terminó en el 370) |
| Las brumas de las figuras crecen con ellas | el cubo con su bruma de muerte plena en el 550 · el icosaedro aún muriendo entre brumas en el 410 |
| El contorno: las dos bandas gemelas | estaciones 0,42 · 0,4878 · **0,5556** · 0,6528 · 0,75 (y su espejo) |
| El contorno: la fuerza plena en el filo | 1/K = 0,5556 del semiancho, fuerza 1,00 arriba y abajo, 0,75 en las medias, 0 al nacer y al morir |
| El contorno centrado | la propiedad es, instrucción a instrucción, `Main.GameViewMatrix.NormalizedTransformationmatrix` — la misma del cuerpo |
| El giro a la mitad | vuelta larga: 216,0° en 180 t (1,2°/t) · barrido corto: 50° en 50 t (1°/t, al revés) |
| El techo de daño | de 500: un golpe de 200 deja 465 · uno de 20 deja 480 · con 9 de vida un golpe de 1 mata · a 3000 px del ancla el 200 deja 300 |
| La Ira sin techo | el golpe con fuente en el haz de la vuelta larga deja 300 de 500 |
| Las constantes del techo | porción 0,07 · techo 100 → 7 · 500 → 35 · 2000 → 140 · umbral 10 · la Ira exenta |
| El reloj de la bruma | nace con el del mundo · una pisada por tick · congelado en combate (reloj, viento, deriva y latido clavados) · retoma sin saltos · los saltos raros no desordenan |
| Hay combate | un enemigo a menos de 3000 px sí; a 3500 px, amistoso, que no cuenta o apagado, no |
| Las postales | 1080p 1,000 · 2K 0,790 · 4K 0,527 · en servidor sin tarjeta no se hornea ninguna |

Y lo que ya medía de antes, todo en verde: el 66 % deja 900 ticks sin nacer nada; el 33 % arranca el ataque solo; la atracción arrastra al muñeco; la ley del aro (respiro 72 px, alcance 2600 px, tirón del 20 %); la Ira hiere a 2500 px y no a 5000; los ojos cargan; la lluvia de runas; el grimorio y el 1 de vida; y tras el enfriamiento no nace un segundo.

## 14. Cómo probarlo en el juego

El arnés corre en un servidor sin ventana gráfica ni audio, así que mide la lógica y no los píxeles. Lo que hay que mirar a mano, en este orden:

1. **La Ira con su contorno.** Cuando cada figura brilla y el barrido se enciende, el universo debe verse **solo en los dos bordes del ataque**, pegado al borde real de la textura del plasma (ni dentro del cuerpo ni más allá de su falda), **sin un desfase vertical** respecto del ataque: donde nace el ataque, nace su contorno.
2. **El ritmo.** La vuelta larga debe tardar cinco segundos en dar la vuelta entera y el barrido corto segundo y medio en cruzar su cuarto de arco: ahora hay tiempo de esquivarlos andando.
3. **El techo de daño.** Dentro del aro, un golpe que antes te quitaba media vida ahora no puede quitarte más del 7 % de tu vida máxima (400 de vida → 28); las ondas del grito siguen quitando 11; y con menos de 10 de vida, cualquier golpe dentro del aro mata.
4. **La bruma quieta.** En el mundo interior, apenas empiece una pelea (cualquier enemigo a menos de 3000 px), todo el fondo — las bandas del cielo, el velo, el halo del sol — debe quedarse **quieto**, y al terminar la pelea volver a moverse desde donde se quedó, sin salto. La tinta, los tentáculos y los efectos de los ataques siguen moviéndose.
5. **El rendimiento.** En combate, el paisaje debe notarse más ligero (a 1080p la bruma del fondo pasa de mezclar 75 pantallas por fotograma a dos).
6. **Lo de siempre**: el grito y sus ondas, la ola de bruma y el aro, la cámara que vuelve al jugador, la ley del aro, el dios que se funde en bruma, las sombras del paisaje y el Arsenal.

## 15. Lo que sigue igual a propósito y lo que se decidió

- **El daño de la Ira no cambió.** La carta lo pidió explícito: el techo es para todo lo demás. El golpe del haz del universo sigue siendo el de siempre (y su interruptor `LaIraDelUniversoHiereComoSiempre` queda a mano).
- **«Vida total en ese momento» es la vida máxima** (`statLifeMax2`), no la corriente. La otra lectura (el 7 % de la vida que le queda) apretaría el cerco hasta la muerte; si se prefiere, es una constante.
- **El techo solo rige dentro del aro.** El aro muere 30 ticks después del estallido, así que el grimorio (que deja al jugador en 1) y el aturdido están fuera: la partida sigue pudiendo acabarse como siempre en sus fases finales.
- **El estallido no se tocó**: sus cuatro haces giran igual que en la v6.237 (el banco mide sus 90 ticks).
- **La congelación no alcanza a la devoración del faro** ni al revelado: son gestos, no paisaje.
- **El rendimiento es una cuenta geométrica**, no una medición: este entorno no tiene tarjeta gráfica. Los números de la sección 9 salen de las fórmulas del código; medirlos de verdad toca al juego.
