using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Billing;

namespace Platform.Api.Controllers;

/// <summary>
/// Platform-admin visibility into tenant billing: invoices generated from metered usage
/// (Phase 3 Step 5.2's IBillingService), read here for the first time - the billing domain model
/// and generation logic already existed, but nothing exposed it over HTTP. Not reachable by
/// RestaurantOwner: what the platform charges a tenant is a platform-level concern, not something
/// a tenant's own staff should see or trigger.
/// </summary>
[ApiController]
[Route("api/admin/billing")]
[Authorize(Roles = "Admin")]
public class BillingController : ControllerBase
{
    private readonly IBillingService _billingService;
    private readonly IMapper _mapper;

    public BillingController(IBillingService billingService, IMapper mapper)
    {
        _billingService = billingService;
        _mapper = mapper;
    }

    /// <summary>
    /// Lists every invoice across every tenant, most recent first.
    /// </summary>
    [HttpGet("invoices")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<InvoiceDto>>))]
    public async Task<IActionResult> GetAllInvoices(CancellationToken cancellationToken)
    {
        var invoices = await _billingService.GetAllInvoicesAsync(cancellationToken);
        var dtos = _mapper.Map<List<InvoiceDto>>(invoices);
        return Ok(ApiResponse<List<InvoiceDto>>.SuccessResponse(dtos));
    }

    /// <summary>
    /// Retrieves one invoice, including its line items.
    /// </summary>
    [HttpGet("invoices/{invoiceId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<InvoiceDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetInvoiceById([FromRoute] Guid invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await _billingService.GetInvoiceByIdAsync(invoiceId, cancellationToken);
        if (invoice == null)
        {
            return NotFound(ApiResponse<InvoiceDto>.FailureResponse(
                new List<string> { $"Invoice {invoiceId} was not found." }));
        }

        return Ok(ApiResponse<InvoiceDto>.SuccessResponse(_mapper.Map<InvoiceDto>(invoice)));
    }

    /// <summary>
    /// Lists a specific tenant's invoices, most recent first.
    /// </summary>
    [HttpGet("tenants/{tenantId:guid}/invoices")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<InvoiceDto>>))]
    public async Task<IActionResult> GetInvoicesForTenant([FromRoute] Guid tenantId, CancellationToken cancellationToken)
    {
        var invoices = await _billingService.GetInvoicesForTenantAsync(tenantId, cancellationToken);
        var dtos = _mapper.Map<List<InvoiceDto>>(invoices);
        return Ok(ApiResponse<List<InvoiceDto>>.SuccessResponse(dtos));
    }

    /// <summary>
    /// Closes a billing period for a tenant and generates the resulting invoice from its recorded
    /// usage. Idempotency/scheduling (e.g. "close every tenant's period automatically on the 1st")
    /// is a future workflow-engine concern - this is the manual trigger for now.
    /// </summary>
    [HttpPost("tenants/{tenantId:guid}/invoices/generate")]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<InvoiceDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GenerateInvoice(
        [FromRoute] Guid tenantId, [FromBody] GenerateInvoiceRequest request, CancellationToken cancellationToken)
    {
        if (request.PeriodEnd <= request.PeriodStart)
        {
            return BadRequest(ApiResponse<InvoiceDto>.FailureResponse(
                new List<string> { "'periodEnd' must be after 'periodStart'." }));
        }

        try
        {
            var invoice = await _billingService.GenerateInvoiceAsync(
                tenantId, request.PeriodStart, request.PeriodEnd, cancellationToken);
            var dto = _mapper.Map<InvoiceDto>(invoice);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<InvoiceDto>.SuccessResponse(dto));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<InvoiceDto>.FailureResponse(new List<string> { ex.Message }));
        }
    }
}
