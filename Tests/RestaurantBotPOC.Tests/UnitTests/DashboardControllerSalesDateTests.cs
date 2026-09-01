using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Modules.Restaurant.Api.Controllers;
using Modules.Restaurant.Application.Interfaces;
using Modules.Restaurant.Contracts.DTOs.Dashboard;
using Moq;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Platform.Core.Interfaces;
using Xunit;

namespace RestaurantBotPOC.Tests.UnitTests;

/// <summary>
/// Regression coverage for a real bug found while retesting the restaurant-owner portal's API
/// surface: GET /api/dashboard/{tenantId}/sales?fromDate=&amp;toDate= model-binds query-string
/// dates as DateTime.Kind=Unspecified, which Npgsql rejects outright against a timestamptz
/// column ("only UTC is supported") - every call with an explicit date range 500'd. The
/// GetSalesReport action now normalizes both dates to Utc before calling the service, regardless
/// of whether they came from the client or the "last 30 days" default.
/// </summary>
public class DashboardControllerSalesDateTests
{
    private static DashboardController CreateController(Mock<IDashboardService> dashboardService)
    {
        var controller = new DashboardController(
            dashboardService.Object,
            Mock.Of<IOrderService>(),
            Mock.Of<IPlatformUnitOfWork>(),
            NullLogger<DashboardController>.Instance);

        var user = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Role, "Admin") }, "TestAuth"));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };

        return controller;
    }

    [Fact]
    public async Task GetSalesReport_ClientSuppliedDates_AreNormalizedToUtcBeforeReachingTheService()
    {
        DateTime? capturedFrom = null;
        DateTime? capturedTo = null;
        var dashboardService = new Mock<IDashboardService>();
        dashboardService
            .Setup(s => s.GetSalesReportAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .Callback<Guid, DateTime, DateTime>((_, from, to) => { capturedFrom = from; capturedTo = to; })
            .ReturnsAsync(ApiResponse<SalesSummaryDto>.SuccessResponse(new SalesSummaryDto()));

        var controller = CreateController(dashboardService);

        // Simulates what ASP.NET Core's model binder actually produces for ?fromDate=2026-08-01 -
        // Kind=Unspecified, not Utc.
        var clientFromDate = DateTime.SpecifyKind(new DateTime(2026, 8, 1), DateTimeKind.Unspecified);
        var clientToDate = DateTime.SpecifyKind(new DateTime(2026, 9, 1), DateTimeKind.Unspecified);

        await controller.GetSalesReport(Guid.NewGuid(), clientFromDate, clientToDate);

        Assert.Equal(DateTimeKind.Utc, capturedFrom!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, capturedTo!.Value.Kind);
    }

    [Fact]
    public async Task GetSalesReport_NoDatesSupplied_DefaultsAreAlsoUtc()
    {
        DateTime? capturedFrom = null;
        DateTime? capturedTo = null;
        var dashboardService = new Mock<IDashboardService>();
        dashboardService
            .Setup(s => s.GetSalesReportAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .Callback<Guid, DateTime, DateTime>((_, from, to) => { capturedFrom = from; capturedTo = to; })
            .ReturnsAsync(ApiResponse<SalesSummaryDto>.SuccessResponse(new SalesSummaryDto()));

        var controller = CreateController(dashboardService);

        await controller.GetSalesReport(Guid.NewGuid());

        Assert.Equal(DateTimeKind.Utc, capturedFrom!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, capturedTo!.Value.Kind);
    }
}
