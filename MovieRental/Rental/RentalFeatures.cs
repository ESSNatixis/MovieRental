using AutoMapper;
using Microsoft.EntityFrameworkCore;
using MovieRental.Common;
using MovieRental.Data;
using MovieRental.Rental.DTOs;
using MovieRental.Exceptions;
using MovieRental.PaymentProviders;

namespace MovieRental.Rental
{
	public class RentalFeatures : IRentalFeatures
	{
		private readonly MovieRentalDbContext _movieRentalDb;
		private readonly IMapper _mapper;
		private readonly IPaymentProviderFactory _paymentProviderFactory;
		private readonly ILogger<RentalFeatures> _logger;

		public RentalFeatures(
			MovieRentalDbContext movieRentalDb, 
			IMapper mapper,
			IPaymentProviderFactory paymentProviderFactory,
			ILogger<RentalFeatures> logger)
		{
			_movieRentalDb = movieRentalDb;
			_mapper = mapper;
			_paymentProviderFactory = paymentProviderFactory;
			_logger = logger;
		}

		public async Task<RentalDTO> Save(CreateRentalDTO createRentalDTO)
		{
			// Input validation
			ValidateCreateRentalDTO(createRentalDTO);

			// Validate that customer exists
			var customerExists = await _movieRentalDb.Customers.AnyAsync(c => c.Id == createRentalDTO.CustomerId);
			if (!customerExists)
			{
				_logger.LogWarning("Attempted to create rental for non-existent customer: {CustomerId}", createRentalDTO.CustomerId);
				throw new NotFoundException("Customer", createRentalDTO.CustomerId);
			}

			// Validate that movie exists and get the movie details
			var movie = await _movieRentalDb.Movies.FindAsync(createRentalDTO.MovieId);
			if (movie == null)
			{
				_logger.LogWarning("Attempted to create rental for non-existent movie: {MovieId}", createRentalDTO.MovieId);
				throw new NotFoundException("Movie", createRentalDTO.MovieId);
			}

			// Calculate total amount
			var totalAmount = movie.PricePerDay * createRentalDTO.DaysRented;

			try
			{
				// Process payment
				var paymentProvider = _paymentProviderFactory.GetProvider(createRentalDTO.PaymentMethod.ToString());
				_logger.LogInformation("Processing payment of {Amount} using {Provider}", totalAmount, paymentProvider.ProviderName);
				
				var paymentSuccessful = await paymentProvider.Pay(totalAmount);

				if (!paymentSuccessful)
				{
					_logger.LogWarning("Payment failed for rental. Provider: {Provider}, Amount: {Amount}", 
						paymentProvider.ProviderName, totalAmount);
					throw new BadRequestException($"Payment processing failed for {paymentProvider.ProviderName}. Please try again or use a different payment method.");
				}

				// Create rental after successful payment
				var rental = _mapper.Map<Rental>(createRentalDTO);
				_movieRentalDb.Rentals.Add(rental);
				await _movieRentalDb.SaveChangesAsync();

				_logger.LogInformation("Rental created successfully. RentalId: {RentalId}, CustomerId: {CustomerId}, MovieId: {MovieId}", 
					rental.Id, createRentalDTO.CustomerId, createRentalDTO.MovieId);

				var createdRental = await _movieRentalDb.Rentals
					.Include(r => r.Customer)
					.Include(r => r.Movie)
					.FirstOrDefaultAsync(r => r.Id == rental.Id);

				return _mapper.Map<RentalDTO>(createdRental);
			}
			catch (Exception ex) when (ex is not NotFoundException && ex is not BadRequestException && ex is not ValidationException)
			{
				_logger.LogError(ex, "Unexpected error occurred while creating rental for Customer: {CustomerId}, Movie: {MovieId}", 
					createRentalDTO.CustomerId, createRentalDTO.MovieId);
				throw;
			}
		}

