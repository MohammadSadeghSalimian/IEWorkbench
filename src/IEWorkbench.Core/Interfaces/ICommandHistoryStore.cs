using System.Collections.ObjectModel;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Interfaces;

public interface ICommandHistoryStore
{
    ReadOnlyObservableCollection<CommandHistoryEntry> Entries { get; }

    void Add(CommandHistoryEntry entry);
}
