# Cambios de la v6.229 — «El sol dentro del cubo»

Fecha: 2026-12-15 · Versión anterior: v6.228 · Compilada con tModLoader 2026.09.3.1 (0 errores, 0 avisos)

## Qué cambia para el jugador

- **El cubo creció un 50 %.** La carta: «el proyectil es muy pequeño, deberías hacerlo al menos un 50 % más grande». Las caras pasan de 70 a 105 px de lado, el sol de 68 a 102 px de diámetro, la cámara se aleja con él (de 240 a 360 px, para que la perspectiva se vea igual), la caja de choque pasa de 96 a 144 px y la onda del estallido de 160 a 240 px de radio.
- **El sol es blanco, azul y morado.** La carta: «la bola de luz no se ve bien, así que es mejor sustituirla por un Sol… que sea uno blanco, azul, morado». El sol nuevo tiene el núcleo blanco, el anillo medio azul claro y el limbo morado: la esfera 3D, el disco de la vía 2D, los tres halos, las chispas del estallido, la luz que emite el proyectil y la onda final siguen ahora esa paleta. La superficie de la esfera se regeneró con grano de fotosfera (blanco-azul sobre morado, sin un solo verde).
- **El sol vive DENTRO del cubo.** La carta: «el sol debe estar dentro del cubo, detrás de las caras que están frente al jugador y delante de las que están detrás del sol». Hasta la v6.228 el sol se pintaba encima de todas las caras (y en la vía 2D el disco iba al final). Ahora las órdenes se parten en dos tandas: primero las caras lejanas, luego el sol, luego las caras cercanas; los halos arden al final, por encima de todo. La misma partición en la vía 2D.
- **Bordes de 1 píxel.** La carta: «las caras del cubo tienen bordes muy gruesos, deben ser bordes de 1 pixel». El marco viejo traía un aro blanco de 7 px y una pluma oscura de 9; el nuevo es un filete de UN texel en una hoja de 128 (en una cara de 105 px, menos de un píxel de pantalla) con un solo peldaño de suavizado.
- **El rastro son runas.** La carta: «el rastro que deja de polvo está mal, debería usar runas como polvo, al menos 3 diferentes». Cuatro glifos de la casa, cada uno con su gesto: la runa menor (deriva en espiral), la del círculo (late), la doble (cae meciéndose) y la chispa rúnica (vuela recta), teñidas con el blanco-azul-morado del sol. El estallido abre además tres anillos de onda.
- **Cinco sonidos propios.** La carta: «crea efectos de sonido para el proyectil». El arma ya no usa el rayo de vanilla: el uso (tictac con campana), el golpe de roce (campanita de cristal), el cierre (chasquidos que aceleran y el pestillo), el encendido (grave que crece con la luz subiendo) y el estallido (trueno, bofetón de aire y lluvia de campanitas). Sintetizados por `tools/gen_sonidos_metronomo_v6229.py`, en `.wav`.
- **La Ira de un Ser Exterior hiere con todo su ancho.** La carta: «su rango de ataque está dentro del haz, pero no ocupa todo el haz, solo el centro». Desde la v6.224 el haz del grimorio y del arma herían con un cono estrecho de 0,20 rad; vuelve a la silueta completa del conducto (todo el cuerpo de plasma que se ve), y queda un número nuevo en el perfil (`GrosorDeColision`) para afinar ese ancho con una sola cifra. El haz del jefe conserva su cono (0,28 rad): es su ataque.
- **El haz de la Ira deja un rastro de runas.** La carta: «el haz debería dejar un rastro de partículas, estas serán pequeñas runas, al menos 10 diferentes». El abecedario de doce runas de la casa (`PolvoRunaDelHaz`, 12 láminas) ya existía desde la v6.224 pero solo lo soltaba el haz del grimorio, muy espaciado (una cada 9 ticks). Ahora las tres conductas lo sueltan (grimorio y arma: 2 runas cada 6 ticks; jefe: 2 cada 9), teñidas con la paleta de la Ira del tramo del conducto donde nazcan.

## Medido en el arnés (servidor dedicado, sin GPU)

| Banco | Resultado |
| --- | --- |
| metronomo224 | 59 comprobaciones · BIEN 59 · MAL 0 · VERDE |
| armas225 | 11 comprobaciones · BIEN 11 · MAL 0 · VERDE |
| sonda227 | 6 comprobaciones · BIEN 6 · MAL 0 · NO MEDIBLE 4 (la GPU no existe en el servidor) |
| estelar224 | 12 comprobaciones · BIEN 12 · MAL 0 · VERDE |

El banco del metrónomo estrena cuatro comprobaciones (los cinco sonidos existen y son WAV sanos; el rastro son las cuatro runas; los números del cubo nuevo y el orden de pintado con el sol dentro). El banco de armas estrena dos (la silueta del arma y las runas del jefe). El banco estelar se reparó: apuntaba a la Vela del Alba, una de las diez armas retiradas en la v6.224 (su informe verde era de aquella época), y ahora usa el Metrónomo.

Auditoría de texturas: FALLOS 0 (517 pedidos; 0 en diferido leídos con `.Value`). Paridad de localización: FALLOS 0 (es-ES 2179 · en-US 2190). `.tmod`: 39567610 B · md5 `191a50752c61f2e3da3cc87acd1cc151`.

## Lo que esta versión NO resuelve

El servidor de pruebas no tiene pantalla ni GPU: el cubo nuevo (el orden del sol, los bordes de 1 px y las texturas nuevas) no se ha podido ver aquí. Está verificado por números (geometría, órdenes de pintado, píxeles de las texturas) y por los cuatro bancos. Si algo no se ve bien en tu equipo, manda el `client.log`: la línea `telemetria: CuboTardio/telemetria` sigue ahí y ahora debe decir `texturas=256x256/256x256/128x128/256x128/64x64` (el marco nuevo es de 128).

## Herramientas del repositorio para esta versión

`tools/gen_sol_tardio_v6229.py` (el sol blanco-azul-morado y el marco de 1 px, con las muestras que mide el arnés), `tools/gen_sonidos_metronomo_v6229.py` (los cinco sonidos), y el arnés actualizado (`tools/arnes_v6224/V6224b.cs`, `V6225.cs` y `V6224c.cs`).
