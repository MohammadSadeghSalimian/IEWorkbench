using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Services;
using IEWorkbench.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace IEWorkbench.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIEWorkbenchInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IEWorkbench.Core.Interfaces.IProcessRunner, IEWorkbench.Infrastructure.Services.ProcessRunner>();
        services.AddSingleton<IEWorkbench.Core.Interfaces.IClipboardService, IEWorkbench.Infrastructure.Services.WpfClipboardService>();
        services.AddSingleton<IEWorkbench.Core.Interfaces.IFileDialogService, IEWorkbench.Infrastructure.Services.WpfFileDialogService>();
        services.AddSingleton<IEWorkbench.Core.Interfaces.ICommandHistoryStore, IEWorkbench.Infrastructure.Services.InMemoryCommandHistoryStore>();
        services.AddSingleton<IEWorkbench.Core.Interfaces.IUserSettingsDefaultsProvider, IEWorkbench.Infrastructure.Services.UserSettingsDefaultsProvider>();
        services.AddSingleton<IEWorkbench.Core.Interfaces.IUserSettingsService, IEWorkbench.Infrastructure.Services.UserSettingsService>();
        services.AddSingleton<IEWorkbench.Core.Services.CommandTemplateService>();
        services.AddSingleton<IEWorkbench.Core.Services.ToolCommandRequestFactory>();
        services.AddSingleton<IEWorkbench.Core.Services.GitWorkflowService>();

        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.ApplyPreviewRequest, IEWorkbench.Core.Models.ToolCommandResult>, IEWorkbench.Infrastructure.Handlers.ApplyPreviewRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.RunGitWorkflowRequest, IEWorkbench.Core.Models.GitWorkflowResult>, IEWorkbench.Infrastructure.Handlers.RunGitWorkflowRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.CheckToolVersionRequest, IEWorkbench.Core.Models.ToolVersionInfo>, IEWorkbench.Infrastructure.Handlers.CheckToolVersionRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.ClearPreviewCacheRequest, IEWorkbench.Core.Models.ToolCommandResult>, IEWorkbench.Infrastructure.Handlers.ClearPreviewCacheRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.LoadPreviewCacheRequest, System.Collections.Generic.IReadOnlyList<IEWorkbench.Core.Models.PreviewCacheEntry>>, IEWorkbench.Infrastructure.Handlers.LoadPreviewCacheRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.RunCodeEditorCommandRequest, IEWorkbench.Core.Models.ToolCommandResult>, IEWorkbench.Infrastructure.Handlers.RunCodeEditorCommandRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.RunDotNetBuildRequest, IEWorkbench.Core.Models.ToolCommandResult>, IEWorkbench.Infrastructure.Handlers.RunDotNetBuildRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.RunInspectorCommandRequest, IEWorkbench.Core.Models.ToolCommandResult>, IEWorkbench.Infrastructure.Handlers.RunInspectorCommandRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.RunToolCommandRequest, IEWorkbench.Core.Models.ToolCommandResult>, IEWorkbench.Infrastructure.Handlers.RunToolCommandRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.CopyTextRequest>, IEWorkbench.Infrastructure.Handlers.CopyTextRequestHandler>();
        services.AddTransient<Mediator.IRequestHandler<IEWorkbench.Core.Requests.ReadClipboardTextRequest, string>, IEWorkbench.Infrastructure.Handlers.ReadClipboardTextRequestHandler>();

        return services;
    }
}
