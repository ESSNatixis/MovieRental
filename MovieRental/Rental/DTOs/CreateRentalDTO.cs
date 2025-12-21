using System.ComponentModel.DataAnnotations;

namespace MovieRental.Rental.DTOs
{
    public class CreateRentalDTO
    {
        [Required]
        public int MovieId { get; set; }

        [Required]
        public int CustomerId { get; set; }

        [Required]
        [Range(1, 365)]
        public int DaysRented { get; set; }

        [Required]
        public PaymentMethod PaymentMethod { get; set; }
    }
}
