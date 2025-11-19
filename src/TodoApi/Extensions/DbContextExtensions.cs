using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Extensions;

public static class DbContextExtensions
{
    /// <summary>
    /// Registers the TodoContext DbContext with the dependency injection container.
    /// Supports both in-memory database (for testing/development) and SQL Server (for production).
    /// </summary>
    /// <param name="services">The service collection to add the DbContext to.</param>
    /// <param name="connectionString">The database connection string (used only when not using in-memory database).</param>
    /// <param name="useInMemoryDatabase">If true, uses in-memory database; otherwise uses SQL Server.</param>
    /// <returns>The service collection for method chaining.</returns>
    public static IServiceCollection AddTodoDbContext(
        this IServiceCollection services, 
        string connectionString, 
        bool useInMemoryDatabase = false)
    {
        if (useInMemoryDatabase)
        {
            services.AddDbContext<TodoContext>(opt => 
                opt.UseInMemoryDatabase("TodoList"));
        }
        else
        {
            services.AddDbContext<TodoContext>(opt => 
                opt.UseSqlServer(connectionString));
        }
        
        return services;
    }
}