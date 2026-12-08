using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using CandidateSearch.Api.Data;

#nullable disable

namespace CandidateSearch.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20260907000000_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "candidates",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                password_hash = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                gender = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                location = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                education = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                last_login_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table => { table.PrimaryKey("PK_candidates", x => x.id); });

        migrationBuilder.CreateIndex(name: "IX_candidates_email", table: "candidates", column: "email", unique: true);
        migrationBuilder.CreateIndex(name: "IX_candidates_education", table: "candidates", column: "education");
        migrationBuilder.CreateIndex(name: "IX_candidates_gender", table: "candidates", column: "gender");
        migrationBuilder.CreateIndex(name: "IX_candidates_date_of_birth", table: "candidates", column: "date_of_birth");
        migrationBuilder.CreateIndex(name: "IX_candidates_created_at", table: "candidates", column: "created_at");
        migrationBuilder.CreateIndex(name: "IX_candidates_last_login_at", table: "candidates", column: "last_login_at");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "candidates");
    }
}
