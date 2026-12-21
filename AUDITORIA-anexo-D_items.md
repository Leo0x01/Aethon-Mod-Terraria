# Auditoría D — Cadena de entrega de objetos (solo lectura)

Repo: `/home/z/my-project/Aethon-Mod-Terraria` (tModLoader 2026.09, Terraria 1.4.4). Fecha: 2026-12-21.
Se audita el ÁRBOL DE TRABAJO: `git status` muestra cambios sin confirmar en `AethonMod/Content/Systems/LaCaidaSistema.cs`, `RegaloDeEntradaSistema.cs` (v6.240 en curso), `Projectiles/BrumaDeLlegadaProyectil.cs` y `build.txt`; HEAD (`3ee67000`) es un revert de la v6.239.

## Cobertura

Leídos completos (9):
- `AethonMod/Content/Players/JugadorDePruebas.cs` (352 líneas)
- `AethonMod/Content/Items/Llamados/BolsaDeLaCria.cs` (120)
- `AethonMod/Content/Items/Llamados/TintaDelCometa.cs` (121)
- `AethonMod/Content/Items/Bolsas/BolsasCategorias.cs` (1177)
- `AethonMod/Content/Items/Bolsas/BolsaCategoria.cs` (182)
- `AethonMod/Content/NPCs/GrimorioDormido.cs` (583)
- `AethonMod/Content/Tiles/AltarDeOfrendasBloque.cs` (362)
- `AethonMod/Content/Systems/AltarUnicoSistema.cs` (230)
- `AethonMod/Content/Systems/RegaloDeEntradaSistema.cs` (109)

Leídos por tramos (contexto necesario): `Systems/LaCaidaSistema.cs` 312-346, 488-512, 554-580 (ForzarCaida), 693-762, 795-880 (ReconciliarPendientes), 1000-1200 (TomarElLibro, DevorarLibroCaido); `Players/JugadorDeFragmentos.cs` 1520-1548 (el llamador de `RegaloDeEntradaSistema.Entregar`); `Items/Altar/AltarDeOfrendas.cs` 36-80 (`CanUseItem`); claves `Mods.AethonMod.*` de estos archivos en `Localization/es-ES_Mods.AethonMod.hjson`.

Barrido de inventario (todo `AethonMod`): 66 bucles sobre `player.inventory`; 7 usan `< 50` (correctos) y **59 usan límite ≥ 50** (42 con `< 58`, 17 con `< 59` o `inventory.Length`, que son 59 ranuras: `Player_decomp.cs:1844` → `public Item[] inventory = new Item[59];`). De los 59: 6 escriben en la ranura, 2 familias consumen de ella y el resto solo leen/cuentan. Detalle en el hallazgo 1.

No hecho (por regla): compilar, ejecutar, modificar el repo. Tres puntos dependen de internals de tML/vanilla que no pude verificar y llevan confianza baja: el orden de `WorldGen.KillTile` respecto a `CanDrop`, las coordenadas que recibe `ModTile.PlaceInWorld` y la sincronización de inventario por paquete (no hay decomp de `WorldGen`/`Item` en `.work`).

## Hallazgos

No hay ningún hallazgo ALTA confirmado. Los hallazgos 5 y 6 serían ALTA si se confirman en partida (destruyen altares sin soltar el ítem).

