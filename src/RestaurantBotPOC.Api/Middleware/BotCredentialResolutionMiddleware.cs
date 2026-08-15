using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Api.Middleware;

/// <summary>
/// Authenticates requests under /api/bot using a tenant-bound or shared-gateway bot credential
/// (see <see cref="RestaurantBotPOC.Domain.Entities.TenantBotCredential"/>), and establishes
/// tenant context immediately for tenant-bound credentials. Replaces the previous single global
/// API key, which gave any caller with the key access to every tenant's bot endpoints.
/// </summary>
public class BotCredentialResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<BotCredentialResolutionMiddleware> _logger;

    public BotCredentialResolutionMiddleware(RequestDelegate next, ILogger<BotCredentialResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, RestaurantBotPOCDbContext dbContext, ITenantContext tenantContext)
    {
        if (!context.Request.Path.StartsWithSegments("/api/bot"))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("X-Bot-Api-Key", out var rawKeyHeader) || string.IsNullOrWhiteSpace(rawKeyHeader))
        {
            _logger.LogWarning("Bot access attempt with missing X-Bot-Api-Key header.");
            await WriteUnauthorizedAsync(context, "Missing X-Bot-Api-Key header.");
            return;
        }

        var keyHash = ComputeKeyHash(rawKeyHeader.ToString());

        // TenantId on TenantBotCredential is nullable, so this table is deliberately outside the
        // DbContext's automatic tenant-filter loop - it must be queryable before tenant is known.
        var credential = await dbContext.TenantBotCredentials
            .Include(c => c.Tenant)
            .FirstOrDefaultAsync(c => c.KeyHash == keyHash && !c.IsDeleted);

        if (credential == null || credential.Status != "Active")
        {
            _logger.LogWarning("Unauthorized bot access attempt: invalid or revoked X-Bot-Api-Key.");
            await WriteUnauthorizedAsync(context, "Invalid or revoked X-Bot-Api-Key.");
            return;
        }

        if (credential.TenantId.HasValue)
        {
            if (credential.Tenant == null || credential.Tenant.IsDeleted || credential.Tenant.Status != "Active")
            {
                _logger.LogWarning("Bot credential {CredentialId} rejected: tenant is inactive or missing.", credential.Id);
                await WriteUnauthorizedAsync(context, "The tenant for this bot credential is inactive.");
                return;
            }

            tenantContext.SetTenantId(credential.TenantId.Value);
        }
        // else: shared-gateway credential (e.g. voice/IVR) - tenant is resolved later in the
        // request, once business logic identifies it (e.g. dialed-number routing).

        await _next(context);
    }

    private static string ComputeKeyHash(string rawKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
        return Convert.ToHexString(bytes);
    }

    private static async Task WriteUnauthorizedAsync(HttpContext context, string error)
    {
        context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        context.Response.ContentType = "application/json";

        var err = new BaseResponse
        {
            Success = false,
            Message = "Unauthorized.",
            Errors = new List<string> { error }
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(err, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
