# INFORME DE CONTINUACIÓN — v6.238

## Estado
- Ramas `wip/v6.238` y `main` a la par con todo el código de la versión. Los cuatro puntos de la carta están implementados, medidos y documentados; ver `CHANGES_v6.238.md` y `ATAQUE-DEFINITIVO-v6.238.md`.
- Compila con 0 errores y 0 advertencias (versión 6.238 en `AethonMod/build.txt`).
- El binario entregado es el de md5 `824e543ef61389585ed13d006af87cae` (40.292.329 bytes). Sobre él, los ocho bancos de la casa quedaron en verde (el del definitivo con 75 comprobaciones), sin excepciones ajenas a la sonda.
- **Release**: se publica con `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.238 notas_v6.238.md`; el guion sube la rama, avanza `main`, mueve la etiqueta y vuelve a bajar el `.tmod` de GitHub para comparar su md5.

## Lo que se hizo
1. **El contorno de universo de la Ira rehecho** (`Efectos.Conducto.cs`): dos bandas gemelas con cinco estaciones por lado (`EstacionDelContorno`/`FuerzaDelContorno`), medidas como fracción del semiancho — nacen al 42 %, fuerza plena en **el filo real de la textura (1/K = 55,6 %; `KDelPlasma = 1.8`, `FiloDelCuerpo = 1/K`)** y mueren al 75 %, con la fuerza en rampa 0 · 0,75 · 1 · 0,75 · 0. El vértice de cada estación es el punto de la polilínea del cuerpo desplazado a lo ancho según su estación, y la capa de universo llega a pantalla por `TransformacionAlPantalla` — **la misma matriz que alimenta `uTransformMatrix` del sombreador del plasma**: un solo dibujo, medido dos veces.
2. **El giro a la mitad** (`ConductasDelUniverso.cs`: `Laser = 300f` la vuelta larga, `90f` el barrido corto; `AethonSelladoDefinitivo.cs`: `BARRIDO_LARGO = 300`, `FIG_BARRIDO_CORTO = 90`, figuras `DURACION_DEL_CUBO = 565`, `_DODECAEDRO = 235`, `_ICOSAEDRO = 445`, `EntraElBarridoCorto(cubo) = 400`). El ataque pasa de 1830 a 2220 ticks (37 s).
3. **El techo de daño del aro** (`JugadorPresoDelDefinitivo.cs`): `ModifyHurt` con `SetMaxDamage(TechoDeDaño(jugador))` — el 7 % de `statLifeMax2` (mínimo 1; 100 → 7 · 500 → 35 · 2000 → 140) —, muerte por debajo de 10 de vida (`VidaBajoLaCualTodoMata = 10`, el daño se levanta hasta el resto de la vida), la Ira del universo exenta (`LaIraDelUniversoHiereComoSiempre = true`, mirando la fuente del golpe) y todo solo mientras el aro vive y el jugador está dentro de su alcance. El aro sigue muriendo 30 ticks tras el estallido, así que el grimorio y el aturdido quedan fuera.
4. **La bruma congelada en combate** (`CieloInteriorEterno.cs`: el reloj de la bruma (`PisarElReloj`, `RelojDeLaBruma`, `VientoDeLaBruma`, `LatidoDeLaBruma`, `FaseDeLaDeriva`, `BrumaCongelada`, `ReiniciarElReloj`), `HayCombate` con `RadioDeCombate = 3000`; `EfectoDeBruma.cs`: `VientoCongelado` y la deriva por capas de `MistBand`; `SubmundoGrimorio.cs`: la bruma del velo separada en `DibujarLaBrumaDelVelo` y las brumas del mundo leyendo el reloj congelado): todo el paisaje del mundo interior se hiela mientras hay un enemigo vivo a menos de 3000 px del jugador y retoma sin saltos. Las dos capas más caras (las bandas del cielo y la bruma del velo) se hornean una vez en dos postales (`HornearLasPostales`, `PostalDeLasBandas`, `PostalDelVelo`, `EscalaDeLaPostal`) y desde entonces son un blit por capa; en 2K se reducen al 79 % y en 4K al 53 %, nunca pesan más de una pantalla de 1080p, y en un servidor sin tarjeta no se hornea nada.
5. **La cuenta del rendimiento** (`tools/calc_bruma_v6238.py`, nuevo): la geometría de verdad del código — 6 bocanillas por banda, 4 bocanillas y 3 racimos en el velo, el núcleo, el smear y los 14 sub-blobs del borde de cada bocanilla — da 155,5 Mpx mezclados por fotograma a 1080p antes y 4,1 Mpx después (un 97 % menos; 75 pantallas → 2). Es una cuenta geométrica, no una medición.
6. **El arnés**: el banco `definitivo238` (`tools/arnes_v6224/V6238.cs`, generado desde el de la v6.237 por `/home/z/my-project/scripts/crea_banco_v6238.py`) sustituye a `definitivo237` y pasa de 56 a **75 comprobaciones**: la línea de tiempo nueva, las estaciones y fuerzas del contorno, la matriz leída instrucción a instrucción, el giro medido sobre el rumbo real de los haces, el techo de daño con golpes de verdad, el reloj de la bruma pisado tick a tick, `HayCombate`, la escala de las postales y el resto de lo de siempre. `tools/repite_bancos_v6238.sh` corre los ocho bancos seguidos.

