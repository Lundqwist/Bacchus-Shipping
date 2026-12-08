using Microsoft.EntityFrameworkCore;

namespace BacchusShipping
{
    /// <summary>
    /// The same database as <see cref="ApplicationDbContext"/>, but for SQL Server (Azure SQL on the Azure demo).
    /// </summary>
    /// <remarks>
    /// MySQL and SQL Server need different migrations (different column types and SQL), and EF Core keeps one set
    /// of migrations per context class. So this empty subclass exists only to own the SQL Server migrations in
    /// Migrations/SqlServer. The rest of the app keeps asking for ApplicationDbContext and gets this class when
    /// Database:Provider is "SqlServer" (see Startup.ConfigureServices).
    /// </remarks>
    public class SqlServerDbContext : ApplicationDbContext
    {
        public SqlServerDbContext(DbContextOptions<SqlServerDbContext> options)
            : base(options)
        {
        }
    }
}
