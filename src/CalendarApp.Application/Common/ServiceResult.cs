namespace CalendarApp.Application.Common;

/// <summary>Outcome category of a service call, mapped by controllers to HTTP results.</summary>
public enum ServiceResultStatus
{
    Success,
    NotFound,
    Forbidden,
    Invalid
}

/// <summary>A validation or business-rule error. <see cref="Field"/> is the ViewModel property name, or null for a form-level error.</summary>
public sealed record ServiceError(string Message, string? Field = null);

/// <summary>Result of a service operation that returns no value.</summary>
public class ServiceResult
{
    protected ServiceResult(ServiceResultStatus status, IReadOnlyList<ServiceError> errors)
    {
        Status = status;
        Errors = errors;
    }

    public ServiceResultStatus Status { get; }
    public IReadOnlyList<ServiceError> Errors { get; }
    public bool Succeeded => Status == ServiceResultStatus.Success;

    public static ServiceResult Success() => new(ServiceResultStatus.Success, []);
    public static ServiceResult NotFound(string message = "The record was not found.") => new(ServiceResultStatus.NotFound, [new ServiceError(message)]);
    public static ServiceResult Forbidden(string message = "You do not have permission to do this.") => new(ServiceResultStatus.Forbidden, [new ServiceError(message)]);
    public static ServiceResult Invalid(string message, string? field = null) => new(ServiceResultStatus.Invalid, [new ServiceError(message, field)]);
    public static ServiceResult Invalid(IEnumerable<ServiceError> errors) => new(ServiceResultStatus.Invalid, errors.ToList());
}

/// <summary>Result of a service operation that returns <typeparamref name="T"/> on success.</summary>
public sealed class ServiceResult<T> : ServiceResult
{
    private ServiceResult(ServiceResultStatus status, IReadOnlyList<ServiceError> errors, T? value)
        : base(status, errors)
    {
        Value = value;
    }

    /// <summary>The value; set only when <see cref="ServiceResult.Succeeded"/> is true.</summary>
    public T? Value { get; }

    public static ServiceResult<T> Success(T value) => new(ServiceResultStatus.Success, [], value);
    public static new ServiceResult<T> NotFound(string message = "The record was not found.") => new(ServiceResultStatus.NotFound, [new ServiceError(message)], default);
    public static new ServiceResult<T> Forbidden(string message = "You do not have permission to do this.") => new(ServiceResultStatus.Forbidden, [new ServiceError(message)], default);
    public static new ServiceResult<T> Invalid(string message, string? field = null) => new(ServiceResultStatus.Invalid, [new ServiceError(message, field)], default);
    public static new ServiceResult<T> Invalid(IEnumerable<ServiceError> errors) => new(ServiceResultStatus.Invalid, errors.ToList(), default);

    /// <summary>Copies the failure status and errors of another result.</summary>
    public static ServiceResult<T> From(ServiceResult failure) => new(failure.Status, failure.Errors, default);
}
