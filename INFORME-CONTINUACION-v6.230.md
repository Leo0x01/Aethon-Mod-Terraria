# INFORME DE CONTINUACIÓN — v6.230

Repositorio: https://github.com/Leo0x01/Aethon-Mod-Terraria · Rama de trabajo: `wip/v6.230` · Fecha: 2026-12-15

## 1. Estado

La carta pidió la nueva versión del arma de la casa: «crea una nueva versión del metrónomo, pero ahora en vez de ser un cubo será un Dodecaedro y el arma se llamará Dodecaedro Solar, en la creación del Dodecaedro no deben de haber rastros o referencias del metrónomo, ya sea comentario entre otras». El **Dodecaedro Solar** está hecho, compilado con 0 errores y 0 avisos, y verificado por los cinco bancos del arnés (el nuevo `dodecaedro230` más los cuatro de siempre, todos en verde). El Metrónomo Tardío sigue existiendo tal cual: la interpretación tomada es que el Dodecaedro Solar es la forma nueva del sol, un arma hermana, no un reemplazo — la carta habló de «una nueva versión» con nombre propio, y pediría «borrar el metrónomo» para retirarlo. Si la intención era reemplazarlo, es un turno de trabajo retirarlo (la bolsa, el banco y las referencias van por separado).

El sandbox se recicló una vez al empezar la sesión: el repositorio se recuperó de GitHub (rama `wip/v6.230` desde `main` = v6.229) y el entorno con `tools/restaura_entorno_v6227.sh`. Todo lo anterior estaba a salvo en GitHub.

## 2. Qué trae la v6.230 (y dónde vive cada cosa)

| La carta pedía | Lo hecho | El archivo |
| --- | --- | --- |
| «En vez de ser un cubo será un Dodecaedro» | Doce ventanas pentagonales sobre los 20 vértices del sólido (esquinas (±1,±1,±1) + tres rectángulos áureos), direcciones de cara en el convenio (0, ±φ, ±1), cámara propia con la ventana frontal a 26,57° (coseno 2/√5) | `GeometriaDelDodecaedro.cs` |
| «El arma se llamará Dodecaedro Solar» | El ítem `DodecaedroSolar` (daño 30, uso 20, maná 10, Rosa) y el proyectil `DodecaedroSolarProyectil` (deriva 145, tres golpes cada 22, cierre 30, brillo 18, onda 14, estallido 240) | `DodecaedroSolar.cs`, `DodecaedroSolarProyectil.cs` |
| «No deben de haber rastros o referencias del metrónomo, ya sea comentario entre otras» | Los cuatro archivos del dodecaedro no contienen ni una mención del arma anterior (ni su nombre, ni su reloj, ni su forma vieja): vocabulario, comentarios, texturas y sonidos propios; el banco lo comprueba en cada corrida | los cuatro archivos + `tools/arnes_v6224/V6230.cs` (la comprobación) |
| — | El sol dorado DENTRO (lejanas → sol → cercanas → halos), la esfera solar indexada, la vía de malla con BasicEffect y la vía 2D con celdas sesgadas y aristas de 1 píxel, telemetría propia | `PintorDelDodecaedro.cs`, `GeometriaDelDodecaedro.cs` |
| — | Siete texturas nuevas (nebulosa cálida, estrellas, arista pentagonal de 1 px, superficie dorada, disco, icono y píxel) y cinco sonidos nuevos de gong | `tools/gen_dodecaedro_v6230.py`, `tools/gen_sonidos_dodecaedro_v6230.py` |
| — | La bolsa entrega las dos armas; el kit las reconoce; localización es + en | `BolsaDeLasArmasDeEfectos.cs`, los dos `.hjson` |

## 3. El detalle de la geometría (lo que costó)

- **Las direcciones de las caras**: el primer intento usó el convenio (0, ±1, ±φ) para las direcciones y (±1,±1,±1)+(0,±1/φ,±φ) para los vértices — las dos series canónicas de la literatura, pero NO duales entre sí en ese emparejamiento. El banco lo cazó enseguida (60 grupos de esquinas: ninguna coincidía). Las direcciones correctas para ESE conjunto de vértices son las del convenio (0, ±φ, ±1) y sus cíclicas. Con ellas, cada «cinco vértices que más miran a la dirección» queda coplanar (producto punto 0,7946 los cinco) y el sólido cierra.
- **La fase de la arista**: cada cara tiene su primera esquina en un ángulo distinto del plano; la UV de la arista resta esa fase para que las doce ventanas compartan UNA textura de filete pentagonal.
- **Los muñecos del banco caen**: los muñecos de pruebas del arnés tienen gravedad; el banco del cubo se calibró con ellos cayendo. El banco nuevo los ancla (`noGravity`) y la escena es determinista: la presa clavada sobre la curva de deriva, el vecino a 150 px (fuera del roce de 114, dentro del estallido de 240) y el testigo a 420.
- **El RESUMEN del banco** debe decir «resultado: VERDE» literalmente: el lanzador lo busca palabra por palabra.

## 4. Verificado en el servidor

| Comprobación | Resultado |
| --- | --- |
| Compilación (`tools/build_v6189.sh`) | 0 errores, 0 avisos |
| `.tmod` | 40104422 B · md5 `99eb48ff82feb2617da45fdde663f007` |
| dodecaedro230 (nuevo) | 23 comprobaciones · BIEN 23 · MAL 0 · VERDE |
| metronomo224 | 59 comprobaciones · BIEN 59 · MAL 0 · VERDE |
| armas225 | 11 comprobaciones · BIEN 11 · MAL 0 · VERDE |
| sonda227 | 6 BIEN · 0 MAL · 4 NO MEDIBLE |
| estelar224 | 12 comprobaciones · BIEN 12 · MAL 0 · VERDE |
| Auditoría de texturas | FALLOS 0 |
| Paridad de localización | FALLOS 0 (es-ES 2182 · en-US 2193) |
| «Sin rastros del arma anterior» | los 4 archivos limpios (lo mide el banco) |

## 5. Lo que NO está verificado y qué falta del jugador

El servidor no tiene pantalla ni GPU: el dodecaedro está verificado por números (geometría, órdenes, texturas píxel a píxel) y por el vuelo del banco, no a la vista. La telemetría propia escribe la línea `DodecaedroSolar/telemetria` en el `client.log` (órdenes, texturas, zoom, caja en pantalla y tarjeta): si algo se ve raro, esa línea lo dice.

## 6. Dónde vive todo

- El arma: `AethonMod/Content/Weapons/Libreria/DodecaedroSolar.cs`.
- El proyectil: `AethonMod/Content/Projectiles/Libreria/DodecaedroSolarProyectil.cs`.
- La geometría y el pintor: `GeometriaDelDodecaedro.cs` y `PintorDelDodecaedro.cs` (misma carpeta).
- Las texturas: `tools/gen_dodecaedro_v6230.py` (siete PNG con las muestras que mide el banco).
- Los sonidos: `tools/gen_sonidos_dodecaedro_v6230.py` (cinco `.wav`).
- El banco: `tools/arnes_v6224/V6230.cs` (modo `dodecaedro230`, registrado en `Sistema.cs`).
- Los informes: `tools/arnes_v6224/*_informe.txt`.
