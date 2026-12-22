# Informe de continuación — versión 6.246

Fecha: 22 de diciembre de 2026. Archivo entregado: 40.301.142 bytes, md5 `714b5677ac7c947b7141c8067e9e1033`.

## 1. Lo pedido y su estado

| Petición | Estado | Dónde está |
|---|---|---|
| Los dos relojes del hambre ligados como se describió | Hecho (v6.245) | `AethonSelladoMotorDivino.cs` y el banco `hambre245` |
| Guardar y documentar el código de combate del dios que no se usa | Hecho (v6.245) | Documentado en el propio código del dios |
| Cada grimorio independiente por jugador en multijugador | Auditado (v6.245) | `AUDITORIA-INDEPENDENCIA-v6.245.md` |
| El botín de Aethon Sellado para cada jugador | Hecho (v6.245) | Banco `cima244` |
| Aethon Recuerdo como minion invocado por Aethon Sellado | Hecho (v6.246) | `RecuerdoDelDios.cs`; banco `fases246` |
| Tres fases con coreografía propia, cada una más compleja | Hecho (v6.246) | `AethonSelladoMotorDivino.cs`; banco `fases246` |
| La prueba real con dos clientes en multijugador | Pendiente | Plan en la sección 4 |
| Las ocho ideas revisadas tras el informe de la versión 6.245 | Atendidas | Sección 5 |

## 2. Las tres coreografías

1. Fase 1, la rueda solar: se pide al 83 % de vida, nace al terminar el ataque en curso, el dios se
   queda quieto y lanza ocho abanicos de cinco rayos que giran, más dos haces de cierre.
2. Fase 2, el recuerdo convocado: tras el cine, el dios convoca a un Recuerdo del dios con el 8 % de
   su vida; orbita y dispara cinco pernos cada 150 t.
3. Fase 3, el frenesí: al final del rugido el recuerdo pasa a siete pernos cada 90 t apuntando por
   delante del jugador; su muerte detiene al dios 180 t (el duelo).

## 3. Las pruebas

507 comprobaciones en 12 bancos, todas en verde:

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

## 4. La prueba con dos clientes: plan listo, sin ejecutar

Se confirmaron en el propio ejecutable de tModLoader los interruptores de arranque `-join`
(dirección del servidor), `-player` (nombre del jugador), `-port` y `-pass`. El plan es: un servidor
local con `-maxplayers 2`, dos clientes abiertos en pantallas virtuales (Xvfb) con `-player Alfa` y
`-player Beta`, y un mod sonda que escribe un informe por cliente. No se ejecutó en esta sesión.

## 5. Las ideas después de la revisión del proyecto

Las ocho ideas del informe de la versión 6.245 se revisaron una a una con el proyecto delante. Tres se
descartan por decisión del proyecto y no se tocan: el modo ascenso (el pilar del mundo interior ya
endurece a cada jefe por niveles), el hambre como decisión (el hambre no es una decisión: es el requisito
para usar el poder del grimorio) y los iconos de estado sobre el jugador (el mod ya avisa del hambre
con el sprite errático del libro, el ojo de otro color y un mensaje en el chat).

Las otras cinco siguen adelante:

1. **El grimorio y los eventos de Terraria.** Frases cortas, una por evento (luna de sangre, eclipse,
   lunas de calabaza y gélida, lluvia de slime, lluvia, invasiones, pilares). Se prepara para la
   versión 6.247.
2. **El «¿por qué no avanzo?».** Un botón al final de la barra de experiencia bajo la barra rápida,
   ocultable, que abre la misma hoja desde el icono del libro. Diseñado con el código real.
3. **El grimorio como vecino y sus misiones.** El libro sale a pasear por la casa, se le puede hablar
   (y atacar, con consecuencias) y ofrece tres misiones diarias con recompensas y un cofre misterioso.
   Diseñado con el código real.
4. **El grito de cambio de fase.** Un grito del dios con ondas expansivas que ocupan todo el mapa,
   más fuertes en cada fase. Se prepara para la versión 6.247.
5. **Las medallas.** Logros de verdad del mod, con imágenes hechas en la forja, y un tinte cósmico
   para la montura. Diseñado con el código real.

El detalle de cada una (qué archivo se toca, qué ya existe y qué hay que crear) está en el documento
de diseño que acompaña a esta versión.

## 6. Decisiones tomadas sin preguntar

- El recuerdo convocado no es jefe: así no cuenta para las puertas del despertar ni da botín, que es
  lo que pidió la regla de «cada jefe una vez por pelea».
- El duelo espera al ataque definitivo para no romper su coreografía.
- El recuerdo vuelve a nacer al final del rugido de la fase 3 también si ya había muerto.
