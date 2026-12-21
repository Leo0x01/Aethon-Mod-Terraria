# Auditoría B — Grimorio del Eterno y sus sistemas

Repo: `/home/z/my-project/Aethon-Mod-Terraria` (fuentes en `AethonMod/`). Solo lectura: no se modificó ningún archivo del repo, no se compiló ni se ejecutó el juego. Las rutas de abajo son relativas a `AethonMod/Content/`.

## Cobertura

Leídos completos, línea a línea (13 archivos, 13 368 líneas):

| Archivo | Líneas |
| --- | --- |
| `Weapons/GrimorioEterno.cs` | 2305 |
| `Systems/DespertarGrimorio.cs` | 1711 |
| `Systems/DespertarGrimorioSistema.cs` | 1462 |
| `Systems/SubmundoGrimorio.cs` | 2028 |
| `Systems/EscalaDeArmas.cs` | 572 |
| `Weapons/Investigaciones/ArsenalDelGrimorio.cs` | 512 |
| `Systems/AltarUnicoSistema.cs` | 230 |
| `Items/EsenciaHambre.cs` | 89 |
| `Items/EstrellaFugazConsagrada.cs` | 201 |
| `Systems/OleadaHambreMusica.cs` | 85 |
| `Players/JugadorDeFragmentos.cs` | 1922 |
| `Weapons/GrimorioHambrientoNervioso.cs` (referencia, clase base) | 993 |
| `Globals/AlmaEternoGlobalItem.cs` (referencia, estado por copia) | 1258 |

Leídos por muestreo (rangos concretos, no completos): `Weapons/GrimorioHambriento.cs` (585-640), `Globals/FragmentoDeNivel.cs`, `Globals/GlobalNPCDeExperiencia.cs` (84-222), `Globals/FaucesGlobalNPC.cs`, `Globals/CorruptoGlobalItem.cs` (84-130), `Systems/EcoRed.cs` (paquetes `MsgHambre`, `MsgLibro`, `MsgLatidoXp`, `MsgDevoracion` y sus receptores), `Projectiles/Nervioso/GrimorioNerviosoFlotante.cs` (160-235, 630-800), `Projectiles/Nervioso/SombraPaginaEterno.cs`, `Projectiles/Nervioso/SombraPaginaCaza.cs`, `Projectiles/Sombras/SombraPaginaProyectil.cs` (625-672), `Projectiles/Grimorio/EstrellaGrimorioProyectil.cs`, `Items/Altar/AltarDeOfrendas.cs`, `Tiles/AltarDeOfrendasBloque.cs`, `Systems/LaCaidaSistema.cs`, `Items/Llamados/MundoInteriorEterno.cs`, `Items/Llamados/EcoDelDespertar.cs`, `Players/JugadorDePruebas.cs`, `Buffs/EstadoMundoInterior.cs`, `Items/PaqueteDeEstrellas.cs` y `Localization/es-ES_Mods.AethonMod.hjson`.

Comprobaciones con script (solo lectura, fuera del repo): `/home/z/my-project/scripts/audit_loc_keys.py` (claves de localización) y `/home/z/my-project/scripts/audit_grimorio_cifras.py` (cifras recalculadas).

No verificado: no pude consultar el código fuente de tModLoader, así que no está comprobado si llama a `ModSystem.OnWorldUnload` al «guardar y salir» ni si entrega los datos de mundo (`LoadWorldData`) a los clientes multijugador. Los hallazgos que dependen de eso llevan confianza BAJA o MEDIA y lo dicen.

## Hallazgos

Recuento: ALTA 0 · MEDIA 11 · BAJA 13.

No hay hallazgos ALTA: no encontré nada que rompa la progresión de forma irreversible ni que pierda datos guardados de manera demostrable.

### MEDIA

#### 1. El hambre del libro es un estático por proceso: no se guarda, se comparte entre copias y jugadores, y en servidor dedicado no avanza

Gravedad MEDIA · Confianza ALTA en el código, MEDIA en el impacto multijugador.

`Weapons/GrimorioEterno.cs:88` y `102-105`

