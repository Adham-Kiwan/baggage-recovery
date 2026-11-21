namespace SkyBook.Web.Services;

/// <summary>
/// Outcome of a business operation. Expected rule violations (flight full, already booked...) are returned
/// as a friendly <see cref="Error"/> instead of thrown, so controllers can show them in the form.
/// </summary>
public class ServiceResult
{
    public bool Succeeded { get; protected init; }
    public string? Error { get; protected init; }

    /// <summary>
    /// The entity doesn't exist OR belongs to someone else. Controllers turn this into a 404,
    /// so a passenger can't even learn that another user's report id exists.
    /// </summary>
    public bool IsNotFound { get; protected init; }

    public static ServiceResult Ok() => new() { Succeeded = true };
    public static ServiceResult Fail(string error) => new() { Succeeded = false, Error = error };
    public static ServiceResult NotFound() => new() { Succeeded = false, IsNotFound = true, Error = "Not found." };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; private init; }

    public static ServiceResult<T> Ok(T value) => new() { Succeeded = true, Value = value };
    public new static ServiceResult<T> Fail(string error) => new() { Succeeded = false, Error = error };
    public new static ServiceResult<T> NotFound() => new() { Succeeded = false, IsNotFound = true, Error = "Not found." };
}
