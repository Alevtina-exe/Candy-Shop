using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Moq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using WEB_453502_OGIENKO.Tests.Helpers;
using WEB_453502_OGIENKO.UI.Controllers;
using WEB_453502_OGIENKO.UI.HelperClasses;
using WEB_453502_OGIENKO.UI.Models;
using WEB_453502_OGIENKO.UI.Services;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Controllers;

public class AccountControllerTests
{
    private static readonly KeycloakData DefaultKeycloak = new()
    {
        Host = "https://kc.local",
        Realm = "r",
        ClientId = "c",
        ClientSecret = "s"
    };

    private static (AccountController ctrl,
                    Mock<ITokenAccessor> token,
                    Mock<IFileService> file,
                    MockHttpMessageHandler handler,
                    HttpClient httpClient) Setup(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? responder = null,
        bool tokenFails = false)
    {
        responder ??= (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));

        var handler = new MockHttpMessageHandler(responder);
        var httpClient = new HttpClient(handler);

        var token = new Mock<ITokenAccessor>();
        if (tokenFails)
        {
            token.Setup(t => t.SetAuthorizationHeaderAsync(It.IsAny<HttpClient>(), It.IsAny<bool>()))
                 .ThrowsAsync(new InvalidOperationException("no token"));
        }
        else
        {
            token.Setup(t => t.SetAuthorizationHeaderAsync(It.IsAny<HttpClient>(), It.IsAny<bool>()))
                 .Returns(Task.CompletedTask);
        }

        var file = new Mock<IFileService>();
        file.Setup(f => f.SaveFileAsync(It.IsAny<IFormFile>()))
            .ReturnsAsync("Images/avatar.png");

        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(c => c.HttpContext).Returns(new DefaultHttpContext());

        var ctrl = new AccountController(
            ctxAccessor.Object,
            httpClient,
            token.Object,
            Options.Create(DefaultKeycloak),
            file.Object);

        var httpContext = new DefaultHttpContext();
        var actionDescriptor = new ControllerActionDescriptor
        {
            ControllerName = nameof(AccountController),
            ControllerTypeInfo = typeof(AccountController).GetTypeInfo()
        };

        var actionContext = new ActionContext(httpContext, new RouteData(), actionDescriptor);

