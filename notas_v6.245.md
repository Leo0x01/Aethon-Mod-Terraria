# v6.245 — LOS DOS RELOJES DEL HAMBRE Y EL BOTÍN PARA CADA JUGADOR

Versión cerrada el 22 de diciembre de 2026. Compilada con tModLoader
2026.09.3.1: 0 errores, 0 warnings. Archivo `AethonMod_v6.245.tmod` ·
40.298.413 bytes · md5 `9852a4a52103b353bcf9afcaf9d66e94`.

La v6.244 no se publicó aparte: todo lo suyo va dentro de esta versión
(sección 6).

## 1. El hambre del grimorio: dos relojes ligados

El Grimorio del Eterno ahora lleva dos relojes, como pidió el dueño del mod.

**El primer reloj es el que ve el jugador:** el porcentaje de hambre del libro,
de 0 % a 100 %. Es el ojo que se pone rojo y la barra del texto del objeto.
Sube con el tiempo (una hora de 0 % a 100 % si no come) y baja cuando el libro
devora una presa.

**El segundo reloj es interno y es una probabilidad:** dice qué chance hay de
que el libro lance una oleada de hambre. Está atado al primero:

| Hambre del libro | Probabilidad de oleada |
|---|---|
| De 0 % a 90 % | 1 % (menos del 5 %) |
| 91 % | 5 % |
| 92 % | 10 % |
| … | … |
| 99 % | 45 % |
| 100 % | dispara sí o sí, en ese instante |

**Cuándo se tira el dado.** Con el libro por debajo del 91 % el dado se tira
una sola vez cada «momento» de hambre (cada seis minutos), con un 1 %: es el
ruido de fondo, para que un libro casi saciado casi nunca estalle pero pueda.
Desde el 91 % hasta el 99 % el dado se tira una vez por **cada punto nuevo** al
que sube el libro (un punto cada 36 segundos), con la probabilidad de la tabla.
Darle de comer al libro lo baja y no tira ningún dado. Al llegar al 100 % la
oleada salta en ese mismo instante; si el mundo está ocupado (un jefe vivo o
una invasión), lo reintenta cada cinco segundos.

Las cifras, calculadas con `scripts/probabilidades_hambre_v6245.py`:

- Un libro que no come tiene un 8,65 % de estallar antes de llegar al 91 %.
- Entre el 91 % y el 99 % estalla el 93,45 % de los libros; solo uno de cada
  quince llega al 100 % sin haber estallado antes.
- En el camino completo de 0 % a 100 % sin comer, estalla el 94,02 % de los
  libros.

**Lo que desaparece:** la vieja «puerta de tiempo», que exigía 54 minutos sin
matar nada antes de permitir la oleada. Ya no existe: la puerta es el
porcentaje del libro. Los «momentos» de hambre siguen existiendo, pero solo
para la voz del libro (susurros, celos y el diagnóstico).

El libro sigue sin sentir hambre por debajo del nivel 25, y solo siente hambre
el libro que está en la bolsa.

## 2. Ganar la oleada sacia el libro

Al vencer la oleada de hambre el libro quedaba perdonado en el reloj de tiempo
pero no en el porcentaje. Con la regla nueva eso habría sido un bucle: un libro
que ganara su oleada sin bajar del 100 % habría vuelto a estallar a los cinco
segundos, sin fin. Ahora la victoria pone el hambre en 0 %, en el libro y en
su barra.

## 3. El botín de Aethon Sellado: una copia para cada jugador

Al morir el dios por daño, **cada jugador presente recibe su propia copia** de
las tres geometrías solares (Cubo, Icosaedro y Dodecaedro), la mascota Pequeño
Recuerdo de Aethon y la montura Andar Estelar. Cada uno recibe solo lo que le
falta, cada pieza le nace a los pies, y quien cayó durante la pelea también
recibe la suya. Hasta ahora la montura nacía una sola vez, para el jugador al
que el dios miraba al morir.

La derrota (la presa cae y el dios se disuelve) sigue sin dar botín.

## 4. Multijugador: cada jugador, su grimorio

Se hizo una auditoría de la regla «todo lo del grimorio del Eterno es propio
de cada jugador». El avance (nivel y experiencia del libro, despertar,
devoraciones, hambre, nivel de furia, crónica de jefes, puertas pagadas y el
botín del dios) vive en el propio libro o en el propio jugador, y el banco de
pruebas lo mide con dos jugadores a la vez.

