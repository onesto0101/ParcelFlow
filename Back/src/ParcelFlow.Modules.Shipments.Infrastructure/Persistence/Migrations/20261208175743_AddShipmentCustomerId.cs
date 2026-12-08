using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParcelFlow.Modules.Shipments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208175743_AddShipmentCustomerId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // mismo Id que FixedCurrentUser (temporal, fase 2)
        migrationBuilder.AddColumn<Guid>(
            name: "CustomerId",
            schema: "shipments",
            table: "Shipments",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("7cd11434-436d-4dc3-93bf-beee4df5d6be"));

        // Se elimina el DEFAULT temporal tras poblar filas existentes para que inserciones futuras sin CustomerId no asignen por error el usuario fijo.
        migrationBuilder.AlterColumn<Guid>(
            name: "CustomerId",
            schema: "shipments",
            table: "Shipments",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldDefaultValue: new Guid("7cd11434-436d-4dc3-93bf-beee4df5d6be"));

        migrationBuilder.CreateIndex(
            name: "IX_Shipments_CustomerId",
            schema: "shipments",
            table: "Shipments",
            column: "CustomerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Shipments_CustomerId",
            schema: "shipments",
            table: "Shipments");

        migrationBuilder.DropColumn(
            name: "CustomerId",
            schema: "shipments",
            table: "Shipments");
    }
}