```csharp
private static readonly EstadoGrimorio _estadoEterno = new EstadoGrimorio
    TasaHambre = 1f / 216000f,
};
protected override EstadoGrimorio Estado => _estadoEterno;
internal static EstadoGrimorio EstadoEterno => _estadoEterno;
```

`Weapons/GrimorioHambriento.cs:606-616`

```csharp
public override void UpdateInventory(Player player)
{
    if (Main.netMode == NetmodeID.Server)
        return;                       // el servidor no anima ojos
    if (player.whoAmI != Main.myPlayer)
        return;                       // solo el dueño local del libro
    ...
    Estado.Paso();
```

Qué pasa:
- `Hambre` vive en un único objeto estático del mod. No se escribe en ningún `TagCompound` (ni en el ítem, ni en `JugadorDeFragmentos.SaveData`, líneas 1757-1824, ni en el mundo). Todas las copias del grimorio y todos los jugadores del mismo proceso leen el mismo porcentaje.
- Su reloj solo anda en la máquina del jugador que lo lleva. En un servidor dedicado la copia del servidor nunca sube con el tiempo: solo cambia por bajas (−1 % por criatura, −10 % por jefe), estatuas y `EsenciaHambre`.
- `EcoRed.SincronizarHambre` (`Systems/EcoRed.cs:234-266`) manda momentos, ticks, fase y puntos de la oleada, pero no ese porcentaje. En la autoridad de un servidor dedicado `PorcientoHambreDelLibro()` (`Players/JugadorDeFragmentos.cs:481-491`) cae a `MomentosHambre * 10`, mientras cada cliente pinta en su barra su propio estático. Un jugador con «invitar amigos» y un jugador en servidor dedicado ven reglas distintas.
- `Items/EsenciaHambre.cs:62` devuelve `null` en cliente multijugador y en el servidor solo modifica el estático del servidor (líneas 66-67). El comentario de la línea 79 («la barra, YA») no se cumple: el paquete no lleva ese valor.
- `MomentosHambre` y `TicksSinMatar`, el reloj que decide la oleada, tampoco se guardan: salir del mundo y volver a entrar los pone a cero.

Cómo provocarlo: en un jugador, llevar el libro al 60 % de hambre, guardar y salir, y volver a entrar: los momentos empiezan de nuevo en 0. En servidor dedicado, conectarse y esperar: la barra del servidor no se mueve.

Arreglo mínimo (no aplicado): guardar el hambre por copia en `AlmaEternoGlobalItem` (o por jugador en `JugadorDeFragmentos`), avanzarlo en la autoridad y añadirlo a `SincronizarHambre`; guardar `MomentosHambre` y `TicksSinMatar` en `SaveData`/`LoadData`.

#### 2. Dos relojes desacoplados: la oleada se abre por los momentos, pero la probabilidad sale del porcentaje del libro

Gravedad MEDIA · Confianza ALTA.

`Players/JugadorDeFragmentos.cs:485-490`

```csharp
if (eterno != null && eterno.Hambre > 0f)
    return (int)Math.Min(100f, MathF.Floor(eterno.Hambre * 100f));
...
return Math.Min(100, MomentosHambre * 10);
```

`Players/JugadorDeFragmentos.cs:1211`, `1487` y `1494-1496`

```csharp
if (MomentosHambre >= MomentosParaFuria) {      // 1487; MomentosParaFuria = 9 (527)
...
TicksSinMatar = 0;                              // 1494
bool cambio = MomentosHambre != 0;
MomentosHambre = 0;                             // 1496
```

Qué pasa: la puerta es `MomentosHambre >= 9` y el dado tira con `PorcientoHambreDelLibro()` (líneas 1233-1245 y 1272-1278). Una baja que «cuenta» pone los momentos a cero, pero el libro solo baja un 1 % (`CambioHambrePorPresa`, `Weapons/GrimorioEterno.cs:169`). El libro puede mostrar 90-100 % de hambre, con ojo rojo, durante los 54 minutos que tardan en volver los nueve momentos (9 × 360 s) sin que pueda salir ninguna oleada. Al revés, con el estático recién creado el libro está a 0 % y la oleada salta al noveno momento con un 10 %. El comentario de las líneas 1174-1177 («calzadas al mismo reloj») no se cumple.

