# CHANGES v6.244

## Progresión
- La puerta 120 del despertar se paga con dos victorias sobre Aethon Sellado (antes: el jefe de Aethon Recuerdo). La puerta 100 no cambia.
- Contador de victorias sobre el dios por jugador (`JugadorCazaJefes.VecesAethonSellado`), guardado en el jugador y enviado a su dueño por el mensaje 21 de EcoRed.

## Botín de Aethon Sellado
- Al morir por daño entrega las tres geometrías solares, la mascota Pequeño Recuerdo de Aethon y la montura Andar Estelar.
- Geometrías y mascota: a cada jugador presente, solo lo que le falte (también a quien cayó en la pelea). Montura: una por victoria, para el objetivo del dios, si no la lleva.
- La derrota (la presa cae y el dios se disuelve) sigue sin dar botín.

## Jefes
- Aethon Recuerdo (las tres formas) ya no es un jefe a efectos de interfaz: sin icono de jefe y sin barra de vida. Su código y sus reglas internas se conservan para un uso posterior.

## Multijugador
- Diálogo de ambiente entre dos Eternos que se acercan por primera vez en un mundo: cinco líneas en el chat, una vez por pareja, sin efecto mecánico.
- El aviso privado de la montura ya no intenta escribir a una ranura sin conexión.

## Pendiente sobre este binario
- Lista completa de diez bancos: `bash tools/repite_bancos_v6244.sh`.
