"""Abre uma issue P1 por achado crítico/alto, ligada a uma Feature, sem duplicar.

O repositório é público: a issue leva só regra, local e link, sem evidência de exploração.
"""
import json
import os
import pathlib
import re
import urllib.error

from comum import api, api_lista

LIMITE = 30  # issues novas por execução; o restante entra na próxima
FEATURE_PADRAO = "Feature: segurança da aplicação (esteira D12)"


def limpar(texto):
    """Remove marcação e menções: o texto vem de relatórios gerados a partir do código do PR."""
    return re.sub(r"\s+", " ", re.sub(r"[<>`@\[\]|*]", " ", str(texto))).strip()[:200]


def marcador(chave):
    return f"<!-- esteira:{re.sub(r'[^A-Za-z0-9:._/-]', '_', chave)} -->"


def garantir_rotulo(nome, cor, descricao):
    try:
        api("POST", "/labels", {"name": nome, "color": cor, "description": descricao})
    except urllib.error.HTTPError as erro:
        if erro.code != 422:  # 422: já existe
            raise


def com_marcador(rotulo, marca):
    """Issues (não PRs) com o rótulo e o marcador, da mais antiga para a mais nova."""
    return sorted((i for i in api_lista(f"/issues?state=all&labels={rotulo}")
                   if "pull_request" not in i and marca in (i["body"] or "")),
                  key=lambda i: i["number"])


def garantir_issue(rotulo, chave, titulo, corpo):
    """Devolve (issue, nova). Reabre se estava fechada."""
    marca = marcador(chave)
    existentes = com_marcador(rotulo, marca)
    if existentes:
        issue = existentes[0]
        if issue["state"] == "closed":
            api("PATCH", f"/issues/{issue['number']}", {"state": "open"})
            print(f"Reaberta: #{issue['number']}")
        return issue, False
    nova = api("POST", "/issues", {"title": titulo, "body": f"{corpo}\n\n{marca}", "labels": [rotulo]})
    # Duas execuções ao mesmo tempo podem criar a mesma issue: fica a mais antiga.
    primeira = next(iter(com_marcador(rotulo, marca)), nova)
    if primeira["number"] < nova["number"]:
        api("PATCH", f"/issues/{nova['number']}", {"state": "closed", "state_reason": "not_planned"})
        return primeira, False
    print(f"Criada: #{nova['number']}")
    return nova, True


def feature():
    """A Feature citada no PR ("Feature: #N") ou a Feature padrão da esteira."""
    citada = re.search(r"^\s*Feature:\s*#(\d+)\s*$", os.environ.get("PR_BODY") or "", re.I | re.M)
    if citada:
        try:
            issue = api("GET", f"/issues/{citada.group(1)}")
            if "pull_request" not in issue and any(r["name"].lower() == "feature" for r in issue["labels"]):
                return issue
        except urllib.error.HTTPError as erro:
            if erro.code not in (404, 410):
                raise
        print(f"::warning::#{citada.group(1)} não é uma issue com o rótulo feature; usando a Feature padrão.")
    return garantir_issue("feature", "feature-padrao", FEATURE_PADRAO,
                          "Reúne os achados críticos e altos da esteira de segurança. "
                          "Explicação: `estudo/d12/esteira.md`.")[0]


def principal():
    achados = [a for arquivo in sorted(pathlib.Path("achados").glob("*.json"))
               for a in json.loads(arquivo.read_text(encoding="utf-8"))]
    if not achados:
        print("Nenhum achado crítico ou alto.")
        return
    garantir_rotulo("P1", "B60205", "Achado crítico ou alto da esteira de segurança")
    garantir_rotulo("feature", "0E8A16", "Funcionalidade que agrupa o trabalho")
    pai = feature()
    execucao = (f"{os.environ['GITHUB_SERVER_URL']}/{os.environ['GITHUB_REPOSITORY']}"
                f"/actions/runs/{os.environ['GITHUB_RUN_ID']}")
    novas = 0
    for a in achados:
        if novas >= LIMITE:
            print(f"::warning::Limite de {LIMITE} issues por execução; rode de novo para as demais.")
            break
        corpo = "\n".join([
            f"- **Severidade:** {limpar(a['severidade'])}",
            f"- **Achado:** {limpar(a['detalhe'])}",
            f"- **Referência:** {a['url'] if a['url'].startswith('https://') else '-'}",
            f"- **Execução:** {execucao}",
            f"- **Feature:** #{pai['number']}",
            "",
            "Feche ao corrigir ou aceitar o risco. Se o achado voltar, a esteira reabre esta issue.",
        ])
        issue, nova = garantir_issue("P1", a["chave"], f"[P1] {limpar(a['titulo'])}", corpo)
        if not nova:
            continue
        novas += 1
        try:
            api("POST", f"/issues/{pai['number']}/sub_issues", {"sub_issue_id": issue["id"]})
        except urllib.error.HTTPError as erro:
            print(f"::warning::#{issue['number']} não virou sub-issue (HTTP {erro.code}); "
                  "a ligação fica no texto.")
    print(f"{len(achados)} achado(s), {novas} issue(s) nova(s), Feature #{pai['number']}.")


if __name__ == "__main__":
    principal()
