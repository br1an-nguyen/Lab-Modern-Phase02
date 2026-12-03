using Microsoft.AspNetCore.Mvc;

namespace QTKD.Api.Services;

public sealed record ServiceError(int StatusCode, string Title, string Detail, string Code);

public sealed class ServiceResult<T>
{
    public T? Value { get; }
    public ServiceError? Error { get; }
    public bool IsSuccess => Error is null;

    private ServiceResult(T value) => Value = value;
    private ServiceResult(ServiceError error) => Error = error;

    public static ServiceResult<T> Ok(T value) => new(value);

    public static ServiceResult<T> Fail(int statusCode, string title, string detail, string code)
        => new(new ServiceError(statusCode, title, detail, code));

    public ObjectResult ToProblemResult()
    {
        var error = Error ?? throw new InvalidOperationException("Cannot convert a successful result to ProblemDetails.");
        var problem = new ProblemDetails
        {
            Status = error.StatusCode,
            Title = error.Title,
            Detail = error.Detail
        };
        problem.Extensions["code"] = error.Code;
        return new ObjectResult(problem) { StatusCode = error.StatusCode };
    }
}
