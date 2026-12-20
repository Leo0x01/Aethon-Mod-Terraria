# v6.237 — LOS CAMBIOS

La carta trajo cinco peticiones: un **límite circular** para el ataque definitivo de Aethon Sellado, creado por **un grito del jefe** con ondas y bruma (aprendiendo del jefe de referencia que se indicó, pero con el shader de universo de la casa); **un solo ataque** de Ira con el shader de universo en su contorno, que llegue más allá del límite; la **cámara** centrada solo mientras se crea el límite; el **Arsenal del Grimorio** con armas mágicas consagradas y su mensaje corregido; y las **sombras del paisaje** del mundo interior ligadas a los jefes devorados. Todo está implementado, compilado con 0 errores y 0 avisos, y medido por el arnés sobre el binario que se entrega.

El ataque sigue durando lo mismo (1830 ticks, 30,5 segundos). Lo que en la v6.236 eran dos fases —la preparación (90 ticks) y el cerco (60)— ahora es una sola: **el grito** (150 ticks). Son diez fases en vez de once.

## 1. El aro del universo, nacido del grito

### Qué estaba mal

- **Los muros eran pequeños**: la sala era un rectángulo del 84 % de la mitad de la pantalla (entre 820 × 460 y 1000 × 560 px), y el jugador lo tenía siempre encima.
- **El jefe y la cámara no quedaban bien centrados** dentro del cuadrado que formaban los muros.
- **La cámara se quedaba fija durante casi todo el ataque**: solo volvía al jugador en la fase de cámara, ya entrada la segunda mitad.
- **El límite aparecía sin aviso**: cuatro muros que corrían desde sus esquinas.

### Lo que hay ahora

- **El grito** (150 ticks). El dios queda clavado en su sitio y grita: tiembla la pantalla, hay un destello dorado y salen **tres ondas expansivas** (en los ticks 10, 40 y 70) que avanzan a 60 px por tick hasta los 2600 px.
- **Las ondas hacen 11 de daño cada una y nunca matan.** Con 12 o más de vida quitan 11 (de 12 se pasa a 1); con menos de 12 hacen 0. El golpe va directo a la vida, sin pasar por el cálculo de daño del juego, para que nada pueda convertirlo en un golpe mortal.
- **La ola de bruma.** Del centro del jefe sale una bruma densa cuyo frente crece hasta los 2600 px —más allá de los bordes de la pantalla— en 110 ticks, y se disipa en los 40 siguientes.
- **El aro** (`AroDelUniverso`, nuevo). Cuando el frente de bruma pasa por los 2000 px nace, fundido desde cero, un aro circular de **2000 px de radio** centrado en el jefe. Se pinta en cuatro pasadas con el shader de universo de la casa: la noche (que oscurece el mundo bajo la banda), la luz del espacio, las estrellas y dos bordes dorados. **Fuera del aro, un velo cubre el mundo** con la tinta oscura de la casa, con un degradado de 240 px.
- **El aro no hiere: solo detiene.** Hieren las ondas del grito y la Ira.
- **La cámara y el aprisionamiento.** La cámara está sujeta al jefe desde que arranca el ataque; las sombras de la página tienen al jugador aprisionado mientras nace el aro. En el **tick 120 del grito** —el aro ya está entero y las ondas han pasado— el jefe suelta al jugador y **la cámara vuelve a ser del jugador**. Con las figuras, la cámara ya es del jugador.
- **La ley del aro**, para cada jugador en su propia máquina:
  - **alcance de 2600 px** desde el jefe: quien reaparece en su cama no queda enganchado;
  - **quien queda fuera entra arrastrado**, no teletransportado: el 20 % de lo que le sobra cada tick, entre 8 y 64 px, y pierde la mitad de su velocidad de fuga;
  - **el aro es de verdad**: pegado a él el jugador no pasa (su centro queda a 72 px por dentro del eje), la velocidad que lo llevaba hacia fuera muere ahí, y en el roce saltan cinco chispas doradas con un temblor pequeño;
  - **los bordes dorados arden** mientras alguien anda fuera.
- **El aro se apaga** tras el estallido final, fundido en 30 ticks.

## 2. El estudio: cómo encierra el jefe de referencia

Se leyó la fuente pública del mod indicado, solo para aprender. **Ninguna línea de su código ni ninguno de sus nombres entra en el mod**: la técnica se reescribió desde cero con el estilo de la casa.

| Mod (licencia) | Archivo leído | La técnica |
| --- | --- | --- |
| Fargo's Souls Mod (MIT) | [`WallofFlesh.cs`](https://github.com/Fargo-Team/FargosSoulsMod/blob/master/Content/Bosses/VanillaEternity/WallofFlesh.cs) | El límite es **un círculo alrededor del jefe**. Cada 16 ticks, si el jugador de esa máquina está a una distancia del jefe entre 2000 y 2800 px, recibe durante 10 ticks el estado «La Lengua» del juego, que le bloquea el movimiento. Alrededor del jefe se dibuja un anillo de luz de 2000 px de radio, con un sombreado propio y una textura de ruido ondulado. |

