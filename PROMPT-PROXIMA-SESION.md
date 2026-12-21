# PROMPT DE LA PRÓXIMA SESIÓN — tras la v6.239

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.239` (a la par de `main`), con la misma casa de siempre: compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` (necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta) y los bancos del arnés. Hablar en español es regla de la casa, nada de referencias a cosas ajenas al mod (ni en el código ni en sus comentarios), y todo lo que se termina se sube a GitHub en el momento.

**Si el sandbox se recicló y el clon del repositorio desapareció** (ocurrió en la v6.238 y otra vez en la v6.239): clonar de nuevo con `bash /home/z/my-project/scripts/git_con_token.sh clone https://github.com/Leo0x01/Aethon-Mod-Terraria.git Aethon-Mod-Terraria`, situarse en `wip/v6.239` (o `main`, ya a la par) y restaurar el entorno con `bash tools/restaura_entorno_v6227.sh`. El arnés viaja en el repo (`tools/arnes_v6224/`); los tarballs de respaldo, `scripts/` y el token sobreviven en `/home/z/my-project/`.

## Lo que queda de la v6.239

La versión está terminada, medida y publicada. Solo queda lo que este sandbox no puede hacer:

1. **Verlo en el juego** (la lista completa está en la sección 9 de `ATAQUE-DEFINITIVO-v6.239.md`):
   - **el /aethon con internet**: el título al instante y, un segundo después, el veredicto — «TIENES LA ÚLTIMA PUBLICADA: v6.239» o «HAY UNA MÁS NUEVA: v… — actualiza en …»; sin internet, el aviso claro de «no se pudo comprobar»; repeado antes de 10 minutos, el veredicto sale al instante (memoria);
   - **el sello en el libro**: la última línea del tooltip del Grimorio del Eterno, en las cuatro ventanas del conmutador;
   - **la tinta del primer día**: con un personaje NUEVO (sin grimorio) entrar a un mundo — el aviso violeta y la Tinta del Cometa en la mano; salir y volver a entrar: nada se repite;
   - **la llegada a la llamada**: romper la tinta de día — el mar de bruma a un paso, el altar de la consagración puesto, el Grimorio Dormido flotando dentro; tomarlo: el Eterno en la mano, «Por fin.» y el mandato del altar a los ~4 s; el lugar queda limpio;
   - **las negativas**: con el Eterno encima o con un libro ya dormido esperándote, la tinta explica por qué el cielo no insiste.
2. **Si algo no gusta a la vista o al ritmo**, son constantes:
   - la memoria del veredicto: `SelloDeVersionSistema.MemoriaDelCielo` (10 minutos);
   - el margen del cielo: el `Timeout` del `HttpClient` de `SelloDeVersionSistema.Vuelo` (6 segundos);
   - los tintes del sello: `TinteDelSello` (178, 110, 236) y el violeta del aviso (150, 60, 220);
   - el aviso de la tinta: la clave `Mods.AethonMod.Entrada.Tinta`;
   - la entrega: solo sin grimorio y sin tinta — `RegaloDeEntradaSistema.EntregarTinta`.
3. **La consulta del sello es sin token** (repo público, límite de 60/h por IP): si algún día el juego la pide miles de veces, repasar que nadie llame `Comprobar` por tick — solo el /aethon y su memoria de 10 minutos.

## Lo que YA está hecho y no hay que repetirlo
- **EL SELLO DE LA VERSIÓN**: `/aethon` (SelloDeVersionSistema + SelloDeVersionComando) contra `releases/latest` de GitHub — hilo propio con `HttpClient`, candado, etiqueta sacada del JSON a mano, comparación numérica `System.Version`, veredictos localizados y recordados 10 minutos; la línea del sello en el tooltip del Grimorio del Eterno (clave `Sello.LineaTooltip`).
- **LA TINTA DEL PRIMER DÍA**: la Tinta del Cometa llega sola al que entra sin su grimorio (una por mundo por jugador, `tintaDeEntrada` en el guardado; `OlvidarTinta` para la página en blanco); la llegada misma no se tocó — la tinta ya la llamaba (`ForzarCaida`).
- **DOS CURAS DEL PRELUDIO DEL BANCO**: (1) el destino cero — los `ai` del nacimiento de la bruma NO viajan en servidores dedicados; la bruma lee ahora su destino de su propia posición (`BrumaDeLlegadaProyectil.AI`: `Center + (0, 60)`, la escena jamás se mueve); (2) la ventana del bobbing — `QuitarPendiente` usa ahora ±96/±140 (el radar de la v6.51.1): la pendiente sobrevivía a su propia toma y el reconciliador devolvía un libro fantasma.
- **El banco `definitivo239`**: TODO lo del banco de la v6.238 (75 comprobaciones) + el preludio de la llegada y el sello (18 nuevas), corriendo sin jefe primero y engendrando al dios al cerrar; tope 230 s. `V6238.cs` retirado; el generador es `scripts/crea_banco_v6239.py`.
- La localización nueva: bloque `Sello` (7 claves) + `Entrada.Tinta`, en `es-ES` y `en-US`, paridad 0 fallos (410 claves literales).
- Los ocho bancos del arnés en verde sobre el binario entregado (md5 `84196f8d0cb2851a150d1a8b9b40b616`).
- Los documentos de la versión: `CHANGES_v6.239.md`, `notas_v6.239.md`, `INFORME-CONTINUACION-v6.239.md` y `ATAQUE-DEFINITIVO-v6.239.md`.
