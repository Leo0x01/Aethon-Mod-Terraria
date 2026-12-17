# v6.235 — LOS CAMBIOS

La carta trajo los errores del registro del jugador y tres peticiones sobre el jefe: la estela lanzada con la animación de la Ira, todo el cinematográfico con el dios en fase 3, y las sombras de la página atrayendo al jugador debajo de él antes de empezar. Todo está implementado y medido por el arnés.

## 1. Los errores del client.log
El registro de tu sesión traía dos errores distintos:

- **77 veces el mismo fallo** (`AethonSellado.AnilloSol`): durante la fase de los ojos del definitivo, el rayo del nacimiento de cada ojo se dibujaba con la librería de órbitas, que pinta sobre el lote vanilla — pero la corona lo llama desde dentro del lote VFX, donde el lote vanilla está cerrado. El dibujo moría con «Draw was called, but Begin has not yet been called» en cada frame de esa fase. Ahora el rayo es una **línea de la casa** (`VFXCore.Line`), del mismo lote que la corona, con el mismo grosor y color.
- **Cuatro texturas que no existen**: `GlowCircleWhite`, `MagicRing`, `SparkleStar` y `GlowOrb` (y otras dos dormidas: `GlowRay` y `TrailGlow`). Eran nombres ajenos pedidos por cuatro armas (Tres Casas, La Última Palabra, Corona de Plumas y Derrame de Tinta) con la ruta de la casa: esas texturas jamás existieron en el mod. Ahora piden las de la casa, que miden lo mismo que el código asumía:

| Nombre ajeno | Textura de la casa | Medida |
| --- | --- | --- |
| GlowCircleWhite | CirculoDeResplandorBlanco | 64×64 |
| MagicRing | AnilloMagico | 64×64 |
| SparkleStar | DestelloDeEstrella | 32×32 |
| GlowOrb | OrbeDeResplandorBlanco | 128×128 |
| GlowRay | EstelaDeResplandor | 32×8 |
| TrailGlow | EstelaDeResplandor | 32×8 |

Las escalas que asumían otro tamaño (cinco constantes en La Última Palabra y una en Derrame de Tinta) pasaron a dividir por la medida real, para que cada brillo mida los píxeles que pretendía.

## 2. La estela se lanza con la animación de la Ira
La estela del definitivo — el barrido del haz del universo — nacía ya encendida, con solo 20 ticks de línea de radar. Ahora se lanza como el ataque Ira de un Ser Exterior:

- **nace 40 ticks antes** (mientras la figura termina de nacer y brillar) y **carga 60 ticks**: la línea del radar, el temblor de pantalla que crece con la carga y la campanilla cada 36 ticks — lo mismo que hace la Ira del jefe;
- mientras carga, la estela **sigue a su presa despacio** (lerp 0,05), apuntándole medio arco antes, como nacía;
- **enciende exactamente donde encendía siempre**: el giro arranca en el mismo tick de la figura que en la v6.234 (el cubo: la vuelta larga gira entre los ticks 90 y 240 de su fase; el barrido corto, entre 270 y 315; el dodecaedro y el icosaedro igual que siempre);
- el rayo de sonido acompaña al **encendido**, no al nacimiento.

La carga es una constante de la conducta (`ConductaDelUniverso.CargaDelBarrido = 60`), y el banco comprueba que las dos conductas de barrido la llevan.

## 3. El cinematográfico entero con el dios en fase 3
El ataque definitivo ya no sale al cruzar el 66 %: su cine de fase queda solo en los cinco tentáculos, como antes de la v6.234. **Todo el cinematográfico vive en la fase 3**: al cruzar el 33 % de vida, el rugido anuncia y el definitivo nace. Como máximo hay **uno por pelea** (el banco lo comprueba esperando pasado el enfriamiento de 1500 ticks: no nace un segundo). El enfriamiento queda de válvula interna.

## 4. Las sombras atraen al jugador debajo del dios
El definitivo abre con una **fase nueva de 150 ticks** (la atracción):

- al empezar, la corona de sombras de la página **asoma en espiral** hacia el jugador (el mismo aviso de 60 t de la trampa espiral);
- en el tick 60 **lo abrazan** (el latigazo doble suena) y empieza el arrastre: las sombras tiran de la posición del jugador hacia el punto justo debajo del dios — donde luego convergen los rayos de los ojos y nace el cubo — robándole la velocidad de fuga; al llegar, lo sujetan;
- al acabar la fase, las sombras **se pliegan** y empieza el definitivo de siempre (la preparación y la cámara fija incluidas).

El arrastre lo firma `JugadorPresoDelDefinitivo` (mover a un jugador es cosa de su máquina, como el muro del cerco): tira de la posición a hasta 24 px por tick (más fuerte cuanto más lejos) y frena su velocidad. El punto de destino es `MetaDeLaAtraccion`: el ancla más 210 px hacia abajo.

### La coreografía nueva, en ticks
| Fase | Ticks del ataque | Duración |
| --- | --- | --- |
| Atracción | 0 – 149 | 150 t |
| Preparación | 150 – 239 | 90 t |
| Cerco | 240 – 299 | 60 t |
| Ojos | 300 – 449 | 150 t |
| Cubo | 450 – 819 | 370 t |
| Dodecaedro | 820 – 1009 | 190 t |
| Icosaedro | 1010 – 1304 | 295 t |
| Explosión | 1305 – 1454 | 150 t |
| Cámara | 1455 – 1499 | 45 t |
| Grimorio | 1500 – 1709 | 210 t |
| Aturdido | 1710 – 1829 | 120 t |

El ataque completo dura ahora **1830 ticks (30,5 segundos)**.

## 5. Lo que midió el arnés
Sobre el binario que se entrega (md5 `186f47458b79fe01570906618f38b9de`, compilado con 0 errores y 0 avisos):

| Banco | Comprobaciones | Resultado |
| --- | --- | --- |
| `definitivo234` (el ataque cinematográfico, reescrito para esta versión) | 37 | BIEN 37 · MAL 0 |
| `figuras233` (las figuras del Arsenal y el linaje del muñeco) | 44 | BIEN 44 · MAL 0 |
| `recuerdo222` (los seis haces nuevos del jefe Aethon Recuerdo) | 23 | BIEN 23 · MAL 0 |
| `densidad` (las letras por ataque y el haz del dios) | 19 | BIEN 19 · MAL 0 |
| `guardado` (lo guardado vuelve íntegro) | 17 | BIEN 17 · MAL 0 |
| `red` (lo escrito es lo leído) | 11 | BIEN 11 · MAL 0 |
| `vacio` (el banco sin mundo, de la v6.217) | 5 | BIEN 5 · MAL 0 |
| `vidadios` (el incremento del grimorio en la vida del dios) | 3 | BIEN 3 · MAL 0 |

Los valores nuevos del definitivo: el cruce del 66 % deja 900 ticks sin nacer nada; el del 33 % arranca el definitivo solo 181 ticks después de bajar la vida (el rugido); las once fases duran exactamente 90·60·150·370·190·295·150·45·210·120·150; el arrastre de las sombras deja al muñeco **a 0 px del punto debajo del dios** (visto a 246 px al empezar) con 7 sombras vivas; y pasado el enfriamiento no nace un segundo (usos 1), con la coreografía normal siguiendo después.

El documento técnico del ataque, con la línea de tiempo nueva, es `ATAQUE-DEFINITIVO-v6.235.md`.
