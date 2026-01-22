namespace MovieRental.Rental
{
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

        //TODO: finish this method and create an endpoint for it
        public IEnumerable<Rental> GetRentalsByCustomerName(string customerName)
		{
			return [];
		}

	}
}
