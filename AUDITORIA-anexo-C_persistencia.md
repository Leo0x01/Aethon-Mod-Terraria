# C_persistencia.md — Auditoría de persistencia y red (solo lectura)

Repo: `/home/z/my-project/Aethon-Mod-Terraria` · fuentes en `AethonMod/`. Nada se modificó, compiló ni ejecutó.
Todos los hallazgos salen de leer el código; los que dependen de comportamiento de tML en red que no pude ejecutar llevan la confianza rebajada.

## Cobertura

### Pares escritor/lector de `TagCompound` (22 pares: 21 simétricos, 1 asimétrico)

| # | Archivo (ruta bajo `AethonMod/Content/`) | Par | Resultado |
|---|---|---|---|
| 1 | `UI/IUAltarDeOfrendas.cs:1062/1072` | SaveWorldData / LoadWorldData | Simétrico (`altarArma` TagCompound; lee además el legado `altarRelleno`) |
| 2 | `Items/Altar/LibroCorrupto.cs:115/121` | SaveData / LoadData | Simétrico (`recibidoPor` string) |
| 3 | `Players/JugadorDePersistenciaDelEscuadron.cs:81/151` | SaveData / LoadData | Simétrico (5 listas `GetList<int>`) |
| 4 | `Players/JugadorDeFragmentos.cs:1757/1826` | SaveData / LoadData | Simétrico (32 claves, mismos nombres y getters; `devoracionExp` long/GetLong) |
| 5 | `Players/JugadorDeFormaEterna.cs:338/348` | SaveData / LoadData | Simétrico (`fePartes`, `feConvertida`, `feManifestacion`) |
| 6 | `Players/JugadorCazaJefes.cs:227/248` | SaveData / LoadData | **Asimétrico**: lee `eolLegado`, que nunca se escribe (hallazgo 6) |
| 7 | `Players/JugadorDelArbolDeHabilidades.cs:43/55` | SaveData / LoadData | Simétrico (`arbolNiveles`) |
| 8 | `Globals/ArrojadoGlobalItem.cs:254/260` | SaveData / LoadData | Simétrico (`arrojado` bool) |
| 9 | `Globals/ArrojadoGlobalItem.cs:271/277` | NetSend / NetReceive | Simétrico (1 bool) |
| 10 | `Globals/AlmaEternoGlobalItem.cs:882/950` | SaveData / LoadData | Simétrico (32 claves; `almaExp`, `almaOfrendaMonedas`, `bancoMonedas*` long/GetLong; `bancoItems` `t` int + `n` long) |
| 11 | `Globals/AlmaEternoGlobalItem.cs:1071/1127` | NetSend / NetReceive | Simétrico (versión 8; mismo orden y tipo campo por campo; colas con conteo byte) |
| 12 | `Globals/CorruptoGlobalItem.cs:44/64` | SaveData / LoadData | Simétrico (`corrompido` bool) |
| 13 | `Globals/CorruptoGlobalItem.cs:74/79` | NetSend / NetReceive | Simétrico (1 bool) |
| 14 | `Globals/FragmentoDeNivel.cs:356/378` | SaveData / LoadData | Simétrico (`aethonLevel`, `aethonXP` int; `aethonPrimera5` bool) |
| 15 | `Globals/FragmentoDeNivel.cs:271/282` | NetSend / NetReceive | Simétrico (int, int, bool) |
| 16 | `Systems/EsenciasModSistema.cs:96/108` | SaveWorldData / LoadWorldData | Simétrico (`esenciasModDadas` int[5], `esenciasModAvisadas` bool[5]) |
| 17 | `Systems/SubmundoGrimorio.cs:1481/1493` | SaveWorldData / LoadWorldData | Simétrico (`esenciasConsagradasAltar` int, `puertaViva` bool) |
| 18 | `Systems/SistemaDeSincronizacionDeFragmentos.cs:20/25` | NetSend / NetReceive | Vacío / vacío (sin datos; simétrico por omisión) |
| 19 | `Systems/RegaloDeEntradaSistema.cs:29/35` | SaveWorldData / LoadWorldData | Simétrico (`tomoDeEntrada` `GetList<string>`) |
| 20 | `Systems/AltarUnicoSistema.cs:165/174` | SaveWorldData / LoadWorldData | Simétrico (`altarUnicoX/Y` int) |
| 21 | `Systems/LaCaidaSistema.cs:135/162` | SaveWorldData / LoadWorldData | Simétrico (`caidasPendientes` x/y float + jugador; `cayosDelMundo`; `llegoPrimerNpc` bool) |
| 22 | `Systems/MunecoPersistenteSistema.cs:30/49` | SaveWorldData / LoadWorldData | Simétrico (`munecos` x/y int) |

