namespace MovieRental.Movie.DTOs;

public class MovieDTO
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal PricePerDay { get; set; }
}