### 1. ESCRITORES con `< 58`: con las 50 ranuras llenas el objeto cae en monedas (50-53) o munición (54-57)
- Gravedad: MEDIA. Confianza: ALTA (código).
- Dónde: `Items/Bolsas/BolsaCategoria.cs:158-166`, `Items/Llamados/BolsaDeLaCria.cs:105-112`, `Players/JugadorDePruebas.cs:337-346`.
- Código (`BolsaCategoria.cs:158-164`):
```csharp
for (int i = 0; i < 58; i++)
{
    if (player.inventory[i] == null ||
        player.inventory[i].type == ItemID.None)
    {
        player.inventory[i].SetDefaults(itemType);
        player.inventory[i].stack = stack;
```
- En la partida: un jugador con las 50 ranuras principales ocupadas (habitual en este mod, que entrega decenas de armas) y huecos de moneda/munición libres recibe la bolsa, la cría o el kit dentro de una ranura de monedas o munición. El objeto no se pierde, pero queda fuera de las 50 ranuras: las búsquedas correctas con `< 50` (por ejemplo `RegaloDeEntradaSistema.Dar`) y la lógica de recogida de vanilla no lo ven, y la ranura lo muestra como si fuese moneda/munición.
- Lista completa de sitios con límite ≥ 50 (archivo:línea del `for`):
  - ESCRIBEN (pueden caer en 50..57): `Items/Bolsas/BolsaCategoria.cs:158`, `Items/Llamados/BolsaDeLaCria.cs:105`, `Players/JugadorDePruebas.cs:337`. Fuera de los archivos auditados (no auditados a fondo): `UI/IUAltarDeOfrendas.cs:691` (escritura en `:699` y `:707`), `NPCs/ElCronista.cs:750` (escritura en `:780`).
  - ESCRIBEN 0..58 (incluye la basura, ranura 58): `Systems/DiagnosticoFestinSistema.cs:129` (ver hallazgo 12).
  - CONSUMEN desde una ranura hallada con `< 58`: `UI/IUAltarDeOfrendas.cs:167, 650, 1033` (consumos en `:363-364`, `:615-616`), `Globals/CorruptoGlobalItem.cs:228` (consumo en `:233-235`).
  - LEEN / CUENTAN (sin escritura detectada): `BolsaCategoria.cs:146` (Length), `JugadorDePruebas.cs:49, 85, 112, 141, 167` (58), `:326` (Length), `Systems/RegaloDeEntradaSistema.cs:68, 82`, `UI/IUCieloDespierto.cs:621, 644`, `Items/ProbadorDeSubidaDeNivel.cs:83` (59), `Items/Altar/LibroCorrupto.cs:141`, `Items/Bolsas/BolsaDeLasArmasDeEfectos.cs:63`, `NPCs/ElCronista.cs:171, 370`, `Players/JugadorDePersistenciaDelEscuadron.cs:71`, `Players/JugadorDeFragmentos.cs:617, 1036` (58), `:1726` (Length), `Weapons/Sombras/SombraDeLaPagina.cs:84`, `Weapons/GrimorioFlotante.cs:71` (Length), `Weapons/Ojos/ElOjoQueMira.cs:96`, `Weapons/Cosmic/IdeasGrimorioStaffs.cs:55`, `Globals/EfectoDeProyectilCosmico.cs:118` (59), `Globals/PuebloChismesNPC.cs:84` (Length), `:292` (59), `Globals/GlobalNPCDeExperiencia.cs:96, 168, 290`, `Globals/FaucesGlobalNPC.cs:301, 1379` (59), `Globals/AlmaEternoGlobalItem.cs:542, 759`, `Globals/CultistasGlobalNPC.cs:74` (59), `Globals/CorruptoGlobalItem.cs:210`, `Globals/FragmentoDeNivel.cs:252` (59), `Projectiles/Nervioso/GrimorioNerviosoFlotante.cs:118`, `Systems/RecetasCorrupcionSistema.cs:55, 85`, `Systems/DespertarGrimorioSistema.cs:539, 719, 1414`, `:1451` (59), `Systems/LaCaidaSistema.cs:495` (59, `TieneGrimorio`: un Grimorio guardado en la basura cuenta como «ya lo tiene»), `Systems/MascotasTeclaB.cs:90`.
- Corrección mínima: en los tres escritores auditados cambiar `i < 58` por `i < 50` (el respaldo al suelo ya existe); revisar lo mismo en `IUAltarDeOfrendas.cs:691` y `ElCronista.cs:750`.