Límite de la revisión: en los pares 4, 10 y 21 el tipo del lado escritor es el del campo; comprobé la declaración solo de `DevoracionExp` (long), `OfrendaMonedas` (long), `OfrendaArma` (bool), `BancoItems`/`BancoItemsCobrado` (`Dictionary<int,long>`), `CaidaPendiente.X/Y` (float), `ResonanceShards`, `CronicaNarrada`, `EsenciasConsumidas` (int). Los demás campos escalares se cotejaron por nombre y getter, no por declaración.

### `EcoRed.cs` (1104 líneas, leído completo): 14 tipos de mensaje, 14 simétricos

`MsgVoz`(3), `MsgHambre`(4), `MsgLatidoXp`(5), `MsgLibro`(6), `MsgCronica`(7), `MsgPedirLibros`(8), `MsgPrepararOleadas`(10), `MsgAmbienteOleada`(12), `MsgCambiarHorario`(13), `MsgTomarCaida`(14, cliente→servidor vacío y servidor→cliente con 1 byte), `MsgForzarCaida`(15), `MsgDevoracion`(16), `MsgTiro`(17). En todos, el lector consume los bytes en el mismo orden y con el mismo tipo que el escritor. Los IDs 9 y 11 están retirados y sin receptor. Los hallazgos de esta parte son de confianza en el remitente, no de formato (1, 4, 5).

### Estáticos de partida (`Content/Systems` y `Content/Globals`)

Revisados los campos `static` mutables listados por grep (unos 130, excluidos const y `readonly` de solo lectura de configuración).

| Estado | Campos |
|---|---|
| Limpiados en `ClearWorld` / `OnWorldUnload` / `Unload` | `LaCaidaSistema` (207-214), `EsenciasModSistema` (122-126), `AtaquesCombinadosSistema` 6 diccionarios (172-180), `AmbienteOleadaSistema` (536-543), `RegaloDeEntradaSistema._tomoEntregado` (24-27), `EcoSistema` (52-64), `GrimorioFuriaSistema` núcleo del festín vía `Terminar()` (1726-1760), `SubmundoGrimorio` (1434-1464), `_munecos` (se limpia al cargar y en `OnWorldLoad`), `_tirosPendientes` (ArrojadoGlobalItem 206-208), listas de `SeleccionGrimorioSistema` |
| Recargados desde el archivo en cada carga | `AltarUnicoSistema.ActivoX/Y` (LoadWorldData 176-177 y `PromoverSiHaceFalta`), `SubmundoGrimorio.EsenciasConsagradas`/`PuertaViva` (1495-1496; fuera de `OnWorldUnload` a propósito, comentario 1466-1470) |
| Sin limpieza entre mundos (hallazgos 7-10) | `OleadaNPC.NochePrestadaActiva` (115), `AtaquesCombinadosSistema._iraAvisoTick` (895), `DespertarGrimorioSistema._ultimoAvisoPuerta/_ultimoAvisoCalma` (552, 556), `GolpeMotor._proyActivo/_npcObjetivo` (87-88), `OleadaHambreMusica._festinVisto/_slotElegido` (38, 42), `JefeInteriorGlobalNPC._selladoObjeto/_selladoNivel` (114-115), `FaucesGlobalNPC._marcas/_marcasEstilo/_cenaActiva/_cenaPortador`, `RegistroSistema._cuentaPorFirma/_anunciado` |
| No comprobado | El final de `Terminar()` (después de la línea 1760): no confirmé que restablezca `_ticksFase`, `_ticksOleada`, `_multDevorador`, `_pendCabeza`, `_jefeOleadaPrevio1/2`, `_ultimoItemEnMano` ni `FaseCliente` y compañía |

