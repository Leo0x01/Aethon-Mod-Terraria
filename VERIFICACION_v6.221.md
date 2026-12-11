# VERIFICACIÓN v6.221

Compilación: 0 errores y 0 avisos · md5 del .tmod instalado 9dd50875acb12917ae8e307bb841470e (el esperado 9dd50875acb12917ae8e307bb841470e) · 39113901 B.
Resultado de los bancos: **LOS ONCE EN VERDE**.

## Banco «armas» (sin jefe)

- v6.221 · ARMAS · AVISO — este sandbox no tiene gráficos (el SpriteBatch de FNA no se crea en servidor): no hay fotogramas; el banco mide la lógica de cada arma en servidor
- v6.221 · ARMAS · BIEN — las siete armas de la librería existen en el contenido del mod · resueltas 7
- v6.221 · ARMAS · BIEN — cada arma dispara SU proyectil de la librería con daño y uso propios · armas 7/7
- v6.221 · ARMAS · BIEN — las siete armas tienen su receta de 10 madera · recetas 7/7
- v6.221 · ARMAS · BIEN — las siete armas tienen nombre traducido en el juego · nombres 7/7
- v6.221 · ARMAS · BIEN — las cinco armas con estela tienen receta propia de la librería (máscara del catálogo) · estelas 5/5
- v6.221 · ARMAS · BIEN — el mod apunta 19 clases de proyectil con estela (14 + 5 de la librería de armas) y ninguna queda sin resolver · registradas 19 · resueltas 19
- v6.221 · ARMAS · BIEN — la Bolsa de las Armas de Efectos contiene exactamente las siete armas (una de cada) · dentro 7 · propias 7
- v6.221 · ARMAS · BIEN — la bolsa viaja dentro de la Bolsa Maestra (el cofre de la casa) · lista sí
- v6.221 · ARMAS · BIEN — la Bolsa de las Armas de Efectos nace al entrar al mundo (el gancho real de la casa) · nacen 1
- v6.221 · ARMAS · BIEN — tras la recogida del juego la bolsa está en el inventario (una) · en inventario 1
- v6.221 · ARMAS · BIEN — entrar al mundo una segunda vez no duplica la bolsa · total 1
- v6.221 · ARMAS · BIEN — abrir la bolsa vacía entrega exactamente las siete armas (una de cada) · conteo 1 1 1 1 1 1 1
- v6.221 · ARMAS · BIEN — abrir la bolsa otra vez no duplica ninguna arma · conteo 1 1 1 1 1 1 1
- v6.221 · ARMAS · BIEN — al perder una de las armas, la bolsa devuelve solo esa · conteo 1 1 1 1 1 1 1
- v6.221 · ARMAS · MEDIDA — AgujaDelAlba nace en (33528, 3787) · muñecos en (33788, 3787) | (33888, 3787) | (33988, 3787)
- v6.221 · ARMAS · BIEN — la Aguja del Alba corre sin avisar al registro de la casa · fallos 0 · esperados 0
- v6.221 · ARMAS · BIEN — la Aguja del Alba atraviesa a tres enemigos · heridos 111 · posición de la aguja {X:34021.777 Y:3775.8833}
- v6.221 · ARMAS · BIEN — la AgujaDelAlba deja estela de la librería con camino propio (2 o más puntos mientras vuela) · puntos 17
- v6.221 · ARMAS · MEDIDA — DardoDelTrueno nace en (33528, 3787) · muñecos en (33808, 3787) | (33928, 3787) | (34058, 3787)
- v6.221 · ARMAS · BIEN — el Dardo del Trueno corre sin avisar al registro de la casa · fallos 0 · esperados 0
- v6.221 · ARMAS · BIEN — el Dardo del Trueno hiere al blanco y salta a otros dos (cadena de 2 saltos) · saltos 2 · heridos 111 · posición del dardo {X:33821.78 Y:3776.4353}
- v6.221 · ARMAS · BIEN — la DardoDelTrueno deja estela de la librería con camino propio (2 o más puntos mientras vuela) · puntos 13
- v6.221 · ARMAS · MEDIDA — FarolDeLava nace en (33528, 3767) · muñecos en (33528, 3897) | (33608, 3897) | (33758, 3897)
- v6.221 · ARMAS · BIEN — el Farol de Lava corre sin avisar al registro de la casa · fallos 0 · esperados 0
- v6.221 · ARMAS · BIEN — el Farol de Lava explota: hiere y quema a los dos cercanos (dentro de 96 px) y no alcanza al tercero (a 230 px) · estalló sí · heridos 110 · quemados 110
- v6.221 · ARMAS · BIEN — la FarolDeLava deja estela de la librería con camino propio (2 o más puntos mientras vuela) · puntos 19
- v6.221 · ARMAS · MEDIDA — SilabaSuelta nace en (33528, 3787) · muñecos en (33858, 3787)
- v6.221 · ARMAS · BIEN — la Sílaba Suelta corre sin avisar al registro de la casa · fallos 0 · esperados 0
- v6.221 · ARMAS · BIEN — la Sílaba Suelta persigue y alcanza a un enemigo aunque salga en perpendicular · persigue sí · herido sí · viva al final no · posición {X:33845.934 Y:3776.9656}
- v6.221 · ARMAS · BIEN — la SilabaSuelta deja estela de la librería con camino propio (2 o más puntos mientras vuela) · puntos 24
- v6.221 · ARMAS · MEDIDA — BarridoDeCometa nace en (33528, 3907) · muñecos en (33768, 3907)
- v6.221 · ARMAS · BIEN — el Barrido de Cometa corre sin avisar al registro de la casa · fallos 0 · esperados 0
- v6.221 · ARMAS · BIEN — el Barrido de Cometa sale, hiere, vuelve y regresa a la mano · volvió sí · en mano sí · herido sí
- v6.221 · ARMAS · BIEN — la BarridoDeCometa deja estela de la librería con camino propio (2 o más puntos mientras vuela) · puntos 24
- v6.221 · ARMAS · MEDIDA — FaroDePlasma nace en (33528, 3915) · muñecos en 
- v6.221 · ARMAS · MEDIDA — el haz del FaroDePlasma apunta a (0.70, -0.71) · variante ai0 0 · despejado 720 px · muñeco a 376 px del núcleo
- v6.221 · ARMAS · BIEN — el FaroDePlasma corre sin avisar al registro de la casa · fallos 0 · esperados 0
- v6.221 · ARMAS · BIEN — el FaroDePlasma hiere por el haz cada 10 t (sin proyectil de choque) · golpes 4 · herido sí · haz vivo sí
- v6.221 · ARMAS · BIEN — el FaroDePlasma deja Fuego a su blanco · buff sí
- v6.221 · ARMAS · BIEN — el haz mide 720 px con el cielo despejado o se corta en el primer bloque sólido · largo 720 · despejado 720
- v6.221 · ARMAS · BIEN — el FaroDePlasma nace con SU variante (ai0 = 0) por el Shoot real del ítem · ai0 0 · el ítem lanzó su proyectil sí
- v6.221 · ARMAS · BIEN — el FaroDePlasma se apaga cuando el jugador suelta el botón · a 6 t de soltar: apagado
- v6.221 · ARMAS · MEDIDA — FaroDeEscarcha nace en (33528, 3915) · muñecos en 
- v6.221 · ARMAS · MEDIDA — el haz del FaroDeEscarcha apunta a (0.70, -0.71) · variante ai0 1 · despejado 720 px · muñeco a 376 px del núcleo
- v6.221 · ARMAS · BIEN — el FaroDeEscarcha corre sin avisar al registro de la casa · fallos 0 · esperados 0
- v6.221 · ARMAS · BIEN — el FaroDeEscarcha hiere por el haz cada 10 t (sin proyectil de choque) · golpes 4 · herido sí · haz vivo sí
- v6.221 · ARMAS · BIEN — el FaroDeEscarcha deja Escarcha a su blanco · buff sí
- v6.221 · ARMAS · BIEN — el haz mide 720 px con el cielo despejado o se corta en el primer bloque sólido · largo 720 · despejado 720
- v6.221 · ARMAS · BIEN — el FaroDeEscarcha nace con SU variante (ai0 = 1) por el Shoot real del ítem · ai0 1 · el ítem lanzó su proyectil sí
- v6.221 · ARMAS · BIEN — el FaroDeEscarcha se apaga cuando el jugador suelta el botón · a 6 t de soltar: apagado
- v6.221 · ARMAS · BIEN — el registro de la casa solo tiene los avisos de este banco (ninguna prueba hizo saltar el suyo) · fallos 0 · al empezar 0 · avisos del banco 0
- RESUMEN: 42 comprobaciones · BIEN 42 · MAL 0 · resultado: VERDE

