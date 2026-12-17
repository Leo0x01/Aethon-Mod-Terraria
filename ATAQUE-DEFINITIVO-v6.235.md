# EL ATAQUE DEFINITIVO DE AETHON SELLADO — LA IRA DE UN SER EXTERIOR (v6.235)

Documento técnico de la casa. Describe el ataque tal como está en el código de la versión 6.235, cómo cambió respecto a la v6.234, y qué midió el arnés sobre el binario que se entrega.

## 1. Qué es

La Ira de un Ser Exterior del dios es un **ataque definitivo de once fases** que dura **1830 ticks (30,5 segundos)** y lleva dentro las tres geometrías del sello: el cubo, el dodecaedro y el icosaedro. Todo vive en `AethonSelladoDefinitivo.cs` (la lógica) y `AethonSelladoDefinitivoDibujo.cs` (el dibujo).

Desde la v6.235 sale **solo en la fase 3**: al cruzar el 33 % de la vida, tras el rugido. Como máximo hay **uno por pelea** (el enfriamiento de 1500 ticks queda de válvula interna). El cruce del 66 % ya no sentencia nada: su cine es el de los cinco tentáculos.

## 2. La atracción: las sombras de la página (lo nuevo)

La carta: «justo antes de iniciar el ataque cinematográfico el jefe debe usar sus sombras de la página para atraer al jugador justo debajo de él».

La fase nueva que abre el ataque (150 t):

| Tick de la fase | Lo que pasa |
| --- | --- |
| 0 | La corona de sombras de la página **asoma en espiral** hacia el jugador (el mismo aviso de la trampa espiral); suena el latigazo doble. |
| 0 – 59 | Las sombras bajan hacia la presa mientras el dios flota hacia su ancla. |
| 60 | **La abrazan** (el latigazo doble otra vez) y empieza el arrastre. |
| 60 – 149 | Las sombras **arrastran** al jugador hasta el punto debajo del dios y ahí lo sujetan. |
| 149 | Las sombras **se pliegan** y empieza la preparación del definitivo. |

El punto de destino es `MetaDeLaAtraccion`: el ancla del definitivo más 210 px hacia abajo — el mismo punto donde luego convergen los rayos de los once ojos y nace el cubo. El arrastre lo firma `JugadorPresoDelDefinitivo` en `PreUpdateMovement` (mover a un jugador es cosa de su máquina, como el muro del cerco): tira de la posición a hasta 24 px por tick — más fuerte cuanto más lejos está: `min(lejos × 0,09 + 4, 24)` — le roba la velocidad de fuga (×0,4 cada tick) y al llegar lo sujeta (×0,1).

## 3. La línea de tiempo

Cada fase dura exactamente su constante: el reloj de cada fase va de 0 a duración − 1. La cuenta de ticks es la del ataque entero, desde que nace.

| Fase | Ticks del ataque | Duración | Segundos | Lo que pasa |
| --- | --- | --- | --- | --- |
| Atracción | 0 – 149 | 150 t | 2,500 | Las sombras asoman, abrazan y arrastran al jugador hasta debajo del dios. |
| Preparación | 150 – 239 | 90 t | 1,500 | El dios se termina de colocar en el centro; la cámara queda fija en él. |
| Cerco | 240 – 299 | 60 t | 1,000 | Nacen los cuatro haces del cerco en los bordes; el jugador queda preso del rectángulo. |
| Ojos | 300 – 449 | 150 t | 2,500 | Los once ojos miran abajo y disparan sus rayos; el cubo se ensambla bajo el dios. |
| Cubo | 450 – 819 | 370 t | 6,167 | El cubo crece, brilla, vuelta larga y barrido corto, implosión. |
| Dodecaedro | 820 – 1009 | 190 t | 3,167 | Nace, brilla, solo el barrido corto, implosión. |
| Icosaedro | 1010 – 1304 | 295 t | 4,917 | Nace, brilla, la vuelta larga, implosión violenta. |
| Explosión | 1305 – 1454 | 150 t | 2,500 | Cuatro haces girando; en el tick 90 de la fase (1395 del ataque) estalla todo. |
| Cámara | 1455 – 1499 | 45 t | 0,750 | La cámara vuelve a la normalidad. |
| Grimorio | 1500 – 1709 | 210 t | 3,500 | El grimorio persigue, aprisiona y lanza la Ira que deja en 1 de vida. |
| Aturdido | 1710 – 1829 | 120 t | 2,000 | El dios deja de ser de hierro y queda aturdido. |

Las tres figuras juntas duran 855 t. El cerco vive desde su nacimiento hasta el estallido: 60 + 150 + 855 + 90 = **1155 t**.

