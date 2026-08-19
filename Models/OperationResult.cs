using System;

namespace Models;

public class OperationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } =string.Empty;
    public int Count { get; set; }
}
