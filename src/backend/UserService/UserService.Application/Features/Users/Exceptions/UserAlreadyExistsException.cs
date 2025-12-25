namespace UserService.Application.Features.Users.Exceptions;

/// <summary>
/// Exception thrown when attempting to create a guest user but a full account already exists with the email.
/// This indicates the user should be redirected to login instead.
/// </summary>
public sealed class UserAlreadyExistsException : Exception
{
    public string Email { get; }
    public bool IsFullAccount { get; }

    public UserAlreadyExistsException(string email, string message) 
        : base(message)
    {
        Email = email;
        IsFullAccount = true;
    }
}