Cómo provocarlo: en un jugador, con nivel 25 o más, libro al 95 % y nueve momentos, matar un limo: la barra sigue en 94 % y no hay oleada en 54 minutos.

Arreglo mínimo (no aplicado): usar un solo reloj. O el porcentaje se deriva de los momentos, o la autoridad alinea el estático del libro con los momentos.

#### 3. Las puertas de jefe 105, 109 y 115 dicen Duque Fishron ×4, Gólem ×3 y Duque Fishron ×5, pero se pagan con muertes del Señor de la Luna

Gravedad MEDIA · Confianza ALTA.

`Systems/DespertarGrimorio.cs:1522`, `1524`, `1526` y `1529`

```csharp
new JefeDelCamino(101,"Mods.AethonMod.Despertar.JefeSenorDeLaLuna",   NPCID.MoonLordCore, 8, 1),
new JefeDelCamino(105,"Mods.AethonMod.Despertar.JefeDuqueFishron",    NPCID.DukeFishron, 4, 1),
new JefeDelCamino(109,"Mods.AethonMod.Despertar.JefeGolem",           NPCID.Golem,       3, 1),
new JefeDelCamino(115,"Mods.AethonMod.Despertar.JefeDuqueFishron",    NPCID.DukeFishron, 5, 1),
```

`Systems/DespertarGrimorio.cs:1611-1612`

```csharp
case 1:  // Moon Lord (las repetidas de la 63 a la 99)
    return cazador.VecesMoonLord >= j.Value.Veces;
```

`Weapons/GrimorioEterno.cs:2135-2138`

```csharp
int lleva = jefePeldaño.Value.Contador == 1
    ? (cazadorJ?.VecesMoonLord ?? 0)
    : jefePeldaño.Value.Contador == 2
        ? (cazadorJ?.VecesEmperatriz ?? 0) : 0;
```

Qué pasa: el quinto dato de cada fila (`Contador = 1`) hace que `JefeYaCaido` mire `VecesMoonLord`. Los peldaños 105, 109 y 115 se superan con 4, 3 y 5 Señores de la Luna, cifras ya cumplidas al llegar ahí (el peldaño 101 pide 8). Ni Fishron ni el Gólem hacen falta. El tooltip muestra esa misma cuenta debajo del nombre del otro jefe.

Cómo provocarlo: llegar al Despertar 104 con ocho Señores de la Luna y ningún Gólem ni Fishron muerto: los peldaños 105 a 115 se pagan solos.

Arreglo mínimo (no aplicado): dar a Fishron y al Gólem su propio contador y su `case` en `JefeYaCaido`, o cambiar las tres filas a `NPCID.MoonLordCore` con la cuenta que se quiera.

#### 4. `BonusDano`: el tramo 113-120 no da +10 % por nivel; al 120 son +180 %, no +228 %

Gravedad MEDIA · Confianza ALTA.

`Systems/DespertarGrimorio.cs:69`, `91` y `143-147`

```csharp
public const int NivelMax = 120;              // 69
public const int NivelManifestacion = 120;    // 91
...
int forma = Math.Min(n, NivelManifestacion) - NivelCaza;      // 101-112
if (forma > 0) acumulado += forma * 0.04f;
int extra = Math.Max(0, n - NivelManifestacion);              // 113-120
if (extra > 0) acumulado += extra * 0.10f;
```

Qué pasa: `n` se acota a `NivelMax` (línea 138), que es igual a `NivelManifestacion`, así que `extra` siempre vale 0. Los niveles 113 a 120 suman +4 % cada uno. El comentario de las líneas 134-135 y el de `Systems/DespertarGrimorio.cs:1693-1695` dicen +10 % y un total de +228 %; el código da 100 % + 48 % + 32 % = +180 %.

