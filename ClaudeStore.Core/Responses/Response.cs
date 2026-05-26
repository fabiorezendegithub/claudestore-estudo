using System.Text.Json.Serialization;

namespace ClaudeStore.Core.Responses;

public class Response<TData>
{
    private readonly int _code;

    [JsonConstructor]
    public Response()
        => _code = Configuration.DefaultStatusCode;

    public Response(
        TData? data, 
        int code = Configuration.DefaultStatusCode,
        string? message = null)
    {
        Data = data;
        _code = code;
        Message = message;
    }

    public TData? Data { get; set; }
    public string? Message { get; set; } = string.Empty;
    public List<string>? Errors { get; set; }
    public int Code => _code;

    [JsonIgnore]
    public bool IsSuccess
    => _code is >= 200 and <= 299;
}