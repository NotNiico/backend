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
    public void Rejections_have_distinct_messages()
    {
        var messages = new[] { "0002", "9995", "0069", "0127", "0119" }
            .Select(last4 => SimulatedCardRules.Decide(last4).Message)
            .ToList();

        Assert.Equal(messages.Count, messages.Distinct().Count());
    }
}
