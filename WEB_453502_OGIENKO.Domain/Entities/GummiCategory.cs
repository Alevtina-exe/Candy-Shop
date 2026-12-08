namespace WEB_453502_OGIENKO.Domain.Entities
{
    public class GummiCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NormalizedName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
        [System.Text.Json.Serialization.JsonIgnore]
        public ICollection<GummiCandy> Candies { get; set; } = new List<GummiCandy>();
    }
}
