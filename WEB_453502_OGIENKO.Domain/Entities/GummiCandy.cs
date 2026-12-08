using System.ComponentModel;

namespace WEB_453502_OGIENKO.Domain.Entities;

public class GummiCandy
{
    public int Id { get; set; }

    [DisplayName("Картинка")]
    public string? Image { get; set; }

    [DisplayName("Наименование")]
    public string Name { get; set; } = string.Empty;

    [DisplayName("Описание")]
    public string Description { get; set; } = string.Empty;

    [DisplayName("Цена, руб")]
    public decimal Price { get; set; }

    [DisplayName("Масса упаковки, г")]
    public decimal WeightGrams { get; set; } = 100m;

    [DisplayName("Категория")]
    public int CategoryId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public GummiCategory? Category { get; set; }
}
