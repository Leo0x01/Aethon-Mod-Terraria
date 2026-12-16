# INFORME DE CONTINUACIÓN — v6.233

## Estado
- Rama `wip/v6.233`, con los cambios sin publicar. Compila con 0 errores y 0 advertencias (recompilada al cierre de esta sesión, con los fuentes definitivos).
- Auditoría de texturas: 0 fallos. Paridad de localización es-ES / en-US: 0 fallos.
- **NO publicada**: la casa exige el arnés en verde antes de publicar, y los bancos no se corrieron en esta versión.

## Lo que se hizo
Ver `CHANGES_v6.233.md`: los puntos 1 al 9 de la carta están implementados en código.

## Lo que NO se pudo hacer
- **Bancos del arnés**: no se ejecutaron. El banco nuevo `tools/arnes_v6224/V6233.cs` (modo `figuras233`) quedó diseñado pero NO escrito.
- **Punto 10 de la carta** (analizar los mods más populares, qué los hace divertidos y dar ideas para el proyecto): no se empezó.
- **Verificación visual y de sonido**: este sandbox no tiene ventana gráfica ni audio. Los anillos en profundidad, las estelas, el estallido nuevo y el lazo de la Ira no se vieron ni se oyeron.

## Pendiente, en orden
1. **Recompilar** con `bash tools/build_v6189.sh` desde la raíz del repositorio.
2. **Escribir el banco `V6233.cs`** y añadir sus dos líneas de despacho en `tools/arnes_v6224/Sistema.cs`: en `Preparar()`, `if (_modo == "figuras233") { PrepararSinJefeV6217(); return; }`; en `Paso()`, `if (_modo == "figuras233") { PasoFiguras233(); return; }`. Patrón: el de `V6231.cs` (`C233`, `Estaticas233`, `Cerrar233`, `Informe(null)`, `Terminar`).
3. **Correr el arnés**: `bash tools/arnes_v6227.sh figuras233 figuras233 60` y los bancos de las figuras (`cubosolar224`, `dodecaedro230`, `icosaedro231`).
4. **Actualizar lo que la carta cambió** en los bancos viejos, que ahora esperan cosas que ya no existen:
   - `V6224b.cs`: los textos viejos de las armas («cubo de caras espaciadas», «tres veces») y «la esfera deja estela degradada ámbar→blanca» (la estela ahora es violeta → azul → blanca); la llamada a `GeometriaDelCuboSolar.EncendidoDeMarco`.
   - `V6231.cs` y `V6230.cs`: las etiquetas que hablan de «brasas» y de los polvos del estallido.
5. Con el arnés en verde: publicar con `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.233 notas_v6233.md`.
6. **El punto 10**: investigar con búsqueda web (con fuentes reales) y entregar el análisis como documento en `download/`.

## El diseño del banco `figuras233` (lo que debe comprobar)
- **Estelas**: las tres figuras tienen estela; su pintura es la rampa de tres colores (118,66,206 → 132,168,255 → 226,234,255) de 96 px; `CapasDe` devuelve cuatro capas; `LlevaRunas` es verdadero para las tres y falso para una flecha; `PasoDeLasRunas = 34`, `VidaDeLasRunas = 150`; no hay clases sin resolver.
- **El odómetro**: al empujar (100,100), (110,100), (130,100) el `Odometro` vale 30 y `TickDelUltimoAvance` es el tic del último empuje; `PuntoAlRetroceso(0 / 10 / 30 / 45)` devuelve (130,100) / (120,100) / (100,100) / (100,100); con un salto mayor que `SaltoMaximo` el camino se reinicia.
- **El estallido**: `VidaDeLaBruma = 54`, `TicksDeLaOnda = 14`, `Apertura(0) = 0`, `Apertura(54) = 1`, `Vuelo(0,30) = 0`, `Vuelo(30,30) = 1`; `EstallidoDeLaFigura` ya no tiene `SoltarPolvo` ni `SoltarChispa`.
- **Los anillos**: la fracción de `LibreriaDeSigilos.EnElFrente` en 720 muestras está entre 0,47 y 0,53; cada pintor llama dos veces a su dibujo de anillos con `frente` en falso y dos con verdadero, en el orden atrás → tanda lejana → sol → tanda cercana → adelante.
- **La ola de brillo**: con la postura quieta ninguna cara está encendida; con la postura de brillo completa lo están todas; a mitad de cierre unas sí y otras no.
- **El arsenal**: las tres figuras entran sin razón en contra; los textos ES y EN son exactos; ninguna mención a «atril» en el código ni en la localización; `DespertarDeLaRanura = {40, 80, 120}`, `DespertarDeLaInteligencia = 120`; con el libro a despertar 119 la inteligencia está cerrada y a 120 se abre.
- **El linaje**: un proyectil nacido bajo captura es del grimorio y golpea al muñeco anclado; el mismo sin captura no lo golpea.
- **La Ira** (por reflexión, por ser interna): `ElPuntoEstaEnElHaz` acepta el borde (24 con un semiancho de 40) y rechaza 24,5, la punta y la boca; `KBordeDelHaz = 0.60`.
- **Las hijas**: `DespertarGrimorio.EsEstrellaHija` es verdadero para las tres; `DibujarArosDetras` figura en las tres hijas y no en la gigante roja.

