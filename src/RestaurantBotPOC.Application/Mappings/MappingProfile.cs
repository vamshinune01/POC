using System.Linq;
using AutoMapper;
using RestaurantBotPOC.Contracts.DTOs.Auth;
using RestaurantBotPOC.Contracts.DTOs.Menu;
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

        // MenuCategory mappings
        CreateMap<MenuCategory, MenuCategoryDto>().ReverseMap();
        CreateMap<CreateMenuCategoryRequest, MenuCategory>();
        CreateMap<UpdateMenuCategoryRequest, MenuCategory>();

        // MenuItem mappings (flattens spice levels and add-ons join collections)
        CreateMap<MenuItem, MenuItemDto>()
            .ForMember(dest => dest.SpiceLevels, opt => opt.MapFrom(src => src.MenuItemSpiceLevels.Select(ms => ms.SpiceLevel)))
            .ForMember(dest => dest.AddOns, opt => opt.MapFrom(src => src.MenuItemAddOns.Select(ma => ma.AddOn)));
        CreateMap<CreateMenuItemRequest, MenuItem>()
            .ForMember(dest => dest.MenuItemSpiceLevels, opt => opt.Ignore())
            .ForMember(dest => dest.MenuItemAddOns, opt => opt.Ignore());
        CreateMap<UpdateMenuItemRequest, MenuItem>()
            .ForMember(dest => dest.MenuItemSpiceLevels, opt => opt.Ignore())
            .ForMember(dest => dest.MenuItemAddOns, opt => opt.Ignore());

        // AddOn mappings
        CreateMap<AddOn, AddOnDto>().ReverseMap();
        CreateMap<CreateAddOnRequest, AddOn>();
        CreateMap<UpdateAddOnRequest, AddOn>();

        // SpiceLevel mappings
        CreateMap<SpiceLevel, SpiceLevelDto>().ReverseMap();
    }
}
