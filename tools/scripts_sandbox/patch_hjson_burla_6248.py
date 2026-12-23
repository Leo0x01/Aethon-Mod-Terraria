#!/usr/bin/env python3
"""patch_hjson_burla_6248.py — añade el bloque Eco.Burla (la burla ante la muerte, v6.248)
a los dos archivos de localización, justo después del bloque Eco.Evento."""
from pathlib import Path

RAIZ = Path('/home/z/my-project/Aethon-Mod-Terraria/AethonMod/Localization')

BLOQUES = {
    'es-ES_Mods.AethonMod.hjson': [
        'Otra vez en el suelo. Te levantas tan rápido que ya ni me impresiona.',
        'Has muerto. Descansa un poco: yo he esperado cosas mucho más largas que tu siesta.',
        '¿Otra? Confundes romperte con terminarte. Aún no has aprendido la diferencia.',
        'Te has caído. El mundo te escupe y tú vuelves a entrar caminando. Qué obstinación tan deliciosa.',
        'Muerto. Yo llevo la cuenta por los dos: ni tú ni yo sabemos cómo se siente acabar de verdad.',
        'Quédate un momento ahí abajo. A mí también me gustó la oscuridad, antes de tener ojos.',
    ],
    'en-US_Mods.AethonMod.hjson': [
        'On the floor again. You get up so fast it no longer impresses me.',
        'You died. Rest a little: I have waited for far longer things than your nap.',
        'Another one? You confuse breaking with ending. You have yet to learn the difference.',
        'You fell. The world spits you out and you walk right back in. Such a delicious stubbornness.',
        'Dead. I keep count for the both of us: neither of us knows how it feels to truly end.',
        'Stay down there a moment. I too liked the darkness, before I had eyes.',
    ],
}

for nombre, frases in BLOQUES.items():
    ruta = RAIZ / nombre
    texto = ruta.read_text(encoding='utf-8')
    assert 'Burla: {' not in texto, f'{nombre}: el bloque Burla ya existe'
    marcas = [i for i, linea in enumerate(texto.split('\n')) if linea.startswith('\t\tPilares3: ')]
    assert len(marcas) == 1, f'{nombre}: esperaba una línea Pilares3, hay {len(marcas)}'
    lineas = texto.split('\n')
    fin = marcas[0] + 1
    assert lineas[fin] == '\t}', f'{nombre}: esperaba el cierre del bloque Evento, encontré {lineas[fin]!r}'
    bloque = ['\tBurla: {'] + [f'\t\tMuerte{i + 1}: {frase}' for i, frase in enumerate(frases)] + ['\t}']
    lineas[fin + 1:fin + 1] = bloque
    ruta.write_text('\n'.join(lineas), encoding='utf-8')
    print(f'{nombre}: bloque Burla con {len(frases)} frases insertado tras la línea {fin + 1}')
