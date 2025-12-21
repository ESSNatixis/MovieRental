using AutoMapper;
using Microsoft.EntityFrameworkCore;
using MovieRental.Common;
using MovieRental.Customer.DTOs;
using MovieRental.Data;
using MovieRental.Exceptions;

namespace MovieRental.Customer
{
    public class CustomerFeatures : ICustomerFeatures
    {
        private readonly MovieRentalDbContext _dbContext;
        private readonly IMapper _mapper;
        private readonly ILogger<CustomerFeatures> _logger;

        public CustomerFeatures(MovieRentalDbContext dbContext, IMapper mapper, ILogger<CustomerFeatures> logger)
        {
            _dbContext = dbContext;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<CustomerDTO> Create(CreateCustomerDTO createCustomerDTO)
        {
            ValidateCreateCustomerDTO(createCustomerDTO);

            try
            {
                // Check for duplicate email
                var existingCustomer = await _dbContext.Customers
                    .Where(c => c.DeletedAt == null)
                    .FirstOrDefaultAsync(c => c.Email == createCustomerDTO.Email);

                if (existingCustomer != null)
                {
                    _logger.LogWarning("Attempted to create customer with duplicate email: {Email}", createCustomerDTO.Email);
                    throw new ConflictException(
                        $"A customer with email '{createCustomerDTO.Email}' already exists.",
                        "Customer",
                        createCustomerDTO.Email);
                }

                var customer = _mapper.Map<Customer>(createCustomerDTO);
                customer.CreatedAt = DateTime.UtcNow;

                _dbContext.Customers.Add(customer);
                await _dbContext.SaveChangesAsync();

                _logger.LogInformation("Customer created successfully. CustomerId: {CustomerId}, Email: {Email}", 
                    customer.Id, customer.Email);

                return _mapper.Map<CustomerDTO>(customer);
            }
            catch (Exception ex) when (ex is not ConflictException && ex is not ValidationException)
            {
                _logger.LogError(ex, "Error occurred while creating customer with email: {Email}", createCustomerDTO.Email);
                throw;
            }
        }

        public async Task<CustomerDTO> GetById(int id)
        {
            if (id <= 0)
            {
                _logger.LogWarning("GetById called with invalid id: {Id}", id);
                throw new ValidationException($"Invalid customer ID: {id}");
            }

            try
            {
                var customer = await _dbContext.Customers
                    .Where(c => c.DeletedAt == null)
                    .FirstOrDefaultAsync(c => c.Id == id);
                if (customer == null)
                {
                    _logger.LogWarning("Customer not found: {CustomerId}", id);
                    throw new NotFoundException("Customer", id);
                }

                return _mapper.Map<CustomerDTO>(customer);
            }
            catch (Exception ex) when (ex is not NotFoundException && ex is not ValidationException)
            {
                _logger.LogError(ex, "Error occurred while retrieving customer: {CustomerId}", id);
                throw;
            }
        }

        public async Task<PagedResult<CustomerDTO>> GetAll(int pageNumber = 1, int pageSize = 20)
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
                var totalCount = await _dbContext.Customers
                    .Where(c => c.DeletedAt == null)
                    .CountAsync();

                // Get paginated customers
                var customers = await _dbContext.Customers
                    .Where(c => c.DeletedAt == null)
                    .OrderBy(c => c.Name) // Order by name for consistent pagination
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();
                
                _logger.LogInformation("Retrieved {Count} customers (Page {PageNumber}/{TotalPages})", 
                    customers.Count, pageNumber, (int)Math.Ceiling(totalCount / (double)pageSize));

                return new PagedResult<CustomerDTO>
                {
                    Items = _mapper.Map<List<CustomerDTO>>(customers),
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving customers (Page {PageNumber}, Size {PageSize})", 
                    pageNumber, pageSize);
                throw;
            }
        }

