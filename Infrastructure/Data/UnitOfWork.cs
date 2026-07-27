namespace BackBase.Infrastructure.Data;

using BackBase.Domain.Interfaces;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _dbContext;

    public UnitOfWork(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        DbUpdateExceptionTranslator.SaveChangesAsync(_dbContext, cancellationToken);
}
