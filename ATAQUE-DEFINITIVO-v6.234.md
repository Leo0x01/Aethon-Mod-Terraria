# EL ATAQUE DEFINITIVO DE AETHON SELLADO — LA IRA DE UN SER EXTERIOR (v6.234)

Documento técnico de la casa. Describe el ataque tal como está en el código de la versión 6.234, cómo se adaptó la especificación mejorada a las herramientas del mod, y qué midió el arnés sobre el binario que se entrega.

## 1. Qué es

La Ira de un Ser Exterior del dios ya no es un rayo suelto que sale al cambiar de fase. Es un **ataque definitivo de diez fases** que dura **1680 ticks (28 segundos)** y lleva dentro las tres geometrías del sello: el cubo, el dodecaedro y el icosaedro. Todo vive en `AethonSelladoDefinitivo.cs` (la lógica) y `AethonSelladoDefinitivoDibujo.cs` (el dibujo).

Sale al cruzar el **66 %** y el **33 %** de la vida del dios. Entre el final de uno y el nacimiento del siguiente pasan **1500 ticks (25 segundos)**, y como máximo salen **dos por pelea**. Si el definitivo del 33 % toca antes de cumplirse el enfriamiento, no se pierde: espera su hueco y nace en cuanto se cumple.

## 2. La especificación y su adaptación

La especificación pedía una secuencia concreta. Se adaptó a lo que el mod ya tenía (las figuras del sello, las sombras de la página del grimorio, los conductos de la librería de haces) y se le pusieron duraciones exactas. Punto por punto:

| Lo que pedía la especificación | Lo que hace el mod | Por qué se adaptó así |
| --- | --- | --- |
| Preparación con la cámara fija y un haz de contención | 90 t de preparación con la cámara clavada en el dios; después, 60 t en los que **cuatro haces** nacen en los bordes de la pantalla y forman el cerco | Un solo haz no puede encerrar a un jugador que vuela; cuatro forman un rectángulo y la regla del preso impide salir de él |
| Los once ojos ensamblan el cubo desde caras sueltas | 150 t: los ojos miran hacia abajo, los rayos salen en el tick 30 y se apagan en el 110; el cubo empieza a crecer bajo el dios en el tick 60 y sube al centro en el 110 | El cubo se arma desde **seis caras sueltas** que se cierran donde convergen los rayos, con el cierre propio de la geometría |
| El cubo rota con lluvia horaria y el barrido del haz del universo | 370 t: el cubo nace, brilla, hace la vuelta larga horaria y después el barrido corto al revés, y implosiona | La lluvia son runas del sello que giran en sentido horario alejándose del centro; el barrido usa el haz nuevo con el universo de fondo |
| El dodecaedro hace un solo barrido corto antihorario e implosiona | 190 t: nace, brilla, hace **solo** el barrido corto al revés e implosiona | Así cada figura tiene su propia línea y no se repite el cubo tres veces |
| El icosaedro hace su barrido y una implosión violenta | 295 t: nace, brilla, hace la vuelta larga horaria y **no** hace el barrido corto; implosiona con violencia | La implosión del icosaedro es la que arranca la explosión final |
| Explosión de cuatro haces con fondo espacial y onda expansiva | 150 t: cuatro haces con el universo de fondo giran dos a cada sentido; en el tick 90 estalla todo y salen dos frentes de onda expansiva desde el ancla | Los cuatro haces nacen desde el principio de la fase y son los que se apagan al estallar |
| La cámara vuelve; el grimorio persigue, aprisiona y deja al jugador en 1 de vida | 45 t para la cámara y 210 t de grimorio: las sombras de la página abrazan al jugador, le lanza una Ira y lo deja en 1 de vida | El aprisionamiento lo hacen las sombras de la página, que son lo propio del grimorio; el jugador queda en 1 y **nunca muere** por este ataque |
| Dos segundos aturdido | 120 t de aturdido: el dios vuelve a recibir daño y se tambalea | Al terminar, la coreografía normal sigue por donde iba |
| Enfriamiento largo | 1500 t entre uno y otro, y como máximo dos por pelea | La Ira suelta del umbral y las dos Iras del rebaño se quitaron: el único modo de que salga la Ira del dios es el definitivo |

