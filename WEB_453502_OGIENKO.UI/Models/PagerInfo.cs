namespace WEB_453502_OGIENKO.UI.Models;

public class PagerInfo
{
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }

    public bool HasPrevious => CurrentPage > 1;
    public bool HasNext => CurrentPage < TotalPages;
}