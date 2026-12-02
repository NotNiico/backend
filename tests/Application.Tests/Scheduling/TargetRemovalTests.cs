namespace Application.Tests.Scheduling;

using Application.DTOs;
using Application.Scheduling;
using Xunit;

public class TargetRemovalTests
{
    [Fact]
    public void Without_reservations_it_is_deleted()
    {
        Assert.Equal(TargetRemovalKind.Delete, TargetRemoval.Decide(new TargetHistory(0, 0)));
    }

    [Fact]
    public void With_past_reservations_only_it_is_archived()
    {
        Assert.Equal(TargetRemovalKind.Archive, TargetRemoval.Decide(new TargetHistory(12, 0)));
    }

    [Fact]
    public void With_upcoming_reservations_it_is_blocked()
    {
        Assert.Equal(TargetRemovalKind.Blocked, TargetRemoval.Decide(new TargetHistory(12, 3)));
    }

    [Fact]
    public void The_blocked_message_counts_the_upcoming_reservations()
    {
        Assert.Contains("1 reserva próxima", TargetRemoval.BlockedMessage(new TargetHistory(4, 1)));
        Assert.Contains("3 reservas próximas", TargetRemoval.BlockedMessage(new TargetHistory(4, 3)));
    }

    [Fact]
    public void The_preview_carries_the_outcome_and_the_counts()
    {
        var dto = TargetRemovalDto.From(new TargetHistory(5, 0));

        Assert.Equal("Archive", dto.Outcome);
        Assert.Equal(5, dto.Reservations);
        Assert.Equal(0, dto.Upcoming);
    }
}
