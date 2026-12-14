using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BacchusShipping.Migrations
{
    /// <inheritdoc />
    public partial class ReactivateExistingUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Users SET IsActive = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
