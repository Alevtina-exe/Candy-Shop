using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace WEB_453502_OGIENKO.UI.TagHelpers;

[HtmlTargetElement("pager")]
public class PagerTagHelper : TagHelper
{
    private readonly LinkGenerator _linkGenerator;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PagerTagHelper(LinkGenerator linkGenerator, IHttpContextAccessor httpContextAccessor)
    {
        _linkGenerator = linkGenerator;
        _httpContextAccessor = httpContextAccessor;
    }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public string? Category { get; set; }
    public bool Admin { get; set; } = false;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ul";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "pagination justify-content-center");

        if (TotalPages <= 1) return;

        var httpContext = _httpContextAccessor.HttpContext!;

        output.Content.AppendHtml(BuildPageItem("«", CurrentPage - 1, isDisabled: CurrentPage <= 1));

        for (int i = 1; i <= TotalPages; i++)
            output.Content.AppendHtml(BuildPageItem(i.ToString(), i, isActive: i == CurrentPage));

        output.Content.AppendHtml(BuildPageItem("»", CurrentPage + 1, isDisabled: CurrentPage >= TotalPages));

        TagBuilder BuildPageItem(string text, int pageNo, bool isActive = false, bool isDisabled = false)
        {
            var li = new TagBuilder("li");
            li.AddCssClass("page-item");
            if (isActive) li.AddCssClass("active");
            if (isDisabled) li.AddCssClass("disabled");

            var a = new TagBuilder("a");
            a.AddCssClass("page-link");

            string? href;
            if (Admin)
            {
                href = _linkGenerator.GetPathByPage(
                    httpContext,
                    page: "/GummiCandyPages/Index",
                    values: new { area = "Admin", category = Category, pageNo });
            }
            else
            {
                object routeValues;
                if (pageNo == 1)
                {
                    routeValues = new { category = Category, pageNo = (int?)null };
                }
                else
                {
                    routeValues = new { category = Category, pageNo = pageNo };
                }

                href = _linkGenerator.GetPathByAction(
                    httpContext,
                    action: "Index",
                    controller: "GummiCandy",
                    values: routeValues);
            }

            a.MergeAttribute("href", href ?? "#");
            a.InnerHtml.Append(text);
            li.InnerHtml.AppendHtml(a);
            return li;
        }
    }
}