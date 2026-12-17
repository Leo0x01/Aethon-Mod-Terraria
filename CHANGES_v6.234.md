# v6.234 — LOS CAMBIOS

Compilada con **0 errores y 0 advertencias**. El binario que se entrega (md5 `8d24e7a96645bf6866d9d53ac234380e`, 40 274 205 bytes) pasó siete de los ocho bancos del arnés de la casa; el octavo (`densidad`) pasó sobre la compilación inmediatamente anterior, que solo se diferencia en los dos nombres de proyectil de la sección 4. El ataque definitivo tiene su documento técnico aparte, con la línea de tiempo exacta y los valores medidos: `ATAQUE-DEFINITIVO-v6.234.md`.

La carta de esta versión trajo tres puntos: la estrella del libro no seguía al cursor, el daño de la Ira no llegaba a los bordes del haz, y la Ira de un Ser Exterior de Aethon Sellado debía ser un **ataque definitivo** con las geometrías y una animación propia. La especificación mejorada que llegó después se adaptó a las herramientas del mod y se midió con un banco propio.

## 1. La estrella del libro obedece al cursor
La inteligencia del grimorio («Seguir al cursor», que se elige en el altar y se abre al despertar 120) manda ahora sobre la estrella básica. El guía de proyectiles (`TrioGuiado`) solo abrazaba proyectiles «friendly» y la estrella del libro nace sin esa marca a propósito (su daño es 100 % manual), así que quedaba suelta; además su propia IA seguía cazando a la presa y peleaba contra el puntero. Ahora el guía deja pasar a la estrella del libro, la estrella deja de cazar mientras vuela al cursor (le pregunta el albedrío a su guía) y el puntero manda.

## 2. El daño de la Ira llega a los bordes del haz
Una sola regla para el haz del grimorio (`ActividadDelLaser`: una curva para las siete capas y para la colisión):
- el daño cubre el **cuerpo entero** del plasma que se dibuja (el 100 % del semiancho de la tira; la v6.233 lo había recortado al 60 %);
- sin holguras: el haz hiere a la caja del enemigo que **lo toca** (la caja proyectada sobre los ejes del haz), no al centro ni a un círculo holgado;
- el largo que hiere es el mismo con el que se dibuja.

**La Ira que lanza el dios se dejó como estaba a propósito.** La regla nueva vale para el haz del grimorio, que es el que dispara el jugador. El rayo del dios sigue la decisión de la v6.222: dibuja un conducto enorme y hiere con un cono estrecho (0,28 radianes de semiancho) para que se pueda esquivar. El banco `densidad` lo volvió a medir sobre esta versión: alcanza 4569 px sobre su eje y fuera del cono no hiere. Si se quiere que ese rayo también hiera hasta sus bordes, basta con poner su `SemianguloDeColision` en 0 (la librería hiere entonces con la silueta que dibuja), pero el ataque se vuelve mucho más difícil de esquivar.

## 3. EL ATAQUE DEFINITIVO DE AETHON SELLADO
La Ira de un Ser Exterior ya no es un rayo suelto al cambiar de fase: es **un ataque definitivo de diez fases** (`AethonSelladoDefinitivo.cs`), con las tres geometrías dentro. Sale al cruzar el **66 %** y el **33 %** de la vida, **como máximo dos por pelea** y con **1500 ticks (25 s) de enfriamiento** entre el final de uno y el nacimiento del siguiente; si el segundo toca antes de cumplirse, espera su hueco. La Ira suelta del umbral y las dos Iras del rebaño murieron.

| Fase | Ticks del ataque | Duración | Lo que pasa |
| --- | --- | --- | --- |
| Preparación | 0 – 89 | 90 t | El dios se coloca en el centro; la cámara queda fija en él. |
| Cerco | 90 – 149 | 60 t | Cuatro haces nacen en los bordes de la pantalla y encierran al jugador (no puede salir del rectángulo). |
| Ojos | 150 – 299 | 150 t | Los once ojos miran hacia abajo, disparan sus rayos y ensamblan el cubo desde seis caras sueltas; hieren donde convergen. |
| Cubo | 300 – 669 | 370 t | La figura rota en el centro, Aethon se oculta detrás y llueven runas en órbita horaria; el cubo brilla, hace la vuelta larga horaria (360° en 150 t) y el barrido corto al revés (90° en 45 t), e implosiona. |
| Dodecaedro | 670 – 859 | 190 t | Nace, brilla, hace **solo** el barrido corto al revés e implosiona. |
| Icosaedro | 860 – 1154 | 295 t | Nace, brilla, hace la vuelta larga horaria y **no** hace el barrido corto; implosiona con violencia. |
| Explosión | 1155 – 1304 | 150 t | Al empezar salen cuatro haces especiales que giran dos a dos en sentidos opuestos; a los 90 t estalla del todo, salen dos frentes de onda expansiva y desaparecen todos los haces y runas. |
| Cámara | 1305 – 1349 | 45 t | La cámara vuelve a la normalidad. |
| Grimorio | 1350 – 1559 | 210 t | El grimorio persigue al jugador, las sombras de la página lo aprisionan y le lanza una Ira que lo deja en 1 de vida (nunca lo mata). |
| Aturdido | 1560 – 1679 | 120 t | Los 2 segundos de la carta: el dios vuelve a sangrar y luego sigue la coreografía normal. |

