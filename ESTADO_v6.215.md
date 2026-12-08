# ESTADO v6.215 — LA MONTURA «ANDAR ESTELAR»: EL DESTELLO QUE VUELA COMO UNA ESCOBA

**Estado: COMPLETO Y VERIFICADO EN EL ARNÉS** (8-12-2026). Build 6.215 con 0 errores/0 avisos, auditoría de texturas sin fallos, banco de vuelo y sonda de la montura en VERDE. Publicada en `main` (versión y `.tmod` de `download/v6.215/`). **Lo único que este sandbox no puede ver**: el dibujo en la pantalla de un cliente (el arnés corre en servidor dedicado, sin render) — la parte visual hay que verla en el juego.

## LA CARTA Y SU CUMPLIMIENTO

| # | Pedido | Estado |
|---|--------|--------|
| 1 | La montura funciona IGUAL que la escoba de bruja | ✅ **VERIFICADO TICK A TICK**: 19 fases × 60 ticks en mundo de semilla fija (62150612) — escoba y montura **idénticas en 1265/1265 ticks** (diferencia 0,000 en velocidad, posición y estado de animación) |
| 2 | No una estrellita: un destello de luz igual a la mascota «Pequeño Fragmento de Aethon», con brillitos de soles rúnicos | ✅ Helper compartido `DestelloAethon` (las MISMAS seis secciones y números de la mascota, escala 0,22) + `SelloSolar` como soles rúnicos (dibujados en el pase de dibujo, con el contrato del lote limpio: 0 violaciones) |
| 3 | Al montar, el jugador desaparece (se convierte en la montura) | ✅ `HideDrawLayers` esconde TODAS las capas (sonda: 0 visibles de 52); el busto del mapa/inventario SE CONSERVA (5 capas) |
| 4 | El grimorio eterno en modo montura (rodea al jugador o se queda a su lado) | ✅ Capa `GrimorioMonturaLayer`: órbita elíptica 60×43 o flotando al costado (cambia cada 4 s); la sonda confirma que se vería |
| 5 | El dash de SHIFT SE MANTIENE (característica especial) | ✅ Intacto: dash corto + vuelo sostenido 5 maná/s |
| 6 | Subir todo a GitHub | ✅ `wip/v6.215` con todos los hitos + publicación en `main` |

## EL CAMINO (lo que costó cada cosa)

1. **La causa raíz del vuelo distinto**: `UpdateFrame` devolvía `false` → el `_frameState` quedaba congelado en 0 → el `Mount.Hover` del juego (que solo actúa en estado 2/4, «aire») NUNCA arrancaba. Ahora devuelve `true`.
2. **Los datos de la escoba**: leídos del `Mount.Initialize` desensamblado (montura 23): runSpeed 9, dashSpeed 9, acceleration 0,16, jumpHeight 10, jumpSpeed 4, blockExtraJumps, frames como la escoba.
3. **La exención de fatiga**: `MonoModHooks.Add` (vía oficial de tML) sobre el privado `Mount.DoesHoverIgnoresFatigue` — sin esto el vuelo se caería a los 5,3 s.
4. **El banco mintió dos veces antes de decir la verdad**: (a) los mundos aleatorios hacían chocar al muñeco contra colinas distintas → pista fabricada + **semilla fija**; (b) la traza de 2 decimales escondía las sondas sub-píxel de 0,001 → traza de 4 decimales + sonda de aterrizaje. Con el mundo idéntico: **diferencia 0,000**.
5. **El destello compartido**: `Content/VFX/DestelloAethon.cs`; la mascota lo usa también (sus números no cambiaron — se mudaron a la casa común).
6. **Los soles rúnicos**: la primera versión los dibujaba desde `UpdateEffects` (violaba el contrato del lote); se mudaron al pase de dibujo junto al cuerpo.
7. **La sonda de capas**: el orden importa — `GetDrawLayers` resetea la visibilidad compartida; el busto se pregunta PRIMERO y el cuerpo AL FINAL. Y la llamada directa al despachador (`PlayerLoader.HideDrawLayers`) confirmó que la lógica del mod esconde TODO.

## LO QUE QUEDA PARA EL USUARIO (ver en el juego real)

- Montar y ver: el destello de luz (velo violeta + halo dorado + rueda de rayos + coronas de perlas + núcleo), los soles rúnicos alrededor, el jinete invisible y el grimorio orbitando.
- La cara del jinete en el mapa y el inventario DEBE verse (así se diseñó).
- El dash de SHIFT y su vuelo con maná, como siempre.

Si algo visual no gustara, los números viven en `DestelloAethon.Dibujar` (el cuerpo), `GrimorioMonturaLayer.Draw` (el libro) y el bloque de soles en `AndarEstelarPlayer.DrawPlayer` — ajuste fino, no de arquitectura.

## ARCHIVOS CLAVE

- `AethonMod/Content/Mounts/AndarEstelar.cs` — la familia completa (montura, buffs, ítem, jugador, capa del grimorio, global NPC)
- `AethonMod/Content/VFX/DestelloAethon.cs` — el destello compartido
- `AethonMod/Content/Projectiles/Cosmetic/AethonMenorPet.cs` — la mascota ahora usa el helper
- `tools/banco_v6215/` — las trazas completas (escoba vs montura, tick a tick)
- `tools/compara_banco_v6215.py` — el comparador con su veredicto
- `arnes/AethonArnes/Sistema.cs` — el banco determinista y la sonda de capas
