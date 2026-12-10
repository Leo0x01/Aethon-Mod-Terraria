# El arnés de la v6.217 (sin cabezas)

El código con el que se verificó la v6.217: `Sistema.cs` (el arnés de la casa) parcheado por
`tools/patch_arnes_v6217.py` y `tools/patch_arnes_v6217b.py`, y `V6217.cs` (los bancos nuevos:
el contador de RC2, el reloj del cliente, el banco del dash y de la órbita de los ojos, y el
banco del vacío), al que se fueron sumando parches (en este orden, cada uno sobre el anterior;
todos son "todo o nada" y avisan si ya estaban aplicados):

| Parche | Qué añade al banco |
| --- | --- |
| `patch_arnes_v6217c.py` | el banco de la órbita cuenta las IA de cada ojo y la separación mínima entre disparos |
| `patch_arnes_v6217d.py` | el diagnóstico de los ojos (índice, error, retraso y velocidad, ojo por ojo) |
| `patch_arnes_v6217e.py` | el contador de IA y la prueba del hueco 0 |
| `patch_arnes_v6217f.py` | los ganchos PreAI y PostAI: reloj, velocidad y distancia al puesto antes y después de la IA |
| `patch_arnes_v6217g.py` | el reloj se presta en PreAI y se retira el relleno del hueco 0 |
| `patch_arnes_v6217h.py` | el diagnóstico del aliado: número del buff, largos de los arreglos de buffs y condiciones del reparto |
| `patch_arnes_v6217i.py` | el aliado nace como un jugador conectado de verdad; el testigo del hueco sin conectar; el veredicto del RC2 conoce la activación cortada por un cambio de fase |
| `patch_arnes_v6217j.py` | el hueco del aliado trae conector de red (el mod le manda sus ecos de red) |
| `patch_arnes_v6217k.py` | el testigo del hueco sin conectar es de solo lectura (la excepción a propósito ensuciaba el log del servidor) |

**El reloj prestado.** En el servidor sin cabezas `Main.GlobalTimeWrappedHourly` se queda en 0
(lo fija `Main.DoUpdate` cada tick desde `GameTime`, y ese bucle no corre en el arnés). Como la
órbita de los ojos gira con ese reloj, el banco de la órbita (`mbanco`) le presta uno antes de la
IA de cada ojo: 1/60 por tick desde t=360 y un salto de 2 s en t=480, para probar que los ojos
responden. El préstamo vive en el gancho `PreAI` porque el gancho `AI` del arnés corre después
de la IA del mod: prestado ahí, el primer ojo de cada tick entraba con el reloj natural y se
quedaba clavado en su puesto (un hueco de la rueda que no era un fallo del mod). En una partida
real el juego fija el reloj una vez por tick, antes de cualquier ojo.

**El aliado del banco.** El objeto que el arranque deja en cada hueco de jugador nace ANTES de
cargar los mods y su `buffImmune` mide el largo original del juego (355); el buff de la Presencia
Estelar es el 373, así que `AddBuff` revienta y el reparto del mod (que está protegido contra
eso) lo salta. Eso es lo que le pasa a un hueco sin conectar; cuando un cliente se conecta de
verdad el juego vuelve a crear el jugador del hueco (`MessageBuffer.GetData` y
`RemoteClient.Reset`: `Main.player[n] = new Player()`), y ese jugador ya trae el largo de los
buffs del mod. Desde el parche i el banco hace lo mismo (por eso el aliado recibe la Presencia) y
desde el parche j le pone conector de red, porque el juego pasa a actualizarlo y el mod le manda
sus ecos con `ModPacket.Send(1)`.

**Los lectores de la IL** (necesitan `pip install dnfile dncil`; solo leen `tModLoader.dll`):
`tools/lee_reloj_tml.py` (quién escribe el reloj), `tools/lee_crea_jugadores_tml.py` (quién
llama al constructor de `Player`), `tools/lee_arrays_tml.py` (el largo de `buffType` y
`buffImmune`), `tools/lee_cuenta_ids_tml.py` (quién escribe `BuffID.Count`) y
`tools/lee_token_tml.py` (un método con el dueño de cada token; `*` como tipo busca una
instrucción en todo el ensamblado).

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
