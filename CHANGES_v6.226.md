# Cambios de la v6.226

Aethon, el Grimorio Eterno — tModLoader. Compila con 0 errores y 0 avisos; la
auditoría de texturas contra lo que viaja en el .tmod da 0 fallos.

## LA CURA DEL «SOLO VEO UNA BOLITA» (la carta de la v6.225: «metronomo
## tardio no se ve 3d, solo una bolita»)

**La causa, encontrada con la captura y el client.log del jugador:** la
captura mostraba el núcleo del sol y su halo — y NI UN pixel de las caras; el
log estaba limpio (la malla 3D no lanzaba nada). El culpable: **la vía 2D de
repuesto del cubo**. Su paralaje es ABSOLUTO: la deriva vale
centroMundo/384 — en un mundo 4200×1200 eso son UV de 43+. La via 2D
convertía esa UV en un `sourceRectangle` en pixeles de textura: con u=43,
x=11328 sobre una textura de 256 px → rectangulo fuera de rango → **LA CELDA
NO SE PINTABA**. Las 24 celdas de las 6 caras morían igual, el marco tenue
y el disco del sol eran lo unico que quedaba: una bolita.

**La cura (RenderizadorDelCuboTardio.DibujarCelda):** la UV se PLIEGA a 0..1
(`mod 1`) antes de calcular el rectangulo de origen — exactamente el
envoltorio que la malla 3D hace con `SamplerState.LinearWrap`. La ventana
muestra la misma porcion de nebulosa en cualquier esquina del mundo y LAS
CARAS SE VEN. Ademas: el rectangulo se acota con clamps a los bordes de la
textura y `Dibujar` deja por escrito (RegistroSistema.Aviso, una linea por
sesion) cuando el cubo viaja por la via 2D — el proximo client.log lo dira.

**Verificacion (sin GPU en el sandbox):** la prueba de software
`prueba_plano2d_v6226.py` reproduce el bug con la formula vieja (la cara
pinta 0.0 % con deriva 43) y con la cura pinta el 7.5 % — la cara COMPLETA
(70×70 px en el lienzo). Bancos: `metronomo224` VERDE 57/57 y `armas225`
VERDE 9/9 con el mod v6.226; compilacion 0/0; auditoria 0 fallos.
