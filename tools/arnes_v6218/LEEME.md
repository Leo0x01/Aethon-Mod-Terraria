# El arnés de la v6.218 (sin cabezas)

El código con el que se auditó y se verificó la v6.218: `Sistema.cs` (el arnés de la casa) con
dos modos nuevos, y `V6218.cs` (los dos bancos nuevos). `V6217.cs` y `Gl.cs` no cambian respecto
a la v6.217: sus cuatro bancos (RC2, montura, dash y órbita de los ojos, vacío) se repiten contra
cada compilación nueva.

| Modo | Orden | Qué prueba |
| --- | --- | --- |
| Guardado | `bash scripts/arnes_v6210.sh v6218_guardado guardado 30` | lo que el mod guarda vuelve íntegro al cargar y al viajar por red |
| Red | `bash scripts/arnes_v6210.sh v6218_red red 30` | lo que un mensaje escribe es exactamente lo que su receptor lee |
| Vacío | `bash scripts/arnes_v6210.sh v6218_vacio vacio 14` | inmunidad de los jefes a la Quemadura del Vacío |
| Dash y órbita | `bash scripts/arnes_v6210.sh v6218_mbanco mbanco 13` | doble-tap, mando durante la embestida, órbita de 6 ojos |
| RC2 | `bash scripts/arnes_v6210.sh v6218_rc2 ai 100 "20"` | cada RC2 que nace queda anotado; una activación del ataque 20 = UN disparo |
| Montura | `bash scripts/arnes_v6210.sh v6218_montura montura 100` | el reloj del buff baja como en un cliente; anillos; embestida |

`bash scripts/bancos_v6218.sh` corre los cinco bancos de la tabla (menos «guardado») uno detrás
de otro y deja el resumen en `logs/bancos_v6218.log`. Un banco está en verde cuando su informe
dice `VIOLACIONES DEL LOTE: 0`, `registro de la casa: FALLOS=0` y `NaN=0`, y el log del servidor
no tiene ninguna línea con `Exception`.

**El banco «guardado».** Cada prueba guarda el dato con el método de guardado de verdad del mod
(`SaveData` o `SaveWorldData` a un `TagCompound`), lo carga en un objeto recién nacido con el
método de carga de verdad, y compara. Para lo que viaja por red hace lo mismo con `NetSend` y
`NetReceive`. Comprende: el hecho del motor de que una clave ausente se lee como 0, falso o lista
vacía; la caza de jefes; el nivel del grimorio; la poción consagrada (vida, maná y duración del
efecto, al consagrar, al cargar, por red y al copiarse); la marca de «ya vio el aviso de los
anillos» (al guardar y por red); y una partida sin datos guardados (todos los datos del jugador y
del mundo del mod cargan una etiqueta vacía sin anotar errores).

**El banco «red».** El arnés corre dentro de un servidor dedicado, así que no hay un cliente
conectado con quien hablar. En su lugar pone un conector falso en la fila del cliente 0 que guarda
todo lo que el mod envía, entrega cada paquete capturado al repartidor de verdad del mod
(`ShardSyncSystem.HandlePacket`) con el papel que le corresponde (cliente o servidor), y exige que
se lean todos los bytes y que la casa no anote ningún error nuevo. Comprende: la cabecera que el
juego antepone a todo mensaje de mod; el poder devorado; la dádiva de la caída; el hambre; el
latido de experiencia; los niveles de los libros; la crónica; la voz del libro; el aviso del plato
que el portador arrojó; el pedido de libros; y la carnada preparada.

**Dos cosas del juego que la sonda tuvo que respetar.** (1) En esta versión de tModLoader un
cliente envía sus paquetes por su propia conexión (`Netplay.Connection.Socket`), no por la fila de
clientes del servidor: el aviso del plato se captura poniendo el conector falso ahí. (2) Las
constantes de `ItemID` son de tipo `short`: la primera versión de la sonda fabricaba el paquete a
mano y escribió el tipo de ítem con 2 bytes, mientras que el mod lo escribe y lo lee con 4. Por eso
la sonda ya no fabrica el paquete: lo escribe el emisor de verdad del mod
(`EcoRed.AvisarTiroDelPortador`) y se entrega lo que salga de él.

**Tras un reinicio del sandbox** (borra `/home/z/my-project/arnes`):

    bash scripts/restaura_entorno_v6209.sh          # SDK 8.0.404 y tModLoader en /tmp
    bash scripts/clona_repo_v6210.sh                # el clon del mod
    mkdir -p /home/z/my-project/arnes
    cp -r tools/arnes_v6218/. /home/z/my-project/arnes/AethonArnes/
    cp tools/arnes_v6218/arnes_v6210.sh tools/arnes_v6218/bancos_v6218.sh /home/z/my-project/scripts/
    bash tools/build_v6210.sh                       # el .tmod contra el que corre el arnés

`evidencias/` guarda los informes del arnés: los de la corrida contra la compilación SIN
corregir (nombre `arnes_v6218_sin_corregir_…`, donde se ven los fallos) y los de la corrida contra
la v6.218. Nunca correr el arnés a la vez que una compilación del mod: el lanzador mata los
procesos de compilación al arrancar.
