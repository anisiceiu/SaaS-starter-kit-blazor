namespace BlazorPurity.Application.Admin.DTOs;

public sealed class AdminOperationResult
{
    public bool Succeeded { get; init; }
    public string Message { get; init; } = string.Empty;

    public static AdminOperationResult Success(string message = "Operation completed.")
        => new() { Succeeded = true, Message = message };

    public static AdminOperationResult Failure(string message)
        => new() { Succeeded = false, Message = message };
}