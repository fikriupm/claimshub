using System.Text.Json.Serialization;
using ClaimsHub.Api.Claims;
using ClaimsHub.Api.Data;
using ClaimsHub.Api.Notifications;
using ClaimsHub.Api.Policies;
using ClaimsHub.Api.Reports;
using ClaimsHub.Api.Users;
using Confluent.Kafka;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<UserIdOpenApiTransformer>());
builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Claims")));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ClaimRuleExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddValidation();
// Bad JSON returns 400 in every environment. Development default is to throw, which would give 500.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSingleton(_ => new ProducerBuilder<string, string>(new ProducerConfig
{
    BootstrapServers = builder.Configuration["Kafka:BootstrapServers"],
    // Report a failed send after 10 s, not the 5-minute default, so an outage shows in the log quickly.
    MessageTimeoutMs = 10_000,
}).Build());
builder.Services.AddSingleton<ClaimEventPublisher>();
builder.Services.AddHostedService<NotificationConsumer>();

builder.Services.AddAuthentication(UserIdAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, UserIdAuthenticationHandler>(UserIdAuthenticationHandler.SchemeName, null);
// Deny by default: an endpoint without its own rule still needs a known user.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "ClaimsHub API"));

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    // Sample claims only on a new database, so a restart adds no copies.
    if (db.Database.EnsureCreated())
        SampleClaims.Add(db, DateTime.UtcNow);
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapClaimEndpoints();
app.MapNotificationEndpoints();
app.MapReportEndpoints();
app.MapPolicyEndpoints();

app.Run();
