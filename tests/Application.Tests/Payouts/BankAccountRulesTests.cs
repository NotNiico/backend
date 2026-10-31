namespace Application.Tests.Payouts;

using Application.Payouts;
using Xunit;

public class BankAccountRulesTests
{
    private const string ValidCbu = "2850590940090418135201";
    private const string ValidCvu = "0000003100010000000016";
    private const string ValidCuit = "20123456786";

    [Fact]
    public void Accepts_a_cbu_with_both_check_digits_right()
    {
        Assert.True(BankAccountRules.IsValidAccountNumber(ValidCbu));
    }

    [Fact]
    public void Accepts_a_cvu_the_same_way()
    {
        Assert.True(BankAccountRules.IsValidAccountNumber(ValidCvu));
        Assert.True(BankAccountRules.IsVirtualWallet(ValidCvu));
    }

    [Theory]
    [InlineData("2850590840090418135201")]
    [InlineData("2850590940090418135202")]
    [InlineData("2850590940090418135210")]
    public void Rejects_a_cbu_with_a_wrong_digit(string value)
    {
        Assert.False(BankAccountRules.IsValidAccountNumber(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("285059094009041813520")]
    [InlineData("28505909400904181352011")]
    [InlineData("2850590940090418135A01")]
    public void Rejects_anything_that_is_not_22_digits(string? value)
    {
        Assert.False(BankAccountRules.IsValidAccountNumber(value));
    }

    [Fact]
    public void Accepts_a_cuit_with_the_right_check_digit()
    {
        Assert.True(BankAccountRules.IsValidTaxId(ValidCuit));
    }

    [Theory]
    [InlineData("20123456785")]
    [InlineData("2012345678")]
    [InlineData("201234567860")]
    [InlineData("20-12345678-6")]
    public void Rejects_a_wrong_cuit(string value)
    {
        Assert.False(BankAccountRules.IsValidTaxId(value));
    }

    [Theory]
    [InlineData("optimeet.pagos")]
    [InlineData("SALA-NORTE-1")]
    [InlineData("abc123")]
    public void Accepts_a_valid_alias(string value)
    {
        Assert.True(BankAccountRules.IsValidAlias(value));
    }

    [Theory]
    [InlineData("corto")]
    [InlineData("un alias con espacios")]
    [InlineData("alias_con_guion_bajo")]
    [InlineData("demasiado.largo.para.alias")]
    public void Rejects_an_invalid_alias(string value)
    {
        Assert.False(BankAccountRules.IsValidAlias(value));
    }

    [Fact]
    public void Digits_strips_spaces_and_separators()
    {
        Assert.Equal(ValidCuit, BankAccountRules.Digits("20-12345678-6"));
        Assert.Equal(ValidCbu, BankAccountRules.Digits("2850 5909 4009 0418 1352 01"));
    }

    [Fact]
    public void Validate_returns_null_for_a_complete_valid_account()
    {
        Assert.Null(BankAccountRules.Validate(ValidCbu, "optimeet.pagos", "Optimeet SA", ValidCuit));
        Assert.Null(BankAccountRules.Validate(ValidCbu, null, "Optimeet SA", ValidCuit));
    }

    [Fact]
    public void Validate_reports_each_problem()
    {
        Assert.Contains("CBU", BankAccountRules.Validate("123", null, "Optimeet SA", ValidCuit));
        Assert.Contains("alias", BankAccountRules.Validate(ValidCbu, "con espacios", "Optimeet SA", ValidCuit));
        Assert.Contains("titular", BankAccountRules.Validate(ValidCbu, null, "A", ValidCuit));
        Assert.Contains("CUIT", BankAccountRules.Validate(ValidCbu, null, "Optimeet SA", "20123456785"));
    }

    [Fact]
    public void Names_the_bank_from_the_first_three_digits()
    {
        Assert.Equal("Banco Macro", BankAccountRules.InstitutionName(ValidCbu));
        Assert.Equal("Billetera virtual", BankAccountRules.InstitutionName(ValidCvu));
        Assert.Equal("Banco 999", BankAccountRules.InstitutionName("9990000000000000000000"));
    }

    [Fact]
    public void Masks_all_but_the_last_four_digits()
    {
        Assert.Equal("CBU ···· 5201", BankAccountRules.Mask(ValidCbu));
        Assert.Equal("CVU ···· 0016", BankAccountRules.Mask(ValidCvu));
    }
}
