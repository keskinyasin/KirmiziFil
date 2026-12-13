using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KirmiziFil.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddEnglishContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TopicEn",
                table: "WorkshopSessions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AgeGroupEn",
                table: "Workshops",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionEn",
                table: "Workshops",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LocationEn",
                table: "Workshops",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrerequisitesEn",
                table: "Workshops",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PricingNoteEn",
                table: "Workshops",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SummaryEn",
                table: "Workshops",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleEn",
                table: "Workshops",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionEn",
                table: "MenuItems",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IngredientsEn",
                table: "MenuItems",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "MenuItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "MenuCategories",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NoteEn",
                table: "MenuCategories",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionEn",
                table: "Events",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LocationEn",
                table: "Events",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SummaryEn",
                table: "Events",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleEn",
                table: "Events",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentEn",
                table: "BlogPosts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SummaryEn",
                table: "BlogPosts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleEn",
                table: "BlogPosts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ContentEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "ContentEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "ContentEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "BlogPosts",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "ContentEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "DescriptionEn", "LocationEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 1,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 2,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 3,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 4,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 5,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 6,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 7,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 8,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "WorkshopSessions",
                keyColumn: "Id",
                keyValue: 9,
                column: "TopicEn",
                value: null);

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AgeGroupEn", "DescriptionEn", "LocationEn", "PrerequisitesEn", "PricingNoteEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AgeGroupEn", "DescriptionEn", "LocationEn", "PrerequisitesEn", "PricingNoteEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AgeGroupEn", "DescriptionEn", "LocationEn", "PrerequisitesEn", "PricingNoteEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "AgeGroupEn", "DescriptionEn", "LocationEn", "PrerequisitesEn", "PricingNoteEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "AgeGroupEn", "DescriptionEn", "LocationEn", "PrerequisitesEn", "PricingNoteEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null, null, null, null });

            migrationBuilder.UpdateData(
                table: "Workshops",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "AgeGroupEn", "DescriptionEn", "LocationEn", "PrerequisitesEn", "PricingNoteEn", "SummaryEn", "TitleEn" },
                values: new object[] { null, null, null, null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TopicEn",
                table: "WorkshopSessions");

            migrationBuilder.DropColumn(
                name: "AgeGroupEn",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "DescriptionEn",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "LocationEn",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "PrerequisitesEn",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "PricingNoteEn",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "SummaryEn",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "TitleEn",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "DescriptionEn",
                table: "MenuItems");

            migrationBuilder.DropColumn(
                name: "IngredientsEn",
                table: "MenuItems");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "MenuItems");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "MenuCategories");

            migrationBuilder.DropColumn(
                name: "NoteEn",
                table: "MenuCategories");

            migrationBuilder.DropColumn(
                name: "DescriptionEn",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "LocationEn",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "SummaryEn",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "TitleEn",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "ContentEn",
                table: "BlogPosts");

            migrationBuilder.DropColumn(
                name: "SummaryEn",
                table: "BlogPosts");

            migrationBuilder.DropColumn(
                name: "TitleEn",
                table: "BlogPosts");
        }
    }
}
