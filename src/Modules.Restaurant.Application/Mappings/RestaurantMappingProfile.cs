using System.Linq;
using AutoMapper;
using RestaurantBotPOC.Contracts.DTOs.Tenant;
using Modules.Restaurant.Contracts.DTOs.Customer;
using Modules.Restaurant.Contracts.DTOs.Menu;
using Modules.Restaurant.Contracts.DTOs.Cart;
using Modules.Restaurant.Contracts.DTOs.Order;
using Modules.Restaurant.Domain.Entities;

namespace Modules.Restaurant.Application.Mappings;

/// <summary>
/// AutoMapper profile for the Restaurant module's entity/DTO conversions.
/// </summary>
public class RestaurantMappingProfile : Profile
{
    public RestaurantMappingProfile()
    {
        // RestaurantTenantSettings carries the industry-specific Tenant fields (Phase 2 Stage 4).
        // Property-name matches handle the 4 fields shared with the Tenant DTOs; the rest of each
        // DTO/entity has no matching member on the other side and AutoMapper ignores it. Id must
        // be explicitly ignored here: TenantService merges this mapping onto a TenantResponse/
        // TenantDto that already has the correct Tenant.Id set - without the ignore, AutoMapper's
        // by-name convention overwrites it with RestaurantTenantSettings' own (unrelated) Id,
        // corrupting every tenant response's id field with the settings row's primary key instead.
        CreateMap<RestaurantTenantSettings, TenantDto>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());
        CreateMap<RestaurantTenantSettings, TenantResponse>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());
        CreateMap<CreateTenantRequest, RestaurantTenantSettings>();
        CreateMap<UpdateTenantRequest, RestaurantTenantSettings>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.TenantId, opt => opt.Ignore());

        // MenuCategory mappings
        CreateMap<MenuCategory, MenuCategoryDto>().ReverseMap();
        CreateMap<CreateMenuCategoryRequest, MenuCategory>();
        CreateMap<UpdateMenuCategoryRequest, MenuCategory>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.TenantId, opt => opt.Ignore());

        // MenuItem mappings (flattens spice levels and add-ons join collections)
        CreateMap<MenuItem, MenuItemDto>()
            .ForMember(dest => dest.SpiceLevels, opt => opt.MapFrom(src => src.MenuItemSpiceLevels.Select(ms => ms.SpiceLevel)))
            .ForMember(dest => dest.AddOns, opt => opt.MapFrom(src => src.MenuItemAddOns.Select(ma => ma.AddOn)));
        CreateMap<CreateMenuItemRequest, MenuItem>()
            .ForMember(dest => dest.MenuItemSpiceLevels, opt => opt.Ignore())
            .ForMember(dest => dest.MenuItemAddOns, opt => opt.Ignore());
        CreateMap<UpdateMenuItemRequest, MenuItem>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.TenantId, opt => opt.Ignore())
            .ForMember(dest => dest.MenuItemSpiceLevels, opt => opt.Ignore())
            .ForMember(dest => dest.MenuItemAddOns, opt => opt.Ignore());

        // AddOn mappings
        CreateMap<AddOn, AddOnDto>().ReverseMap();
        CreateMap<CreateAddOnRequest, AddOn>();
        CreateMap<UpdateAddOnRequest, AddOn>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.TenantId, opt => opt.Ignore());

        // SpiceLevel mappings
        CreateMap<SpiceLevel, SpiceLevelDto>().ReverseMap();

        // RestaurantCustomer mappings
        CreateMap<RestaurantCustomer, CustomerDto>().ReverseMap();
        CreateMap<CreateCustomerRequest, RestaurantCustomer>();

        // Cart mappings
        CreateMap<Cart, CartDto>()
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.CartItems));

        CreateMap<CartItem, CartItemDto>()
            .ForMember(dest => dest.MenuItemName, opt => opt.MapFrom(src => src.MenuItem != null ? src.MenuItem.Name : string.Empty))
            .ForMember(dest => dest.SpiceLevelName, opt => opt.MapFrom(src => src.SpiceLevel != null ? src.SpiceLevel.Name : null))
            .ForMember(dest => dest.AddOns, opt => opt.MapFrom(src => src.CartItemAddOns));

        CreateMap<CartItemAddOn, CartItemAddOnDto>()
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.AddOn != null ? src.AddOn.Name : string.Empty));

        // Order mappings
        CreateMap<Order, OrderDto>()
            .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus.ToString()))
            .ForMember(dest => dest.PaymentStatus, opt => opt.MapFrom(src => src.PaymentStatus.ToString()))
            .ForMember(dest => dest.PaymentMethod, opt => opt.MapFrom(src => src.PaymentMethod.ToString()))
            .ForMember(dest => dest.AddOnsTotal, opt => opt.MapFrom(src => src.OrderItems.Sum(oi => oi.OrderItemAddOns.Sum(oia => oia.Price) * oi.Quantity)));

        CreateMap<OrderItem, OrderItemDto>();
        CreateMap<OrderItemAddOn, OrderItemAddOnDto>();
        CreateMap<Payment, PaymentDto>()
            .ForMember(dest => dest.PaymentStatus, opt => opt.MapFrom(src => src.PaymentStatus.ToString()))
            .ForMember(dest => dest.PaymentMethod, opt => opt.MapFrom(src => src.PaymentMethod.ToString()));
    }
}
