using System.Collections.Concurrent;
using Pr1.MinWebService.Domain;

namespace Pr1.MinWebService.Services;

/// <summary>
/// Простое хранилище в памяти процесса.
/// </summary>
public sealed class InMemoryItemRepository : IItemRepository
{
    private readonly ConcurrentDictionary<Guid, Item> _items = new();

    public InMemoryItemRepository()
    {
        Create("Проектор Epson EB-X49", 62000m);
        Create("3D-принтер Creality Ender", 35000m);
    }

    public IReadOnlyCollection<Item> GetAll()
        => _items.Values
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public Item? GetById(Guid id)
        => _items.TryGetValue(id, out var item) ? item : null;

    public Item Create(string name, decimal price)
    {
        while (true)
        {
            var id = Guid.NewGuid();
            var item = new Item(id, name, price);

            if (_items.TryAdd(id, item))
                return item;
        }
    }
}