		//TODO: make me async :(
		public async Task<IEnumerable<RentalDTO>> GetRentalsByCustomerName(string customerName)
		{
			if (string.IsNullOrWhiteSpace(customerName))
			{
				_logger.LogWarning("GetRentalsByCustomerName called with empty customer name");
				throw new ValidationException("Customer name cannot be empty");
			}

			try
			{
				var rentals = await _movieRentalDb.Rentals
				.Where(r => r.DeletedAt == null)
					.ToListAsync();

				_logger.LogInformation("Found {Count} rentals for customer name containing '{CustomerName}'", 
					rentals.Count, customerName);

				return _mapper.Map<IEnumerable<RentalDTO>>(rentals);
			}
			catch (Exception ex) when (ex is not ValidationException)
			{
				_logger.LogError(ex, "Error occurred while retrieving rentals by customer name: {CustomerName}", customerName);
				throw;
			}
		}

		public async Task<PagedResult<RentalDTO>> GetAll(int pageNumber = 1, int pageSize = 20)
		{
			try
			{
				// Validate pagination parameters
				if (pageNumber < 1)
				{
					_logger.LogWarning("Invalid page number: {PageNumber}. Setting to 1", pageNumber);
					pageNumber = 1;
				}

				if (pageSize < 1 || pageSize > 100)
				{
					_logger.LogWarning("Invalid page size: {PageSize}. Setting to 20", pageSize);
					pageSize = 20;
				}

				// Get total count
				var totalCount = await _movieRentalDb.Rentals
					.Where(r => r.DeletedAt == null)
					.CountAsync();

				// Get paginated rentals
				var rentals = await _movieRentalDb.Rentals
					.Where(r => r.DeletedAt == null)
					.Include(r => r.Customer)
					.Include(r => r.Movie)
					.OrderByDescending(r => r.Id) // Order by most recent rentals first
					.Skip((pageNumber - 1) * pageSize)
					.Take(pageSize)
					.ToListAsync();

				_logger.LogInformation("Retrieved {Count} rentals (Page {PageNumber}/{TotalPages})", 
					rentals.Count, pageNumber, (int)Math.Ceiling(totalCount / (double)pageSize));

				return new PagedResult<RentalDTO>
				{
					Items = _mapper.Map<List<RentalDTO>>(rentals),
					TotalCount = totalCount,
					PageNumber = pageNumber,
					PageSize = pageSize
				};
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error occurred while retrieving rentals (Page {PageNumber}, Size {PageSize})", 
					pageNumber, pageSize);
				throw;
			}
		}

		public async Task CancelRental(int id)
		{
			if (id <= 0)
			{
				_logger.LogWarning("CancelRental called with invalid id: {Id}", id);
				throw new ValidationException($"Invalid rental ID: {id}");
			}

			var rental = await _movieRentalDb.Rentals
				.Where(r => r.DeletedAt == null)
				.FirstOrDefaultAsync(r => r.Id == id);
			if (rental == null)
			{
				_logger.LogWarning("Attempted to cancel non-existent rental: {RentalId}", id);
				throw new NotFoundException("Rental", id);
			}

			try
			{
				// Soft delete: set DeletedAt timestamp
				rental.DeletedAt = DateTime.UtcNow;
				await _movieRentalDb.SaveChangesAsync();

				_logger.LogInformation("Rental cancelled (soft deleted) successfully. RentalId: {RentalId}", id);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error occurred while cancelling rental: {RentalId}", id);
				throw;
			}
		}

		private void ValidateCreateRentalDTO(CreateRentalDTO createRentalDTO)
		{
			var errors = new Dictionary<string, string[]>();

			if (createRentalDTO.CustomerId <= 0)
				errors.Add(nameof(createRentalDTO.CustomerId), new[] { "Customer ID must be greater than 0" });

			if (createRentalDTO.MovieId <= 0)
				errors.Add(nameof(createRentalDTO.MovieId), new[] { "Movie ID must be greater than 0" });

			if (createRentalDTO.DaysRented <= 0)
				errors.Add(nameof(createRentalDTO.DaysRented), new[] { "Days rented must be greater than 0" });

			if (createRentalDTO.DaysRented > 365)
				errors.Add(nameof(createRentalDTO.DaysRented), new[] { "Days rented cannot exceed 365 days" });

			if (errors.Any())
			{
				_logger.LogWarning("Validation failed for CreateRentalDTO: {Errors}", errors);
				throw new ValidationException("Rental validation failed", errors);
			}
		}
	}
}
