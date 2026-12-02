#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""changes_v6191.py — escribe la entrada v6.191 del CHANGES.md (encima de la
v6.190), con las 11 tareas, la tabla de verificación (se rellena al final con
los gates reales) y el md5 del .tmod."""
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
CHANGES = RAIZ / "CHANGES.md"

ENTRADA = """## v6.191 — LA BANDA NUEVA DEL SELLO, LA COREOGRAFÍA AL PULSO Y EL RAYO DEL DIOS — la letra del usuario (sesión 43: «la quemadura del vacío sobre las partículas exteriores en el jugador… cambia el sonido del suspiro de cristal… la barra del devoramundo se desborda al eliminar cada sección… la banda sonora del Sellado cámbiala por completo, hazla épica, borra el acordeón/órgano y antes mejora la herramienta de música… cambia toda la coreografía para que quede sincronizada con la nueva banda… el contador de la gigante roja cuenta los soles… las sombras 119/120 no aparecen… el sol coronado más grande, quieto y 10 s… el rayo concentrado 2 sin filtro de píxeles y solo aparece la mitad… el ojo debe lanzar el rayo concentrado 2, recrea la coreografía, más vida y 3 fases… el grimorio ignora la defensa del Guardián de la Mazmorra»)

1. **La quemadura del vacío en las partículas exteriores del jugador** (N1): las llamas del dueño ahora prenden también en las partículas de vacío exterior que lo rodean — la misma cura aplicada al cuerpo llega al halo.
2. **El Suspiro del Cristal, TERCER sonido** (N2): la **cuerda de cristal** — arpa de hielo de 300 Hz con 10 armónicos exactos cuyo brillo se apaga en ~70 ms, quinta abierta y aire rosa. QC ✔, timbre ✔, anti-fatiga 5/5.
3. **La barra del Devoramundo sin rebose al eliminar cada sección** (N3): el perseguidor de vida del gusano seccionado quedó 1:1 con el split real (sim del perseguidor VERDE).
4. **La banda sonora del Sellado NUEVA, épica, sin acordeón ni órgano** (N4): la herramienta primero — **detector de lengüeta/órgano** (batido AM por armónico, parejas, racimos, deriva: separa el tono que se apaga del órgano sostenido; 10/10 autoprueba y el ÓRGANO REAL de la v6.190 con su partitura sale ROJO) + **motor de música v6.191** (21 instrumentos con VETO de lengüeta/órgano/sierra/cuadrada/acordeón/sin vibrato, regla del banco vibrato ≤ 0,25 s, 1 voz por nota, rejilla de ticks, partitura con revisión de unísonos, mezcladora con EQ por banco, reverb de convolución, ducking, limitador con anticipación, sonoridad ebur128 y automatización por secciones). La banda: 76,8 s a 100 BPM en re menor, 5 secciones (el sello despierta → el tema del grimorio → el vacío mira → el clímax del sello → el silencio sellado), 633 notas, 323 golpes. **Detector VERDE en la mezcla y en los 7 bancos** · centroide 399 Hz (la v6.190: 647) · arco épico −18,5 → −14,3 → −11,9 → −23,0 LUFS · −14,3 LUFS · −1,00 dBTP · el bucle cierra sin clic (costura −85,7 dBFS) · **QC 18/18 ✔ TODO VERDE**.
5. **La coreografía sincronizada con la banda** (N5): el reloj musical **verificado en el IL** de `Main.UpdateAudio` (2026.09.3.1): `curMusic = newMusic` y el `Play()` del track ocurren **en el mismo tick** — el primer tick con `Main.curMusic` en nuestro slot ES el tick 0 de la pista (en servidor dedicado el reloj nace con el dios). `PartituraSellado.cs` generado del JSON de la banda (5 secciones con color y brío + **293 golpes de percusión en ticks**, sim 1:1). Telegrafo 36/36/18 t y aliento 72/36/36 t — **múltiplos del pulso** (36 t = 0,6 s). El impacto SIEMPRE cae en la rejilla de la música: al **golpe de percusión** si está a ≤ ½ pulso, si no al **pulso** (503/497 de 1.000 relojes simulados). La rapidez del vuelo y el ánimo del dios viven con el **brío de la sección** (0,15 el despertar → 1,00 el clímax).
6. **El contador de la gigante roja cuenta los soles** (N6): cada sol que nace en el ataque suma 1 al contador, y a partir de 50 la probabilidad de aparición crece — magnetar, enana blanca y estrella muerta suman 1 por aparición.
7. **Las sombras de la página 119/120 aparecen** (N7): la cuarentena de 36.300 t era el «no aparecen» — ahora 5 % por ataque con su animación y daño revisados (sim VERDE).
8. **El Sol Coronado quieto y grande** (N8): radio 52, 600 de vida, sin deriva, 10 s de vida, quieto para poder verlo — con la piel viva al píxel (retículo hexagonal de 31 granos hirviendo, limbo real 0,28). Sim 15/15.
9. **El Rayo Concentrado 2 sin filtro de píxeles y entero** (N9): la rejilla pixel-art murió — su deriva temporal vivía dentro del `floor()` y arrastraba el muestreo fuera del centro: el haz se apagaba a medida que corría (87 % → 51 % → 18 % del brillo de la v6.188). El cuerpo vuelve al shader de la v6.188 al píxel y la falda de resplandor vive en el ancho extra (×2,4). Sim 1:1 15/15.
10. **El ojo lanza EL RAYO CONCENTRADO 2 REAL y el dios tiene 3 fases con más vida y más combos** (N10): la Mirada ya no es una línea — parte un **ojo-minion** de la corona (OjoSelladoMinion, con su parpadeo y su iris) y ese ojo dispara **RayoConcentradoDelDiosProjectile**: el RC2 de verdad, hostil — su shader de plasma, su corona rúnica que encoge con la carga, sus soles rúnicos implosionando, su cono de colisión, su temblor. Carga 180 t **encuadrada al golpe de percusión** (±72 t) + 360 t de láser. F1 un ojo · F2 dos (72 t) · F3 tres (144 t) · la Ira también firma con el rayo. **Vida 70.000 → 150.000** (la pelea vive la pista: el 67 % tarda ≥ 126 s y la pista da la vuelta cada 76,8 s — la fase 3 cae con el clímax de la segunda vuelta). **Combos**: F2 encadena al 45 %, F3 al 75 % con **cadena doble** que muere a los dos (el respiro del estilo Deidad sin nombre). Sim 23/23.
11. **El grimorio ignora la defensa SOLO del Guardián de la Mazmortura** (N11): triple cerrojo (ModifyIncomingHit + Defense.Base=0 + DefEff=0) + autopsia Mono.Cecil — sus 9999 de defensa ya no reducen el golpe del grimorio a 2.

## VERIFICACIÓN

| Gate | Resultado |
| --- | --- |
| Oráculo (485+ .cs) | 0 errores / 0 avisos |
| Build REAL | {BUILD_REAL} |
| Guardián de texturas | {GUARDIAN_TEX} |
| Guardián de las llaves | {GUARDIAN_LLAVES} |
| Guardián de arranque | {GUARDIAN_ARRANQUE} |
| AUDIT v6.191 | {AUDIT} |
| Headless (banco) | {HEADLESS} |
| Loop | {LOOP} |
| QC banda v6.191 | 18/18 ✔ TODO VERDE |
| Sim coreografía v6.191 | 23/23 ✔ (partitura 1:1) |

**md5: `{MD5}`** — reemplaza el AethonMod.tmod viejo de tu carpeta Mods.

---
"""


def main():
    texto = CHANGES.read_text(encoding="utf-8")
    if "## v6.191 —" in texto:
        print("la entrada v6.191 ya existe: no la duplico")
        return 0
    CHANGES.write_text(ENTRADA + texto, encoding="utf-8")
    print("entrada v6.191 escrita (con marcadores {…} para los gates)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
