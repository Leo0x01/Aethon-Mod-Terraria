# INFORME DE CONTINUACIÓN — v6.228

Repositorio: https://github.com/Leo0x01/Aethon-Mod-Terraria · Rama de trabajo: `wip/v6.228` · Etiqueta publicada: `v6.228` · Fecha: 2026-12-15

## 1. Estado

La «bolita de luz» del Metrónomo Tardío tenía causa conocida y está corregida en el código: era un error nuestro al pedir las texturas, no un problema de la tarjeta del jugador. La v6.228 está compilada con 0 errores y 0 avisos, pasa la auditoría de texturas, la paridad de localización y los tres bancos del arnés, y está publicada en GitHub con el `.tmod` y su md5 comprobado al bajarlo. Lo que falta es la confirmación en el equipo del jugador: su próximo `client.log` debe mostrar las cuatro texturas del cubo con su tamaño real.

Durante la sesión el sandbox se recicló una vez más. No se perdió nada: la v6.227 completa estaba en GitHub y el trabajo nuevo se subió a la rama `wip/v6.228` antes de escribir este informe.

## 2. La causa de la «bolita de luz»

El jugador mandó su `client.log` con la v6.227. Dos líneas dicen lo que pasa:

```
[AethonMod] telemetria: CuboTardio/telemetria — ordenes=20 texturas=1x1/1x1/1x1/1x1/64x64 viewport=1920x1080 … tarjeta=VA1917 SERIES
[AethonMod] telemetria: CuboTardio/sonda — control=0 ventana=0 marco=0 carasSueltas=0 carasIndexadas=0 sol=0 halos=44987 de 147456 px …
```

La primera línea mide las cinco texturas con las que se dibuja el cubo, en este orden: espacio, estrellas, marco, superficie solar y resplandor. Las cuatro primeras miden 1×1 píxel; el resplandor, que se carga por otro camino, mide 64×64. Las cuatro texturas reales miden 256×256, 256×256, 64×64 y 256×128. La segunda línea cuenta los píxeles que pinta la sonda del cubo en un lienzo oculto: todo lo que usa esas cuatro texturas pinta 0 píxeles y solo los halos pintan. La lectura del lienzo funciona en la tarjeta del jugador; lo que faltaban eran las texturas. Por eso el arma se veía como un punto de luz (el resplandor) y lo mismo en el cubo 3D que en el plano 2D, porque las dos vías dibujan con las mismas texturas.

El motivo está en cómo el mod las pedía. La función `CargarTexturas` del proyectil llamaba cuatro veces a `ModContent.Request<Texture2D>(ruta, AssetRequestMode.AsyncLoad).Value`. En el código de tModLoader (biblioteca ReLogic, archivo `ReLogic.dll`, clase `ReLogic.Content.Asset<T>`), `Value` devuelve un valor por defecto mientras el recurso no está cargado, y para `Texture2D` ese valor por defecto es una textura transparente de 1×1. La petición solo espera a que termine la carga cuando recibe `AssetRequestMode.ImmediateLoad`; con `AsyncLoad` la lectura del archivo se aplaza y la textura se crea un poco después, en el hilo principal. `CargarTexturas` se ejecuta en medio de un fotograma, guardó los cuatro marcadores de 1×1 y no volvió a pedirlos, porque su condición de recarga solo mira que no sean nulos. El resultado es igual en cualquier equipo.

El arnés no lo detectó porque el servidor dedicado no dibuja el arma y carga sus texturas de prueba por su cuenta, sin pasar por `ModContent.Request`.

## 3. Qué trae la v6.228

