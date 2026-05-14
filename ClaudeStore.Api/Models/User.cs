using Microsoft.AspNetCore.Identity;

namespace ClaudeStore.Api.Models;

public class User : IdentityUser<long>
{
    public List<IdentityRole<long>>? Roles { get; set; }
}
