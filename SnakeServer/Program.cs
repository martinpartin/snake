using SnakeServer;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddSingleton<GameManager>();
builder.Services.AddHostedService<GameLoopHostedService>();

// Allow all origins for competition simplicity (tighten later)
builder.Services.AddCors(opts => {
    opts.AddPolicy("all", p => p.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
});

var app = builder.Build();
app.UseCors("all");
app.MapGet("/health", () => "ok");
app.MapHub<SnakeHub>("/snakehub");
app.Run();
