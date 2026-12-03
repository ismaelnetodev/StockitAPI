using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using StockitAPI.Family;

namespace StockitAPI.Controllers;

public record CreateFamilyRequest([Required] string Name);
public record CreateFamilyResponse(Guid FamilyId, string Name, Guid OwnerUserId, DateTime CreatedAt);

[ApiController]
[Route("api/families")]
public class FamilyController(FamilyService families, IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateFamilyResponse>> Create(
        CreateFamilyRequest request, CancellationToken cancellationToken)
    {
        var identity = User.Identities.FirstOrDefault(identity => identity.IsAuthenticated);
        var identifier = identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? identity?.FindFirst("sub")?.Value;

        if (identity is null && environment.IsDevelopment())
        {
            identifier = Request.Headers["X-User-Id"].ToString();
        }

        if (!Guid.TryParse(identifier, out var userId) || userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var family = await families.CreateAsync(request.Name, userId, cancellationToken);
        if (family is null)
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden,
                detail: "O cadastro exige um usuário ativo.");
        }

        return StatusCode(StatusCodes.Status201Created,
            new CreateFamilyResponse(family.FamilyId, family.Name!, userId, family.CreatedAt));
    }
}
