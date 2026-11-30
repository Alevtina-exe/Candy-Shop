using Microsoft.Extensions.Options;

namespace WEB_453502_OGIENKO.Tests.Helpers;

public static class TestOptionsFactory
{
    public static IOptions<T> Create<T>(T value) where T : class
        => Options.Create(value);
}