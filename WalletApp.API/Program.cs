using Microsoft.EntityFrameworkCore;
using WalletApp.API.Middleware;
using WalletApp.Domain.Interfaces;
using WalletApp.Domain.Strategies;
using WalletApp.Gateway;
using WalletApp.Gateway.Interfaces;
using WalletApp.Infrastructure.Caching;
using WalletApp.Infrastructure.Data;
using WalletApp.Infrastructure.Data.Repositories;
using WalletApp.Infrastructure.Jobs;
using WalletApp.Infrastructure.Services;
using Polly;
using Quartz;

namespace WalletApp.API;

// Main program class for configuring and running the WalletApp API application.
// This class sets up services, middleware, and the application pipeline.
// It configures database access, HTTP clients, caching, background jobs, controllers, Swagger, CORS, and health checks.

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var configuration = builder.Configuration;

        // Configure services
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);

                    sqlOptions.CommandTimeout(30);
                });

            if (builder.Environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Configure HttpClient for EcbGateway with Polly retry policy
        builder.Services.AddHttpClient<IEcbGateway, EcbGateway>((serviceProvider, client) =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "WalletApp/1.0");
        })
        .AddTransientHttpErrorPolicy(policy =>
            policy.WaitAndRetryAsync(3, retryAttempt =>
                TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))));

        // Register repositories and services
        builder.Services.AddCachedCurrencyRateRepository();
        builder.Services.AddScoped<IWalletRepository, WalletRepository>();
        builder.Services.AddSingleton<BalanceAdjustmentStrategyFactory>();
        
        builder.Services.AddScoped<IWalletService, WalletService>();

        builder.Services.AddMemoryCache(options =>
        {
            options.SizeLimit = 1024;
            options.CompactionPercentage = 0.25;
        });

        // Configure Quartz for background job scheduling
        builder.Services.AddQuartz(q =>
        {
            q.UseMicrosoftDependencyInjectionJobFactory();
            CurrencyRateUpdateJobConfiguration.ConfigureQuartz(q);
        });

        builder.Services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
        });

        // Configure controllers with JSON options
        builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy =
                    System.Text.Json.JsonNamingPolicy.CamelCase;

                options.JsonSerializerOptions.DefaultIgnoreCondition =
                    System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;

                options.JsonSerializerOptions.WriteIndented = builder.Environment.IsDevelopment();
            });

        // Configure Swagger for API documentation
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "WalletApp Wallet API",
                Version = "v1",
                Description = "API for managing wallets with multi-currency support and automated exchange rate updates"
            });

            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        // Configure rate limiting
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        // Configure health checks
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("database");

        // Build the application
        var app = builder.Build();

        // Apply database migrations or ensure database creation
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            if (app.Environment.IsDevelopment())
            {
                dbContext.Database.Migrate();
            }
            else
            {
                dbContext.Database.EnsureCreated();
            }
        }

        // Configure middleware and request pipeline
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "WalletApp API V1");
                options.RoutePrefix = string.Empty;
            });
        }
        else
        {
            app.UseExceptionHandler("/error");
            app.UseHsts();
        }

        // Configure custom error handling middleware
        app.UseHttpsRedirection();
        app.UseRateLimiting();
        app.UseCors();
        app.MapControllers();
        app.MapHealthChecks("/health");

        // Log application start information
        app.Logger.LogInformation("WalletApp API starting...");
        app.Logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);
        app.Logger.LogInformation("Quartz scheduler will run currency updates every minute");

        app.Run();
    }
}
