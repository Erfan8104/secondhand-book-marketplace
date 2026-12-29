using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookMarketplace.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAtUtc",
                table: "books",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PublicationYear",
                table: "books",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Publisher",
                table: "books",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "book_images",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_book_images", x => x.Id);
                    table.ForeignKey(
                        name: "FK_book_images_books_BookId",
                        column: x => x.BookId,
                        principalTable: "books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_books_CreatedAtUtc",
                table: "books",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_books_Price",
                table: "books",
                column: "Price");

            migrationBuilder.CreateIndex(
                name: "IX_book_images_BookId_SortOrder",
                table: "book_images",
                columns: new[] { "BookId", "SortOrder" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "book_images");

            migrationBuilder.DropIndex(
                name: "IX_books_CreatedAtUtc",
                table: "books");

            migrationBuilder.DropIndex(
                name: "IX_books_Price",
                table: "books");

            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                table: "books");

            migrationBuilder.DropColumn(
                name: "PublicationYear",
                table: "books");

            migrationBuilder.DropColumn(
                name: "Publisher",
                table: "books");
        }
    }
}
