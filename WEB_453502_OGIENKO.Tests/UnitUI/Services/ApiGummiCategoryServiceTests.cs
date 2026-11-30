using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text;
using WEB_453502_OGIENKO.Tests.Helpers;
using WEB_453502_OGIENKO.UI.Services.GummiCategoryService;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Services;

public class ApiGummiCategoryServiceTests
{
    private static (ApiGummiCategoryService svc, MockHttpMessageHandler handler, HttpClient client) Setup(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    {
        var handler = new MockHttpMessageHandler(respond);
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.local/api/categories") };
        var svc = new ApiGummiCategoryService(client, NullLogger<ApiGummiCategoryService>.Instance);
        return (svc, handler, client);
    }

    [Fact]
    public async Task GetCategoryListAsync_Success_ReturnsDeserializedList()
    {
        // Arrange
        var json = """[{"id":1,"name":"Sweet","normalizedName":"sweet"},{"id":2,"name":"Sour","normalizedName":"sour"}]""";
        var (svc, _, client) = Setup((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            }));

        // Act
        var result = await svc.GetCategoryListAsync();

        // Assert
        result.Successfull.Should().BeTrue();
        result.Data.Should().HaveCount(2);
        result.Data![0].Name.Should().Be("Sweet");
        result.Data[1].NormalizedName.Should().Be("sour");

        client.Dispose();
    }

    [Fact]
    public async Task GetCategoryListAsync_EmptyArray_ReturnsEmptyList()
    {
        var (svc, _, client) = Setup((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            }));

        var result = await svc.GetCategoryListAsync();

        result.Successfull.Should().BeTrue();
        result.Data.Should().BeEmpty();

        client.Dispose();
    }

    [Fact]
    public async Task GetCategoryListAsync_NullBody_ReturnsEmptyList()
    {
        var (svc, _, client) = Setup((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("null", Encoding.UTF8, "application/json")
            }));

        var result = await svc.GetCategoryListAsync();

        result.Successfull.Should().BeTrue();
        result.Data.Should().BeEmpty();

        client.Dispose();
    }

    [Fact]
    public async Task GetCategoryListAsync_ServerError_ReturnsErrorResponse()
    {
        var (svc, _, client) = Setup((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var result = await svc.GetCategoryListAsync();

        result.Successfull.Should().BeFalse();
        result.ErrorMessage.Should().Contain("InternalServerError");

        client.Dispose();
    }

    [Fact]
    public async Task GetCategoryListAsync_InvalidJson_ReturnsErrorResponse()
    {
        var (svc, _, client) = Setup((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{not-json", Encoding.UTF8, "application/json")
            }));

        var result = await svc.GetCategoryListAsync();

        result.Successfull.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Ошибка");

        client.Dispose();
    }

    [Fact]
    public async Task GetCategoryListAsync_UsesBaseAddress()
    {
        var (svc, handler, client) = Setup((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            }));

        await svc.GetCategoryListAsync();

        handler.Requests.Should().HaveCount(1);
        handler.Requests[0].RequestUri!.AbsoluteUri.Should().Be("https://api.local/api/categories");

        client.Dispose();
    }
}