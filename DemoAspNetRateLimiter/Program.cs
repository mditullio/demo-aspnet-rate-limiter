using DemoAspNetRateLimiter.Authentication;
using DemoAspNetRateLimiter.Configuration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.ConfigureAuthentication();
builder.Services.ConfigureOpenApi();
builder.Services.ConfigureRateLimiter();

var app = builder.Build();

app.UseAuthentication();

app.MapOpenApi().DisableRateLimiting();

app.MapScalarApiReference(options => options
    .AddPreferredSecuritySchemes(BasicAuthenticationDefaults.Scheme)
    .AddHttpAuthentication(BasicAuthenticationDefaults.Scheme, auth => auth.WithUsername("admin").WithPassword("password")))
    .DisableRateLimiting();

app.UseRateLimiter();
app.MapControllers();

app.Run();
