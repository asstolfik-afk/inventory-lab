namespace Domain01.Model;

public enum DomainError { Invalid, Missing, Conflict }

public sealed class DomainException(DomainError error, string message) : Exception(message)
{
    public DomainError Error { get; } = error;

    public static DomainException Invalid(string message) => new(DomainError.Invalid, message);
    public static DomainException Missing(string message) => new(DomainError.Missing, message);
    public static DomainException Conflict(string message) => new(DomainError.Conflict, message);
}