La misma rama muerta está en los costes. En `MonedasPara` (líneas 552-554) y `EsenciasPara` (líneas 571-573) el multiplicador `n > NivelManifestacion ? 1.20 : 1.10` nunca toma 1.20: el nivel 120 cuesta 2,14 veces el 112, no las 4,30 veces que dice el comentario de las líneas 549-550.

Cómo provocarlo: mirar el tooltip del libro con Despertar 120.

Arreglo mínimo (no aplicado): decidir cuál es la regla. Si la forma termina en 112, `NivelManifestacion` debe valer 112; si no, hay que reescribir el tramo y los comentarios.

#### 5. El tooltip promete «N pareja(s)… (2N orbes) por disparo» y «+1 bolt extra», pero `Shoot` crea una sola estrella

Gravedad MEDIA · Confianza ALTA.

`Weapons/GrimorioEterno.cs:1657` y `1689-1690`

```csharp
int totalPares = 1 + EscalaDeArmas.ExtraProjectiles(sl.Level);
...
$"[c/55AAFF:{totalPares} pareja(s) día/noche por disparo ({totalPares * 2} orbes)]"
```

`Systems/EscalaDeArmas.cs:338-342` y `470-471`

```csharp
public static int ExtraProjectiles(int level)
{
    if (level < 3) return 0;
    return level / 3;
}
...
if (milestone % 3 == 0) // nivel 15, 30, 45...
    rewards.Add("+1 bolt extra");
```

Qué pasa: `ExtraProjectiles` solo se usa en el tooltip (el comentario de `Systems/EscalaDeArmas.cs:476` dice «usado en Shoot»). `Shoot` crea un único proyectil (`Weapons/GrimorioEterno.cs:1237-1238`; el comentario de la línea 1218 dice «una por disparo»). Con nivel de libro 30 el tooltip dice «11 parejas (22 orbes) por disparo»; con 120, «41 parejas (82 orbes)». La lista de recompensas del siguiente hito anuncia «+1 bolt extra» en los niveles 15, 30, 45… y no existe.

Cómo provocarlo: pasar el ratón por el libro con nivel 30 o con nivel de fragmento 15.

Arreglo mínimo (no aplicado): quitar la línea del tooltip y la recompensa, o crear los proyectiles extra en `Shoot`.

#### 6. Multijugador: la experiencia se abona a todas las copias (slots 0-57) pero solo se sincronizan las de la barra rápida (0-9)

Gravedad MEDIA · Confianza MEDIA.

`Globals/GlobalNPCDeExperiencia.cs:168`

```csharp
for (int i = 0; i < 58; i++)
```

`Systems/EcoRed.cs:336` y `346` (emisión), `753` y `704` (recepción)

```csharp
for (int i = 0; i < 10; i++)
...
if (slot >= 10) continue;   // 753
if (slot < 10)              // 704
```

Qué pasa: en la autoridad cada copia del grimorio en los slots 0 a 57 recibe experiencia y nivel. El cliente solo recibe nivel y experiencia de las copias en los slots 0 a 9 (`MsgLibro` y `MsgLatidoXp`). Un grimorio guardado en el inventario profundo sube en el servidor sin que el cliente lo vea: tooltip y estadísticas desactualizados. Si el jugador sale de un servidor sin guardar personajes en el servidor antes de pasarlo a la barra rápida, su copia local guarda el nivel antiguo y pierde los niveles ganados. Esa pérdida tiene confianza MEDIA porque depende de cómo el juego trata a los jugadores en ese modo.

Arreglo mínimo (no aplicado): recorrer 0-57 en `SincronizarLibros` y aceptar `slot < 58` en los receptores; o abonar experiencia solo en 0-9, si esa es la regla (el comentario de `Players/JugadorDeFragmentos.cs:565-567` dice «barra rápida (slots 0–9)»).

#### 7. `if (nivel >= 19)` sin cuerpo: la sincronización del Despertar solo se envía a partir del nivel 19

Gravedad MEDIA · Confianza ALTA en el código, MEDIA en el impacto.

`Systems/DespertarGrimorioSistema.cs:965-969`

