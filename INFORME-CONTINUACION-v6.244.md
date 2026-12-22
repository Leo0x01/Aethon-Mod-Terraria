# INFORME DE CONTINUACIÓN — v6.244

Binario candidato: md5 3f19fb1f206bcf514aab1831f4f6714f · 40.295.069 bytes
(versión 6.244, 0 errores, 0 warnings).

## Hecho en esta pasada

- Puerta 120 = dos victorias sobre Aethon Sellado, con su contador por
  jugador y su envío por red (mensaje 21 de EcoRed).
- Botín del dios en `AethonSellado.OnKill`: geometrías, mascota y montura.
- Aethon Recuerdo sin icono de jefe ni barra (las tres formas), con su
  código conservado.
- `EncuentroDeEternosSistema`: el diálogo de ambiente entre dos Eternos.
- Banco nuevo `cima244` en el arnés (`tools/arnes_v6224/V6244.cs`).
- Lista de diez bancos preparada: `tools/repite_bancos_v6244.sh`.

## Evidencia sobre este binario

- cima244: RESUMEN: 78 comprobaciones · BIEN 78 · MAL 0 · resultado: VERDE
  · excepciones ajenas a la sonda en el servidor: 0.
- Auditoría de texturas: FALLOS: 0. Paridad de localización: FALLOS: 0.

## LO QUE FALTA (por eso la Release v6.244 aún no está publicada)

Los nueve bancos de regresión no se han corrido sobre este binario. La
lista completa tarda unos 70 minutos y no cabía en la sesión. Pasos:

1. `cd /home/z/my-project/Aethon-Mod-Terraria && bash tools/repite_bancos_v6244.sh`
   (lanzarla despegada y esperar; el resumen queda en
   `/home/z/my-project/arnes/salida/bancos_finales_v6244.txt` y debe
   terminar con «bancos en rojo: 0»).
2. Si todo está en verde: rellenar este informe con la lista de bancos y
   publicar:
   `GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.244 notas_v6.244.md`
3. Si algún banco sale rojo: corregir, reconstruir, repetir la lista y
   actualizar el md5 de las notas antes de publicar.

## B2 y A11, explicados sin etiquetas

**B2 — el hambre tiene dos relojes que no se hablan.** El hambre del
grimorio se mide de dos maneras distintas. Una son los «momentos de
hambre» (`MomentosHambre`): períodos de 360 segundos que se van contando
y que, al llegar a nueve, abren la puerta a la oleada de hambre. La otra
es el porcentaje de hambre del libro, que es lo que mira el azar del
mordisco. Matar a un jefe pone los momentos a cero pero solo baja un punto
el porcentaje: la oleada queda lejos y el libro sigue casi tan hambriento
como antes. Recomendación: usar un solo reloj (el porcentaje) para las dos
cosas, o que la victoria baje los dos por igual. Es una decisión de
diseño; no se ha tocado.

**A11 — código de combate guardado que el combate actual no usa.** Dentro
de `AethonSellado.cs` quedan piezas preparadas que la pelea de hoy no
llama: por ejemplo el método `LimpiarLosProyectilesDivinos`, que solo
aparece en su propia declaración, los relojes `RelojMusical` y `RelojCoreo`
y la ranura `_slotMusica`. No molestan ni gastan tiempo de CPU mientras
nadie los llame. Recomendación: conservarlas, porque el dios seguirá
creciendo y son la base de ataques futuros; la otra opción es borrarlas, y
no se gana nada con eso. No se ha tocado.

## Independencia de cada jugador en multijugador (lectura del código)

El avance de cada grimorio vive en su propio ejemplar (`AlmaEternoGlobalItem`
por objeto) y lo de cada cazador en su archivo de jugador
(`JugadorCazaJefes`, `JugadorDeFragmentos`); en esas clases no hay campos
estáticos que guarden avance (los estáticos que existen son funciones de
cálculo). Lo único que se guarda a nivel de mundo no es avance de nadie:
la lista de parejas de Eternos ya saludados, las coordenadas del altar y el
cielo del festín. El diálogo de los Eternos solo lee cifras y escribe
líneas de chat. Quedan abiertos y sin tocar en esta versión los puntos ya
conocidos: la ofrenda física en multijugador y los relojes que se llevan
por tipo de grimorio en vez de por ejemplar.