## 4. La línea de cada figura y la estela

Las figuras comparten el esquema: nacer (40 t), brillar (30 t), el o los barridos y la implosión (45 t al final). Lo que cambia es qué barridos hace cada una.

| Figura | Vida | Vuelta larga (360° horarios, 150 t) | Barrido corto (90° al revés, 45 t) | Implosión (empieza en el tick…) |
| --- | --- | --- | --- | --- |
| Cubo | 370 t | Sí, enciende en el 90 | Sí, enciende en el 270 | 325 |
| Dodecaedro | 190 t | No | Sí, enciende en el 90 | 145 |
| Icosaedro | 295 t | Sí, enciende en el 90 | No | 250 |

**La estela — el Barrido del Universo — se lanza con la animación de la Ira** (la carta de la v6.235): cada barrido **nace 40 ticks antes** de lo que nacía — en el tick 30 de la figura la vuelta larga, y en el 210 la corta del cubo — y **carga 60 ticks** antes de encender:

- la **línea del radar** (el filamento dorado delante del encendido) vive toda la carga;
- el **temblor de pantalla crece** con la carga (`Sacudir(1,5 + progreso)`, la misma curva de la Ira del jefe);
- la **campanilla** suena cada 36 ticks (`Item122` con el mismo tono bajo de la Ira);
- mientras carga, la estela **sigue a su presa despacio** (lerp 0,05, apuntándole medio arco antes, como nacía);
- y al encender, el giro **arranca desde donde quedó apuntando** la carga.

El encendido no se movió: la vuelta larga del cubo gira entre los ticks 90 y 240 de su fase, el barrido corto entre 270 y 315, y el dodecaedro y el icosaedro igual que siempre. El rayo de sonido acompaña al encendido. La carga es una constante de la conducta (`ConductaDelUniverso.CargaDelBarrido = 60`), y el dios la descuenta al nacer.

Durante las figuras llueven runas: una tanda cada 6 t con tres runas cada vez. Cada runa gira en sentido horario a 0,022 radianes por tick, se aleja del centro desde un radio de 130 px hasta 760 px y vive 150 t.

El fondo de la estela es el mismo universo de las caras de las figuras (el espacio y las estrellas, con su paralaje), pintado por `Efectos.Conducto.CapaUniverso`.

## 5. Cuándo sale: la fase 3

Hay una sola entrada: al cruzar el 33 % de la vida, el motor del dios anuncia la fase 3 con el rugido (180 t) y, al terminarlo, firma la sentencia del umbral: el definitivo nace y corre su primera fase en ese mismo tick (el reloj nace en 0). El arnés lo midió: nace **181 ticks** después de bajar la vida al 33 %.

El máximo es **uno por pelea** (`MAXIMO_DE_DEFINITIVOS = 1`). El enfriamiento de 1500 ticks entre el final de uno y el nacimiento del siguiente queda como válvula interna: el banco esperó pasado el enfriamiento y comprobó que no nace un segundo.

## 6. El cerco y la regla del preso

El cerco son cuatro `HazHostilDeEfectosProyectil` con la conducta del cerco del universo, nacidos en los bordes de la pantalla alrededor del ancla. Viven desde su nacimiento hasta el estallido. La regla del preso vive en `Players/JugadorPresoDelDefinitivo.cs`: mientras los haces del cerco viven, el jugador no sale del rectángulo (si se le pone fuera, vuelve al borde y pierde la velocidad de fuga); fuera del cerco, la regla no lo toca.

## 7. El final: grimorio, 1 de vida y aturdido

En la fase del grimorio (210 t) el libro persigue al jugador. En el tick 60 las sombras de la página lo abrazan; en el 75 nace la Ira final (`HazDeLaSentenciaFinalProyectil`), carga 45 t y se enciende en el 120, dejando al jugador **en 1 de vida**. La Ira final se dibuja como la Ira del dios pero no puede herir. El grimorio lo suelta en el 170 y se pliega en el 180.

Después vienen los 120 t de aturdido: el dios vuelve a recibir daño y devuelve su daño de contacto (en red, los clientes lo guardan al empezar y lo devuelven al acabar, porque el daño de contacto no viaja).

## 8. En red

La fase, el reloj, los usos, el ancla, el cerco y la sentencia pendiente viajan en `SendExtraAI` del dios. La fase nueva de atracción viaja como la 10 (el orden real lo manda `FasesDelDefinitivo`, que la pone la primera).

## 9. Los archivos de la casa