```csharp
if (nivel >= 19)   // v6.183: la víspera se repite mientras la llave falte

// EL NUEVO NIVEL CAMINA (el daño del portador lo lee su
// máquina — el paquete del festín lleva el despertar).
EcoRed.SincronizarDevoracion(p);
```

Qué pasa: el `if` se quedó sin instrucciones y la llamada siguiente, que es el único paquete que lleva `nivelDespertar`, ha quedado dentro. En multijugador, al subir del 1 al 18 el cliente del portador no recibe el nivel nuevo hasta que otro suceso vuelva a enviar ese paquete.

Cómo provocarlo: en multijugador, subir el Despertar de 5 a 6 con ofrendas y mirar el tooltip en el cliente.

Arreglo mínimo (no aplicado): borrar la línea 965 y su comentario.

#### 8. La caza propia del grimorio no existe en servidor dedicado

Gravedad MEDIA · Confianza ALTA en el código.

`Weapons/GrimorioHambrientoNervioso.cs:568-571` y `600-601`

```csharp
bool local = player.whoAmI == Main.myPlayer &&
    (Main.netMode != NetmodeID.Server || !Main.dedServ);
if (!local)
    return;
...
if (Main.netMode == NetmodeID.MultiplayerClient)
    return;
```

Qué pasa: la caza exige que el libro esté en la máquina local y que esa máquina no sea cliente. Solo ocurre en un jugador y en el anfitrión de una partida con invitados. En un servidor dedicado nadie cumple la condición. Además el umbral de hambre (`h >= 0.20f`) lee el estático que solo avanza en la máquina local (hallazgo 1), así que en el servidor nunca llega al 20 % por el paso del tiempo.

Cómo provocarlo: entrar a un servidor dedicado con el libro y esperar: nunca sale el espíritu de caza.

Arreglo mínimo (no aplicado): ejecutar `PasoCaza` en la autoridad con un hambre guardado por jugador o por copia.

#### 9. El barrido de la Manifestación usa la cámara de la autoridad

Gravedad MEDIA · Confianza MEDIA.

`Systems/DespertarGrimorioSistema.cs:987` y `1000-1003`

```csharp
if (Main.netMode == NetmodeID.MultiplayerClient) return;
...
int x0 = (int)(Main.screenPosition.X / 16f) - 4;
int y0 = (int)(Main.screenPosition.Y / 16f) - 4;
int x1 = (int)((Main.screenPosition.X + Main.screenWidth) / 16f) + 4;
int y1 = (int)((Main.screenPosition.Y + Main.screenHeight) / 16f) + 4;
```

Qué pasa: la función sale en el cliente y después calcula el rectángulo con la posición y el tamaño de la pantalla. En un servidor dedicado esos valores no son la vista de nadie; en una partida con invitados son la vista del anfitrión. La zona que mata «todo lo VIVO en el rectángulo de la cámara» (comentario de las líneas 998-999) no es la pantalla del portador.

Cómo provocarlo: subir al Despertar 112 en un servidor dedicado, lejos de donde estaba la cámara del servidor.

Arreglo mínimo (no aplicado): calcular el rectángulo desde `p.Center` con un tamaño fijo.

#### 10. Multijugador: las coordenadas del altar activo no viajan; un cliente sin datos puede colocar un segundo altar y el primero es devorado

Gravedad MEDIA · Confianza MEDIA.

`Systems/AltarUnicoSistema.cs:89-91`, `211`

```csharp
public static void Registrar(int i, int j)
{
    ActivoX = i;
    ActivoY = j;
...
if (Main.netMode == NetmodeID.MultiplayerClient) return;   // OnWorldLoad
```

`Tiles/AltarDeOfrendasBloque.cs:204` y `306-309`

```csharp
Systems.AltarUnicoSistema.Registrar(ox, oy);
...
if (!global::AethonMod.Content.Systems.AltarUnicoSistema.HayActivo) return;
if (global::AethonMod.Content.Systems.AltarUnicoSistema.EsElActivo(i, j)) return;
```

