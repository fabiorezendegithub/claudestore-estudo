using System.Text.RegularExpressions;

namespace ClaudeStore.Api.Common.Logging;

// Máscara de e-mail do registro de falha (ADR 0001): troca cada endereço de e-mail por "***"
// e mantém o restante do texto intacto.
public static partial class EmailMask
{
    public const string Replacement = "***";

    public static string Apply(string text) => EmailRegex().Replace(text, Replacement);

    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();
}
