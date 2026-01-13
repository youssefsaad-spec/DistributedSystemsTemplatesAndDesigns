using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DistributedSystemsTemplatesAndDesigns.Migrations
{
    /// <inheritdoc />
    public partial class makecolumnslowecase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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
                name: "Type",
                table: "outbox_messages",
                newName: "type");

            migrationBuilder.RenameColumn(
                name: "ProcessedOnUtc",
                table: "outbox_messages",
                newName: "processedonutc");

            migrationBuilder.RenameColumn(
                name: "OccurredOnUtc",
                table: "outbox_messages",
                newName: "occurredonutc");

            migrationBuilder.RenameColumn(
                name: "Error",
                table: "outbox_messages",
                newName: "error");

            migrationBuilder.RenameColumn(
                name: "Content",
                table: "outbox_messages",
                newName: "content");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "outbox_messages",
                newName: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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
                name: "type",
                table: "outbox_messages",
                newName: "Type");

            migrationBuilder.RenameColumn(
                name: "processedonutc",
                table: "outbox_messages",
                newName: "ProcessedOnUtc");

            migrationBuilder.RenameColumn(
                name: "occurredonutc",
                table: "outbox_messages",
                newName: "OccurredOnUtc");

            migrationBuilder.RenameColumn(
                name: "error",
                table: "outbox_messages",
                newName: "Error");

            migrationBuilder.RenameColumn(
                name: "content",
                table: "outbox_messages",
                newName: "Content");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "outbox_messages",
                newName: "Id");
        }
    }
}
