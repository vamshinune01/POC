using AutoMapper;
using RestaurantBotPOC.Contracts.DTOs.Auth;
using RestaurantBotPOC.Contracts.DTOs.Restaurant;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Application.Mappings;

/// <summary>
/// AutoMapper profile for converting Domain entities to DTOs.
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Role, RoleDto>();
        
        CreateMap<User, UserDto>()
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.Role));

        CreateMap<Restaurant, RestaurantDto>().ReverseMap();
        CreateMap<Restaurant, RestaurantResponse>();
        CreateMap<CreateRestaurantRequest, Restaurant>();
        CreateMap<UpdateRestaurantRequest, Restaurant>();
    }
}
