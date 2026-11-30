using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WEB_453502_OGIENKO.UI.Extensions;
using WEB_453502_OGIENKO.UI.HelperClasses;
using WEB_453502_OGIENKO.UI.Services.Authentication;
using WEB_453502_OGIENKO.UI.Services.GummiCandyService;
using WEB_453502_OGIENKO.UI.Services.GummiCategoryService;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Extensions;

public class HostingExtensionsTests
{
    private static WebApplicationBuilder CreateBuilder()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing"
        });

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["UriData:ApiUri"] = "https://api.local/api/",
            ["Keycloak:Host"] = "https://kc.local",
            ["Keycloak:Realm"] = "myrealm",
            ["Keycloak:ClientId"] = "ui",
            ["Keycloak:ClientSecret"] = "secret"
        });

        return builder;
    }

    [Fact]
    public void RegisterCustomServices_RegistersAllExpectedServices()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.RegisterCustomServices();

        // Assert
        using var sp = builder.Services.BuildServiceProvider();

        sp.GetService<IGummiCandyService>().Should().NotBeNull();
        sp.GetService<IGummiCategoryService>().Should().NotBeNull();
        sp.GetService<ITokenAccessor>().Should().NotBeNull();
    }

    [Fact]
    public void RegisterCustomServices_ConfiguresKeycloakOptions()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.RegisterCustomServices();

        // Assert
        using var sp = builder.Services.BuildServiceProvider();
        var options = sp.GetRequiredService<IOptions<KeycloakData>>().Value;

        options.Host.Should().Be("https://kc.local");
        options.Realm.Should().Be("myrealm");
        options.ClientId.Should().Be("ui");
        options.ClientSecret.Should().Be("secret");
    }

    [Fact]
    public void RegisterCustomServices_GummiCandyClientHasCorrectBaseAddress()
    {
        // Arrange
        var builder = CreateBuilder();
        builder.RegisterCustomServices();

        // Assert
        using var sp = builder.Services.BuildServiceProvider();
        var factory = sp.GetRequiredService<IHttpClientFactory>();
        var client = factory.CreateClient(nameof(IGummiCandyService));

        client.BaseAddress.Should().Be(new Uri("https://api.local/api/gummicandy/"));
    }

    [Fact]
    public void RegisterCustomServices_GummiCategoryClientHasCorrectBaseAddress()
    {
        // Arrange
        var builder = CreateBuilder();
        builder.RegisterCustomServices();

        // Assert
        using var sp = builder.Services.BuildServiceProvider();
        var factory = sp.GetRequiredService<IHttpClientFactory>();
        var client = factory.CreateClient(nameof(IGummiCategoryService));

        client.BaseAddress.Should().Be(new Uri("https://api.local/api/categories/"));
    }
}