| Lección | Cómo vive en Aethon |
| --- | --- |
| El límite es un círculo alrededor del jefe | El aro: 2000 px de radio, centrado en el jefe. |
| Se sujeta a quien se aleja demasiado, no a todos | La ley del aro solo alcanza a menos de 2600 px del jefe. |
| El círculo se ve | El aro lleva el universo de la casa: noche, espacio, estrellas y bordes dorados. |
| El límite nace con el jefe | El aro nace del grito y de la ola de bruma, y se apaga tras el estallido. |

Lo que **no** se copió: el estado que congela al jugador en seco (aquí la ley lo arrastra hacia el centro con una fuerza y lo detiene en el aro); y allí el anillo es solo dibujo, mientras que aquí el aro **es** el límite y lleva su ley.

## 3. La Ira fundida con el shader de universo

### Qué estaba mal

- **La estela y la Ira se veían como dos ataques.** El barrido de la v6.236 se dibujaba con dos capas separadas: una ventana de universo por debajo de toda la luz y, encima, el cuerpo de plasma de la estela.
- **Nacían en sitios distintos**: el haz salía del centro de la figura, pero la ventana de universo se dibujaba corrida hacia abajo.
- **No llegaba a los bordes** del recinto.

### Lo que hay ahora

Los barridos, el estallido y los cuatro haces de la explosión disparan **un solo perfil de haz**, `PerfilDeHaz.IraDelUniverso()`:

| | Estela de la v6.236 | Ira del universo (v6.237) |
| --- | --- | --- |
| Qué es | Un perfil propio de estela | **La Ira entera de un Ser Exterior**, con su cono, su plasma, su alma, su núcleo, sus runas y su polvo |
| El universo | Una ventana por debajo de toda la luz | **Solo en el contorno del haz**: dos bandas de estrellas en sus bordes |
| Dónde nace | El haz en el centro de la figura; la ventana, corrida | **El centro exacto de la figura**, para el haz y su contorno |
| Alcance | El del recinto | **Hiere hasta 4560 px** del centro: 2,28 veces el radio del aro |
| El golpe | El del perfil de estela | El del cono del dios: 16° a cada lado, hasta el 76 % del conducto |

El banco midió que la Ira hiere a 1900 y a 2500 px del centro —fuera del aro, que está a 2000— y ya no a 5000. La Ira final del grimorio sigue siendo la clásica y sigue sin herir.

## 4. El dios se funde en bruma y los ojos se quedan alrededor

### Qué estaba mal

- El dios se **escondía detrás de la figura**: seguía dibujado, tapado solo por el orden de dibujo.
- Los **ojos** giraban en la órbita del dios y no tenían relación con la geometría.
- **No había brumas**: las figuras se creaban y cambiaban sin transición alguna.

### Lo que hay ahora

- **El dios se funde en bruma** entre los ticks 30 y 60 de la fase de los ojos, mientras el cubo nace bajo él. Permanece hundido mientras viven las figuras, y la bruma lo entrega de nuevo en la fase de cámara.
- **Los ojos rodean la geometría**: su órbita pasa, fundida, de 92 a 180 px del centro (el cubo mide 122,8 px de circunradio), y son **ellos los que cargan el ataque**: mientras viven las figuras miran al centro de la figura y sus rayos corren hasta ella.
- **Cada cambio es una bruma**: la ola del grito, el dios que se funde, cada figura que nace y muere entre brumas, el estallido y el regreso del dios.

## 5. El Arsenal del Grimorio: solo armas mágicas consagradas

### Qué estaba mal

- El mensaje decía «asíéntale armas mágicas desde el altar».
- **Sonaba muchas veces**: hasta tres por disparo, y sin mirar el nivel de despertar.
- **Las tres figuras de la casa entraban sin consagrar.**

### Lo que hay ahora

