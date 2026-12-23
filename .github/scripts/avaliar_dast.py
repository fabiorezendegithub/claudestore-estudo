"""Portão do DAST: falha com alerta de risco Alto (riskcode 3) nos relatórios do ZAP.

O ZAP não tem nível "crítico": Alto é o mais grave.
"""
import json
import pathlib

from comum import aceites, concluir

PASTA = pathlib.Path("relatorio-dast")
ALVOS = {"web.json": "http://localhost:5000", "api.json": "http://localhost:5500"}
RISCOS = {"3": "alto", "2": "médio", "1": "baixo", "0": "informativo"}


def principal():
    aceitos = aceites("dast")
    achados, linhas = {}, []
    for arquivo, alvo in ALVOS.items():
        relatorio = json.loads((PASTA / arquivo).read_text(encoding="utf-8"))
        # O navegador do ZAP também chama a API a partir do Web: avalia os dois alvos nos dois arquivos.
        alertas = [(s["@name"].rstrip("/"), a) for s in relatorio.get("site", [])
                   if s["@name"].rstrip("/") in ALVOS.values() for a in s.get("alerts", [])]
        if alvo not in {s["@name"].rstrip("/") for s in relatorio.get("site", [])}:
            raise SystemExit(f"{arquivo}: o relatório não traz {alvo}; a varredura não cobriu o alvo")
        contagem = dict.fromkeys(RISCOS.values(), 0)
        for site, alerta in alertas:
            risco = str(alerta["riskcode"])
            contagem[RISCOS[risco]] += 1
            if risco != "3":
                continue
            regra, nome = str(alerta["pluginid"]), alerta["name"]
            # confidence 0 = marcado como falso positivo pelo ZAP
            if str(alerta.get("confidence")) == "0":
                continue
            if (regra, site) in aceitos:
                linhas.append(f"- alto, risco aceito: {nome} ({regra}) em {site}")
                continue
            linhas.append(f"- **alto**: {nome} ({regra}) em {site}")
            chave = f"dast:{regra}:{site}"
            achados.setdefault(chave, {
                "chave": chave,
                "titulo": f"DAST: {nome}",
                "severidade": "alto",
                "detalhe": f"Regra {regra} do ZAP em {site}, {len(alerta.get('instances', []))} ocorrência(s)",
                "url": f"https://www.zaproxy.org/docs/alerts/{regra}/",
            })
        linhas.append(f"- {arquivo}: " + ", ".join(f"{n} {r}" for r, n in contagem.items()))
    concluir("dast", list(achados.values()), linhas, bloqueia=bool(achados))


if __name__ == "__main__":
    principal()
