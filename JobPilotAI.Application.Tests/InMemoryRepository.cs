using System.Linq.Expressions;
using System.Reflection;
using JobPilotAI.Application.Interfaces;

namespace JobPilotAI.Application.Tests;

internal sealed class InMemoryRepository<T> : IRepository<T> where T : class
{
    private readonly List<T> _items = [];
    private int _nextId = 1;
    public InMemoryRepository(params T[] seed) { foreach (var item in seed) { SetId(item, _nextId++); _items.Add(item); } }
    public Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(item => GetId(item) == id));
    public Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<T>>(_items.ToArray());
    public Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<T>>(_items.AsQueryable().Where(predicate).ToArray());
    public Task AddAsync(T entity, CancellationToken cancellationToken = default) { if (GetId(entity) == 0) SetId(entity, _nextId++); _items.Add(entity); return Task.CompletedTask; }
    public void Update(T entity) { }
    public void Delete(T entity) => _items.Remove(entity);
    public Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(_items.AsQueryable().Any(predicate));
    public Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        var query = _items.AsQueryable(); if (predicate is not null) query = query.Where(predicate);
        var all = query.ToArray(); return Task.FromResult(((IEnumerable<T>)all.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray(), all.Length));
    }
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    private static int GetId(T item) => (int)(typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)?.GetValue(item) ?? 0);
    private static void SetId(T item, int id) => typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)?.SetValue(item, id);
}
