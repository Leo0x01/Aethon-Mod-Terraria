# ESTADO v6.221 — Las Armas de la Librería, la densidad del dios y el rayo largo

**Carta del usuario:** «continúa con lo que pueda faltar» · «con lo nuevo crea nuevas armas, luego ponlas
en una bolsa y dásela al jugador» · «el jefe Aethon Sellado necesita lanzar un número mayor de
proyectiles» · «el ataque de rayo concentrado que hace debe llegar más lejos a la distancia,
actualmente es muy corto, necesita ser más largo».

**Resultado de los bancos del arnés sobre esta compilación: LOS ONCE EN VERDE** (11 bancos · md5 del
.tmod 9dd50875acb12917ae8e307bb841470e · 39113901 B). Compilación con 0 errores y 0 avisos.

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

Letras de la familia que lanza cada ataque, medidas por el banco (fase 1 · 2 · 3): ataque 1: 33 · 39 · 42   ataque 2: 84 · 126 · 224   ataque 4: 160 · 207 · 395   ataque 5: 60 · 65 · 98   ataque 6: 23 · 27 · 34   ataque 7: 56 · 67 · 71   ataque 9: 78 · 91 · 104   ataque 10: 81 · 95 · 120   ataque 12: 188 · 291 · 331   ataque 16: 45 · 45 · 54   ataque 17: 39 · 46 · 54   ataque 18: 80 · 110 · 150.
Los cuatro ataques cuya cuenta se conoce letra a letra dan exacto en las tres fases: Letras cazadoras
21 antes → 33 · 39 · 42; Espiral 42 → 84 · 126 · 224; Jaula y haz 16 → 23 · 27 · 34; Anillos rúnicos
54 → 81 · 95 · 120. El banco acredita cada letra al ataque que la parió (por linaje), y en la corrida
en verde apartó 475 letras nacidas de proyectiles del respiro.

## 4. El rayo concentrado llega más lejos

v6.221 · DENSIDAD · MEDIDA — alcance que hiere el rayo: 4570 px (antes de la v6.221: 1976 px = 2600 × 0,76) · constante LargoCono 6000 · constante AlcanceVisible 4560 · margen de dibujo 7000. El cono pasa de 2600 a 6000 px (`LargoCono`), lo que hiere y se ve llega a 4560 px (`AlcanceVisible`)
y el margen de dibujo es de 7000 px. Sigue siendo un cono estrecho: a 3000 px fuera del cono no hiere.

**Un defecto corregido que halló el arnés.** El rayo nace con dueño «la presa del dios», y el juego solo
guarda los datos de nacimiento (`ai`) de un proyectil cuando su dueño es el jugador local; en un servidor
dedicado ese dueño nunca es el jugador local, así que el rayo nacía sin su carga y se apagaba al instante.
Ahora el mod escribe siempre la carga y el ojo del rayo al nacerlo (`RayoConcentradoDelDiosProjectile.Spawn`).
El banco lo comprueba lanzando el rayo por el camino real del juego con un dueño que no es el jugador local.

## 5. La familia del sello se pinta en un solo lote

En cada fotograma el líder de la familia pinta a todas las letras (antes cada letra abría y cerraba su
propio lote de primitivas).

## 6. Los once bancos sobre esta compilación

- v6221_armas · armas · 75 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 [t=1.23s] v6.221 · ARMAS · BIEN — la Aguja del Alba corre sin avisar al registro de la casa · fallos 0 · esperados 0 [t=2.08s] v6.221 · ARMAS · BIEN — el Dardo del Trueno corre sin avisar al registro de la casa · fallos 0 · esperados 0 [t=3.27s] v6.221 · ARMAS · BIEN — el Farol de Lava corre sin avisar al registro de la casa · fallos 0 · esperados 0 [t=5.28s] v6.221 · ARMAS · BIEN — la Sílaba Suelta corre sin avisar al registro de la casa · fallos 0 · esperados 0 [t=8.80s] v6.221 · ARMAS · BIEN — el Barrido de Cometa corre sin avisar al registro de la casa · fallos 0 · esperados 0 [t=9.57s] v6.221 · ARMAS · BIEN — el FaroDePlasma corre sin avisar al registro de la casa · fallos 0 · esperados 0 [t=10.43s] v6.221 · ARMAS · BIEN — el FaroDeEscarcha corre sin avisar al registro de la casa · fallos 0 · esperados 0 [t=10.55s] v6.221 · ARMAS · BIEN — el registro de la casa solo tiene los avisos de este banco (ninguna prueba hizo saltar el suyo) · fallos 0 · → ARNÉS EN VERDE
- v6221_densidad · densidad · 470 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 3 veces / 41708800 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 [t=162.05s] v6.221 · DENSIDAD · BIEN — el registro de la casa solo tiene los avisos de este banco · fallos 0 · al empezar 0 · avisos del banco → ARNÉS EN VERDE
- v6221_banco · banco · 150 s ·  —  fin: ARNES_FIN 0 → ARNÉS EN VERDE
- v6221_mbanco · mbanco · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_vacio · vacio · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_guardado · guardado · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_red · red · 150 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_vidadios · vidadios · 25 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_estelas · estelas · 60 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_rc2 · ai · 110 s · 8;19;20 —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE
- v6221_montura · montura · 110 s ·  —  fin: ARNES_FIN 0 NaN=0 · auto-daño al jefe: 0 veces / 0 de vida · esbirros que pierden vida solos: 0 VIOLACIONES DEL LOTE: 0 registro de la casa: FALLOS=0 · AVISOS=0 → ARNÉS EN VERDE

## Los límites de esta verificación

- Este entorno no tiene gráficos: el arnés corre en un servidor dedicado sin pantalla y nadie vio las
  armas, las estelas ni el rayo dibujados. No hay previsualizaciones de esta versión.
- Las armas no se han jugado a mano: daño y ritmo son los de la tabla, y lo medido son sus proyectiles.
- El banco de densidad cuenta cada letra para el ataque que la parió (por linaje: lo que nace de un
  proyectil de ese ataque es de ese ataque; lo que pare el dios en el respiro, de nadie).
