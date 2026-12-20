# Estado de la v6.237 — TRABAJO EN CURSO (todavía NO publicada)

Fecha: 2026-12-20. Rama: `wip/v6.237`. **La versión 6.237 no está terminada**: no hay
Release, `main` no se ha tocado y `build.txt` sigue en 6.236.

## Qué está hecho

- **El código de la carta**, punto de control `5939a490` (aro del universo nacido del
  grito, Ira fundida con el shader, Arsenal de las consagradas, sombras de los jefes
  devorados) más este commit.
- **Este commit**: `AltarUnicoSistema.OnWorldUnload` (la voz del Arsenal vacío vuelve a
  nacer también al salir del mundo) y su comentario exacto; el banco nuevo del arnés
  `tools/arnes_v6224/V6237.cs` (modo `definitivo237`, sustituye a `definitivo234`, cuyo
  archivo `V6234.cs` se borró porque citaba miembros que ya no existen); el banco de
  figuras `V6233.cs` adaptado (solo entran armas mágicas consagradas, la voz del
  Arsenal vacío y las sombras del paisaje).
- **Compilación**: 0 errores y 0 warnings. md5 de `AethonMod.tmod`:
  `2b8e68e692d5d69f9a70a6eafc963f06` (40287694 B).

## El arnés: primera pasada del banco `definitivo237`

`bash tools/arnes_v6227.sh definitivo237 definitivo237 170` sobre ese binario:
**56 comprobaciones · 43 BIEN · 13 MAL · ROJO**, con 0 excepciones ajenas a la sonda.
Informe: `evidencias_v6237_wip/definitivo237_informe.txt`.

Está BIEN: el orden y la duración de las diez fases; el grito (tres ondas, 11 de daño y
0 por debajo de 12 de vida, cada una hiere una sola vez); la ola de bruma hasta 2600 px;
la Ira llega a 4560 px (hiere a 1900 y a 2500 px del ancla y ya no a 5000); cada haz nace
en el centro exacto de la geometría; los ojos rodean la geometría y sus rayos hieren; la
cámara sujeta al dios hasta que el aro nace y vuelve al jugador; las sombras arrastran y
aprisionan al jugador; el aro, la cámara y el dios comparten centro; el cerco
rectangular ya no existe; la Ira final no hiere; solo un definitivo por pelea.

Las 13 que fallan (sin diagnosticar del todo; las hipótesis hay que comprobarlas):

| # | Comprobación | Lo que midió | Hipótesis a revisar |
|---|---|---|---|
| 1 | El aro nace fundido (85 → 115) | alfa 0,00 en los ticks 84 y 85 | el fundido empieza EN 85 desde cero: corregir la expectativa del banco (84 → 0, 100 → 0,5, 115 → 1) |
| 2 | Las brumas del definitivo | sin detalle | ver qué subcondición falla en `Estaticas237` (nombres leídos por reflexión) |
| 3 | Un solo perfil de Ira con el universo en el contorno | ancho 0,85 · perlin 1 | comparar con `PerfilDeHaz.Ira()` y decidir si falla la expectativa o el perfil |
| 4 | Las tres conductas del universo en el catálogo | registradas = 10 | revisar las subcondiciones (el estallido carga 0, no 60) |
| 5 | Las ondas nunca matan | con 12 de vida → 1 tras la tercera onda, pero 0 al final del grito | **posible fallo real**: algo hirió al jugador entre los ticks 70 y 120 del grito (¿contacto con el dios clavado en el ancla?) |
| 6 | El aro nace con la ola de bruma | nacido en el tick 87 | nacimiento correcto; falla «entero a los 115»: revisar el muestreo de la alfa |
| 7 | El aro vive hasta el estallido y se apaga | sin detalle | revisar las subcondiciones por fase |
| 8 | El tirón: 64 px en la primera llamada | — | comparar `JugadorPresoDelDefinitivo.PreUpdateMovement` con la prueba |
| 9 | Quien quedó fuera entra en 14–17 llamadas | dentro en 80 · clavado en 80 | la ley apenas tira al llamarla a mano: revisar si depende de la velocidad o de un dato por tick |
| 10 | Los ojos cargan en cada figura | 80 · 285 · 105 · 210 · 90 | el banco esperaba 95 y 250: recalcular con la tabla de barridos de cada figura |
| 11 | La lluvia horaria de runas | nacidas 0 | **revisar**: ¿la lluvia solo nace con cliente con gráficos, o el banco no la muestrea? |
| 12 | El jugador queda en 1 de vida y no muere | vida mínima 0 | el mismo caso que la fila 5 |
| 13 | El dios es de hierro durante el definitivo | al acabar: hierro falso · daño 488/488 | revisar qué se espera al terminar el definitivo |

## Lo que falta para cerrar la versión

1. Revisar las 13 filas de arriba (corregir el banco o el mod según lo que diga el código).
2. Ejecutar los ocho bancos sobre el binario entregado: `definitivo237`, `figuras233`,
   `recuerdo222`, `guardado`, `vidadios`, `red`, `vacio` y `densidad`
   (`bash tools/arnes_v6227.sh <banco> <modo> <segundos>`), todos en VERDE.
   `figuras233` todavía no se ha ejecutado con los cambios de este commit.
3. Auditorías: `python3 tools/audita_texturas_v6209.py` y
   `python3 tools/paridad_localizacion_v6227.py`; guardar las evidencias en `tools/`.
4. `AethonMod/build.txt` a 6.237, recompilar (`bash tools/build_v6189.sh`, 0/0) y repetir
   los ocho bancos.
5. Documentos: `CHANGES_v6.237.md`, `notas_v6.237.md`, `INFORME-CONTINUACION-v6.237.md`,
   `PROMPT-PROXIMA-SESION.md` y `ATAQUE-DEFINITIVO-v6.237.md` (el estudio con su enlace va
   solo en los documentos; en los fuentes, «las arenas conocidas»).
6. Commit y push a `main` y a `wip/v6.237`, Release v6.237 con el md5 verificado tras
   descargarlo, copia del `.tmod` y de los documentos en `download/`.

## Lo que no se puede ver desde este entorno

Este sandbox no tiene gráficos: el arnés mide en un servidor dedicado. El aspecto (que
el shader del universo se vea solo en el contorno de la Ira, la bruma que oculta al dios,
el aro pintado) hay que mirarlo en el juego.
