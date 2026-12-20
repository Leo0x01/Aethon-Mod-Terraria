# INFORME DE CONTINUACIÓN — v6.237

## Estado
- Ramas `wip/v6.237` y `main` a la par con todo el código de la versión. Los cinco puntos de la carta están implementados, medidos y documentados; ver `CHANGES_v6.237.md` y `ATAQUE-DEFINITIVO-v6.237.md`.
- Compila con 0 errores y 0 advertencias (versión 6.237 en `AethonMod/build.txt`).
- El binario entregado es el de md5 `9f429e1d32e90fbae12f811d7cd920ec` (40.283.979 bytes). Sobre él, los ocho bancos de la casa quedaron en verde (el del definitivo con 56 comprobaciones), sin excepciones ajenas a la sonda.
- **Release**: se publica con `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.237 notas_v6.237.md`; el guion sube la rama, avanza `main`, mueve la etiqueta y vuelve a bajar el `.tmod` de GitHub para comparar su md5.

## Lo que se hizo
1. **El estudio** (solo lectura; nada ajeno entra en el mod): se leyó la fuente pública del jefe de referencia para aprender cómo encierra al jugador — un círculo alrededor del jefe, un estado que sujeta a quien se aleja demasiado y un anillo dibujado a 2000 px. La técnica se reescribió desde cero al estilo de la casa; el enlace vive solo en los documentos (`ATAQUE-DEFINITIVO-v6.237.md`, sección 6.2).
2. **El aro del universo** (`VFX/Libreria/AroDelUniverso.cs`, nuevo): un círculo de 2000 px de radio centrado en el jefe, pintado en cuatro pasadas con el universo de la casa (la noche, el espacio, las estrellas y los bordes dorados que arden mientras alguien anda fuera); los fundidos van por el brillo del color de los vértices y una mezcla multiplicativa. `Systems/SalaDelUniverso.cs` pasó a ser el velo que cubre el mundo de fuera del círculo (degradado de 240 px).
3. **El grito y sus ondas** (`AethonSelladoDefinitivo.cs`): la fase de preparación y la del cerco se fundieron en el grito (150 ticks): tres ondas que hacen 11 de daño y nunca matan (0 con menos de 12 de vida; el golpe va directo a la vida), la ola de bruma que crece hasta 2600 px en 110 ticks y el nacimiento fundido del aro (tick 85, entero en el 115). La cámara está sujeta y el jugador aprisionado por las sombras hasta el tick 120, donde el jefe lo suelta y devuelve la cámara.
4. **La ley del aro** (`Players/JugadorPresoDelDefinitivo.cs`, reescrito): alcance de 2600 px; quien quedó fuera entra arrastrado (20 % por tick, entre 8 y 64 px); el aro es de verdad (clavado en el respiro de 72 px, la velocidad contra él muere, empujoncito, chispas y temblor pequeños). El aro no hiere.
5. **La Ira fundida** (`PerfilDeHaz.IraDelUniverso()`, `Efectos.Conducto.cs`, `ConductasDelUniverso.cs`): los barridos, el estallido y los cuatro haces usan un solo perfil — la Ira entera del dios con el universo solo en el contorno —, nacen del centro de la geometría y hieren hasta 4560 px.
6. **El dios en bruma y los ojos** (`AethonSelladoDefinitivoBruma.cs`, nuevo; `DefinitivoCubreAlDios`, `OrbitaDeLosOjos`, `CargaDeLosOjos`): el dios se funde entre brumas cuando se esconde en la geometría; los ojos pasan a una órbita de 180 px alrededor de la figura y son ellos los que cargan el ataque; cada figura nace y muere entre brumas.
7. **La cámara**: sujeta al jefe desde el arranque hasta el tick 120 del grito; con las figuras ya es del jugador. Los clientes de una partida en red la sujetan y la sueltan leyendo el estado que llegó (`AethonSelladoDefinitivoDibujo.cs`).
8. **El Arsenal** (`Weapons/Investigaciones/ArsenalDelGrimorio.cs`, `UI/IUAltarDeOfrendas.cs`, `Systems/AltarUnicoSistema.cs`, localización en los dos idiomas): solo entran armas mágicas consagradas (sin exenciones: las tres figuras se consagran primero); el aviso del Arsenal vacío dice «vincula», suena una sola vez por partida y solo desde el despertar 40; la voz vuelve a nacer al entrar en un mundo y al salir de él.
9. **Las sombras del paisaje** (`Effects/CieloInteriorEterno.cs`): una por cada jefe devorado más una por cada 20 niveles de despertar, nunca menos de una y con el techo de seguridad de 33.
10. **El arnés**: el banco `definitivo237` (`tools/arnes_v6224/V6237.cs`) sustituye a `definitivo234` y pasa de 49 a 56 comprobaciones; `figuras233` pasa de 44 a 47 (solo consagradas, la voz del Arsenal y las sombras del paisaje). El banco destapó tres defectos de verdad en el mod (el aro parpadeaba un tick en cada cambio de fase; el dios nacía con el daño de contacto puesto; el aturdido arrancaba con un tick de hierro) y los tres quedaron arreglados con una línea. `tools/repite_bancos_v6237.sh` corre los ocho bancos seguidos y `tools/simula_aro_v6237.py` hace las cuentas del documento técnico.

## Lo que NO se pudo hacer
- **Verificación visual y de sonido**: este sandbox no tiene ventana gráfica ni audio. El aspecto del aro y su universo, el velo, el grito y sus ondas, la ola de bruma, la Ira con el contorno de universo, el dios fundiéndose, las sombras del paisaje y el mensaje del Arsenal no se vieron; solo se comprobó su lógica en servidor. La lista para mirar en el juego está en `ATAQUE-DEFINITIVO-v6.237.md`, sección 13.
- **El eco de pantalla del grito en los invitados de una partida en red** (temblor, destello, frentes visibles de las ondas y rugidos): se dispara desde la lógica del jefe, que solo corre en la máquina que manda, igual que el resto de gestos de pantalla del ataque desde versiones anteriores. La bruma, el aro, el velo y la Ira sí se ven en todas las máquinas, y las ondas hieren en todas.
- **El shader de la casa (`HazConcentrado`) no se recompiló**: su herramienta de compilación no está en este entorno; los fundidos del aro y del velo se hacen con el brillo del color de los vértices y una mezcla multiplicativa.

## Pendiente, en orden
1. **Ver en el juego** lo de la sección 13 del documento técnico: el grito y sus ondas, la ola de bruma, el aro y su universo, el velo, la cámara que vuelve al jugador, el roce y el tirón de la ley, la Ira con el contorno de universo, el dios que se funde, las sombras del paisaje y el Arsenal.
2. **Si algo no gusta a la vista**, todo son constantes (en `PROMPT-PROXIMA-SESION.md` está la lista).
3. **Si se juega en red**, valorar llevar el eco de pantalla del grito a los invitados (hoy solo lo ve y lo oye la máquina que manda).
4. No queda nada más de la v6.237.

## Para restaurar el entorno en una sesión nueva
- Clonar con el ayudante de credenciales de la casa y restaurar con `bash tools/restaura_entorno_v6227.sh` (el sandbox se recicla).
- La paridad de localización necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta.
- El banco del definitivo: `bash tools/arnes_v6227.sh definitivo237 definitivo237 170`. El guion `tools/repite_bancos_v6237.sh` corre los ocho bancos seguidos y deja el resumen en `arnes/salida/bancos_finales_v6237.txt` (una copia vive en `tools/arnes_v6224/`).
