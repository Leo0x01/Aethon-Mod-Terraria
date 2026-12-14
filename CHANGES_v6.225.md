# Cambios de la v6.225

Aethon, el Grimorio Eterno — tModLoader. Compila con 0 errores y 0 avisos; la
auditoría de texturas contra lo que viaja en el .tmod da 0 fallos.

1. **LAS DIEZ ARMAS DE ESTELA DE LA v6.224 SE BORRARON** (la carta: «puedes
   borrar las nuevas armas todas se ven horrible»): las diez clases de ítem y
   sus diez proyectiles, sus recetas de estela (27 → 17 registradas), sus
   nombres y consejos en es-ES y en-US, y su lugar en la Bolsa de las Armas
   de Efectos. Los PNG se quedan en el proyecto (la regla de la casa).
2. **LA BOLSA DE LOS EFECTOS trae ahora SOLO el Metrónomo Tardío**; el kit
   de entrada (LlevaElKit) reconoce solo al Metrónomo.
3. **EL METRÓNOMO TARDÍO REWORK VISUAL** (la carta: «no se ve nada, ni el
   cubo 3d ni el sol en el interior ni nada, solo se ve una pequeña bola de
   luz, tiene que verse igual a la referencia»):
   - el cubo mide ahora 70 px de cara y 47 de despegue (~130 px en pantalla:
     el TRIPLE del jugador, como la figura de la referencia al 77 % del lienzo);
   - la caja de choque pasa de 64 a 96 px;
   - EL SOL: radio 34 (68 px de diámetro, el 26 % del ancho del cubo como
     en la imagen), BLANCO puro al centro (curva frente^1,5 con el blanco
     desde 0,35 — la curva cúbica aplastaba el blanco a un solo punto),
     amarillo al medio, naranja solo el limbo;
   - el panel de ABAJO queda OSCURO (la sombra del hueco de la referencia,
     sin lavarse con blanco) y el de la DERECHA es VERDE;
   - las ventanas al espacio cubren 230 px (el paralaje se lee más).
4. El banco armas225 del arnés mide el borrado (9 comprobaciones VERDE) y el
   metronomo224 recalibrado al rework (57 VERDE).
