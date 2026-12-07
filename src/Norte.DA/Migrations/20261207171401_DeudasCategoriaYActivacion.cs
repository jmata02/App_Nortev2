using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Norte.DA.Migrations
{
    /// <inheritdoc />
    public partial class DeudasCategoriaYActivacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CategoriaId",
                table: "deudas",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EsActiva",
                table: "deudas",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_deudas_CategoriaId",
                table: "deudas",
                column: "CategoriaId");

            migrationBuilder.AddForeignKey(
                name: "FK_deudas_categorias_CategoriaId",
                table: "deudas",
                column: "CategoriaId",
                principalTable: "categorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_deudas_categorias_CategoriaId",
                table: "deudas");

            migrationBuilder.DropIndex(
                name: "IX_deudas_CategoriaId",
                table: "deudas");

            migrationBuilder.DropColumn(
                name: "CategoriaId",
                table: "deudas");

            migrationBuilder.DropColumn(
                name: "EsActiva",
                table: "deudas");
        }
    }
}
