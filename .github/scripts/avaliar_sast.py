"""Portão do SAST: em PR, bloqueia alerta CodeQL crítico ou alto que ainda não existe na main."""
import os
import urllib.error

from comum import api, api_lista, concluir

MAIN = "refs/heads/main"


def alertas(ref):
    return api_lista(f"/code-scanning/alerts?tool_name=CodeQL&ref={ref}")


def main_ja_analisada():
    try:
        return bool(api("GET", f"/code-scanning/analyses?tool_name=CodeQL&ref={MAIN}&per_page=1"))
    except urllib.error.HTTPError as erro:
        # Sem nenhuma análise, o GitHub responde 404 "no analysis found".
        if erro.code == 404 and b"no analysis found" in erro.read():
            return False
        raise


def principal():
    em_pr = os.environ["GITHUB_EVENT_NAME"] == "pull_request"
    # "state" é o estado geral do alerta; o de most_recent_instance é o da ref consultada.
    # Só sai da conta o que está comprovadamente fechado: na dúvida, o alerta conta.
    graves = [a for a in alertas(os.environ["GITHUB_REF"])
              if a.get("state") != "dismissed"
              and (a.get("most_recent_instance") or {}).get("state") not in ("fixed", "dismissed")
              and a["rule"].get("security_severity_level") in ("critical", "high")]

    linha_de_base = main_ja_analisada()
    linhas = []
    if em_pr and linha_de_base:
        na_main = {a["number"] for a in alertas(MAIN)
                   if a["state"] in ("open", "dismissed")
                   and (a.get("most_recent_instance") or {}).get("state") != "fixed"}
        antigos = [a for a in graves if a["number"] in na_main]
        graves = [a for a in graves if a["number"] not in na_main]
        linhas.append(f"{len(antigos)} alerta(s) crítico(s)/alto(s) já existiam na main e não bloqueiam.")
    elif em_pr:
        linhas.append("A main ainda não tem análise CodeQL: este PR só forma a linha de base e **não bloqueia**.")
    else:
        linhas.append("Execução fora de PR: abre issues, mas não bloqueia.")

    achados = []
    for a in graves:
        local = (a.get("most_recent_instance") or {}).get("location") or {}
        onde = f"{local.get('path', '?')}:{local.get('start_line', '?')}"
        achados.append({
            "chave": f"sast:alerta-{a['number']}",
            "titulo": f"SAST: {a['rule'].get('description') or a['rule']['id']}",
            "severidade": a["rule"]["security_severity_level"],
            "detalhe": f"Regra {a['rule']['id']} em {onde}",
            "url": a["html_url"],
        })
        linhas.append(f"- {a['rule']['security_severity_level']}: {a['rule']['id']} em {onde}")
    linhas.append(f"{len(achados)} achado(s) crítico(s)/alto(s) para tratar.")
    concluir("sast", achados, linhas, bloqueia=em_pr and linha_de_base and bool(achados))


if __name__ == "__main__":
    principal()
