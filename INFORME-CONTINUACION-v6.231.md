# INFORME DE CONTINUACIÓN — v6.231

Repositorio: https://github.com/Leo0x01/Aethon-Mod-Terraria · Rama de trabajo: `wip/v6.231` · Fecha: 2026-12-15

## 1. Estado

La carta pidió cinco cosas y están todas: (1) los sonidos de la Ira rehechos y sus círculos rúnicos que permanecen cerrados al atacar; (2) el arma de la Ira entregada al jugador (la conducta existía sin ítem); (3) el sol de las tres figuras cambiado por el sol rúnico del mod con dos anillos por fuera, sin el destello que sobresalía, y la secuencia nueva del estallido; (4) el cubo entero renombrado a **Cubo Solar** con ni un rastro del nombre viejo; y (5) la tercera figura: el **Icosaedro Solar**. Compilada con 0 errores y 0 avisos, los SEIS bancos del arnés en verde, auditoría y paridad en cero.

El sandbox se recicló al empezar la sesión: el repositorio se recuperó de GitHub (rama `wip/v6.231` desde `main` = v6.230) y el entorno con `tools/restaura_entorno_v6227.sh`.

## 2. Qué se hizo (y dónde vive)

| La carta pedía | Lo hecho | Dónde |
| --- | --- | --- |
| «no se escuchan bien los sonidos del ataque ira» | La carga (5,15 s) y el lazo (1,75 s sin costura) rehechos, en Ogg | `tools/gen_sonidos_ira_v6231.py` |
| «los círculos runicos de agujeros… deben permanecer como estaban al cerrarse» | El radio de la corona mide solo el cierre de la carga; quien nace ya disparando nace cerrado; el final apaga la alfa, no reabre el círculo | `Efectos.Conducto.cs` (cierreDeCorona) |
| «si hay armas de ese ataque yo no las tengo» | EL ARMA `IraDeUnSerExterior` (la conducta del arma vivía sin ítem), en la bolsa | `Weapons/Libreria/IraDeUnSerExterior.cs` |
| «debes usar un sol rúnico de los que tiene el mod» | El cuerpo de plasma `RenderizadorDeSolRunico.DrawSunBody` con la paleta blanco-azul-morado, pintado entre las dos tandas de cada figura | `PintorDelCuboSolar.cs`, `PintorDelDodecaedro.cs`, `PintorDelIcosaedro.cs` |
| «el anillo runico del sol debe ir fuera… 2 anillos runicos solares» | `EmitRingSystem` (tier 2, giros alternos) calzado con el alcance de las ventanas, tras la malla | los tres pintores (`DibujarAnillosRunicos`) |
| «ese destello central no debe ir ahí» | Los tres halos y el resplandor manual murieron | los tres geometría+pintor |
| «el sol debe hacerse más pequeño… se abren de repente explotando… nunca sobrepasando las caras» | La Postura nueva: el sol baja al 45 % al cerrarse y en el estallido todo se abre en 6 ticks con el sol hasta el 96 % del despegue | `GeometriaDelCuboSolar/Dodecaedro/Icosaedro.cs` (`Postura`) |
| «copia todo el cubo… Cubo Solar… borra todo lo referente al metrónomo» | Renombrado entero (archivos, clases, sonidos, texturas, telemetría, config, claves, arnés) con cero menciones; el Metrónomo de Púlsar protegido | `tools/renombra_cubo_solar_v6231.py` + retoque a mano |
| «las 3 figuras deben usar los mismos colores y patrones» | El dodecaedro viste los tintes del cubo, el sol blanco-azul-morado, el espacio/estrellas COMPARTIDOS (`EspacioDeLasFiguras`, `EstrellasDeLasFiguras`) y las brasas y la luz en la paleta | `GeometriaDelDodecaedro.cs`, `DodecaedroSolarProyectil.cs` |
| «una 3ra figura… icosaedro, Icosaedro Solar, mismo patrón» | El icosaedro entero: 20 ventanas triangulares sobre los 12 vértices, direcciones de cara del dual con φ intercambiado, 5 sonidos de cristal, icono del d20, banco propio | `GeometriaDelIcosaedro.cs`, `PintorDelIcosaedro.cs`, `IcosaedroSolarProyectil.cs`, `IcosaedroSolar.cs`, `tools/gen_icosaedro_v6231.py`, `tools/gen_sonidos_icosaedro_v6231.py`, `tools/arnes_v6224/V6231.cs` |

