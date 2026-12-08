# ESTADO v6.216 — LA CARTA DEL DESTELLO II

**Estado: COMPLETO Y PUBLICADO** (8-12-2026). Build 6.216 con 0 errores/0 avisos, auditoría de texturas 0 fallos, arnés sin excepciones y sin fallos del registro de la casa. Publicada en `main` (`78fe2cef`), tag `v6.216`, release con el `.tmod` (md5 del CDN verificado). Paquete completo en `download/v6.216/`.

## LA CARTA Y SU CUMPLIMIENTO (los 11 puntos)

| # | Pedido | Estado |
|---|--------|--------|
| 1 | Buff: «En este punto solo eres Energia» | ✅ Los 3 idiomas (en-US traducido) |
| 2 | Ítem: «Cuando se llega a este nivel dejas de ser lo que eras antes y te convinertes en algo mas perdiendo lo que te hacia humano ¿Que eres ahora?» | ✅ Los 3 idiomas |
| 3 | Quitar el código del grimorio del eterno en modo montura | ✅ Capa, reloj y excepción de la sonda borrados; la sonda ahora FALLE si vuelve a registrarse |
| 4 | Quitar las pequeñas explosiones de círculos rúnicos | ✅ Los soles sueltos de la v6.215 retirados por completo |
| 5 | Partículas del movimiento: moradas y blancas (no amarillas) | ✅ Mitad y mitad (violeta 196,130,255 / blanco), y en el dash salen a contra-veloz |
| 6 | Anillos de soles rúnicos: 2 verticales simétricos (izq + der) | ✅ 8 soles por aro, giro contrario, fase espejada, profundidad (el sol lejano se achica y apaga) |
| 7 | Dash por doble-tap WASD, 200 maná solo al activar, sin gasto continuo, +10 % velocidad, partículas de velocidad | ✅ Todo: doble-tap (±0,29 s), pago único 200 (verificado: 400→200 y a los +120 ticks NO baja), 9,9 px/t, estela a contra-veloz. SHIFT fuera |
| 8 | Vuelo infinito | ✅ Doble seguro: exención de fatiga + reloj de vuelo renegociado por tick |
| 9 | Icono de buff con marco en los bordes, compartido montura+Presencia Estelar | ✅ 22×22, marco dorado 2 px, estrella de 9 puntas, núcleo violeta |
| 10 | +10 % de daño al jinete, aliados y NPC no hostiles con «Te encuentras en frente de algo no Humano, pero Amistoso» | ✅ ModifyHit con puerta canónica Montado(); reparto a 62,5 tiles; texto literal en 3 idiomas |
| 11 | Mascota oscura sin círculos planos | ✅ Los discos y aros anulares fuera; su cuerpo es una estrella oscura de 8 rayos girando |

## VERIFICACIÓN DEL ARNÉS

- 0 excepciones en el server · 0 fallos del registro de la casa (los crashes de `GetModPlayer` sobre jugadores fantasma murieron)
- Sonda de capas: 0 visibles montado, busto 5, el grimorio ya no existe, 84 quads del destello
- Cerradura de armas ESTABLE (`espadaUsable=False` en todos los ticks — la puerta canónica `Montado()` no parpadea)
- Pago del dash verificado por código: 400→200 exactos, y a los +120 ticks el maná NO baja
- **Lo que la sonda NO pudo probar en el server dedicado**: que el aliado fantasma reciba el buff por el bucle de jugadores — el server sin clientes no corre ese bucle para jugadores sin conexión; el reparto corre cada 30 ticks por `PreUpdate` del jinete por el MISMO camino que `AddBuff` a los NPC no hostiles. En el juego real (con clientes), el reparto corre. El aspecto visual (anillos, partículas, mascota oscura) debe verse en el juego.

## EL CAMINO (lo que costó)

1. La sonda de capas pilló un bug real de orden de ganchos: el flag `Andando` (del buff) parpadea en el server — todas las puertas (reparto, cerradura, +10 %) usan ahora la pregunta canónica `Montado()` (mount.Active), como el dibujo.
2. El `Main.LoadHair` de `BoringSetup_2` necesitaba el pelo prestado (textura 2×2 transparente en el arnés).
3. El aliado fantasma del arnés necesitaba arreglos de buff, inventario y ModPlayers prestados (los crashes venían de `GetModPlayer` sobre un jugador sin inicializar).
4. El maná del muñeco se re-clampaba: `statManaMax2` también se fija en la sonda.

## ARCHIVOS CLAVE

- `AethonMod/Content/Mounts/AndarEstelar.cs` — toda la familia de la montura
- `AethonMod/Content/Projectiles/Cosmetic/AethonMenorOscuroPet.cs` — la mascota oscura rediseñada
- `AethonMod/Content/Mounts/AndarEstelarBuff.png` — el icono con marco
- `AethonMod/Localization/*.hjson` — los textos literales
- `arnes/AethonArnes/Sistema.cs` — la sonda v6.216 (chequeos diferidos + traza del reparto)
