#!/usr/bin/env python3
"""cierra_v6247.py — cierra la v6.247: exige la lista de catorce bancos en verde, comprueba que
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

lista = (SALIDA / 'bancos_finales_v6247.txt').read_text(encoding='utf-8')
PAT = r'^(\S+)\s+RESUMEN: (\d+) comprobaciones · BIEN (\d+) · MAL (\d+) · resultado: (\w+)'
bancos = re.findall(PAT, lista, re.M)
completa = ('LISTO' in lista and 'bancos en rojo: 0' in lista and len(bancos) == 14
            and all(b[3] == '0' and b[4] == 'VERDE' for b in bancos))
total = sum(int(b[1]) for b in bancos)
if completa:
    frase_bancos = f"{total} comprobaciones en 14 bancos, todas en verde"
    publicado = "código en la rama `wip/v6.240`, publicado en `main` con la etiqueta `v6.247`."
else:
    frase_bancos = (f"la lista completa de los catorce bancos NO terminó en verde: al cerrar había "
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


def claves(ruta):
    return len(re.findall(r'^\t\t[A-Za-z0-9_]+:', Path(ruta).read_text(encoding='utf-8'), re.M))


n_en = subprocess.run(['python3', 'tools/paridad_localizacion_v6227.py'], cwd=RAIZ, capture_output=True, text=True).stdout
m = re.search(r'(\d+) claves', n_en)
n_claves = m.group(1) if m else 'sin leer'

filas = '\n'.join(f"| {b[0]} | {b[1]} | {b[2]} | {b[3]} | {b[4]} |" for b in bancos)
que_hacen = {
    'llegada240': 'la llegada del dios al mundo', 'cima244': 'la cima 120, el crédito y el botín por jugador',
    'definitivo238': 'el ataque definitivo del dios', 'figuras233': 'las tres figuras solares',
    'recuerdo222': 'Aethon Recuerdo como jefe', 'guardado': 'lo guardado vuelve intacto',
    'vidadios': 'la vida del dios según el grimorio', 'red': 'lo escrito por red es lo leído',
    'vacio': 'el mundo sin datos previos', 'densidad': 'la densidad de proyectiles',
    'hambre245': 'los dos relojes del hambre', 'fases246': 'las tres fases y su coreografía',
    'eventos247': 'las voces del grimorio en los eventos de Terraria', 'grito247': 'el grito de cambio de fase y sus ondas',
}
filas2 = '\n'.join(
    f"| {b[0]} — {que_hacen.get(b[0], 'banco de la casa')} | {b[1]} | {b[2]} | {b[3]} |" for b in bancos)
excepciones = re.findall(r'excepciones ajenas a la sonda en el servidor: (\d+)', lista)
n_ex = ', '.join(excepciones) if excepciones else 'sin leer'

cab = f"""# Aethon, el Grimorio Eterno — notas de la versión 6.247

- Compilado con tModLoader 2026.09.3.1; {publicado}
- Archivo `AethonMod.tmod`: {tam} bytes, md5 `{md5}`.
- Auditorías automáticas: texturas sin fallos y localización completa en inglés y español ({n_claves} claves literales en cada idioma).
- Bancos de pruebas: {frase_bancos}.
"""
cuerpo = """
## Qué cambia en la versión 6.247

Esta versión atiende dos de las ideas revisadas tras el informe de la versión 6.245: el grimorio habla
en los eventos propios de Terraria, y el dios Aethon Sellado anuncia cada fase con un grito cuyas ondas
recorren todo el mapa. Las otras ideas (el botón «¿por qué no avanzo?», el grimorio como vecino con sus
misiones, las medallas y el tinte cósmico) quedaron diseñadas en el documento de diseño que acompaña a
esta versión; las tres que el proyecto descartó (modo ascenso, hambre como decisión, iconos de estado)
no se tocaron.

### El grimorio y los eventos de Terraria

