# Auditoría de código de «Aethon Sellado» (solo lectura)

Repositorio: `/home/z/my-project/Aethon-Mod-Terraria`. Las rutas son relativas a `AethonMod/`.
Fecha: 2026-12-21. No se modificó, compiló ni ejecutó nada del repositorio ni del juego; solo lectura (Read, grep, find, sed, wc) y dos cuentas aritméticas sueltas.

## Cobertura

### Leídos completos (14 archivos)

Los 11 pedidos:

| Archivo | Líneas |
|---|---|
| Content/NPCs/AethonSellado.cs | 1811 |
| Content/NPCs/AethonSelladoMotorDivino.cs | 1990 |
| Content/NPCs/AethonSelladoDefinitivo.cs | 1038 |
| Content/NPCs/AethonSelladoDefinitivoDibujo.cs | 367 |
| Content/NPCs/AethonSelladoDefinitivoBruma.cs | 241 |
| Content/NPCs/PartituraSellado.cs | 143 |
| Content/NPCs/SirvienteDeOjoSellado.cs | 217 |
| Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs | 3019 |
| Content/Projectiles/Jefes/SelladoProjectiles.cs | 210 |
| Content/Players/JugadorPresoDelDefinitivo.cs | 290 |
| Content/UI/IUPrismaInterior.cs | 301 |

Tres de apoyo, leídos enteros para seguir referencias:

| Archivo | Líneas | Para qué |
|---|---|---|
| Content/Projectiles/Jefes/SombraDeLaPaginaJefeProyectil.cs | 541 | los tentáculos reales de la pelea |
| Content/Coreografia/CamaraCine.cs | 202 | la cámara del cine y del definitivo |
| Content/Coreografia/CineDeBruma.cs | 127 | el telón de bruma del cambio de fase |

### Solo muestreados (tramos o búsquedas puntuales, no leídos enteros)

- Content/Projectiles/Jefes/ProyectilesDelSello.cs (1972 líneas): clase base y búsquedas de hostilidad, vida y estáticos. Es la familia de proyectiles que la pelea sí usa.
- Content/Projectiles/Jefes/BrumaDeLaMuerteProyectil.cs, RunaOrbitanteDelSello.cs.
- Content/Projectiles/Libreria/HazDeEfectosProyectil.cs.
- Content/Projectiles/Jefes/ArsenalDivinoProjectiles.cs (líneas 296-345).
- Content/NPCs/SirvienteDeOjoDelSello.cs (108-124).
- Content/VFX/SistemaDeOndas.cs (120-182), Content/VFX/Libreria/SistemaDeEstelas.cs (una línea), Content/VFX/Libreria/ConductasDeHaz.cs (222-250).
- Content/Globals/CazaJefesGlobalNPC.cs (20-96 y 132 en adelante), Content/Players/JugadorCazaJefes.cs (40-64).
- Content/Systems/DespertarGrimorio.cs (95-124, 1440-1480, 1610-1624), DespertarGrimorioSistema.cs (896-935), SubmundoGrimorio.cs, EcoSistema.cs (300-356).
- Content/UI/IULibroDelEterno.cs (1955-1995), Content/Tiles/PilarPrismaBloque.cs (120-185).
- Localization/es-ES_Mods.AethonMod.hjson (búsquedas de las claves usadas).

### Hechos de vanilla y de tModLoader en los que me apoyo

- Verificado: `NPC.SetDefaults` deja `target = 255` y `HasPlayerTarget` comprueba `target < 255` (volcado de IL ya existente en el repositorio: `tools/auditoria_v6218/evidencias/hechos_npc_target_v6218.txt`, IL_162620 e IL_15DC7A-IL_15DC8A).
- Verificado: la sobrecarga antigua de `Player.Hurt` usada por el mod lleva en el sexto argumento el número de plazo de inmunidad (`-1` es el plazo general); `/tmp/tml/tModLoader.xml` documenta `ImmunityCooldownID.Bosses` para los jefes.
- No verificado: qué deja `NPC.TargetClosest` en `NPC.target` cuando no queda ningún jugador vivo. El volcado de IL del repositorio solo trae fragmentos de ese método y no ejecuté el lector de IL (está fuera de las herramientas permitidas). Los hallazgos que dependen de ello llevan la confianza rebajada.
- Contexto que acota todo lo de red: el mundo interior solo se puede usar en partida de un jugador (`Systems/SubmundoGrimorio`: `PuedeEntrar` es falso con `Main.netMode != 0`), y el jefe nace solo ahí (`AethonSellado.Invocar`, línea 407). Los defectos de red existen en el código, pero hoy no se pueden alcanzar.

