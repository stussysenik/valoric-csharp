using Microsoft.JSInterop;
using Valoric.Web.Models;

namespace Valoric.Web.Services;

/// <summary>
/// Persists Valoric shader projects to the browser's localStorage.
/// No server, no account — the user's shader library lives on their
/// device. This is what makes the "1000 projects" requirement real:
/// a user can build up a personal shader gallery without any backend.
/// </summary>
public interface IProjectService
{
    Task<IReadOnlyList<Project>> GetAllAsync();
    Task<Project?> GetByIdAsync(string id);
    Task SaveAsync(Project project);
    Task DeleteAsync(string id);
}

public sealed class LocalStorageProjectService : IProjectService
{
    private const string StoreKey = "valoric.projects";
    private readonly IJSRuntime _js;

    public LocalStorageProjectService(IJSRuntime js) => _js = js;

    public async Task<IReadOnlyList<Project>> GetAllAsync()
    {
        var json = await _js.InvokeAsync<string?>("localStorage.getItem", StoreKey);
        if (string.IsNullOrEmpty(json))
            return Array.Empty<Project>();
        return System.Text.Json.JsonSerializer.Deserialize<List<Project>>(json)
            ?? new List<Project>();
    }

    public async Task<Project?> GetByIdAsync(string id)
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(p => p.Id == id);
    }

    public async Task SaveAsync(Project project)
    {
        var all = (await GetAllAsync()).ToList();
        var idx = all.FindIndex(p => p.Id == project.Id);
        if (idx >= 0) all[idx] = project;
        else all.Add(project);
        var json = System.Text.Json.JsonSerializer.Serialize(all);
        await _js.InvokeVoidAsync("localStorage.setItem", StoreKey, json);
    }

    public async Task DeleteAsync(string id)
    {
        var all = (await GetAllAsync()).Where(p => p.Id != id).ToList();
        var json = System.Text.Json.JsonSerializer.Serialize(all);
        await _js.InvokeVoidAsync("localStorage.setItem", StoreKey, json);
    }
}
