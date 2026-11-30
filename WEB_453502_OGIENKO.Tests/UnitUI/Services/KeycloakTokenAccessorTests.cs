using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Moq;
using System.Net;
using System.Security.Claims;
using WEB_453502_OGIENKO.Tests.Helpers;
using WEB_453502_OGIENKO.UI.HelperClasses;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Services;

public class KeycloakTokenAccessorTests
{
    private static readonly KeycloakData DefaultKeycloak = new()
    {
        Host = "https://keycloak.local",
        Realm = "myrealm",
        ClientId = "ui",
        ClientSecret = "secret"
    };


    [Fact]
    public async Task SetAuthorizationHeaderAsync_ClientMode_Success_SetsBearer()
    {
        // Arrange
        var json = """{"access_token":"token-123","expires_in":300}""";
        var handler = MockHttpMessageHandler.ReturnsOk(json);
        var httpClient = new HttpClient(handler);

        var ctxAccessor = new Mock<IHttpContextAccessor>();
        var tokenAccessor = new KeycloakTokenAccessor(
            ctxAccessor.Object,
            TestOptionsFactory.Create(DefaultKeycloak),
            httpClient);

        var target = new HttpClient();

        // Act
        await tokenAccessor.SetAuthorizationHeaderAsync(target, isClient: true);

        // Assert
        target.DefaultRequestHeaders.Authorization.Should().NotBeNull();
        target.DefaultRequestHeaders.Authorization!.Scheme.Should().Be("Bearer");
        target.DefaultRequestHeaders.Authorization.Parameter.Should().Be("token-123");

        var req = handler.Requests.Single();
        req.Method.Should().Be(HttpMethod.Post);
        req.RequestUri!.AbsoluteUri.Should().Be(
            "https://keycloak.local/realms/myrealm/protocol/openid-connect/token");

        var body = await req.Content!.ReadAsStringAsync();
        body.Should().Contain("client_id=ui");
        body.Should().Contain("client_secret=secret");
        body.Should().Contain("grant_type=client_credentials");

        httpClient.Dispose();
        target.Dispose();
    }

    [Fact]
    public async Task SetAuthorizationHeaderAsync_ClientMode_ServerError_Throws()
    {
        var handler = MockHttpMessageHandler.Returns(HttpStatusCode.Unauthorized);
        var httpClient = new HttpClient(handler);

        var accessor = new KeycloakTokenAccessor(
            new Mock<IHttpContextAccessor>().Object,
            TestOptionsFactory.Create(DefaultKeycloak),
            httpClient);

        var act = async () => await accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: true);

        await act.Should().ThrowAsync<HttpRequestException>();

        httpClient.Dispose();
    }

    [Fact]
    public async Task SetAuthorizationHeaderAsync_ClientMode_MissingAccessToken_Throws()
    {
        var handler = MockHttpMessageHandler.ReturnsOk("""{"expires_in":300}""");
        var httpClient = new HttpClient(handler);

        var accessor = new KeycloakTokenAccessor(
            new Mock<IHttpContextAccessor>().Object,
            TestOptionsFactory.Create(DefaultKeycloak),
            httpClient);

        var act = async () => await accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: true);

        var ex = await act.Should().ThrowAsync<HttpRequestException>();
        ex.Which.Message.Should().Contain("access_token");

        httpClient.Dispose();
    }

    [Fact]
    public async Task SetAuthorizationHeaderAsync_ClientMode_EmptyAccessToken_Throws()
    {
        var handler = MockHttpMessageHandler.ReturnsOk("""{"access_token":"","expires_in":300}""");
        var httpClient = new HttpClient(handler);

        var accessor = new KeycloakTokenAccessor(
            new Mock<IHttpContextAccessor>().Object,
            TestOptionsFactory.Create(DefaultKeycloak),
            httpClient);

        var act = async () => await accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: true);

        await act.Should().ThrowAsync<HttpRequestException>();

        httpClient.Dispose();
    }

    [Fact]
    public async Task SetAuthorizationHeaderAsync_ClientMode_InvalidJson_Throws()
    {
        var handler = MockHttpMessageHandler.ReturnsOk("<html>");
        var httpClient = new HttpClient(handler);

        var accessor = new KeycloakTokenAccessor(
            new Mock<IHttpContextAccessor>().Object,
            TestOptionsFactory.Create(DefaultKeycloak),
            httpClient);

        var act = async () => await accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: true);

        await act.Should().ThrowAsync<Exception>();

        httpClient.Dispose();
    }

    // -------- User token (isClient: false) --------

    [Fact]
    public async Task SetAuthorizationHeaderAsync_UserMode_NoHttpContext_Throws()
    {
        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(x => x.HttpContext).Returns((HttpContext?)null);

        var accessor = new KeycloakTokenAccessor(
            ctxAccessor.Object,
            TestOptionsFactory.Create(DefaultKeycloak),
            new HttpClient());

        var act = async () => await accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: false);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task SetAuthorizationHeaderAsync_UserMode_NoAuthenticatedPrincipal_Throws()
    {
        var http = new DefaultHttpContext();

        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(x => x.HttpContext).Returns(http);

        var accessor = new KeycloakTokenAccessor(
            ctxAccessor.Object,
            TestOptionsFactory.Create(DefaultKeycloak),
            new HttpClient());

        var act = async () => await accessor.SetAuthorizationHeaderAsync(new HttpClient(), isClient: false);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task SetAuthorizationHeaderAsync_UserMode_WithToken_SetsBearer()
    {
        // Arrange
        var http = new DefaultHttpContext();

        var authService = new Mock<IAuthenticationService>();

        var properties = new AuthenticationProperties();
        properties.Items[".Token.access_token"] = "tok-42";

        authService
            .Setup(a => a.AuthenticateAsync(http, "keycloak"))
            .ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity("keycloak")),
                properties,
                "keycloak")));

        var sp = new Mock<IServiceProvider>();
        sp.Setup(s => s.GetService(typeof(IAuthenticationService)))
          .Returns(authService.Object);
        http.RequestServices = sp.Object;

        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(a => a.HttpContext).Returns(http);

        var accessor = new KeycloakTokenAccessor(
            ctxAccessor.Object,
            Options.Create(new KeycloakData
            {
                Host = "https://kc",
                Realm = "r",
                ClientId = "c",
                ClientSecret = "s"
            }),
            new HttpClient());

        var target = new HttpClient();

        // Act
        await accessor.SetAuthorizationHeaderAsync(target, isClient: false);

        // Assert
        target.DefaultRequestHeaders.Authorization.Should().NotBeNull();
        target.DefaultRequestHeaders.Authorization!.Scheme.Should().Be("Bearer");
        target.DefaultRequestHeaders.Authorization.Parameter.Should().Be("tok-42");
    }
}