## Hallazgos

Ordenados por gravedad. Los arreglos son propuestas mínimas y no se aplicaron.

Gravedad ALTA: ninguna. Busqué las tres formas de romper la pelea (jefe invulnerable o clavado, jugador encerrado sin salida, jefe que no termina de morir) y las tres tienen salida en el código; se resumen en «Lo que está bien».

### MEDIA

#### 1. La montura se entrega aunque el jugador haya perdido

- Gravedad: MEDIA. Confianza: MEDIA (el camino del código es seguro; depende del dato de vanilla sin verificar).
- Dónde: `Content/NPCs/AethonSellado.cs:440-443` y `858-860`; sin filtro en `403-427`.

```csharp
// AethonSellado.cs:440-443
if (presa == null || !presa.active || presa.dead)
{
    NPC.ai[0] = EST_MUERTE; NPC.ai[1] = 0;
    return;
}
// AethonSellado.cs:858-860
Player heroe = Main.player[System.Math.Clamp(NPC.target, 0, Main.maxPlayers - 1)];
if (heroe != null && heroe.active)
    heroe.QuickSpawnItem(NPC.GetSource_Loot(), tipoMontura, 1);
```

Qué pasa: `Muerte()` es el mismo método para las tres entradas en `EST_MUERTE`: el golpe final (`CheckDead`, 956-976), la vida en 1 (453-459) y «la presa ha muerto» (440-444). A los 90 ticks las tres hacen `NPC.checkDead()` (línea 844) y, en la misma llamada, entregan la montura `AndarEstelar` al jugador que era el objetivo del dios. `heroe.active` también es verdad con el jugador muerto: el propio código separa `active` de `dead` en la línea 440. El comentario de las líneas 846-851 dice «tras derrotar a Aethon sellado» y «al dueño del golpe final».

Cómo se dispara: perder toda la vida con el jefe vivo. También sirve en el cine de nacimiento, porque la comprobación de la presa va antes de la rama de `EST_NACER` (línea 447).

Lo no verificado: con el jugador muerto, `NPC.TargetClosest(true)` (línea 438) puede dejar `NPC.target` en ese jugador o en 255. El volcado de IL citado (líneas 12360-12375) muestra que `TargetClosestUpgraded` guarda en `target` al jugador elegido y en la instrucción siguiente lee `.dead` de ese mismo jugador, lo que apunta a lo primero. Si fuera lo segundo, la línea 439 lanzaría una excepción en cada tick (la captura de 466-467 la traga), el jefe se quedaría quieto y no habría montura.

Arreglo mínimo: entregar la montura solo por un camino que exija daño (por ejemplo, una bandera de instancia puesta en `CheckDead` y en la red de seguridad de la línea 453, consultada en la 852), y rechazar `Invocar` cuando `player.dead`.

#### 2. La pantalla queda ondulando si el jefe deja de pelear durante el rugido

- Gravedad: MEDIA. Confianza: ALTA en el código y en el disparador; el efecto en pantalla se deduce de las fórmulas, no se vio en juego.
- Dónde: `Content/NPCs/AethonSelladoMotorDivino.cs:241`, `243`, `363`, `607`; `Content/VFX/SistemaDeOndas.cs:151-161`.

```csharp
RugidoSelladoActivo = _mRugido;                                    // MotorDivino.cs:363
RugidoSelladoDistorsion = 0.05f * (avance < 0.5f ? avance * 2f : (1f - avance) * 2f);  // :607
if (global::AethonMod.Content.NPCs.AethonSellado.RugidoSelladoActivo == 0)   // SistemaDeOndas.cs:156
    global::AethonMod.Content.NPCs.AethonSellado.RugidoSelladoDistorsion *= 0.95f;
```

