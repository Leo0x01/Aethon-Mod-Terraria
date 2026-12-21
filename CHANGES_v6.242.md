# CHANGES v6.242

## El altar de La Llegada siempre llega
- El cactus de las celdas del altar también se tala.
- Anclajes ordenados por distancia real: primero el más cercano al punto, en el empate el plano y la izquierda.
- Escritura directa del 2×3 cuando el ancla heredada del estilo rechaza un terreno válido.
- Segunda pasada: si nada prendió, se despejan los sólidos de las celdas del anclaje (cofres, plataformas y puertas intactos).
- La promoción del altar activo también corre cuando desaparece sin que lo piquen.

## Red
- EcoRed ya no llama a Main.NewText en servidor dedicado (la excepción nula de cada corrida).

## Segunda pasada de auditoría
- El espíritu flotante lee el hambre de su dueño, no la del último portador.
- La devoración apaga la pendiente por el nombre del libro, no por cercanía.
- La Tinta avisa cuando el cielo no tiene hueco para la bruma (clave nueva Caida.TintaSinHueco).
- El comentario del reloj del grimorio dormido ya dice la verdad sobre los pulsos.
- El en-US vuelve a ser la copia en español del es-ES, como dicta su diseño.

## Arnés
- El chequeo del libro centrado elige el altar más cercano al libro, no el más alto de la zona.
