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
