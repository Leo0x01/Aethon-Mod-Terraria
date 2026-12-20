# v6.238 — LOS CAMBIOS

La carta trajo cuatro peticiones sobre el ataque definitivo de Aethon Sellado: **remodelar el contorno del shader de universo** de la Ira para que calcen, el ataque y su contorno («nace unos cuantos pixeles mas abajo», «esta demasiado abierto y no esta justamente en los bordes de la textura»); **el giro más lento**, «asi le da tiempo al jugador de esquivar»; **un techo de daño** mientras el jugador está encerrado en el aro (el 7 % de su vida total, con muerte por debajo de 10 de vida, y el daño de la Ira sin cambios); y **la bruma del fondo congelada en combate** para mejorar el rendimiento. Todo está implementado, compilado con 0 errores y 0 avisos, y medido por el arnés sobre el binario que se entrega.

El ataque pasa de 1830 a **2220 ticks (37 segundos)**: las figuras crecen para dar cabida a los barridos nuevos.

## 1. La Ira del universo remodelada: el contorno en el filo real

### Qué estaba mal

- **El contorno nacía unos píxeles más abajo que el ataque**: el cuerpo del conducto llegaba a pantalla con el sombreador propio de la casa y el contorno con otra cuenta propia — dos caminos, dos desfases.
- **Estaba demasiado abierto**: la banda de universo empezaba en el eje mismo del haz, cubriendo el plasma por dentro en vez de bordearlo.

### Lo que hay ahora

- **Dos bandas gemelas, una a cada lado del cuerpo**, cada una con cinco estaciones medidas como fracción del semiancho del conducto: nace dentro del plasma al **42 %**, hace su fuerza máxima **EXACTAMENTE en el filo de la textura — el 55,6 % (1/1,8), donde el plasma se apaga** — y muere en su falda al **75 %**. La fuerza sube y baja en rampa (0 · 0,75 · 1 · 0,75 · 0): el universo abraza al plasma sin un borde duro.
- **El centrado ya no es una coincidencia**: el contorno llega a pantalla por **la misma matriz que el sombreador del cuerpo** (`TransformacionAlPantalla`, la vista de vanilla), y sus vértices son los mismos puntos de la polilínea del cuerpo, desplazados a lo ancho según su estación. No hay dos dibujos que hacer casar: hay uno, medido dos veces. El banco lo comprobó leyendo la propiedad instrucción a instrucción (el servidor del arnés no tiene ventana y no puede evaluar la matriz).

## 2. El giro a la mitad

### Qué estaba mal

La vuelta larga daba los 360° en 150 ticks (2,4° por tick) y el barrido corto sus 90° en 45 (2° por tick): «hace un giro muy rapido, debe ser mas lento, asi le da tiempo al jugador de esquivar».

### Lo que hay ahora

| Barrido | Antes | Ahora | El banco midió |
| --- | --- | --- | --- |
| Vuelta larga (360° horarios) | 150 t (2,4°/t) | **300 t · 1,2°/t (5 s)** | 216,0° en los 180 ticks centrales |
| Barrido corto (90° al revés) | 45 t (2°/t) | **90 t · 1°/t (1,5 s)** | 50° en 50 ticks |

Las figuras crecen para que los barridos quepan sin recortar su carga de 60 ticks: **el cubo pasa de 370 a 565, el dodecaedro de 190 a 235 y el icosaedro de 295 a 445**. El barrido corto del cubo enciende ahora en el tick 400 de su fase (antes 250), a los 30 ticks de reposo de acabar la vuelta larga. Las brumas de cada figura crecen con ellas (la bruma de la muerte del cubo está plena en su tick 550; la del icosaedro sigue muriendo en su 410). El estallido no cambia.

## 3. El techo de daño del aro

### La letra

«en toda esa tanda de ataques y mientras el jugador este encerrado en el aro del universo, todo el daño que recibe se reduce a un 7% de su vida total en ese momento, aunque cualquier ataque lo matara si tiene menos de 10 puntos de vida, el daño del ataque de ira con shader se debe mantener igual sin cambios».

### Lo que hay ahora

