using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mse.Donnees.Migrations
{
    /// <inheritdoc />
    public partial class Initiale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Epns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Sigle = table.Column<string>(type: "TEXT", nullable: false),
                    Nom = table.Column<string>(type: "TEXT", nullable: false),
                    Section = table.Column<string>(type: "TEXT", nullable: false),
                    Programme = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Epns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Dossiers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EpnId = table.Column<int>(type: "INTEGER", nullable: false),
                    Annee = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dossiers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dossiers_Epns_EpnId",
                        column: x => x.EpnId,
                        principalTable: "Epns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BudgetSaisi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DossierEpnId = table.Column<int>(type: "INTEGER", nullable: false),
                    Compte = table.Column<string>(type: "TEXT", nullable: false),
                    BudgetVote = table.Column<decimal>(type: "TEXT", nullable: false),
                    BudgetActuel = table.Column<decimal>(type: "TEXT", nullable: false),
                    Execution = table.Column<decimal>(type: "TEXT", nullable: false),
                    Ajustement = table.Column<decimal>(type: "TEXT", nullable: false),
                    DemandeEpn = table.Column<decimal>(type: "TEXT", nullable: false),
                    Observation = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetSaisi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BudgetSaisi_Dossiers_DossierEpnId",
                        column: x => x.DossierEpnId,
                        principalTable: "Dossiers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GlissementSaisi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DossierEpnId = table.Column<int>(type: "INTEGER", nullable: false),
                    Matricule = table.Column<string>(type: "TEXT", nullable: false),
                    Nom = table.Column<string>(type: "TEXT", nullable: false),
                    Emploi = table.Column<string>(type: "TEXT", nullable: false),
                    Categorie = table.Column<string>(type: "TEXT", nullable: false),
                    DateEffet = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    AncienIndice = table.Column<int>(type: "INTEGER", nullable: false),
                    NouvelIndice = table.Column<int>(type: "INTEGER", nullable: false),
                    Its = table.Column<decimal>(type: "TEXT", nullable: false),
                    BrutImposable = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlissementSaisi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GlissementSaisi_Dossiers_DossierEpnId",
                        column: x => x.DossierEpnId,
                        principalTable: "Dossiers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrimeSaisie",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DossierEpnId = table.Column<int>(type: "INTEGER", nullable: false),
                    Matricule = table.Column<string>(type: "TEXT", nullable: false),
                    Nom = table.Column<string>(type: "TEXT", nullable: false),
                    Compte = table.Column<string>(type: "TEXT", nullable: false),
                    AncienMontant = table.Column<decimal>(type: "TEXT", nullable: false),
                    NouveauMontant = table.Column<decimal>(type: "TEXT", nullable: false),
                    DateEffet = table.Column<DateOnly>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrimeSaisie", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrimeSaisie_Dossiers_DossierEpnId",
                        column: x => x.DossierEpnId,
                        principalTable: "Dossiers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SortieSaisie",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DossierEpnId = table.Column<int>(type: "INTEGER", nullable: false),
                    Matricule = table.Column<string>(type: "TEXT", nullable: false),
                    Nom = table.Column<string>(type: "TEXT", nullable: false),
                    Emploi = table.Column<string>(type: "TEXT", nullable: false),
                    Categorie = table.Column<string>(type: "TEXT", nullable: false),
                    Motif = table.Column<int>(type: "INTEGER", nullable: false),
                    Mois = table.Column<decimal>(type: "TEXT", nullable: false),
                    SoldeBase = table.Column<decimal>(type: "TEXT", nullable: false),
                    Its = table.Column<decimal>(type: "TEXT", nullable: false),
                    BrutImposable = table.Column<decimal>(type: "TEXT", nullable: false),
                    PrimesMensuelles = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SortieSaisie", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SortieSaisie_Dossiers_DossierEpnId",
                        column: x => x.DossierEpnId,
                        principalTable: "Dossiers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetSaisi_DossierEpnId",
                table: "BudgetSaisi",
                column: "DossierEpnId");

            migrationBuilder.CreateIndex(
                name: "IX_Dossiers_EpnId_Annee",
                table: "Dossiers",
                columns: new[] { "EpnId", "Annee" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Epns_Sigle",
                table: "Epns",
                column: "Sigle",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GlissementSaisi_DossierEpnId",
                table: "GlissementSaisi",
                column: "DossierEpnId");

            migrationBuilder.CreateIndex(
                name: "IX_PrimeSaisie_DossierEpnId",
                table: "PrimeSaisie",
                column: "DossierEpnId");

            migrationBuilder.CreateIndex(
                name: "IX_SortieSaisie_DossierEpnId",
                table: "SortieSaisie",
                column: "DossierEpnId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BudgetSaisi");

            migrationBuilder.DropTable(
                name: "GlissementSaisi");

            migrationBuilder.DropTable(
                name: "PrimeSaisie");

            migrationBuilder.DropTable(
                name: "SortieSaisie");

            migrationBuilder.DropTable(
                name: "Dossiers");

            migrationBuilder.DropTable(
                name: "Epns");
        }
    }
}