## Las interpretaciones de la carta (por si hay que cambiarlas)
- **«Vida total en ese momento»** se leyó como la vida **máxima** (`statLifeMax2`), no la corriente. La otra lectura (el 7 % de la vida que le queda) apretaría el cerco hasta la muerte; cambiarla es mover `PorcionDeVidaDelTecho` a `statLife`.
- **El techo es un máximo**: los golpes más suaves siguen quitando lo suyo (las ondas del grito, sus 11).
- **El techo solo rige dentro del aro** y solo mientras vive (muere 30 ticks tras el estallido): el grimorio y el aturdido no están bajo la ley.
- **«Combate»** = algún enemigo vivo, no amistoso y de los que cuentan, a menos de 3000 px del jugador local.
- **La congelación no alcanza** a los tentáculos, los recuerdos, la tinta, el revelado ni la devoración del faro (siguen moviéndose); las brumas ancladas a una punta o al jugador siguen a su ancla, quieta su forma.
- **El rendimiento es una estimación geométrica**, no una medición en GPU.

## Lo que NO se pudo hacer
- **Verificación visual y de sonido**: este sandbox no tiene ventana gráfica ni audio. Que el contorno del universo calce con el ataque a la vista, el ritmo de los barridos, el aspecto de la bruma quieta y el rendimiento real no se vieron; solo se comprobó su lógica en servidor y, del contorno, su geometría exacta (estaciones, fuerzas y matriz). La lista para mirar en el juego está en `ATAQUE-DEFINITIVO-v6.238.md`, sección 14.
- **Medir la GPU**: el servidor del arnés no tiene tarjeta; la cifra del rendimiento es la cuenta de `tools/calc_bruma_v6238.py`.

## Pendiente, en orden
1. **Ver en el juego** lo de la sección 14 del documento técnico: el contorno pegado al borde real de la textura y sin desfase vertical, el ritmo de los barridos, el techo de daño, la bruma quieta en combate y el rendimiento.
2. **Si algo no gusta a la vista**, todo son constantes (en `PROMPT-PROXIMA-SESION.md` está la lista).
3. No queda nada más de la v6.238.

## Para restaurar el entorno en una sesión nueva
- El sandbox se recicla y esta vez se llevó también el clon del repositorio: clonar de nuevo con el ayudante de credenciales de la casa (`bash /home/z/my-project/scripts/git_con_token.sh clone https://github.com/Leo0x01/Aethon-Mod-Terraria.git Aethon-Mod-Terraria`), situarse en `wip/v6.238` (o en `main`, ya a la par) y restaurar con `bash tools/restaura_entorno_v6227.sh`.
- La paridad de localización necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta.
- El banco del definitivo: `bash tools/arnes_v6227.sh definitivo238 definitivo238 200`. El guion `tools/repite_bancos_v6238.sh` corre los ocho bancos seguidos y deja el resumen en `arnes/salida/bancos_finales_v6238.txt` (una copia vive en `tools/arnes_v6224/`).