## 3. La línea de tiempo

Cada fase dura exactamente su constante: el reloj de cada fase va de 0 a duración − 1. La cuenta de ticks es la del ataque entero, desde que nace.

| Fase | Ticks del ataque | Duración | Segundos | Lo que pasa |
| --- | --- | --- | --- | --- |
| 0 · Preparación | 0 – 89 | 90 t | 1,500 | El dios se coloca en el centro del ancla y la cámara queda fija en él. |
| 1 · Cerco | 90 – 149 | 60 t | 1,000 | Nacen los cuatro haces del cerco en los bordes; el jugador queda preso del rectángulo. |
| 2 · Ojos | 150 – 299 | 150 t | 2,500 | Los once ojos miran abajo y disparan sus rayos; el cubo se ensambla bajo el dios. |
| 3 · Cubo | 300 – 669 | 370 t | 6,167 | El cubo crece, brilla, barrido largo y barrido corto, implosión. |
| 4 · Dodecaedro | 670 – 859 | 190 t | 3,167 | Nace, brilla, solo el barrido corto, implosión. |
| 5 · Icosaedro | 860 – 1154 | 295 t | 4,917 | Nace, brilla, la vuelta larga, implosión violenta. |
| 6 · Explosión | 1155 – 1304 | 150 t | 2,500 | Cuatro haces girando; en el tick 90 de la fase (1245 del ataque) estalla todo. |
| 7 · Cámara | 1305 – 1349 | 45 t | 0,750 | La cámara vuelve a la normalidad. |
| 8 · Grimorio | 1350 – 1559 | 210 t | 3,500 | El grimorio persigue, aprisiona y lanza la Ira que deja en 1 de vida. |
| 9 · Aturdido | 1560 – 1679 | 120 t | 2,000 | El dios deja de ser de hierro y queda aturdido. |

Las tres figuras juntas duran 855 t. El cerco vive desde su nacimiento hasta el estallido: 60 + 150 + 855 + 90 = **1155 t**.

## 4. La línea de cada figura

Las tres figuras comparten un mismo esquema de Constantes: nacer (40 t), brillar (30 t), el o los barridos y la implosión (45 t al final de su vida). Lo que cambia es qué barridos hace cada una.

| Figura | Vida | Vuelta larga (360° horarios, 150 t) | Barrido corto (90° al revés, 45 t) | Implosión (empieza en el tick…) |
| --- | --- | --- | --- | --- |
| Cubo | 370 t | Sí, desde el tick 70 | Sí, desde el tick 250 (tras una pausa de 30 t) | 325 |
| Dodecaedro | 190 t | No | Sí, desde el tick 70 | 145 |
| Icosaedro | 295 t | Sí, desde el tick 70 | No | 250 |

Durante las figuras llueven runas: una tanda cada 6 t con **tres runas** cada vez. Cada runa gira en sentido horario a 0,022 radianes por tick, se aleja del centro desde un radio de 130 px hasta 760 px y vive 150 t. Como giran y se alejan a la vez, el jugador tiene que irse moviendo alrededor de la figura mientras la figura hace sus barridos.

El barrido lo hace el **Barrido del Universo** (`VFX/Libreria/ConductasDelUniverso.cs`): su fondo es el mismo universo de las caras de las figuras (el espacio y las estrellas, con su paralaje), pintado por `Efectos.Conducto.CapaUniverso`. Son cuatro conductas de haz: la vuelta larga, la vuelta corta, el cerco y el estallido. Cada una sale con su propio láser: 1155 · 150 · 45 · 90 ticks de vida, respectivamente.

## 5. Cuándo sale: umbrales, enfriamiento y máximo

Hay dos entradas, y las dos hacen lo mismo en el mismo tick (`AethonSelladoMotorDivino.cs`):

1. **El umbral.** Cuando la vida del dios cruza el 66 % o el 33 %, el motor del dios arranca el definitivo y corre su primera fase en ese mismo tick.
2. **La sentencia que esperó.** Si en el 33 % el enfriamiento no se había cumplido, el definitivo queda apuntado como pendiente; el motor lo mira cada tick y lo arranca en cuanto se cumple, corriendo también su primera fase en ese mismo tick.

