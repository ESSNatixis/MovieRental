using MovieRental.Common;
using MovieRental.Rental.DTOs;

namespace MovieRental.Rental;

public interface IRentalFeatures
{
	Task<RentalDTO> Save(CreateRentalDTO createRentalDTO);
	Task<PagedResult<RentalDTO>> GetAll(int pageNumber = 1, int pageSize = 20);
	Task<IEnumerable<RentalDTO>> GetRentalsByCustomerName(string customerName);
	Task CancelRental(int id);
}