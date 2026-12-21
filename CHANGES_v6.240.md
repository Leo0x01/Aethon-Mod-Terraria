# CHANGES v6.240

Base: v6.238 (la v6.239 quedó deshecha por completo).

## La Llegada
- La Tinta de la Llegada (el ítem existente) se entrega al entrar al mundo si el jugador no la lleva; nunca se duplica.
- El altar de la consagración se coloca también cuando el terreno junto al punto tiene escalones: prueba los anclajes vecinos y el libro nace centrado sobre el altar que se colocó.
- Al tomar el libro, la pendiente de la llegada se apaga por el nombre del destinatario: ya no vuelve a nacer un Grimorio Dormido fantasma sobre el altar.
- La bruma usa su propia posición como destino de respaldo si el destino que viaja en `ai` llega a cero.

## Desarrollo
- Banco nuevo del arnés `llegada240` (`tools/arnes_v6224/V6240.cs`) y guion de los nueve bancos (`tools/repite_bancos_v6240.sh`).

## Sin cambios
- Bolsa de la Cría, disparadores automáticos de La Llegada, pelea de Aethon Sellado y el resto de sistemas. Los defectos hallados en la auditoría están documentados, no corregidos.
