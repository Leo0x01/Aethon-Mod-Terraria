# v6.232 — LOS CAMBIOS

Compilada con **0 errores y 0 advertencias** · auditoría de texturas: 0 fallos · paridad de localización es-ES / en-US: 0 fallos.

## 1. El arma de la Ira de un Ser Exterior muere
El ataque queda solo para el grimorio y los jefes. Se borraron `Weapons/Libreria/IraDeUnSerExterior.cs`, su icono, los dos generadores de la v6.231 (`tools/gen_icono_ira_v6231.py`, `tools/gen_sonidos_ira_v6231.py`), la pieza de la Bolsa de los Efectos, la conducta `ConductaIraDelArma` y sus claves de localización.

## 2. La Ira del grimorio y la de los jefes
- **Sonidos**: `RayoConcentradoCarga.ogg` y `RayoConcentradoLoop.ogg` vuelven a ser los de la v6.188 (commit `8f530109`).
- **El haz del grimorio**: es un porte de la rama de la Ira de la v6.188 (`RayosPruebaProjectile`), ahora en `Projectiles/Definitivas/HazDeLaIraDeUnSerExteriorProyectil.cs` y `DibujoDelHazDeLaIra.cs`: carga de 300 ticks, láser de 800, colisión perpendicular de esa versión y su pila de siete capas. El daño se reparte como en la v6.188.
- **La montura Andar Estelar no se toca**: el haz propio no escribe nada en el jugador.
- **Los jefes** usan los mismos dos sonidos a través del motor de haces (`HazSobreElMundoSistema`, `SistemaDeHaces`, `ConductasDeHaz`).

## 3. Los estallidos del Cubo, el Dodecaedro y el Icosaedro
Nuevo `Projectiles/Libreria/EstallidoDeLaFigura.cs`: la receta de la bruma de la gigante roja (`EfectoDeBruma`: nube madre, círculo exterior de 16 cúmulos, círculo interior morado, aliento aditivo, fogonazo y onda de choque con aberración cromática). Se fueron los anillos y el resplandor de textura. La bruma vive 54 ticks (antes la onda duraba 14); `LaOnda = 14` y `RadioDelEstallido = 240` se conservan.

## 4. Las runas del abecedario
Hallazgo: `AbecedarioRunas.png` **nunca cambió** (una sola versión en el repositorio, idéntica a la de trabajo). Lo que las engordaba era el pintado de la v6.210 en `ProyectilesDelSello.cs` (un cuerpo fantasma al 155 % de tamaño). Se restauró el pintado de la v6.203.

## 5. El icono del Cubo Solar
`CuboSolar.png` se redibujó con `tools/gen_icono_cubo_v6232.py`: un cubo de tres caras (blanca, azul y morada) con la misma receta que los iconos del Dodecaedro y el Icosaedro.

## 6. Los polvos de la Ira
Nuevo `VFX/Libreria/PolvosDeLaIra.cs` y la bandera `PerfilDeHaz.PolvoDeLaIra`: el haz del grimorio y el de los jefes sueltan `PolvoBrasaDeHaz` (escala 0,30-0,50) y `PolvoEstrellaVacio` (0,50-0,80).

## 7. El Trío del Eterno pasa al Grimorio
- Se borró el arma `Weapons/Investigaciones/TrioDelEterno.cs` y su gatillo `PortalTrioProyectil.cs`.
- Nuevo `Weapons/Investigaciones/AtrilDelGrimorio.cs`: la misma mecánica (ranuras de armas mágicas consagradas, marca de disparo, albedrío, cañón de vanilla, brasa de respaldo y sus voces). El estado vive en el alma de cada grimorio (`AlmaEternoGlobalItem.Atril`: clon, disco y red, versión 7 del cable).
- **Disparo**: con el clic izquierdo del grimorio disparan, además de la estrella, las ranuras marcadas.
- **Puertas**: la ranura 1 abre al despertar 40, la 2 al 80 y la 3 al 120. En el altar las ranuras cerradas dicen el despertar que las abre y no aceptan armas.
- **La voz**: al abrirse cada ranura el grimorio habla una vez (`Despertar.Atril1`, `Atril2`, `Atril3`) y manda al altar a asentar un arma mágica. Los libros que ya pasaron esos niveles oyen la voz la primera vez que la revisan.
- Adaptaciones mínimas: el aviso de «atrio vacío» solo suena tres veces (el grimorio es el arma de todos los días) y el grimorio no puede asentarse a sí mismo.
- Se retiró la entrega automática del Trío al entrar al mundo y el tooltip del arma.

