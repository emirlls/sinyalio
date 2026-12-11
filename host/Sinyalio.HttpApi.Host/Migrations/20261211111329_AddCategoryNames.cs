using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sinyalio.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "name",
                schema: "sinyalio",
                table: "categories",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "name_en",
                schema: "sinyalio",
                table: "categories",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            // The names were the localized texts "Category:{slug}"; they move here so administrators can change them.
            // A category added outside the seed has no such text and keeps its slug as a name until renamed.
            migrationBuilder.Sql("""
                UPDATE sinyalio.categories AS c SET name = v.name, name_en = v.name_en
                FROM (VALUES
                    ('transport', 'Ulaşım', 'Transport'),
                    ('public-transport-delay', 'Toplu taşıma gecikmesi', 'Public transport delays'),
                    ('bus-stop', 'Durak sorunu', 'Bus stop problems'),
                    ('roads', 'Yol ve kaldırım', 'Roads and pavements'),
                    ('pothole', 'Yolda çukur', 'Potholes'),
                    ('sidewalk', 'Kaldırım sorunu', 'Pavement problems'),
                    ('lighting', 'Aydınlatma', 'Lighting'),
                    ('street-light', 'Sokak lambası arızası', 'Broken street lights'),
                    ('internet', 'İnternet ve telekomünikasyon', 'Internet and telecom'),
                    ('internet-outage', 'İnternet kesintisi', 'Internet outages'),
                    ('mobile-coverage', 'Mobil şebeke kapsaması', 'Mobile coverage'),
                    ('waste', 'Temizlik ve atık', 'Cleaning and waste'),
                    ('garbage-collection', 'Çöp toplanmaması', 'Missed rubbish collection'),
                    ('littering', 'Çevre kirliliği', 'Littering'),
                    ('accessibility', 'Erişilebilirlik', 'Accessibility'),
                    ('ramp-elevator', 'Rampa ve asansör', 'Ramps and lifts'),
                    ('noise', 'Gürültü', 'Noise'),
                    ('noise-construction', 'İnşaat gürültüsü', 'Construction noise'),
                    ('noise-venue', 'Mekân gürültüsü', 'Venue noise'),
                    ('water', 'Su ve altyapı', 'Water and infrastructure'),
                    ('water-outage', 'Su kesintisi', 'Water outages'),
                    ('sewage', 'Kanalizasyon ve taşkın', 'Sewage and flooding')
                ) AS v(slug, name, name_en)
                WHERE c.slug = v.slug;
                UPDATE sinyalio.categories SET name = slug WHERE name = '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "name",
                schema: "sinyalio",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "name_en",
                schema: "sinyalio",
                table: "categories");
        }
    }
}
