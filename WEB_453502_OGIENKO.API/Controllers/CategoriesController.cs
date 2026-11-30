using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.Domain.Entities;

namespace WEB_453502_OGIENKO.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CategoriesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<GummiCategory>>> GetCategories()
        {
            return await _context.Categories.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<GummiCategory>> GetGummiCategory(int id)
        {
            var gummiCategory = await _context.Categories.FindAsync(id);

            if (gummiCategory == null)
            {
                return NotFound();
            }

            return gummiCategory;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutGummiCategory(int id, GummiCategory gummiCategory)
        {
            if (id != gummiCategory.Id)
            {
                return BadRequest();
            }

            _context.Entry(gummiCategory).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!GummiCategoryExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        [HttpPost]
        public async Task<ActionResult<GummiCategory>> PostGummiCategory(GummiCategory gummiCategory)
        {
            _context.Categories.Add(gummiCategory);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetGummiCategory", new { id = gummiCategory.Id }, gummiCategory);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteGummiCategory(int id)
        {
            var gummiCategory = await _context.Categories.FindAsync(id);
            if (gummiCategory == null)
            {
                return NotFound();
            }

            _context.Categories.Remove(gummiCategory);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool GummiCategoryExists(int id)
        {
            return _context.Categories.Any(e => e.Id == id);
        }
    }
}
