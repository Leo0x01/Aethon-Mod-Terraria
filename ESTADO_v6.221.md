# ESTADO v6.221 — Las Armas de la Librería, la densidad del dios y el rayo largo

**Carta del usuario:** «continúa con lo que pueda faltar» · «con lo nuevo crea nuevas armas, luego ponlas en una
bolsa y dásela al jugador» · «el jefe Aethon Sellado necesita lanzar un número mayor de proyectiles» ·
«el ataque de rayo concentrado que hace debe llegar más lejos a la distancia, actualmente es muy corto».

**Estado: SIN PUBLICAR.** Compilación con 0 errores y 0 avisos: .tmod de 39113901 B, md5 9dd50875acb12917ae8e307bb841470e.
Sobre esa compilación pasaron dos bancos del arnés: «armas» (RESUMEN: 42 comprobaciones · BIEN 42 · MAL 0 · resultado: VERDE) y «densidad» (RESUMEN: 19 comprobaciones · BIEN 19 · MAL 0 · resultado: VERDE).
Los otros nueve bancos de la casa todavía no se han vuelto a correr sobre esta compilación, así que la
versión no pasa a main ni tiene etiqueta ni release todavía.

## 1. Las siete armas de la librería

Nacen de la librería de estelas de la v6.220: cada proyectil lleva una receta de estela registrada
(`EstelasPintadasSystem`) o un haz por capas (`HazPorCapas`). Tienen receta de 10 madera, nombre traducido
en español e inglés, y se entregan además dentro de la bolsa.

| Arma | Daño | Clase | Uso (ticks) | Maná | Efecto de la librería |
|---|---|---|---|---|---|
| Aguja del Alba | 26 | Mágica | 9 | 4 | Estela delgada de brillo (alba); atraviesa 3 enemigos |
| Dardo del Trueno | 31 | Mágica | 16 | 6 | Estela de rayo; salta a 2 enemigos más (60 % de daño) |
| Farol de Lava | 40 | Mágica | 26 | 9 | Estela de lava; explota en 96 px y quema |
| Sílaba Suelta | 21 | Mágica | 18 | 5 | Estela de tinta; persigue al enemigo (480 px) |
| Barrido de Cometa | 34 | Cuerpo a cuerpo | 20 | — | Estela barrida (la más ancha); bumerán que vuelve |
| Faro de Plasma | 24 | Mágica | 10 (por golpe) | 3 | Haz solar de 5 capas, 720 px; quema |
| Faro de Escarcha | 21 | Mágica | 10 (por golpe) | 3 | Haz de escarcha de 5 capas, 720 px; escarcha |

## 2. La Bolsa de las Armas de Efectos

`BolsaDeLasArmasDeEfectos` viaja dentro de la Bolsa Maestra del Cofre del Arsenal y, además, se entrega
sola al jugador al entrar al mundo (`TestingPlayer.OnEnterWorld`), sin duplicarla si ya se tiene. Al abrirla
da solo las armas que falten.

## 3. El dios lanza más proyectiles

`AethonSelladoMotorDivino.DensidadDe` fija el multiplicador por la vida del dios: ×1,5 en la fase 1,
×1,75 en la fase 2 y ×2 en la fase 3. `Densos` redondea y nunca baja de una letra más por tanda. Si la
familia del sello llega a 600 miembros vivos, las tandas vuelven a su tamaño antiguo (válvula
`TOPE_DENSIDAD`); en las corridas del banco esa válvula no tuvo que entrar.

| Tanda (antes) | Fase 1 (×1,5) | Fase 2 (×1,75) | Fase 3 (×2) |
|---|---|---|---|
| 2 | 3 | 4 | 4 |
| 3 | 5 | 5 | 6 |
| 4 | 6 | 7 | 8 |
| 5 | 8 | 9 | 10 |
| 6 | 9 | 11 | 12 |
| 8 | 12 | 14 | 16 |
| 9 | 14 | 16 | 18 |
| 10 | 15 | 18 | 20 |
| 12 | 18 | 21 | 24 |
| 14 | 21 | 25 | 28 |
| 16 | 24 | 28 | 32 |
| 20 | 30 | 35 | 40 |

Letras de la familia que lanza cada ataque, medidas por el banco (fase 1 · 2 · 3): ataque 1: 33 · 39 · 42   ataque 2: 84 · 126 · 224   ataque 4: 160 · 207 · 395   ataque 5: 60 · 65 · 98   ataque 6: 23 · 27 · 34   ataque 7: 56 · 67 · 74   ataque 9: 78 · 91 · 104   ataque 10: 81 · 95 · 120   ataque 12: 189 · 291 · 330   ataque 16: 45 · 45 · 54   ataque 17: 39 · 46 · 54   ataque 18: 80 · 110 · 150.
Los cuatro ataques cuya cuenta se conoce letra a letra dan exacto en las tres fases: Letras cazadoras
21 antes → 33 · 39 · 42; Espiral 42 → 84 · 126 · 224; Jaula y haz 16 → 23 · 27 · 34; Anillos rúnicos
54 → 81 · 95 · 120.

## 4. El rayo concentrado llega más lejos

DENSIDAD · MEDIDA — alcance que hiere el rayo: 4570 px (antes de la v6.221: 1976 px = 2600 × 0,76) · constante LargoCono 6000 · constante AlcanceVisible 4560 · margen de dibujo 7000. El cono pasa de 2600 a 6000 px (`LargoCono`), lo que hiere y se ve llega a 4560 px (`AlcanceVisible`)
y el margen de dibujo es de 7000 px. Sigue siendo un cono estrecho: a 3000 px fuera del cono no hiere.

**Un defecto corregido que halló el arnés.** El rayo nace con dueño «la presa del dios», y el juego solo
guarda los datos de nacimiento (`ai`) de un proyectil cuando su dueño es el jugador local; en un servidor
dedicado ese dueño nunca es el jugador local, así que el rayo nacía sin su carga y se apagaba al instante.
Ahora el mod escribe siempre la carga y el ojo del rayo al nacerlo (`RayoConcentradoDelDiosProjectile.Spawn`).
El banco lo comprueba lanzando el rayo por el camino real del juego con un dueño que no es el jugador local.

## 5. La familia del sello se pinta en un solo lote

En cada fotograma el líder de la familia pinta a todas las letras (antes cada letra abría y cerraba su
propio lote de primitivas).

## 6. Los bancos sobre esta compilación

- «armas» (sin jefe, 75 s): RESUMEN: 42 comprobaciones · BIEN 42 · MAL 0 · resultado: VERDE.
- «densidad» (con el dios, 470 s): RESUMEN: 19 comprobaciones · BIEN 19 · MAL 0 · resultado: VERDE.
- Pendientes de volver a correr sobre esta compilación: banco, mbanco, vacio, guardado, red, vidadios,
  estelas, rc2 y montura (`bash scripts/bancos_v6221.sh` los corre todos).

## Los límites de esta verificación

- Este entorno no tiene gráficos: el arnés corre en un servidor dedicado sin pantalla y nadie vio las
  armas, las estelas ni el rayo dibujados. No hay previsualizaciones de esta versión.
- Las armas no se han jugado a mano: daño y ritmo son los de la tabla, y lo medido son sus proyectiles.
- El banco de densidad cuenta cada letra para el ataque que la parió (por linaje: lo que nace de un
  proyectil de ese ataque es de ese ataque; lo que pare el dios en el respiro, de nadie).
