namespace Application.DTOs;

using Application.Scheduling;

public class TargetRemovalDto
{
    public string Outcome { get; set; } = null!;
    public int Reservations { get; set; }
    public int Upcoming { get; set; }

    public static TargetRemovalDto From(TargetHistory history) => new()
    {
        Outcome = TargetRemoval.Decide(history).ToString(),
        Reservations = history.Reservations,
        Upcoming = history.Upcoming
    };
}
