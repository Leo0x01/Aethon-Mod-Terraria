# v6.238 — LA IRA DEL UNIVERSO EN EL FILO DE LA TEXTURA, EL GIRO A LA MITAD, EL TECHO DE DAÑO DEL ARO Y LA BRUMA CONGELADA

**El ataque de ira con el shader de universo quedó remodelado para que el ataque y su contorno calcen.** El plasma de la Ira se apaga con una caída de potencia 1,8: la textura termina exactamente a **1/1,8 = 55,6 % del semiancho del conducto**, y ahí — ni dentro del cuerpo ni más allá de su falda — cae ahora la fuerza máxima del contorno de universo. Son dos bandas gemelas, una a cada lado, que nacen dentro del plasma al 42 %, hacen su fuerza plena **en el filo real de la textura** y mueren en su falda al 75 %. Y el centrado ya no es una coincidencia: el contorno llega a pantalla por **la misma matriz que el sombreador del cuerpo** — no hay dos dibujos que hacer casar, hay uno medido dos veces. El contorno nace y muere fundido, con su fuerza en rampa (0 · 0,75 · 1 · 0,75 · 0): el universo abraza al plasma.

**El giro, a la mitad.** La vuelta larga da ahora los 360° en **5 segundos** (1,2° por tick; antes 2,4) y el barrido corto sus 90° en **1,5 segundos** (1° por tick; antes 2): hay tiempo de esquivarlos andando. Las figuras crecen para darles cabida sin recortar su carga — el cubo pasa a 565 ticks, el dodecaedro a 235 y el icosaedro a 445 — y el ataque completo dura ahora **37 segundos**. El estallido no cambia.

**El techo de daño del aro.** Mientras el jugador esté encerrado en el aro del universo, ningún golpe le quita más que el **7 % de su vida máxima del momento** (500 de vida → 35 como máximo; los golpes más suaves siguen quitando lo suyo), y **con menos de 10 puntos de vida cualquier golpe lo mata**. El daño del ataque de ira con shader queda **exactamente igual**: hiere con su daño de siempre. El aro muere 30 ticks después del estallido, así que el grimorio (que deja al jugador en 1 de vida) y la fase aturdida no están bajo el techo.

**La bruma del fondo se congela en combate.** El paisaje del mundo interior tiene ahora reloj propio: mientras haya un enemigo vivo a menos de 3000 px del jugador, todo el fondo — las bandas del cielo, el velo, el halo del sol, los penachos y las brumas del mundo — **se queda quieto**, y al terminar la pelea retoma desde donde se quedó, sin saltos. Un paisaje congelado se puede hornear: las dos capas más caras se dibujan una sola vez en dos postales y desde entonces cada fotograma es un blit. A 1080p, la bruma del fondo pasa de mezclar **75 pantallas por fotograma a dos** (un 97 % menos; la cuenta geométrica está en `tools/calc_bruma_v6238.py`). Los tentáculos, los recuerdos, la tinta y los efectos de los ataques siguen vivos.

## ESTADO — 20 de diciembre de 2026

**Compilación:** `Compilation finished with 0 errors and 0 warnings` (versión 6.238).

**El binario:** md5 `824e543ef61389585ed13d006af87cae`.

**El arnés:** los ocho bancos de la casa quedaron en verde sobre este binario, sin excepciones ajenas a la sonda. El banco del ataque definitivo (ahora `definitivo238`) pasó sus **75 comprobaciones** (eran 56): la línea de tiempo nueva (2220 t), las estaciones del contorno y su fuerza plena en el filo, la matriz compartida con el cuerpo (leída instrucción a instrucción, porque el servidor del arnés no tiene ventana), el giro medido sobre el rumbo real de los haces (216,0° en 180 ticks la vuelta larga; 50° en 50 el barrido corto), el techo de daño con golpes de verdad (`Player.Hurt`), el reloj de la bruma pisado tick a tick, la consulta de combate y las postales. Los otros siete bancos (`figuras233`, `recuerdo222`, `guardado`, `vidadios`, `red`, `vacio` y `densidad`) también quedaron en verde.

**Auditorías:** texturas 0 fallos · paridad de localización 0 fallos.

**Lo que el arnés no puede ver:** este sandbox no tiene gráficos ni audio. Que el contorno calce a la vista, el ritmo de los barridos, el aspecto de la bruma quieta y el rendimiento real hay que verlos en el juego; la lista está en `ATAQUE-DEFINITIVO-v6.238.md`, sección 14.
