using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Interfaces;

public interface IUserSettingsDefaultsProvider
{
    UserSettings CreateDefaults();
}
