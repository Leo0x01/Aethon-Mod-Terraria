# PROMPT PARA LA PRÓXIMA SESIÓN — Aethon, el Grimorio Eterno

Copia este texto tal cual. Antes de empezar, lee `INFORME-CONTINUACION-v6.231.md` y `CHANGES_v6.231.md` del repositorio (https://github.com/Leo0x01/Aethon-Mod-Terraria, etiqueta `v6.231`).

## Reglas de la casa (no cambian)

- **GitHub primero.** El sandbox se recicla sin aviso y solo lo que está en GitHub sobrevive: clonar el repositorio al empezar, subir la rama después de **cada** avance y no esperar al final de la sesión para publicar. Si el contexto se comprime, lo primero del siguiente turno es comprobar con `git status` y `git log origin/<rama>` qué quedó sin subir.
- **El token de GitHub** entra solo como variable de entorno en la propia orden (`GITHUB_TOKEN='<token>' bash tools/publica_github.sh 6.232 nota.md`); nunca se escribe en un archivo, ni en `.git/config`, ni en la respuesta. Si el usuario lo vuelve a pegar, usarlo en esa misma sesión.
- Compilar siempre con 0 errores y 0 avisos (`bash tools/build_v6189.sh`); auditoría de texturas con 0 fallos (`python3 tools/audita_texturas_v6209.py`); paridad de localización (`python3 tools/paridad_localizacion_v6227.py`, necesita `pip install --target /home/z/my-project/.work/pylibs hjson`).
- Bancos del arnés en VERDE antes de publicar: `bash tools/arnes_v6227.sh cubosolar224 cubosolar224 60` (60/60), `dodecaedro230` (23/23), `icosaedro231` (20/20, el banco de la tercera figura), `sonda227` (6 BIEN · 0 MAL · 4 NO MEDIBLE), `estelar224` (12/12) y `armas225` (11/11). Al cambiar de versión hay que actualizar la comprobación de versión de `tools/arnes_v6224/V6224b.cs`; los informes se copian a mano de `/home/z/my-project/arnes/salida/` a `tools/arnes_v6224/`. El RESUMEN del banco debe decir «resultado: VERDE» literalmente (el lanzador lo busca palabra por palabra). Los bancos que decodifican PNG usan el FNA3D de verdad (`using Fna3d = Microsoft.Xna.Framework.Graphics.FNA3D;` POR ARCHIVO); un decodificador a mano lee basura.
- Publicar con `tools/publica_github.sh`: sube la rama, avanza `main` (solo avance rápido), mueve la etiqueta, crea o actualiza la Release con el `.tmod` y comprueba el md5 bajando el archivo de GitHub otra vez; deja una copia en `/home/z/my-project/download/`. Informe y prompt actualizados en el mismo commit.
- El sandbox no tiene GPU: nunca afirmar cómo pinta la tarjeta del jugador.
- Entorno tras un reciclado: `bash tools/restaura_entorno_v6227.sh` (SDK y tModLoader en `/tmp`); el arnés se recrea solo en cada corrida.

## Dónde quedamos (v6.231)

LA FAMILIA DE LAS TRES FIGURAS está completa y las tres usan LO MISMO (la carta: «las 3 figuras deben usar los mismos colores y patrones»): el espacio y las estrellas COMPARTIDOS (`EspacioDeLasFiguras`, `EstrellasDeLasFiguras`), los tintes del cubo, el SOL RÚNICO DEL MOD (el cuerpo de plasma `RenderizadorDeSolRunico.DrawSunBody` con la paleta blanco-azul-morado) pintado ENTRE las dos tandas de ventanas de la malla — vive dentro — y DOS ANILLOS RÚNICOS (`EmitRingSystem` tier 2, giros alternos) abrazando la figura por fuera, sin el destello que sobresalía. La SECUENCIA NUEVA: al cerrarse el sol SE ENCOGE (45 %), las ventanas arden y en el estallido TODO SE ABRE DE GOLPE (6 ticks) con el sol hasta el 96 % del despegue (jamás lo sobrepasa). EL METRÓNOMO YA NO EXISTE: el arma entera es EL CUBO SOLAR (renombrado con cero menciones; el Metrónomo de Púlsar, otra arma, quedó protegido e intacto) y sus hermanas son el Dodecaedro Solar y el Icosaedro Solar (20 ventanas triangulares; las direcciones de sus caras son el dual con los papeles de φ intercambiados: (0, ±φ, ±1/φ) y cíclicas). LA IRA de un Ser Exterior suena nueva (la carga de 5,15 s y el lazo de 1,75 s sin costura), sus círculos rúnicos permanecen CERRADOS al atacar (la corona mide solo el cierre de la carga; quien nace disparando nace cerrado), y su ARMA (`IraDeUnSerExterior`) por fin existe y llega en la bolsa, ahora con las CUATRO armas. Seis bancos en verde (60 · 23 · 20 · 6·0·4 · 12 · 11). `.tmod` de 40264775 B, md5 `f29bd104b2180a9bd2d61bcf80f23189`.

## Lo que falta

1. **La confirmación visual del jugador** (el servidor no tiene GPU): si algo se ve raro, pedir el `client.log` y mirar `CuboSolar/telemetria`, `DodecaedroSolar/telemetria`, `IcosaedroSolar/telemetria` y `sonda` (órdenes, texturas, caja y tarjeta).
2. **Ajustes finos**, uno por compilación: el radio del sol rúnico (`RadioDelSol` de cada figura), el tamaño de los anillos (`DibujarAnillosRunicos` de cada pintor), la velocidad de la apertura del estallido (los 6 ticks de `apertura` en cada `Postura`) o el encendido de las ventanas (`EncendidoDeMarco/Arista`).
3. Actualizar informe y prompt, publicar la siguiente versión y resumir en español.

## Contexto del equipo del jugador

Intel UHD 630, D3D11, tModLoader 2026.10.3.1, Windows, pantalla de 1920×1080. El cubo por la malla 3D ya se ve desde la v6.228; las tres figuras usan la MISMA tubería (BasicEffect con la proyección de la casa), así que deben pintar por la vía 3D; la telemetría lo confirmará.
