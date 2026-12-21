using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Data;

namespace WebApp.Controllers;

[ApiController]
[Route("api/students-db")]
public class StudentsDbController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await context.Students.ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(Student student)
    {
        context.Students.Add(student);
        await context.SaveChangesAsync();
        return Ok(student);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await context.Students.FindAsync(id);
        if (student is null) return NotFound();

        context.Students.Remove(student);
        await context.SaveChangesAsync();
        return Ok();
    }
}