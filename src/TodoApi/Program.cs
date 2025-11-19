using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using TodoApi.Extensions;
using TodoApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Read configuration from appsettings.json and user secrets
var connectionString = builder.Configuration.GetConnectionString("TodoDatabase") 
    ?? throw new InvalidOperationException("Connection string 'TodoDatabase' not found.");
var useInMemoryDatabase = builder.Configuration.GetValue<bool>("DatabaseOptions:UseInMemoryDatabase");

builder.Services.AddControllers();
builder.Services.AddTodoDbContext(connectionString, useInMemoryDatabase);

// Configure rate limiting
builder.Services.AddRateLimiter(options =>
{
    var permitLimit = builder.Configuration.GetValue<int>("RateLimiting:PermitLimit");
    var window = builder.Configuration.GetValue<int>("RateLimiting:Window");
    var queueLimit = builder.Configuration.GetValue<int>("RateLimiting:QueueLimit");

    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = permitLimit;
        opt.Window = TimeSpan.FromSeconds(window);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = queueLimit;
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// Configure response compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
});

// Configure CORS
var corsOrigins = builder.Configuration.GetSection("CorsSettings:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        if (corsOrigins.Contains("*"))
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins(corsOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Todo API",
        Version = "v1",
        Description = "A simple ASP.NET Core Web API for managing todo items",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "API Support",
            Email = "support@todoapi.com"
        }
    });

    // Include XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
});

// Add health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<TodoApi.Data.TodoContext>("database");

var app = builder.Build();

// Register global exception handler first in the pipeline
app.UseGlobalExceptionHandler();

// Enable response compression
app.UseResponseCompression();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Enable rate limiting
app.UseRateLimiter();

app.UseCors("DefaultCorsPolicy");

app.UseAuthorization();

app.MapControllers();

// Map health check endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");

app.Run();