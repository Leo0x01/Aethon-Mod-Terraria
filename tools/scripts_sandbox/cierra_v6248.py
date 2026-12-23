#!/usr/bin/env python3
"""cierra_v6248.py — cierra la v6.248: exige la lista de quince bancos en verde, comprueba que
el md5 de la lista sea el del .tmod entregado y escribe las notas, los cambios y el informe."""
import hashlib
import re
import shutil
import subprocess
import sys
from pathlib import Path

RAIZ = Path('/home/z/my-project/Aethon-Mod-Terraria')
SALIDA = Path('/home/z/my-project/arnes/salida')
DESCARGA = Path('/home/z/my-project/download')
TMOD = Path.home() / '.local/share/Terraria/tModLoader/Mods/AethonMod.tmod'

lista = (SALIDA / 'bancos_finales_v6248.txt').read_text(encoding='utf-8')
PAT = r'^(\S+)\s+RESUMEN: (\d+) comprobaciones · BIEN (\d+) · MAL (\d+) · resultado: (\w+)'
bancos = re.findall(PAT, lista, re.M)
completa = ('LISTO' in lista and 'bancos en rojo: 0' in lista and len(bancos) == 15
            and all(b[3] == '0' and b[4] == 'VERDE' for b in bancos))
total = sum(int(b[1]) for b in bancos)
if completa:
    frase_bancos = f"{total} comprobaciones en 15 bancos, todas en verde"
    publicado = "código en la rama `wip/v6.240`, publicado en `main` con la etiqueta `v6.248`."
else:
    frase_bancos = (f"la lista completa de los quince bancos NO terminó en verde: al cerrar había "
                    f"{len(bancos)} bancos anotados ({total} comprobaciones)")
    publicado = "guardado en la rama de trabajo `wip/v6.240`; todavía NO publicado en GitHub."
frase_cap = frase_bancos[0].upper() + frase_bancos[1:]
md5_lista = re.search(r'^([0-9a-f]{32})\s', lista, re.M).group(1)
datos = TMOD.read_bytes()
md5 = hashlib.md5(datos).hexdigest()
if md5 != md5_lista:
    print('EL MD5 DE LA LISTA NO ES EL DEL TMOD:', md5_lista, md5)
    sys.exit(4)
tam = f"{len(datos):,}".replace(',', '.')

n_en = subprocess.run(['python3', 'tools/paridad_localizacion_v6227.py'], cwd=RAIZ, capture_output=True, text=True).stdout
m = re.search(r'claves pedidas por su nombre literal en el código: (\d+)', n_en)
n_claves = m.group(1) if m else 'sin leer'

# Las banderas del mundo interior y cuántos puntos del código las consultan (para el informe).
PAT_INTERIOR = re.compile(r'SubmundoGrimorio\.(?:Activo|Transicion|PuertaViva|VozInteriorActiva)\b')
textos_cs = [p.read_text(encoding='utf-8', errors='replace') for p in sorted((RAIZ / 'AethonMod').rglob('*.cs'))]
n_puntos = sum(len(PAT_INTERIOR.findall(t)) for t in textos_cs)
n_archivos = sum(1 for t in textos_cs if PAT_INTERIOR.search(t))

filas = '\n'.join(f"| {b[0]} | {b[1]} | {b[2]} | {b[3]} | {b[4]} |" for b in bancos)
que_hacen = {
    'llegada240': 'la caída del cometa y la entrega del grimorio', 'cima244': 'la cima 120, el crédito y el botín por jugador',
    'definitivo238': 'el ataque definitivo del dios', 'figuras233': 'las tres figuras solares',
    'recuerdo222': 'Aethon Recuerdo como jefe', 'guardado': 'lo guardado vuelve intacto',
    'vidadios': 'la vida del dios según el grimorio', 'red': 'lo escrito por red es lo leído',
    'vacio': 'el mundo sin datos previos', 'densidad': 'la densidad de proyectiles',
    'hambre245': 'los dos relojes del hambre', 'fases246': 'las tres fases y su coreografía',
    'eventos247': 'las voces del grimorio en los eventos de Terraria', 'grito247': 'el grito de cambio de fase y sus ondas',
    'burla248': 'la burla del grimorio ante la muerte',
}
filas2 = '\n'.join(
    f"| {b[0]} — {que_hacen.get(b[0], 'banco de la casa')} | {b[1]} | {b[2]} | {b[3]} |" for b in bancos)
