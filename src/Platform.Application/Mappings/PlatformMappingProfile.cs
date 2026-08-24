using AutoMapper;
using RestaurantBotPOC.Contracts.DTOs.Auth;
using RestaurantBotPOC.Contracts.DTOs.Billing;
using RestaurantBotPOC.Contracts.DTOs.Tenant;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Platform.Application.Mappings;

/// <summary>
/// AutoMapper profile for platform-level entity/DTO conversions (Role, User, Tenant).
/// </summary>
public class PlatformMappingProfile : Profile
{
    public PlatformMappingProfile()
    {
        CreateMap<Role, RoleDto>();

        CreateMap<User, UserDto>()
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => new RoleDto { Name = src.GlobalRole }))
            .ForMember(dest => dest.TenantId, opt => opt.Ignore());

        CreateMap<Tenant, TenantDto>().ReverseMap();
        CreateMap<Tenant, TenantResponse>();
        CreateMap<CreateTenantRequest, Tenant>();
        CreateMap<UpdateTenantRequest, Tenant>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());

        CreateMap<Invoice, InvoiceDto>();
        CreateMap<InvoiceLine, InvoiceLineDto>();
    }
}