## Puntos de atención
- **El token de GitHub vive guardado en `/home/z/my-project/.github_token`** (petición expresa del usuario: «este token debes guardarlo siempre si o si»). Está fuera del repositorio publicado. Nunca copiarlo dentro de `Aethon-Mod-Terraria` ni imprimirlo en una respuesta.
- `PolvoAnilloDeOnda` y los polvos que usaban las figuras conservan su clase y su PNG, aunque las figuras ya no los sueltan.
- Los guardados con un Trío del Eterno en el inventario pierden ese ítem (desde la v6.232).

## ESTADO FINAL — 16 de diciembre de 2026, 12:20

**Compilación definitiva:** `Compilation finished with 0 errors and 0 warnings` · 40.264.352 B · md5 `aead71599e1c206cafb551179185f03e`.
**Auditorías:** texturas `FALLOS: 0` · paridad de localización `FALLOS: 0` (403 claves en los dos idiomas).

**El arnés (servidor sin gráficos) sobre esta compilación:**

| Banco | Resultado |
| --- | --- |
| `figuras233` (el nuevo: las figuras, el Arsenal, el linaje y la Ira) | 44 comprobaciones · 44 bien · 0 mal · VERDE |
| `cubosolar224` | 60 · 60 · 0 · VERDE |
| `dodecaedro230` | 23 · 23 · 0 · VERDE |
| `icosaedro231` | 20 · 20 · 0 · VERDE |
| `runas222` | 7 · 7 · 0 · VERDE |
| `estelar224` | 12 · 12 · 0 · VERDE |
| `armas225` | 9 de 11 al correrlo; sus dos expectativas viejas ya se actualizaron en el banco (17 estelas registradas y resueltas; el consejo nuevo de la carta) y falta volver a correrlo |
| `estelas` | 94 de 98: sus cuatro rojas esperan las 27 clases de la v6.220 y desde la v6.225 el registro tiene 17 (las diez armas retiradas); el banco no se actualizó en esta versión |

Excepciones ajenas a la sonda: 0 en todos los bancos verdes.

**Lo que el arnés NO puede ver:** este sandbox no tiene gráficos ni audio. Los anillos a media profundidad, las estelas en cinco capas, el brillo por cara, el estallido y el lazo `RayoConcentradoLoop.ogg` solo se comprueban por sus números y su código; hay que verlos y oírlos en el juego.

**Lo que pasó con el sandbox:** el clon se recicló a mitad del trabajo y se perdió todo lo que no estaba publicado. La versión se reconstruyó desde los scripts guardados en `/home/z/my-project/scripts/` (`renombra_arsenal_v6233.py`, `ola_de_caras_v6233.py`, `sin_polvo_figuras_v6233.py`, `ira_v6233.py`, `arsenal_v6233.py`, `repara_tooltips_v6233.py`, `anillos_a_mitad_v6233.py`, `estelas_figuras_v6233.py`, `lineaje_v6233.py`, `arnes_v6233.py`, `arnes_v6233_viejos.py` y las copias de `scripts/nuevos_v6233/`), que es la forma de volver a levantarla si vuelve a pasar: sobre la v6.232 limpia, en la rama `wip/v6.233`, con `build.txt` en 6.233.

