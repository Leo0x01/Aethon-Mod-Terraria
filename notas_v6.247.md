# Aethon, el Grimorio Eterno — notas de la versión 6.247

- Compilado con tModLoader 2026.09.3.1; código en la rama `wip/v6.240`, publicado en `main` con la etiqueta `v6.247`.
- Archivo `AethonMod.tmod`: 40.307.421 bytes, md5 `9ca039d38e99f950eca686d3ed036660`.
- Auditorías automáticas: texturas sin fallos y localización completa en inglés y español (sin leer claves literales en cada idioma).
- Bancos de pruebas: 598 comprobaciones en 14 bancos, todas en verde.

## Qué cambia en la versión 6.247

Esta versión atiende dos de las ideas revisadas tras el informe de la versión 6.245: el grimorio habla
en los eventos propios de Terraria, y el dios Aethon Sellado anuncia cada fase con un grito cuyas ondas
recorren todo el mapa. Las otras ideas (el botón «¿por qué no avanzo?», el grimorio como vecino con sus
misiones, las medallas y el tinte cósmico) quedaron diseñadas en el documento de diseño que acompaña a
esta versión; las tres que el proyecto descartó (modo ascenso, hambre como decisión, iconos de estado)
no se tocaron.

### El grimorio y los eventos de Terraria

Cuando empieza un evento de Terraria y el jugador lleva el grimorio a la vista en la barra rápida, el
libro dice una frase corta, una sola vez por evento aunque el evento dure toda la noche. Hay frases
para la luna de sangre, el eclipse, la luna de calabaza, la luna gélida, la lluvia de slime, la lluvia
ordinaria (solo una de cada tres lluvias, para no ser pesado), las cuatro invasiones (gobelinos, legión
de escarcha, piratas y marcianos) y los pilares del Apocalipsis Lunar: veintiocho frases en español y en
inglés, con dos o tres variantes por evento. Si dos eventos empiezan a la vez, las frases salen
espaciadas un segundo. El libro respeta las reglas del propio juego: el eclipse solo existe de día y
las lunas solo de noche. Dentro del mundo interior no habla, porque allí manda su propia voz.

### El grito de cambio de fase

Cada fase del dios Aethon Sellado se anuncia ahora con un grito que lanza ondas expansivas desde el
cuerpo del dios hasta los bordes del mapa. La fase 1 lanza dos ondas doradas, la fase 2 tres violetas y
la fase 3 cuatro carmesíes, cada vez más anchas y más rápidas; cada onda que alcanza al jugador sacude
la pantalla, la ilumina y cierra un poco la viñeta. En el mundo más grande las ondas tardan como máximo
doce segundos en cubrir el mapa. El grito suena una sola vez por fase, también para los jugadores que
se conectan a mitad de pelea, y en el servidor dedicado (sin pantalla) no hace nada de dibujo.

## Cómo se probó antes de publicar

Un servidor dedicado sin pantalla peleó contra el dios con un muñeco y midió cada momento, tic por tic.

| Banco de pruebas | Comprobaciones | Bien | Mal | Resultado |
|---|---|---|---|---|
| llegada240 | 118 | 118 | 0 | VERDE |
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

El banco `eventos247` encendió los doce eventos del juego uno a uno y comprobó que cada uno se detecta
y se dice una sola vez, que no se repite mientras dura, que dos a la vez se dicen espaciados, que sin el
libro a la vista no se habla y que las veintiocho frases tienen texto. El banco `grito247` comprobó que
el grito nace con el dios, que se repite al pasar a la fase 2 y a la fase 3 y solo una vez por fase, y
que las ondas cubren el mapa pequeño y el grande. Excepciones del servidor en la lista: 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.

## Lo que todavía falta

- La prueba real con dos clientes de juego conectados a un mismo servidor no está hecha. Los
  parámetros de arranque ya están confirmados (`-join`, `-player`, `-port`) y el plan está escrito en
  el informe de continuación; falta ejecutarla. Es también la única forma de ver dibujadas las ondas.
- El dibujo de las ondas se comprobó por sus números (posición, radio y arco visible), no con ojos.
- El equilibrio de daño de las fases se probó contra un muñeco que no se mueve, no contra una persona.

## Instalación

1. Cierra el juego.
2. Copia `AethonMod.tmod` a la carpeta `Mods` de tModLoader, reemplazando el anterior.
3. Abre el juego y comprueba en la lista de mods que dice la versión 6.247.

En multijugador, el servidor y todos los jugadores deben tener esta misma versión (mismo md5).
