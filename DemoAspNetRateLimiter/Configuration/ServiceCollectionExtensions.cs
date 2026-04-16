using DemoAspNetRateLimiter.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using System.Runtime.CompilerServices;
using System.Threading.RateLimiting;

namespace DemoAspNetRateLimiter.Configuration
{
    public static class IServiceCollectionExtensions
    {

        public static IServiceCollection ConfigureAuthentication(this IServiceCollection services)
        {
            services.AddAuthentication(BasicAuthenticationDefaults.Scheme)
                .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>(BasicAuthenticationDefaults.Scheme, null);

            return services;
        }

        public static IServiceCollection ConfigureOpenApi(this IServiceCollection services)
        {
            services.AddOpenApi(options =>
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Components ??= new OpenApiComponents();
                    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                    document.Components.SecuritySchemes.Add(BasicAuthenticationDefaults.Scheme, new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = BasicAuthenticationDefaults.Scheme,
                        Description = "Input your username and password."
                    });

                    document.Security = new List<OpenApiSecurityRequirement>
                    {
                        new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference(BasicAuthenticationDefaults.Scheme, document)] = []
                        }
                    };

                    return Task.CompletedTask;
                }));

            return services;
        }

        public static IServiceCollection ConfigureRateLimiter(this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                Func<string, SlidingWindowRateLimiterOptions> rateLimiterOptions = username =>
                {
                    var permitLimit = username.ToLower() switch
                    {
                        "admin" => 10,
                        "anonymous" => 2,
                        _ => 5
                    };
                    return new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromSeconds(10),
                        SegmentsPerWindow = 5,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    };
                };

                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    var username = httpContext.User.Identity?.Name ?? "Anonymous";
                    return RateLimitPartition.GetSlidingWindowLimiter(username, rateLimiterOptions);
                });

                options.OnRejected = (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.Headers.RetryAfter = TimeSpan.FromSeconds(10).ToString("c");
                    return ValueTask.CompletedTask;
                };
            });

            return services;
        }
  
    }
}