Quedan tres cosas compartidas que se documentan tal cual (el detalle está en
`AUDITORIA-INDEPENDENCIA-v6.245.md`):

1. La oleada de hambre es un solo evento por mundo: dos oleadas no caben a la
   vez y la segunda queda prometida hasta que el mundo queda libre (no se
   pierde). Tampoco arranca ninguna mientras haya un jefe vivo o una invasión.
2. El mundo interior donde se convoca al dios solo se abre jugando de a uno.
3. El hambre es de cada jugador, no de cada copia del libro: quien lleva dos
   Grimorios del Eterno comparte un hambre entre los dos.

Hacer la oleada por jugador y el hambre por copia es una reescritura grande que
queda para su propia versión.

## 5. El código de combate guardado del dios

El dios tenía piezas de combate preparadas que la pelea de hoy no usa. Se
conservan y quedan documentadas una por una en el código, porque son la base de
las fases nuevas que vienen (tres fases, cada una con sus propios ataques):

- **Relojes de la música** (`RelojMusical`, `RelojCoreo`, `_musicaT0`,
  `_slotMusica`): cuentan los ticks desde que empezó la música del dios, para
  que los pasos de la coreografía caigan en el tiempo de la música.
- **Limpiar los proyectiles divinos** (`LimpiarLosProyectilesDivinos`): borra
  de golpe todos los proyectiles del dios; sirve para el cambio de fase.
- **El rayo solar sellado** (`RayoSolarSelladoProyectil`): un rayo recto de
  energía, dorado con centro blanco, que vive 170 ticks.
- **El haz solar sellado** (`HazSolarSelladoProyectil`): un rayo anclado a un
  punto del anillo del dios que gira alrededor de él y persigue a la presa.
- **La sentencia devastadora** (`A_SENTENCIA_RC2` y su paso): el dios se
  detiene, avisa con tres pulsos y dispara el rayo concentrado del grimorio
  durante unos nueve segundos. Está fuera del repertorio desde la v6.234.
- **La página giratoria** (`A_PAGINA_GIRATORIA`): un número de ataque
  reservado que todavía no tiene cuerpo.

Ninguna de estas piezas se ejecuta mientras nadie las llame.

## 6. Lo que traía la v6.244

- La última puerta del despertar (nivel 120) se paga con dos victorias sobre
  Aethon Sellado; cada cazador guarda su propio contador de victorias.
- Aethon Recuerdo (sus tres formas) deja de ser jefe: sin icono de jefe ni
  barra de vida. Su combate y su código se conservan.
- En multijugador, dos jugadores que llevan el Grimorio del Eterno sostienen
  un diálogo de ambiente la primera vez que se acercan en un mundo. No cambia
  nada en el juego.

## Qué se verificó

- Compilación: 0 errores, 0 warnings.
- Banco nuevo `hambre245` (la tabla del segundo reloj, la decisión con el dado
  forzado, el disparo inmediato al 100 %, la espera y el reintento con el
  mundo ocupado, el dado por punto nuevo, la saciedad al ganar, el cero y dos
  jugadores con relojes separados): **81 comprobaciones · BIEN 81 · MAL 0 ·
  excepciones ajenas: 0**.
- Banco `cima244`, adaptado a la regla nueva del botín (dos y tres jugadores,
  quien ya tiene la montura, quien cayó en la pelea): **82 comprobaciones ·
  BIEN 82 · MAL 0 · excepciones ajenas: 0**.
- Auditoría de texturas: FALLOS: 0. Paridad de localización: FALLOS: 0
  (407 claves en español y en inglés).

- Lista completa de once bancos sobre el `.tmod` entregado (md5 arriba), servidor dedicado de tModLoader:

| Banco | Comprobaciones | Resultado |
|---|---|---|
| `llegada240` | 118 | VERDE |
| `definitivo238` | 75 | VERDE |
| `figuras233` | 47 | VERDE |
| `recuerdo222` | 23 | VERDE |
| `guardado` | 17 | VERDE |
| `vidadios` | 3 | VERDE |
| `red` | 11 | VERDE |
| `vacio` | 5 | VERDE |
| `densidad` | 19 | VERDE |
| `cima244` | 82 | VERDE |
| `hambre245` | 81 | VERDE |
| **Total (11 bancos)** | **481** | **0 en rojo** |

  Excepciones ajenas a la sonda en el servidor: 0 en los once bancos.