Qué pasa: `_mRugido` se pone en 180 solo en el cine del 33 % (`MotorDivino.cs:552`). Los dos estáticos se escriben únicamente en `PasoDelDivino` y `PasoRugido`, que corren solo en `EST_PELEA`. Si el jefe sale de ese estado con el rugido a medias, `RugidoSelladoActivo` se queda para siempre en un valor mayor que 0, la «válvula de seguridad» de `SistemaDeOndas.cs:154-157` nunca se abre y `RugidoSelladoDistorsion` conserva su último valor. `ModifyScreenPosition` sigue sumando a `Main.screenPosition` un vaivén de hasta el 5 % del ancho y el 3 % del alto (96 por 32 píxeles a 1920 por 1080) con un periodo de 18 ticks. `Muerte()` (`AethonSellado.cs:797-863`) no toca estos campos y ningún archivo del jefe define `Unload` u `OnWorldUnload`, así que el vaivén sigue al cambiar de mundo hasta que el mod se recarga o el jefe vuelve a pelear. Entonces la línea 363 lo pone en 0 y la señal baja un 5 % por fotograma (unos 90 fotogramas hasta quedar por debajo del 1 %).

Cómo se dispara: morir durante los 3 segundos de rugido, o bajar al jefe a 1 de vida en ese tiempo. El dios no es invulnerable durante el rugido: en el motor y en el definitivo, el único punto que lo pone en `true` fuera de la muerte es `AethonSelladoDefinitivo.cs:528`, y la línea 1026 lo deshace al acabar.

Arreglo mínimo: poner `RugidoSelladoActivo = 0` y `RugidoSelladoDistorsion = 0f` en el bloque `T == 1f` de `Muerte()`, y lo mismo en un `Unload` y un `OnWorldUnload` de un `ModSystem`.

#### 3. El panel del pilar no se cierra al morir y acepta la invocación de un jugador muerto

- Gravedad: MEDIA. Confianza: ALTA en el código; MEDIA en que se pueda pulsar el botón desde la pantalla de muerte (no probado).
- Dónde: `Content/UI/IUPrismaInterior.cs:87-88` y `158-159`.

```csharp
if (yo == null || !yo.active || !_abierta) return;              // IUPrismaInterior.cs:87
if (!NPCs.AethonSellado.Invocar(yo))                             // :88
if (yo == null || !yo.active || Main.gameMenu || Main.dedServ || // :158
    !Systems.SubmundoGrimorio.Activo)
```

Qué pasa: `ModifyInterfaceLayers` (149-169) cierra el panel si el jugador deja de estar `active`, se abre el menú, no hay mundo interior o se aleja más de 280 píxeles del pilar. No mira `yo.dead`. `ClicEnSellado` solo pide `yo.active`, que sigue siendo cierto con el jugador muerto, y `Invocar` (`AethonSellado.cs:403-427`) tampoco comprueba la muerte. `IULibroDelEterno.cs` no contiene ninguna comprobación de `.dead`.

Cómo se dispara: morir con el libro abierto en la pestaña del pilar (lava, caída, un enemigo de la oleada) y pulsar el botón de Sellado. El jefe nace, en su siguiente tick encuentra `presa.dead`, entra en `EST_MUERTE` y a los 90 ticks entrega la montura (hallazgo 1). Sin pulsar nada, el panel queda abierto sobre la pantalla de muerte.

Arreglo mínimo: añadir `|| yo.dead` a la condición de cierre de la línea 158 y rechazar en `Invocar` cuando `player.dead`.

#### 4. Los proyectiles del «arsenal Sellado» no se usan en la pelea

- Gravedad: MEDIA. Confianza: ALTA (búsqueda de cada clase en todos los `.cs` del mod).
- Dónde: `Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs:30-36` y `Content/Projectiles/Jefes/SelladoProjectiles.cs`.

```csharp
//  ── CONTRATO CON EL NPC (AethonSellado.cs SOLO llama a estos Spawn) ──   // SelladoArsenalProjectiles.cs:30
Vector2 dir = presa.Center - Projectile.Center;          // :1830 (el rayo se apunta a la presa cada tick)
```

