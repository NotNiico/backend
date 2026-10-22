namespace Application.Payouts;

using System.Text.RegularExpressions;

public static partial class BankAccountRules
{
    public const int AccountNumberLength = 22;
    public const int TaxIdLength = 11;
    public const int MinHolderLength = 2;
    public const int MaxHolderLength = 100;

    private const string VirtualWalletPrefix = "000";

    private static readonly int[] BranchWeights = [7, 1, 3, 9, 7, 1, 3];
    private static readonly int[] AccountWeights = [3, 9, 7, 1, 3, 9, 7, 1, 3, 9, 7, 1, 3];
    private static readonly int[] TaxIdWeights = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    private static readonly Dictionary<string, string> Banks = new()
    {
        ["007"] = "Banco Galicia",
        ["011"] = "Banco Nación",
        ["014"] = "Banco Provincia",
        ["015"] = "ICBC",
        ["017"] = "BBVA",
        ["027"] = "Banco Supervielle",
        ["029"] = "Banco Ciudad",
        ["034"] = "Banco Patagonia",
        ["044"] = "Banco Hipotecario",
        ["072"] = "Banco Santander",
        ["143"] = "Brubank",
        ["150"] = "HSBC",
        ["191"] = "Banco Credicoop",
        ["285"] = "Banco Macro",
        ["299"] = "Banco Comafi",
    };

    [GeneratedRegex("^[A-Za-z0-9.-]{6,20}$")]
    private static partial Regex AliasPattern();

    public static string Digits(string? value) =>
        new((value ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    public static bool IsVirtualWallet(string accountNumber) => accountNumber.StartsWith(VirtualWalletPrefix);

    public static bool IsValidAccountNumber(string? value)
    {
        if (value is not { Length: AccountNumberLength } || !value.All(char.IsAsciiDigit)) return false;

        return CheckDigit(value[..7], BranchWeights) == value[7] - '0'
            && CheckDigit(value[8..21], AccountWeights) == value[21] - '0';
    }

    public static bool IsValidTaxId(string? value)
    {
        if (value is not { Length: TaxIdLength } || !value.All(char.IsAsciiDigit)) return false;

        var sum = value[..10].Select((c, i) => (c - '0') * TaxIdWeights[i]).Sum();
        var check = 11 - sum % 11;
        if (check == 10) return false;
        return (check == 11 ? 0 : check) == value[10] - '0';
    }

    public static bool IsValidAlias(string? value) => value is not null && AliasPattern().IsMatch(value);

    public static string? Validate(string accountNumber, string? alias, string holderName, string holderTaxId)
    {
        if (!IsValidAccountNumber(accountNumber))
            return "El CBU o CVU no es válido. Revisá que tenga los 22 dígitos correctos.";
        if (!string.IsNullOrEmpty(alias) && !IsValidAlias(alias))
            return "El alias tiene que tener entre 6 y 20 caracteres: letras, números, punto o guion.";
        if (holderName.Length is < MinHolderLength or > MaxHolderLength)
            return $"Ingresá el nombre del titular (entre {MinHolderLength} y {MaxHolderLength} caracteres).";
        if (!IsValidTaxId(holderTaxId))
            return "El CUIT del titular no es válido. Revisá que tenga los 11 dígitos correctos.";
        return null;
    }

    public static string InstitutionName(string accountNumber)
    {
        if (IsVirtualWallet(accountNumber)) return "Billetera virtual";
        var code = accountNumber[..3];
        return Banks.TryGetValue(code, out var name) ? name : $"Banco {code}";
    }

    public static string Mask(string accountNumber) =>
        $"{(IsVirtualWallet(accountNumber) ? "CVU" : "CBU")} ···· {accountNumber[^4..]}";

    private static int CheckDigit(string digits, int[] weights)
    {
        var sum = digits.Select((c, i) => (c - '0') * weights[i]).Sum();
        return (10 - sum % 10) % 10;
    }
}
