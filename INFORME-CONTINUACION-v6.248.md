# Informe de continuación — versión 6.248

Fecha: 23 de diciembre de 2026. Archivo entregado: 40.312.356 bytes, md5 `5d6ae02c7ce4b4600961bcddbb9cb64d`.

## 1. Lo pedido y su estado

| Petición | Estado | Dónde está |
|---|---|---|
| La burla del grimorio ante la muerte, una de cada diez, por la voz y nunca por chat | Hecho (v6.248) | `VozDeMuerteSistema.cs`; banco `burla248` |
| El libro de la llegada flotaba a un lado de un altar que ya estaba | Hecho (v6.248) | `LaCaidaSistema.cs`; banco `llegada240` |
| Un mundo interior por cada jugador en multijugador, con aviso por chat al entrar y salir | No hecho: hoy el interior solo abre en partida de un jugador | Sección 4 |
| Subir todo a `main` | Hecho al publicar | Etiqueta `v6.248` |
| Lista de cambios desde la v6.220 e ideas nuevas | Documento aparte | `Cambios-desde-v6.220-e-ideas.docx` |
| El botón «¿por qué no avanzo?» | Diseñado, sin construir | Documento de diseño de la v6.247, idea 2 |
| El grimorio como vecino y sus misiones diarias | Diseñado, sin construir | Documento de diseño de la v6.247, idea 3 |
| Las medallas y el tinte cósmico | Diseñado, sin construir | Documento de diseño de la v6.247, idea 6 |
| La prueba real con dos clientes en multijugador | Pendiente | Sección 5 |

## 2. Las pruebas

621 comprobaciones en 15 bancos, todas en verde:

| Banco | Comprobaciones | Bien | Mal |
|---|---|---|---|
| llegada240 — la caída del cometa y la entrega del grimorio | 120 | 120 | 0 |
| definitivo238 — el ataque definitivo del dios | 75 | 75 | 0 |
| figuras233 — las tres figuras solares | 47 | 47 | 0 |
| recuerdo222 — Aethon Recuerdo como jefe | 23 | 23 | 0 |
| guardado — lo guardado vuelve intacto | 17 | 17 | 0 |
| vidadios — la vida del dios según el grimorio | 3 | 3 | 0 |
| red — lo escrito por red es lo leído | 11 | 11 | 0 |
| vacio — el mundo sin datos previos | 5 | 5 | 0 |
| densidad — la densidad de proyectiles | 19 | 19 | 0 |
| cima244 — la cima 120, el crédito y el botín por jugador | 82 | 82 | 0 |
| hambre245 — los dos relojes del hambre | 81 | 81 | 0 |
| fases246 — las tres fases y su coreografía | 26 | 26 | 0 |
| eventos247 — las voces del grimorio en los eventos de Terraria | 81 | 81 | 0 |
| grito247 — el grito de cambio de fase y sus ondas | 10 | 10 | 0 |
| burla248 — la burla del grimorio ante la muerte | 21 | 21 | 0 |

## 3. Decisiones tomadas sin preguntar

- El turno de la burla se sortea al empezar cada bloque de diez muertes: así la tasa es exacta (una de
  cada diez) pero el jugador no puede saber qué muerte será la burlada.
- Solo cuentan las muertes con el grimorio a la vista en la barra rápida, que es la misma puerta que
  usan todas las voces del libro (eventos, hambre, fases).
- La cuenta vive en la partida: al cerrar el mundo se empieza de nuevo. No se guarda en el jugador.
- Dentro del mundo interior la burla calla, como todas las voces de fuera.
- El libro de la llegada solo se centra sobre un altar que ya estaba si queda a cuatro casillas o
  menos del punto de la bruma: más lejos sigue como siempre, y el altar activo del mundo no cambia
  de dueño.

## 4. El mundo interior en multijugador: por qué no está hecho

El mundo interior no es una región del mapa: es otro mundo entero (de 800 × 600 casillas) que el juego
carga en el lugar del principal mientras el jugador está dentro. Eso funciona en partida de un jugador
porque allí hay un solo mundo activo y un solo jugador. En un servidor hay un solo mundo para todos los
conectados, así que no se puede cambiar «el mundo» para uno sin cambiárselo a los demás. El código lo
sabe y por eso hoy rechaza la entrada desde un servidor con el aviso `Submundo.SoloSP`.

Hay dos formas de conseguir lo que se pide y ninguna es pequeña:

1. **Bolsillos por jugador dentro del mismo servidor.** El servidor aparta una copia del interior para
   cada jugador (una franja del mapa muy lejos de todo, o un mundo en memoria por jugador) y teletransporta
   allí solo a ese jugador. Es la experiencia correcta: todos juegan a la vez y cada uno entra en su
   interior. El coste: el interior se apoya hoy en unas banderas globales («estamos dentro», «hay una
   transición», «la puerta viva», «la voz del interior») que se consultan desde 33 puntos de
   21 archivos del código (jefe, hambre, voces, llegada, guardado); habría que convertirlas
   en «quién está dentro» y revisar esos puntos uno a uno.
2. **Entrar desconectándose.** Al entrar, el servidor expulsa al jugador con un aviso y su cliente abre
   el interior como partida de un jugador; al salir, se vuelve a conectar. Es más barato de programar,
   pero se ve como una desconexión, el jugador desaparece del mapa delante de los demás y, si algo falla
   a mitad, puede quedarse fuera del servidor.

**Recomendación:** la primera, por bolsillos, hecha por pasos y con la prueba real de dos clientes
antes de publicar. En esa misma prueba se comprueba el aviso de chat («Fulano entra en su mundo
interior» / «Fulano vuelve»), que solo tiene sentido cuando ya se puede entrar desde un servidor.

## 5. La prueba con dos clientes: plan listo, sin ejecutar

Se confirmaron en el propio ejecutable de tModLoader los interruptores de arranque `-join`
(dirección del servidor), `-player` (nombre del jugador), `-port` y `-pass`. El plan es: un servidor
local con `-maxplayers 2`, dos clientes abiertos en pantallas virtuales (Xvfb) con `-player Alfa` y
`-player Beta`, y un mod sonda que escribe un informe por cliente. No se ejecutó en esta sesión.
