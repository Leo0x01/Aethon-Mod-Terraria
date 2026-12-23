# Estado de la versión 6.249 — trabajo sin terminar

Fecha: 23 de diciembre de 2026. La versión 6.249 NO está terminada y NO está publicada: la última
versión buena sigue siendo la 6.248 (etiqueta `v6.248` en `main`).

- Archivo compilado de pruebas: 40.325.139 bytes, md5 `d0a91d669edd78ecd9da7bd2c54685b7` (`AethonMod_v6.249_EN_PRUEBAS.tmod`). Compila con
  0 errores y 0 avisos, pero tiene el defecto descrito abajo.
- Código guardado en la rama de trabajo `wip/v6.240` de GitHub.

## Lo que está hecho y comprobado

La pelea con Aethon Sellado:

- Aethon Recuerdo se usa dentro de la cinemática de las geometrías, dibujado con sus versiones de luz
  hechas solo con código, y al terminar la cinemática desaparece metiéndose en el jefe.
- El destello de cada cambio de fase se dibuja por código (ondas del grito de fase), sin las texturas
  rectangulares alargadas.
- La pelea ya no tiembala; solo tiembla el cambio de fase, con un temblor rápido y corto.
- La estela de la Ira lleva el shader de universo en todo el cono y se queda solo con el contorno.

El mundo interior en multijugador (bolsillo por jugador), banco `bolsillo249` sobre un servidor
dedicado: 25 comprobaciones, 20 en bien. Entrada de dos jugadores con dos bolsillos distintos,
estampado de la piel invisible, el llano de obsidiana y el pilar, aparición junto al pilar, aislamiento
entre los dos, la tregua de la llegada, el dios con su presa y el final sin bolsillos vivos.

## Lo que NO funciona

Al salir del bolsillo (por el pilar, por su cuenta, por desconexión o por muerte) el cielo del
servidor NO vuelve a su estado: quedan en el cielo la obsidiana, el pilar y la piel invisible. Cinco
comprobaciones del banco fallan por esto y por el punto exacto donde aparece el jugador al volver.

Dentro de `Entrar` la foto se toma ANTES de estampar, así que el orden no es la causa. Queda por mirar si `Liberar` llega a ejecutar `Restaurar` con la foto viva (por qué la foto sería nula) y qué dejan realmente las casillas muestreadas al salir.

También falla la medida del punto donde aparece el jugador al volver tras una desconexión (queda a
10 píxeles del punto esperado): puede ser la medida del banco o un detalle del teletransporte.

## Lo que falta para terminar

1. Arreglar la devolución del cielo en `AethonMod/Content/Systems/BolsilloInterior.cs`.
2. Recompilar (`bash tools/build_v6189.sh`) hasta «0 errors and 0 warnings».
3. Pasar el banco del bolsillo en verde: `bash tools/arnes_v6227.sh bolsillo249 bolsillo249 60`.
4. Correr la lista completa: `bash tools/repite_bancos_v6249.sh` (dieciséis bancos; no se corrió sobre
   este archivo).
5. Cerrar y publicar: `python3 scripts/cierra_v6249.py`, commit, `git push` de `wip/v6.240`,
   `bash tools/publica_github.sh 6.249 notas_v6.249.md`.

## Lo que no se pudo probar

- Dos clientes de juego reales conectados a un mismo servidor (el sandbox no lo permite).
- El aspecto en pantalla del bolsillo, del destello de fase, del cono de universo y del sol de código
  de Aethon Recuerdo: el servidor de pruebas no tiene pantalla.
