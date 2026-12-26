# 🛠️ Cómo instalar, compilar y ACTUALIZAR "Aethon, la Luz Primordial"

Este documento explica cómo recibir las versiones del mod de forma fiable y
cómo compilarlo en un `.tmod` jugable en tModLoader 2026.09.3.1 (.NET 8).

> **versión actual: 6.135** (tag y release publicados). El mod vive en la
> subcarpeta `AethonMod/` del repo — 297 `.cs`, ~106.500 líneas, sin dependencias.

---

## ⚠️ LA REGLA DE ORO (léela una vez, ahórrate mundos corruptos)

En tModLoader **el nombre del mod es el nombre de la carpeta que contiene
`build.txt`** (no hay campo `name` en build.txt). Este mod se llama
**`AethonMod`** y tus personajes/mundos guardan sus datos con ese nombre:

- Si compilas el mod desde una carpeta llamada de otra forma, se convierte en
  un mod **distinto** y tus `.plr`/`.twld` aparecerán como corruptos o sin el
  mod instalado. Desde la v6.50.13 el mod **lo detecta al cargar** y te
  muestra cómo arreglarlo (fallar con instrucciones > guardar datos huérfanos).
- La carpeta del mod debe ser una carpeta **directa** de `ModSources`
  (tModLoader no escanea subcarpetas anidadas).

**Desde la v6.50.14 el repo tiene el mod dentro de la subcarpeta `AethonMod/`**
(más fácil de identificar: esa carpeta ES el mod; todo lo demás del repo son
docs y material de desarrollo que no se empaqueta). La carpeta que va a
`ModSources` es **esa subcarpeta**, no la raíz del repo.

Rutas habituales:

| | Ruta |
|---|---|
| ModSources | `Documentos\My Games\Terraria\tModLoader\ModSources` |
| Mods (.tmod) | `Documentos\My Games\Terraria\tModLoader\Mods` |

---

## 🚀 VÍA 1 — Descargar el `.tmod` oficial (sin git, 1 minuto)

1. Abre <https://github.com/Leo0x01/Aethon-Mod-Terraria/releases>.
2. En la última versión, descarga **`AethonMod.tmod`**.
3. Cópialo a la carpeta **Mods** (tabla de arriba), reemplazando cualquier
   `AethonMod.tmod` viejo.
4. tModLoader → **Mods** → activa *Aethon, la Luz Primordial*.
5. **Verifica en la lista de mods que la versión sea la del release**
   (la 6.58.0 a día de hoy).

El `.tmod` ya lleva dentro el nombre `AethonMod` y la versión correcta:
es la vía sin riesgo de identidad.

---

## 🚀 VÍA 2 — Fuente en ModSources (git, ideal para siempre-a-la-última)

```bash
# UNA SOLA VEZ (clona el repo donde quieras, p. ej. en Documentos):
cd "Documentos"
git clone https://github.com/Leo0x01/Aethon-Mod-Terraria.git
cd Aethon-Mod-Terraria

# INSTALAR LA FUENTE Y ACTUALIZAR SIEMPRE CON EL SCRIPT:
ACTUALIZAR-FUENTE.bat        # Windows
./actualizar-fuente.sh       # Linux / macOS
```

El script hace todo: `git pull` + copia espejo de la subcarpeta
**`AethonMod/`** del repo → `ModSources\AethonMod`. Después, en el juego:
**Mods → Develop Mods → AethonMod → Build + Reload**. El número de versión
del menú de Mods debe subir (`6.50.14`, `6.50.15`, …).

> **A mano** (si prefieres): copia la subcarpeta `AethonMod` del repo DENTRO
> de `ModSources` con ese nombre exacto, de forma que quede
> `ModSources\AethonMod\build.txt`. Para actualizar: `git pull` en el clon y
> vuelve a copiar. No metas el repo entero en ModSources (la raíz del repo no
> tiene `build.txt` y tModLoader no escanea niveles anidados).