### 2. `Tiene` / `HasItem` miran la BASURA, no el cursor, y no miran lo equipado: duplica objetos de pila 1
- Gravedad: MEDIA. Confianza: ALTA (código); MEDIA en el efecto en pantalla.
- Dónde: `Items/Bolsas/BolsaCategoria.cs:141-153`, `Players/JugadorDePruebas.cs:322-333`.
- Código (`BolsaCategoria.cs:141-149`):
```csharp
/// <summary>¿El jugador tiene este ítem? (incluido el slot 58 del
/// cursor: si su ÚNICA copia va en la mano, la garantía no debe
/// duplicarla — v6.56.1).</summary>
protected static bool Tiene(Player player, int itemType)
{
    for (int i = 0; i < player.inventory.Length; i++)
    {
        if (player.inventory[i] != null &&
            player.inventory[i].type == itemType)
```
- En la partida: `inventory[58]` es la papelera, no el cursor (el objeto en la mano es `Main.mouseItem`, que no se consulta). Dos efectos: (a) un accesorio o unas alas EQUIPADOS (`SelloGenesis`, `AnillosSolRunico`, `AuraDeJuicio2`, las `AlasRunicas*`, las `FormaAscendida*`) no cuentan, así que reabrir la bolsa entrega otra copia aunque el jugador la lleve puesta; (b) si la única copia va en el cursor, la bolsa la duplica. Además, un objeto cuya única copia está en la papelera cuenta como «ya lo lleva» y la bolsa responde «ya está completa contigo». Se contradice la promesa del tooltip `Items.BolsaCategoria.Linea2`: «Solo entrega lo que te falte — reábrela cuando pierdas un arma».
- Corrección mínima: recorrer 0..49, añadir `Main.mouseItem` y las ranuras de equipamiento (`armor` y los `Loadouts`); corregir el comentario («slot 58» = papelera).

### 3. El kit (Bolsa Maestra → Bolsa de la Cría) solo se entrega en un jugador
- Gravedad: MEDIA. Confianza: ALTA (SP/MP); BAJA en lo que ocurre en servidor dedicado.
- Dónde: `Players/JugadorDePruebas.cs:228-231`, `Items/Llamados/BolsaDeLaCria.cs:25-26`.
- Código (`JugadorDePruebas.cs:230-231`):
```csharp
if (Main.netMode != Terraria.ID.NetmodeID.SinglePlayer) return;
if (Player.whoAmI != Main.myPlayer) return;
```
- En la partida: en multijugador (cliente y anfitrión) nadie recibe la Bolsa Maestra, y por tanto ni la Bolsa de la Cría (mascotas) ni el resto del arsenal; el comentario de `BolsaDeLaCria.cs:25-26` dice «garantizada en cada ENTRADA AL MUNDO», que solo se cumple en SP. La Tinta de la Llegada queda cubierta por la v6.240 sin confirmar (`RegaloDeEntradaSistema.cs:80-87`: se entrega al entrar si no se lleva, en cualquier modo, desde `JugadorDeFragmentos.OnEnterWorld` `:1542`). Los seis bloques previos (`JugadorDePruebas.cs:44-219`: esencias, Faro, Sol, Suspiro, Andar, Bolsa de Efectos) no filtran por modo de red: la entrega `Player.QuickSpawnItem` (`:63, 92, 119, 147, 174, 212`) corre también en servidor dedicado si tML llama allí a `OnEnterWorld`, donde `Main.myPlayer` es 255; solo el texto está protegido (`:64`, `:93`). No verificado en partida.
- Corrección mínima: decidir si el kit es solo SP y corregir el comentario de la bolsa; si no, sustituir el `return` por `if (Player.whoAmI != Main.myPlayer) return;`. Añadir ese mismo guard al inicio de los bloques 1-6.