Cada fase dura exactamente su constante (el reloj de cada fase va de 0 a duración − 1): el definitivo completo dura **1680 ticks (28 segundos)**.

- **El haz nuevo — el Barrido del Universo** (`VFX/Libreria/ConductasDelUniverso.cs`): su fondo es el mismo universo de las caras de las figuras (el espacio y las estrellas, con su paralaje), pintado por `Efectos.Conducto.CapaUniverso`. Son cuatro conductas: la vuelta larga, la vuelta corta, el cerco y el estallido.
- **La lluvia**: `RunaOrbitanteDelSelloProyectil`, runas del sello que giran en sentido horario alejándose del centro (una tanda de tres cada 6 t).
- **La Ira final** (`HazDeLaSentenciaFinalProyectil`): se dibuja como la Ira del dios pero no puede herir (al jugador ya lo dejó en 1 de vida el encendido).
- **El jugador preso** (`Players/JugadorPresoDelDefinitivo.cs`): mientras viven los haces del cerco no sale del rectángulo, y durante el aprisionamiento apenas se mueve.
- **En red**: la fase, el reloj, los usos, el ancla, el cerco y la sentencia pendiente viajan en `SendExtraAI`; los clientes guardan el daño de contacto del dios y lo devuelven al acabar (el daño de contacto no viaja en la red de Terraria).
- **El dios es de hierro** durante todo el definitivo; solo aturdido vuelve a recibir daño.

### Lo que corrigió el arnés al medirlo
- **El cerco se escapaba.** La condición que enciende la regla del preso miraba el reloj de la fase en curso y apagaba el muro a los 90 ticks de cada fase: el jugador podía salir en mitad de las figuras. Ahora el cerco encierra desde que nacen sus haces hasta que estallan (1155 t).
- **Las dos entradas no eran iguales.** El definitivo que arrancaba al cruzar un umbral dejaba el reloj de su primera fase en −1 durante un tick; el que nacía al cumplirse el enfriamiento corría la fase en ese mismo tick. Ahora las dos entradas hacen lo mismo y el reloj nace en 0.
- **El banco `densidad` no cerraba.** Su red de tiempo tenía los segundos multiplicados por 60 dos veces y nunca disparaba: lanzado con poco tiempo, el arnés lo cerraba a mitad de la fase 3 sin veredicto. Ahora cierra 30 s antes del final y se lanza con 240 s.

### Lo que midió el arnés sobre el binario entregado
| Banco | Comprobaciones | Resultado |
| --- | --- | --- |
| `definitivo234` (el ataque definitivo) | 50 | BIEN 50 · MAL 0 |
| `figuras233` (las figuras del Arsenal y el linaje del muñeco) | 44 | BIEN 44 · MAL 0 |
| `recuerdo222` (los seis haces nuevos del jefe Aethon Recuerdo) | 23 | BIEN 23 · MAL 0 |
| `densidad` (las letras por ataque y el haz del dios) | 19 | BIEN 19 · MAL 0, sobre la compilación anterior a los dos nombres de la sección 4 |
| `guardado` (lo guardado vuelve íntegro) | 17 | BIEN 17 · MAL 0 |
| `red` (lo escrito es lo leído) | 11 | BIEN 11 · MAL 0 |
| `vacio` (el banco sin mundo, de la v6.217) | 5 | BIEN 5 · MAL 0 |
| `vidadios` (el incremento del grimorio en la vida del dios) | 3 | BIEN 3 · MAL 0 |

Los valores del definitivo: el primer ataque nace 32 t después de bajar la vida al 66 %; las diez fases duran 90·60·150·370·190·295·150·45·210·120 t; el cerco son 4 haces vivos hasta el estallido; los rayos de los ojos dejan al muñeco de 100 a 3 de vida; nacen 396 runas (75 a la vez como máximo); hay 2 vueltas largas y 2 barridos cortos; la explosión gira +2/−2; la Ira final vive 171 t sin herir; el jugador queda en 1 de vida sin morir; el grimorio aprisiona 110 t; el segundo ataque nace con un margen exacto de 1500 t; no nace un tercero.

## 4. Los textos
El compilador añadió el nombre de los dos proyectiles nuevos (la runa orbitante del sello y el haz de la sentencia final) solo en inglés. Se dieron de alta en los dos idiomas y la paridad de localización quedó en 0 fallos.