Vive en `JugadorPresoDelDefinitivo.ModifyHurt` y rige solo mientras el aro vive y el jugador está dentro de su alcance:

- **Ningún golpe quita más del 7 % de la vida máxima del momento** (`PorcionDeVidaDelTecho = 0.07` sobre `statLifeMax2`, mínimo 1): 100 → 7 · 400 → 28 · 500 → 35 · 600 → 42 · 2000 → 140. Es un **máximo**: un golpe que ya quitaba menos (las ondas del grito, sus 11) sigue quitando exactamente lo suyo.
- **Con menos de 10 de vida, cualquier golpe dentro del aro mata** (`VidaBajoLaCualTodoMata = 10`).
- **La Ira queda fuera**: el golpe cuya fuente es un haz con el perfil del universo (la vuelta larga, el barrido corto y los haces del estallido) hiere con su daño de siempre (`LaIraDelUniversoHiereComoSiempre = true`).
- **El aro se apaga 30 ticks después del estallido**: el grimorio (que deja al jugador en 1 de vida) y la fase aturdida quedan fuera de la ley, igual que siempre.

Con golpes de verdad (`Player.Hurt`) sobre un muñeco de 500 de vida durante la fase del cubo: un golpe de 200 deja 465 (el techo son 35); uno de 20 deja 480 (los 20 suyos); con 9 de vida, un golpe de 1 mata; a 3000 px del ancla (fuera de la ley) el golpe de 200 deja 300; y el golpe con fuente en el haz de la Ira deja 300 — sin techo.

**Cómo se leyó la carta**: «vida total en ese momento» es la vida **máxima** del personaje (`statLifeMax2`), no la corriente — es «la vida total» y no cambia a mitad de pelea. La otra lectura (el 7 % de la vida restante) apretaría el cerco hasta la muerte; si se prefiere, es una constante.

## 4. La bruma del fondo congelada en combate

### La letra

«como mejora de rendimiento toda la bruma de fondo en el mundo interior tiene que dejar de moverse, en el momento de un combate toda la bruma del fondo del paisaje del mundo interior debe congelarse, esto para mejorar el rendimiento».

### Lo que hay ahora

- **El reloj de la bruma** (`CieloInteriorEterno.RelojDeLaBruma`): pisado una vez por tick. Sin combate anda junto al reloj del mundo; **con combate** — algún enemigo vivo, no amistoso y de los que cuentan, a menos de **3000 px del jugador** — se para en seco, y con él el viento que lee la bruma, la deriva de la banda media y el latido del velo. Al acabar el combate retoma donde se quedó, sin saltos (ni en el reloj ni en la deriva). Los saltos raros del reloj del mundo (una carga del juego) no desordenan el de la bruma, y la vuelta de ese reloj cada hora se cuenta como el instante que dura.
- **Se congelan** las bandas del cielo, los penachos de las puntas de los tentáculos (la forma; siguen siguiendo a su punta), el halo del sol interior, los zarcillos del cielo, la bruma del velo y las brumas del mundo (columnas, zarcillos del jugador y el anillo reactivo). **Siguen vivos** los tentáculos, los recuerdos, la tinta, los destellos del revelado y los efectos de los ataques. La devoración del faro no se toca: es un trago, no un paisaje.
- **Las postales**: al congelarse, las dos capas más caras — las bandas del cielo y la bruma del velo — se **hornean una vez** en dos render objetivos (fuera del dibujo, solo con el back buffer libre) y desde entonces cada fotograma es **un solo blit por capa**. Nunca pesan más que una pantalla de 1080p (2K al 79 %, 4K al 53 %). En un servidor no se hornea nada; si el horneado falla, la bruma se dibuja en vivo cinco segundos y reintenta. Al cambiar el tamaño de la ventana, se rehornean.
- **La cuenta** (`tools/calc_bruma_v6238.py`, geométrica — este sandbox no tiene tarjeta para medir):

