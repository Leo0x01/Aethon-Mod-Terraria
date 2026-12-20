# ESTADO de la v6.238 — punto de control SIN cerrar (rama `wip/v6.238`, commit `69830e57`)

Este documento es una nota de trabajo: dice exactamente qué está hecho y qué falta
para cerrar la versión. Se retira cuando la v6.238 se publica.

## La carta de la v6.238 ( cuatro cosas )

1. «el ataque de ira con el shader de universo esta mal centrado … el shader de universo
   esta demasiado abierto y no esta justamente en los bordes de la textura del ataque de
   ira, por lo tanto debes remodelar el ataque de ira por completo en esa seccion para que
   el shader y el ataque de ira calcen perfecto».
2. «el ataque de ira hace un giro muy rapido, debe ser mas lento, asi le da tiempo al
   jugador de esquivar».
3. «en toda esa tanda de ataques y mientras el jugador este encerrado en el aro del
   universo, todo el daño que recibe se reduce a un 7% de su vida total en ese momento,
   aunque cualquier ataque lo matara si tiene menos de 10 puntos de vida, el daño del
   ataque de ira con shader se debe mantener igual sin cambios».
4. «como mejora de rendimiento toda la bruma de fondo en el mundo interior tiene que
   dejar de moverse, en el momento de un combate toda la bruma del fondo del paisaje del
   mundo interior debe congelarse, esto para mejorar el rendimiento».

## Lo que ya está hecho y compila (0 errores, 0 advertencias)

Binario: md5 `6e297e3ffd510d4d88e3c03c49eaab73`, 40287780 B, `build.txt` en 6.238.
Auditorías sobre este código: texturas `FALLOS: 0`, paridad de localización `FALLOS: 0`.

### 1 · LA IRA DEL UNIVERSO REMODELADA (`Efectos.Conducto.cs`)

- El contorno de universo ya no es una banda ancha y descentrada: son DOS bandas gemelas
  (una a cada lado del cuerpo) con cinco estaciones cada una: nace dentro del plasma al
  42 % del semiancho, hace su fuerza máxima EXACTAMENTE en el filo de la textura
  (`FiloDelCuerpo = 1 / KDelPlasma = 1/1,8 = 55,6 %`, donde el plasma se apaga) y muere en
  su falda al 75 %.
- El contorno llega a pantalla por `TransformacionAlPantalla`, LA MISMA matriz que recibe
  el sombreador del plasma (`uTransformMatrix`): no hay dos dibujos que hacer casar.
- El aspecto en pantalla (que el contorno «calce» a la vista) NO se puede medir en este
  sandbox: el servidor del arnés no tiene tarjeta gráfica. Queda verificado por geometría.

### 2 · EL GIRO A LA MITAD (`ConductasDelUniverso.cs`, `AethonSelladoDefinitivo.cs`)

- Vuelta larga: 360° en 300 ticks (1,2° por tick; antes 150 ticks). Barrido corto: 90° en
  90 ticks (antes 45). El estallido no cambia (90).
- Las figuras se alargan para que quepa el giro: cubo 565, dodecaedro 235, icosaedro 445.
  La coreografía completa dura 2220 ticks (37 s; antes 1830).
- El barrido corto del cubo enciende en el reloj 400 (antes 250).

### 3 · EL TECHO DE DAÑO DEL ARO (`JugadorPresoDelDefinitivo.cs`)

- `ModifyHurt`: dentro del aro (2600 px alrededor del ancla) ningún golpe quita más que
  el 7 % de la vida MÁXIMA del momento (`statLifeMax2`; 100 → 7, 500 → 35, 2000 → 140).
  Es un MÁXIMO: un golpe que ya quitaba menos sigue quitando lo mismo.
- Con menos de 10 puntos de vida, cualquier golpe dentro del aro mata.
- La Ira con shader de universo queda fuera de la ley (`LaIraDelUniversoHiereComoSiempre`):
  hiere con su daño de siempre.
- Interpretaciones que deben ir en los documentos: «vida total en ese momento» leído como
  vida máxima (la alternativa sería la vida actual); el aro muere 30 ticks después del
  estallido, así que el grimorio (que deja al jugador con 1 de vida) y la fase aturdida no
  están bajo el techo.

### 4 · LA BRUMA CONGELADA EN COMBATE (`CieloInteriorEterno.cs`, `EfectoDeBruma.cs`, `SubmundoGrimorio.cs`)