### 4. Las coordenadas del altar activo no viajan por red: cada máquina tiene las suyas
- Gravedad: MEDIA. Confianza: ALTA en que no hay paquete; MEDIA en los efectos.
- Dónde: `Systems/AltarUnicoSistema.cs:42-51` (estáticos), `:165-178` (solo guardado del mundo), `Items/Altar/AltarDeOfrendas.cs:52-57` (ley de unicidad en `CanUseItem`, lado cliente), `Tiles/AltarDeOfrendasBloque.cs:204, 308-344`.
- Código (`AltarUnicoSistema.cs:42-46`):
```csharp
public static int ActivoX = -1;
public static int ActivoY = -1;
/// <summary>¿Hay un altar activo registrado?</summary>
public static bool HayActivo => ActivoX >= 0 && ActivoY >= 0;
```
- En la partida: `ActivoX/ActivoY` se guardan con el mundo (`SaveWorldData`/`LoadWorldData`) y se cambian en `Registrar`, `PromoverSiHaceFalta` y `CanDrop`; ningún mensaje las propaga (ningún `EcoRed` las referencia). Un cliente conectado cuando otro coloca el altar sigue con `HayActivo == false`, así que: (a) puede colocar un segundo altar (la unicidad solo la comprueba su `CanUseItem` local) y el nuevo pasa a ser el activo en el servidor (`PlaceInWorld` `:204`), con lo que el anterior queda inactivo y `RandomUpdate` lo devora sin soltar nada (`:332-344`); (b) tras picar el altar activo, la promoción (`:127-163`, solo autoridad) no llega a los demás clientes, para los que el altar promovido muestra «DESACTIVADO» y no abre (`:228-238`) hasta que reconectan. En servidor dedicado y SP el registro, la promoción y el re-escaneo al cargar (`:203-226`) funcionan; en clientes MP `OnWorldLoad` vuelve antes de re-escanear (`:211`) y depende de que tML les envíe los datos del mundo.
- Corrección mínima: enviar `ActivoX/ActivoY` por `EcoRed` en `Registrar` y `PromoverSiHaceFalta` (y al conectar), y revalidar la unicidad en el servidor antes de registrar.

### 5. `PlaceInWorld` calcula el origen subiendo UNA fila, aunque su propio comentario dice que el ancla está dos abajo
- Gravedad: MEDIA (sería ALTA si se confirma: el altar activo se destruye sin botín). Confianza: BAJA (depende de qué coordenadas entrega tML; no ejecutado).
- Dónde: `Tiles/AltarDeOfrendasBloque.cs:195-204`.
- Código (`:195-204`):
```csharp
// recibe la tile DEL ANCLA (Origin (0,2)) — el origen queda
// en (i, j-2)… pero la casa VERIFICA mirando el marco real.
...
int ox = i, oy = j;
Tile izq = Framing.GetTileSafely(i - 1, j);
if (izq != null && izq.HasTile && izq.TileType == (ushort)Type) ox = i - 1;
Tile arriba = Framing.GetTileSafely(ox, j - 1);
if (arriba != null && arriba.HasTile && arriba.TileType == (ushort)Type) oy = j - 1;
Systems.AltarUnicoSistema.Registrar(ox, oy);
```
- En la partida: si `PlaceInWorld` recibe la celda del ancla (fila inferior, como afirma el comentario), el registro queda en la fila MEDIA del mueble y la fila superior no es «activa»: hacer clic en la parte alta responde «Este altar está DESACTIVADO» (`:228-237`) y `RandomUpdate` sobre una celda superior entra en la rama del devorador (`:308-309`) y mata las 6 celdas sin ítem (`:342-344`). Si tML entrega la celda superior izquierda, el código es correcto y el comentario es el que está mal. Solo una prueba en partida lo aclara.
- Corrección mínima: subir mientras la celda de arriba sea del mismo tipo (bucle), o usar `TileObjectData.Origin` para derivar el origen.

### 6. La promoción tras picar el altar activo puede re-registrar el propio altar que se está picando
- Gravedad: MEDIA (sería ALTA si se confirma). Confianza: BAJA (orden de `WorldGen.KillTile` no verificado).
- Dónde: `Tiles/AltarDeOfrendasBloque.cs:351-360`, `Systems/AltarUnicoSistema.cs:127-163`.
- Código (`AltarDeOfrendasBloque.cs:353-357`):
```csharp
if (global::AethonMod.Content.Systems.AltarUnicoSistema.EsElActivo(i, j))
{
    global::AethonMod.Content.Systems.AltarUnicoSistema.ActivoX = -1;
    global::AethonMod.Content.Systems.AltarUnicoSistema.ActivoY = -1;
    global::AethonMod.Content.Systems.AltarUnicoSistema.PromoverSiHaceFalta();
}
```
- En la partida: `PromoverSiHaceFalta` re-escanea el mundo en el mismo instante (`:132-159`). Si al llamar a `CanDrop` las otras 5 celdas del mismo mueble siguen puestas, el promocionado es el altar que se acaba de picar; al terminar de romperlo `HayActivo` apunta a aire y todos los demás altares del mundo quedan «inactivos» y son devorados sin soltar nada (`:308-344`) hasta la próxima carga (`OnWorldLoad` `:203-226`). El texto `Mods.AethonMod.Altar.Promovido` anunciaría además una promoción falsa.
- Corrección mínima: diferir la promoción al tick siguiente (`PostUpdateTime` con una marca) en vez de hacerla dentro de `CanDrop`.

