using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRolePermissionRelationships : Migration
    {
        /// <inheritdoc />
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropPrimaryKey(
        name: "PK_Permissions",
        table: "Permissions");

    migrationBuilder.DropPrimaryKey(
        name: "PK_RolePermissions",
        table: "RolePermissions");

    migrationBuilder.DropPrimaryKey(
        name: "PK_ArtyRoles",
        table: "ArtyRoles");


    migrationBuilder.RenameTable(
        name: "Permissions",
        newName: "permissions");

    migrationBuilder.RenameTable(
        name: "RolePermissions",
        newName: "role_permissions");

    migrationBuilder.RenameTable(
        name: "ArtyRoles",
        newName: "arty_roles");



    migrationBuilder.AlterColumn<string>(
        name: "Name",
        table: "permissions",
        type: "character varying(150)",
        maxLength: 150,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "text");


    migrationBuilder.AlterColumn<string>(
        name: "Module",
        table: "permissions",
        type: "character varying(100)",
        maxLength: 100,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "text");


    migrationBuilder.AlterColumn<string>(
        name: "Description",
        table: "permissions",
        type: "character varying(500)",
        maxLength: 500,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "text");



    migrationBuilder.AddColumn<Guid>(
        name: "RoleId",
        table: "organization_memberships",
        type: "uuid",
        nullable: true);



    migrationBuilder.AlterColumn<bool>(
        name: "IsActive",
        table: "AspNetUsers",
        type: "boolean",
        nullable: true,
        oldClrType: typeof(bool),
        oldType: "boolean");


    migrationBuilder.AlterColumn<string>(
        name: "DisplayName",
        table: "AspNetUsers",
        type: "text",
        nullable: true,
        oldClrType: typeof(string),
        oldType: "text");


    migrationBuilder.AlterColumn<DateTime>(
        name: "CreatedAtUtc",
        table: "AspNetUsers",
        type: "timestamp with time zone",
        nullable: true,
        oldClrType: typeof(DateTime),
        oldType: "timestamp with time zone");



    migrationBuilder.AlterColumn<string>(
        name: "Scope",
        table: "arty_roles",
        type: "character varying(100)",
        maxLength: 100,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "text");


    migrationBuilder.AlterColumn<string>(
        name: "Name",
        table: "arty_roles",
        type: "character varying(100)",
        maxLength: 100,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "text");


    migrationBuilder.AlterColumn<string>(
        name: "Description",
        table: "arty_roles",
        type: "character varying(500)",
        maxLength: 500,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "text");



    migrationBuilder.AddPrimaryKey(
        name: "PK_permissions",
        table: "permissions",
        column: "Id");


    migrationBuilder.AddPrimaryKey(
        name: "PK_role_permissions",
        table: "role_permissions",
        column: "Id");


    migrationBuilder.AddPrimaryKey(
        name: "PK_arty_roles",
        table: "arty_roles",
        column: "Id");



    migrationBuilder.InsertData(
        table: "arty_roles",
        columns: new[]
        {
            "Id",
            "CreatedAtUtc",
            "Description",
            "Name",
            "Scope"
        },
        values: new object[,]
        {
            {
                new Guid("11111111-1111-1111-1111-111111111111"),
                new DateTime(
                    2026,
                    8,
                    8,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc),
                "Full organization access",
                "Owner",
                "Organization"
            },
            {
                new Guid("22222222-2222-2222-2222-222222222222"),
                new DateTime(
                    2026,
                    8,
                    8,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc),
                "Administrative access",
                "Admin",
                "Organization"
            },
            {
                new Guid("33333333-3333-3333-3333-333333333333"),
                new DateTime(
                    2026,
                    8,
                    8,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc),
                "Assessment and evidence access",
                "Assessor",
                "Assessment"
            },
            {
                new Guid("44444444-4444-4444-4444-444444444444"),
                new DateTime(
                    2026,
                    8,
                    8,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc),
                "Artifact review access",
                "Reviewer",
                "Review"
            },
            {
                new Guid("55555555-5555-5555-5555-555555555555"),
                new DateTime(
                    2026,
                    8,
                    8,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc),
                "Standard user access",
                "User",
                "Organization"
            }
        });



    migrationBuilder.Sql(
    """
    UPDATE organization_memberships
    SET "RoleId" = '11111111-1111-1111-1111-111111111111'
    WHERE "Role" = 'Owner';
    """);



    migrationBuilder.AlterColumn<Guid>(
        name: "RoleId",
        table: "organization_memberships",
        type: "uuid",
        nullable: false,
        oldClrType: typeof(Guid),
        oldType: "uuid",
        oldNullable: true);



    migrationBuilder.DropColumn(
        name: "Role",
        table: "organization_memberships");



    migrationBuilder.CreateIndex(
        name: "IX_permissions_Name",
        table: "permissions",
        column: "Name",
        unique: true);


    migrationBuilder.CreateIndex(
        name: "IX_organization_memberships_RoleId",
        table: "organization_memberships",
        column: "RoleId");


    migrationBuilder.CreateIndex(
        name: "IX_role_permissions_PermissionId",
        table: "role_permissions",
        column: "PermissionId");


    migrationBuilder.CreateIndex(
        name: "IX_role_permissions_RoleId_PermissionId",
        table: "role_permissions",
        columns: new[]
        {
            "RoleId",
            "PermissionId"
        },
        unique: true);


    migrationBuilder.CreateIndex(
        name: "IX_arty_roles_Name",
        table: "arty_roles",
        column: "Name",
        unique: true);



    migrationBuilder.AddForeignKey(
        name: "FK_organization_memberships_arty_roles_RoleId",
        table: "organization_memberships",
        column: "RoleId",
        principalTable: "arty_roles",
        principalColumn: "Id",
        onDelete: ReferentialAction.Restrict);


    migrationBuilder.AddForeignKey(
        name: "FK_role_permissions_arty_roles_RoleId",
        table: "role_permissions",
        column: "RoleId",
        principalTable: "arty_roles",
        principalColumn: "Id",
        onDelete: ReferentialAction.Cascade);


    migrationBuilder.AddForeignKey(
        name: "FK_role_permissions_permissions_PermissionId",
        table: "role_permissions",
        column: "PermissionId",
        principalTable: "permissions",
        principalColumn: "Id",
        onDelete: ReferentialAction.Cascade);
}

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_organization_memberships_arty_roles_RoleId",
                table: "organization_memberships");

            migrationBuilder.DropForeignKey(
                name: "FK_role_permissions_arty_roles_RoleId",
                table: "role_permissions");

            migrationBuilder.DropForeignKey(
                name: "FK_role_permissions_permissions_PermissionId",
                table: "role_permissions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_permissions",
                table: "permissions");

            migrationBuilder.DropIndex(
                name: "IX_permissions_Name",
                table: "permissions");

            migrationBuilder.DropIndex(
                name: "IX_organization_memberships_RoleId",
                table: "organization_memberships");

            migrationBuilder.DropPrimaryKey(
                name: "PK_role_permissions",
                table: "role_permissions");

            migrationBuilder.DropIndex(
                name: "IX_role_permissions_PermissionId",
                table: "role_permissions");

            migrationBuilder.DropIndex(
                name: "IX_role_permissions_RoleId_PermissionId",
                table: "role_permissions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_arty_roles",
                table: "arty_roles");

            migrationBuilder.DropIndex(
                name: "IX_arty_roles_Name",
                table: "arty_roles");

            migrationBuilder.DeleteData(
                table: "arty_roles",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"));

            migrationBuilder.DeleteData(
                table: "arty_roles",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"));

            migrationBuilder.DeleteData(
                table: "arty_roles",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333333"));

            migrationBuilder.DeleteData(
                table: "arty_roles",
                keyColumn: "Id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444444"));

            migrationBuilder.DeleteData(
                table: "arty_roles",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555555"));

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "organization_memberships");

            migrationBuilder.DropColumn(
                name: "Discriminator",
                table: "AspNetUsers");

            migrationBuilder.RenameTable(
                name: "permissions",
                newName: "Permissions");

            migrationBuilder.RenameTable(
                name: "role_permissions",
                newName: "RolePermissions");

            migrationBuilder.RenameTable(
                name: "arty_roles",
                newName: "ArtyRoles");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Permissions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "Module",
                table: "Permissions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Permissions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "organization_memberships",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DisplayName",
                table: "AspNetUsers",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Scope",
                table: "ArtyRoles",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ArtyRoles",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "ArtyRoles",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Permissions",
                table: "Permissions",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RolePermissions",
                table: "RolePermissions",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ArtyRoles",
                table: "ArtyRoles",
                column: "Id");
        }
    }
}
