using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DistributedSystemsTemplatesAndDesigns.Migrations
{
    /// <inheritdoc />
    public partial class cahngepropsdataName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "price",
                table: "products",
                newName: "Price");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "products",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "products",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "products",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "processedonutc",
                table: "outbox_messages",
                newName: "processed_on_utc");

            migrationBuilder.RenameColumn(
                name: "occurredonutc",
                table: "outbox_messages",
                newName: "occurred_on_utc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Price",
                table: "products",
                newName: "price");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "products",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "products",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "products",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "processed_on_utc",
                table: "outbox_messages",
                newName: "processedonutc");

            migrationBuilder.RenameColumn(
                name: "occurred_on_utc",
                table: "outbox_messages",
                newName: "occurredonutc");
        }
    }
}
