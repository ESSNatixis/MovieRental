namespace MovieRental.Rental
{
    using MovieRental.Costumer;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    public class Rental
	{
		[Key]
		public int Id { get; set; }
		public int DaysRented { get; set; }
		public Movie.Movie? Movie { get; set; }

		[ForeignKey("Movie")]
		public int MovieId { get; set; }

		public string PaymentMethod { get; set; }

        public int CustomerId { get; set; }
        public Costomer Customer { get; set; } = null!;
    }
}
