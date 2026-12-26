# Notas de la versión 6.251

- tModLoader 2026.10.3.1 · rama `main` · versión 6.251
- Archivo entregado: `AethonMod.tmod`, 40348498 bytes, md5 `a8365b71f4145cd0b1d691944d62fa73`
- Compilación oficial: Compilation finished with 0 errors and 0 warnings
- Bancos de la casa: los 20 corrieron contra esta compilación y quedaron en verde: 797 comprobaciones, 797 bien, 0 mal.
- Versión de prueba jugable: `AethonMod_prueba_jugable.tmod` (0.6.251), 40348713 bytes, md5 `2d94c8b2b1707a6abcc76f7e48ac702e`
- Publicación en GitHub: etiqueta `v6.251` en la rama `main`, con las dos versiones y sus md5 en el release

## Qué cambia en la versión 6.251

### La ira de un ser exterior, cada 60 segundos en la fase 2

- **La primera ira nace a los 5 segundos de cruzar el 66 %.** El reloj arranca con la propia fase y a los
  300 ticks el dios desata su ataque de ira de un ser exterior (la cinemática de las geometrías, la de siempre).
- **Luego una cada 60 segundos**, de arranque a arranque: la cinemática mide 2910 ticks, así que entre ira e
  ira la pelea respira 690 ticks de coreografía normal.
- **El cruce del 33 % no cambió:** la fase 3 sigue disparando su rugido y su sentencia de siempre, con su
  enfriamiento (el banco del definitivo comprueba las tres cosas).

### El Juez del Exterior

- **Si cualquier criatura que no sea un jugador pelea cerca de Aethon Sellado, él la ajusticia.** La vista del
  juez alcanza 1100 px; dentro, busca al impío más cercano.
- **La presa:** todo NPC hostil, incluso el inmortal. No son presa los amistosos, los aldeanos, los críticos
  (el conejo y compañía), el muñeco de entrenamiento y toda la familia del dios (Aethon Sellado, los recuerdos
  y los ojos del sello).
- **El cobro:** cada tick, el 11 % de la vida MÁXIMA de la criatura, golpeado en la autoridad y contado en
  red. La ira (su haz, cada 40 ticks) es la firma visual de la sentencia: una criatura de 100000 de vida cae
  en 10 ticks, en pasos exactos de 11000 (lo mide el banco de la pelea).
- **La reserva:** al que no se deja aniquilar (el inmortal), las sombras de la página se lo COMEN: pasados
  90 ticks de paciencia, tres columnas vivas de sombra lo envuelven y a los 90 ticks del trago desaparece,
  sin dejar botín (la devoración no es una muerte de juego).

### La Toma del Grimorio

- **De vez en cuando, el grimorio del Eterno se toma a un jefe.** Cuando un portador con el grimorio activo
  pelea a menos de 4000 px de un jefe que no sea de la familia de Aethon, hay una tirada por encuentro: un
  1 % de las veces, la toma arranca.
- **El aviso:** «el grimorio eterno tiembla en tu mano… algo lo está tomando desde dentro».
- **El haz nace del libro del portador** (o de su espalda si el libro está guardado) y apunta al jefe: desde
  el tick 72 lo quema con más del doble de su vida máxima por golpe, marcándolo como del portador; en el tick
  240 llega el remate. La muerte es del jugador: su marca queda en el jefe y el botín cae para él.
- **El comentario:** cuando el jefe cae, el grimorio suelta uno de sus diez comentarios al portador («estaba
  un poco aburrido» y compañía).
- **La renuncia:** si en 600 ticks el jefe no cayó, la toma se rinde y se olvida.

### El recuerdo de luz deambula

- **El recuerdo de luz ya no vive a la espalda de la presa: deambula por el aro.** Su puesto sigue una
  curva de Lissajous lenta alrededor del ancla de la cinemática, dentro del círculo con shader (nunca pasa
  de la frontera: el aro menos 240 px), con la semilla del propio dios: la misma cuenta en todas las
  máquinas, determinista. El recuerdo lo persigue volando (hasta 30 px por tick contra los ~19 del puesto) y
  sigue concentrado en la presa mientras deambula.
- **El recuerdo oscuro sigue rodeando al dios**, una vuelta cada 300 ticks, entre 270 y 350 px del ancla.

