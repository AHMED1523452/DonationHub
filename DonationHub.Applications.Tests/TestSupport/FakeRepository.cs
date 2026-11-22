using System.Linq.Expressions;
using System.Reflection;
using DonationHub.Application.Interfaces;
using Microsoft.EntityFrameworkCore.Query;

namespace DonationHub.Applications.Tests.TestSupport;

//. an in-memory stand-in for GenericRepository<T>: the handlers keep their real code,
//. only the data access is replaced
//. Craeting a Fake Repository for the Generic Repository that running their queries as expressions in the database 
//. Avoiding Creating a moqes or setting up for each calling the specific type of repository in each test type
public sealed class FakeRepository<TEntity> : IGenericRepository<TEntity> where TEntity : class
{
    public List<TEntity> Items { get; } = new();

    public int AddCount { get; private set; }

    public int EditCount { get; private set; }

    public FakeRepository<TEntity> Seed(params TEntity[] items)
    {
        Items.AddRange(items);
        return this;
    }

    public Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IEnumerable<TEntity>>(Items.ToList());

    public Task<TEntity?> GetByIdAsyncWithoutTracking(Expression<Func<TEntity, bool>> predicate,
                                                      CancellationToken cancellationToken = default)
        => Task.FromResult(Items.AsQueryable().Where(predicate).FirstOrDefault());

    public Task<TResult?> GetByIdAsyncWithTracking<TResult>(Expression<Func<TEntity, bool>> predicate,
                                                            Expression<Func<TEntity, TResult>> selector,
                                                            CancellationToken cancellationToken = default,
                                                            params Expression<Func<TEntity, object?>>[]? includes)
        => Task.FromResult(Items.AsQueryable().Where(predicate).Select(selector).FirstOrDefault());

    public Task<TEntity?> GetTrackedAsync(Expression<Func<TEntity, bool>> predicate,
                                          bool ignoreQueryFilters = false,
                                          CancellationToken cancellationToken = default,
                                          params Expression<Func<TEntity, object?>>[]? includes)
        => Task.FromResult(Items.AsQueryable().Where(predicate).FirstOrDefault());

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate,
                               CancellationToken cancellationToken = default)
        => Task.FromResult(Items.AsQueryable().Any(predicate)); 

    public Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate,
                                CancellationToken cancellationToken = default)
        => Task.FromResult(Items.AsQueryable().Count(predicate));

    public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        Items.Add(entity);
        AddCount++;
        return Task.CompletedTask;
    }

    public Task EditAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        EditCount++;
        return Task.CompletedTask;
    }

    public Task<int> ExecuteEditAsync(Expression<Func<TEntity, bool>> predicate,
                                      Action<UpdateSettersBuilder<TEntity>> setters,
                                      CancellationToken cancellationToken = default)
        => throw new NotSupportedException("The handlers under test do not use ExecuteEditAsync.");

    public Task<(IEnumerable<TResult> Items, int TotalCount)> GetPagedAsync<TResult>(
        int page,
        int pageSize,
        Expression<Func<TEntity, bool>>? predicate = null,
        Expression<Func<TEntity, TResult>>? selector = null,
        string? orderBy = null,
        bool orderByDescending = false,
        string? searchTerm = null,
        CancellationToken cancellationToken = default,
        params Expression<Func<TEntity, object?>>[]? includes) where TResult : class
    {
        var query = Items.AsQueryable();

        if (predicate is not null)
            query = query.Where(predicate);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(SearchPredicate(searchTerm));

        var totalCount = query.Count();

        if (!string.IsNullOrWhiteSpace(orderBy))
            query = ApplyOrder(query, orderBy, orderByDescending);

        var pageItems = query.Skip((Math.Max(page, 1) - 1) * pageSize)
                             .Take(pageSize);

        IEnumerable<TResult> items = selector is null
            ? pageItems.Cast<TResult>()
            : pageItems.Select(selector);

        return Task.FromResult((items.ToList().AsEnumerable(), totalCount));
    }

    private static Expression<Func<TEntity, bool>> SearchPredicate(string searchTerm)
    {
        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        Expression? body = null;

        foreach (var property in StringProperties())
        {
            var access = Expression.Property(parameter, property);
            var notNull = Expression.NotEqual(access, Expression.Constant(null, typeof(string)));
            var contains = Expression.Call(access, nameof(string.Contains), Type.EmptyTypes,
                                           Expression.Constant(searchTerm));
            var match = Expression.AndAlso(notNull, contains);

            body = body is null ? match : Expression.OrElse(body, match);
        }

        return body is null
            ? _ => false
            : Expression.Lambda<Func<TEntity, bool>>(body, parameter);
    }

    private static IQueryable<TEntity> ApplyOrder(IQueryable<TEntity> query, string orderBy, bool descending)
    {
        var property = typeof(TEntity).GetProperty(orderBy, BindingFlags.Public |
                                                            BindingFlags.Instance |
                                                            BindingFlags.IgnoreCase)
                       ?? throw new InvalidOperationException(
                           $"'{orderBy}' is not a property of {typeof(TEntity).Name}.");

        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        var lambda = Expression.Lambda(Expression.Property(parameter, property), parameter);
        var methodName = descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy);

        var call = Expression.Call(typeof(Queryable),
                                   methodName,
                                   [typeof(TEntity), property.PropertyType],
                                   query.Expression,
                                   Expression.Quote(lambda));

        return query.Provider.CreateQuery<TEntity>(call);
    }

    private static IEnumerable<PropertyInfo> StringProperties()
        => typeof(TEntity).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                          .Where(property => property.PropertyType == typeof(string));
}
