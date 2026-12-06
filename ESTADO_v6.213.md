# ESTADO DE LA v6.213 — EL CRASH DE LA MONTURA CURADO

Fecha: 2026-12-06 · Repositorio: `Leo0x01/Aethon-Mod-Terraria` (rama `main`)

## LO QUE PASÓ

La carta: «el juego se cerro, habian errores» (client.log de la v6.212).

El log mostraba **tres `NullReferenceException` en `Terraria.Mount.get_PlayerOffset()`**
y la última era el crash fatal:

1. `[10:06:53.103] WARN` — `Mount.get_PlayerOffset` → `Player.ItemCheck_Inner` (el uso de ítems)
2. `[10:06:53.168] WARN` — `Mount.get_PlayerOffsetHitbox` → `Player.get_MountedCenter` → `AuraJuicio2Ancla.AI` (el ancla del aura del Juicio)
3. `[10:06:53.217] ERROR` → `[10:06:54.756] FATAL: Main engine crash` — `Mount.get_PlayerOffset` → `Player.get_HeightOffsetVisual` → `PlayerDrawSet.BoringSetup_2` (el dibujado del jinete)

Todas a los 21 segundos de ENTRAR AL MUNDO — justo cuando el jugador usó la montura.

## LA CAUSA (verificada contra el IL del tML 2026.10.3.1)

`Terraria.Mount.get_PlayerOffset()` lee `MountData.playerYOffsets[_frame]` (desensamblado
del IL: `ldfld MountData::playerYOffsets` + `ldfld Mount::_frame` + indexación).

- El `Mount.Initialize()` de **vanilla** llena `playerYOffsets` — pero SOLO para las
  monturas del juego (el método escribe el arreglo al inicializar cada montura vanilla).
- Las monturas de **mod** reciben un `MountData` nuevo donde `playerYOffsets` queda
  **null**: `MountLoader` no lo llena (verificado: sus métodos no escriben el campo) y
  `ModMount` solo setea las texturas en `Register`.
- Nuestra `AndarEstelarMount.SetStaticDefaults` (v6.211) seteaba `totalFrames`, velocidades
  y frames — **pero nunca `playerYOffsets`**.

Resultado: en cuanto un jugador montaba la estrella, TODO lo que pregunta por la posición
del jinete (`ItemCheck`, `MountedCenter`, el dibujado) reventaba con NRE — y la del
dibujado es fatal.

## LA CURA

`AndarEstelarMount.SetStaticDefaults` ahora setea el arreglo — la cura canónica (la misma
que usa el ExampleMod de tML para sus monturas):

```csharp
MountData.playerYOffsets = new int[MountData.totalFrames];
for (int i = 0; i < MountData.playerYOffsets.Length; i++)
    MountData.playerYOffsets[i] = 4;   // offset vertical leve por frame
```

Una entrada por frame (los 2 de la estrella: sereno y vuelo), offset 4 px (la estrella ya
levanta al jinete con `heightBoost`).

## VERIFICACIÓN

- **Build v6.213**: 0 errores / 0 avisos · auditoría de texturas y artefacto 0 fallos.
- **Arnés en modo MONTURA** (la prueba del escenario EXACTO del crash — el bot cabalga la
  estrella con el ítem de montura, el buff del jinete y 400 de maná):
  - `MONTURA: el muñeco cabalga Andar Estelar (montado=True · tipo=54)`
  - 100 segundos de pelea contra Sellado montado TODO el tiempo (5.460 ticks).
  - La cerradura de armas verificada cada 30 ticks: `espadaUsable=False (debe False) ·
    grimorioUsable=True (debe True)` — el modo montura funciona.
  - **Excepciones en el servidor: 0** — antes, la NRE saltaba en el primer
    `ItemCheck_Inner` tras montar (esa ruta SÍ corre en servidor; la del dibujado solo en
    cliente, pero comparten la misma causa raíz).
  - LEY DE DISTANCIA 17,5/17,5 · 0 NaN · 0 violaciones de lote · registro de la casa 0/0.
- **Arnés en modo ai** también EN VERDE (la pelea normal intacta).
- Lo que no se puede verificar aquí: el dibujado del jinete en el cliente (el arnés corre
  en servidor dedicado, sin render) — pero la causa raíz (el arreglo null) es la misma
  para las tres pilas del log, y en servidor las dos primeras rutas ya no fallan.

## ARCHIVOS DE LA v6.213 EN download/

- `v6.213/AethonMod_v6.213.tmod` — el mod compilado.
- `v6.213/v6213_montura_informe.txt` — el informe del arnés en modo montura.
- `v6.213/build_v6213.log` — el build verificado.