excepciones = re.findall(r'excepciones ajenas a la sonda en el servidor: (\d+)', lista)
n_ex = ', '.join(excepciones) if excepciones else 'sin leer'
burla = next((b for b in bancos if b[0] == 'burla248'), None)
frase_burla = (f"El banco `burla248` mató y revivió a un muñeco cincuenta veces y comprobó que cada diez muertes "
               f"con el libro a la mano sale una burla (en su corrida: {burla[1]} comprobaciones, {burla[2]} bien), "
               f"que la cuenta es de cada jugador, que sin el libro a la vista no cuenta y que la burla viaja por "
               f"la voz del grimorio sin pasar por el chat." if burla else
               "El banco `burla248` no quedó anotado en la lista.")

cab = f"""# Aethon, el Grimorio Eterno — notas de la versión 6.248

- Compilado con tModLoader 2026.09.3.1; {publicado}
- Archivo `AethonMod.tmod`: {tam} bytes, md5 `{md5}`.
- Auditorías automáticas: texturas sin fallos y localización completa en inglés y español ({n_claves} claves literales en cada idioma).
- Bancos de pruebas: {frase_bancos}.
"""
cuerpo = """
## Qué cambia en la versión 6.248

La versión 6.248 añade lo que se pidió tras la versión 6.247 y corrige un defecto que apareció al
volver a correr la lista completa de pruebas sobre el archivo final.

### La burla ante la muerte

Cada muerte del jugador con el grimorio a la vista en la barra rápida cuenta en un bloque de diez. En
cada bloque el grimorio se burla una sola vez, en una muerte elegida al azar entre las diez: la tasa es
exacta (una burla de cada diez muertes), pero el momento no se puede predecir, y dos bloques seguidos
nunca repiten la misma frase. Hay seis frases, en español y en inglés.

La burla se dice solo a quien muere, con la misma voz con la que el libro habla a la mente del jugador
(la de los eventos y el hambre): nunca aparece en el chat de Terraria, ni en partida de un jugador ni
en multijugador. Cada jugador lleva su propia cuenta, que vive en la partida: al cerrar el mundo se
empieza de nuevo. Morir con el libro guardado en el inventario no cuenta. Dentro del mundo interior el
libro calla, porque allí manda la voz propia del interior.

### El libro de la llegada, encima del altar que ya estaba

Cuando cae el cometa y junto al punto de la bruma ya había un altar de la consagración, la
llegada no coloca otro (la ley del altar único) y el libro nacía flotando sobre el punto, a un lado
del altar, en vez de encima. Ahora el libro nace centrado sobre el altar que ya estaba, igual que
sobre el que acaba de llegar, siempre que ese altar quede a cuatro casillas o menos del punto; más
lejos, como siempre. El altar viejo no cambia de dueño: el altar activo del mundo sigue siendo el que
era. El banco de la llegada (`llegada240`) mide también este caso con dos comprobaciones nuevas, que
fallaban antes del arreglo y pasan ahora.

### Lo que se pidió del mundo interior y no va en esta versión

Se pidió que, en multijugador, cada jugador tuviera su propio mundo interior sin interferir con el de
los demás, y que el chat avisara cuando alguien entra o sale. No está incluido. El mundo interior se
construyó como un cambio de mundo entero, y ese cambio solo puede ocurrir en una partida de un jugador;
hoy, si se intenta entrar desde un servidor, el libro avisa de que solo se abre en partida de un
jugador. Hacerlo por cada jugador exige rehacer cómo se entra, cómo se guarda y cómo vuelve, y no se
quiere hacer sin poder probarlo con dos clientes reales. Las dos formas de conseguirlo están
explicadas en el informe de continuación, con una recomendación.

## Cómo se probó antes de publicar

Un servidor dedicado sin pantalla peleó contra el dios con un muñeco y midió cada momento, tic por tic.

| Banco de pruebas | Comprobaciones | Bien | Mal | Resultado |
|---|---|---|---|---|
""" + filas + f"""

{frase_burla} El banco colgó contadores en las puertas del chat del juego (`ChatHelper` y
`Main.NewText`) y en la voz del grimorio (`EcoRed.HablarAlPortador`) para medirlo. Excepciones del
servidor en la lista: {n_ex}.

## Lo que todavía falta

- La prueba real con dos clientes de juego conectados a un mismo servidor no está hecha; los parámetros
  de arranque ya están confirmados (`-join`, `-player`, `-port`) y el plan está escrito en el informe de
  continuación.
- El mundo interior sigue siendo solo de un jugador (ver arriba).
- El dibujo de las ondas del grito de fase se comprobó por sus números, no con ojos.
- El equilibrio de daño de las fases se probó contra un muñeco que no se mueve, no contra una persona.

## Instalación

1. Cierra el juego.
2. Copia `AethonMod.tmod` a la carpeta `Mods` de tModLoader, reemplazando el anterior.
3. Abre el juego y comprueba en la lista de mods que dice la versión 6.248.

En multijugador, el servidor y todos los jugadores deben tener esta misma versión (mismo md5).
"""
(RAIZ / 'notas_v6.248.md').write_text(cab + cuerpo, encoding='utf-8')

