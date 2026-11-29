using ClaimsHub.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Claims")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "ClaimsHub API"));

    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ClaimsDbContext>().Database.EnsureCreated();
}

app.UseHttpsRedirection();

app.Run();
