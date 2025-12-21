namespace MovieRental.Rental.DTOs
{
    public class RentalDTO
    {
        public int Id { get; set; }
        public int DaysRented { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public PaymentMethod PaymentMethod { get; set; }
    }
}
