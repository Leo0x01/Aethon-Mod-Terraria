# INFORME DE CONTINUACIÓN — v6.229

Repositorio: https://github.com/Leo0x01/Aethon-Mod-Terraria · Rama de trabajo: `wip/v6.229` · Fecha: 2026-12-15

## 1. Estado

El jugador confirmó que el cubo del Metrónomo Tardío ya se ve («ahora sí sale el cubo») y pidió la ronda de mejoras de la v6.229: el sol blanco-azul-morado dentro del cubo, los bordes de 1 píxel, el proyectil un 50 % más grande, las runas como rastro y como estela del haz, el alcance completo del haz de la Ira de un Ser Exterior y los sonidos propios. Todo está implementado, compilado con 0 errores y 0 avisos, y verificado por los cuatro bancos del arnés. Falta la confirmación visual en el equipo del jugador (el servidor de pruebas no tiene GPU).

El sandbox se recicló una vez al empezar la sesión: el repositorio se recuperó de GitHub (rama `wip/v6.229` desde `wip/v6.228`) y el entorno de compilación con `tools/restaura_entorno_v6227.sh`. Todo lo anterior estaba a salvo en GitHub.

## 2. Qué trae la v6.229 (y dónde vive cada cosa)

| La carta pedía | Lo hecho | El archivo |
| --- | --- | --- |
| «La bola de luz no se ve bien… que sea un sol blanco, azul, morado» | Colores nuevos del sol (blanco al centro, azul, morado en el limbo) en la malla, los halos, las chispas, la luz y la onda; las dos texturas del sol regeneradas | `GeometriaDelCuboTardio.cs`, `MetronomoTardioProyectil.cs`, `tools/gen_sol_tardio_v6229.py` |
| «El sol debe estar dentro del cubo» | Las órdenes se parten: caras lejanas → sol → caras cercanas → halos al final; la misma partición en la vía 2D (el disco se intercala) | `GeometriaDelCuboTardio.Ordenar`, `RenderizadorDelCuboTardio.DibujarPlano` |
| «Bordes de 1 píxel» | El marco pasa de una hoja de 64 (aro de 7 px + pluma de 9) a una de 128 con UN filete de un texel | `tools/gen_sol_tardio_v6229.py` |
| «Al menos un 50 % más grande» | Caras 70→105, sol 34→51 de radio, cámara 240→360, caja 96→144, roce 12→18, estallido 160→240 | `GeometriaDelCuboTardio.cs`, `MetronomoTardioProyectil.cs` |
| «Runas como polvo, al menos 3 diferentes» | Cuatro glifos de la casa (menor, círculo, doble y chispa rúnica) con la paleta nueva; tres anillos de onda en el estallido | `MetronomoTardioProyectil.Runas` |
| «Crea efectos de sonido» | Cinco `.wav` de la casa (uso, golpe, cierre, encendido, estallido), sintetizados con numpy | `tools/gen_sonidos_metronomo_v6229.py`, `Content/Sounds/MetronomoTardio_*.wav` |
| «El rango no ocupa todo el haz, solo el centro» | El grimorio y el arma vuelven a herir con la silueta completa del conducto; número nuevo `PerfilDeHaz.GrosorDeColision` para afinar el ancho | `ConductasDeHaz.cs`, `PerfilDeHaz.cs`, `Efectos.Conducto.Toca` |
| «El haz debería dejar un rastro de runas, al menos 10 diferentes» | Las doce láminas del abecedario (`PolvoRunaDelHaz`), ahora en las tres conductas (2 cada 6 ticks el grimorio y el arma; 2 cada 9 el jefe, que conserva su cono) | `ConductasDeHaz.cs` |

## 3. El detalle del orden del sol (la parte delicada)

Hasta la v6.228 el sol se pintaba DESPUÉS de las seis caras, encima del cubo entero (la vía 3D), y en la vía 2D el disco iba al final. La nueva secuencia es:

1. Las caras LEJANAS (las que quedan más atrás que el centro del cubo), de lejos a cerca, cada una con sus tres capas (ventana al espacio, estrellas, marco).
2. El fuego de esos marcos si el cierre o el brillo los enciende.
3. La esfera del sol.
4. Las caras CERCANAS, con su fuego.
5. Los tres halos, al final: el resplandor arde por encima de todo, así el cubo cerrado sigue leyéndose «quemando».

