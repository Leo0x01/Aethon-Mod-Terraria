# CHANGES v6.243

## Red (hallazgos de la auditoría)
- El altar activo viaja a los clientes: mensaje 19 de EcoRed (broadcast al cambiar, respuesta al que entra y lo pide). El mapa del cliente ya no marca «(ACTIVO)» la copia equivocada.
- La presentación del Grimorio Dormido (ai[3]) llega al servidor desde el cliente: mensaje 20. El SyncNPC de la autoridad la reparte; ya no se borra.

## Jefes
- El drenaje de la trampa del Motor Divino usa el plazo de inmunidad de los jefes (ImmunityCooldownID.Bosses).
- El ojo soldado pasa por el ciclo de muerte (checkDead) antes de disolverse en tinta.

## Higiene
- Los estáticos de diagnóstico (cine de las brumas, familia del sello, haz) se reinician al salir del mundo (LimpiezaDeDiagnosticoSistema).
- Los avisos por chat de EcoRed a prueba del proceso sin cabeza: sin chat no hay aviso, y eso no es un fallo del juego (la excepción que salía en cada corrida del banco de La Llegada).

## Verificado en esta pasada (ya estaba corregido)
- A7 (NPC.target acotado) y D14 (comentarios y números de las bolsas).

## Pendiente del dueño
- A5 (botín y progresión del jefe del nivel 120), B2, A11. A13 queda con su mitigación.
