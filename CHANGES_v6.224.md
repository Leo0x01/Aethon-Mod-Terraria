# Cambios de la v6.224 (rama wip/v6.224)

Aethon, el Grimorio Eterno — tModLoader. Compila con 0 errores y 0 avisos; la auditoría
de texturas contra lo que viaja en el .tmod da 0 fallos (136,5 MB de imágenes, lado
máximo 3840 px). El .tmod pesa 39 193 041 B (md5 874e21034cb09644c7b4c5611ab51578).

1. **Ira de un Ser Exterior**: el daño ya no se reparte por toda la pantalla. El haz
   golpea con proyectiles reales por la vía estándar del juego, así que solo dañan a
   los enemigos que están en la trayectoria del ataque, tanto desde el grimorio como
   desde sus armas.
2. **Set nuevo de armas de estela**: se borraron las 27 armas anteriores de la librería
   (las texturas siguen en el proyecto para reutilizarlas) y se crearon diez armas con
   texturas que no se habían usado: Veredicto del Alba (orbita a su presa y la golpea
   cada vuelta), Trueno del Eco (atraviesa y su eco repite el golpe a medio daño doce
   ticks después), Columna del Cielo (tres rayos escalonados que caen del punto donde
   apuntaste), Ojos del Espejo (renace delante del que lo recibe y sigue avanzando),
   Vela del Alba (persigue), Cuerno de la Marea (empuja solo hacia delante), Reloj de
   las Dos Lunas (péndulo que cuelga del ancla y barre en arco), Abanico de Plumas
   (marea en S con ±32 px reales), Prisma de los Siete Ángulos (siete tintes, golpe de
   área cada 20 ticks) y Arpa de Estrellas (rebota hasta siete veces). Todas usan la
   biblioteca de estelas; 1 de plata y maestría de madera para practicar.
3. **La Flor del Recuerdo** pasa a dibujarse con la biblioteca de estelas.
4. **Ira de un Ser Exterior**: el haz lleva polvo de runas diminutas, doce láminas
   distintas con el color del ataque.
5. **Andar Estelar**: el +10 % de daño del buff también se aplica a los golpes manuales
   de las armas de la librería y se ve en la línea de daño del grimorio.
6. **Andar Estelar (montura)**: se quitó la restricción de usar solo el grimorio;
   desde la montura se puede usar todo.
7. **Metrónomo Tardío rehecho**: cubo 3D de verdad (seis paneles con ventana al
   espacio y paralaje, esfera solar de 209 vértices que gira y late, cierre de 30
   ticks, brillo de 18 y estallido), golpea hasta tres veces con un compás de 22 ticks,
   se cierra y estalla a 160 px. Texturas: espacio aclarado, aro blanco de 7 px por
   panel, estrellas. La Bolsa de las Armas de Efectos entrega las diez armas nuevas y
   el Metrónomo Tardío (su texto está al día en español e inglés).
8. **Arreglo del Metrónomo Tardío (cazado por el banco)**: la esfera moría al nacer —
   su AI leía `Projectile.ai[3]`, una ranura que este tModLoader no tiene
   (`Projectile.ai` solo trae tres; `NPC.ai` sí trae cuatro). La excepción era
   silenciosa y el cubo nunca golpeaba, se cerraba ni estallaba dentro del juego. La
   edad total del cubo vive ahora en un campo propio de la instancia.

## Qué está verificado

- Compilación 0/0 y auditoría de texturas 0 fallos contra lo que viaja en el .tmod.
- **El arnés de la v6.224 en servidor dedicado, TODO EN VERDE**:
  - `armas224` — 67/67: las diez armas (compás, recetas, nombres y consejos en
    español e inglés, nombres de juego de los diez proyectiles para los mensajes de
    muerte, veinte texturas sanas sin repetición), las 23 armas viejas borradas con sus
    PNG intactos, la bolsa de 11, la Ira del grimorio hiriendo SOLO con el cono (siete
    pruebas de `Colliding`), el giro del rumbo de la conducta y las runas sembradas.
  - `metronomo224` — 57/57: el cubo 3D auditado textura a textura, la postura real de
    cada fase, el multi-hit de deriva (tres golpes con compás de 22 ticks), el
    estallido de área que hiere una vez más y a nadie después, y las tres escenas
    (presa, sin presa, presa muerta).
  - `estelar224` — 12/12: el factor 1 desmontado, el +10 % montado/presentado, la
    cerradura de armas retirada de verdad (montado se usa cualquier cosa, también la
    espada de madera), la línea de daño del grimorio con el factor y el golpe manual
    de la librería con el +10 %.
- Sin GPU en el entorno de desarrollo: el cubo se comprobó con un rasterizador por
  software y con un modelo de visión además del banco del servidor; el dibujo vivo
  dentro del juego en cliente con GPU no está probado aquí.

El arnés completo (los tres bancos y sus informes) vive en `tools/arnes_v6224/` del
repositorio, y la rama `wip/v6.224` lleva todo empujado a GitHub en cada paso.
