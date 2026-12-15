using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ASPCoreFirstApp.Migrations.Catalog
{
    /// <inheritdoc />
    public partial class AddRowVersionToMovie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Movies",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Movies");
        }
    }
}