### Guardas de red en `Content/Systems`

Leídas una a una las 95 líneas devueltas por el grep de `Main.netMode` / `Main.dedServ`.

## Hallazgos

### 1. Un cliente puede cambiar la hora del mundo en el servidor
- **Gravedad:** MEDIA · **Confianza:** ALTA
- **Dónde:** `AethonMod/Content/Systems/EcoRed.cs:550-558` (ruta de entrada: `SistemaDeSincronizacionDeFragmentos.cs:63-65`)
```cs
if (tipo == MsgCambiarHorario)
{
    bool dia = reader.ReadBoolean();
    double tiempo = reader.ReadDouble();
    byte quien = reader.ReadByte();
    Main.dayTime = dia;
    Main.time = tiempo;
```
- **Qué ocurre:** `Recibir` trata los dos mensajes de difusión del servidor (`MsgCambiarHorario` 13 y `MsgAmbienteOleada` 12) antes de cualquier comprobación de modo de red. El enrutador los pasa a `EcoRed.Recibir` en cualquier máquina. Un cliente que envíe el tipo 13 fija `Main.dayTime` y `Main.time` en el servidor, y la hora nueva se propaga a todos. El tipo 12 desde un cliente escribe `_clienteFestin` en el servidor (sin efecto práctico allí).
- **Corrección mínima:** devolver si `Main.netMode != NetmodeID.MultiplayerClient` en las dos ramas, o ignorar en el servidor todo paquete 12 y 13.

### 2. El tomo de entrada se repite en multijugador y su marca nunca se guarda
- **Gravedad:** MEDIA · **Confianza:** ALTA
- **Dónde:** `AethonMod/Content/Systems/RegaloDeEntradaSistema.cs:55-63`
```cs
if (p == null || !p.active || p.whoAmI != Main.myPlayer || Main.dedServ) return;
...
if (!_tomoEntregado.Contains(p.name))
{
    dioTomo = true;
    _tomoEntregado.Add(p.name);
    Dar(p, ItemID.SpellTome, 1);
}
```
- **Qué ocurre:** el nombre se añade al conjunto estático solo en la máquina del jugador. En un servidor dedicado ese conjunto queda vacío, así que `SaveWorldData` (línea 31) no guarda ningún nombre. Al reconectar, el cliente carga un mundo sin su nombre y recibe otro `Spell Tome` en cada conexión. En servidor con pantalla solo queda registrado el anfitrión. El bastón y la tinta no se duplican porque dependen de si se llevan encima.
- **Corrección mínima:** que el servidor registre el nombre (paquete cliente→servidor al entregar, o entrega decidida por el servidor) antes de guardar el mundo.

### 3. El muñeco de pruebas se duplica en los clientes de multijugador
- **Gravedad:** MEDIA · **Confianza:** MEDIA (no ejecutado)
- **Dónde:** `AethonMod/Content/Systems/MunecoPersistenteSistema.cs:57-65`
```cs
public override void OnWorldLoad()
{
    if (global::AethonMod.Content.Systems.SubmundoGrimorio.Activo) return;
    foreach (TagCompound m in _munecos)
    {
        int quien = NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(),
            (int)m["x"], (int)m["y"],
```
- **Qué ocurre:** `OnWorldLoad` crea el muñeco en todas las máquinas sin mirar `Main.netMode`. El NPC tiene `NPC.netAlways = true` (`NPCs/MunecoNegroNPC.cs:119`), así que el servidor también sincroniza su propia copia. Cada cliente remoto tendría dos muñecos: el local y el del servidor. La copia local reaparece en cada reconexión.
- **Corrección mínima:** saltar el renacer si `Main.netMode == NetmodeID.MultiplayerClient`.

