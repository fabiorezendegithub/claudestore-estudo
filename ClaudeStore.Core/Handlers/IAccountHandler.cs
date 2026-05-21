using ClaudeStore.Core.Requests.Account;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Core.Handlers;

public interface IAccountHandler
{
    Task<Response<string>> LoginAsync(LoginRequest request);
    Task<Response<string>> RegisterAsync(RegisterRequest request);
    Task LogoutAsync();
}
