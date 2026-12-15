# Cambios de la v6.230 — «El Dodecaedro Solar»

Fecha: 2026-12-15 · Versión anterior: v6.229 · Compilada con tModLoader 2026.09.3.1 (0 errores, 0 avisos)

## Qué cambia para el jugador

- **NUEVA ARMA: el Dodecaedro Solar.** La carta: «crea una nueva versión del metrónomo, pero ahora en vez de ser un cubo será un Dodecaedro y el arma se llamará Dodecaedro Solar». El Metrónomo Tardío (el cubo) sigue en la casa; el Dodecaedro Solar es su hermana mayor: un sol **dorado** (blanco cálido al centro, oro, ámbar en el limbo) encerrado en un **dodecaedro de doce ventanas pentagonales**, cada una flotando separada del conjunto y mostrando un espacio cálido con su propio paralaje.
- **El mismo pulso, doce ventanas**: la deriva persigue a la víctima y la golpea hasta tres veces (una cada 22 ticks); luego las ventanas se cierran sobre el sol, el conjunto brilla y estalla en área (240 px de radio, el 30 % del daño por tres). Daño 30, uso 20, maná 10, rareza Rosa. El sol vive DENTRO del dodecaedro (detrás de las ventanas frontales y delante de las traseras, como su hermana) y la cámara mira desde arriba con la ventana frontal casi de cara (26,57°, coseno 2/√5).
- **Escrito desde cero**: la carta pedía que en la creación del dodecaedro no hubiera «rastros o referencias del metrónomo, ya sea comentario entre otras». Sus cuatro archivos (`GeometriaDelDodecaedro.cs`, `PintorDelDodecaedro.cs`, `DodecaedroSolarProyectil.cs` y `DodecaedroSolar.cs`) no mencionan ni una vez al arma anterior — ni su nombre, ni su reloj, ni su forma vieja — y el banco del arnés lo comprueba letra por letra en cada corrida. La geometría nace de los 20 vértices del sólido (las esquinas (±1, ±1, ±1) y los tres rectángulos áureos) con las direcciones de las caras en el convenio (0, ±φ, ±1): el pentágono de cada ventana es regular y el sólido cierra sin huecos (cada esquina la comparten tres ventanas, veinte puntos en total).
- **Siete texturas nuevas**: la nebulosa cálida (índigo con nubes de oro), las estrellas, el filete pentagonal de 1 píxel, la superficie solar dorada (equirectangular y periódica), el disco de la vía 2D, el icono del arma (la cara de un dado de doce) y el píxel plano para las líneas.
- **Cinco sonidos nuevos**: el gong del sol al lanzarlo, la campana de oro del golpe, los pestillos que descienden del cierre, el zumbido cálido que sube del encendido y el gong grande del estallido con su lluvia de campanas. Sintetizados por `tools/gen_sonidos_dodecaedro_v6230.py`.
- **El rastro son brasas doradas** y el estallido abre tres anillos de onda.
- **La vía 2D de repuesto** también es propia: las ventanas se pintan en celdas sesgadas y sus cinco aristas van como líneas de 1 píxel.
- **La Bolsa de los Efectos entrega ahora las dos armas** (el Metrónomo y el Dodecaedro Solar), y la localización completa en español y en inglés sabe su nombre.

## Medido en el arnés (servidor dedicado, sin GPU)

| Banco | Resultado |
| --- | --- |
| **dodecaedro230** (nuevo) | 23 comprobaciones · BIEN 23 · MAL 0 · VERDE |
| metronomo224 | 59 comprobaciones · BIEN 59 · MAL 0 · VERDE |
| armas225 | 11 comprobaciones · BIEN 11 · MAL 0 · VERDE |
| sonda227 | 6 BIEN · 0 MAL · 4 NO MEDIBLE (sin GPU) |
| estelar224 | 12 comprobaciones · BIEN 12 · MAL 0 · VERDE |

El banco nuevo mide: el contrato del arma y el proyectil; las doce direcciones icosaédricas (cinco vecinas a 63,4° y una opuesta); que CADA ventana es un pentágono regular; que el sólido cierra (veinte esquinas compartidas de a tres); que el sol se pinta dentro (tras las seis lejanas y antes de las seis cercanas) con los halos al final; las 38 órdenes abierto y 50 brillando; las siete texturas píxel a píxel; los cinco sonidos; que no hay ni un rastro del arma anterior en los archivos del dodecaedro; que la bolsa trae las dos armas y los dos idiomas saben su nombre; y el vuelo entero (el primer golpe a 105 px de la presa, tres golpes cada 22 ticks, el cierre y el brillo con sus 30 y 18 ticks, el estallido que alcanza al vecino a 150 px y no al lejano a 420, y la deriva sola que cierra a los 145).

Auditoría de texturas: FALLOS 0. Paridad de localización: FALLOS 0 (es-ES 2182 · en-US 2193). `.tmod`: 40104422 B · md5 `99eb48ff82feb2617da45fdde663f007`.

## Lo que esta versión NO resuelve

El servidor de pruebas no tiene pantalla ni GPU: el dodecaedro no se ha podido ver aquí (sus números sí: geometría, órdenes y texturas, medidos por el banco). Si algo no se ve bien en tu equipo, manda el `client.log`: la línea `DodecaedroSolar/telemetria` dice qué se mandó pintar y con qué tarjeta.
