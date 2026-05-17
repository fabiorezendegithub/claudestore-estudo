using ClaudeStore.Core;

namespace ClaudeStore.Api.Common.Api;

public static class BuilderExtension
{
    public static void AddConfiguration(
        this WebApplicationBuilder builder)
    {

        Configuration.ConnectionString = 
            builder
            .Configuration
            .GetConnectionString("DefaultConnection") 
            ?? string.Empty;

    }
}
