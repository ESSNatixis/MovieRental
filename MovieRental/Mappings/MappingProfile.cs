using AutoMapper;
using MovieRental.Rental.DTOs;
using MovieRental.Customer.DTOs;
using MovieRental.Movie.DTOs;

namespace MovieRental.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Rental mappings
            CreateMap<CreateRentalDTO, Rental.Rental>();
            
            CreateMap<Rental.Rental, RentalDTO>()
                .ForMember(dest => dest.MovieTitle, opt => opt.MapFrom(src => src.Movie != null ? src.Movie.Title : string.Empty))
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer != null ? src.Customer.Name : string.Empty));

            // Customer mappings
            CreateMap<CreateCustomerDTO, Customer.Customer>()
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow));
            
            CreateMap<Customer.Customer, CustomerDTO>();

            // Movie mappings
            CreateMap<Movie.Movie, MovieDTO>();
        }
    }
}