### 7. El índice de destinatario `ai[1]` caduca: otro jugador que ocupe la misma ranura es tratado como destinatario
- Gravedad: MEDIA. Confianza: MEDIA (el cuerpo de `LaCaidaSistema.EsElDestinatario`, `:762`, no se leyó).
- Dónde: `NPCs/GrimorioDormido.cs:311-318`, `:323-329`; `Systems/LaCaidaSistema.cs:836-838`.
- Código (`GrimorioDormido.cs:315` y `LaCaidaSistema.cs:836-838`):
```csharp
if ((int)NPC.ai[1] == p.whoAmI && p.active) return true;
...
if (idx >= 0 && (int)libro.ai[1] != idx)
{
    libro.ai[1] = idx;
```
- En la partida: el reconciliador solo refresca `ai[1]` cuando el destinatario original está conectado (`idx >= 0`). Si se desconecta y otro jugador entra en su misma ranura (`whoAmI`), ese jugador pasa a ser «destinatario» por índice: ve el libro, lo oye y obtiene el botón «Extender la mano». La pendiente del original no se borra (`QuitarPendienteDe` usa el nombre del que toma) y el reconciliador le reengendra el libro al volver, así que el original no pierde su grimorio, pero otro jugador recibe un Grimorio del Eterno que no era suyo si la revalidación de la autoridad también acepta el índice.
- Corrección mínima: guardar junto a `ai[1]` el nombre de la pendiente y comparar por nombre en `EsDestinatario`/`DestinatarioVivo`; poner `ai[1] = -1` cuando `idx < 0`.

### 8. En multijugador las bolsas escriben ranuras del inventario sin sincronizarlas
- Gravedad: MEDIA. Confianza: BAJA (no verificado con paquetes).
- Dónde: `Items/Bolsas/BolsaCategoria.cs:62-69` (comentario), `:163-164`; `BolsaDeLaCria.cs:109-110`; `Players/JugadorDePruebas.cs:342-343`; `Systems/RegaloDeEntradaSistema.cs:102-103`.
- Código (`BolsaCategoria.cs:66-68`):
```csharp
// juego los difunde. El guard server viejo cubría un caso que
// no existe.
```
- En la partida: `RightClick` corre solo en el cliente y escribe `inventory[i]` a mano. El comentario da por hecho que «el juego los difunde»; una escritura directa no pasa por `Player.GetItem` ni por `ItemSlot`, que son los que emiten la sincronización de inventario. Si el servidor no se entera, su copia del inventario no contiene el Grimorio entregado por una bolsa y sus comprobaciones de autoridad (`LaCaidaSistema.TieneGrimorio` `:491-500`, `TomarElLibro` `:1021`) permitirían un segundo Grimorio. El mismo comentario (`:168-171`) afirma que `Item.NewItem` no difunde desde clientes, pero la llamada (`:172`) usa el valor por defecto (`noBroadcast: false`).
- Corrección mínima: usar `Player.QuickSpawnItem` (que entrega en 0..49 y sincroniza) o emitir `NetMessage.SendData(MessageID.PlayerInventory, ...)` por cada ranura escrita; confirmar con una prueba en MP.