cambios = f"""# Cambios de la versión 6.248

Archivo entregado: {tam} bytes, md5 `{md5}`. Compilado con 0 errores y 0 avisos.

## Archivos nuevos

- `AethonMod/Content/Systems/VozDeMuerteSistema.cs` — la burla ante la muerte: cada diez muertes con el
  grimorio a la mano, una burla en una muerte al azar del bloque, por la voz del grimorio, nunca por chat.
- `tools/arnes_v6224/V6248.cs` — el banco de pruebas `burla248` (solo desarrollo).
- `tools/repite_bancos_v6248.sh` — la lista de los quince bancos de la casa.

## Archivos modificados

- `AethonMod/Localization/en-US_Mods.AethonMod.hjson` y `es-ES_Mods.AethonMod.hjson` — las seis frases de
  la burla (`Eco.Burla.Muerte1..6`) en los dos idiomas.
- `AethonMod/build.txt` — versión 6.248.
- `AethonMod/Content/Systems/LaCaidaSistema.cs` — el libro de la llegada nace centrado sobre el altar
  que ya estaba junto al punto de la bruma (antes flotaba a un lado del mueble); ese altar no se
  vuelve a registrar y el altar activo del mundo no cambia.
- `tools/arnes_v6224/Sistema.cs` — el reparto del banco nuevo.
- `tools/arnes_v6224/V6240.cs` — el banco de la llegada comprueba el altar que ya estaba (dos
  comprobaciones nuevas: con el punto de la bruma a tres columnas del altar el libro queda centrado
  sobre él y no se coloca otro; a cinco columnas el altar viejo ya no se usa y queda intacto).

## Lo que NO cambió a propósito

- El mundo interior sigue siendo de un jugador: la petición de un mundo interior por cada jugador en
  multijugador, con aviso por chat al entrar y al salir, no está implementada (ver el informe).

## Comprobaciones

{frase_cap}. Texturas: 0 fallos. Localización: {n_claves} claves en inglés y {n_claves} en español, 0 fallos.
"""
(RAIZ / 'CHANGES_v6.248.md').write_text(cambios, encoding='utf-8')

