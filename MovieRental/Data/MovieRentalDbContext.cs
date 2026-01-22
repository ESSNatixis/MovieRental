namespace MovieRental.Data
{
    using Microsoft.EntityFrameworkCore;
    using MovieRental.Costumer;
    using MovieRental.Rental;
	using MovieRental.Movie;

    public class MovieRentalDbContext : DbContext
	{
		public DbSet<Movie> Movies { get; set; }
		public DbSet<Rental> Rentals { get; set; }
		public DbSet<Costomer> Costomers { get; set; }


        // missing then the update -> dotnet tool run dotnet-ef database update

        private string DbPath { get; }

		public MovieRentalDbContext()
		{
			var folder = Environment.SpecialFolder.LocalApplicationData;
			var path = Environment.GetFolderPath(folder);
            DbPath = Path.Join(path, "movierental.db");
		}

		protected override void OnConfiguring(DbContextOptionsBuilder options)
			=> options.UseSqlite($"Data Source={DbPath}");
	}
}