- **La corrección.** Las cuatro texturas se piden ahora en `AssetRequestMode.ImmediateLoad`, dentro de un `try`/`catch`: si un archivo falta, el fallo se registra (`[AethonMod] FALLO en MetronomoTardioProyectil: no se pudieron cargar las texturas del cubo`) y el arma sigue funcionando sin dibujar el cubo. Hay un tope de tres intentos de carga por sesión, para que un archivo que falta no llene el registro, y se vuelve a cargar si el juego descarta las texturas viejas.
- **La regla nueva de la auditoría.** `tools/audita_texturas_v6209.py` falla si encuentra una petición en diferido (`AsyncLoad`) leída con `.Value` en la misma sentencia. Con el fuente de la v6.227 marca 4 fallos (los cuatro pedidos del cubo); con el de la v6.228 marca 0. El mod tiene en total 300 peticiones de recursos. Los dos sitios que siguen usando `AsyncLoad` (el ruido del calor en `LibreriaDeCalor.cs` y las cuatro texturas del haz proyectado en `Efectos.HazProyectado.cs`) son correctos: guardan el objeto y miran si ya está cargado antes de leerlo.
- **El arnés** comprueba que el mod dice ser la v6.228.
- Nada más cambia para el jugador: mismo arma, mismos números, misma telemetría y misma tecla F9.

## 4. Verificado en el servidor

| Comprobación | Resultado |
| --- | --- |
| Compilación (`tools/build_v6189.sh`) | 0 errores, 0 avisos |
| `.tmod` | 39189219 B · md5 `fa6fe25f193117e36ef3d234a1a1d70d` |
| DLL descompilado del `.tmod` | los cuatro pedidos del cubo van en modo inmediato (`AssetRequestMode)1`) |
| Auditoría de texturas | FALLOS 0 (515 pedidos; 0 en diferido leídos con `.Value`) |
| Paridad de localización | FALLOS 0 (es-ES 2179 claves · en-US 2190) |
| metronomo224 | 57 comprobaciones · BIEN 57 · MAL 0 · VERDE |
| armas225 | 9 comprobaciones · BIEN 9 · MAL 0 · VERDE |
| sonda227 | 6 comprobaciones · BIEN 6 · MAL 0 · NO MEDIBLE 4 |

## 5. Lo que NO está verificado y qué falta del jugador

El sandbox no tiene pantalla ni GPU y el cliente de tModLoader no arranca sin Steam, así que el cubo no se ha podido ver aquí. Está comprobado que el binario pide las texturas del modo correcto; falta verlo pintado.

Para el jugador:

1. Descargar `AethonMod_v6.228.tmod` de la Release https://github.com/Leo0x01/Aethon-Mod-Terraria/releases/tag/v6.228 y ponerlo en la carpeta `Mods` de tModLoader (donde ya tenía el anterior), o dejar que lo reemplace.
2. Entrar a un mundo con el Metrónomo Tardío y usar el arma unos segundos, con la tecla F9 sin tocar.
3. Mandar el `client.log`. La línea `telemetria: CuboTardio/telemetria` debe decir ahora `texturas=256x256/256x256/64x64/256x128/64x64`. Si sigue diciendo `1x1`, el problema es otro y hay que mirar si aparece `FALLO en MetronomoTardioProyectil`.

Una precisión sobre el log anterior: decía `Selected AethonMod 6.227 for tML 2026.10.3.1 from Local`. «From Local» quiere decir que el mod estaba en la carpeta `Mods` del jugador, no en el taller de Steam; es lo normal para un `.tmod` instalado a mano y no indica ningún problema.

## 6. La investigación pedida: Wrath of the Gods y Terraria3DKit

### La esfera del jefe de Wrath of the Gods

Se revisó el fuente público del mod: https://github.com/TheFifthCircle/WrathOfTheGodsPublic (revisión `7cb5b86`, 11 de noviembre de 2025). La esfera del sol de la Deidad sin Nombre (`Content/NPCs/Bosses/NamelessDeity/Projectiles/ControlledStar.cs`, función `RenderSun`) no es una malla 3D. Es un sprite cuadrado dibujado con `Main.spriteBatch.Draw` al que se le aplica un shader de píxeles propio, `Assets/AutoloadedEffects/Shaders/Objects/NamelessDeity/SunShader.fx`, junto con dos texturas de ruido (`WavyBlotchNoise` y `PsychedelicWingTextureOffsetMap`). La ilusión de esfera la hace esta línea del shader, que recoge las coordenadas de textura hacia el centro:

```
float spherePinchFactor = (1 - sqrt(abs(1 - distanceFromCenterSqr))) / distanceFromCenterSqr + 0.045;
```

El mod sí tiene mallas de verdad, pero no esferas: un cilindro (`Core/Graphics/Meshes/MeshRegistry.cs`, usado por el círculo mágico `CosmicMagicCircle.cs`), lotes de estrellas como cuadriláteros en un búffer de vértices (`ConstellationProjectileRenderer.cs`, `EternalGardenSkyStarRenderer.cs`) y un sistema rápido de partículas. Todas se dibujan con `GraphicsDevice.DrawIndexedPrimitives` y shaders propios cargados con `ShaderManager.GetShader`.

Lo que se puede tomar de ahí: la técnica del sol (un sprite más un shader que deforma las coordenadas) sirve para dar profundidad a la esfera solar que va dentro del cubo sin construir una malla esférica. Exige escribir un efecto `.fx`, compilarlo con el mod y crear sus texturas de ruido; es una mejora posible, no una corrección.

### Terraria3DKit

Existe: es una librería de ejemplo anunciada el 20 de marzo de 2020 en el foro de Terraria (https://forums.terraria.org/index.php?threads/terraria3dkit-a-development-library-for-rendering-3d-objects-in-terraria.86677), en fase alfa, con licencia MIT y su desarrollo abandonado. El fuente está en https://github.com/xPanini/Terraria3DKitExample (revisión `74d66f1`, 20 de marzo de 2020). Su dibujo (`Terraria3DKit/Shapes/Shape.cs`) crea un `BasicEffect`, calcula las matrices de mundo, vista y proyección ortográfica, reinicia el `SpriteBatch` en modo inmediato y dibuja cada cara con `GraphicsDevice.DrawUserPrimitives` y la textura de esa cara.

Es el mismo método que ya usa el cubo del Metrónomo Tardío (`RenderizadorDelCuboTardio`): efecto básico, primitivas de usuario, proyección ortográfica. La técnica nunca fue el problema; copiar la librería no habría cambiado nada.

## 7. Lo que se puede hacer a partir de aquí

1. Lo primero es recibir el `client.log` de la v6.228 y comprobar las medidas de las texturas.
2. Si el jugador quiere un sol con más volumen, se puede probar el truco de Wrath of the Gods (sprite más shader) como versión separada, una sola cosa por compilación.
3. El banco del arnés sigue sin medir píxeles de la GPU; el camino para lograrlo sigue siendo el descrito en el prompt de la v6.227 (preparar una ventana SDL y resolver el fallo al crear un `BasicEffect` en el servidor).

## 8. Dónde vive todo

- Código de la corrección: `AethonMod/Content/Projectiles/Libreria/MetronomoTardioProyectil.cs` (función `CargarTexturas`).
- Regla de la auditoría: `tools/audita_texturas_v6209.py` (constantes `DIFERIDO` y `PEDIDO`, función `fin_de_llamada`).
- Bancos: `tools/arnes_v6227.sh`, fuentes en `tools/arnes_v6224/`, informes en `tools/arnes_v6224/*_informe.txt`.
- Prueba de la causa: `/tmp/tml/Libraries/ReLogic/1.0.0/ReLogic.dll`, descompilado con `ilspycmd` (`DOTNET_ROOT=/tmp/sdk DOTNET_ROLL_FORWARD=Major`); el `client.log` del jugador está en la carpeta `upload/` del entorno de trabajo y sus líneas clave están copiadas en la sección 2.
- Los fuentes de Wrath of the Gods y de Terraria3DKit se clonaron solo para leerlos (sin token) en `.work/wotg/src` y `.work/t3dkit/src`; no están en el repositorio y se vuelven a clonar desde las direcciones de la sección 6.