**Regla para la próxima sesión:** después de cada tramo, `bash /home/z/my-project/scripts/copia_seguridad_v6233.sh <etiqueta>` (guarda las fuentes fuera del clon, en `/home/z/my-project/.work/copia_v6233/`), y publicar en cuanto el arnés esté en verde.

**Pendiente de esta versión:** el informe del punto 10 (qué hace divertidos a los mods populares e ideas para Aethon) no se terminó; las notas de las fuentes abiertas quedaron en `/home/z/my-project/download/notas_mods_populares_v6233.md` para escribirlo.

## EL SEGUNDO TURNO — 16 de diciembre de 2026, tarde

El sandbox se recicló otra vez entre turnos y el clon volvió a perderse, pero esta vez no se perdió nada: el código de la v6.233 ya estaba en GitHub (rama `wip/v6.233`, `main` y la etiqueta en el commit `2dc97731`). El clon se rehízo desde GitHub y el entorno de compilación se restauró con `tools/restaura_entorno_v6227.sh` y `tools/restaura_arnes_v6227.sh`.

**La Release ya está publicada:** https://github.com/Leo0x01/Aethon-Mod-Terrario/releases/tag/v6.233 — la publicación de la mañana había quedado en BORRADOR (por eso la orden de esa sesión no la confirmó); se publicó con `scripts/termina_release_v6233.sh`, con el `.tmod` de 40.264.352 B (md5 `aead71599e1c206cafb551179185f03e`, la compilación verificada) y las notas de la versión.

**El arnés sobre esa misma compilación, ahora completo:** ocho bancos en VERDE y sin excepciones ajenas a la sonda —

| Banco | Resultado |
| --- | --- |
| `figuras233` | 44 · 44 · 0 · VERDE |
| `cubosolar224` | 60 · 60 · 0 · VERDE |
| `estelas` | 98 · 98 · 0 · VERDE (expectativas corregidas: el registro tiene 17 clases desde que la v6.225 retiró las diez armas de estela, no las 27 de la v6.220) |
| `dodecaedro230` | 23 · 23 · 0 · VERDE |
| `icosaedro231` | 20 · 20 · 0 · VERDE |
| `armas225` | 11 · 11 · 0 · VERDE (expectativas corregidas: 17 estelas registradas y resueltas; el consejo nuevo de la carta) |
| `runas222` | 7 · 7 · 0 · VERDE |
| `estelar224` | 12 · 12 · 0 · VERDE |

Las correcciones de expectativas viven en `scripts/arnes_v6233_viejos.py` y ya están en el repositorio (`tools/arnes_v6224/V6220b.cs` y `V6225.cs`): el icono del Cubo Solar medido como lo que es desde la v6.232 (un cubo de tres caras de colores), la bolsa con TRES armas (el arma de la Ira murió en la v6.232), el rastro como sistema de estelas, el texto de la carta, y el número de versión.

**Los modos auxiliares del arnés** (`vidadios`, `vacio`, `densidad`, `dibujo`, `red`, `recuerdo222`, `guardado`, `mbanco`, `banco`) terminan en rojo sin resumen cuando se lanzan sin su montaje propio (jefe o ataques forzados); nunca formaron parte del conjunto verde de la casa y quedan sin verificar en esta versión. Sus registros están en `/home/z/my-project/.work/arnes_v6233_<modo>.log`.

**El punto 10 está entregado:** el informe «Los mods populares de Terraria — qué los hace divertidos y qué puede aprender Aethon» (`Informe-Mods-Populares-y-Aethon-v6233.docx`, con su copia en PDF) está en `download/` y también en el repositorio. Analiza Calamity, Thorium, Fargo's Souls y Terraria Overhaul con siete fuentes abiertas y citadas, y propone siete ideas por prioridad; la verificación del documento (14 páginas, capítulos 1 a 9 completos, cuatro tablas, sin páginas en blanco ni restos de plantilla) está en `scripts/revisa_pdf_informe_v6233.py`.

