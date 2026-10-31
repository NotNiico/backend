namespace Application.Payments;

using System.Security.Cryptography;

public static class OperationId
{
    public const string Prefix = "SIM";
    public const string TransferPrefix = "TRF";
    public const int RandomLength = 6;
    public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static string New(DateTime utcNow, string prefix = Prefix) =>
        $"{prefix}-{utcNow:yyyyMMdd}-{RandomNumberGenerator.GetString(Alphabet, RandomLength)}";
}