### 4. El servidor cree a ciegas quién arrojó el plato
- **Gravedad:** MEDIA · **Confianza:** ALTA
- **Dónde:** `AethonMod/Content/Systems/EcoRed.cs:567-575` y `Globals/ArrojadoGlobalItem.cs:223-226`
```cs
int quienTiro = reader.ReadByte();
int tipoPlato = reader.ReadInt32();
...
    .MarcarPorRed(quienTiro, tipoPlato, pilaPlato, prefijoPlato, xPlato, yPlato);
```
- **Qué ocurre:** `Recibir` recibe `quienEnvia` (el remitente real) y no lo usa. `MarcarPorRed` toma al tirador del propio paquete y solo exige que ese jugador esté activo; luego marca el ítem del suelo más cercano (hasta 600 px) con el mismo tipo, pila y prefijo. Un cliente modificado puede atribuir el tiro a otro jugador o marcar como "arrojado" un ítem que nadie lanzó, que es lo que lo hace válido para la mesa del Eterno.
- **Corrección mínima:** usar `quienEnvia` como tirador y descartar el paquete si `quienTiro != quienEnvia`.

### 5. El cometa puede pedirse sin llevar la tinta
- **Gravedad:** MEDIA · **Confianza:** MEDIA
- **Dónde:** `AethonMod/Content/Systems/EcoRed.cs:610-617` y `Items/Llamados/TintaDelCometa.cs:86-93`
```cs
else if (tipo == MsgForzarCaida)
{
    Content.Items.Llamados.TintaDelCometa.AtenderPedido(solicitante);
}
```
- **Qué ocurre:** el paquete 15 viaja sin datos y el servidor solo comprueba que el remitente esté activo. `AtenderPedido` llama a `LaCaidaSistema.ForzarCaida(player)` sin verificar que el jugador tenga o esté usando el ítem. Un cliente modificado dispara la caída cuando quiera. No leí `ForzarCaida`; puede que valide algo más.
- **Corrección mínima:** comprobar en el servidor que el remitente porta el ítem antes de llamar a `ForzarCaida`.

### 6. `LegadoEmperatriz` se lee de una clave que nunca se guarda
- **Gravedad:** MEDIA · **Confianza:** ALTA
- **Dónde:** `AethonMod/Content/Players/JugadorCazaJefes.cs:261` (frente a `SaveData`, 227-246)
```cs
LegadoMoonLord = tag.GetBool("mlLegado");
LegadoEmperatriz = tag.GetBool("eolLegado");
```
- **Qué ocurre:** `SaveData` escribe 12 claves y ninguna es `eolLegado`; el único uso del campo fuera de ahí está en la línea 291. Tras cada carga el campo vuelve a `false`. Hoy el efecto está tapado: la línea 291 solo vuelve a conceder el legado si además `VecesEmperatriz == 0`, y ese contador sí se guarda (`eolVeces`). El día que algo ponga ese contador a cero, el punto de legado de la Emperatriz se pierde o se concede dos veces.
- **Corrección mínima:** añadir `tag["eolLegado"] = LegadoEmperatriz;` en `SaveData`.

### 7. `NochePrestadaActiva` no se limpia al cambiar de mundo
- **Gravedad:** BAJA · **Confianza:** MEDIA
- **Dónde:** `AethonMod/Content/Globals/OleadaNPC.cs:115`, `1201`, `951`; `Unload` en 2189-2192 solo desengancha un hook.
```cs
public static bool NochePrestadaActiva;
...
if (_prestaDia) NochePrestadaActiva = true;
```
- **Qué ocurre:** el indicador se enciende al prestar la noche y solo se apaga en la devolución (línea 951). Si se sale del mundo durante el préstamo queda en `true` para el siguiente, que lo lee en `SubmundoGrimorio.cs:1104`. `_prestamoAbierto` (295) arrastra la misma instancia de la ranura anterior.
- **Corrección mínima:** ponerlo a `false` y `_prestamoAbierto = null` en un `OnWorldUnload` (el GlobalNPC no lo tiene).

### 8. Un diccionario de enfriamiento sobrevive al mundo
- **Gravedad:** BAJA · **Confianza:** ALTA
- **Dónde:** `AethonMod/Content/Systems/AtaquesCombinadosSistema.cs:895` frente a `OnWorldUnload`, 172-180
```cs
public override void OnWorldUnload()
{
    _solHasta.Clear();
    _agujeroHasta.Clear();
    _supremoHasta.Clear();
    _iraHasta.Clear();
    _iraColaHasta.Clear();
    _ritualColaHasta.Clear();
}
```
- **Qué ocurre:** se limpian seis diccionarios y no `_iraAvisoTick`. Un aviso de la Ira ya mostrado en un mundo no vuelve a mostrarse en el siguiente hasta pasar el plazo.
- **Corrección mínima:** añadir `_iraAvisoTick.Clear();` a ese método.

