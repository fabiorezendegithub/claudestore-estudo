namespace ClaudeStore.Tests;

// Relógio de teste com horário fixo (tarefa 3.2a do D8): subclasse de TimeProvider, sem pacote novo.
public class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