- El mensaje del Arsenal vacío dice **«El Arsenal del Grimorio está vacío — vincula armas mágicas desde el altar»** (en inglés: *The Grimoire's Arsenal is empty — bind magic weapons to it at the altar*).
- **Solo entran armas mágicas consagradas.** Una mágica sin consagrar no entra, y el altar explica por qué: «Esa arma no está consagrada — conságala primero en el altar de la ofrenda para poder vincularla al Arsenal del Grimorio». Una consagrada que no es mágica tampoco entra. Las tres figuras solares siguen la regla común: hay que consagrarlas primero, y su descripción lo dice («Conságralo en el altar y vínculalo al Arsenal del Grimorio»).
- **El aviso suena una sola vez por partida y solo desde el despertar 40**, que es cuando se abre la primera ranura: al 39 calla; al 40 suena una vez; el disparo siguiente ya no lo repite. La voz vuelve a nacer al entrar en un mundo y al salir de él.
- Los avisos de las tres ranuras dicen «vincula» en vez de «asienta».

## 6. Las sombras del paisaje del mundo interior

### Qué estaba mal

Las sombras del fondo dependían solo del nivel de despertar: de una en el nivel 0 a once en el 120.

### Lo que hay ahora

- **Una sombra por cada jefe devorado** por el grimorio (cada tipo cuenta una vez) **más una por cada 20 niveles de despertar** completos.
- **Nunca menos de una** y nunca más de **33** (el techo de seguridad de la casa).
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

## 7. Lo que destapó el banco y se arregló en el mod

El banco nuevo del definitivo encontró **tres defectos de verdad en el mod**, los tres arreglados con una línea:

1. **El aro parpadeaba un tick en cada cambio de fase**: en el tick de transición su presencia caía a cero. Ahora conserva la presencia con la que terminó la fase anterior: entero desde los ojos hasta el estallido, apagado desde la cámara.
2. **Al nacer el ataque, el dios era de hierro pero mantenía un tick su daño de contacto** (488). Ahora el hierro y el daño de contacto se ponen en el mismo tick.
3. **El aturdido arrancaba con un tick de hierro** (el dios no recibía daño en su primer tick aturdido). Ahora el hierro y el daño de contacto cambian en el mismo tick en que arranca la fase.

Lo demás que el banco marcó en rojo eran fallos del propio banco, y también se corrigieron: muestreos en un reloj que la fase nunca muestra, la lluvia de runas sin contarse cuando un hueco se reutiliza en el mismo tick, la ley probada fuera de su alcance de 2600 px, la ventana de carga de los ojos, el cono fundido comparado con el del dios, y el muñeco que regeneraba vida en mitad de la medición de las ondas.

## 8. Lo que midió el arnés

Sobre el binario que se entrega (md5 `9f429e1d32e90fbae12f811d7cd920ec`, compilado con 0 errores y 0 avisos):

| Banco | Comprobaciones | Resultado |
| --- | --- | --- |
| `definitivo237` (el ataque cinematográfico, con el aro, el grito y la Ira fundida) | 56 | BIEN 56 · MAL 0 |
| `figuras233` (las figuras del Arsenal, el linaje del muñeco y las sombras del paisaje) | 47 | BIEN 47 · MAL 0 |
| `recuerdo222` (los seis haces nuevos del jefe Aethon Recuerdo) | 23 | BIEN 23 · MAL 0 |
| `densidad` (las letras por ataque y el haz del dios) | 19 | BIEN 19 · MAL 0 |
| `guardado` (lo guardado vuelve íntegro) | 17 | BIEN 17 · MAL 0 |
| `red` (lo escrito es lo leído) | 11 | BIEN 11 · MAL 0 |
| `vacio` (el banco sin mundo, de la v6.217) | 5 | BIEN 5 · MAL 0 |
| `vidadios` (el incremento del grimorio en la vida del dios) | 3 | BIEN 3 · MAL 0 |

Sin ninguna excepción ajena a la sonda en el servidor. Auditorías: texturas 0 fallos · paridad de localización 0 fallos.

Los valores del definitivo sobre este binario: las diez fases duran 150·150·150·370·190·295·150·45·210·119 (el aturdido entrega su último tick a la vuelta a la coreografía normal); el grito hace nacer sus ondas en los ticks 10, 40 y 70, a 60 px por tick; las ondas llevan al muñeco de 100 a 89 de vida, con 11 de vida lo dejan en 11 y con 12 lo dejan en 1; el frente de bruma está en 2009 px en el tick 85 y en 2600 en el 110; el aro nace en el tick 85, está a la mitad en el 100 y entero en el 115; la cámara está sujeta y el jugador aprisionado los 120 primeros ticks del grito; la Ira fundida es un solo perfil, con el ancho del cono del dios (0,85) y el universo solo en el contorno, y hiere a 2500 px del centro y no a 5000; los ojos cargan 80·285·105·210·90 ticks; quien quedó 596 px fuera del aro entra arrastrado en 15 llamadas de la ley y queda clavado en la 16; a 2601 px del jefe la ley no toca al jugador y a 2599 lo arrastra; la atracción de las sombras arrastra al muñeco 89 ticks con 7 sombras vivas; la lluvia hace 396 runas con 75 a la vez; los barridos son dos vueltas largas y dos cortas; el grimorio aprisiona al muñeco 110 ticks; la Ira final vive 171 ticks sin herir; el jugador queda en 1 de vida; y pasado el enfriamiento no nace un segundo (usos 1).

El documento técnico del ataque, con el grito, el aro, su ley, el estudio, la línea de tiempo y qué mirar en el juego, es `ATAQUE-DEFINITIVO-v6.237.md`.