### 9. Dos diccionarios de avisos por jugador nunca se vacían
- **Gravedad:** BAJA · **Confianza:** MEDIA
- **Dónde:** `AethonMod/Content/Systems/DespertarGrimorioSistema.cs:552` y `556`
```cs
private static readonly Dictionary<int, ulong> _ultimoAvisoPuerta = new Dictionary<int, ulong>();
private static readonly Dictionary<int, ulong> _ultimoAvisoCalma = new Dictionary<int, ulong>();
```
- **Qué ocurre:** el grep no encuentra ningún `Clear` ni `Remove` sobre ellos. Guardan el tick del último aviso por número de jugador, así que en un mundo nuevo la misma ranura hereda el plazo del anterior. Como los ticks siguen creciendo, el efecto es que un aviso se retrasa.
- **Corrección mínima:** vaciarlos en `OnWorldUnload`.

### 10. Otros estáticos de partida sin limpieza
- **Gravedad:** BAJA · **Confianza:** MEDIA (BAJA para `JefeInteriorGlobalNPC`)
- **Dónde y qué:**
  - `Systems/GolpeMotor.cs:87-88`: `_proyActivo` y `_npcObjetivo` son números de ranura de un proyectil y un NPC. `HayGolpeEnCurso` puede dar cierto en el mundo siguiente con entidades que no son las del golpe.
  - `Systems/OleadaHambreMusica.cs:38`: `_festinVisto` no se restablece; la primera lectura de un mundo nuevo parte del estado del anterior.
  - `Globals/JefeInteriorGlobalNPC.cs:114-115`: `_selladoObjeto` (array de NPC) y `_selladoNivel` no se reasignan ni se borran; conservan referencias de NPC del mundo anterior.
- **Corrección mínima:** restablecerlos en `OnWorldUnload`.

### 11. El anfitrión puede recibir dos veces la sensación del pacto
- **Gravedad:** BAJA · **Confianza:** BAJA
- **Dónde:** `AethonMod/Content/Systems/LaCaidaSistema.cs:1076-1080` y `EcoRed.cs:1085-1096`
```cs
EcoRed.OtorgarCaida(p);
// EL HOST tiene pantalla propia (la dádiva por cable no
// vuelve a él: ...
if (!Main.dedServ) SensacionDelPacto(p);
```
- **Qué ocurre:** el comentario dice que la dádiva por red no vuelve al anfitrión, pero `EnviarPaquete` se la entrega en local desde la versión 6.50.1 y `RecibirDadiva` la aplica. Además se llama a `SensacionDelPacto`. No leí `RecibirDadiva`; si también reproduce sonido y partículas, el anfitrión lo oye dos veces.
- **Corrección mínima:** dejar una sola vía (la entrega local o la llamada directa).

### 12. Clave sin lector y escritura de reserva en `NetSend`
- **Gravedad:** BAJA · **Confianza:** ALTA
- **Dónde:** `Players/JugadorDeFragmentos.cs:1796`, `Globals/ArrojadoGlobalItem.cs:273-274`, `Globals/AlmaEternoGlobalItem.cs:1124`
```cs
try { writer.Write(DelJugador); }
catch { writer.Write(false); }
```
```cs
catch { writer.Write((byte)0); }
```
- **Qué ocurre:** `devoracionV2` se escribe y no se lee (es un marcador; inofensivo). En los dos `NetSend`, si una escritura fallara a mitad de camino, el `catch` añadiría un byte extra y el lector quedaría desalineado para el resto del ítem. Hoy los cuerpos solo escriben escalares, así que es teórico.
- **Corrección mínima:** en el `catch`, no escribir nada más, o reiniciar el paquete.