## 3. Lo que costó (y la lección)

- **Las direcciones de las caras del icosaedro**: el primer intento usó los vértices del dodecaedro en el convenio (0, ±1/φ, ±φ); las caras no salían coplanares. El dual correcto de un icosaedro con vértices (0, ±1, ±φ) lleva los papeles de φ INTERCAMBIADOS: (0, ±φ, ±1/φ) y cíclicas — verificado cara por cara en Python antes de tocar el archivo.
- **El decodificador de PNG del banco**: el del dodecaedro ignoraba los filtros de fila del PNG y leía basura (decía «1 píxel con alfa» de una nebulosa llena). Ahora todos los bancos decodifican con el FNA3D de verdad (el del banco del cubo, el patrón de siempre).
- **La textura del espacio compartida es casi toda transparente**: es EL archivo del cubo desde la v6.224 (el cubo de la casa es de marcos con el sol asomando). Los tres geometría la comparten tal cual — los mismos patrones, palabra por palabra de la carta.
- **El límite de las lejanas**: con las brasas encendidas vale `lejanas × 4` (tres capas + brasa por ventana lejana), y el consumidor del banco ya no salta la orden del sol inexistente.
- **El Metrónomo de Púlsar** (la apuesta 1) es OTRA arma del mod: se protegió con marcadores mientras corría el renombrado masivo; quedó intacta.

## 4. Verificado en el servidor

| Comprobación | Resultado |
| --- | --- |
| Compilación | 0 errores, 0 avisos |
| `.tmod` | 40264775 B · md5 `f29bd104b2180a9bd2d61bcf80f23189` |
| cubosolar224 | 60 · BIEN 60 · MAL 0 · VERDE |
| dodecaedro230 | 23 · BIEN 23 · MAL 0 · VERDE |
| icosaedro231 (nuevo) | 20 · BIEN 20 · MAL 0 · VERDE |
| sonda227 | 6 BIEN · 0 MAL · 4 NO MEDIBLE |
| estelar224 | 12 · BIEN 12 · MAL 0 · VERDE |
| armas225 | 11 · BIEN 11 · MAL 0 · VERDE |
| Auditoría de texturas | FALLOS 0 |
| Paridad de localización | FALLOS 0 (es-ES 2188 · en-US 2198) |
| Restos del nombre viejo en el mod | 0 menciones (protegido el Metrónomo de Púlsar) |

## 5. Lo que NO está verificado y qué falta del jugador

Sin GPU no hay vista: las tres figuras con su sol rúnico y sus anillos están verificadas por números y por el vuelo del banco, no con los ojos. Si algo se ve raro, el `client.log` trae las líneas `CuboSolar/telemetria`, `DodecaedroSolar/telemetria` e `IcosaedroSolar/telemetria` (órdenes, texturas, caja y tarjeta). Los ajustes finos (el radio del sol rúnico, el tamaño de los anillos, la velocidad de la apertura del estallido) son un turno de compilación cada uno.

## 6. Dónde vive todo

- Las tres figuras: `GeometriaDelCuboSolar.cs` / `GeometriaDelDodecaedro.cs` / `GeometriaDelIcosaedro.cs` y sus pintores (misma carpeta, `Content/Projectiles/Libreria/`).
- Las armas: `Content/Weapons/Libreria/` (`ArmasDeEstelaDeLaLibreria.cs` con el Cubo Solar, `DodecaedroSolar.cs`, `IcosaedroSolar.cs`, `IraDeUnSerExterior.cs`).
- El renombrado: `tools/renombra_cubo_solar_v6231.py` (el mecánico) + los retoques de las historias.
- El banco nuevo: `tools/arnes_v6224/V6231.cs` (modo `icosaedro231`, registrado en `Sistema.cs`).
- Los generadores: `tools/gen_icosaedro_v6231.py` (texturas), `tools/gen_sonidos_icosaedro_v6231.py`, `tools/gen_sonidos_ira_v6231.py`, `tools/gen_icono_ira_v6231.py`.
