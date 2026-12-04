namespace Application.Tests.Payments;

using Application.Payments;
using Xunit;

public class SimulatedCardRulesTests
{
    [Theory]
    [InlineData("4242")]
    [InlineData("0000")]
    [InlineData("1234")]
    [InlineData("9999")]
    public void Any_other_ending_is_approved(string last4)
    {
        var decision = SimulatedCardRules.Decide(last4);

        Assert.True(decision.Approved);
        Assert.Equal(SimulatedCardRules.ApprovedDetail, decision.StatusDetail);
        Assert.Null(decision.Message);
    }

    [Theory]
    [InlineData("0002", "card_declined")]
    [InlineData("9995", "insufficient_funds")]
    [InlineData("0069", "expired_card")]
    [InlineData("0127", "incorrect_cvc")]
    [InlineData("0119", "processing_error")]
    public void Test_endings_are_rejected_with_their_status_detail(string last4, string expectedDetail)
    {
        var decision = SimulatedCardRules.Decide(last4);

        Assert.False(decision.Approved);
        Assert.Equal(expectedDetail, decision.StatusDetail);
        Assert.False(string.IsNullOrWhiteSpace(decision.Message));
    }

    [Fact]
    public void A_token_keeps_the_last_four_digits_so_the_saved_card_behaves_like_the_real_one()
    {
        var token = SimulatedCardRules.TokenFor("0002", "a1b2c3d4e5f6");

        Assert.Equal("sim_0002_a1b2c3d4e5f6", token);
        Assert.Equal("0002", SimulatedCardRules.Last4FromToken(token));
    }

    [Theory]
    [InlineData("tok_123")]
    [InlineData("sim_12_abc")]
    [InlineData("other_4242_abc")]
    public void A_foreign_token_has_no_last_four(string token)
    {
        Assert.Null(SimulatedCardRules.Last4FromToken(token));
    }

    [Fact]
    public void A_stored_status_detail_gives_back_its_message()
    {
        Assert.Equal("La tarjeta no tiene fondos suficientes.", SimulatedCardRules.MessageFor("insufficient_funds"));
        Assert.Null(SimulatedCardRules.MessageFor(SimulatedCardRules.ApprovedDetail));
        Assert.Null(SimulatedCardRules.MessageFor("unknown"));
    }

    [Fact]
    public void Rejections_have_distinct_messages()
    {
        var messages = new[] { "0002", "9995", "0069", "0127", "0119" }
            .Select(last4 => SimulatedCardRules.Decide(last4).Message)
            .ToList();

        Assert.Equal(messages.Count, messages.Distinct().Count());
    }
}
