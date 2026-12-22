using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using StockitAPI.Family;

namespace StockitAPI.Controllers;

public record FamilyNameRequest([Required] string Name);
public record CreateFamilyResponse(Guid FamilyId, string Name, Guid OwnerUserId, DateTime CreatedAt);

[ApiController]
[Route("api/families")]
public class FamilyController(FamilyService families, IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateFamilyResponse>> Create(
        FamilyNameRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var family = await families.CreateAsync(request.Name, userId, cancellationToken);
        if (family is null)
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden,
                detail: "O cadastro exige um usuário ativo.");
        }

        return CreatedAtAction(nameof(GetById), new { familyId = family.FamilyId },
            new CreateFamilyResponse(family.FamilyId, family.Name!, userId, family.CreatedAt));
    }

    [HttpGet]
    public async Task<ActionResult<List<FamilyResponse>>> GetAll(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await families.GetAllAsync(userId, cancellationToken));
    }

    [HttpGet("{familyId:guid}")]
    public async Task<ActionResult<FamilyResponse>> GetById(Guid familyId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var family = await families.GetByIdAsync(familyId, userId, cancellationToken);
        return family is null ? NotFound() : Ok(family);
    }

    [HttpPut("{familyId:guid}")]
    public async Task<IActionResult> Update(Guid familyId, FamilyNameRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var updated = await families.UpdateAsync(familyId, userId, request.Name, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpDelete("{familyId:guid}")]
    public async Task<IActionResult> Delete(Guid familyId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var deleted = await families.DeleteAsync(familyId, userId, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    private bool TryGetUserId(out Guid userId)
    {
        var identity = User.Identities.FirstOrDefault(identity => identity.IsAuthenticated);
        var identifier = identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? identity?.FindFirst("sub")?.Value;

        if (identity is null && environment.IsDevelopment())
        {
            identifier = Request.Headers["X-User-Id"].ToString();
        }

        return Guid.TryParse(identifier, out userId) && userId != Guid.Empty;
    }
}
