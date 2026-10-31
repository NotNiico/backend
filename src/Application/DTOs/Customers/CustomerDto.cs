namespace Application.DTOs.Customers;

public class CustomerDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public int Reservations { get; set; }
    public decimal Collected { get; set; }
    public decimal Net { get; set; }
    public DateTime? LastReservationAt { get; set; }
    public DateTime? NextReservationAt { get; set; }
    public DateTime CustomerSince { get; set; }
}

public class CustomerDetailDto
{
    public CustomerDto Customer { get; set; } = null!;
    public List<ReservationWithPaymentDto> Reservations { get; set; } = new();
}
