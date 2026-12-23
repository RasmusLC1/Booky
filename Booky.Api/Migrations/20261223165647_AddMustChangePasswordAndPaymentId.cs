using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booky.Api.Migrations;

/// <inheritdoc />
public partial class _20261223165647_AddMustChangePasswordAndPaymentId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PaymentId",
            table: "Orders",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "MustChangePassword",
            table: "Employees",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_PaymentId",
            table: "Orders",
            column: "PaymentId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Orders_PaymentId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "PaymentId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "MustChangePassword",
            table: "Employees");
    }
}
