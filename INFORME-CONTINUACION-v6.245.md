# Informe de continuación — v6.245

**Binario entregado:** `AethonMod_v6.245.tmod` · 40.298.413 bytes ·
md5 `9852a4a52103b353bcf9afcaf9d66e94`. Compilado con tModLoader 2026.09.3.1: 0 errores, 0 warnings.
Versión cerrada el 22 de diciembre de 2026. La v6.244 no se publicó aparte:
su contenido va dentro de esta versión.

## 1. Lo que pidió el dueño y en qué quedó

| Pide | En qué quedó |
|---|---|
| Dos relojes del hambre ligados: el porcentaje que ve el jugador y una probabilidad interna que crece con él y estalla al 100 % | Hecho. De 0 % a 90 % la probabilidad es 1 %; del 91 % al 99 % sube 5 % por punto (5 % … 45 %); al 100 % la oleada salta en ese instante |
| Conservar y documentar el código de combate del dios que no se usa | Hecho: nueve piezas documentadas una por una en el código (sección 5 de las notas) |
| En multijugador, todo lo del grimorio es de cada jugador | Auditado y medido con dos muñecos (documento `AUDITORIA-INDEPENDENCIA-v6.245.md`). Quedan tres cosas compartidas, dichas tal cual |
| El botín de Aethon Sellado para cada jugador, una copia cada uno | Hecho: cada jugador activo recibe lo que le falte de las cinco piezas |
| Aethon Recuerdo como minion de Aethon Sellado, invocado por una cinemática, con menos vida y más proyectiles | Diseñado; se programa en la v6.246 (sección 4) |
| Cada fase del dios con sus ataques cinematográficos, mínimo tres fases, cada una más compleja | Diseñado; se programa en la v6.246 (sección 4) |
| La prueba real con dos clientes la hace el agente | Preparada: parámetros de arranque confirmados en el ensamblado del juego (sección 5); corre después de la v6.246 |
| Ideas nuevas para el mod | En la respuesta del chat de esta entrega |

## 2. Decisiones tomadas sin poder preguntar

1. **Cuándo se tira el dado por debajo del 91 %.** El dueño fijó la probabilidad (menos del 5 %) pero no cada cuánto se tira. Se eligió una sola tirada por «momento» de hambre (cada seis minutos): con eso un libro que no come estalla antes del 91 % en el 8,65 % de los casos. La otra opción (un dado por punto, 91 dados) daba un 59,9 % y se descartó.
2. **Ganar la oleada sacia el libro.** La victoria ahora pone el hambre en 0 %. Sin eso, con la regla nueva, un libro que ganara su oleada sin bajar del 100 % habría vuelto a estallar cada cinco segundos.
3. **El libro guardado fuera de la bolsa conserva su hambre** (por ejemplo 37 %), porque el respaldo de los momentos no sabe cuánto comió el libro. Ese respaldo solo manda cuando el reloj no sabe nada.
4. **La oleada de hambre sigue siendo un solo evento por mundo.** Hacerla por jugador es reescribir el motor de oleadas; queda documentado como versión propia.

## 3. Evidencia

Lista completa sobre el `.tmod` entregado (md5 `9852a4a52103b353bcf9afcaf9d66e94`), servidor dedicado de tModLoader, un banco detrás de otro:

| Banco | Comprobaciones | BIEN | MAL | Resultado |
|---|---|---|---|---|
| `llegada240` | 118 | 118 | 0 | VERDE |
| `definitivo238` | 75 | 75 | 0 | VERDE |
| `figuras233` | 47 | 47 | 0 | VERDE |
| `recuerdo222` | 23 | 23 | 0 | VERDE |
| `guardado` | 17 | 17 | 0 | VERDE |
| `vidadios` | 3 | 3 | 0 | VERDE |
| `red` | 11 | 11 | 0 | VERDE |
| `vacio` | 5 | 5 | 0 | VERDE |
| `densidad` | 19 | 19 | 0 | VERDE |
| `cima244` | 82 | 82 | 0 | VERDE |
| `hambre245` | 81 | 81 | 0 | VERDE |
| **Total** | **481** | **481** | **0** | **VERDE** |

Además: auditoría de texturas FALLOS: 0; paridad de localización FALLOS: 0 (407 claves en
español y en inglés); excepciones ajenas a la sonda: 0 en cada banco.

## 4. Lo que viene: la v6.246

El dios ya cambia de fase por vida (66 % y 33 %). La v6.246 le da a cada fase su propia cinemática:

1. **Fase 1 — «La rueda solar»**: con la vida por debajo del 83 %, el dios se detiene y gira un abanico de rayos solares hacia la presa, con dos haces anclados a su anillo. Usa el rayo y el haz solares que se conservaron.
2. **Fase 2 — «El recuerdo convocado»**: al cruzar el 66 % el dios invoca a Aethon Recuerdo como minion (vida reducida, sin barra de jefe, sin música y sin botín), que orbita al dios y lanza andanadas de proyectiles. Si el minion cae, el dios guarda duelo: se detiene 180 ticks y queda expuesto.
3. **Fase 3 — el rugido final**: el rugido actual, el ataque definitivo y el Recuerdo en frenesí (reinvocado si murió).

Cada fase se prueba con su propio banco y después corre la lista completa.

## 5. La prueba real con dos clientes

Los parámetros de arranque del cliente de tModLoader se confirmaron leyendo su ensamblado (`tModLoader.dll`): `-join` (o `-j`) con la dirección, `-port`, `-player` (o `-plr`) con el nombre del jugador, `-pass`. El plan: un servidor local con `-maxplayers 2`, dos clientes bajo Xvfb con gráficos por software, cada uno con su jugador (`-player Alfa`, `-player Beta`) y una sonda de cliente que escribe el informe. Corre sobre la v6.246.