Antes de la v6.234 la entrada por umbral dejaba el reloj de la primera fase en −1 durante un tick y arrancaba de verdad en el siguiente. Ahora el reloj nace en 0 en las dos entradas, y el arnés comprueba que cada fase empieza con el reloj en 0.

El enfriamiento cuenta **ticks de pelea** (el reloj `ai[1]` del dios) entre el final de un definitivo y el nacimiento del siguiente. Con dos definitivos seguidos, el segundo nace como pronto 3180 t (53 segundos) después de nacer el primero: 1680 de ataque y 1500 de enfriamiento.

## 6. El cerco y la regla del preso

El cerco son cuatro `HazHostilDeEfectosProyectil` con la conducta del cerco del universo, nacidos en los bordes de la pantalla alrededor del ancla del definitivo. Viven desde su nacimiento hasta el estallido: en el tick 90 de la explosión se apagan los cuatro.

La regla del preso vive en `Players/JugadorPresoDelDefinitivo.cs` y la enciende `AethonSellado.DefinitivoEncierra`. Mientras los haces del cerco viven, el jugador no sale del rectángulo: si se le pone fuera, vuelve al borde y pierde la velocidad de fuga. Fuera del cerco, la regla no lo toca.

En el primer intento la condición miraba el reloj de la fase en curso y apagaba el muro a los 90 ticks de cada fase: el jugador podía escaparse en medio de las figuras. Lo destapó el diseño del banco del arnés, y desde entonces la condición mira las fases (del cerco a la explosión) y, dentro de la explosión, los ticks 0 a 89.

## 7. El final: grimorio, 1 de vida y aturdido

En la fase del grimorio (210 t) el libro persigue al jugador. En el tick 60 las sombras de la página lo abrazan; en el 75 nace la Ira final (`HazDeLaSentenciaFinalProyectil`), carga durante 45 t y se enciende en el tick 120. El grimorio lo suelta en el tick 170 y se pliega en el 180.

Al encenderse, la Ira deja al jugador **en 1 de vida**. La Ira final se dibuja como la Ira del dios, pero no puede herir: ni `CanHitPlayer` ni `Colliding` dejan pasar daño, para que el jugador quede en 1 y no muera.

Después vienen los 120 t de aturdido. El dios había sido de hierro durante todo el definitivo (no recibía daño y no hacía daño de contacto); al aturdirse vuelve a recibir daño y devuelve su daño de contacto. En red, el daño de contacto del dios no viaja, así que los clientes lo guardan al empezar y lo devuelven al acabar.

## 8. En red

La fase, el reloj, los usos, el ancla, el cerco y la sentencia pendiente viajan en `SendExtraAI` del dios. El definitivo lo decide el servidor; los clientes reciben la fase y el reloj y dibujan a partir de ahí.

## 9. Los archivos de la casa

- `AethonMod/Content/NPCs/AethonSelladoDefinitivo.cs` — las diez fases, sus constantes, la línea de cada figura, los umbrales y el enfriamiento.
- `AethonMod/Content/NPCs/AethonSelladoDefinitivoDibujo.cs` — el dibujo de las figuras, los rayos del nacimiento y el vaivén del aturdido.
- `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs` — las dos entradas del definitivo y `PasoDelDefinitivo`.
- `AethonMod/Content/VFX/Libreria/ConductasDelUniverso.cs` — el Barrido del Universo en sus cuatro conductas.
- `AethonMod/Content/VFX/Libreria/Efectos.Conducto.cs` — la capa del universo que pinta el fondo del haz.
- `AethonMod/Content/Projectiles/Jefes/RunaOrbitanteDelSello.cs` — la runa de la lluvia.
- `AethonMod/Content/Projectiles/Libreria/HazDeLaSentenciaFinal.cs` — la Ira final, sin daño.
- `AethonMod/Content/Players/JugadorPresoDelDefinitivo.cs` — la regla del preso (cerco y aprisionamiento).
- `AethonMod/Content/Coreografia/CamaraCine.cs` — la cámara fija (`Fijar` / `Soltar`).
- `tools/arnes_v6224/V6234.cs` — el banco del arnés que mide el ataque.

