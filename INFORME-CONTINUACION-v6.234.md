# INFORME DE CONTINUACIÓN — v6.234

## Estado
- Ramas `wip/v6.234` y `main` a la par. Los tres puntos de la carta están implementados, medidos y documentados; ver `CHANGES_v6.234.md` y `ATAQUE-DEFINITIVO-v6.234.md`.
- Compila con 0 errores y 0 advertencias (versión 6.234 en `AethonMod/build.txt`).
- El binario entregado es el de md5 `8d24e7a96645bf6866d9d53ac234380e` (40 274 205 bytes). Sobre él pasaron siete de los ocho bancos del arnés y las dos auditorías (texturas 0 fallos, paridad de localización 0 fallos); `densidad` pasó (19 de 19) sobre la compilación inmediatamente anterior, que solo se diferencia en los dos nombres de proyectil nuevos.
- **Release**: se publica con `tools/publica_github.sh 6.234 notas_v6.234.md` desde el commit que contiene este informe; el guion vuelve a bajar el `.tmod` de GitHub y compara su md5 con el local.

## Lo que se hizo
1. **La estrella del libro sigue al cursor** (commit `f0ba9ab0`): el guía `TrioGuiado` deja pasar a la estrella del libro y la estrella deja de cazar mientras vuela al cursor.
2. **El daño de la Ira llega a los bordes del haz del grimorio** (commit `ef89de7e`): el daño cubre el cuerpo entero del plasma, hiere a la caja del enemigo que lo toca y el largo que hiere es el que se dibuja (`ActividadDelLaser`). El banco `figuras233` lo mide (44 comprobaciones).
3. **El ataque definitivo** (commits `56717bbb`, `e363a5bd` y `0fd96369`): `AethonSelladoDefinitivo.cs` (diez fases, 1680 t), `AethonSelladoDefinitivoDibujo.cs` (las figuras, los rayos del nacimiento, el vaivén del aturdido), `VFX/Libreria/ConductasDelUniverso.cs` (el Barrido del Universo en cuatro conductas), la capa del universo en `Efectos.Conducto`, `RunaOrbitanteDelSelloProyectil`, `HazDeLaSentenciaFinalProyectil` (la Ira final sin daño) y `JugadorPresoDelDefinitivo` (el cerco y el aprisionamiento). La cámara fija vive en `CamaraCine.Fijar`/`Soltar`. La especificación mejorada se adaptó a las herramientas del mod: cada figura hace su propio barrido (el cubo la larga y la corta, el dodecaedro solo la corta, el icosaedro la larga) y el cubo se ensambla desde seis caras sueltas.
4. **El banco del definitivo** (`tools/arnes_v6224/V6234.cs`, modo `definitivo234`, commit `3adf3eb2`): 50 comprobaciones en VERDE. Al diseñarlo salieron dos fallos del mod, ya corregidos: el cerco dejaba escapar al jugador en mitad de las figuras porque la condición miraba el reloj de la fase en curso (commit `4ba04b80`), y la entrada por umbral del definitivo dejaba el reloj de la primera fase en −1 un tick (corregido en `3adf3eb2`: las dos entradas corren la primera fase en el mismo tick).
5. **El banco `densidad`** (commit `85aa5f3e`): estaba rojo porque su red de tiempo tenía los segundos multiplicados por 60 dos veces y nunca disparaba; lanzado con 150 s, el arnés lo cerraba a mitad de la fase 3 sin veredicto. Corregido y lanzado con 240 s: 19 comprobaciones en VERDE. Mide el haz del dios: alcanza 4569 px sobre su eje y fuera del cono no hiere.
6. **Los textos** (commits `85aa5f3e` y `8d24dce0`): el compilador había añadido el nombre de los dos proyectiles nuevos solo en inglés; se dieron de alta en los dos idiomas y la paridad quedó en 0 fallos. Recompilado: ese es el binario entregado.
7. **El documento técnico** `ATAQUE-DEFINITIVO-v6.234.md`: la adaptación de la especificación punto por punto, la línea de tiempo con los ticks exactos de cada fase, la línea de cada figura, los umbrales y el enfriamiento, el cerco, el final, la red, los archivos de la casa, lo medido por el banco y qué mirar en el juego.

## Lo que NO se pudo hacer
- **Verificación visual y de sonido**: este sandbox no tiene ventana gráfica ni audio. El haz nuevo con el universo de fondo y su paralaje, la cámara fija, el ensamblaje del cubo, las figuras dentro del definitivo, la onda expansiva y el vaivén del aturdido no se vieron; solo se comprobaron por su lógica en servidor.
- **La Ira del dios hasta sus bordes (el punto 2b)**: no se aplicó, por decisión. Su conducta dibuja un conducto enorme; si hiriera con toda la silueta, el rayo sería casi imposible de esquivar. Se mantiene el cono estrecho de la v6.222. Si se quiere, el cambio es una sola constante (`SemianguloDeColision` de `ConductaIraDelJefe`, en `VFX/Libreria/ConductasDeHaz.cs`), y después hay que volver a correr `densidad` y ajustar su comprobación del cono.

## Pendiente, en orden
1. **Ver en el juego** lo que el arnés no puede ver (la lista está en `ATAQUE-DEFINITIVO-v6.234.md`, sección 11): la cámara, el ensamblaje del cubo, el haz con el universo de fondo, la lluvia, la explosión con su onda expansiva y el final con el aturdido.
2. **Si el usuario lo pide**, hacer que el rayo del dios hiiera hasta sus bordes (punto 2b) y ajustar el banco `densidad`.
3. No queda nada más de la v6.234.

## Para restaurar el entorno en una sesión nueva
- Clonar con el ayudante de credenciales de la casa y restaurar con `bash tools/restaura_entorno_v6227.sh`.
- La paridad de localización necesita el analizador de textos: si falta, `pip install --target /home/z/my-project/.work/pylibs hjson` (en esta sesión faltaba tras el reciclado del sandbox).
- Los bancos se lanzan con `bash tools/arnes_v6227.sh <nombre> <modo> <segundos>`; el del definitivo con 89 s y el de densidad con 240 s. El guion `/home/z/my-project/scripts/repite_bancos_v6234.sh` corre los ocho seguidos y deja el resumen en `arnes/salida/bancos_finales_v6234.txt`.
