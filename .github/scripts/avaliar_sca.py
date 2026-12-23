"""Portão do SCA: vulnerabilidades (dotnet list package) e licenças dos pacotes NuGet, diretos e transitivos.

Interpreta o JSON porque `dotnet list package --vulnerable` termina com 0 mesmo com achados.
"""
import json
import pathlib
import re
import subprocess

from comum import aceites, concluir

LICENCAS = pathlib.Path(".github/seguranca/licencas.json")
SAIDA = pathlib.Path("relatorio-sca")


def projetos():
    return sorted(p for p in pathlib.Path(".").glob("**/*.csproj"))


def listar(projeto):
    subprocess.run(["dotnet", "restore", str(projeto)], check=True)
    texto = subprocess.run(
        ["dotnet", "list", str(projeto), "package", "--vulnerable", "--include-transitive", "--format", "json"],
        check=True, stdout=subprocess.PIPE, encoding="utf-8").stdout
    return ler_json(texto)


def ler_json(texto):
    # Uma restauração implícita pode escrever linhas antes do JSON.
    dados, _ = json.JSONDecoder().raw_decode(texto[texto.index("{"):])
    if any(p.get("level") == "error" for p in dados.get("problems", [])):
        raise SystemExit(f"dotnet list package informou erro: {dados['problems']}")
    if not dados.get("projects"):
        raise SystemExit("dotnet list package não devolveu nenhum projeto")
    return dados


def vulnerabilidades(relatorio):
    """Produz (pacote, versão, severidade, url, GHSA)."""
    for projeto in relatorio["projects"]:
        for alvo in projeto.get("frameworks", []):
            for pacote in alvo.get("topLevelPackages", []) + alvo.get("transitivePackages", []):
                for v in pacote.get("vulnerabilities", []):
                    url = v["advisoryurl"]
                    yield pacote["id"], pacote["resolvedVersion"], v["severity"].lower(), url, url.rstrip("/").split("/")[-1]


def licenca(nuspec):
    achado = re.search(r'<license\s+type="expression"[^>]*>([^<]+)</license>', nuspec)
    return achado.group(1).strip() if achado else None


def licenca_permitida(expressao, permitidas):
    if not expressao or "(" in expressao:
        return False  # expressão desconhecida ou composta: exige exceção registrada
    if " OR " in expressao and " AND " in expressao:
        return False
    if " OR " in expressao:
        return any(p.strip() in permitidas for p in expressao.split(" OR "))
    return all(p.strip() in permitidas for p in expressao.split(" AND "))


def licencas(projeto):
    """Produz (pacote, versão, licença) a partir do que foi restaurado."""
    ativos = json.loads((projeto.parent / "obj/project.assets.json").read_text(encoding="utf-8-sig"))
    pastas = [pathlib.Path(p) for p in ativos["packageFolders"]]
    for nome, dados in ativos["libraries"].items():
        if dados["type"] != "package":
            continue
        pacote, versao = nome.split("/")
        arquivos = [p / dados["path"] / f"{pacote.lower()}.nuspec" for p in pastas]
        arquivo = next((a for a in arquivos if a.exists()), None)
        texto = arquivo.read_text(encoding="utf-8-sig", errors="replace") if arquivo else ""
        yield pacote, versao, licenca(texto)


def principal():
    SAIDA.mkdir(exist_ok=True)
    lista = projetos()
    if not lista:
        raise SystemExit("Nenhum .csproj encontrado")
    vulneraveis, pacotes = {}, {}
    for projeto in lista:
        relatorio = listar(projeto)
        (SAIDA / f"vulnerabilidades-{projeto.stem}.json").write_text(
            json.dumps(relatorio, indent=2), encoding="utf-8")
        for pacote, versao, severidade, url, ghsa in vulnerabilidades(relatorio):
            vulneraveis.setdefault((pacote, ghsa), (versao, severidade, url, set()))[3].add(projeto.stem)
        for pacote, versao, codigo in licencas(projeto):
            pacotes[(pacote, versao)] = codigo

    politica = json.loads(LICENCAS.read_text(encoding="utf-8"))
    excecoes = {nome.lower() for nome in politica["excecoes"]}
    recusadas = sorted((p, v, l) for (p, v), l in pacotes.items()
                       if p.lower() not in excecoes and not licenca_permitida(l, politica["permitidas"]))
    (SAIDA / "licencas.json").write_text(json.dumps(
        [{"pacote": p, "versao": v, "licenca": l} for (p, v), l in sorted(pacotes.items())],
        indent=2, ensure_ascii=False), encoding="utf-8")

    aceitos = aceites("sca")
    achados, linhas = [], [f"{len(lista)} projetos, {len(pacotes)} pacotes, {len(vulneraveis)} vulnerabilidade(s)."]
    for (pacote, ghsa), (versao, severidade, url, usado) in sorted(vulneraveis.items()):
        aceito = (ghsa.lower(), pacote.lower()) in aceitos
        linhas.append(f"- {severidade}: {pacote} {versao}, {ghsa} ({', '.join(sorted(usado))})"
                      + (" - risco aceito" if aceito else ""))
        # Severidade desconhecida é tratada como grave.
        if severidade not in ("low", "moderate") and not aceito:
            achados.append({
                "chave": f"sca:{ghsa}:{pacote}",
                "titulo": f"SCA: {pacote} {versao} vulnerável ({ghsa})",
                "severidade": severidade,
                "detalhe": f"Usado em: {', '.join(sorted(usado))}",
                "url": url,
            })
    linhas += [f"- licença não permitida: {p} {v} ({l or 'sem código SPDX'})" for p, v, l in recusadas]
    concluir("sca", achados, linhas, bloqueia=bool(achados or recusadas))


if __name__ == "__main__":
    principal()
