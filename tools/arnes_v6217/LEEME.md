# El arnés de la v6.217 (sin cabezas)

El código con el que se verificó la v6.217: `Sistema.cs` (el arnés de la casa) parcheado por
`tools/patch_arnes_v6217.py` y `V6217.cs` (los bancos nuevos: el contador de RC2, el reloj del
cliente, el banco del dash y de la órbita de los ojos, y el banco del vacío).

**Tras un reinicio del sandbox** (borra `/home/z/my-project/arnes`):

    bash scripts/restaura_entorno_v6209.sh          # SDK 8.0.404 y tModLoader en /tmp
    bash scripts/clona_repo_v6210.sh                # el clon del mod
    mkdir -p /home/z/my-project/arnes
    cp -r tools/arnes_v6217/. /home/z/my-project/arnes/AethonArnes/
    cp tools/arnes_v6217/arnes_v6210.sh /home/z/my-project/scripts/
    bash tools/build_v6210.sh                       # el .tmod contra el que corre el arnés

**Los bancos** (`bash scripts/arnes_v6210.sh <nombre> <modo> <segundos> [ataque]`):

| Banco | Orden | Qué prueba |
| --- | --- | --- |
| RC2 | `… v6217_rc2 ai 100 "20"` | cada RC2 que nace queda anotado; una activación del ataque 20 = UN disparo |
| Montura | `… v6217_montura montura 100` | el reloj del buff baja como en un cliente; anillos; embestida |
| Dash y órbita | `… v6217_mbanco mbanco 13` | doble-tap, mando durante la embestida, órbita de 6 ojos |
| Vacío | `… v6217_vacio vacio 14` | inmunidad de los jefes a la Quemadura del Vacío |

`evidencias/` guarda los informes y los logs de la última corrida. Nunca correr el arnés a la
vez que una compilación del mod: el lanzador mata los procesos de compilación al arrancar.
