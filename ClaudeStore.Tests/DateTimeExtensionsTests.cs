using ClaudeStore.Core.Common.Extensions;

namespace ClaudeStore.Tests;

public class DateTimeExtensionsTests
{
    [Fact]
    public void GetLastDay_FevereiroDeAnoBissexto_RetornaDia29()
    {
        var date = new DateTime(2024, 2, 10);

        var lastDay = date.GetLastDay();

        Assert.Equal(new DateTime(2024, 2, 29), lastDay);
    }
}
