using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mse.Donnees.Migrations
{
    /// <inheritdoc />
    public partial class AjoutParametres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Origine",
                table: "GlissementSaisi",
                type: "TEXT",
                nullable: false,
                defaultValue: "saisie");

            migrationBuilder.CreateTable(
                name: "Parametres",
                columns: table => new
                {
                    Annee = table.Column<int>(type: "INTEGER", nullable: false),
                    PointIndice = table.Column<decimal>(type: "TEXT", nullable: false),
                    TauxResidence = table.Column<decimal>(type: "TEXT", nullable: false),
                    TauxCgraePatronal = table.Column<decimal>(type: "TEXT", nullable: false),
                    TauxCgraeSalarie = table.Column<decimal>(type: "TEXT", nullable: false),
                    TauxIs = table.Column<decimal>(type: "TEXT", nullable: false),
                    TauxTa = table.Column<decimal>(type: "TEXT", nullable: false),
                    TauxTfpc = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Parametres", x => x.Annee);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Parametres");

            migrationBuilder.DropColumn(
                name: "Origine",
                table: "GlissementSaisi");
        }
    }
}
