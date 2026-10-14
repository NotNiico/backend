namespace Application.Exceptions;

public class EmailInUseException : Exception
{
    public EmailInUseException() : base("El email ya está en uso.") { }
}
