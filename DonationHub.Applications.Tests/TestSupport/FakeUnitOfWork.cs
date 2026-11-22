using DonationHub.Application.Interfaces;

namespace DonationHub.Applications.Tests.TestSupport;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, object> repositories = new();

    public int SaveCount { get; private set; }

    public int DisposeCount { get; private set; }

    //. set this to simulate the database rejecting the save (for example a row version race)
    public Exception? SaveException { get; set; }

    public FakeRepository<TEntity> Repository<TEntity>() where TEntity : class
    {
        if (!repositories.TryGetValue(typeof(TEntity), out var repository))
        {
            repository = new FakeRepository<TEntity>();
            repositories.Add(typeof(TEntity), repository);
        }

        return (FakeRepository<TEntity>)repository;
    }

    IGenericRepository<TEntity> IUnitOfWork.Repository<TEntity>() => Repository<TEntity>();

    public Task<int> SavechangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;

        return SaveException is not null
            ? Task.FromException<int>(SaveException)
            : Task.FromResult(1);
    }

    public void Dispose() => DisposeCount++;
}
