using Microsoft.EntityFrameworkCore;
using StockitAPI.Data;

namespace StockitAPI.Family;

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
}
