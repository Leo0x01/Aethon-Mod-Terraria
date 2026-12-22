# Auditoría de independencia por jugador — v6.245

**La regla del dueño (sus palabras):** «en multijugador todos los sistemas sujetos al grimorio del eterno son propios de cada jugador, ningún sistema debe relacionarse con otro sistema de otro jugador, todos son independientes, por ejemplo cada grimorio tiene su propia hambre, su propia barra de despertar y experiencia y sus propios requisitos para seguir avanzando».

Este documento dice, en palabras llanas, qué está ya separado por jugador, qué se sigue compartiendo entre jugadores, qué se corrigió en esta versión y qué queda para las siguientes. No es una promesa: es el resultado de leer el código y de medirlo con los bancos del arnés (servidor dedicado de tModLoader con muñecos de prueba).

---

## 1. Cómo se miró

1. **Escaneo de variables compartidas.** Se recorrieron los 542 archivos de código del mod con un lector de campos `static` mutables (los que toda la partida comparte en lugar de guardarlos dentro de cada jugador o de cada ítem). El lector cuenta 980 campos en 170 archivos. Casi todos son dibujo (efectos, cachés de pantalla) o números de tipo guardados en memoria; el lector también cuenta de más algunos métodos estáticos, por eso las clases de juego se revisaron a mano.
2. **Lectura de dónde vive el progreso.** Se siguió cada dato que hace avanzar a un jugador (nivel y experiencia del libro, despertar, devoraciones, hambre, momento de furia, crónica de jefes, puertas abiertas) hasta el lugar donde se guarda.
3. **Medición con muñecos.** El banco nuevo `hambre245` (archivo `tools/arnes_v6224/V6245.cs`) pone en un servidor dedicado a dos jugadores de mentira, cada uno con su grimorio, su hambre y su nivel de furia, y comprueba que los relojes de uno no se mueven cuando el otro come, mata o estalla. El banco `cima244` comprueba el reparto del botín de Aethon Sellado.

---

## 2. Dónde vive el progreso de cada jugador

| Dato | Dónde se guarda | ¿De quién es? |
|---|---|---|
| Nivel y experiencia del grimorio | Dentro del propio ítem (`FragmentoDeNivel`) | De esa copia del libro |
| Despertar, devoraciones y almas | Dentro del propio ítem (`AlmaEternoGlobalItem`) | De esa copia del libro |
| Hambre del libro, momentos, nivel de furia | En el jugador (`JugadorDeFragmentos`) | Del jugador |
| Crónica de jefes derrotados y puertas pagadas | En el jugador (`JugadorCazaJefes`) | Del jugador |
| Botín de Aethon Sellado | En la bolsa de cada uno | De cada jugador (desde la v6.245) |

Ninguno de esos datos vive en una variable compartida. Dos jugadores con el mismo mod avanzan cada uno por su cuenta: la experiencia que gana uno no sube el libro del otro, el despertar de un libro no abre nada en otro y las puertas se pagan por jugador.

---

## 3. Lo que se comparte entre jugadores

### H1 · El festín de hambre es un solo evento por mundo

El festín (las oleadas de hambre que lanza el libro) es UN evento del mundo, no uno por jugador. Consecuencias:

- Dos festines no caben a la vez. Si el libro de Beta llega al 100 % mientras el de Alfa está de festín, el de Beta **queda prometido**: Beta no pierde su hambre ni su nivel, y su festín arranca solo, cinco segundos después de quedar libre el mundo.
- Mientras haya un jefe vivo o una invasión en cualquier parte del mundo, ningún festín arranca (también queda prometido y reintenta cada cinco segundos). Un jefe que esté peleando otro jugador, lejos, aplaza el festín de todos.
- El cielo del festín (la luna de sangre o el eclipse morado) lo ve todo el mundo.

**Decisión de la v6.245:** medido y documentado. El banco `hambre245` lo comprueba con dos muñecos (sección E): el festín de Alfa no deja nacer el de Beta, Beta conserva su 100 % y su nivel 2 mientras espera, y al quedar libre el mundo arranca el festín de Beta con SU nivel. Hacer un festín por jugador significa reescribir el motor de oleadas (un estado por portador, criaturas con dueño, cielo por pantalla y barra por cliente): queda como versión propia, con su propio banco, después de las fases del dios.