Qué pasa: `SelladoArsenalProjectiles.cs` define 15 proyectiles y `SelladoProjectiles.cs` otros 2. Ninguno aparece fuera de su archivo. Catorce tienen cero usos, `CometaEclipseSelladoProyectil` aparece una sola vez como texto de registro de una estela (`Content/VFX/Libreria/SistemaDeEstelas.cs:248`) y `EstallidoSelladoProyectil` solo en un comentario (`AethonSellado.cs:207`). Los archivos del jefe no llaman a ningún `Spawn`. Lo único vivo del primer archivo es el ayudante `SelladoArsenalComun`, usado 49 veces por `ArsenalDivinoProjectiles.cs`. La pelea real usa la familia de `ProyectilesDelSello.cs`, la sombra `SombraDeLaPaginaJefeProyectil` y el ojo `SirvienteDeOjoSellado`. El comentario de las líneas 30-36 describe un contrato que no existe.

Por qué importa: son 3229 líneas que hay que mantener y que se leen como «los ataques del jefe». Si algún día se conectan, arrastran estos defectos:

- a) Proyectiles hostiles con `damage = 0` (telégrafos y proyectiles directores): líneas 437-438, 1018, 1279-1280, 1368-1369, 1675, 2462 y 2679.
- b) Los rayos se reapuntan al centro actual del jugador en cada tick (1830-1834, 2173-2181 y 2499-2506), así que su telegrafo no sirve para esquivarlos.
- c) `AnilloPruebasSelladoProyectil` cierra hasta un radio de 36 píxeles con estrellas de 16 (1616-1617): por el cálculo de las hitbox no llega a un jugador quieto (confianza MEDIA).
- d) `EstrellaHijaSelladaProyectil` vive 210 ticks (1147) pero su órbita tarda 300 en cerrarse (1175-1176).
- e) `ParejaSelladoProyectil` dice «determinista en el draw» (`SelladoProjectiles.cs:60`) y usa `Main.rand.NextBool(3)` en la IA (61).

Arreglo mínimo: decidir si el arsenal vive o muere. Si muere, borrar los dos archivos y el comentario. Si vive, lanzarlo desde `Parir<T>` y corregir los puntos a) a e).

#### 5. La victoria no registra nada en la progresión y el único botín es la montura

- Gravedad: MEDIA. Confianza: MEDIA (los archivos de progresión se leyeron por muestreo).
- Dónde: `Content/Systems/DespertarGrimorio.cs:1469-1475`.

```csharp
public static int JefeDeLaForma(int nivel)                                  // DespertarGrimorio.cs:1469
if (nivel >= NivelMax) return ModContent.NPCType<NPCs.AethonSellado>();   // :1472
```

Qué pasa: `JefeDeLaForma` no tiene ninguna llamada en todo el mod. El comentario de su cabecera lo presenta como el requisito del nivel 120 («EL 120 cierra con AETHON (SELLADO)»), así que hoy ese cierre no se exige. Además, el jefe no define `OnKill`, `NPCLoot` ni `ModifyNPCLoot`: lo único que entrega es la montura de `Muerte()`, con el defecto del hallazgo 1. El contador de bajas `VecesAethon` de `Content/Globals/CazaJefesGlobalNPC.cs` (78-91) solo suma los tres jefes del Recuerdo, no a Sellado.

Arreglo mínimo: si el cierre del nivel 120 debe existir, llamar a `JefeDeLaForma` desde donde se sube de nivel. Entregar el botín desde `ModifyNPCLoot` o `OnKill`, que solo ocurren con la muerte real, y no desde el cine.

### BAJA

#### 6. Bucles completos sobre proyectiles y NPC en cada tick

- Gravedad: BAJA. Confianza: ALTA en el código; el coste no se midió.
- Dónde: `AethonSelladoMotorDivino.cs:704` (`DirigirTentaculos`: `for (int i = 0; i < Main.maxProjectiles; i++)`, cada tick de pelea con tentáculos vivos), `1362` (cada bocado de la trampa, cada 30 ticks), `1882` y `1906` (al cambiar de ataque y en los cines). `AethonSellado.cs:750` (cada 60 ticks). `JugadorPresoDelDefinitivo.cs:137` y `183` (cada tick, para cada jugador, sobre `Main.maxNPCs`).
- Qué pasa: son entre 200 y 1000 iteraciones simples por pasada; lo más probable es que no se note.
- Arreglo mínimo: guardar la lista de índices de la corona al nacerla y consultar solo esos.

