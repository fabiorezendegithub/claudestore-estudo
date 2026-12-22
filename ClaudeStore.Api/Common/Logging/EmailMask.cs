using System.Text.RegularExpressions;

namespace ClaudeStore.Api.Common.Logging;

// Máscara de e-mail do registro de falha (ADR 0001): troca cada endereço de e-mail por "***"
// e mantém o restante do texto intacto.
public static partial class EmailMask
{
    public const string Replacement = "***";

    public static string Apply(string text) => EmailRegex().Replace(text, Replacement);

    // Na dúvida, mascara mais. A parte local é tudo que não for espaço nem delimitador (inclui letras
    // Unicode, marcas combinantes e apóstrofo) ou um trecho entre aspas duplas; aspas simples, "=" e "{"
    // não a iniciam, para preservar o que envolve o endereço. O domínio dispensa o ponto.
    private const string LocalStart = @"[^\s@()<>\[\]{}"",;:\\“”«»'‘’`=]";
    private const string LocalRest = @"(?:(?!=['‘`])[^\s@()<>\[\]"",;:\\“”«»])*";
    private const string QuotedBody = @"(?:[^""\\\r\n]|\\.)*""";
    private const string Domain =
        @"@(?:\[[^\]\s]+\]|[\p{L}\p{M}\p{N}\p{Cs}_\-]+(?:\.[\p{L}\p{M}\p{N}\p{Cs}_\-]+)*)";

    // As duas condições abaixo só evitam custo quadrático; não mudam o que é mascarado. Um início que está
    // dentro de uma tentativa anterior chegaria ao mesmo fim e falharia igual, então não é tentado de novo.
    // A exceção é o início anterior já ter sido consumido por outro endereço: \G marca o fim dessa troca.

    // Caracteres que continuam a parte local, mas não a iniciam.
    private const string LocalOnlyRest = @"(?:(?!=['‘`])['‘’`={}])*";
    private const string FirstLocalStart =
        "(?:(?<!" + LocalStart + LocalOnlyRest + LocalStart + @")|(?<=\G" + LocalOnlyRest + LocalStart + "))";

    // Aspas escapadas (número ímpar de barras) logo depois de outras aspas pertencem ao trecho já tentado.
    private const string FirstQuote =
        @"(?:(?<!""(?:[^""\r\n]|(?<=(?<!\\)(?:\\\\)*\\)\r)*(?<!\\)(?:\\\\)*\\"")|(?<=\G[^""]*""))";

    [GeneratedRegex(
        @"(?:""" + FirstQuote + QuotedBody + "|" + LocalStart + FirstLocalStart + LocalRest + ")" + Domain,
        RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();
}
