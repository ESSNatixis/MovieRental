using Microsoft.AspNetCore.Mvc;
using MovieRental.Movie;

namespace MovieRental.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class MovieController : ControllerBase
    {

        private readonly IMovieFeatures _features;

        public MovieController(IMovieFeatures features)
        {
            _features = features;
        }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        {
	        var result = await _features.GetAll(pageNumber, pageSize);
	        return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] Movie.Movie movie)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

	        return Ok(await _features.Save(movie));
        }
    }
}