La frontera la marca la profundidad: una cara va detrás del sol si su centro está más lejos de la cámara que el centro del cubo (`escena.ProfundidadDelSol`). En la esquina de reposo son tres caras detrás y tres delante, siempre. El conteo de órdenes no cambia (20 abierto, 26 con los marcos encendidos): solo su orden.

## 4. El alcance del haz (la decisión y su historia)

La v6.224 estrechó el haz de la Ira a un cono de 0,20 rad porque la carta de entonces decía «hace daño incluso a los enemigos de la otra dirección». La carta de hoy dice lo contrario («no ocupa todo el haz, solo el centro»), y manda: el grimorio y el arma vuelven a la silueta completa. El cono medía 0,20 rad (≈ 350 px de semiancho a media distancia); la silueta mide el ancho REAL del cuerpo de plasma que se dibuja (el mismo número que dibuja las capas: unos 1850 px de semiancho a 40 % del conducto). Para que la próxima vuelta sea una sola cifra, `PerfilDeHaz.GrosorDeColision` multiplica ese ancho (1 = el cuerpo visible; 2,5 cubriría hasta el resplandor). El haz del JEFE conserva su cono de 0,28 rad: la carta hablaba del arma, no del jefe, y el cono del jefe es el que se esquiva en perpendicular.

## 5. Verificado en el servidor

| Comprobación | Resultado |
| --- | --- |
| Compilación (`tools/build_v6189.sh`) | 0 errores, 0 avisos |
| `.tmod` | 39567610 B · md5 `191a50752c61f2e3da3cc87acd1cc151` · 1036 archivos (los 5 `.wav` y las 3 texturas nuevas dentro) |
| metronomo224 | 59 comprobaciones · BIEN 59 · MAL 0 · VERDE |
| armas225 | 11 comprobaciones · BIEN 11 · MAL 0 · VERDE |
| sonda227 | 6 comprobaciones · BIEN 6 · MAL 0 · NO MEDIBLE 4 |
| estelar224 | 12 comprobaciones · BIEN 12 · MAL 0 · VERDE |
| Auditoría de texturas | FALLOS 0 (517 pedidos) |
| Paridad de localización | FALLOS 0 (es-ES 2179 · en-US 2190) |

El banco del metrónomo mide los números nuevos (caras de 105, sol de 51, caja de 144, estallido de 240), la nueva secuencia de órdenes (el sol tras las caras lejanas y antes de las cercanas, los halos al final), las tres texturas regeneradas píxel a píxel, los cinco sonidos y el rastro de runas. La escena de vuelo del banco recolocó a sus muñecos: la caja nueva (144 px + margen) alcanzaba al vecino de 90 px en pleno vuelo, así que el vecino está a 150 px (fuera del roce, dentro del estallido) y el testigo de la última escena a 420 px (fuera del estallido nuevo de 240).

## 6. Lo que NO está verificado y qué falta del jugador

El servidor no tiene pantalla ni GPU. Verificado por números y por bancos; NO verificado a la vista: el orden del sol dentro del cubo, el borde de 1 px y las texturas nuevas. La telemetría de la v6.227 sigue activa: la línea `telemetria: CuboTardio/telemetria` del `client.log` debe decir ahora `texturas=256x256/256x256/128x128/256x128/64x64` (la tercera medida es el marco nuevo de 128; antes eran `1x1` y en la v6.228 un 64). Si algo se ve raro, manda ese `client.log`.

## 7. Dónde vive todo

- El sol y el cubo: `AethonMod/Content/Projectiles/Libreria/{GeometriaDelCuboTardio,RenderizadorDelCuboTardio,MetronomoTardioProyectil}.cs`.
- El haz: `AethonMod/Content/VFX/Libreria/{PerfilDeHaz,Efectos.Conducto,ConductasDeHaz}.cs`.
- Las texturas: `tools/gen_sol_tardio_v6229.py` (disco 128, superficie 256×128 con tramado Bayer periódico, marco 128 de 1 texel; imprime las muestras que mide el banco).
- Los sonidos: `tools/gen_sonidos_metronomo_v6229.py` (numpy, 44 100 Hz, 16 bits, mono, pico 0,88).
- El arnés: `tools/arnes_v6224/V6224b.cs` (metrónomo), `V6225.cs` (armas), `V6224c.cs` (estelar) y los informes `tools/arnes_v6224/*_informe.txt`.
