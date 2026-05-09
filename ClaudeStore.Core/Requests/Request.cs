using System;
using System.Collections.Generic;
using System.Text;

namespace ClaudeStore.Core.Requests;

public abstract class Request
{
    public string UserId { get; set; } = string.Empty;
}