- La bruma del paisaje tiene reloj propio (`RelojDeLaBruma`, `PisarElReloj`): anda con el
  reloj del mundo mientras no hay combate y se para mientras lo hay; al acabar retoma sin
  saltos. «Combate» = algún enemigo vivo (no amistoso, de los que cuentan) a menos de
  3000 px del jugador (`HayCombate`, `RadioDeCombate`).
- Se congelan: las bandas del cielo, los penachos de las puntas de los tentáculos (su
  forma; siguen a la punta), el halo del sol, los zarcillos del cielo, la bruma del velo y
  las brumas del mundo. Siguen vivas: tentáculos, recuerdos, tinta, efectos de ataque.
- El viento que lee la bruma se congela (`EfectoDeBruma.VientoCongelado`).
- Las bandas del cielo y la bruma del velo se hornean una vez en dos «postales»
  (`HornearLasPostales`) y desde entonces se dibujan con un solo blit por capa. Las
  postales nunca pesan más de una pantalla de 1080p (2K al 79 %, 4K al 53 %). En un
  servidor no se hornea nada. La ganancia de rendimiento es una ESTIMACIÓN geométrica,
  no una medición en GPU: falta el guion `tools/calc_bruma_v6238.py`.

## El arnés

- Banco nuevo: `tools/arnes_v6224/V6238.cs` (modo `definitivo238`), generado desde el banco
  de la v6.237 por `/home/z/my-project/scripts/crea_banco_v6238.py` (lee el banco viejo
  desde el commit `4785908d` si ya no está en el árbol). El banco `V6237.cs` se retiró.
- `tools/repite_bancos_v6238.sh` corre los ocho bancos (definitivo238 con 200 s) y deja
  `arnes/salida/bancos_finales_v6238.txt`.
- Últimas corridas del definitivo238 sobre el binario de arriba: 75 comprobaciones,
  0 excepciones ajenas a la sonda. La corrida completa previa a la corrección final dio
  73 BIEN / 2 MAL; los dos rojos eran del BANCO, no del mod (la simetría del contorno se
  emparejaba al revés y el barrido corto se comparaba sin signo) y ya están corregidos.
  **Pendiente: repetir la corrida hasta el VERDE y correr los ocho bancos.**
- Comprobaciones nuevas del banco: contorno (estaciones, fuerzas y matriz leída
  instrucción a instrucción), giro medido sobre el rumbo real de los haces (216° en 180
  ticks la vuelta larga, 50° en 50 ticks el barrido corto), techo de daño con golpes de
  verdad (`Player.Hurt`: 200 → como máximo 35 de 500; 20 → 20 o menos; con 9 de vida un
  golpe de 1 mata; a 3000 px del ancla no hay techo; el golpe con fuente en el haz de la
  Ira no se topa), reloj de la bruma tick a tick, `HayCombate`, escala de las postales.
- Lecciones del banco (para no repetirlas): en el servidor sin ventana `Main.GameViewMatrix`
  es nulo (la matriz no se puede evaluar: se lee el cuerpo IL de la propiedad,
  `ldsflda Main.GameViewMatrix` + `callvirt get_NormalizedTransformationmatrix` + `ret`);
  el propio dios de la corrida cuenta como combate (las pruebas negativas usan a un
  jugador apartado a 100 000 px); un tick ya gastado por la deduplicación del reloj no se
  reutiliza; 216° envuelto con `WrapAngle` se lee −144°.

## Lo que falta para cerrar la v6.238

1. Recompilar si cambia alguna fuente (`bash tools/build_v6189.sh`) y correr
   `bash tools/arnes_v6227.sh definitivo238 definitivo238 200` hasta el VERDE.
2. `bash tools/repite_bancos_v6238.sh` (los ocho bancos en verde sobre el binario
   entregado) y copiar las evidencias a `tools/arnes_v6224/` (`V6238.cs` ya está;
   `definitivo238_informe.txt`, `bancos_finales_v6238.txt`).
3. Guion `tools/calc_bruma_v6238.py`: píxeles de humo por fotograma antes y después de la
   postal, a 1280×720, 1920×1080 y 2560×1440 (estimación geométrica).
4. Documentos: `CHANGES_v6.238.md`, `notas_v6.238.md`,
   `INFORME-CONTINUACION-v6.238.md`, `PROMPT-PROXIMA-SESION.md` (actualizar),
   `ATAQUE-DEFINITIVO-v6.238.md`. Retirar esta nota al cerrar.
5. Commit + push a `wip/v6.238` y a `main`; Release con
   `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.238 notas_v6.238.md`
   (árbol limpio; el guion repite las dos auditorías, avanza `main`, mueve la etiqueta y
   compara el md5); copias en `/home/z/my-project/download/`.