#### 7. Puntos de red latentes

- Gravedad: BAJA (hoy inalcanzables: el interior es de un jugador). Confianza: ALTA en el código.
- `AethonSellado.Invocar` (`AethonSellado.cs:403-427`) y `IUPrismaInterior.ClicEnSellado` (82-92) no tienen guarda de `Main.netMode`, a diferencia de `InvocarJefeInterior` (205).
- `AethonSellado.cs:1019`: `_transicionT--` solo se ejecuta en el cliente de una partida en red.
- `_ojoArde` (`AethonSellado.cs:612`) se decrementa en `Pelear`, que no corre en los clientes, y no viaja en la red.
- `AethonSelladoDefinitivoDibujo.cs:52`: el reloj del definitivo del cliente avanza una vez por fotograma dibujado, no por tick.
- `SombraDeLaPaginaJefeProyectil.cs:456`: el dibujo cambia `ModoSombra`; el servidor no dibuja y no se entera.
- Arreglo mínimo: si el interior se abre a la red, añadir las guardas de `netMode` y mover los relojes a `PreUpdate` o a campos sincronizados.

#### 8. `Main.player[NPC.target]` sin acotar

- Gravedad: BAJA. Confianza: BAJA (no se demostró que `target` pueda valer 255 en esos puntos).
- Dónde: `AethonSellado.cs:439` y `1024`; `SirvienteDeOjoSellado.cs:92` y `181`.
- Qué pasa: `NPC.SetDefaults` deja `target = 255`. La sombra del jefe sí se protege (`SombraDeLaPaginaJefeProyectil.cs:144-146`). Estos cuatro accesos están dentro de `try/catch` que llaman a `RegistroSistema.Fallo`, así que el efecto sería un jefe que no avanza o no se dibuja, con el error solo en el registro.
- Arreglo mínimo: usar la misma guarda que la sombra (`target < 0 || target >= Main.maxPlayers`).

#### 9. El drenaje de la trampa usa el plazo de inmunidad general

- Gravedad: BAJA. Confianza: BAJA (el efecto dentro de `Player.Hurt` no se comprobó).
- Dónde: `AethonSelladoMotorDivino.cs:1373-1375`.

```csharp
presa.Hurt(Terraria.DataStructures.PlayerDeathReason.ByNPC(NPC.whoAmI),   // MotorDivino.cs:1373
    mordida, presa.Center.X < NPC.Center.X ? -1 : 1,
    false, false, -1, false);
```

- Qué pasa: el sexto argumento es el número de plazo de inmunidad y `-1` es el plazo general de 40 ticks. tML documenta `ImmunityCooldownID.Bosses` para que los golpes de otras fuentes no se mezclen con los del jefe. Con el plazo general, cada bocado podría dejar al jugador inmune al resto de ataques durante unos ticks, o al revés.
- Arreglo mínimo: probar `ImmunityCooldownID.Bosses` en ese argumento.

#### 10. Comentarios que no describen el código

- Gravedad: BAJA. Confianza: ALTA.
- `AethonSelladoMotorDivino.cs:581-582` dice «como máximo DOS por pelea»; `MAXIMO_DE_DEFINITIVOS` vale 1 (`AethonSelladoDefinitivo.cs:167`).
- `AethonSelladoMotorDivino.cs:1616-1617` dice «3/4/5 estrellas»; la línea 1623 usa 3, 4 y 6.
- `AethonSellado.cs:849-851` dice «UNA por jugador» y «al dueño del golpe final»; se entrega una sola vez al objetivo del dios (858-860).
- `AethonSelladoMotorDivino.cs:1359-1360` y `SombraDeLaPaginaJefeProyectil.cs:53` dicen que el jugador puede matar las sombras a golpes y ahorrarse así un 2 % de vida por sombra. La sombra es hostil y no amistosa (`friendly = false`, línea 122) y ningún código del mod deja al jugador matar un proyectil hostil.
- `SombraDeLaPaginaJefeProyectil.cs:251` llama a la bajada en espiral «la ÚNICA ventana para alejarse», pero `OrdenarEnredar` (385) abraza a la presa donde esté.
- Arreglo mínimo: corregir los comentarios o el código, según lo que se quiera.