Cuando empieza un evento de Terraria y el jugador lleva el grimorio a la vista en la barra rápida, el
libro dice una frase corta, una sola vez por evento aunque el evento dure toda la noche. Hay frases
para la luna de sangre, el eclipse, la luna de calabaza, la luna gélida, la lluvia de slime, la lluvia
ordinaria (solo una de cada tres lluvias, para no ser pesado), las cuatro invasiones (gobelinos, legión
de escarcha, piratas y marcianos) y los pilares del Apocalipsis Lunar: veintiocho frases en español y en
inglés, con dos o tres variantes por evento. Si dos eventos empiezan a la vez, las frases salen
espaciadas un segundo. El libro respeta las reglas del propio juego: el eclipse solo existe de día y
las lunas solo de noche. Dentro del mundo interior no habla, porque allí manda su propia voz.

### El grito de cambio de fase

Cada fase del dios Aethon Sellado se anuncia ahora con un grito que lanza ondas expansivas desde el
cuerpo del dios hasta los bordes del mapa. La fase 1 lanza dos ondas doradas, la fase 2 tres violetas y
la fase 3 cuatro carmesíes, cada vez más anchas y más rápidas; cada onda que alcanza al jugador sacude
la pantalla, la ilumina y cierra un poco la viñeta. En el mundo más grande las ondas tardan como máximo
doce segundos en cubrir el mapa. El grito suena una sola vez por fase, también para los jugadores que
se conectan a mitad de pelea, y en el servidor dedicado (sin pantalla) no hace nada de dibujo.

## Cómo se probó antes de publicar

Un servidor dedicado sin pantalla peleó contra el dios con un muñeco y midió cada momento, tic por tic.

| Banco de pruebas | Comprobaciones | Bien | Mal | Resultado |
|---|---|---|---|---|
""" + filas + f"""

El banco `eventos247` encendió los doce eventos del juego uno a uno y comprobó que cada uno se detecta
y se dice una sola vez, que no se repite mientras dura, que dos a la vez se dicen espaciados, que sin el
libro a la vista no se habla y que las veintiocho frases tienen texto. El banco `grito247` comprobó que
el grito nace con el dios, que se repite al pasar a la fase 2 y a la fase 3 y solo una vez por fase, y
que las ondas cubren el mapa pequeño y el grande. Excepciones del servidor en la lista: {n_ex}.

## Lo que todavía falta

- La prueba real con dos clientes de juego conectados a un mismo servidor no está hecha. Los
  parámetros de arranque ya están confirmados (`-join`, `-player`, `-port`) y el plan está escrito en
  el informe de continuación; falta ejecutarla. Es también la única forma de ver dibujadas las ondas.
- El dibujo de las ondas se comprobó por sus números (posición, radio y arco visible), no con ojos.
- El equilibrio de daño de las fases se probó contra un muñeco que no se mueve, no contra una persona.

## Instalación

1. Cierra el juego.
2. Copia `AethonMod.tmod` a la carpeta `Mods` de tModLoader, reemplazando el anterior.
3. Abre el juego y comprueba en la lista de mods que dice la versión 6.247.

En multijugador, el servidor y todos los jugadores deben tener esta misma versión (mismo md5).
"""
(RAIZ / 'notas_v6.247.md').write_text(cab + cuerpo, encoding='utf-8')

cambios = f"""# Cambios de la versión 6.247

Archivo entregado: {tam} bytes, md5 `{md5}`. Compilado con 0 errores y 0 avisos.

## Archivos nuevos

- `AethonMod/Content/Systems/VocesDeEventoSistema.cs` — el sistema que detecta el arranque de cada
  evento de Terraria y hace hablar al grimorio (una frase por evento, espaciadas un segundo).
- `AethonMod/Content/VFX/GritoDeFase.cs` — el grito de cambio de fase: ondas expansivas que recorren
  todo el mapa, con relámpagos, polvo dorado, sacudida y viñeta.
- `tools/arnes_v6224/V6247.cs` — los bancos de pruebas `eventos247` y `grito247` (solo desarrollo).
- `tools/repite_bancos_v6247.sh` — la lista de los catorce bancos de la casa.

## Archivos modificados

- `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs` — el motor del dios: el grito se dispara al
  entrar en cada fase y también cuando un jugador recibe por red una fase ya avanzada.
