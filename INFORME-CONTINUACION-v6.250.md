# Informe de continuación — versión 6.250

Fecha: 25 de diciembre de 2026
Archivo entregado: `AethonMod.tmod`, 40344140 bytes, md5 `78b56eca418ef3418cc18f41638f29b1`
Compilación oficial: Compilation finished with 0 errors and 0 warnings

## 1. Lo pedido y su estado

Todo lo pedido está programado y dentro del `.tmod`. Los 18 bancos de la casa corrieron contra esta compilación y quedaron en verde: 769 comprobaciones, 769 bien, 0 mal.

| Petición | Estado | Dónde está |
|---|---|---|
| Aethon Recuerdo de luz persigue al jugador, siempre desde atrás, y lanza proyectiles que lo buscan | Programado y compilado | `RecuerdoDelDios.cs`, `PernoDeRecuerdoProyectil.cs` |
| Aethon Recuerdo oscuro rodea a Aethon Sellado y también lanza proyectiles que persiguen | Programado y compilado | `RecuerdoDelDios.cs` |
| Se quitan los proyectiles que lanzaba Aethon Sellado durante la cinemática | Programado y compilado | `AethonSelladoDefinitivo*.cs` |
| Al final, los recuerdos que siguen vivos entran al grimorio y se apagan | Programado y compilado | `AethonSelladoDefinitivoFinal.cs`, `RecuerdoDelDios.cs` |
| Aethon grita y desaparece en bruma densa, que se contrae en su centro | Programado y compilado | fases GRITO FINAL y BRUMA |
| Agujero rúnico supremo con lente gravitacional: absorbe al jugador y traga partículas que hieren, 5 segundos | Programado y compilado | `AgujeroRunicoDelFinalProyectil.cs`, `ParticulaAbsorbidaProyectil.cs`, `SistemaLenteDeAgujeroNegro.cs` |
| Implosión: el límite del campo se contrae al centro y quita 100 de vida; al llegar al centro desaparece | Programado y compilado | `AethonSelladoDefinitivoFinal.cs`, `JugadorPresoDelDefinitivo.cs` |
| El agujero se contrae mientras su lente desaparece | Programado y compilado | fase COLAPSO |
| Estallido con diez ondas que empujan y hacen 11 de daño: 4 rápidas, 3 más lentas y 3 lentas | Programado y compilado | fase ESTALLIDO, `AgujeroRunicoDelFinalProyectil.cs` |
| Fallo hallado por las pruebas: una misma onda del estallido hería dos veces, y otra se saltaba si el jugador corría hacia dentro | Corregido: cada onda hiere una sola vez a cada jugador y ninguna se salta (también en el grito) | `AethonSelladoDefinitivoFinal.cs`, `AethonSelladoDefinitivo.cs` |
| No volver a tocar el ataque de ira del jefe | Respetado: no se cambió | — |
| El menú proyecta el bioma del mundo interior: 1 sombra por cada 10 niveles de despertar y 1 por jefe devorado, con las estadísticas de todos los personajes que tengan el grimorio del eterno, tope 33 | Programado y compilado | `MenuDelEterno.cs`, `CieloInteriorEterno.cs` |
| El error al abrir el servidor multijugador | Diagnosticado: memoria del PC agotada (ver las notas); sin cambio de código | — |

## 2. Las pruebas

Los 18 bancos de la casa corrieron contra esta compilación y quedaron en verde: 769 comprobaciones, 769 bien, 0 mal.

Resultado de cada banco contra esta compilación:

| Banco | Comprobaciones | Bien | Mal | Resultado |
|---|---|---|---|---|
| `llegada240` | 120 | 120 | 0 | VERDE |
| `definitivo238` | 79 | 79 | 0 | VERDE |
| `figuras233` | 47 | 47 | 0 | VERDE |
| `recuerdo222` | 23 | 23 | 0 | VERDE |
| `guardado` | 17 | 17 | 0 | VERDE |
| `vidadios` | 3 | 3 | 0 | VERDE |
| `red` | 11 | 11 | 0 | VERDE |
| `vacio` | 5 | 5 | 0 | VERDE |
| `densidad` | 19 | 19 | 0 | VERDE |
| `cima244` | 82 | 82 | 0 | VERDE |
| `hambre245` | 81 | 81 | 0 | VERDE |
| `fases246` | 41 | 41 | 0 | VERDE |
| `eventos247` | 81 | 81 | 0 | VERDE |
| `grito247` | 10 | 10 | 0 | VERDE |
| `burla248` | 21 | 21 | 0 | VERDE |
| `altar249` | 28 | 28 | 0 | VERDE |
| `menu250` | 35 | 35 | 0 | VERDE |
| `final250` | 66 | 66 | 0 | VERDE |

## 3. Lo que queda abierto

- **Publicar la versión en GitHub.** El commit y la etiqueta `v6.250` están en el repositorio local, pero este
  entorno no tiene credencial para subirlos ni para crear el release con el `.tmod`.
- **Ver el menú y el final de la cinemática en el juego real.** Aquí solo se pudo comprobar el comportamiento,
  no el aspecto.
- **El error del servidor multijugador** se debe a la memoria del PC; no hay nada que corregir en el mod.
- **Código muerto conservado:** la clase `HazDeLaSentenciaFinalProyectil.cs` no se usa y se deja tal cual, por
  no borrar archivos del proyecto sin permiso.
