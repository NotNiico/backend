namespace Application.DTOs;

public class CreateResourceDto
{
    public string Name { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public bool RequiresApproval { get; set; }
}