        ctrl.ControllerContext = new ControllerContext(actionContext);
        ctrl.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());

        // Мок IUrlHelper — вместо реального UrlHelper, которому нужен IRouter
        var urlHelper = new Mock<IUrlHelper>();
        urlHelper
            .Setup(u => u.Action(It.IsAny<UrlActionContext>()))
            .Returns("/Home/Index");
        ctrl.Url = urlHelper.Object;

        return (ctrl, token, file, handler, httpClient);
    }

    // ---------- Register GET ----------

    [Fact]
    public void Register_Get_ReturnsViewWithEmptyModel()
    {
        var (ctrl, _, _, _, http) = Setup();

        var result = ctrl.Register();

        var view = result.Should().BeOfType<ViewResult>().Subject;
        view.Model.Should().BeOfType<RegisterUserViewModel>();

        http.Dispose();
    }

    // ---------- Register POST ----------

    [Fact]
    public async Task Register_Post_InvalidModelState_ReturnsViewWithSameModel()
    {
        var (ctrl, _, _, _, http) = Setup();
        ctrl.ModelState.AddModelError("Email", "required");
        var model = new RegisterUserViewModel { Email = "", Password = "p", ConfirmPassword = "p" };

        var result = await ctrl.Register(model);

        result.Should().BeOfType<ViewResult>()
              .Which.Model.Should().BeSameAs(model);

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_NullModel_ReturnsBadRequest()
    {
        var (ctrl, _, _, _, http) = Setup();

        var result = await ctrl.Register(null!);

        result.Should().BeOfType<BadRequestResult>();

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_TokenFails_ReturnsUnauthorized()
    {
        var (ctrl, _, _, _, http) = Setup(tokenFails: true);
        var model = new RegisterUserViewModel { Email = "a@b.c", Password = "p", ConfirmPassword = "p" };

        var result = await ctrl.Register(model);

        result.Should().BeOfType<UnauthorizedResult>();

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_NoAvatar_UsesDefaultAvatarPath()
    {
        string? capturedBody = null;
        var (ctrl, _, fileSvc, _, http) = Setup((req, _) =>
        {
            capturedBody = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));
        });

        var model = new RegisterUserViewModel { Email = "a@b.c", Password = "p", ConfirmPassword = "p" };
        await ctrl.Register(model);

        capturedBody.Should().NotBeNull();
        capturedBody!.Should().Contain("/images/default-profile-picture.png");
        fileSvc.Verify(f => f.SaveFileAsync(It.IsAny<IFormFile>()), Times.Never);

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_WithAvatar_CallsFileService()
    {
        var (ctrl, _, fileSvc, _, http) = Setup();
        var avatar = TestFormFile.Create("a.png", "x");
        var model = new RegisterUserViewModel
        {
            Email = "a@b.c",
            Password = "p",
            ConfirmPassword = "p",
            Avatar = avatar
        };

        await ctrl.Register(model);

        fileSvc.Verify(f => f.SaveFileAsync(avatar), Times.Once);

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_Success_RedirectsToHome()
    {
        var (ctrl, _, _, _, http) = Setup();

        var model = new RegisterUserViewModel { Email = "a@b.c", Password = "p", ConfirmPassword = "p" };
        var result = await ctrl.Register(model);

        var redirect = result.Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be("/Home/Index");

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_KeycloakError_ReturnsBadRequestWithBody()
    {
        var (ctrl, _, _, _, http) = Setup((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.Conflict)
            {
                Content = new StringContent("user exists", Encoding.UTF8, "text/plain")
            }));

        var model = new RegisterUserViewModel { Email = "a@b.c", Password = "p", ConfirmPassword = "p" };
        var result = await ctrl.Register(model);

        var bad = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        bad.Value!.ToString().Should().Contain("Conflict").And.Contain("user exists");

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_UsesConfiguredKeycloakRealmUrl()
    {
        var (ctrl, _, _, handler, http) = Setup();

        await ctrl.Register(new RegisterUserViewModel
        {
            Email = "a@b.c",
            Password = "p",
            ConfirmPassword = "p"
        });

        handler.Requests.Single().RequestUri!.AbsoluteUri
            .Should().Be("https://kc.local/admin/realms/r/users");

        http.Dispose();
    }

    [Fact]
    public async Task Register_Post_SendsCamelCaseJson()
    {
        string? body = null;
        var (ctrl, _, _, _, http) = Setup((req, _) =>
        {
            body = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));
        });

        await ctrl.Register(new RegisterUserViewModel
        {
            Email = "user@x.com",
            Password = "secret",
            ConfirmPassword = "secret"
        });

        body.Should().NotBeNull();
        var doc = JsonDocument.Parse(body!);
        doc.RootElement.TryGetProperty("email", out _).Should().BeTrue();
        doc.RootElement.TryGetProperty("username", out _).Should().BeTrue();
        doc.RootElement.TryGetProperty("attributes", out _).Should().BeTrue();
        doc.RootElement.TryGetProperty("credentials", out _).Should().BeTrue();
        doc.RootElement.GetProperty("email").GetString().Should().Be("user@x.com");

        http.Dispose();
    }


    [Fact]
    public async Task Login_ChallengesKeycloakScheme()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();

        var authService = new Mock<IAuthenticationService>();
        authService
            .Setup(a => a.ChallengeAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);

        var sp = new Mock<IServiceProvider>();
        sp.Setup(s => s.GetService(typeof(IAuthenticationService)))
          .Returns(authService.Object);
        httpContext.RequestServices = sp.Object;

        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(a => a.HttpContext).Returns(httpContext);

        var ctrl = new AccountController(
            ctxAccessor.Object,
            new HttpClient(),
            Mock.Of<ITokenAccessor>(),
            Options.Create(new KeycloakData { Host = "https://kc", Realm = "r" }),
            Mock.Of<IFileService>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.Action(It.IsAny<UrlActionContext>()))
                 .Returns("/Home/Index");
        ctrl.Url = urlHelper.Object;

        // Act
        await ctrl.Login();

        // Assert
        authService.Verify(a => a.ChallengeAsync(
            It.IsAny<HttpContext>(),
            "keycloak",
            It.IsAny<AuthenticationProperties>()), Times.Once);
    }
    [Fact]
    public async Task Login_WithReturnUrl_UsesItAsRedirectUri()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();

        AuthenticationProperties? captured = null;
        var authService = new Mock<IAuthenticationService>();
        authService
            .Setup(a => a.ChallengeAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>((_, _, p) => captured = p)
            .Returns(Task.CompletedTask);

        var sp = new Mock<IServiceProvider>();
        sp.Setup(s => s.GetService(typeof(IAuthenticationService)))
          .Returns(authService.Object);
        httpContext.RequestServices = sp.Object;

        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(a => a.HttpContext).Returns(httpContext);

        var ctrl = new AccountController(
            ctxAccessor.Object,
            new HttpClient(),
            Mock.Of<ITokenAccessor>(),
            Options.Create(new KeycloakData { Host = "https://kc", Realm = "r" }),
            Mock.Of<IFileService>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        // Act
        await ctrl.Login("/Admin/GummiCandyPages/Index");

        // Assert
        captured.Should().NotBeNull();
        captured!.RedirectUri.Should().Be("/Admin/GummiCandyPages/Index");
    }

    [Fact]
    public async Task Logout_SignsOutCookieAndKeycloakSchemes()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();

        var signOutCalls = new List<string>();
        var authService = new Mock<IAuthenticationService>();
        authService
            .Setup(a => a.SignOutAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, AuthenticationProperties>(
                (_, scheme, _) => signOutCalls.Add(scheme))
            .Returns(Task.CompletedTask);

        var sp = new Mock<IServiceProvider>();
        sp.Setup(s => s.GetService(typeof(IAuthenticationService)))
          .Returns(authService.Object);
        httpContext.RequestServices = sp.Object;

        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(a => a.HttpContext).Returns(httpContext);

        var ctrl = new AccountController(
            ctxAccessor.Object,
            new HttpClient(),
            Mock.Of<ITokenAccessor>(),
            Options.Create(new KeycloakData { Host = "https://kc", Realm = "r" }),
            Mock.Of<IFileService>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper
            .Setup(u => u.Action(It.IsAny<UrlActionContext>()))
            .Returns("/Home/Index");
        ctrl.Url = urlHelper.Object;

        // Act
        await ctrl.Logout();

        // Assert
        signOutCalls.Should().Contain("Cookies");
        signOutCalls.Should().Contain("keycloak");
        signOutCalls.Should().HaveCount(2);
    }
}