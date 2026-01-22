namespace MovieRental.Costumer
{
    using MovieRental.Rental;

    public class Costomer
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;

        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
    }
}
