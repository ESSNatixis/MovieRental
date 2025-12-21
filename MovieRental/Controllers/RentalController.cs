using Microsoft.AspNetCore.Mvc;
using MovieRental.Movie;
using MovieRental.Rental;
using MovieRental.Rental.DTOs;

namespace MovieRental.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class RentalController : ControllerBase
    {

        private readonly IRentalFeatures _features;

        public RentalController(IRentalFeatures features)
        {
            _features = features;
        }


        [HttpPost]
        public async Task<IActionResult> Post([FromBody] CreateRentalDTO createRentalDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

	        return Ok(await _features.Save(createRentalDTO));
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        {
            var result = await _features.GetAll(pageNumber, pageSize);
            return Ok(result);
        }

        [HttpGet("customer/{customerName}")]
        public async Task<IActionResult> GetByCustomerName(string customerName)
        {
            var rentals = await _features.GetRentalsByCustomerName(customerName);
            return Ok(rentals);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelRental(int id)
        {
            await _features.CancelRental(id);
            return NoContent();
        }
	}
}
