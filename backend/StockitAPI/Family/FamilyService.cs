using Microsoft.EntityFrameworkCore;
using StockitAPI.Data;

namespace StockitAPI.Family;

public record FamilyResponse(Guid FamilyId, string? Name, DateTime CreatedAt, DateTime UpdatedAt);

public class FamilyService(AppDbContext db)
{
    public async Task<Family?> CreateAsync(string name, Guid userId, CancellationToken cancellationToken)
    {
        var activeUserExists = await db.Users.AnyAsync(
            user => user.UserId == userId && user.IsActive, cancellationToken);

        if (!activeUserExists)
        {
            return null;
        }

        var family = new Family(name.Trim(), userId);
        db.Families.Add(family);
        await db.SaveChangesAsync(cancellationToken);
        return family;
    }

    public Task<List<FamilyResponse>> GetAllAsync(Guid userId, CancellationToken cancellationToken)
    {
        var families = AccessibleFamilies(userId)
            .OrderBy(family => family.Name)
            .ThenBy(family => family.FamilyId);
        return SelectResponse(families).ToListAsync(cancellationToken);
    }

    public Task<FamilyResponse?> GetByIdAsync(Guid familyId, Guid userId, CancellationToken cancellationToken)
    {
        var families = AccessibleFamilies(userId).Where(family => family.FamilyId == familyId);
        return SelectResponse(families).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Guid familyId, Guid userId, string name, CancellationToken cancellationToken)
    {
        var family = await FindOwnedFamilyAsync(familyId, userId, cancellationToken);
        if (family is null)
        {
            return false;
        }

        family.Rename(name.Trim());
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid familyId, Guid userId, CancellationToken cancellationToken)
    {
        var family = await FindOwnedFamilyAsync(familyId, userId, cancellationToken);
        if (family is null)
        {
            return false;
        }

        family.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task<Family?> FindOwnedFamilyAsync(Guid familyId, Guid userId, CancellationToken cancellationToken)
    {
        return AccessibleFamilies(userId, MemberRole.Owner)
            .SingleOrDefaultAsync(family => family.FamilyId == familyId, cancellationToken);
    }

    private IQueryable<Family> AccessibleFamilies(Guid userId, MemberRole? requiredRole = null)
    {
        return db.Families.Where(family => family.IsActive
            && db.Users.Any(user => user.UserId == userId && user.IsActive)
            && family.Members.Any(member => member.UserId == userId
                && (requiredRole == null || member.Role == requiredRole)));
    }

    private static IQueryable<FamilyResponse> SelectResponse(IQueryable<Family> families)
    {
        return families.Select(family => new FamilyResponse(
            family.FamilyId, family.Name, family.CreatedAt, family.UpdatedAt));
    }
}
