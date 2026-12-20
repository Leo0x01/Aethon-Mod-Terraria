# PROMPT DE LA PRÓXIMA SESIÓN — tras la v6.237

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.237` (a la par de `main`), con la misma casa de siempre: compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` (necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta) y los bancos del arnés. Hablar en español es regla de la casa, nada de referencias a cosas ajenas al mod (ni en el código ni en sus comentarios), y todo lo que se termina se sube a GitHub en el momento.

## Lo que queda de la v6.237

La versión está terminada, medida y publicada. Solo queda lo que este sandbox no puede hacer:

1. **Verlo en el juego** (la lista completa está en la sección 13 de `ATAQUE-DEFINITIVO-v6.237.md`):
   - **el grito**: al cruzar el 33 % (tras el rugido y la atracción de las sombras) el dios queda clavado, grita y salen tres ondas expansivas; cada una quita 11 de vida si tienes 12 o más, y nada si tienes menos;
   - **la ola de bruma y el aro**: del centro del dios sale una bruma densa que crece más allá de la pantalla; al pasar su frente por el límite nace el aro circular con el universo dentro, y se vuelve entero;
   - **la cámara**: mientras nace el aro está en el jefe y el jugador no escapa de las sombras; en cuanto el aro está hecho, vuelve al jugador;
   - **la ley del aro**: caminando contra el aro no se pasa, el impulso muere y, en el roce, saltan chispas doradas y la pantalla tiembla un poco; quien queda fuera entra arrastrado y los bordes dorados arden mientras tanto; el aro no hiere;
   - **la Ira con el universo**: al encender cada barrido se ve **un solo ataque** — el cono dorado de la Ira, con el universo solo en sus bordes, nacido del centro de la figura y llegando mucho más allá del aro;
   - **el dios en bruma**: cuando nace el cubo, el dios desaparece dentro de la bruma; al irse la bruma solo queda la geometría, rodeada por los once ojos que cargan el ataque;
   - **las sombras del paisaje**: en el mundo interior hay una sombra por cada jefe devorado más una por cada 20 niveles de despertar (seis al 120 sin jefes devorados), nunca menos de una;
   - **el Arsenal**: con el Arsenal vacío y el despertar 40, el mensaje sale una sola vez y dice «vincula armas mágicas desde el altar»; un arma mágica sin consagrar no entra y el altar explica por qué.
2. **Si algo no gusta a la vista**, son constantes:
   - el tamaño del aro: `RADIO_DEL_ARO` (2000 px) de `AethonSelladoDefinitivo`;
   - el grosor y la luz del aro: `AroDelUniverso.SemianchoDelAro` (64 px), `ResuelloDelAro` (3 px) y el arder de sus bordes;
   - el velo: `AroDelUniverso.GradienteDelVelo` (240 px) y `TintaDelVelo`;
   - el grito: `GRITO_DAÑO_DE_LA_ONDA` (11), `GRITO_VIDA_QUE_LA_ONDA_NO_TOCA` (12), `GRITO_ONDA_POR_TICK` (60 px), `GRITO_ONDA_ALCANCE` (2600 px), `GRITO_ONDA_PRIMERA` · `GRITO_ONDA_CADA` · `GRITO_ONDAS` (10 · 30 · 3), todas en `AethonSelladoDefinitivo`;
   - la bruma del grito: `GRITO_BRUMA_ALCANCE` (2600 px), `GRITO_BRUMA_TERMINA` (110), `GRITO_BRUMA_SE_VA` (40);
   - el ritmo del nacimiento: `GRITO_ARO_NACE` (85), `GRITO_ARO_ENTERO` (115), `GRITO_SUELTA` (120) y `ARO_SE_APAGA_EN` (30);
   - la ley del aro: `JugadorPresoDelDefinitivo.RespiroDelAro` (72 px), `AlcanceDelAro` (2600 px), el tirón (`TirónDelAro` 0,20, `SueloDelTirón` 8, `TechoDelTirón` 64) y `EmpujonDelAro` (2 px);
   - la Ira fundida: `PerfilDeHaz.IraDelUniverso()` — el alcance de su golpe (`AlcanceDeColision` 0,76: hiere hasta 4560 px), su cono (`SemianguloDeColision` 0,28) y su plasma (`Plasma`);
   - los ojos: `ORBITA_DE_LA_GEOMETRIA` (180 px);
   - las sombras del paisaje: `CieloInteriorEterno.MAXIMO_DE_SOMBRAS` (33) y `CADA_DESPERTAR_SALE_UNA_SOMBRA` (20);
   - el Arsenal: `ArsenalDelGrimorio.DespertarDeLaRanura` (40 · 80 · 120).
3. **Si se juega en red**: el eco de pantalla del grito (temblor, destello, frentes visibles de las ondas y rugidos) solo lo ve y lo oye la máquina que manda; los invitados ven la bruma, el aro, el velo y la Ira, y reciben el daño de las ondas. Llevar ese eco a los invitados sería una mejora nueva (dispararlo en el dibujo del cliente con el reloj de la fase).
4. **El shader de la casa (`HazConcentrado`) no se recompiló** en esta versión: su herramienta no estaba en el entorno. Si hace falta cambiar sus fórmulas de color, hay que recuperar esa herramienta primero.

## Lo que YA está hecho y no hay que repetirlo
- El estudio del jefe de referencia y su círculo (solo lectura; la técnica se reescribió desde cero; el enlace vive en los documentos, no en el mod).
- El aro del universo nacido del grito, con sus ondas de 11 que nunca matan, la ola de bruma, la cámara que vuelve al jugador al quedar entero y la ley del aro.
- La Ira fundida con el universo en su contorno, nacida del centro de la geometría, que hiere hasta 4560 px.
- El dios que se funde en bruma, los ojos alrededor de la geometría cargando el ataque y las brumas de cada cambio.
- El Arsenal de las consagradas y su aviso de una vez desde el despertar 40.
- Las sombras del paisaje por jefe devorado y por despertar.
- Los ocho bancos del arnés en verde sobre el binario entregado (md5 `9f429e1d32e90fbae12f811d7cd920ec`), con `definitivo237` de 56 comprobaciones.
- Los documentos de la versión: `CHANGES_v6.237.md`, `notas_v6.237.md`, `INFORME-CONTINUACION-v6.237.md` y `ATAQUE-DEFINITIVO-v6.237.md`.
