namespace MovieRental.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using MovieRental.Rental;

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
        public async Task<IActionResult> SaveRental([FromBody] Rental rental)
        {
	        return Ok(await _features.SaveAsync(rental));
        }

        [HttpGet]
        public async Task<IActionResult> GetRentalsByCustomerName(string customerName)
        {
            var rentals = await _features.GetRentalsByCustomerNameAsync(customerName);

            if (!rentals.Any())
                return NotFound();

            return Ok(rentals);
        }
    }
}
