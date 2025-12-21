using MovieRental.Common;
using MovieRental.Customer.DTOs;

namespace MovieRental.Customer
{
    public interface ICustomerFeatures
    {
        Task<CustomerDTO> Create(CreateCustomerDTO createCustomerDTO);
        Task<CustomerDTO> GetById(int id);
        Task<PagedResult<CustomerDTO>> GetAll(int pageNumber = 1, int pageSize = 20);
        Task<CustomerDTO> Update(int id, UpdateCustomerDTO updateCustomerDTO);
        Task Delete(int id);
    }
}