Qué pasa: `ActivoX` y `ActivoY` solo se enteran de quien coloca el altar (`PlaceInWorld`, el jugador que lo pone y el servidor), de los datos del mundo al cargar y de `OnWorldLoad`, que sale en cuanto es cliente. No existe un paquete que las reparta. Un cliente con `HayActivo == false` pasa el bloqueo de `Items/Altar/AltarDeOfrendas.cs:52-54` y coloca otro altar; el servidor lo registra y su `RandomUpdate` devora el anterior sin soltar el ítem. La confianza es MEDIA porque no está comprobado si tModLoader entrega los datos de mundo a los clientes.

Arreglo mínimo (no aplicado): enviar `ActivoX` y `ActivoY` a todos al entrar y dentro de `Registrar`.

#### 11. Multijugador con la bolsa llena: la «vuelta a casa» del libro crea un ítem fantasma en cada cliente

Gravedad MEDIA · Confianza MEDIA.

`Globals/AlmaEternoGlobalItem.cs:650-656`

```csharp
libre = 10 + Main.rand.Next(40);
Item sacado = p.inventory[libre].Clone();
...
int caido = Item.NewItem(p.GetSource_Misc("LazoDelEterno"),
    p.Center, sacado, noBroadcast: false);
if (Main.netMode == NetmodeID.Server && caido >= 0)
    NetMessage.SendData(MessageID.SyncItem, -1, -1, null, caido);
```

Qué pasa: `PostUpdate(Item)` (línea 580) corre en todas las máquinas sin distinguir el modo de red. Al llegar al jugador, cada máquina elige un slot distinto al azar y crea el ítem expulsado sin comprobar si es servidor (solo el envío está protegido). En cada cliente nace un ítem local que el servidor no conoce y que desaparece al recargar, y el slot que el cliente sobrescribe no coincide con el del servidor.

Cómo provocarlo: en multijugador, con los 50 slots ocupados, soltar el grimorio y esperar cinco segundos.

Arreglo mínimo (no aplicado): hacer el bloque entero solo en servidor o en un jugador, y en cliente limitarse a dibujar el efecto.

### BAJA

#### 12. El tooltip dice «tope +100 sin sostener» y el código no aplica ese tope

Confianza ALTA. `Weapons/GrimorioEterno.cs:1677-1680` frente a `Players/JugadorDeFragmentos.cs:780-783`:

```csharp
int bonusVida = (int)(EscalaDeArmas.BonusLife(nivel) * factor);
int bonusMana = (int)(EscalaDeArmas.BonusMana(nivel) * factor);
```

Guardado, el libro da el 25 % del bono y no hay un tope de +100. Al nivel 120 el bono completo es +30 de maná y +12 de vida (7 y 3 en la bolsa). Arreglo: cambiar el texto del tooltip.

#### 13. Despertar 120: la tabla dice «Aethon ×2» y la puerta pide uno

Confianza ALTA. `Systems/DespertarGrimorio.cs:1532` declara `MiniAethon(), 2, 3`; `JefeYaCaido` (líneas 1615-1618) exige `VecesAethon >= 1 && VecesMoonLord >= 10 && VecesEmperatriz >= 5`. Arreglo: poner `1` en la tabla.

#### 14. La generación del interior no comprueba si se colocó el pilar de salida

Confianza ALTA en el código, BAJA en el efecto. `Systems/SubmundoGrimorio.cs:1004-1005` llama a `WorldGen.PlaceObject(PlazaX, LlanoY - 1, ..., false, 0)` dentro de un `try` y no mira si devuelve `false`. Si falla, el interior queda sin su pilar de salida, y dentro el guardado está bloqueado (`BloquearGuardado`, línea 350). Arreglo: reintentar la colocación o comprobar el resultado.

#### 15. `ServirLaMesa` se traga cualquier excepción

Confianza ALTA. `Systems/DespertarGrimorioSistema.cs:452`: `catch { return false; }`. Si algo falla a mitad de la ofrenda no queda rastro; el resto del mod usa `RegistroSistema.Fallo`. Arreglo: registrar la excepción como en la línea 971.

#### 16. Dos comprobaciones de maná distintas para el mismo disparo

