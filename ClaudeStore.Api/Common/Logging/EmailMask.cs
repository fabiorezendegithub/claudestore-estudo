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
    [GeneratedRegex(
        @"(?:""(?:[^""\\\r\n]|\\.)*""|" +
        @"[^\s@()<>\[\]{}"",;:\\“”«»'‘’`=](?:(?!=['‘`])[^\s@()<>\[\]"",;:\\“”«»])*)" +
        @"@(?:\[[^\]\s]+\]|[\p{L}\p{M}\p{N}\p{Cs}_\-]+(?:\.[\p{L}\p{M}\p{N}\p{Cs}_\-]+)*)",
        RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();
}