> **¿Por qué cambió otra vez?** La v6.50.13 aplanó el repo (el mod en la
> raíz) para que un clon directo cupiera en ModSources. La contrapartida:
> la raíz del repo se confundía con la carpeta del mod y mezclaba docs con
> fuentes. La v6.50.14 vuelve a la estructura clásica y clara — **el mod es
> la subcarpeta `AethonMod`** — y el script de actualización automatiza el
> paso de copia para que "actualizar" siga siendo un solo comando.

### Si no quieres git nunca más

Descarga el `.tmod` de la VÍA 1 (recomendado) o el ZIP del release
("Source code"): descomprímelo y copia **la subcarpeta `AethonMod`** dentro
de `ModSources` (no la carpeta del repo entera), y Build & Reload.

---

## 🧪 La versión de prueba — la carpeta `AethonModPrueba/`

Desde la v6.251 el repo trae **dos mods independientes, cada uno en su propia
carpeta**. No son dos copias ni una se genera a partir de la otra: cada carpeta
es un mod completo y distinto, con su nombre interno, su número de versión y
sus archivos propios.

| Carpeta | Qué es | Nombre interno | Versión | Nombre en el juego |
|---|---|---|---|---|
| `AethonMod/` | **La versión real**: la que se desarrolla y se publica como release | `AethonMod` | `6.253` | Aethon, el Grimorio Eterno |
| `AethonModPrueba/` | **La versión de prueba**: una prueba para UN jugador real | `AethonModPrueba` | `0.6.255` | Aethon, el Grimorio Eterno — Prueba |

Las reglas de las dos carpetas:

- **Una no toca a la otra.** Lo que se cambie en `AethonModPrueba/` no modifica
  ningún archivo de `AethonMod/`, ni al revés. No comparten archivos, y ningún
  guion copia de una carpeta a la otra. Lo que se aprenda con la prueba se
  pasa a la versión real a mano, archivo por archivo, cuando se decida.
- **Son dos mods distintos para tModLoader.** Cada uno guarda los datos de sus
  personajes y de sus mundos con su propio nombre (`AethonMod` y
  `AethonModPrueba`): un mundo jugado con la versión real no depende del de
  prueba, ni al revés.
- **Nunca se renombra.** El archivo compilado de la prueba es
  `AethonModPrueba.tmod` y su carpeta de fuentes, `AethonModPrueba`. Renombrar
  cualquiera de los dos como `AethonMod` haría pasar la prueba por la versión
  real; el mod lo detecta al cargar y explica cómo arreglarlo.
- **Sólo una activada.** En el menú Mods, activa «Aethon, el Grimorio Eterno»
  o «Aethon, el Grimorio Eterno — Prueba», no las dos a la vez: traen el mismo
  contenido con nombres internos distintos, y con las dos activadas el jugador
  lo vería duplicado.

### Qué tiene y qué no tiene la prueba

- **Sin regalos de entrada.** Al entrar al mundo, el jugador no recibe el kit
  de pruebas de la versión real (el cofre del arsenal con sus bolsas, las
  armas, las esencias). El grimorio llega como en el juego normal.
- **Sólo dos recetas** en todo el mod: el **muñeco negro** y el **altar de
  ofrendas**. Las demás se desactivan al cargar el mod, en
  `Content/Systems/SinRecetasDePrueba.cs`. El **Libro Consagrado** no sale de
  una receta: se consagra en el altar.
- **Todo lo demás** es el de la versión real del momento en que se separaron
  las dos carpetas (la 6.251).

### Cómo instalarla

- **Con el `.tmod`:** en
  <https://github.com/Leo0x01/Aethon-Mod-Terraria/releases>, abre la
  publicación **«AethonModPrueba — versión de prueba»** (está marcada como
  *pre-release*, para que la versión real siga siendo la «última»), baja
  `AethonModPrueba.tmod` y cópialo a la carpeta Mods sin renombrarlo.
