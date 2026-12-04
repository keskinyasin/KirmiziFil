using KirmiziFil.Web.Data;
using KirmiziFil.Web.Entities;

namespace KirmiziFil.Web.Repositories;

public class RepairRequestRepository : IRepairRequestRepository
{
    private readonly AppDbContext _context;

    public RepairRequestRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(RepairRequest request)
    {
        _context.RepairRequests.Add(request);
        await _context.SaveChangesAsync();
    }
}
