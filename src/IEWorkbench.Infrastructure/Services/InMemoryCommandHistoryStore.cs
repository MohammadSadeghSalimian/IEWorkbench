using System.Collections.ObjectModel;
using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Infrastructure.Services;

public sealed class InMemoryCommandHistoryStore : ICommandHistoryStore
{
    private readonly ObservableCollection<CommandHistoryEntry> _entries = [];

    public ReadOnlyObservableCollection<CommandHistoryEntry> Entries { get; }

    public InMemoryCommandHistoryStore()
    {
        Entries = new ReadOnlyObservableCollection<CommandHistoryEntry>(_entries);
    }

    public void Add(CommandHistoryEntry entry)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            _entries.Insert(0, entry);
            return;
        }

        dispatcher.Invoke(() => _entries.Insert(0, entry));
    }
}