### H2 · El mundo interior solo se abre con un solo jugador

El interior del dios (donde se convoca a Aethon Sellado) existe desde su origen como mundo de un solo jugador. En multijugador el altar lo explica en lugar de abrirse.

**Decisión:** se mantiene. Abrirlo en multijugador exige sincronizar un segundo mundo entre clientes: es un proyecto entero, no un arreglo de esta versión.

### H3 · El hambre es del jugador, no de cada copia del libro

Quien lleva DOS Grimorios del Eterno en la bolsa comparte un solo hambre entre las dos copias. La regla del dueño dice «cada grimorio tiene su propia hambre»: hoy es «cada jugador tiene su propia hambre».

**Decisión:** documentado. Mover el hambre al ítem es la misma obra que H1 (el reloj del arma deja de ser un dato por proceso y pasa a vivir en la copia del libro); se hace junto con el festín por jugador.

### H4 · El botín del dios era de uno solo — CORREGIDO

Hasta la v6.244 la montura Andar Estelar nacía una sola vez, para el objetivo del dios. Desde la v6.245 **cada jugador activo recibe su copia de cada pieza** (las tres geometrías, la mascota y la montura), y solo lo que le falte. El banco `cima244` lo comprueba con tres muñecos: dos jugadores reciben dos monturas, cada una a los pies de su dueño; quien ya la lleva no recibe otra aunque el dios lo mire; quien cayó en la pelea también recibe la suya.

### H5 · Ganar el festín no saciaba el reloj del hambre — CORREGIDO

Al terminar un festín con victoria, el libro perdonaba el reloj de tiempo (los momentos) pero no el porcentaje de hambre. Con la regla nueva de la v6.245 (al 100 % el festín estalla al instante), un libro que ganara su festín sin bajar del 100 % — por ejemplo, si las oleadas las mató otro jugador, cuya cena llena SU libro — habría vuelto a estallar a los cinco segundos, sin fin. Ahora la victoria pone el hambre en 0 % (el campo del portador y el reloj del arma). El banco `hambre245` lo comprueba (sección F): tras el perdón, el libro lee 0 % y el tick de reintento no arranca nada.

### H6 · El reloj del arma en el servidor dedicado es un reflejo

El Grimorio del Eterno guarda su hambre en un reloj por proceso (el «reloj del arma»). En un servidor dedicado ese reloj no es el de nadie: refleja el hambre del último portador que comió. Ninguna decisión de juego lo lee en el servidor (la decisión de la oleada y la sincronización con cada cliente leen el campo del portador), así que no mezcla el hambre de dos jugadores.

---

## 4. Qué prueba cada banco

- **`hambre245`** (81 comprobaciones): la tabla del segundo reloj; la decisión con el dado forzado (configuración apagada, jefe vivo, invasión, otro festín en marcha, portador caído, nivel del portador); el camino real del reloj interno (disparo inmediato al 100 % con los momentos en 0, espera y reintento cada 5 s, dado por punto nuevo del 91 al 99, mismo punto sin repetir, bajada por alimentar, banda baja solo al momento nuevo); la saciedad al ganar; el cero y el libro guardado; cada jugador con su reloj (sección E); y el punto visto no se guarda.
- **`cima244`** (82 comprobaciones): la cima 120, el crédito, el botín por jugador (montura incluida), el Recuerdo sin corona, los relojes de caza por red y el encuentro de dos Eternos.

---

## 5. Lo que queda para las siguientes versiones

1. **Festín por jugador** (H1 y H3): un estado de festín por portador, oleadas con dueño, cielo y barra por pantalla. Versión propia con banco propio.
2. **Mundo interior en multijugador** (H2): abrir el interior con dos clientes o más.
3. **Prueba real con dos clientes**: la independencia está medida con muñecos en servidor dedicado; falta la corrida con dos clientes de verdad conectados (diálogo de los Eternos e independencia de relojes). Queda pendiente para la versión que estrene las fases del dios.
