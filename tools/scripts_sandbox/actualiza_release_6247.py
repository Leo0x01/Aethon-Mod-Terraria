#!/usr/bin/env python3
"""actualiza_release_6247.py — corrige el cuerpo del Release v6.247 en GitHub con las notas
definitivas (el conteo de claves de localización). El token se usa solo en la cabecera,
nunca se imprime ni se guarda en otro sitio."""
import json
import urllib.request

REPO = 'Leo0x01/Aethon-Mod-Terraria'
NOTAS = '/home/z/my-project/Aethon-Mod-Terraria/notas_v6.247.md'

tok = open('/home/z/my-project/.github_token', encoding='utf-8').read().strip()
cab = {'Authorization': f'Bearer {tok}', 'User-Agent': 'aethon-publica', 'Accept': 'application/vnd.github+json'}

req = urllib.request.Request(f'https://api.github.com/repos/{REPO}/releases/tags/v6.247', headers=cab)
rel = json.load(urllib.request.urlopen(req))
cuerpo = open(NOTAS, encoding='utf-8').read()
datos = json.dumps({'body': cuerpo}).encode()
req2 = urllib.request.Request(f"https://api.github.com/repos/{REPO}/releases/{rel['id']}",
                              data=datos, headers=cab, method='PATCH')
resp = json.load(urllib.request.urlopen(req2))
print(f"release {resp.get('id')} actualizado · cuerpo de {len(cuerpo)} caracteres · v6.247")