| Pantalla | Antes (en vivo, por fotograma) | Después (2 blits) | Ahorro |
| --- | --- | --- | --- |
| 1280×720 | 82,9 Mpx · 456 quads | 1,8 Mpx · 2 quads | 97,8 % |
| 1920×1080 | 155,5 Mpx · 456 quads | 4,1 Mpx · 2 quads | 97,3 % |
| 2560×1440 | 251,1 Mpx · 456 quads | 4,6 Mpx · 2 quads | 98,2 % |
| 3840×2160 | 511,2 Mpx · 456 quads | 4,6 Mpx · 2 quads | 99,1 % |

A 1080p son 75 pantallas de bruma que se mezclaban cada fotograma; ahora dos. El horneado cuesta una sola vez al congelarse.

## 5. Lo que destapó el banco y se arregló

El banco nuevo del definitivo no encontró esta vez defectos en el mod: los cuatro cambios pasaron a la primera. Lo que el banco marcó en rojo durante su puesta a punto eran fallos del propio banco (el ángulo de la vuelta larga envuelto a −144°, la simetría del contorno emparejada al revés, un tick gastado por la deduplicación del reloj, el propio dios de la corrida contando como combate en la prueba negativa, y la vista de vanilla nula en un servidor sin ventana, que obligó a leer la matriz instrucción a instrucción), y todos se corrigieron en el banco.

## 6. Lo que midió el arnés

Sobre el binario que se entrega (md5 `824e543ef61389585ed13d006af87cae`, compilado con 0 errores y 0 avisos):

| Banco | Comprobaciones | Resultado |
| --- | --- | --- |
| `definitivo238` (el ataque cinematográfico: el contorno, el giro a la mitad, el techo de daño y la bruma congelada) | 75 | BIEN 75 · MAL 0 |
| `figuras233` (las figuras del Arsenal, el linaje del muñeco y las sombras del paisaje) | 47 | BIEN 47 · MAL 0 |
| `recuerdo222` (los seis haces nuevos del jefe Aethon Recuerdo) | 23 | BIEN 23 · MAL 0 |
| `guardado` (lo guardado vuelve íntegro) | 17 | BIEN 17 · MAL 0 |
| `vidadios` (el incremento del grimorio en la vida del dios) | 3 | BIEN 3 · MAL 0 |
| `red` (lo escrito es lo leído) | 11 | BIEN 11 · MAL 0 |
| `vacio` (el banco sin mundo, de la v6.217) | 5 | BIEN 5 · MAL 0 |
| `densidad` (las letras por ataque y el haz del dios) | 19 | BIEN 19 · MAL 0 |

Sin ninguna excepción ajena a la sonda en el servidor. Auditorías: texturas 0 fallos · paridad de localización 0 fallos.

Los valores del definitivo sobre este binario: las diez fases duran 150·150·150·565·235·445·150·45·210·120 (2220 t = 37 s); el catálogo trae el láser de la vuelta larga a 300 y el del barrido corto a 90; el barrido corto del cubo enciende en el 400; el contorno mide sus estaciones 0,42 · 0,4878 · **0,5556** · 0,6528 · 0,75 con la fuerza plena en el filo y su espejo abajo, y llega a pantalla por la misma matriz que el cuerpo; la vuelta larga gira 216,0° en los 180 ticks centrales (1,2° por tick) y el barrido corto 50° en 50 (1° por tick, al revés); el techo de daño, con golpes de verdad, deja 465 de un golpe de 200 sobre 500 (el techo son 35), los 20 suyos de uno de 20, mata con 9 de vida, no rige a 3000 px del ancla y no toca al golpe con fuente en el haz de la Ira; el reloj de la bruma nace con el del mundo, se clava durante el combate (reloj, viento, deriva y latido) y retoma sin saltos; hay combate con un enemigo a menos de 3000 px y no a 3500, ni amistoso, ni de los que no cuentan, ni apagado; las postales miden 1,000 · 0,790 · 0,527 y en un servidor sin tarjeta no se hornea ninguna; los ojos cargan 80 · 480 · 150 · 360 · 90; y tras el enfriamiento no nace un segundo (usos 1).

El documento técnico del ataque, con el contorno, el giro, el techo, la bruma congelada, la línea de tiempo y qué mirar en el juego, es `ATAQUE-DEFINITIVO-v6.238.md`.
