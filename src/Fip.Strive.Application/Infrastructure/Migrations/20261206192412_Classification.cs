using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fip.Strive.Application.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Classification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "catalog_classifications",
                columns: table => new
                {
                    Hash = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                    Confidence = table.Column<string>(
                        type: "character varying(16)",
                        maxLength: 16,
                        nullable: false
                    ),
                    MatchCount = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: true
                    ),
                    Timestamp = table.Column<DateTime>(
                        type: "timestamp without time zone",
                        nullable: true
                    ),
                    Span = table.Column<string>(
                        type: "character varying(16)",
                        maxLength: 16,
                        nullable: false
                    ),
                    SetFingerprint = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false
                    ),
                    ClassifiedUtc = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_classifications", x => x.Hash);
                    table.ForeignKey(
                        name: "FK_catalog_classifications_catalog_entries_Hash",
                        column: x => x.Hash,
                        principalTable: "catalog_entries",
                        principalColumn: "Hash",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "classification_matches",
                columns: table => new
                {
                    Hash = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                    ClassifierId = table.Column<string>(
                        type: "character varying(128)",
                        maxLength: 128,
                        nullable: false
                    ),
                    ClassifierVersion = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                    Timestamp = table.Column<DateTime>(
                        type: "timestamp without time zone",
                        nullable: true
                    ),
                    Span = table.Column<string>(
                        type: "character varying(16)",
                        maxLength: 16,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_classification_matches", x => new
                    {
                        x.Hash,
                        x.ClassifierId,
                    });
                    table.ForeignKey(
                        name: "FK_classification_matches_catalog_classifications_Hash",
                        column: x => x.Hash,
                        principalTable: "catalog_classifications",
                        principalColumn: "Hash",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_catalog_classifications_Confidence",
                table: "catalog_classifications",
                column: "Confidence"
            );

            migrationBuilder.CreateIndex(
                name: "IX_catalog_classifications_SetFingerprint",
                table: "catalog_classifications",
                column: "SetFingerprint"
            );

            migrationBuilder.CreateIndex(
                name: "IX_catalog_classifications_Source",
                table: "catalog_classifications",
                column: "Source"
            );

            migrationBuilder.CreateIndex(
                name: "IX_classification_matches_ClassifierId_ClassifierVersion",
                table: "classification_matches",
                columns: new[] { "ClassifierId", "ClassifierVersion" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "classification_matches");

            migrationBuilder.DropTable(name: "catalog_classifications");
        }
    }
}
