namespace Application.Tests.Payments;

using System.Text.RegularExpressions;
using Application.Payments;
using Xunit;

public class OperationIdTests
{
    private static readonly DateTime Now = new(2026, 10, 16, 15, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Has_prefix_date_and_six_random_characters()
    {
        var id = OperationId.New(Now);

        Assert.Matches(new Regex("^SIM-20261016-[A-Z2-9]{6}$"), id);
    }

    [Fact]
    public void Random_part_avoids_ambiguous_characters()
    {
        Assert.DoesNotContain('0', OperationId.Alphabet);
        Assert.DoesNotContain('O', OperationId.Alphabet);
        Assert.DoesNotContain('1', OperationId.Alphabet);
        Assert.DoesNotContain('I', OperationId.Alphabet);
        Assert.DoesNotContain('L', OperationId.Alphabet);
    }

    [Fact]
    public void Consecutive_ids_differ()
    {
        var ids = Enumerable.Range(0, 50).Select(_ => OperationId.New(Now)).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }
}
