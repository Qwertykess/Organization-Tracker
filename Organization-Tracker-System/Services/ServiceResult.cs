namespace Organization_Tracker_System.Services;

public enum ResultStatus
{
    Ok, Invalid, NotFound, Forbidden,
    Conflict   // someone else saved the same record first
}

// What a service returns after changing data: whether it worked, and a message for the page.
public record ServiceResult(ResultStatus Status, string Message)
{
    public bool Succeeded => Status == ResultStatus.Ok;

    public static ServiceResult Ok(string message) => new(ResultStatus.Ok, message);
    public static ServiceResult Invalid(string message) => new(ResultStatus.Invalid, message);
    public static ServiceResult NotFound(string message = "Not found.") => new(ResultStatus.NotFound, message);
    public static ServiceResult Forbidden(string message = "Not allowed.") => new(ResultStatus.Forbidden, message);
    public static ServiceResult Conflict(string message) => new(ResultStatus.Conflict, message);
}