- **Con la fuente (git):** igual que la VÍA 2, pero con su propio script, que
  sólo lee la carpeta `AethonModPrueba` y sólo escribe en
  `ModSources\AethonModPrueba`:

  ```bash
  ACTUALIZAR-PRUEBA.bat        # Windows
  ./actualizar-prueba.sh       # Linux / macOS
  ```

  Después, en el juego: **Mods → Develop Mods → AethonModPrueba → Build +
  Reload**.

Para saber cuál de las dos está cargada, mira la lista de Mods: la de prueba
lleva «— Prueba» al final del nombre («— Playtest» en inglés) y su versión
empieza por `0.6`.

---

## 📦 Requisitos para compilar

1. **.NET SDK 8.0** — <https://dotnet.microsoft.com/download/dotnet/8.0>
   (lo usa tModLoader internamente al compilar mods).
2. **tModLoader** 2026.09.3.1 (rama 1.4-stable, Steam o manual).
3. **Git** (solo para la VÍA 2).

---

## 🔨 Compilación

### Vía oficial (la que usa el juego)

1. tModLoader → **Mods → Develop Mods**.
2. Selecciona **AethonMod** (la carpeta `ModSources\AethonMod` que dejó el
   script — o tu copia manual).
3. **Build + Reload**. El `.tmod` resultante cae en la carpeta **Mods** y se
   activa solo.

> El `.csproj` incluido NO participa en el build del mod (tML compila con
> Roslyn y empaqueta según `build.txt`); existe solo para IntelliSense.

### Vía IDE (opcional, para desarrollar)

Abre `AethonMod/AethonMod.csproj` en Rider/VS/VS Code: el `Import` de
`tModLoader.targets` se resuelve solo cuando el proyecto vive dentro de
ModSources (`..\tModLoader.targets` apunta a ModSources).

### Vía línea de comandos (CI/automatización)

```bash
# Con el tModLoader instalado (ruta de ejemplo de Steam en Windows):
"C:\...\tModLoader\tModLoader.bat" -build "Documentos\My Games\Terraria\tModLoader\ModSources\AethonMod"

# También funciona directamente sobre la subcarpeta del clon (sin pasar por ModSources):
"C:\...\tModLoader\tModLoader.bat" -build "Aethon-Mod-Terraria\AethonMod"
```

`tModLoader -build <carpeta>` compila, empaqueta y sale sin abrir ventana
(es la vía con la que se genera el `AethonMod.tmod` de los releases). El
nombre del mod lo pone la carpeta que le pases: pásale la subcarpeta
`AethonMod`.

---

## 🏭 Pipeline de verificación de la casa (DESARROLLO — cómo se genera cada release)

La cadena OBLIGATORIA antes de publicar cualquier versión (ver STABLE-SNAPSHOT.md
y el worklog del entorno de desarrollo):

1. **verify.csproj** — compilar los 297 `.cs` contra las 9 referencias del tML
   real (`/home/z/.verify/verify.csproj`): tModLoader.dll, FNA, ReLogic,
   TerrariaHooks, Steamworks.NET, log4net, CsvHelper, MP3Sharp, NVorbis.
   Gate: **0 errores / 0 warnings**.
2. **`-build` REAL** — `tModLoader -build <subcarpeta AethonMod>` headless
   (compila y empaqueta sin abrir ventana; el entorno de desarrollo usa
   `/tmp/tml` con el tML 2026.09.3.1 y `/tmp/sdk` con el dotnet SDK 8.0.404
   — si el sandbox se resetea, re-descargar ambos y regenerar verify.csproj).
3. **Auditoría del `.tmod`** — parsear la tabla de entradas byte a byte
   (7-bit lengths desde el offset 317): contar entradas, tamaño, y que la
   versión del `build.txt` viajó bien.
4. **Inspección de la DLL** — extraer el ensamblado del `.tmod` (magic MZ) y
   verificar que las firmas nuevas de la versión están presentes (y las
   muertas, ausentes).
