# Nota de continuación de la v6.224 — arnés (parte D, cierre de sesión)

Fecha: 2026-12-14 · rama `wip/v6.224` en GitHub = **75022de** (todo guardado) · tmod final `AethonMod_v6.224.tmod` (39 193 041 B, md5 `5f9bcd291618d96b5157c731c40b5b74`).

## Lo que quedó HECHO y en GitHub (regla de la casa cumplida)

- **El arnés de la v6.224 ya compila completo y vive en el repo**: `tools/arnes_v6224/` (commit `75022de`, subido). Tres bancos nuevos:
  - `armas224` (V6224.cs estático + V6224d.cs escenas/Ira/runas) — **CORRIDO Y EN VERDE: 67/67**. Cubre: las diez armas nuevas (compás, receta, nombres/consejos es+en, DisplayNames de los proyectiles, estelas, 20 texturas sanas sin repetición), las 23 armas viejas borradas con sus PNG intactos, la bolsa de 11, la Ira del grimorio con el CONO (solo hiere donde apunta, siete pruebas de `Colliding`), el giro del rumbo de la conducta, y las runas del conducto sembradas.
  - `metronomo224` (V6224b.cs) — corrió: **41/57 BIEN, 16 MAL**. Lo estático (7 texturas auditadas, compases, cableado del cubo) pasó; lo que falla es la ESCENA (la esfera no encuentra a los muñecos: «el primer golpe a -1 px», «Presa -2», «gancho 0» — probablemente la escena de `Asentar224b` no crea los muñecos o dispara antes de tiempo; ver `tools/arnes_v6224/metronomo224_informe.txt`).
  - `estelar224` (V6224c.cs) — escrito y compilando, **nunca corrido**.
- **Bugs del mod encontrados por el banco y ARREGLADOS en el fuente** (3 rebuilds, `be95bcf`): valor 1 plata (era 1 oro), Columna del Cielo alza los tres rayos (ai[1], sin recorte de timeLeft), Ojos del Espejo renace DELANTE y avanza, Reloj cuelga de verdad (PiOver2), Abanico con la S completa (±0,55 rad → ±32 px reales; antes era un micro-temblor de ±3 px), Cuerno solo empuja hacia delante, Prisma solo hiere con su ritmo (Colliding false), Veredicto golpea cada vuelta, DisplayNames de los diez proyectiles (es-ES y en-US con la regla del fallback del mod: el mismo español).
- Localización: tML -build REESCRIBE los hjson al compilar (inserta claves derivadas «Veredicto Del Alba Proyectil»); al editar los hjson hay que re-revisarlos tras cada build.

## Lo que falta (en orden)

1. **Depurar `metronomo224`** (16 rojos): mirar `Asentar224b` — la escena dispara/crea muñecos: revisar que `Muñeco224b` corra antes del disparo y que la esfera nazca cerca de la presa. Correr `bash scripts/arnes_v6210.sh metronomo224 metronomo224 100`.
2. **Correr `estelar224`**: `bash scripts/arnes_v6210.sh estelar224 estelar224 120`.
3. **Suite completa**: recrear `bancos_v6224.sh` / `repite_banco_v6224.sh` / `completa_suite_v6224.sh` (modos y tiempos en la nota C).
4. **Publicación**: main, tag `v6.224`, release.
5. Al terminar: volver a copiar el arnés a `tools/arnes_v6224/`, `bash scripts/sube_wip_v6224.sh "..."`, y refrescar `CHANGES_v6.224.md` y esta nota.

## Comandos de siempre

- Compilación rápida del arnés: `bash scripts/compila_arnes_rapido_v6224.sh` (0 errores).
- Correr un banco: `bash scripts/arnes_v6210.sh <nombre> <modo> <segundos>`.
- Rebuild + push: `bash scripts/finaliza_mod_v6224.sh "mensaje"` (token en `.secrets/github_pat.txt`, YA ESTÁ y funciona).
- Entorno si `/tmp` se vació: `bash scripts/restaura_entorno_v6224.sh`.

## Entregables en download/v6.224/

- `AethonMod_v6.224.tmod` (el VERDE de armas224), `arnes_v6224.tar.gz` (el arnés completo), `fuentes_v6.224_75022de.tar.gz`, `wip_v6.224_incremental.bundle`, informes dentro del tar y en el repo.
