# notas_v6.240 — LA LLEGADA ASEGURADA Y LA TINTA DE LA LLEGADA AL ENTRAR

**Base:** v6.238 íntegra. La v6.239 quedó deshecha por completo (revert); nada de ella sigue en el código.

## Qué cambia (y nada más)

1. **La Tinta de la Llegada al entrar al mundo.** El ítem que ya existía (`TintaDelCometa`, «Tinta de la Llegada») se entrega al jugador cuando entra a un mundo si no lo lleva encima. Misma regla que el Bastón de la Gigante Roja: nunca duplicado (`AethonMod/Content/Systems/RegaloDeEntradaSistema.cs`).
2. **El altar de la consagración llega también en terreno irregular.** Antes el altar solo se intentaba en la misma columna del punto de impacto y solo hacia arriba: con un escalón de una tile al lado, la base de 2 tiles quedaba sin apoyo y la llegada traía el libro sin altar. Ahora prueba los anclajes vecinos (±2 columnas, de 4 tiles más alto a 4 más bajo) y el libro nace centrado sobre el altar que prendió (`LaCaidaSistema.cs`, `ColocarElAltarDeLaLlegada`).
3. **La pendiente se apaga al tomar el libro.** Antes la llegada se apagaba buscando la pendiente a ±64 px del libro, pero con el altar la pendiente queda a 130 px: sobrevivía a la toma y el reconciliador volvía a engendrar un Grimorio Dormido fantasma sobre el altar. Ahora la toma y la devoración la apagan por el nombre del destinatario (`TomarElLibro`, `DevorarLibroCaido`, `QuitarPendienteDe`).
4. **La bruma sabe dónde está.** Si el destino que viaja en `ai[1]/ai[2]` llegara a cero, la bruma usa su propio centro (no se mueve: lo reconstruye exacto) en vez de llevar el libro a la esquina del mundo (`BrumaDeLlegadaProyectil.cs`).

No se tocó: la Bolsa de la Cría (sigue dando la Tinta), los disparadores automáticos (primera noche y primer vecino), la pelea de Aethon Sellado, ni ningún otro sistema. Los defectos encontrados en la auditoría van en `AUDITORIA-v6.238.md`, sin corregir.

## Verificación

| Comprobación | Resultado |
| --- | --- |
| Compilación (`tools/build_v6189.sh`) | 0 errores · 0 avisos · 40 289 384 B · md5 `d1435db2a8dc997169356c303cad3962` |
| Auditoría de texturas | FALLOS: 0 |
| Paridad de localización es-ES / en-US | FALLOS: 0 |
| Banco `llegada240` sobre la v6.238 (el antes) | 81 comprobaciones · BIEN 48 · MAL 33 |
| Banco `llegada240` sobre la v6.240 (el después) | 107 comprobaciones · BIEN 103 · MAL 4 |
| Bancos de regresión | definitivo238 75/75 · figuras233 47/47 · recuerdo222 23/23 · guardado 17/17 · vidadios 3/3 · red 11/11 · vacio 5/5, todos VERDE · densidad: sin resultado al cerrar esta sesión |

En el banco de la llegada, sobre la v6.240: los tres caminos al cielo disparan la bruma; el libro nace junto al jugador (ya no en `(0, -81)`); el altar llega en el suelo plano, los dos escalones, el terreno más alto, el agua, la planta con tronco y el suelo de plataformas; la toma entrega el Grimorio del Eterno, apaga la pendiente en el acto y en 300 ticks no nace ningún libro fantasma.

## Los 4 fallos que quedan en el banco `llegada240`

- **La Tinta al entrar (1 fallo):** el banco no puede comprobarlo. La entrega solo corre en la máquina del jugador (`Main.dedServ` a falso) y el servidor del arnés no puede fingir esa condición. Está verificado por lectura del código y por el nombre visible del ítem, no por ejecución.
- **Dos terrenos naturales sin altar (2 fallos, de 6 puntos al azar):** en los puntos 4 y 6 el libro llega pero el altar no se coloca. Aún no está determinada la causa.
- **«El altar es el ACTIVO del mundo» (1 fallo):** el banco esperaba que cada altar nuevo fuera el activo, pero la ley del altar único conserva el primero. Es una expectativa incorrecta del banco, no un defecto del mod; falta corregir la comprobación.

## Por qué la Tinta dejaba de salir de la bolsa

El kit de pruebas (Bolsa Maestra, que contiene la Bolsa de la Cría con la Tinta) solo se entrega en partida de un jugador: `JugadorDePruebas.OnEnterWorld` sale sin entregar nada si no es partida individual. En multijugador la bolsa nunca llega, y con ella la Tinta. Es una deducción del código, no una confirmación de lo que le ocurrió al usuario.
