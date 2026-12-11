# VERIFICACIÓN v6.220

Compilación: 0 errores y 0 avisos · .tmod de 39079715 B · md5 ab92308297a4efbbd2def55aed2af6e9.

## Banco «estelas» sobre esta compilación

- ESTELAS · BIEN: el catálogo trae 374 máscaras · trae 374
- ESTELAS · BIEN: las fichas del catálogo están bien (sin repetir, modelo válido, nombre en español) · 374 fichas revisadas
- ESTELAS · BIEN: las 45 máscaras de estelas están (38 + 7 claras) · Estelas 38 · Estelas/Claras 7
- ESTELAS · BIEN: cada PNG de la carpeta está en el catálogo (y no sobra ninguno) · archivos 374 · catálogo 374
- ESTELAS · BIEN: toda máscara que usan las recetas del mod está en el catálogo · 18 recetas consultadas
- ESTELAS · BIEN: MascarasLib.HayGraficos es false en el servidor dedicado (nada se carga aquí) · HayGraficos=False
- ESTELAS · BIEN: todas las curvas valen lo esperado en los extremos (10 curvas × 3 sentidos) · entra 0→1 · sale 0→1 (frenando) · entra-sale 0→0,5→1
- ESTELAS · BIEN: las curvas recorren su camino sin volver atrás (y entra-sale es simétrica de punta a punta y se queda en 0…1) · 10 curvas muestreadas en 41 puntos
- ESTELAS · BIEN: la salida es la entrada leída al revés (las 8 curvas suaves)
- ESTELAS · BIEN: los valores de cada curva son su fórmula · lineal 0,37 · cuadrática 0,25 · cúbica 0,125 · …
- ESTELAS · BIEN: Retroceso se sale del recorrido y Rebote da saltos sin pasar de 1 · retroceso entra(0,6)=-0.029 · sale(0,4)=1.029 · rebote sale(0,5)=0.7656
- ESTELAS · BIEN: una t no válida no tumba la curva (NaN = 0, fuera de rango = recortada)
- ESTELAS · BIEN: una máscara de color sin multiplicar se multiplica por su alfa (128 → 128) · píxel alfa 128 → 128,128,128,255
- ESTELAS · BIEN: una máscara de color ya multiplicado queda igual (solo el alfa pasa a 255)
- ESTELAS · BIEN: un dibujo sin color lleva su forma en el alfa (el alfa pasa a ser el brillo)
- ESTELAS · BIEN: una máscara vacía o nula no tumba la canonización
- ESTELAS · BIEN: canonizar dos veces deja el dibujo igual (no se oscurece más)
- ESTELAS · BIEN: el tratamiento Normal deja la máscara como está
- ESTELAS · BIEN: la raíz aclara los tonos medios (brillo → raíz del brillo) · 0→0 · 64→127 · 128→180 · 255→255
- ESTELAS · BIEN: el núcleo enciende solo lo que pasa del umbral 0,40 (y lo lleva al blanco) · 0→0 · 64→0 · 128→255 · 255→255
- ESTELAS · BIEN: el umbral del núcleo es 0,40 (101 apagado, 102 encendido) · 101→0 · 102→255
- ESTELAS · BIEN: el mapa de degradado tiñe cada brillo con su color de la rampa · 0→0,0,0 · 64→38,10,13 · 128→50,20,50 · 255→0,40,200
- ESTELAS · BIEN: la rampa interpola entre sus paradas
- ESTELAS · BIEN: cada rampa tiene su llave (y la que no hay, «0»)
- ESTELAS · BIEN: el brillo de un píxel es su mayor canal
- ESTELAS · BIEN: sin hoja no hay cuadro (el servidor no tiene texturas)
- ESTELAS · BIEN: la estela nace vacía
- ESTELAS · BIEN: una posición no válida (NaN, infinito) no se apunta
- ESTELAS · BIEN: un avance menor que 0,05 px no se apunta (no se llenan puntos repetidos)
- ESTELAS · BIEN: la estela recuerda 24 posiciones como mucho y 420 px como mucho · posiciones 24 · largo 230 px
- ESTELAS · BIEN: el camino va de la cola a la punta (la punta es lo último apuntado) · cola 1870 · punta 2100
- ESTELAS · BIEN: los puntos del camino están en orden (cada uno más nuevo que el anterior)
- ESTELAS · BIEN: la estela recuerda el tic del último empuje · último empuje 200
- ESTELAS · BIEN: un salto de más de 1000 px (un teletransporte) reinicia el camino · posiciones 1
- ESTELAS · BIEN: fijar un camino de 30 puntos guarda los 24 más nuevos · guardadas 24 · cola 60
- ESTELAS · BIEN: al fijar un camino las posiciones no válidas se saltan
- ESTELAS · BIEN: limpiar vacía la estela
- ESTELAS · BIEN: sin suavizado el camino es el trazado tal cual
- ESTELAS · BIEN: con suavizado la esquina se redondea y los dos extremos no se mueven
- ESTELAS · BIEN: la cinta escribe dos vértices por punto · vértices 26

## Límites

- El arnés corre en servidor dedicado sin gráficos: comprueba catálogo, curvas, tratamientos, historia,
  geometría y recetas por código; nadie vio las imágenes.
- Los otros bancos de la casa se corrieron sobre la v6.221 (que ya incluye esta librería).