Confianza MEDIA. `Weapons/GrimorioEterno.cs:849-852` multiplica el coste por `1f + PeldanoDe(level).Mana`; las líneas 1005 y 1038 comparan con `EscalaDeArmas.MinionManaCost(level)` sin ese multiplicador. Con una reforja que encarece el maná, las dos puertas no coinciden. Arreglo: usar el mismo coste en los tres sitios.

#### 17. `SubmundoGrimorio` no redefine `ClearWorld`

Confianza BAJA. `Activo` y `Transicion` se ponen a `false` en las líneas 290-291, en `Unload` (325-331), en la salida normal (906-907) y en `OnWorldUnload` (1434-1454). Si tModLoader no llama a `OnWorldUnload` al guardar y salir, el mundo siguiente hereda `Activo = true` y el guardado queda bloqueado (línea 350). No pude comprobar el orden de tModLoader. Arreglo: añadir `ClearWorld` con el mismo reinicio.

#### 18. El kit de pruebas no tiene interruptor

Confianza ALTA.
- `Items/Llamados/EcoDelDespertar.cs:96-105` sube uno o diez niveles de Despertar sin cobrar ofrendas y lo entrega `Players/JugadorDePruebas.cs:277-278`, que solo se limita a un jugador (línea 230), sin opción de configuración.
- `Players/JugadorDeFragmentos.cs:1571` (`EntregarRegaloDePruebas`) regala en cada entrada `MundoInteriorEterno` (línea 1693; es la puerta que se fabrica en el altar con 1000 esencias, `Items/Llamados/MundoInteriorEterno.cs:140-142`) y `BolsaSuperforja` (línea 1702) si no se llevan encima. `YaLoTiene` (línea 1724) solo mira inventario, armadura y adornos: guardado en un cofre se vuelve a entregar, también en multijugador.

Arreglo: una opción de configuración o un interruptor de depuración.

#### 19. La migración borra los datos heredados del jugador aunque el heredero no esté «virgen»

Confianza ALTA. `Players/JugadorDeFragmentos.cs:1049-1050` copia al grimorio solo si `NivelDespertar == 0 && DevoracionPoder == 0 && DevoracionExp == 0`, pero las líneas 1086-1091 ponen a cero los campos del jugador en cualquier caso. Con un grimorio ya usado, ese progreso heredado se pierde. Arreglo: borrar solo cuando la copia se hizo.

#### 20. `AlmaEternoGlobalItem.NetSend` escribe un byte suelto si falla

Confianza ALTA. `Globals/AlmaEternoGlobalItem.cs:1124`: `catch { writer.Write((byte)0); }`. El receptor lee en otro orden y el paquete queda desalineado. Arreglo: escribir una versión válida con valores vacíos.

#### 21. Rendimiento: `PromoverSiHaceFalta` recorre el mundo entero

Confianza ALTA. `Systems/AltarUnicoSistema.cs:133-135` anida dos bucles sobre todas las columnas y filas. En un mundo grande son 4196 × 2388 = 10 020 048 celdas al cargar el mundo si faltan las coordenadas o el altar murió. Es un tirón puntual. Arreglo: guardar también el número de altares y escanear solo cuando haga falta.

#### 22. Rendimiento: `PresaSinSombra` anida dos bucles completos

Confianza MEDIA. `Projectiles/Nervioso/GrimorioNerviosoFlotante.cs:213-226`: por cada enemigo vivo recorre los mil proyectiles; en el peor caso son 200 × 1000 = 200 000 comprobaciones por llamada, y se llama desde el bloque de lanzamiento de la caza (línea 725). Arreglo: una tabla de enemigos ya ocupados.

#### 23. Código muerto con una trampa latente

Confianza ALTA. `SombraPaginaEterno` y `SombraPaginaCaza` ya no se crean: ningún `NewProjectile` las usa y la caza lanza `SombraPaginaProyectil` (`Projectiles/Nervioso/GrimorioNerviosoFlotante.cs:740-741` y `771-773`). Aun así llaman a `AbsorberPresa` (`SombraPaginaEterno.cs:137-139`, `SombraPaginaCaza.cs:209`), que apaga al enemigo sin pasar por su muerte real y solo respeta a los que están en las fauces (`Weapons/GrimorioHambrientoNervioso.cs:766-768`). Si alguien las vuelve a lanzar, un jefe moriría sin botín ni banderas.

