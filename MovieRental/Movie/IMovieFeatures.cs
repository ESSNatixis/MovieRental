using MovieRental.Common;
using MovieRental.Movie.DTOs;

namespace MovieRental.Movie;

public interface IMovieFeatures
{
	Task<Movie> Save(Movie movie);
	Task<PagedResult<MovieDTO>> GetAll(int pageNumber = 1, int pageSize = 20);
}