#### 11. Código sin uso en el combate

- Gravedad: BAJA. Confianza: ALTA salvo donde se indica.
- `AethonSellado.cs`: `RelojMusical` y `RelojCoreo` (563-584, sin llamadores), `LimpiarLosProyectilesDivinos` (727-741), `RayoSolarSelladoProyectil` (1554), `HazSolarSelladoProyectil` (1650), `_slotMusica` (558).
- `AethonSelladoMotorDivino.cs`: `A_PAGINA_GIRATORIA` (158), `A_SENTENCIA_RC2` (163) y `PasoSentenciaRC2` (1681), que ya no están en el grupo de ataques. La rama `_mDefPendiente` (381-386 y 592) tampoco se da: con un solo uso permitido y `_mDefHubo` falso la primera vez, el enfriamiento siempre está cumplido.
- Estáticos `ArenaDivina`, `GiroDeEspadas`, `EspadasValidas`, `ArmaGirando` y `EstadoDivino` (234-238): se escriben cada tick (358-362) y solo los leería el dibujo del arsenal divino, que este jefe no lanza (confianza MEDIA).
- `SombraDeLaPaginaJefeProyectil.cs`: los modos 0 a 3 y los métodos `LanzarLatigazo`, `Extender`, `VolverALaCorona` y `Recogerse`.
- `PartituraSellado.cs` sí tiene un uso vivo: `IraDelJefe.Disparar` (`Content/VFX/Libreria/ConductasDeHaz.cs:239`), al que llaman `PasoSentenciaRC2` y el ojo colosal `SirvienteDeOjoDelSello`, cuyo nacimiento en la pelea se retiró según el comentario de `AethonSellado.cs:762-763`. No lo rastree de punta a punta; confianza MEDIA en que hoy no suene en la pelea.

#### 12. Estáticos de diagnóstico que no se reinician

- Gravedad: BAJA. Confianza: ALTA. No afectan a la pelea.
- `BrumaDeLaMuerteProyectil.cs:66-67`: los contadores `Nacidas`, `Llegadas`, `Disueltas` y `PeorErrorDeLlegada` se ponen a cero al entrar en la muerte (`AethonSellado.cs:809`), pero se conservan si el jefe desaparece sin pasar por ahí.
- `ProyectilesDelSello.cs:400-415` y `1683`: contadores del pintado y `UltimoGolpe[Main.maxPlayers]`.
- Arreglo mínimo: reiniciarlos en un `OnWorldUnload`.

#### 13. Texturas pedidas dentro del dibujo

- Gravedad: BAJA. Confianza: MEDIA.
- Dónde: `AethonSelladoDefinitivoDibujo.cs:165-179` (seis peticiones con `AssetRequestMode.ImmediateLoad`) y `SirvienteDeOjoSellado.cs:167`, `169`, `171` y `184` (`ModContent.Request<Texture2D>` en `PreDraw`, que carga en el acto).
- Qué pasa: tModLoader desaconseja cargar en el dibujo; puede dar un tirón en el primer fotograma del definitivo y de cada ojo.
- Arreglo mínimo: pedir las texturas en `SetStaticDefaults` o con `AssetRequestMode.AsyncLoad`.

#### 14. El ojo soldado se apaga sin pasar por la muerte

- Gravedad: BAJA. Confianza: ALTA.
- Dónde: `SirvienteDeOjoSellado.cs:149-151`.

```csharp
NPC.life = 0;
NPC.active = false;
NPC.netUpdate = true;
```

- Qué pasa: `MorirEnTinta()` (137-152) se ejecuta a los 720 ticks de vida o cuando la presa ha muerto. Al no llamar a `NPC.checkDead()` no hay baja ni botín, que hoy tampoco existe. La muerte del dios sí usa `checkDead()` (`AethonSellado.cs:840`).
- Arreglo mínimo: llamar a `NPC.checkDead()` antes de apagarlo.