## Banco «densidad» (con el dios)

- v6.221 · DENSIDAD · BIEN — cada tanda del dios crece con la fase y nunca baja de una letra más (12 tamaños × 3 fases, contra la tabla escrita aparte) · filas mal 0 · 3→5·5·6  5→8·9·10  2→3·4·4  14→21·25·28  16→24·28·32  6→9·11·12  8→12·14·16  20→30·35·40  12→18·21·24  4→6·7·8  10→15·18·20  9→14·16·18
- v6.221 · DENSIDAD · BIEN — en la fase 1 el multiplicador del dios es ×1.50 (vida 100 %) · medido ×1.50
- v6.221 · DENSIDAD · BIEN — en la fase 1 el multiplicador del dios es ×1.50 (vida 100 %) · medido ×1.50
- v6.221 · DENSIDAD · BIEN — en la fase 2 el multiplicador del dios es ×1.75 (vida 50 %) · medido ×1.75
- v6.221 · DENSIDAD · BIEN — en la fase 3 el multiplicador del dios es ×2.00 (vida 20 %) · medido ×2.00
- v6.221 · DENSIDAD · BIEN — el rayo nace por el Spawn real del juego (el dios hace de ojo) · casilla 33
- v6.221 · DENSIDAD · BIEN — el rayo nace con su carga y su ojo aunque el dueño no sea el jugador local (servidor dedicado) · dueño 0 · jugador local 255 · reloj 0 · enciende en 252 · ojo 2 · el dios 2
- v6.221 · DENSIDAD · BIEN — el rayo concentrado hiere a 2500 px sobre su eje (ya llegaba) · a 2500 px SÍ · a 4400 px SÍ · a 4800 y 5990 px no · fuera del cono no · alcance medido 4570 px
- v6.221 · DENSIDAD · BIEN — el rayo concentrado hiere a 4400 px sobre su eje (antes solo llegaba a 1976 px) · a 2500 px SÍ · a 4400 px SÍ · a 4800 y 5990 px no · fuera del cono no · alcance medido 4570 px
- v6.221 · DENSIDAD · BIEN — el rayo se apaga pasados los 4560 px (a 4800 y a 5990 px no hiere) · a 2500 px SÍ · a 4400 px SÍ · a 4800 y 5990 px no · fuera del cono no · alcance medido 4570 px
- v6.221 · DENSIDAD · BIEN — el rayo sigue siendo un cono estrecho (a 3000 px, fuera del cono no hiere) · a 2500 px SÍ · a 4400 px SÍ · a 4800 y 5990 px no · fuera del cono no · alcance medido 4570 px
- v6.221 · DENSIDAD · MEDIDA — alcance que hiere el rayo: 4570 px (antes de la v6.221: 1976 px = 2600 × 0,76) · constante LargoCono 6000 · constante AlcanceVisible 4560 · margen de dibujo 7000
- v6.221 · DENSIDAD · BIEN — las constantes del rayo son las de la v6.221 (conducto 6000 · alcance 4560 · margen de dibujo 7000) y el alcance medido las cumple · conducto 6000 · alcance 4560 · margen 7000 · medido 4570 px
- v6.221 · DENSIDAD · TABLA medida — letras de la familia nacidas por ataque en fase 1 · 2 · 3: ataque 1: 33 · 39 · 42   ataque 2: 84 · 126 · 224   ataque 4: 160 · 207 · 395   ataque 5: 60 · 65 · 98   ataque 6: 23 · 27 · 34   ataque 7: 56 · 67 · 71   ataque 9: 78 · 91 · 104   ataque 10: 81 · 95 · 120   ataque 12: 188 · 291 · 331   ataque 16: 45 · 45 · 54   ataque 17: 39 · 46 · 54   ataque 18: 80 · 110 · 150
- v6.221 · DENSIDAD · MEDIDA — letras de la familia vistas que no son de ningún ataque forzado (nacieron de un proyectil del respiro o de otro ataque): 623
- v6.221 · DENSIDAD · BIEN — los 12 ataques con letras disparan letras de la familia en las tres fases · sin letras 0/12
- v6.221 · DENSIDAD · BIEN — los cuatro ataques con total conocido lanzan MÁS letras que antes ya en la fase 1 (antes: 21 · 42 · 16 · 54) · ataques 4/4 · por debajo o igual 0
- v6.221 · DENSIDAD · BIEN — cada ataque lanza más letras en la fase 3 que en la fase 1 · sin crecer 0/12
- v6.221 · DENSIDAD · BIEN — los cuatro ataques cuya cuenta se conoce letra a letra dan exacto (1: 33 · 39 · 42 · 2: 84 · 126 · 224 · 6: 23 · 27 · 34 · 10: 81 · 95 · 120) · ataques 4/4 · desiguales 0
- v6.221 · DENSIDAD · BIEN — la válvula de 600 letras vivas no tuvo que entrar en ninguna ronda · rondas con válvula 0 · máximo de letras vivas 392
- v6.221 · DENSIDAD · BIEN — el rayo concentrado se midió en esta corrida (cuatro pruebas de alcance y cono) · alcance medido 4570 px
- v6.221 · DENSIDAD · BIEN — el registro de la casa solo tiene los avisos de este banco · fallos 0 · al empezar 0 · avisos del banco 0
- RESUMEN: 19 comprobaciones · BIEN 19 · MAL 0 · resultado: VERDE

## Los once bancos del lote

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

## Límites de esta verificación

- El arnés corre en servidor dedicado: mide la IA, los golpes, las estelas (puntos de camino) y el
  contrato de lotes, pero nadie vio las imágenes: este entorno no tiene gráficos.
- Excepciones en el log del servidor: 0 en los once bancos. NaN=0 y violaciones del lote 0 en todos.