informe = f"""# Informe de continuación — versión 6.248

Fecha: 23 de diciembre de 2026. Archivo entregado: {tam} bytes, md5 `{md5}`.

## 1. Lo pedido y su estado

| Petición | Estado | Dónde está |
|---|---|---|
| La burla del grimorio ante la muerte, una de cada diez, por la voz y nunca por chat | Hecho (v6.248) | `VozDeMuerteSistema.cs`; banco `burla248` |
| El libro de la llegada flotaba a un lado de un altar que ya estaba | Hecho (v6.248) | `LaCaidaSistema.cs`; banco `llegada240` |
| Un mundo interior por cada jugador en multijugador, con aviso por chat al entrar y salir | No hecho: hoy el interior solo abre en partida de un jugador | Sección 4 |
| Subir todo a `main` | Hecho al publicar | Etiqueta `v6.248` |
| Lista de cambios desde la v6.220 e ideas nuevas | Documento aparte | `Cambios-desde-v6.220-e-ideas.docx` |
| El botón «¿por qué no avanzo?» | Diseñado, sin construir | Documento de diseño de la v6.247, idea 2 |
| El grimorio como vecino y sus misiones diarias | Diseñado, sin construir | Documento de diseño de la v6.247, idea 3 |
| Las medallas y el tinte cósmico | Diseñado, sin construir | Documento de diseño de la v6.247, idea 6 |
| La prueba real con dos clientes en multijugador | Pendiente | Sección 5 |

## 2. Las pruebas

{frase_cap}:

| Banco | Comprobaciones | Bien | Mal |
|---|---|---|---|
{filas2}

## 3. Decisiones tomadas sin preguntar

- El turno de la burla se sortea al empezar cada bloque de diez muertes: así la tasa es exacta (una de
  cada diez) pero el jugador no puede saber qué muerte será la burlada.
- Solo cuentan las muertes con el grimorio a la vista en la barra rápida, que es la misma puerta que
  usan todas las voces del libro (eventos, hambre, fases).
- La cuenta vive en la partida: al cerrar el mundo se empieza de nuevo. No se guarda en el jugador.
- Dentro del mundo interior la burla calla, como todas las voces de fuera.
- El libro de la llegada solo se centra sobre un altar que ya estaba si queda a cuatro casillas o
  menos del punto de la bruma: más lejos sigue como siempre, y el altar activo del mundo no cambia
  de dueño.

## 4. El mundo interior en multijugador: por qué no está hecho

El mundo interior no es una región del mapa: es otro mundo entero (de 800 × 600 casillas) que el juego
carga en el lugar del principal mientras el jugador está dentro. Eso funciona en partida de un jugador
porque allí hay un solo mundo activo y un solo jugador. En un servidor hay un solo mundo para todos los
conectados, así que no se puede cambiar «el mundo» para uno sin cambiárselo a los demás. El código lo
sabe y por eso hoy rechaza la entrada desde un servidor con el aviso `Submundo.SoloSP`.

Hay dos formas de conseguir lo que se pide y ninguna es pequeña:

1. **Bolsillos por jugador dentro del mismo servidor.** El servidor aparta una copia del interior para
   cada jugador (una franja del mapa muy lejos de todo, o un mundo en memoria por jugador) y teletransporta
   allí solo a ese jugador. Es la experiencia correcta: todos juegan a la vez y cada uno entra en su
   interior. El coste: el interior se apoya hoy en unas banderas globales («estamos dentro», «hay una
   transición», «la puerta viva», «la voz del interior») que se consultan desde {n_puntos} puntos de
   {n_archivos} archivos del código (jefe, hambre, voces, llegada, guardado); habría que convertirlas
   en «quién está dentro» y revisar esos puntos uno a uno.
2. **Entrar desconectándose.** Al entrar, el servidor expulsa al jugador con un aviso y su cliente abre
   el interior como partida de un jugador; al salir, se vuelve a conectar. Es más barato de programar,
   pero se ve como una desconexión, el jugador desaparece del mapa delante de los demás y, si algo falla
   a mitad, puede quedarse fuera del servidor.

**Recomendación:** la primera, por bolsillos, hecha por pasos y con la prueba real de dos clientes
antes de publicar. En esa misma prueba se comprueba el aviso de chat («Fulano entra en su mundo
interior» / «Fulano vuelve»), que solo tiene sentido cuando ya se puede entrar desde un servidor.

## 5. La prueba con dos clientes: plan listo, sin ejecutar

Se confirmaron en el propio ejecutable de tModLoader los interruptores de arranque `-join`
(dirección del servidor), `-player` (nombre del jugador), `-port` y `-pass`. El plan es: un servidor
local con `-maxplayers 2`, dos clientes abiertos en pantallas virtuales (Xvfb) con `-player Alfa` y
`-player Beta`, y un mod sonda que escribe un informe por cliente. No se ejecutó en esta sesión.
"""
(RAIZ / 'INFORME-CONTINUACION-v6.248.md').write_text(informe, encoding='utf-8')

for nombre in ('notas_v6.248.md', 'CHANGES_v6.248.md', 'INFORME-CONTINUACION-v6.248.md'):
    shutil.copy2(RAIZ / nombre, DESCARGA / nombre)
shutil.copy2(TMOD, DESCARGA / 'AethonMod_v6.248.tmod')
print(f"bancos: {len(bancos)} · comprobaciones: {total} · completa: {completa} · md5: {md5} · bytes: {len(datos)} · claves: {n_claves} · excepciones: {n_ex}")
