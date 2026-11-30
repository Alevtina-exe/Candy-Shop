using System.Text.Json;
using System.Text.Json.Serialization;

namespace WEB_453502_OGIENKO.UI.Extensions
{
    public static class SessionExtensions
    {
        private static readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReferenceHandler = ReferenceHandler.IgnoreCycles
        };

        public static void Set<T>(this ISession session, string key, T value)
        {
            session.SetString(key, JsonSerializer.Serialize(value, _options));
        }

        public static T? Get<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            if (string.IsNullOrEmpty(value)) return default;

            try
            {
                return JsonSerializer.Deserialize<T>(value, _options);
            }
            catch
            {
                return default;
            }
        }
    }
}