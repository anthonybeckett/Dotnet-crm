namespace Crm.Modules.Identity.Application.Exceptions;

public sealed class UserCreationException(
    IReadOnlyCollection<string> errors,
    UserCreationFailureReason reason = UserCreationFailureReason.Validation)
    : Exception("User creation failed.")
{
    public IReadOnlyCollection<string> Errors { get; } = errors;

    public UserCreationFailureReason Reason { get; } = reason;
}