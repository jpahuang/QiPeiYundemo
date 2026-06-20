using Microsoft.EntityFrameworkCore;
using PartsMgmt.Models;

namespace PartsMgmt.Data;

public class PartsContext : DbContext
{
    public PartsContext(DbContextOptions<PartsContext> options) : base(options) { }

    public DbSet<Part> Parts => Set<Part>();
}