- `AethonMod/Content/NPCs/AethonSellado.cs` — el dios pide el primer grito al nacer.
- `AethonMod/Localization/en-US_Mods.AethonMod.hjson` y `es-ES_Mods.AethonMod.hjson` — las veintiocho
  frases de evento en los dos idiomas.
- `AethonMod/build.txt` — versión 6.247.
- `tools/arnes_v6224/Sistema.cs` — el reparto de los dos bancos nuevos.

## Comprobaciones

{frase_cap}. Texturas: 0 fallos. Localización: {n_claves} claves en inglés y {n_claves} en español, 0 fallos.
"""
(RAIZ / 'CHANGES_v6.247.md').write_text(cambios, encoding='utf-8')

informe = f"""# Informe de continuación — versión 6.247

Fecha: 22 de diciembre de 2026. Archivo entregado: {tam} bytes, md5 `{md5}`.

## 1. Lo pedido y su estado

| Petición | Estado | Dónde está |
|---|---|---|
| El grimorio habla en los eventos de Terraria, una vez por evento | Hecho (v6.247) | `VocesDeEventoSistema.cs`; banco `eventos247` |
| El grito de cambio de fase con ondas por todo el mapa | Hecho (v6.247) | `GritoDeFase.cs`; banco `grito247` |
| El botón «¿por qué no avanzo?» | Diseñado | Documento de diseño, idea 2 |
| El grimorio como vecino y sus misiones diarias | Diseñado | Documento de diseño, idea 3 |
| Las medallas y el tinte cósmico | Diseñado | Documento de diseño, idea 6 |
| Modo ascenso, hambre como decisión, iconos de estado | Descartados por el proyecto | Documento de diseño |
| La prueba real con dos clientes en multijugador | Pendiente | Sección 4 |

## 2. Las pruebas

{frase_cap}:

| Banco | Comprobaciones | Bien | Mal |
|---|---|---|---|
{filas2}

## 3. Decisiones tomadas sin preguntar

- La lluvia ordinaria solo habla una de cada tres veces: es el evento más frecuente del juego.
- Las frases se espacian un segundo para que dos eventos a la vez no se encimen.
- En el mundo interior no habla el sistema de eventos: allí manda la voz propia del grimorio.

## 4. La prueba con dos clientes: plan listo, sin ejecutar

Se confirmaron en el propio ejecutable de tModLoader los interruptores de arranque `-join`
(dirección del servidor), `-player` (nombre del jugador), `-port` y `-pass`. El plan es: un servidor
local con `-maxplayers 2`, dos clientes abiertos en pantallas virtuales (Xvfb) con `-player Alfa` y
`-player Beta`, y un mod sonda que escribe un informe por cliente. No se ejecutó en esta sesión.

## 5. Ideas nuevas tras revisar el proyecto

1. El bloque de voz en inglés (`Eco` en `en-US_Mods.AethonMod.hjson`) sigue en español en 59 de sus 79
   claves: un jugador con el juego en inglés lee frases en español.
2. El objeto `FragmentoDeResonancia` existe en el código pero no suelta ningún enemigo ni cofre.
3. El grimorio no tiene una tecla propia para abrirse ni una opción para ocultar sus avisos.
4. Hay texturas en la carpeta del mod que ningún código dibuja.
5. El grimorio no comenta la muerte del jugador ni lleva la cuenta de las veces que ha revivido.
6. El mundo interior solo funciona en un jugador: en multijugador cada jugador debería poder entrar.
"""
(RAIZ / 'INFORME-CONTINUACION-v6.247.md').write_text(informe, encoding='utf-8')

for nombre in ('notas_v6.247.md', 'CHANGES_v6.247.md', 'INFORME-CONTINUACION-v6.247.md'):
    shutil.copy2(RAIZ / nombre, DESCARGA / nombre)
shutil.copy2(TMOD, DESCARGA / 'AethonMod_v6.247.tmod')
print(f"bancos: {len(bancos)} · comprobaciones: {total} · completa: {completa} · md5: {md5} · bytes: {len(datos)} · claves: {n_claves} · excepciones: {n_ex}")