### 13. Tres campos del alma se guardan en disco pero no viajan por red
- **Gravedad:** BAJA · **Confianza:** MEDIA
- **Dónde:** `Globals/AlmaEternoGlobalItem.cs:889`, `891`, `898` (ninguno aparece en `NetSend`, 1075-1122)
```cs
tag["almaManifestacion"] = ManifestacionVivida;
if (SombraCuarentenaRestante > 0) tag["almaSombraCuarentena"] = SombraCuarentenaRestante;
if (SombrasGastadas > 0) tag["almaSombrasGastadas"] = SombrasGastadas;
```
- **Qué ocurre:** sin servidor con personaje guardado, el servidor construye su copia del libro desde `NetReceive`, que no trae `ManifestacionVivida`, `SombraCuarentenaRestante` ni `SombrasGastadas`. En su copia valen cero. No comprobé qué decisiones toma el servidor con esos tres campos.
- **Corrección mínima:** añadirlos al final de `NetSend`/`NetReceive` subiendo la versión a 9.

## Riesgos que no pude confirmar

- **`UI/IUAltarDeOfrendas.cs` (ofrenda física `_arma` en multijugador), gravedad potencial ALTA, confianza BAJA.** `_arma` es un estático por máquina y lo guarda `SaveWorldData` (líneas 1062-1068), que solo corre en el servidor. No leí cómo la interfaz de un cliente remoto comunica la ofrenda al servidor. Si no hay sincronización, una ofrenda depositada por un cliente remoto no llega al archivo del mundo y desaparece al reconectar.
- **`Players/JugadorDeFragmentos.cs:1905-1917` (migración del legado), confianza BAJA.** Los campos antiguos (`nivelDespertar`, `devoracionPoder`, etc.) se siguen escribiendo en cada guardado, y al cargar cualquiera mayor que cero activa `AlmaLegacyPendiente`. No leí la migración: si no los pone a cero tras traspasarlos, el traspaso se repite en cada inicio de sesión.
- **Fin de `GrimorioFuriaSistema.Terminar()` (después de la línea 1760).** No confirmé que restablezca el resto de estáticos del festín.

## Lo que está bien

- Los 22 pares de `TagCompound` usan los mismos nombres de clave y los mismos getters en ambos lados (salvo `eolLegado`); no hay ninguna clave leída con un tipo distinto al escrito, así que ninguna carga de guardado lanza excepción por tipo.
- Las claves ausentes en guardados antiguos tienen valor por defecto (`ContainsKey`, `GetList` vacío, topes con `Math.Clamp`), y `LoadWorldData` reinicia el estado antes de leer en `SubmundoGrimorio`, `AltarUnicoSistema`, `LaCaidaSistema` y `MunecoPersistenteSistema`.
- Los 14 mensajes de `EcoRed` son simétricos en orden y tipo; las listas van precedidas de un conteo de un byte (máximo 255) y todo el lector va dentro de un `try/catch` que registra el fallo.
- El filtro de destinatario por `whoAmI` impide que un cliente aplique la voz, el hambre o los libros de otro jugador, y la entrega local al anfitrión usa el mismo formato del cable.
- Los libros y la crónica se combinan sin degradar (`MsgLibro`, `MsgCronica`): el cliente conserva el nivel y la lista más ricos.
- Las guardas revisadas dejan en el servidor lo que es del servidor: botín (`EsenciasModSistema.cs:58`), festín (`GrimorioFuriaSistema.cs:549`, `971`), pulso de esencias (`DespertarGrimorioSistema.cs:91`), promoción del altar (`AltarUnicoSistema.cs:129`) y ambiente de oleada (`AmbienteOleadaSistema.cs:147`).
- Las guardas con `Main.dedServ` que leí protegen solo dibujo, sonido y polvo (`LaCaidaSistema.cs:1080`, `1132`; `EscuadronUtil.cs:97`; `GrimorioFuriaSistema.cs:661`, `1699`; `DespertarGrimorioSistema.cs:650`). El robo de vida de `EscalaDeArmas.cs:322-323` solo sana al jugador local, que es lo correcto.
- El interior (`SubmundoGrimorio`) guarda el mundo real en disco antes de llamar a `SystemLoader.OnWorldUnload()` (líneas 486-487) y bloquea su propio guardado, así que los estáticos que ese gancho borra se recuperan del archivo al volver.
