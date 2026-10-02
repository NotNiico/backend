namespace Application.Validation;

public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 64;
    public const string LengthMessage = "La contraseña debe tener entre 8 y 64 caracteres.";
}