5. **hjson** — v6.56.4: **MONOLINGÜE**. es-ES es LA FUENTE ÚNICA (se edita
    solo él); es-MX es un ESPEJO GENERADO (`python3 tools/sync_es_mx_v6564.py`
    tras CADA edición del es-ES — el juego en «Español (Latinoamérica)» lee el
    es-MX; el paquete en-US NO EXISTE desde la v6.56.4, por la letra del
    usuario: «solo deja español es_es». Verificación del paquete: es-ES ==
    es-MX con cuerpos IDÉNTICOS y en-US AUSENTE (lo comprueba
    `tools/audit_v6564_tmod.py`).
6. **Servidor headless** — arrancar el server dedicado con el mod: debe cargar
   SIN excepciones (Sandboxing → Adding → Configuring → Finalizing → menú de
   mundos).
7. **Entrega** — commit con mensaje detallado + **tag** `vX.YY.ZZ` + **push**
   + **GitHub Release** con el `AethonMod.tmod` adjunto (verificar que la
   descarga desde el CDN es byte-idéntica) + entrada en el worklog + actualizar
   README/STABLE-SNAPSHOT/CHANGES (script `update-changes.sh`).

> Los `.md`, `.py`, `tools/`, `research/` y `_masters/` están en
> `buildIgnore` — NUNCA entran al `.tmod`. Actualizar docs NO requiere bump de
> versión del mod.

---

## 🧪 Testeo en juego

1. Compila/instala (arriba) y activa el mod.
2. Entra a un mundo (un jugador): recibes **LAS 18 BOLSAS** de categorías
   (más 99 Training Dummies) — el kit de pruebas completo.
3. Clic derecho sobre una bolsa: despliega su familia completa con semántica
   de garantía (solo lo que falte; reabrirla repone).
4. Mata enemigos con el Grimorio en la barra rápida → gana XP y nivel.
5. **F8** = panel de diagnóstico VFX del probador (fps, presupuesto, lotes).
6. **La Carnada del Grimorio** (bolsa del Probador): clic derecho cicla el
   número de oleadas (1..10, 11 = El Juicio), clic izquierdo provoca LA FURIA
   al instante para probar las oleadas.
7. Sube el grimorio a nivel 25+ y NO mates nada durante ~5 minutos para ver
   el hambre natural y la furia automática.

---

## 🐛 Solución de problemas

| Síntoma | Causa y solución |
|---------|------------------|
| "Personaje/mundo corrupto" al cargar | Estás corriendo una build vieja con bugs ya reparados, o el mod se compiló desde una carpeta con otro nombre. Actualiza por VÍA 1 (`.tmod` del release) y comprueba la versión en el menú Mods. |
| El mod se llama distinto en la lista | La carpeta de fuentes no se llama `AethonMod`. El guardián de identidad te dirá cómo arreglarlo: la subcarpeta `AethonMod` del repo debe quedar como `ModSources\AethonMod`. |
| El número de versión no sube | Tu carpeta `ModSources\AethonMod` es una copia suelta: no hay nada que actualizar. Haz `git pull` en el clon y ejecuta `ACTUALIZAR-FUENTE.bat` (o re-copia la subcarpeta), o pasa a la VÍA 1. |
| El mod no aparece en Develop Mods | `build.txt` debe quedar en `ModSources\AethonMod\build.txt`: copiaste la carpeta del REPO en vez de la SUBCARPETA `AethonMod`, o la anidaste demasiado. Usa el script de actualización. |
| Build falla con errores CS | Falta el .NET 8 SDK, o hay archivos `.cs` ajenos dentro de la carpeta del mod (no metas carpetas raras dentro de `ModSources\AethonMod`). |
| Texturas moradas/faltantes | Mezcla de archivos de builds viejas: re-ejecuta el script de actualización (copia espejo) y recompila. |
| Error al cargar con mensaje de "carpeta debe llamarse AethonMod" | El guardián de identidad: la carpeta del mod debe llamarse EXACTAMENTE `AethonMod` (la subcarpeta del repo). Renombra/re-copia y Build & Reload. |
| No encuentro la versión de prueba | Es la carpeta `AethonModPrueba/` del repo: un mod aparte de `AethonMod/`, con su propio `build.txt` y su `LEEME.md`. Su `.tmod` está en la publicación «AethonModPrueba — versión de prueba» de la página de releases, marcada como *pre-release*. |
| Error al cargar con mensaje de "carpeta debe llamarse AethonModPrueba" | El guardián de identidad de la versión de prueba: su carpeta de fuentes debe llamarse EXACTAMENTE `AethonModPrueba` y su archivo compilado, `AethonModPrueba.tmod`. Usa `ACTUALIZAR-PRUEBA.bat` / `actualizar-prueba.sh`, o descarga el `.tmod` oficial sin renombrarlo. |
| **"El espacio de nombres y el nombre de la carpeta no coinciden"** (visto como «AethonMod v1.0») | La carpeta `ModSources\AethonMod` de tu equipo tiene una fuente que NO es la del repo (p. ej. una vieja v1.0 o una plantilla por defecto), y tModLoader rechaza compilarla/cargarla — al fallar, **desactiva los mods** y puede marcar la instalación como corrupta en Steam (se arregla con *Verificar archivos*). La cura: ejecuta `ACTUALIZAR-FUENTE.bat` (borra esa carpeta y copia la del repo) o bórrala a mano y vuelve a compilar. Y recuerda: **para jugar no hace falta compilar nada** — instala el `AethonMod.tmod` de la publicación y activa ese en la lista de mods. |

---

## 🔧 Notas de los shaders

- Los shaders viven en `AethonMod/Content/Effects/Shaders/`: cada `.fx` es la
  FUENTE y cada `.fxc` es la versión compilada que el juego carga (tModLoader
  registra el lector para `.fxc`; los `.fx` no se compilan solos).
- Si se modifica un `.fx`, hay que recompilarlo al perfil `fx_2_0` para
  regenerar el `.fxc` correspondiente antes de empaquetar el mod.
- Las texturas de ruido/glow de `Content/Effects/Textures/` se regeneran
  con los scripts de `tools/` (ruido procedural determinista; herramientas de
  desarrollo, fuera de la carpeta del mod).

---

## 📁 Estructura del repo (v6.50.30)

```
Aethon-Mod-Terraria/      <- raíz del repo (docs y herramientas FUERA del mod)
├── AethonMod/            <- EL MOD: esto es lo que se compila/empaqueta
│   ├── build.txt           # Metadatos: ¡AQUÍ vive la versión! (6.50.30)
│   ├── description.txt
│   ├── icon.png / icon_small.png
│   ├── AethonMod.cs        # Punto de entrada + guardián de identidad
│   ├── AethonMod.csproj    # Solo IDE
│   ├── Content/            # 296 .cs: Items, Weapons, NPCs, Projectiles, VFX, Systems…
│   └── Localization/       # es-MX (PRIMARIO) / en-US / es-ES espejo generado (~2300 líneas c/u)
├── AethonModPrueba/       <- LA VERSIÓN DE PRUEBA: otro mod, independiente de AethonMod
│   ├── build.txt           # Su propia versión (0.6.253)
│   ├── AethonModPrueba.cs  # Punto de entrada + guardián de identidad propios
│   ├── Content/            # El contenido de la versión real, sin regalos de entrada y con dos recetas
│   ├── Localization/       # Los mismos textos, con las claves Mods.AethonModPrueba.*
│   └── LEEME.md            # Qué es y qué tiene la versión de prueba
├── README.md / COMPILACION.md / CHANGES.md / CARACTERISTICAS.md /
│   DISEÑO_DEL_MOD.md / STABLE-SNAPSHOT.md        # Documentación del repo
├── ACTUALIZAR-FUENTE.bat / actualizar-fuente.sh  # repo -> ModSources/AethonMod (versión real)
├── ACTUALIZAR-PRUEBA.bat / actualizar-prueba.sh  # repo -> ModSources/AethonModPrueba (versión de prueba)
├── update-changes.sh       # CHANGES.md <- último commit
├── _masters/               # Sprites maestros (referencia, NO del mod)
└── tools/                  # Generadores de assets + mocks VLM (desarrollo)
```