## 8. La Flor del Recuerdo muere
Se borró `Weapons/Cosmic/FlorDelRecuerdo.cs` (con sus recetas y sus dos proyectiles), su entrega al entrar al mundo, sus dos estelas registradas y sus claves.

## Lista completa de archivos (git)
- `AethonMod/Content/Globals/AlmaEternoGlobalItem.cs` — modificado
- `AethonMod/Content/Items/Bolsas/BolsaDeLasArmasDeEfectos.cs` — modificado
- `AethonMod/Content/Players/JugadorDeFragmentos.cs` — modificado
- `AethonMod/Content/Players/JugadorDePruebas.cs` — modificado
- `AethonMod/Content/Projectiles/Definitivas/BrumaDeNacimientoDeLaIraProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Definitivas/DibujoDelHazDeLaIra.cs` — nuevo
- `AethonMod/Content/Projectiles/Definitivas/HazDeLaIraDeUnSerExteriorProyectil.cs` — nuevo
- `AethonMod/Content/Projectiles/Definitivas/HazSobreElMundoSistema.cs` — modificado
- `AethonMod/Content/Projectiles/Definitivas/IraSerExteriorCeremonia.cs` — modificado
- `AethonMod/Content/Projectiles/Grimorio/PortalTrioProyectil.cs` — borrado
- `AethonMod/Content/Projectiles/Jefes/ProyectilesDelSello.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/CuboSolarProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/DodecaedroSolarProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/EstallidoDeLaFigura.cs` — nuevo
- `AethonMod/Content/Projectiles/Libreria/HazDeEfectosProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/IcosaedroSolarProyectil.cs` — modificado
- `AethonMod/Content/Sounds/RayoConcentradoCarga.ogg` — modificado
- `AethonMod/Content/Sounds/RayoConcentradoLoop.ogg` — modificado
- `AethonMod/Content/Systems/DiagnosticoPersistenciaSistema.cs` — modificado
- `AethonMod/Content/UI/IUAltarDeOfrendas.cs` — modificado
- `AethonMod/Content/UI/IULibroDelEterno.cs` — modificado
- `AethonMod/Content/VFX/Libreria/ConductasDeHaz.cs` — modificado
- `AethonMod/Content/VFX/Libreria/ConductasDelRecuerdo.cs` — modificado
- `AethonMod/Content/VFX/Libreria/PerfilDeHaz.cs` — modificado
- `AethonMod/Content/VFX/Libreria/PolvosDeLaIra.cs` — nuevo
- `AethonMod/Content/VFX/Libreria/SistemaDeEstelas.cs` — modificado
- `AethonMod/Content/VFX/Libreria/SistemaDeHaces.cs` — modificado
- `AethonMod/Content/Weapons/Cosmic/FlorDelRecuerdo.cs` — borrado
- `AethonMod/Content/Weapons/GrimorioEterno.cs` — modificado
- `AethonMod/Content/Weapons/Investigaciones/AtrilDelGrimorio.cs` — nuevo
- `AethonMod/Content/Weapons/Investigaciones/TrioDelEterno.cs` — borrado
- `AethonMod/Content/Weapons/Libreria/CuboSolar.png` — modificado
- `AethonMod/Content/Weapons/Libreria/IraDeUnSerExterior.cs` — borrado
- `AethonMod/Content/Weapons/Libreria/IraDeUnSerExterior.png` — borrado
- `AethonMod/Localization/en-US_Mods.AethonMod.hjson` — modificado
- `AethonMod/Localization/es-ES_Mods.AethonMod.hjson` — modificado
- `CHANGES_v6.232.md` — nuevo
- `INFORME-CONTINUACION-v6.232.md` — nuevo
- `PROMPT-PROXIMA-SESION.md` — modificado
- `tools/arnes_v6224/Sistema.cs` — modificado
- `tools/arnes_v6224/V6225.cs` — modificado
- `tools/arnes_v6224/V6230.cs` — modificado
- `tools/arnes_v6224/V6231.cs` — modificado
- `tools/gen_icono_cubo_v6232.py` — nuevo
- `tools/gen_icono_ira_v6231.py` — borrado
- `tools/gen_sonidos_ira_v6231.py` — borrado