Métodos sin ningún llamador: `DespertarGrimorio.VidaDeLasSombras` (516), `DespertarGrimorio.JefeDeLaForma` (1469), `EscalaDeArmas.SummonDamageBonus` (50), `EscalaDeArmas.MinionHitCooldown` (361) y `JugadorDeFragmentos.EspiarPortador` (1359). Arreglo: borrarlos.

#### 24. Comentarios que no describen el código

Confianza ALTA.
- `Weapons/GrimorioHambriento.cs:602-604` dice que el hambre «es 100 % visual». El Eterno usa ese medidor para cazar y para la probabilidad de oleada.
- `Players/JugadorDeFragmentos.cs:28-30` y `565-567` dicen «solo con el libro VISIBLE (barra rápida)» y «slots 0–9»; el código recorre los slots 0 a 57 (línea 617).
- `Players/JugadorDeFragmentos.cs:1208` dice «LA FURIA: al cuarto momento»; `MomentosParaFuria` vale 9 (línea 527).
- `Systems/DespertarGrimorio.cs:22-25` dice «hasta 1 DE PLATINO en los niveles altos»; el tope de `MonedasPara` son 100 de platino (línea 561).
- `Systems/DespertarGrimorio.cs:549-550` y `1693-1695` describen el tramo que no se ejecuta (hallazgo 4).
- `Systems/EscalaDeArmas.cs:82` dice «22 t → 13 t»; la línea 88 calcula `(int)(22 × 0,55)` = 12. La línea 476 dice que `ExtraProjectiles` se usa en `Shoot`.
- `Items/EsenciaHambre.cs:79` dice «la barra, YA» (hallazgo 1).

## Lo que está bien

- Hambre acotada: `SumarHambre` (`Weapons/GrimorioEterno.cs:241-246`) limita el valor entre 0 y 1 y descarta valores no numéricos o infinitos. No puede quedar negativo ni por encima del máximo.
- Oleada bajo control: el reloj solo avanza en la autoridad, se congela si el portador está muerto (`Players/JugadorDeFragmentos.cs:1160`), exige nivel 25 (línea 540), respeta la opción del servidor y no sale con un jefe o una invasión en curso.
- Despertar: el nivel se guarda por copia y se acota entre 0 y 120; `NivelMax` coincide con el tamaño de las tablas de puertas y de textos, y cada pulso sube un solo nivel.
- Guardado y red simétricos: todas las claves escritas se leen con el mismo nombre y tipo en `AlmaEternoGlobalItem`, `ArsenalDelGrimorio`, `SubmundoGrimorio`, `AltarUnicoSistema`, `JugadorDeFragmentos` y `FragmentoDeNivel`; `NetSend` y `NetReceive` leen en el mismo orden.
- Arsenal: las ranuras se guardan con el libro, el número de ranuras abiertas sale del nivel de Despertar (así que no hay condición imposible) y cada ranura dispara solo en la máquina del dueño pagando el maná de su arma.
- Altar: hay un solo altar activo, sus coordenadas se guardan en el mundo y se vuelve a buscar si el guardado no las trae.
- Índices: los bucles de inventario se mueven entre 0 y 57. Llegan a las ranuras de monedas y munición, donde el juego no deja meter un grimorio. La «vuelta a casa» expulsa solo de las ranuras 10 a 49. No hay `.First()` sobre listas en los 11 archivos.
- Jefes: la sombra actual lleva a los jefes a las fauces para que mueran de verdad, con su botín.
- Localización: todas las claves `Mods.AethonMod.` usadas en los 11 archivos existen en el archivo español.
- Consagración y música: la consagración está centralizada en `CorruptoGlobalItem.Consagrar` y los archivos de música de `OleadaHambreMusica` existen.
