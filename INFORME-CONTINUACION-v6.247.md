# Informe de continuación — versión 6.247

Fecha: 22 de diciembre de 2026. Archivo entregado: 40.307.421 bytes, md5 `9ca039d38e99f950eca686d3ed036660`.

## 1. Lo pedido y su estado

| Petición | Estado | Dónde está |
|---|---|---|
| El grimorio habla en los eventos de Terraria, una vez por evento | Hecho (v6.247) | `VocesDeEventoSistema.cs`; banco `eventos247` |
| El grito de cambio de fase con ondas por todo el mapa | Hecho (v6.247) | `GritoDeFase.cs`; banco `grito247` |
| El botón «¿por qué no avanzo?» | Diseñado | Documento de diseño, idea 2 |
| El grimorio como vecino y sus misiones diarias | Diseñado | Documento de diseño, idea 3 |
| Las medallas y el tinte cósmico | Diseñado | Documento de diseño, idea 6 |
| Modo ascenso, hambre como decisión, iconos de estado | Descartados por el proyecto | Documento de diseño |
| La prueba real con dos clientes en multijugador | Pendiente | Sección 4 |

## 2. Las pruebas

598 comprobaciones en 14 bancos, todas en verde:

| Banco | Comprobaciones | Bien | Mal |
|---|---|---|---|
| llegada240 — la llegada del dios al mundo | 118 | 118 | 0 |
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

## 3. Decisiones tomadas sin preguntar

- La lluvia ordinaria solo habla una de cada tres veces: es el evento más frecuente del juego.
- Las frases se espacian un segundo para que dos eventos a la vez no se encimen.
- En el mundo interior no habla el sistema de eventos: allí manda la voz propia del grimorio.

## 4. La prueba con dos clientes: plan listo, sin ejecutar

Se confirmaron en el propio ejecutable de tModLoader los interruptores de arranque `-join`
(dirección del servidor), `-player` (nombre del jugador), `-port` y `-pass`. El plan es: un servidor
local con `-maxplayers 2`, dos clientes abiertos en pantallas virtuales (Xvfb) con `-player Alfa` y
`-player Beta`, y un mod sonda que escribe un informe por cliente. No se ejecutó en esta sesión.

## 5. Ideas nuevas tras revisar el proyecto

1. El bloque de voz en inglés (`Eco` en `en-US_Mods.AethonMod.hjson`) sigue en español en 59 de sus 79
   claves: un jugador con el juego en inglés lee frases en español.
2. El objeto `FragmentoDeResonancia` existe en el código pero no suelta ningún enemigo ni cofre.
3. El grimorio no tiene una tecla propia para abrirse ni una opción para ocultar sus avisos.
4. Hay texturas en la carpeta del mod que ningún código dibuja.
5. El grimorio no comenta la muerte del jugador ni lleva la cuenta de las veces que ha revivido.
6. El mundo interior solo funciona en un jugador: en multijugador cada jugador debería poder entrar.
