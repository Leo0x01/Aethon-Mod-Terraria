# Cambios de la v6.231 — «Los Soles Rúnicos y el Cubo Solar»

Fecha: 2026-12-15 · Versión anterior: v6.230 · Compilada con tModLoader 2026.09.3.1 (0 errores, 0 avisos)

## Qué cambia para el jugador

- **LA IRA DE UN SER EXTERIOR ARREGLADA** (la carta: «no se escuchan bien los efectos de sonido del ataque ira de un ser exterior»): los dos sonidos del ataque rehechos de verdad — la **carga** (5,15 s: el motor profundo que despierta, el tren de pulsos que acelera de 8 a 24 por segundo, el siseo que sube y la lluvia de chispas) y el **lazo del disparo** (1,75 s **sin costura**: el rugido del conducto, el zumbido armónico y los crujidos de electricidad), ambos en Ogg con el ffmpeg de la casa.
- **LOS CÍRCULOS RÚNICOS SE QUEDAN CERRADOS** (la carta: «al cargar los círculos runicos de agujeros se van cerrando, pero al atacar se abren y eso está mal»): el radio de la corona del conducto ya no depende del encendido — quien nace ya disparando (el grimorio, cuya carga fue la ceremonia) **nace cerrado**, y quien cargó **no se reabre ni al morir** (la despedida apaga la alfa, no reabre el círculo). Se revisaron 20 commits atrás: la fórmula era la misma; el fallo era el encendido de los haces que nacen con carga cero.
- **EL ARMA DE LA IRA EXISTE Y LLEGA** (la carta: «si hay armas de ese ataque yo no las tengo, recuerda todas las armas debes darsela al jugador»): la conducta del arma vivía registrada en el sistema de haces sin ningún ítem que la disparara. **Ira de un Ser Exterior** (arma mágica, daño 120, maná 50, Rosa) sujeta el conducto en la mano: el círculo se cierra (2 s) y el conducto entero dispara (600 t) siguiendo al cursor, con el retroceso empujando al portador. Un conducto vivo por portador. En la Bolsa de los Efectos.
- **EL SOL DE LAS FIGURAS ES EL SOL RÚNICO DEL MOD** (la carta: «usas una esfera en 3d para representar el sol, eso está mal, debes usar un sol runico de los que tiene el mod»): el cuerpo de plasma de la familia de los soles rúnicos, con la paleta de la casa (blanco-azul-morado), pintado **entre las dos tandas de ventanas** de la malla — sigue viviendo DENTRO de la figura — y sin el aura ancha: nada sobresale de las caras. La esfera 3D murió.
- **DOS ANILLOS RÚNICOS SOLARES POR FUERA** (la carta: «el anillo runico del sol debe ir fuera de la geometría, teniendo ambos 2 anillos runicos solares»): el sistema de anillos del mod (dos anillos de glifos, cada uno en su plano orbital y con GIRO ALTERNO) abrazan la figura por fuera, calzados con el alcance de las ventanas y siguiéndolas cuando se cierran. En el Cubo Solar, el Dodecaedro Solar y el Icosaedro Solar.
- **EL DESTELLO CENTRAL SE FUE** (la carta: «hay un destello central que sobresale de las caras, ese destello no debe ir ahí»): los tres halos y el resplandor manual murieron — durante las fases nada sobresale de las ventanas.
- **LA SECUENCIA NUEVA DEL ESTALLIDO** (la carta: «cuando van a explotar el sol se expande y sobresale, esto no debe pasar; al cerrarse el sol debe hacerse más pequeño, luego las caras comienzan a brillar y se abren de repente explotando junto con el sol creciendo aun más pero nunca sobrepasando las caras»): al cerrarse **el sol SE ENCOGE** (hasta el 45 % de su radio), las ventanas arden, y en el estallido **TODO SE ABRE DE GOLPE** (6 ticks) con el sol creciendo hasta el 96 % del despegue — jamás sobrepasa las caras.
- **EL METRÓNOMO SE VUELVE CUBO SOLAR** (la carta: «copia todo el cubo en una nueva arma llamada Cubo Solar y borra todo lo referente al metrónomo»): el arma entera renombrada — sus cuatro archivos, sus cinco sonidos, su marco, su icono, su polvo de chispas, su telemetría, su config y sus claves en español e inglés — con **cero menciones** del nombre viejo en todo el mod (el Metrónomo de Púlsar, otra arma, queda intacto y protegido).
- **LA TERCERA FIGURA: EL ICOSAEDRO SOLAR** (la carta: «crea una 3ra figura geometrica esta vez un icosaedro»): un icosaedro de verdad — veinte ventanas **triangulares** armadas sobre sus doce vértices, cada esquina compartida por cinco ventanas, el sólido cierra sin huecos — con la paleta y el espacio COMPARTIDOS con sus hermanas (la carta: «las 3 figuras deben usar los mismos colores y patrones»), cinco sonidos de cristal propios (el carillón de lanzamiento, la campanita de hielo del roce, la escarcha que se asienta al cerrar, el coro de cristal del encendido y el estallido en lluvia de esquirlas) y el icono de la cara del dado de veinte. Daño 34, uso 20, maná 10, Rosa. En la Bolsa de los Efectos.
- **La Bolsa de los Efectos entrega las CUATRO armas**: el Cubo Solar, el Dodecaedro Solar, el Icosaedro Solar y la Ira de un Ser Exterior.

## Medido en el arnés (servidor dedicado, sin GPU)

| Banco | Resultado |
| --- | --- |
| cubosolar224 (antes metronomo224) | 60 comprobaciones · BIEN 60 · MAL 0 · VERDE |
| dodecaedro230 | 23 comprobaciones · BIEN 23 · MAL 0 · VERDE |
| **icosaedro231** (nuevo) | 20 comprobaciones · BIEN 20 · MAL 0 · VERDE |
| sonda227 | 6 BIEN · 0 MAL · 4 NO MEDIBLE (sin GPU) |
| estelar224 | 12 comprobaciones · BIEN 12 · MAL 0 · VERDE |
| armas225 | 11 comprobaciones · BIEN 11 · MAL 0 · VERDE |

El banco nuevo del icosaedro mide: el contrato; las veinte ventanas equiláteras; el sólido que cierra (doce esquinas compartidas de a cinco); la secuencia nueva (el sol se encoge al brillar y el estallido se abre de golpe); las órdenes (60/80) con el límite de las lejanas; las texturas y los sonidos; la bolsa con las cuatro armas; y el vuelo entero (el primer roce a menos de 115 px, tres golpes cada 22, el cierre y el estallido que alcanza al vecino y no al lejano, y la deriva sola que cierra a los 145).

Auditoría de texturas: FALLOS 0. Paridad de localización: FALLOS 0. `.tmod`: 40264775 B · md5 `f29bd104b2180a9bd2d61bcf80f23189`.

## Lo que esta versión NO resuelve

El servidor de pruebas no tiene pantalla ni GPU: las tres figuras y el sol rúnico están verificados por números (geometría, órdenes, texturas píxel a píxel y el vuelo del banco), no a la vista. Si algo no se ve bien en tu equipo, manda el `client.log`: las líneas `CuboSolar/telemetria`, `DodecaedroSolar/telemetria` e `IcosaedroSolar/telemetria` dicen qué se mandó pintar y con qué tarjeta.
