using System.ComponentModel.DataAnnotations;

namespace WEB_453502_OGIENKO.UI.Models;

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Укажите адрес доставки")]
    [StringLength(2000)]
    [Display(Name = "Адрес доставки")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите контактный телефон")]
    [StringLength(40)]
    [Display(Name = "Телефон")]
    public string ContactPhone { get; set; } = string.Empty;
}
