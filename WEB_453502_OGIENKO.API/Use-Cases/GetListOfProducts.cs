using MediatR;
using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.API.Use_Cases
{
    public sealed record GetListOfProducts(
        string? CategoryNormalizedName,
        int PageNo = 1,
        int PageSize = 3) : IRequest<ResponseData<ListModel<GummiCandy>>>;

    public class GetListOfProductsHandler : IRequestHandler<GetListOfProducts, ResponseData<ListModel<GummiCandy>>>
    {
        private readonly AppDbContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly int _maxPageSize = 20;

        public GetListOfProductsHandler(AppDbContext db, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<ResponseData<ListModel<GummiCandy>>> Handle(
            GetListOfProducts request,
            CancellationToken cancellationToken)
        {
            int pageSize = Math.Min(request.PageSize, _maxPageSize);

            var query = _db.Candies.AsNoTracking().AsQueryable();

            if (!string.IsNullOrEmpty(request.CategoryNormalizedName))
            {
                query = from candy in query
                        join category in _db.Categories.AsNoTracking()
                            on candy.CategoryId equals category.Id
                        where category.NormalizedName.ToLower() == request.CategoryNormalizedName.ToLower()
                        select candy;
            }

            int totalCount = await query.CountAsync(cancellationToken);
            if (totalCount == 0)
            {
                return ResponseData<ListModel<GummiCandy>>.Success(new ListModel<GummiCandy>
                {
                    Items = new List<GummiCandy>(),
                    CurrentPage = 1,
                    TotalPages = 1
                });
            }

            int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (request.PageNo > totalPages)
            {
                return ResponseData<ListModel<GummiCandy>>.Error("Страница превышает общее количество страниц");
            }
            int currentPage = Math.Max(request.PageNo, 1);

            var items = await query
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                var host = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
                foreach (var item in items)
                {
                    if (string.IsNullOrEmpty(item.Image))
                    {
                        item.Image = $"{host}/Images/noimage.jpg";
                    }
                    else if (!item.Image.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        var fileName = Path.GetFileName(item.Image);
                        item.Image = $"{host}/Images/{fileName}";
                    }
                }
            }

            var listModel = new ListModel<GummiCandy>
            {
                Items = items,
                CurrentPage = currentPage,
                TotalPages = totalPages
            };

            return ResponseData<ListModel<GummiCandy>>.Success(listModel);
        }
    }
}