**Regla de la casa, reforzada por el usuario:** cada pieza que termina se publica en GitHub en ese momento (`GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh <vers> notas_<vers>.md`, o empuje directo para los cambios de documentos); el token vive solo en `/home/z/my-project/.github_token` y no se imprime nunca.

## EL TERCER TURNO — los modos auxiliares del arnés

Los nueve modos auxiliares que quedaban sin verificar ya tienen su sitio. El diagnóstico: los bancos de la vieja escuela (v6.217–219) funcionaban —sus comprobaciones estaban BIEN— pero escribían su veredicto para lectura humana, y el guion de la v6.227 exige la línea «RESUMEN: N comprobaciones · BIEN X · MAL Y · resultado: VERDE», así que los marcaba en rojo aunque todo estuviera bien. El parche `scripts/arnes_v6233_convencion.py` les enseña la convención (contadores en `Comprobar218/219` y el RESUMEN en su cierre) sin tocar el mod, y a `recuerdo222` le corrige una expectativa desfasada.

**Ahora en VERDE, con su RESUMEN:**

| Banco | Resultado | Qué comprueba |
| --- | --- | --- |
| `guardado` | 17 · 17 · 0 · VERDE | lo guardado vuelve íntegro (v6.218) |
| `red` | 11 · 11 · 0 · VERDE | lo escrito por el cable es lo leído (v6.218) |
| `vidadios` | 3 · 3 · 0 · VERDE | el incremento del grimorio en la vida del dios (v6.219) |
| `vacio` | 5 · 5 · 0 · VERDE | las figuras ajenas no arden en el campo del vacío y el testigo sí (v6.217) |
| `recuerdo222` | 23 · 23 · 0 · VERDE | las seis conductas del Recuerdo (v6.222) |

**El fallo de verdad que encontró `recuerdo222` (y su corrección):** su expectativa decía que las cinco conductas del Recuerdo deben tener «número > 12» en el catálogo de conductas. Eso era cierto en la v6.222, cuando el catálogo tenía más de doce entradas; pero las cartas posteriores lo vaciaron (la v6.224 retiró las quince armas «borralas todas» y la v6.232 el arma de la Ira) y hoy el catálogo son siete entradas: las dos Iras que quedan (la del grimorio y la del jefe, números 0 y 1) y las cinco del Recuerdo (números 2–6). La regla de la carta de fondo —ir al final, detrás de las de arriba— se sigue cumpliendo; el número absoluto era un artefacto del tamaño de entonces. La comprobación ahora mide lo que la regla dice de verdad: que las cinco del Recuerdo tienen número mayor que la Ira del jefe.

**Los que quedan con veredicto humano (sin convención, documentados):**
- `banco` — la montura estelar con sus 19 fases de controles (v6.217): sus mediciones están en el informe, pero sus veredictos son por lectura; convertirlo exigiría contar sus 19 fases.
- `mbanco` — la montura en el hueco de red multijugador (v6.217): igual que el anterior.
- `dibujo` — la sonda de dibujo de la montura (v6.214): en un servidor sin GPU la mayoría de sus comprobaciones son NO MEDIBLES por diseño.
- `densidad` — el cono del jefe (v6.221): necesita su montaje propio (jefe activo y rondas de medición con más segundos); con 60 s y sin ataque forzado se queda a medias.

Con esto, los bancos en VERDE del arnés de la casa sobre la compilación v6.233 son doce: `figuras233` 44, `cubosolar224` 60, `estelas` 98, `dodecaedro230` 23, `icosaedro231` 20, `armas225` 11, `runas222` 7, `estelar224` 12, `guardado` 17, `vidadios` 3, `red` 11 y `vacio` 5 — todos sin excepciones ajenas a la sonda. Los registros están en `/home/z/my-project/.work/arnes_v6233_<modo>_hoy.log` y los informes en `/home/z/my-project/arnes/salida/`.
