#!/usr/bin/env python3
"""Gera o site com Jekyll e confere links internos, âncoras e artefatos de formatação.

Uso (na raiz do repositório): python3 .claude/skills/nova-aula/scripts/verificar_site.py
Sai com código 1 se encontrar problemas, listando cada um.
"""
import os
import re
import subprocess
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
DESTINO = "/tmp/site-fde-lab/fde-lab"


def gerar():
    r = subprocess.run(
        ["jekyll", "build", "--baseurl", "/fde-lab", "-d", DESTINO],
        cwd=os.path.join(RAIZ, "docs"), capture_output=True, text=True)
    if r.returncode != 0:
        print(r.stdout + r.stderr)
        sys.exit("Falha no build do Jekyll.")


def conferir():
    base = os.path.dirname(DESTINO)
    problemas = []
    for pasta, _, arquivos in os.walk(DESTINO):
        for nome in arquivos:
            if not nome.endswith(".html"):
                continue
            pagina = os.path.join(pasta, nome)
            html = open(pagina, encoding="utf-8").read()
            origem = pagina.replace(base, "")
            for alvo, ancora in re.findall(r'href="(/fde-lab[^"#]*)(#[^"]*)?"', html):
                caminho = base + alvo + ("index.html" if alvo.endswith("/") else "")
                if not os.path.exists(caminho):
                    problemas.append(f"{origem}: link quebrado {alvo}")
                elif ancora and f'id="{ancora[1:]}"' not in open(caminho, encoding="utf-8").read():
                    problemas.append(f"{origem}: âncora inexistente {alvo}{ancora}")
            if "\\|" in html:
                problemas.append(f"{origem}: barra de escape visível (\\|)")
            if "[ ]" in re.sub(r"<(pre|code)[\s\S]*?</\1>", "", html):
                problemas.append(f"{origem}: lista de tarefas sem renderizar ([ ])")
    return problemas


if __name__ == "__main__":
    gerar()
    encontrados = conferir()
    for p in encontrados:
        print("PROBLEMA", p)
    print("Site OK." if not encontrados else f"{len(encontrados)} problema(s).")
    sys.exit(1 if encontrados else 0)
