#!/usr/bin/env python3
"""comprueba_doc_v6248.py — reabre el documento de cambios y comprueba encabezados, tablas y restos."""
import re, sys
from docx import Document
d = Document(sys.argv[1])
paras = [p for p in d.paragraphs if p.text.strip()]
heads = [(p.style.name, p.text) for p in paras if p.style.name.startswith('Heading')]
texto = '\n'.join(p.text for p in paras) + '\n'.join(c.text for t in d.tables for f in t.rows for c in f.cells)
print('encabezados:', len(heads), '| nivel 1:', sum(1 for s, _ in heads if s == 'Heading 1'))
print('tablas:', len(d.tables), '| filas:', [len(t.rows) for t in d.tables])
vacias = sum(1 for t in d.tables for f in t.rows for c in f.cells if not c.text.strip())
print('celdas vacías:', vacias)
for marca in ['【', 'XXX', 'TODO', 'undefined', 'NaN', '____', '**', '#', '|---|', '【】']:
    if marca in texto:
        print('RESTO:', marca, texto.count(marca))
iguales = [t[:60] for t in [p.text for p in paras] if len(t) > 40]
dup = {t for t in iguales if iguales.count(t) > 1}
print('párrafos repetidos:', len(dup))