- `AethonMod/Content/NPCs/AethonSelladoDefinitivo.cs` — las once fases, sus constantes, la atracción, los umbrales y el enfriamiento.
- `AethonMod/Content/NPCs/AethonSelladoDefinitivoDibujo.cs` — el dibujo de las figuras, los rayos del nacimiento (ahora con `VFXCore.Line`) y el vaivén del aturdido.
- `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs` — la sentencia del umbral (solo la de la fase 3) y `PasoDelDefinitivo`.
- `AethonMod/Content/VFX/Libreria/ConductasDelUniverso.cs` — el Barrido del Universo en sus cuatro conductas, con la carga de la Ira.
- `AethonMod/Content/VFX/Libreria/Efectos.Conducto.cs` — la capa del universo que pinta el fondo del haz.
- `AethonMod/Content/Projectiles/Jefes/ProyectilesDelSello.cs` — la runa de la lluvia y la sombra de la página del jefe.
- `AethonMod/Content/Projectiles/Libreria/HazDeLaSentenciaFinal.cs` — la Ira final, sin daño.
- `AethonMod/Content/Players/JugadorPresoDelDefinitivo.cs` — la regla del preso (cerco, aprisionamiento y el arrastre de la atracción).
- `AethonMod/Content/Coreografia/CamaraCine.cs` — la cámara fija (`Fijar` / `Soltar`).
- `tools/arnes_v6224/V6234.cs` — el banco del arnés que mide el ataque.

## 10. Cómo se midió: el banco DEFINITIVO234

Se lanza así, desde la raíz del repositorio:

```
bash tools/arnes_v6227.sh definitivo234 definitivo234 100
```

El banco baja la vida del dios al 66 % y comprueba que **no** nace nada (900 t); después la baja al 33 % y espera a que el definitivo nazca solo; suelta al muñeco del óvalo mientras las sombras lo arrastran para poder medir el arrastre; y tras el definitivo espera pasado el enfriamiento para comprobar que no nace un segundo. En total hace **37 comprobaciones** y el binario final las pasa todas.

| Lo que se comprueba | Valor medido |
| --- | --- |
| El cruce del 66 % no arranca nada | 900 t sin nacer |
| El cruce del 33 % arranca el definitivo solo | 181 t después de bajar la vida |
| Las once fases en orden | Atracción → … → Aturdido |
| Duración de las once fases | 90 · 60 · 150 · 370 · 190 · 295 · 150 · 45 · 210 · 120 · 150 t (1830 t) |
| Cada fase empieza con el reloj en 0 | Sí, en las once |
| La atracción | 89 ticks de arrastre visibles, 89 con sombras (7 vivas), el muñeco queda a 0 px del punto bajo el dios (a 246 px al empezar) |
| La carga de la estela | 60 t en las dos conductas de barrido |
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
| El grimorio | 110 t de aprisionamiento, 110 con sombras, a 39 px del jugador como máximo |
| Iras sueltas durante el definitivo | 0 |
| Tras el definitivo | La coreografía normal sigue (8 estados divinos distintos vistos) |
| Un segundo definitivo | No nace: 1 uso |

## 11. Cómo probarlo en el juego

El arnés corre en un servidor sin ventana gráfica ni audio, así que mide la lógica y no los píxeles. Lo que hay que mirar a mano:

1. **La atracción.** Al cruzar el 33 % (tras el rugido), las sombras de la página bajan en espiral, te abrazan y te arrastran hasta debajo del dios antes de que la cámara se fije.
2. **La carga de la estela.** Cuando cada figura brilla, la estela del universo nace con su línea de radar, la pantalla tiembla creciendo y suena la campanilla, y recién después enciende y barre.
3. **El rayo del nacimiento.** En la fase de los ojos, los once rayos hacia el cubo deben verse (antes la fase fallaba 77 veces por sesión y no se dibujaba).
4. **El ensamblaje del cubo** desde seis caras sueltas, el fondo del universo con paralaje, la lluvia de runas y la onda expansiva del estallido.
5. **El final**: el grimorio aprisiona, la Ira deja en 1 de vida y el dios queda aturdido dos segundos.
6. **Las armas con las texturas nuevas**: Tres Casas, La Última Palabra, Corona de Plumas y Derrame de Tinta deben dibujar sus velos, aros y chispas (antes fallaban al cargarlas).

## 12. Lo que sigue igual a propósito

El rayo que lanza el dios fuera del definitivo sigue la decisión de la v6.222: dibuja un conducto enorme y hiere con un cono estrecho (0,28 rad de semiancho) para que se pueda esquivar; el banco `densidad` lo midió otra vez en esta versión (4569 px de alcance, fuera del cono no hiere).
