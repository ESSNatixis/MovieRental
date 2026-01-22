namespace MovieRental.Rental
{
    using Microsoft.EntityFrameworkCore;
    using MovieRental.Data;

    public class RentalFeatures : IRentalFeatures
	{
		private readonly MovieRentalDbContext _movieRentalDb;
		public RentalFeatures(MovieRentalDbContext movieRentalDb)
		{
			_movieRentalDb = movieRentalDb;
		}

        // in web apps its important to make db calls async to avoid blocking threads.
        // this way multiple users can use the app at the same time without waiting for each other to finish db calls
        public async Task<Rental> SaveAsync(Rental rental)
        {
            _movieRentalDb.Rentals.Add(rental);
            await _movieRentalDb.SaveChangesAsync();
            return rental;
        }

        // again, db interactions should be async on web apps
        public async Task<IEnumerable<Rental>> GetRentalsByCustomerNameAsync(string customerName)
        {
            var rentals = await _movieRentalDb.Rentals
                .Where(r => r.Customer.Name == customerName)
                .ToListAsync();

            return rentals;
        }

	}
}
