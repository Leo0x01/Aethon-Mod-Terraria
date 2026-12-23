#!/usr/bin/env bash
# render_cambios_v6248.sh — genera el documento «Cambios desde la v6.220 e ideas», le pasa las
# comprobaciones del estilo, rellena el índice y lo renderiza a imágenes de página en /tmp/render.
set -u
cd /home/z/my-project || exit 1
DOC="/home/z/my-project/download/Cambios-desde-v6.220-e-ideas.docx"
PDF="/home/z/my-project/download/Cambios-desde-v6.220-e-ideas.pdf"
python3 scripts/genera_cambios_v6248.py || exit 2
python3 /home/z/my-project/skills/docx/scripts/postcheck.py "$DOC" | tail -3
python3 /home/z/my-project/skills/docx/scripts/add_toc_placeholders.py "$DOC" --auto | tail -1
cd /home/z/my-project/download || exit 1
soffice --headless --convert-to pdf "$DOC" >/dev/null 2>&1
rm -rf /tmp/render && mkdir -p /tmp/render
pdftoppm -r 60 -jpeg -jpegopt quality=60 "$PDF" /tmp/render/page
echo "páginas: $(ls /tmp/render | wc -l)"
python3 - <<'EOF'
import re, subprocess
f = "/home/z/my-project/download/Cambios-desde-v6.220-e-ideas.pdf"
n = int(re.search(r"Pages:\s+(\d+)", subprocess.run(["pdfinfo", f], capture_output=True, text=True).stdout).group(1))
for i in range(1, n + 1):
    t = subprocess.run(["pdftotext", "-f", str(i), "-l", str(i), "-layout", f, "-"], capture_output=True, text=True).stdout
    lineas = [l for l in t.split("\n") if l.strip()]
    heads = [l.strip()[:34] for l in lineas if re.match(r"^\s*(\d\.\s|\d\.\d\s|Anexo [AB]\.|\u00cdndice)", l)]
    print(f"p{i}: {len(t.split())} palabras | pies: {lineas[-1].strip()[:12]!r} | cabecera: {lineas[0].strip()[:22]!r} | {heads}")
EOF
