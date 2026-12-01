#!/usr/bin/env python3
# Post-proceso y verificación del informe docx: quita <w:pgNumType/> vacíos (portada) y reopened con python-docx.
import os
import zipfile
from collections import Counter
from docx import Document

RUTA = "/home/z/my-project/download/Informe_Auditoria_Estadisticas_Grimorio_v6.189.docx"
tmp = RUTA + ".tmp"
with zipfile.ZipFile(RUTA) as zin, zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED) as zout:
    for it in zin.infolist():
        data = zin.read(it.filename)
        if it.filename == "word/document.xml":
            s = data.decode("utf-8")
            n = s.count("<w:pgNumType/>")
            data = s.replace("<w:pgNumType/>", "").encode("utf-8")
            print("pgNumType vacios eliminados:", n)
        zout.writestr(it, data)
os.replace(tmp, RUTA)

doc = Document(RUTA)
heads = [(p.style.name, p.text) for p in doc.paragraphs if p.style.name.lower().startswith("heading")]
print("encabezados:", dict(Counter(h[0] for h in heads)))
print("H1:", [h[1] for h in heads if h[0].lower() == "heading 1"])
print("H2:", [h[1] for h in heads if h[0].lower() == "heading 2"])
print("tablas:", len(doc.tables), "| imagenes inline:", len(doc.inline_shapes))
print("filas por tabla:", [len(t.rows) for t in doc.tables])
texto = "\n".join(p.text for p in doc.paragraphs)
for t in doc.tables:
    for r in t.rows:
        for c in r.cells:
            texto += "\n" + c.text
for marca in ("XXX", "TODO", "待补充", "【", "____", "undefined", "NaN", "**", "|---|", "no encontrada", "(se corrige"):
    k = texto.count(marca)
    if k:
        print("MARCA", repr(marca), k)
print("OK post", os.path.getsize(RUTA) // 1024, "KB")
