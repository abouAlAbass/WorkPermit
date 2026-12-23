using Microsoft.EntityFrameworkCore;

namespace WorkPermit.Infrastructure.Persistence;

public sealed class PostgreSqlApplicationDbContext(DbContextOptions<PostgreSqlApplicationDbContext> options)
    : ApplicationDbContext(options);