### Los arreglos del telón del menú

- **El telón se pinta con la matriz de la interfaz.** Antes se pintaba con la matriz identidad mientras el
  tamaño de la ventana era el lógico: con la escala del menú al alza, el telón cubría un cuadrado corrido
  hacia arriba y a la izquierda y el resto seguía siendo el panorama de Terraria, con su sol y su luna.
  Ahora ocupa exactamente lo que ocupan la logo y los botones.
- **La página del telón es opaca** (el sol y la luna de vanilla ya no asoman por debajo) y el degradado nace
  en franjas finas (una cada ~6 px): las líneas horizontales murieron.
- **El menú pone NUESTRA luna** junto a su sol de eclipse: el disco prestado de vanilla, en fase llena,
  teñido de violeta frío.

### La llegada en multijugador, con banco propio

- El flujo de la v6.249 (la puerta pide la llegada, el tiempo corre hasta la mañana del día nuevo, el sol se
  pone en el centro, el dios nace entre brumas en el mundo normal y el ambiente de las oleadas viste el mundo
  MIENTRAS VIVA, hasta que la pelea acaba y el mundo vuelve a la normalidad) ahora tiene su banco:
  `llegada251` lo recorre entero en un servidor dedicado, desde el pedido hasta la vuelta a la normalidad.

## La versión de prueba jugable (0.6.251)

Junto a la versión normal se entrega una **versión de prueba** para jugar desde cero, con un
jugador nuevo: es la misma 6.251 con dos diferencias.

- **Nada se regala al empezar.** No hay esencias, ni bolsas, ni armas de regalo: el inventario del
  jugador nuevo no lleva ni un item del mod. El grimorio se consigue como manda el mod: en la
  primera noche llega la bruma con el grimorio dormido y el jugador lo toma; desde entonces las
  criaturas sueltan esencias del Eterno.
- **Casi no hay recetas.** Todas las del mod se quitan menos dos: el **muñeco negro** (5 maderas +
  5 esencias del Eterno), el muñeco de entrenamiento que recibe los ataques del grimorio, y el
  **Altar de la Consagración del Eterno** (20 piedra + 2 estrellas caídas + 1 diamante). El **Libro
  Consagrado** no es una receta: se consagra el Tomo de hechizos (el que vende el Mago) en el
  altar, pagando esencias, igual que en la versión normal.
- Todo lo demás del mod es idéntico; lo único que cambia es que sus items ya no se pueden fabricar.

Para instalarla se copia `AethonMod_prueba_jugable.tmod` a la carpeta de mods **cambiándole el
nombre a `AethonMod.tmod`**: las dos versiones se llaman AethonMod por dentro, así que sólo puede
haber una instalada a la vez.

Se construye con `tools/build_prueba_06251.sh`, a partir de este mismo fuente: vacía el kit de
pruebas (`JugadorDePruebas`) y añade el sistema `SinRecetasDePrueba`. Su banco (`prueba06251`) corrió contra esta compilación del arnés y quedó en verde: 4 comprobaciones, 4 bien, 0 mal.

## La recuperación de esta entrega

El entorno de trabajo se perdió dos veces durante la 6.251.

La primera, el parche de trabajo perdió los archivos nuevos (el juez, la toma y la devoración no entraban en
el `git diff` de archivos sin seguimiento). Se recuperaron descompilando el `AethonMod.tmod` ya compilado
(ilspycmd) y reescribiendo su fuente: la compilación quedó en 0 errores y 0 avisos, y los bancos corrieron
contra ella.

La segunda, se perdió el clon entero (el fuente y su historial). Se reconstruyó desde la etiqueta `v6.250` aplicando el parche de trabajo de la 6.251, y se cruzó con las copias que sobrevivieron fuera del clon: frente al fuente con el que se compiló la versión de prueba, los 1614 archivos del mod sólo difieren en los 3 cambios propios de esa versión (`Content/Players/JugadorDePruebas.cs`, `build.txt`, `Content/Systems/SinRecetasDePrueba.cs`), y los 30 archivos de código del arnés son idénticos byte a byte. El guion que construye la versión de prueba (`tools/build_prueba_06251.sh`), que vivía fuera del repositorio, pasó a guardarse dentro.