#### 15. `InvocarJefeInterior` calcula una columna del mapa sin acotar

- Gravedad: BAJA. Confianza: BAJA. No afecta al Sellado.
- Dónde: `IUPrismaInterior.cs:243-249`.
- Qué pasa: `int tileX = _tileX + dirX * 100;` y después `WorldGen.SolidTile(tileX, y)`. Si el pilar está a menos de 100 columnas de un borde del mundo, el índice se sale del mapa. No comprobé dónde se coloca el pilar ni qué hace `WorldGen.SolidTile` fuera de rango.
- Arreglo mínimo: acotar `tileX` entre 1 y `Main.maxTilesX - 2`.

#### 16. Condición redundante

- Gravedad: BAJA. Confianza: ALTA.
- Dónde: `AethonSelladoMotorDivino.cs:573`: `if (!EsHost || Main.netMode == NetmodeID.MultiplayerClient) return false;`.
- Qué pasa: `EsHost` ya es `Main.netMode != NetmodeID.MultiplayerClient` (línea 245). La segunda mitad nunca cambia el resultado.

## Lo que está bien

- La máquina de estados es simple y viaja entera por la red: `Estado = ai[0] % 3` (nacer 0, pelear 1, morir 2) y el reloj `ai[1]`.
- El bucle antiguo «se queda con 1 de vida y no muere» está cerrado por dos vías: `CheckDead` (`AethonSellado.cs:956-976`) y la red de seguridad de `AI()` (453-459) mandan el jefe a `EST_MUERTE`, y allí `CheckDead` lo deja morir (967).
- La muerte dura 90 ticks y limpia todo: la familia del sello, las sombras y los ojos soldado (803-844).
- Las fases se cruzan una sola vez: al 66 % un cine y 5 sombras plegadas (`AethonSelladoMotorDivino.cs:374`, `541-542`); al 33 % un rugido de 180 ticks (552) y, al terminar, una corona de 5 a 10 sombras (616-624) y el definitivo, una sola vez por pelea (`AethonSelladoDefinitivo.cs:167`).
- El definitivo devuelve el control: `DefAcabarElDefinitivo` (`AethonSelladoDefinitivo.cs:1023-1036`) restaura `NPC.damage` y `NPC.dontTakeDamage`, apaga los haces y elige el ataque siguiente.
- El encierro se suelta solo. `AroDelDefinitivo` (336-345) devuelve falso si el dios no está activo o la presencia del aro es 0,01 o menos. Los jugadores muertos se saltan el agarre y el límite de daño (`JugadorPresoDelDefinitivo.cs:135` y `217`), y el techo del 7 % solo se aplica dentro del aro (218). Las ondas del grito nunca matan (`AethonSelladoDefinitivo.cs:740-743`).
- Los proyectiles reales son hostiles, con `friendly = false` y `penetrate = -1`, y viven un tiempo finito. Las sombras duran 30 minutos pero se disuelven solas si el dios desaparece (`SombraDeLaPaginaJefeProyectil.cs:136`).
- `NPC.dontTakeDamage` se pone en `false` en cada tick de pelea (`AethonSelladoMotorDivino.cs:392`), así que ningún ataque deja al dios invulnerable.
- La red del jefe (`AethonSelladoMotorDivino.cs:1929` y `1961`) y la de la sombra (`SombraDeLaPaginaJefeProyectil.cs:522` y `531`) escriben y leen los mismos campos, en el mismo orden y con los mismos tipos.
- La barra de vida `BarraAethonSellado` (`AethonSellado.cs:1799`) comprueba índices y nulidad, y el archivo de música `Music/AethonSellado.ogg` existe.
- Las cuatro claves de texto usadas existen en `Localization/es-ES_Mods.AethonMod.hjson`: `AethonSellado.Bestiario` (2548), `SirvienteDeOjoSellado.Bestiario` (2556), `PilarInterior.YaDespierto` (4668) y `PilarInterior.FaseDivina2` y `FaseDivina3` (4674-4675).
