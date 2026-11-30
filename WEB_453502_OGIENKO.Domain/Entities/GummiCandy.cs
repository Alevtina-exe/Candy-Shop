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

    [DisplayName("Цена")]
    public double Price { get; set; }

    [DisplayName("Категория")]
    public int CategoryId { get; set; }
}