using Microsoft.AspNetCore.Mvc;
using MovieRental.Customer;
using MovieRental.Customer.DTOs;

namespace MovieRental.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerFeatures _features;

        public CustomerController(ICustomerFeatures features)
        {
            _features = features;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        {
            var result = await _features.GetAll(pageNumber, pageSize);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            return Ok(await _features.GetById(id));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCustomerDTO createCustomerDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var customer = await _features.Create(createCustomerDTO);
            return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCustomerDTO updateCustomerDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            return Ok(await _features.Update(id, updateCustomerDTO));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _features.Delete(id);
            return NoContent();
        }
    }
}
