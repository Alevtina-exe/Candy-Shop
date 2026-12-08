namespace WEB_453502_OGIENKO.UI.Models;

public static class OrderStatusNames
{
    public static string Russian(string? status) => status switch
    {
        "PLACED" => "Оформлен",
        "CONFIRMED" => "Подтверждён",
        "IN_DELIVERY" => "В доставке",
        "COMPLETED" => "Выполнен",
        "CANCELLED" => "Отменён",
        _ => status ?? "Неизвестен"
    };
}
