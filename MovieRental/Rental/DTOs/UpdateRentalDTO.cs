using System.ComponentModel.DataAnnotations;

namespace MovieRental.Rental.DTOs
{
    public class UpdateRentalDTO
    {
        [Range(1, 365)]
        public int? DaysRented { get; set; }

        [StringLength(50)]
        public string? PaymentMethod { get; set; }
    }
}