        public async Task<CustomerDTO> Update(int id, UpdateCustomerDTO updateCustomerDTO)
        {
            if (id <= 0)
            {
                _logger.LogWarning("Update called with invalid id: {Id}", id);
                throw new ValidationException($"Invalid customer ID: {id}");
            }

            ValidateUpdateCustomerDTO(updateCustomerDTO);

            try
            {
                var customer = await _dbContext.Customers
                    .Where(c => c.DeletedAt == null)
                    .FirstOrDefaultAsync(c => c.Id == id);
                if (customer == null)
                {
                    _logger.LogWarning("Attempted to update non-existent customer: {CustomerId}", id);
                    throw new NotFoundException("Customer", id);
                }

                // Check for duplicate email if email is being changed
                if (!string.IsNullOrWhiteSpace(updateCustomerDTO.Email) && 
                    updateCustomerDTO.Email != customer.Email)
                {
                    var existingCustomer = await _dbContext.Customers
                        .Where(c => c.DeletedAt == null)
                        .FirstOrDefaultAsync(c => c.Email == updateCustomerDTO.Email && c.Id != id);

                    if (existingCustomer != null)
                    {
                        _logger.LogWarning("Attempted to update customer with duplicate email: {Email}", updateCustomerDTO.Email);
                        throw new ConflictException(
                            $"A customer with email '{updateCustomerDTO.Email}' already exists.",
                            "Customer",
                            updateCustomerDTO.Email);
                    }
                }

                if (!string.IsNullOrWhiteSpace(updateCustomerDTO.Name))
                    customer.Name = updateCustomerDTO.Name;

                if (!string.IsNullOrWhiteSpace(updateCustomerDTO.Email))
                    customer.Email = updateCustomerDTO.Email;

                if (!string.IsNullOrWhiteSpace(updateCustomerDTO.PhoneNumber))
                    customer.PhoneNumber = updateCustomerDTO.PhoneNumber;

                customer.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync();

                _logger.LogInformation("Customer updated successfully. CustomerId: {CustomerId}", id);

                return _mapper.Map<CustomerDTO>(customer);
            }
            catch (Exception ex) when (ex is not NotFoundException && ex is not ValidationException && ex is not ConflictException)
            {
                _logger.LogError(ex, "Error occurred while updating customer: {CustomerId}", id);
                throw;
            }
        }

        public async Task Delete(int id)
        {
            if (id <= 0)
            {
                _logger.LogWarning("Delete called with invalid id: {Id}", id);
                throw new ValidationException($"Invalid customer ID: {id}");
            }

            try
            {
                var customer = await _dbContext.Customers
                    .Where(c => c.DeletedAt == null)
                    .FirstOrDefaultAsync(c => c.Id == id);
                if (customer == null)
                {
                    _logger.LogWarning("Attempted to delete non-existent customer: {CustomerId}", id);
                    throw new NotFoundException("Customer", id);
                }

                // Check if customer has active rentals
                var hasRentals = await _dbContext.Rentals.AnyAsync(r => r.CustomerId == id);
                if (hasRentals)
                {
                    _logger.LogWarning("Attempted to delete customer with active rentals: {CustomerId}", id);
                    throw new ConflictException(
                        $"Cannot delete customer with ID {id} because they have active rentals.",
                        "Customer",
                        id);
                }

                // Soft delete: set DeletedAt timestamp
                customer.DeletedAt = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync();

                _logger.LogInformation("Customer soft deleted successfully. CustomerId: {CustomerId}", id);
            }
            catch (Exception ex) when (ex is not NotFoundException && ex is not ValidationException && ex is not ConflictException)
            {
                _logger.LogError(ex, "Error occurred while deleting customer: {CustomerId}", id);
                throw;
            }
        }

        private void ValidateCreateCustomerDTO(CreateCustomerDTO dto)
        {
            var errors = new Dictionary<string, string[]>();

            if (string.IsNullOrWhiteSpace(dto.Name))
                errors.Add(nameof(dto.Name), new[] { "Customer name is required" });
            else if (dto.Name.Length > 100)
                errors.Add(nameof(dto.Name), new[] { "Customer name cannot exceed 100 characters" });

            if (string.IsNullOrWhiteSpace(dto.Email))
                errors.Add(nameof(dto.Email), new[] { "Email is required" });
            else if (!IsValidEmail(dto.Email))
                errors.Add(nameof(dto.Email), new[] { "Invalid email format" });

            if (!string.IsNullOrWhiteSpace(dto.PhoneNumber) && dto.PhoneNumber.Length > 20)
                errors.Add(nameof(dto.PhoneNumber), new[] { "Phone number cannot exceed 20 characters" });

            if (errors.Any())
            {
                _logger.LogWarning("Validation failed for CreateCustomerDTO: {Errors}", errors);
                throw new ValidationException("Customer validation failed", errors);
            }
        }

        private void ValidateUpdateCustomerDTO(UpdateCustomerDTO dto)
        {
            var errors = new Dictionary<string, string[]>();

            if (!string.IsNullOrWhiteSpace(dto.Name) && dto.Name.Length > 100)
                errors.Add(nameof(dto.Name), new[] { "Customer name cannot exceed 100 characters" });

            if (!string.IsNullOrWhiteSpace(dto.Email) && !IsValidEmail(dto.Email))
                errors.Add(nameof(dto.Email), new[] { "Invalid email format" });

            if (!string.IsNullOrWhiteSpace(dto.PhoneNumber) && dto.PhoneNumber.Length > 20)
                errors.Add(nameof(dto.PhoneNumber), new[] { "Phone number cannot exceed 20 characters" });

            if (errors.Any())
            {
                _logger.LogWarning("Validation failed for UpdateCustomerDTO: {Errors}", errors);
                throw new ValidationException("Customer validation failed", errors);
            }
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
}