### 9. La marca «ya recibió su tomo» solo vive en el cliente: en multijugador el tomo se repite
- Gravedad: BAJA. Confianza: ALTA (código).
- Dónde: `Systems/RegaloDeEntradaSistema.cs:55-63`.
- Código (`:59-63`):
```csharp
if (!_tomoEntregado.Contains(p.name))
{
    dioTomo = true;
    _tomoEntregado.Add(p.name);
    Dar(p, ItemID.SpellTome, 1);
}
```
- En la partida: `Entregar` vuelve en servidor dedicado (`:55`), así que el conjunto que el servidor guarda (`SaveWorldData` `:29-33`) nunca recibe el nombre; en MP el Tomo de Hechizos se entrega en cada sesión. Además el nombre se añade antes de `Dar`: si `Dar` falla, la marca queda sin entrega. El resto es correcto (`Dar` usa `< 50` y `QuickSpawnItem` `:98-106`).
- Corrección mínima: mandar el nombre al servidor por `EcoRed` y añadirlo tras entregar.

### 10. La Bolsa de la Cría entrega sin comprobar nada y duplica la Tinta
- Gravedad: BAJA. Confianza: ALTA (código).
- Dónde: `Items/Llamados/BolsaDeLaCria.cs:61-70`, `:39-40`.
- Código (`:61-70`, resumido): `Dar(player, ...AethonMenor()); Dar(player, ...GrimorioMenor()); Dar(player, ...TintaDelCometa());`
- En la partida: `RightClick` da siempre los tres objetos, sin `Tiene`; como la bolsa se vuelve a obtener al reabrir la Bolsa Maestra (`BolsasCategorias.cs:886`), cada apertura duplica la Tinta del Cometa (pila máxima 1) y las mascotas. Las bolsas de categoría, en cambio, no se consumen nunca (`BolsaCategoria.cs:38`) ni cuando no entregan nada.
- Corrección mínima: aplicar la misma comprobación `Tiene` antes de cada `Dar`.

### 11. La marca de «presentación» del libro no llega al servidor desde un cliente
- Gravedad: BAJA. Confianza: MEDIA.
- Dónde: `NPCs/GrimorioDormido.cs:385-389`.
- Código (`:385-388`):
```csharp
if (NPC.ai[3] <= 0f)
{
    NPC.ai[3] = 1f;
    if (Main.netMode != NetmodeID.MultiplayerClient) NPC.netUpdate = true;
```
- En la partida: en un cliente MP `ai[3]` se pone a 1 solo en local; el servidor no se entera y su siguiente `SyncNPC` (solicitado cada 45 ticks, `:263`) lo devuelve a 0, por lo que la presentación se repite en cada conversación. En SP y anfitrión funciona.
- Corrección mínima: pedir al servidor (por `EcoRed`) que marque `ai[3]` al abrir el diálogo.

### 12. El diagnóstico del festín borra también monedas, munición y la papelera
- Gravedad: BAJA. Confianza: MEDIA (solo se leyó la línea; el disparador no está auditado).
- Dónde: `Systems/DiagnosticoFestinSistema.cs:129`.
- Código: `for (int k = 0; k < 59; k++) yo.inventory[k] = new Item();`
- En la partida: el borrado de inventario del diagnóstico se lleva por delante las ranuras 50-58 (monedas, munición, papelera), no solo las 50 ranuras de objetos.
- Corrección mínima: `k < 50`.

### 13. El reloj `ai[0]` es un `float` y deja de avanzar
- Gravedad: BAJA. Confianza: MEDIA.
- Dónde: `NPCs/GrimorioDormido.cs:247`, `:224`.
- Código: `NPC.ai[0] += 1f;` con el pulso `NPC.ai[0] % 30f == 0f`.
- En la partida: a partir de 2^24 (16 777 216 ticks, unas 77 horas de mundo cargado) un `float` ya no puede sumar 1: el reloj se congela, el balanceo se detiene y el pulso de la devoración del doble deja de disparar. El libro es un NPC de pueblo y sus `ai` se guardan con el mundo, así que el tiempo se acumula entre sesiones. Los índices `ai[0..3]` y `localAI[0..2]` usados están dentro de rango y `(int)NPC.ai[1]` se valida contra `Main.maxPlayers` (`:325-328`).
- Corrección mínima: guardar el reloj en un `double`/`int` auxiliar o hacer `ai[0] %= 60` con regularidad.

