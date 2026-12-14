# Nota de continuación de la v6.224 — parte E (cierre del arnés)

Fecha: 2026-12-14 · rama `wip/v6.224` (todo guardado en cada paso) · tmod final `AethonMod_v6.224.tmod` (md5 `874e21034cb09644c7b4c5611ab51578`).

## Los TRES bancos de la v6.224 están EN VERDE

| Banco | Resultado | Qué cubre |
| --- | --- | --- |
| `armas224` | **VERDE 67/67** | Las 10 armas nuevas (compás, recetas, nombres es/en, DisplayNames de proyectiles, 20 texturas sin repetición), las 23 armas viejas borradas con PNG intactos, la bolsa de 11, la Ira del grimorio con CONO (7 pruebas de `Colliding`, giro del rumbo, runas del conducto) |
| `metronomo224` | **VERDE 57/57** | El cubo 3D del Metrónomo Tardío: 7 texturas auditadas, postura real de cada fase, el multi-hit de deriva (3 golpes cada 22 ticks), el estallido de área, las tres escenas (presa / sin presa / presa muerta) |
| `estelar224` | **VERDE 12/12** | Andar Estelar: factor 1 desmontado, +10 % montado/presentado, la cerradura de armas retirada de verdad, la línea de daño del grimorio con el factor, el golpe manual de los proyectiles de la librería |

## Bug del mod cazado esta sesión (el más grave de la v6.224)

**La esfera del Metrónomo Tardío moría al nacer**: su `AI()` leía `Projectile.ai[3]`, una ranura que este tML NO tiene (`Projectile.ai` solo trae 3; `NPC.ai` sí trae 4 — por eso los NPC pueden). `IndexOutOfRangeException` silenciosa en el primer tick → tML mataba el proyectil → nunca golpeaba, cerraba ni estallaba: los 16 rojos del banco eran todos esto. La edad total vive ahora en `_edad` (campo de la instancia, junto a `_golpes`/`_presa`) y alimenta el paralaje del cubo igual que antes. Arreglo en `MetronomoTardioProyectil.cs` (commit `d541d79`).

Arreglos menores del banco (no del mod): el brillo se cronometra de fase 2 a fase 3 (la onda de 14 ticks sigue viva: 32 medía 18), el cerrojo de `CanUseItem` se busca por `DeclaringType` (la base de `ModPlayer` siempre lo encuentra), la línea de daño compara contra el mismo truncado `int()` del juego (9×1,1 = 9 en la ventana ES lo que pega) y la espada vanilla se prueba por `ItemLoader.CanUseItem` (un Item de vanilla no tiene `ModItem`).

## Lo que queda para publicar (en orden)

1. La suite completa de regresión si se quiere repetir (los comandos están abajo; los tres bancos ya corrieron verdes contra el tmod final).
2. Publicación: fusionar `wip/v6.224` a `main`, tag `v6.224`, release con el `.tmod` y el `CHANGES_v6.224.md`.

## Comandos de siempre

- Compilación rápida del arnés: `bash scripts/compila_arnes_rapido_v6224.sh` (0 errores).
- Correr un banco: `bash scripts/arnes_v6210.sh <modo> <modo> <segundos>` — modos: `armas224`, `metronomo224`, `estelar224`.
- Rebuild del mod + commit + push a `wip/v6.224`: `bash scripts/finaliza_mod_v6224.sh "mensaje"` (el token ya está en `.secrets/github_pat.txt` y funciona).
- Subida manual del arnés: `bash scripts/sube_wip_v6224.sh "mensaje"`.
- Entorno si `/tmp` se vació: `bash scripts/restaura_entorno_v6224.sh`.

## Entregables en download/v6.224/

`AethonMod_v6.224.tmod` (el de los tres bancos verdes), `arnes_v6224.tar.gz` (el arnés con los tres bancos e informes), `fuentes_v6.224_*.tar.gz`, `wip_v6.224_incremental.bundle` (respaldo incremental de la rama), `CHANGES_v6.224.md`, y las notas B–E.
