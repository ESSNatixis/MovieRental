using System.ComponentModel.DataAnnotations;

namespace MovieRental.Customer.DTOs
{
    public class UpdateCustomerDTO
    {
        [StringLength(100, MinimumLength = 2)]
        public string? Name { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        [Phone]
        public string? PhoneNumber { get; set; }
    }
}