### 14. Comentarios y textos que no coinciden con el código
- Gravedad: BAJA. Confianza: ALTA (salvo donde se indica).
- Comentario/código:
  - `BolsaCategoria.cs:141-143`: el «slot 58 del cursor» es la papelera (hallazgo 2).
  - `GrimorioDormido.cs:31-32` y `LaCaidaSistema.cs:339`: `ai[1]` se «refresca al reconectar en su propia IA (cada 60 ticks)»; `GrimorioDormido.AI` no contiene ningún código que toque `ai[1]` (lo hace el reconciliador de `LaCaidaSistema.cs:836-838`).
  - `AltarUnicoSistema.cs:28-35` dice que el mapa marca el activo con `ModifyMapEntryName`; `AltarDeOfrendasBloque.cs:150-155` dice que ese hook no existe y usa la sobrecarga con `nameFunc` (`:163-175`).
  - `BolsaDeLaCria.cs:25-26`: «garantizada en cada ENTRADA AL MUNDO» (solo SP, hallazgo 3).
- Localización / textos visibles:
  - `hjson:3201` `JugadorDePruebas.Bolsas`: «dentro van las veinticuatro bolsas de categoría»; `BolsaMaestra.Contenido()` (`BolsasCategorias.cs:865-920`) lista 29, y su propia nota (`:860`) dice «veinticinco».
  - `BolsasCategorias.cs:755` nota de la Bolsa de las Alas: «Once alas»; la lista (`:761-779`) tiene 14.
  - `BolsasCategorias.cs:173`: «Diez formas rúnicas»; la lista (`:178-201`) tiene 11.
  - `BolsasCategorias.cs:426`: «Nueve formas de romper el tejido del mundo»; la lista (`:431-438`) tiene 8.
  - `hjson:405-413` (tooltip y `Abierta` de la Bolsa de la Cría): habla solo de las dos mascotas; la bolsa entrega también la Tinta de la Llegada (`BolsaDeLaCria.cs:70`).
  - `hjson:435`: la Tinta «la Bolsa de la Cría lo trae»; desde la v6.240 también la entrega `RegaloDeEntradaSistema`.
  - `AltarDeOfrendasBloque.cs:167-172`: sin altar registrado todas las copias muestran «(ACTIVO)», y las inactivas muestran «(devorado por el grimorio)» mientras siguen en pie.
  - `BolsaDeAlasPrisma` (cabecera `:752-754` «LAS CINCO DE LA CASA») y `JugadorDePruebas.cs:19` («veintidós alas») frente a las 14 reales.
- Corrección mínima: igualar los números al contenido real y corregir los tres comentarios.

## Lo que está bien

- `RegaloDeEntradaSistema.Dar` (`:96-107`) es el patrón correcto: busca solo en 0..49 y, si no hay hueco, usa `QuickSpawnItem` (cae al suelo, sin pérdida).
- `LaCaidaSistema.TomarElLibro` (`:1008-1024`) corre solo en autoridad, revalida destinatario y posesión del Grimorio y entrega con `QuickSpawnItem`: el libro no se pierde con el inventario lleno.
- `DevorarLibroCaido` (`:1100-1160`) tolera destinatario nulo o desconectado y siempre despide al libro; el disparo de la devoración exige destinatario vivo y no muerto (`GrimorioDormido.cs:226-229`).
- `TintaDelCometa`: en cliente MP delega en el servidor (`:79`), `AtenderPedido` rechaza correr en cliente (`:90`) y `ForzarCaida` cubre los casos «ya espera», «en vuelo» y «ya tiene grimorio» (`LaCaidaSistema.cs:554-575`).
- Los índices de `ai`/`localAI` del Grimorio Dormido están en rango y el índice de jugador se valida antes de usarlo (`GrimorioDormido.cs:325-328`).
- La unicidad del altar se re-escanea al cargar mundos antiguos o con coordenadas muertas (`AltarUnicoSistema.cs:203-226`), y el devorador de altares inactivos corre solo en autoridad y sincroniza las celdas (`AltarDeOfrendasBloque.cs:313, 345-346`).
- Todas las claves `Mods.AethonMod.*` usadas por estos archivos existen en `es-ES_Mods.AethonMod.hjson` (Altar.*, Caida.*, Entrada.Tomo pendiente de confirmar: no apareció en el barrido de hojas).
