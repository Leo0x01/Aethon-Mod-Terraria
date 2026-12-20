# v6.237 — EL ARO DEL UNIVERSO NACE DEL GRITO, LA IRA FUNDIDA CON EL UNIVERSO, EL ARSENAL DE LAS CONSAGRADAS Y LAS SOMBRAS DEL PAISAJE

**El ataque cinematográfico de Aethon Sellado pelea ahora dentro de un aro circular de 2000 px de radio, y el aro nace del grito del jefe.** El rectángulo de cuatro muros de la versión anterior desaparece. Las sombras de la página arrastran al jugador hasta debajo del dios; el dios queda clavado y grita: salen tres ondas expansivas que hacen 11 de daño cada una y **nunca matan** (con menos de 12 de vida hacen 0), y del centro del jefe sale una ola de bruma densa que crece más allá de los bordes de la pantalla; cuando su frente pasa por el límite, nace el aro con el shader de universo. Mientras nace, la cámara está sujeta al jefe y el jugador está aprisionado por las sombras; en cuanto el aro está entero, el jefe lo suelta y devuelve la cámara.

**El aro tiene ley**: pegado a él no pasas (el impulso muere ahí, saltan chispas doradas y la pantalla tiembla un poco); si te alejas, entras arrastrado y los bordes del aro arden mientras tanto; la ley solo alcanza hasta 2600 px del jefe, así que quien reaparece en su cama no queda enganchado. El aro no hiere: hieren las ondas del grito y la Ira.

**La Ira con el shader de universo es un solo ataque.** El haz que sale de cada figura es ahora la Ira entera de un Ser Exterior — su cono, su plasma, su alma, su núcleo y sus runas — con el universo solo en el contorno, y nace del centro exacto de la geometría. Hiere hasta 4560 px del centro: 2,28 veces el radio del aro.

**El dios se funde en bruma** cuando se esconde dentro de la geometría, y cuando la bruma se va solo queda la figura, rodeada por los once ojos: ellos son los que cargan el ataque. Cada figura nace y muere entre brumas.

**El Arsenal del Grimorio solo admite armas mágicas consagradas.** El mensaje del Arsenal vacío dice ahora «El Arsenal del Grimorio está vacío — vincula armas mágicas desde el altar», sale **una sola vez por partida** y solo **desde el despertar 40**, que es cuando se abre la primera ranura.

**Las sombras del paisaje del mundo interior representan a los jefes devorados**: una sombra por cada jefe que el grimorio ha devorado, más una por cada 20 niveles de despertar (seis al 120). Nunca hay menos de una.

## ESTADO — 20 de diciembre de 2026

**Compilación:** `Compilation finished with 0 errors and 0 warnings` (versión 6.237).

**El binario:** md5 `9f429e1d32e90fbae12f811d7cd920ec`.

**El arnés:** los ocho bancos de la casa quedaron en verde sobre este binario, sin excepciones ajenas a la sonda. El banco del ataque definitivo (ahora `definitivo237`) pasó sus 56 comprobaciones (eran 49): el grito y sus tres ondas (11 de daño, nunca letales), la ola de bruma y el nacimiento fundido del aro, la cámara sujeta y el aprisionamiento hasta el tick 120, la ley del aro (respiro de 72 px, alcance de 2600 px, tirón del 20 % entre 8 y 64 px), la Ira fundida (un solo perfil, universo en el contorno, hiere a 2500 px y no a 5000), los ojos alrededor de la geometría cargando 80·285·105·210·90 ticks, y el dios cubierto por la bruma. Los otros siete bancos (`figuras233`, `recuerdo222`, `guardado`, `vidadios`, `red`, `vacio` y `densidad`) también quedaron en verde.

**Lo que destapó el banco y se arregló en el mod** (tres arreglos de una línea): el aro parpadeaba un tick en cada cambio de fase; el dios nacía con el daño de contacto puesto durante un tick; y el aturdido arrancaba con un tick de hierro.

**Auditorías:** texturas 0 fallos · paridad de localización 0 fallos.

**Lo que el arnés no puede ver:** este sandbox no tiene gráficos ni audio. El aspecto del aro y su universo, la ola de bruma, el grito y sus ondas, la Ira con el contorno de universo, el dios fundiéndose, las sombras del paisaje y el mensaje del Arsenal hay que verlos en el juego; la lista está en `ATAQUE-DEFINITIVO-v6.237.md`, sección 13.
