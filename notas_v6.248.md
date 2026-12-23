# Aethon, el Grimorio Eterno — notas de la versión 6.248

- Compilado con tModLoader 2026.09.3.1; código en la rama `wip/v6.240`, publicado en `main` con la etiqueta `v6.248`.
- Archivo `AethonMod.tmod`: 40.312.356 bytes, md5 `5d6ae02c7ce4b4600961bcddbb9cb64d`.
- Auditorías automáticas: texturas sin fallos y localización completa en inglés y español (421 claves literales en cada idioma).
- Bancos de pruebas: 621 comprobaciones en 15 bancos, todas en verde.

## Qué cambia en la versión 6.248

La versión 6.248 añade lo que se pidió tras la versión 6.247 y corrige un defecto que apareció al
volver a correr la lista completa de pruebas sobre el archivo final.

### La burla ante la muerte

Cada muerte del jugador con el grimorio a la vista en la barra rápida cuenta en un bloque de diez. En
cada bloque el grimorio se burla una sola vez, en una muerte elegida al azar entre las diez: la tasa es
exacta (una burla de cada diez muertes), pero el momento no se puede predecir, y dos bloques seguidos
nunca repiten la misma frase. Hay seis frases, en español y en inglés.

La burla se dice solo a quien muere, con la misma voz con la que el libro habla a la mente del jugador
(la de los eventos y el hambre): nunca aparece en el chat de Terraria, ni en partida de un jugador ni
en multijugador. Cada jugador lleva su propia cuenta, que vive en la partida: al cerrar el mundo se
empieza de nuevo. Morir con el libro guardado en el inventario no cuenta. Dentro del mundo interior el
libro calla, porque allí manda la voz propia del interior.

### El libro de la llegada, encima del altar que ya estaba

Cuando cae el cometa y junto al punto de la bruma ya había un altar de la consagración, la
llegada no coloca otro (la ley del altar único) y el libro nacía flotando sobre el punto, a un lado
del altar, en vez de encima. Ahora el libro nace centrado sobre el altar que ya estaba, igual que
sobre el que acaba de llegar, siempre que ese altar quede a cuatro casillas o menos del punto; más
lejos, como siempre. El altar viejo no cambia de dueño: el altar activo del mundo sigue siendo el que
era. El banco de la llegada (`llegada240`) mide también este caso con dos comprobaciones nuevas, que
fallaban antes del arreglo y pasan ahora.

### Lo que se pidió del mundo interior y no va en esta versión

Se pidió que, en multijugador, cada jugador tuviera su propio mundo interior sin interferir con el de
los demás, y que el chat avisara cuando alguien entra o sale. No está incluido. El mundo interior se
construyó como un cambio de mundo entero, y ese cambio solo puede ocurrir en una partida de un jugador;
hoy, si se intenta entrar desde un servidor, el libro avisa de que solo se abre en partida de un
jugador. Hacerlo por cada jugador exige rehacer cómo se entra, cómo se guarda y cómo vuelve, y no se
quiere hacer sin poder probarlo con dos clientes reales. Las dos formas de conseguirlo están
explicadas en el informe de continuación, con una recomendación.

## Cómo se probó antes de publicar

Un servidor dedicado sin pantalla peleó contra el dios con un muñeco y midió cada momento, tic por tic.

| Banco de pruebas | Comprobaciones | Bien | Mal | Resultado |
|---|---|---|---|---|
| llegada240 | 120 | 120 | 0 | VERDE |
| definitivo238 | 75 | 75 | 0 | VERDE |
| figuras233 | 47 | 47 | 0 | VERDE |
| recuerdo222 | 23 | 23 | 0 | VERDE |
| guardado | 17 | 17 | 0 | VERDE |
| vidadios | 3 | 3 | 0 | VERDE |
| red | 11 | 11 | 0 | VERDE |
| vacio | 5 | 5 | 0 | VERDE |
| densidad | 19 | 19 | 0 | VERDE |
| cima244 | 82 | 82 | 0 | VERDE |
| hambre245 | 81 | 81 | 0 | VERDE |
| fases246 | 26 | 26 | 0 | VERDE |
| eventos247 | 81 | 81 | 0 | VERDE |
| grito247 | 10 | 10 | 0 | VERDE |
| burla248 | 21 | 21 | 0 | VERDE |

El banco `burla248` mató y revivió a un muñeco cincuenta veces y comprobó que cada diez muertes con el libro a la mano sale una burla (en su corrida: 21 comprobaciones, 21 bien), que la cuenta es de cada jugador, que sin el libro a la vista no cuenta y que la burla viaja por la voz del grimorio sin pasar por el chat. El banco colgó contadores en las puertas del chat del juego (`ChatHelper` y
`Main.NewText`) y en la voz del grimorio (`EcoRed.HablarAlPortador`) para medirlo. Excepciones del
servidor en la lista: 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.

## Lo que todavía falta

- La prueba real con dos clientes de juego conectados a un mismo servidor no está hecha; los parámetros
  de arranque ya están confirmados (`-join`, `-player`, `-port`) y el plan está escrito en el informe de
  continuación.
- El mundo interior sigue siendo solo de un jugador (ver arriba).
- El dibujo de las ondas del grito de fase se comprobó por sus números, no con ojos.
- El equilibrio de daño de las fases se probó contra un muñeco que no se mueve, no contra una persona.

## Instalación

1. Cierra el juego.
2. Copia `AethonMod.tmod` a la carpeta `Mods` de tModLoader, reemplazando el anterior.
3. Abre el juego y comprueba en la lista de mods que dice la versión 6.248.

En multijugador, el servidor y todos los jugadores deben tener esta misma versión (mismo md5).
