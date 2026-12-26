# AethonModPrueba — la versión de prueba

Esta carpeta es **otro mod**, independiente de `AethonMod/`: mismo contenido
que la versión 6.251, preparado para que lo pruebe un jugador real desde cero.

## Las dos reglas de la versión de prueba

- **Nada se regala al empezar.** El jugador nuevo no recibe ni un item del mod.
  El grimorio llega solo, como en el juego normal: en la primera noche cae la
  bruma con el grimorio dormido y el jugador lo toma.
- **Sólo quedan dos recetas:** el **muñeco negro** (5 maderas + 5 esencias del
  Eterno) y el **Altar de la Consagración del Eterno** (20 piedra + 2 estrellas
  caídas + 1 diamante). El **Libro Consagrado** no es una receta: se consagra el
  Tomo de hechizos (el que vende el Mago) en el altar, pagando esencias.

Las dos reglas viven en dos archivos propios de esta carpeta:
`Content/Players/JugadorDePruebas.cs` (sin regalos) y
`Content/Systems/SinRecetasDePrueba.cs` (sin recetas).

## Qué la hace independiente

En tModLoader el nombre de un mod es el nombre de su carpeta. Esta carpeta se
llama `AethonModPrueba`, así que el mod se llama así, y con ese nombre guardan
sus datos los personajes y los mundos: no chocan con los de `AethonMod`.

| | Versión real | Versión de prueba |
|---|---|---|
| Carpeta | `AethonMod/` | `AethonModPrueba/` |
| Clase principal | `AethonMod` | `AethonModPrueba` |
| Espacio de nombres | `AethonMod.Content…` | `AethonModPrueba.Content…` |
| Archivo compilado | `AethonMod.tmod` | `AethonModPrueba.tmod` |
| Actualizador del fuente | `ACTUALIZAR-FUENTE.bat` / `actualizar-fuente.sh` | `ACTUALIZAR-PRUEBA.bat` / `actualizar-prueba.sh` |

**Lo que se cambie en esta carpeta no toca a `AethonMod/`, y al revés.** Las
dos se compilan por separado y ninguna lee los archivos de la otra.

## Lo que la versión de prueba corrige por su cuenta

| Versión | Qué cambió |
|---|---|
| `0.6.253` | **El menú espera a que los mods terminen de cargar.** El fondo del menú (el paisaje con las sombras según el despertar de los personajes guardados) leía los personajes en cuanto arrancaba el juego, mientras los mods todavía se cargaban en otro hilo. Si un personaje llevaba objetos de otros mods que aún no existían, tModLoader anotaba una «Excepción silenciosa» por cada intento (seis en el registro del primer jugador real), y encima ese personaje quedaba marcado como leído sin datos: el menú se quedaba en su paisaje mínimo hasta salir de un mundo. Ahora el lector no abre ningún personaje hasta que termina la carga. Vive en `Content/Effects/MenuDelEterno.cs` (`GrimoriosGuardados.Leer`). |
| `0.6.254` | Hereda la **6.252**: el ciclo día/noche del menú con su paisaje de superficie al azar, las sombras de página de la caza (lisas, con la textura horizontal), el filtro de la pantalla de carga centrado, la cinematográfica de ataque una sola vez 10 s tras la fase 3, la bruma en el nacimiento de cada ira, los dos recuerdos deambulando y persiguiendo al jugador, la visita del juez del 1 % (el dios en persona, 11 % por tick) y todos los mensajes del sello a la mente del jugador. |
| `0.6.255` | Versión de **higiene** tras el `client.log` del 25/12: la puerta de la carga del lector del menú ya vivía aquí desde la 0.6.253 (ninguna «Excepción silenciosa» al abrir personajes mientras los mods cargan) — ahora la sonda de la carga corre en el arnés común y también prueba a la versión real; y la documentación enseña a curar el error «El espacio de nombres y el nombre de la carpeta no coinciden» (una carpeta `ModSources\AethonMod` vieja que no es la del repo: `ACTUALIZAR-FUENTE.bat` la borra y la reemplaza). |

La versión real (`AethonMod/`) conserva este comportamiento hasta que se pida
llevar allí el mismo arreglo.

## Cómo se compila

- **En el juego:** copia esta carpeta dentro de `ModSources` con su nombre
  exacto (o usa `ACTUALIZAR-PRUEBA.bat` / `actualizar-prueba.sh`) y pulsa
  *Develop Mods → AethonModPrueba → Build + Reload*.
- **En el entorno de trabajo de Linux:** `tools/build_prueba.sh`.

La versión está en `build.txt`. El nombre que se ve en la lista de mods es
«Aethon, el Grimorio Eterno — Prueba» y se cambia en la primera línea de los
dos archivos de `Localization/`.

Conviene tener activada sólo una de las dos versiones: traen el mismo
contenido, y con las dos activadas el jugador lo vería duplicado.
