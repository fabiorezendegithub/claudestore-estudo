"""Funções usadas pelos scripts da esteira de segurança (só biblioteca padrão)."""
import datetime
import json
import os
import pathlib
import urllib.request

ACEITES = pathlib.Path(".github/seguranca/riscos-aceitos.json")
PRAZO_MAXIMO = 90  # dias


def api(metodo, caminho, dados=None):
    """Chama a API do GitHub no repositório atual. Erro HTTP vira exceção."""
    pedido = urllib.request.Request(
        f"{os.environ['GITHUB_API_URL']}/repos/{os.environ['GITHUB_REPOSITORY']}{caminho}",
        method=metodo,
        data=None if dados is None else json.dumps(dados).encode(),
        headers={
            "Authorization": f"Bearer {os.environ['GITHUB_TOKEN']}",
            "Accept": "application/vnd.github+json",
            "Content-Type": "application/json",
        },
    )
    with urllib.request.urlopen(pedido, timeout=30) as resposta:
        corpo = resposta.read()
    return json.loads(corpo) if corpo else None


def api_lista(caminho):
    itens, pagina = [], 1
    while True:
        lote = api("GET", f"{caminho}&per_page=100&page={pagina}")
        itens += lote
        if len(lote) < 100:
            return itens
        pagina += 1


def aceites(analise, hoje=None):
    """Devolve {(id, alvo)} dos riscos aceitos e dentro do prazo. Registro inválido interrompe."""
    hoje = hoje or datetime.date.today()
    validos = set()
    for item in json.loads(ACEITES.read_text(encoding="utf-8"))["aceites"]:
        for campo in ("analise", "id", "alvo", "motivo", "mitigacao", "papel_aprovador", "feature"):
            if not item.get(campo):
                raise SystemExit(f"{ACEITES}: falta o campo '{campo}' em {item}")
        if item["analise"] not in ("sca", "dast"):
            raise SystemExit(f"{ACEITES}: 'analise' deve ser sca ou dast (SAST é dispensado no GitHub)")
        registro = datetime.date.fromisoformat(item["registrado_em"])
        revisao = datetime.date.fromisoformat(item["revisar_ate"])
        if registro > hoje or not 0 <= (revisao - registro).days <= PRAZO_MAXIMO:
            raise SystemExit(f"{ACEITES}: datas inválidas ou prazo acima de {PRAZO_MAXIMO} dias em {item['id']}")
        if item["analise"] != analise:
            continue
        if revisao < hoje:
            print(f"::warning::Aceite vencido em {revisao}: {item['id']} ({item['alvo']})")
            continue
        validos.add((item["id"].lower(), item["alvo"].lower()))
    return validos


def concluir(analise, achados, linhas, bloqueia):
    """Grava os achados críticos/altos, escreve o resumo e define o resultado do job."""
    pathlib.Path("achados").mkdir(exist_ok=True)
    pathlib.Path(f"achados/{analise}.json").write_text(
        json.dumps(achados, ensure_ascii=False, indent=2), encoding="utf-8")
    texto = "\n".join([f"## {analise.upper()}", "", *linhas, "",
                       f"**Resultado: {'BLOQUEADO' if bloqueia else 'liberado'}**", ""])
    print(texto)
    if os.environ.get("GITHUB_STEP_SUMMARY"):
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as resumo:
            resumo.write(texto + "\n")
    raise SystemExit(1 if bloqueia else 0)
