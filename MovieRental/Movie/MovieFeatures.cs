using AutoMapper;
using Microsoft.EntityFrameworkCore;
using MovieRental.Common;
using MovieRental.Data;
using MovieRental.Exceptions;
using MovieRental.Movie.DTOs;

namespace MovieRental.Movie
{
	public class MovieFeatures : IMovieFeatures
	{
		private readonly MovieRentalDbContext _movieRentalDb;
		private readonly ILogger<MovieFeatures> _logger;
		private readonly IMapper _mapper;

		public MovieFeatures(MovieRentalDbContext movieRentalDb, ILogger<MovieFeatures> logger, IMapper mapper)
		{
			_movieRentalDb = movieRentalDb;
			_logger = logger;
			_mapper = mapper;
		}
		
		public async Task<Movie> Save(Movie movie)
		{
			ValidateMovie(movie);

			try
			{
				// Check for duplicate movie title
				var existingMovie = await _movieRentalDb.Movies
					.FirstOrDefaultAsync(m => m.Title == movie.Title && m.Id != movie.Id);

				if (existingMovie != null)
				{
					_logger.LogWarning("Attempted to create movie with duplicate title: {Title}", movie.Title);
					throw new ConflictException(
						$"A movie with title '{movie.Title}' already exists.",
						"Movie",
						movie.Title);
				}

				_movieRentalDb.Movies.Add(movie);
				await _movieRentalDb.SaveChangesAsync();

				_logger.LogInformation("Movie saved successfully. MovieId: {MovieId}, Title: {Title}", 
					movie.Id, movie.Title);

				return movie;
			}
			catch (Exception ex) when (ex is not ConflictException && ex is not ValidationException)
			{
				_logger.LogError(ex, "Error occurred while saving movie: {Title}", movie.Title);
				throw;
			}
		}

		public async Task<PagedResult<MovieDTO>> GetAll(int pageNumber = 1, int pageSize = 20)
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
				var totalCount = await _movieRentalDb.Movies.CountAsync();

				// Get paginated movies
				var movies = await _movieRentalDb.Movies
					.AsNoTracking()
					.OrderBy(m => m.Title) // Add ordering for consistent pagination
					.Skip((pageNumber - 1) * pageSize)
					.Take(pageSize)
					.ToListAsync();

				_logger.LogInformation("Retrieved {Count} movies (Page {PageNumber}/{TotalPages})", 
					movies.Count, pageNumber, (int)Math.Ceiling(totalCount / (double)pageSize));

				return new PagedResult<MovieDTO>
				{
					Items = _mapper.Map<List<MovieDTO>>(movies),
					TotalCount = totalCount,
					PageNumber = pageNumber,
					PageSize = pageSize
				};
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error occurred while retrieving movies (Page {PageNumber}, Size {PageSize})", 
					pageNumber, pageSize);
				throw;
			}
		}

		private void ValidateMovie(Movie movie)
		{
			var errors = new Dictionary<string, string[]>();

			if (string.IsNullOrWhiteSpace(movie.Title))
				errors.Add(nameof(movie.Title), new[] { "Movie title is required" });
			else if (movie.Title.Length > 200)
				errors.Add(nameof(movie.Title), new[] { "Movie title cannot exceed 200 characters" });

			if (movie.PricePerDay <= 0)
				errors.Add(nameof(movie.PricePerDay), new[] { "Price per day must be greater than 0" });

			if (errors.Any())
			{
				_logger.LogWarning("Validation failed for Movie: {Errors}", errors);
				throw new ValidationException("Movie validation failed", errors);
			}
		}
	}
}