## 10. Cómo se midió: el banco DEFINITIVO234

El arnés corre un servidor dedicado con el mod cargado y pelea contra el dios con un muñeco. El banco de esta versión es `definitivo234`, en `tools/arnes_v6224/V6234.cs`. Todo lo del definitivo es `internal`, así que el banco lo lee por reflexión sobre `AethonSellado`.

Se lanza así, desde la raíz del repositorio:

```
bash tools/arnes_v6227.sh definitivo234 definitivo234 89
```

El banco baja la vida del dios al 66 % **sin forzar el ataque** y espera a que el definitivo nazca solo. Después repite con el 33 % y comprueba que el segundo nace justo al cumplirse el enfriamiento y que no hay un tercero. En total hace **50 comprobaciones** y el binario final las pasa todas.

| Lo que se comprueba | Valor medido |
| --- | --- |
| El primer definitivo nace al bajar la vida al 66 % | 32 t después de bajarla |
| Duración de las diez fases | 90 · 60 · 150 · 370 · 190 · 295 · 150 · 45 · 210 · 120 t (1680 t) |
| Cada fase empieza con el reloj en 0 | Sí, en las diez |
| El cerco | 4 haces nacidos, 4 vivos hasta el estallido, apagados en el reloj 90 de la explosión |
| El muro del cerco | El jugador puesto fuera vuelve dentro; fuera del cerco la regla no lo toca |
| Los ojos | Los once miran abajo solo en su fase; sus rayos hieren donde convergen (vida del muñeco de 100 a 3) |
| El dios en el centro | A 0 px del centro al empezar el cerco |
| La lluvia | 396 runas nacidas, 75 a la vez como máximo, giro medio de 0,0218 rad/t |
| Los barridos | 2 vueltas largas horarias y 2 barridos cortos al revés, nacidos en el centro |
| La explosión | 4 haces, giros +2 / −2, apagados en el reloj 90 |
| La Ira final | Viva 171 t, sin herir |
| El jugador | Vida mínima 1, sin morir |
| El hierro del dios | De hierro durante el ataque; al acabar, daño de contacto 488 / 488 |
| El grimorio | 110 t de aprisionamiento, 110 con sombras (6 o 7 a la vez), a 46 px del jugador como máximo |
| El segundo definitivo | Nace con un margen exacto de 1500 t |
| Iras sueltas durante los definitivos | 0 |
| Tras el segundo definitivo | La coreografía normal sigue (8 estados divinos distintos vistos) |
| Un tercero | No nace: 2 usos |

## 11. Cómo probarlo en el juego

El arnés corre en un servidor sin ventana gráfica ni audio, así que mide la lógica y no los píxeles. Lo que hay que mirar a mano, en orden:

1. **La cámara.** Al cruzar el 66 %, la cámara debe quedarse clavada en el dios durante la preparación y soltarse al llegar la fase de cámara.
2. **El ensamblaje del cubo.** En la fase de los ojos, las seis caras deben cerrarse donde convergen los rayos.
3. **El haz nuevo.** El Barrido del Universo debe verse con el espacio y las estrellas de fondo y con paralaje al girar.
4. **La lluvia.** Las runas giran en sentido horario y se alejan; se esquivan volando en el sentido contrario.
5. **La explosión.** Al estallar desaparecen los haces y las runas, y salen los dos frentes de la onda expansiva.
6. **El final.** El grimorio aprisiona, la Ira deja al jugador en 1 de vida y el dios queda aturdido dos segundos antes de seguir.

## 12. Lo que se dejó sin cambiar a propósito

La carta pedía que el daño de la Ira llegara a los bordes del haz. Eso se hizo para el haz del grimorio, que es el que dispara el jugador. Para la Ira que lanza el dios se mantuvo la decisión de la v6.222: el conducto que se dibuja es enorme y hiere con un cono estrecho (0,28 radianes de semiancho) para que el rayo se pueda esquivar. El banco `densidad` lo volvió a medir sobre esta versión: alcanza 4569 px y fuera del cono no hiere.
