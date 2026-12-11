# ESTADO v6.220 — La librería de estelas y máscaras de efectos

**Carta del usuario:** «de esto solo me interesa los efectos visuales VFX: investiga profundamente cómo crea
los efectos visuales, todos los assets, texturas y todos los recursos usados; recrea todas las texturas
dentro de este mod con tus propios métodos y con nombre en español; investiga cómo usa las texturas y crea
una librería exclusiva que use estos datos para la creación de nuevos efectos; lo más importante son las
texturas de la carpeta Trails, esa es la prioridad; al final nada de referencias externas».

**Estado: LISTA PARA PUBLICAR.** Compilación con 0 errores y 0 avisos: .tmod de 39079715 B, md5 ab92308297a4efbbd2def55aed2af6e9.
Sobre esa compilación el banco «estelas» del arnés dio **RESUMEN: 95 comprobaciones · BIEN 95 · MAL 0 · resultado: VERDE**
(cuenta el catálogo de 374 máscaras con nombres en español, los archivos presentes, las curvas, los
tratamientos de píxeles, la historia de la estela, la geometría de la cinta, las once recetas de estela
y las dos de haz, y las estelas de los 14 proyectiles del mod nacidos de verdad).

## 1. El estudio del paquete de efectos

723 archivos y 449 PNG del paquete (Trails y Trails/Clear, Beams, Flames, Smoke, Flashes, Rings, SwordSlash,
Extra), estudiados como DATO, sin ejecutar nada (el paquete trae .exe y .dll que no se usaron). Las 45
máscaras de estelas: 37 grises totalmente opacas (el brillo viaja en el canal del alfa según el sombreador
original) y 8 con transparencia real. Hallazgos en `HALLAZGOS_v6220.md` (viaja en el paquete de descarga).

## 2. Las 374 texturas propias, con nombres en español

Generadas por método propio (`tools/gen_mascaras_v6220.py`, catálogo `Mascaras.Generado.cs`): estelas
delgadas, anchas, de cometa, de lava, de escarcha, de rayo, de tinta; cortes; anillos; degradados; destellos
y núcleos. Ninguna es una copia de píxeles del paquete: cada una se dibuja con las curvas y tratamientos
propios del mod. Van dentro del `.tmod` (carpeta `AethonMod/Content/Effects/Mascaras/`).

## 3. La librería C# (`AethonMod/Content/VFX/`)

- `MascarasLib`: catálogo, carga perezosa y tratamientos (normal, raíz, núcleo, mapa de degradado);
  canoniza las máscaras con alfa para que se pinten iguales con o sin multiplicación previa.
- `CurvasVFX`: diez curvas de animación en tres sentidos (todas van de 0 a 1).
- `EstelaPintada` y `PinturaDeCinta`: la estela con máscara (historia de hasta 24 posiciones y 420 px,
  teletransporte, estrechamiento, siete fundidos, degradado).
- `HazPorCapas`: el haz de varias capas de luz.
- `RecetasVFX`: once recetas de estela y dos de haz ya montadas.
- `EstelasPintadasSystem` + `NacimientoDeProyectil`: pintan la estela de 14 proyectiles del mod.

## 4. Correcciones hechas en esta versión (halladas por el arnés)

1. `Projectile.identity` es el número de casilla y no cambia al reutilizarse la casilla: la comprobación
   antigua nunca se disparaba. Ahora la librería cuenta los nacimientos de cada casilla con un
   `GlobalProjectile` (aviso `OnSpawn` del juego) y reinicia la estela cuando cambia.
2. El haz se recortaba a 420 px (el límite de las estelas). Los caminos fijados ya no se recortan.
3. La coordenada de textura daba la vuelta en la punta de la estela (el último tramo se dibujaba al revés).
   Ahora crece sin dar la vuelta y el muestreo repetido lo hace la tarjeta gráfica.

## 5. Sin referencias externas

Una búsqueda en todo el código del mod de los nombres del paquete (VFXPlus, Trail7, FlameTrail, WackBeam,
Extra_196, FlashLightBeam, SmokeTrail, SwordBeamA…) da 0 resultados. El `.tmod` compilado contiene las 374
máscaras dentro del propio mod.

## 6. Verificación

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

## Los límites de esta verificación

- Este entorno no tiene gráficos: el arnés corre en un servidor dedicado sin pantalla y nadie vio las
  estelas dibujadas. No hay previsualizaciones de esta versión y no se pueden fabricar aquí.
- Los demás bancos de la casa (banco, mbanco, vacío, guardado, red, vidadios, rc2, montura) se corrieron
  en la v6.221 sobre la compilación que incluye esta librería; sobre la compilación exacta de esta
  etiqueta se revalidó el banco «estelas» (el que la cubre).
