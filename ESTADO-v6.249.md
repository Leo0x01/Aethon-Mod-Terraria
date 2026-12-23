# Estado de la versión 6.249 — sin publicar, falta la lista completa

Fecha: 23 de diciembre de 2026. La versión 6.249 NO está publicada: la última versión buena sigue
siendo la 6.248 (etiqueta `v6.248` en `main`). El código está guardado en la rama de trabajo
`wip/v6.240` de GitHub.

- Archivo compilado de pruebas: 40.325.074 bytes, md5 `a1dfbcb088f3bb56f0365930bd01d6f4`
  (`AethonMod_v6.249_EN_PRUEBAS.tmod`). Compila con 0 errores y 0 avisos.

## Lo que está hecho y comprobado

La pelea con Aethon Sellado (banco `fases246`, 32 comprobaciones en verde):

- Aethon Recuerdo se usa dentro de la cinemática de las geometrías, dibujado con sus versiones de luz
  hechas solo con código. Nace del cuerpo del dios cuando el cubo ocupa el centro, con el 8 % de su
  vida, sin ser jefe; lanza pernos sobre las tres figuras y, al estallar el icosaedro, se hunde en el
  dios y se apaga sin duelo, sin botín y sin contar como jefe. Si el dios cae en medio de la
  cinemática, el recuerdo se desvanece.
- El destello de cada cambio de fase se dibuja por código (ondas del grito de fase).
- La pelea ya no tiembla; solo tiembla el cambio de fase, rápido y corto.
- La estela de la Ira lleva el shader de universo en todo el cono y se queda solo con el contorno.

El mundo interior en multijugador:

- Estudio de cómo cambian de mundo otros mods (Wrath of the Gods y Subworld Library):
  `Investigacion-mundos-en-multijugador-v6.249.docx` y su copia en PDF. Cambiar de mundo de verdad en
  multijugador exige Subworld Library, que abre otro proceso de servidor por submundo y reconecta a los
  jugadores. No se adoptó.
- Salida aplicada: en un servidor, la puerta del mundo interior no cambia de mundo; despierta a Aethon
  Sellado en el mundo de Terraria. Pide las 1000 esencias del Eterno (consagradas en el altar o la
  puerta llevada en el inventario) y el despertar 119 o superior. Banco `altar249`: 13 de 13.
- El bolsillo por jugador quedó retirado de juego (no devolvía el cielo al salir); su código sigue en el
  mod, apagado.
- Arreglo: la pregunta «¿quién está dentro?» ya no falla con un jugador activo sin datos de los mods
  (lo destapó el banco `burla248`, ahora 21 de 21).

## Lo que falta para terminar

1. Correr la lista completa sobre este archivo: `bash tools/repite_bancos_v6249.sh` (dieciséis bancos,
   unos 26 minutos; el banco `fases246` dura ahora 90 segundos). La lista arrancada al final de la
   sesión quedó en 7 de 16, los siete en verde; hay que repetirla entera.
2. Cerrar: `python3 -I /home/z/my-project/scripts/cierra_v6249.py` (ya está actualizado con esta ronda).
3. Borrar este archivo del repositorio (`git rm ESTADO-v6.249.md`) y la copia de `download/`.
4. Commit y `bash /home/z/my-project/scripts/git_con_token.sh push -q origin wip/v6.240`.
5. Publicar solo si la lista terminó con «bancos en rojo: 0»:
   `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.249 notas_v6.249.md`.

## Lo que no se pudo probar

- Dos clientes de juego reales conectados a un mismo servidor (el sandbox no lo permite): la puerta se
  probó con muñecos dentro de un servidor dedicado.
- El aspecto en pantalla del destello de fase, del cono de universo y del sol de código de Aethon
  Recuerdo: el servidor de pruebas no tiene pantalla.
