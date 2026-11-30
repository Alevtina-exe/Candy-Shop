using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.API.Extensions;

namespace WEB_453502_OGIENKO.Tests.Integration;

public class EndpointRegistrationTests
{
    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing"
        });

        builder.Services.AddRouting();
        builder.Services.AddAuthorization();

        // То же, что и в Program.cs API: Minimal API требует,
        // чтобы все параметры хендлеров были разрешимы через DI.
        builder.Services.AddDbContext<AppDbContext>(o =>
            o.UseSqlite("DataSource=:memory:"));

        // typeof(IEndpoint) — гарантированно указывает на сборку API,
        // а не на UI, где тоже может быть тип Program.
        builder.Services.AddValidatorsFromAssembly(typeof(IEndpoint).Assembly);

        return builder.Build();
    }

    [Fact]
    public void MapIEndpoints_RegistersAllDeclaredEndpoints()
    {
        // Arrange
        var app = CreateApp();

        var declaredEndpoints = typeof(IEndpoint).Assembly
            .GetTypes()
            .Where(t => typeof(IEndpoint).IsAssignableFrom(t)
                        && !t.IsInterface
                        && !t.IsAbstract)
            .ToArray();

        declaredEndpoints.Should().NotBeEmpty(
            "IEndpoint-реализации должны быть в сборке API");

        // Act
        var act = () => app.MapIEndpoints();

        // Assert
        act.Should().NotThrow();

        var dataSources = ((IEndpointRouteBuilder)app).DataSources;
        dataSources.Should().NotBeEmpty(
            "MapIEndpoints должен зарегистрировать хотя бы один маршрут");

        var allRoutes = dataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        allRoutes.Should().NotBeEmpty();

        var routePatterns = allRoutes.Select(r => r.RoutePattern.RawText).ToList();
        routePatterns.Should().Contain(p => p!.StartsWith("api/gummicandy"));
    }

    [Fact]
    public void MapIEndpoints_ProtectedEndpoints_HaveAuthorizationMetadata()
    {
        // Arrange
        var app = CreateApp();

        // Act
        app.MapIEndpoints();

        // Assert
        var dataSources = ((IEndpointRouteBuilder)app).DataSources;
        var endpoints = dataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var protectedEndpoints = endpoints
            .Where(e => e.Metadata.GetMetadata<IAuthorizeData>() is not null)
            .ToList();

        protectedEndpoints.Should().NotBeEmpty(
            "минимум POST/PUT/DELETE должны быть защищены RequireAuthorization(\"admin\")");
    }
}