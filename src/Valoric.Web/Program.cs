using Valoric.Web.Components;
using Valoric.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Server (SSR) for the SEO landing page + WebAssembly for the interactive
// workspace where the compiler runs in-browser. Both render modes behind one
// host is exactly the hybrid the stack requires.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

// Browser-side project persistence — no server, no account. The user's
// shader library lives in localStorage on their device.
builder.Services.AddScoped<IProjectService, LocalStorageProjectService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode();

app.Run();
