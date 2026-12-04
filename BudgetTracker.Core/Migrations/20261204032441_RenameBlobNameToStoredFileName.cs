using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BudgetTracker.Migrations
{
    /// <inheritdoc />
    public partial class RenameBlobNameToStoredFileName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FileName",
                table: "Imports",
                newName: "StoredFileName");

            migrationBuilder.RenameColumn(
                name: "BlobName",
                table: "Imports",
                newName: "OriginalFileName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StoredFileName",
                table: "Imports",
                newName: "FileName");

            migrationBuilder.RenameColumn(
                name: "OriginalFileName",
                table: "Imports",
                newName: "BlobName");
        }
    }
}
