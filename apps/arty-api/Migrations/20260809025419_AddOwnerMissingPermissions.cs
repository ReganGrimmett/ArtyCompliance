using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerMissingPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "role_permissions",
                columns: new[]
                {
                    "Id",
                    "RoleId",
                    "PermissionId"
                },
                values: new object[,]
                {
                    {
                        Guid.Parse("20000000-0000-0000-0000-000000000006"),
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Guid.Parse("10000000-0000-0000-0000-000000000001")
                    },
                    {
                        Guid.Parse("20000000-0000-0000-0000-000000000007"),
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Guid.Parse("10000000-0000-0000-0000-000000000003")
                    },
                    {
                        Guid.Parse("20000000-0000-0000-0000-000000000008"),
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Guid.Parse("10000000-0000-0000-0000-000000000005")
                    },
                    {
                        Guid.Parse("20000000-0000-0000-0000-000000000009"),
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Guid.Parse("10000000-0000-0000-0000-000000000008")
                    },
                    {
                        Guid.Parse("20000000-0000-0000-0000-000000000010"),
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Guid.Parse("10000000-0000-0000-0000-000000000012")
                    }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumn: "Id",
                keyValue: Guid.Parse("20000000-0000-0000-0000-000000000006"));

            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumn: "Id",
                keyValue: Guid.Parse("20000000-0000-0000-0000-000000000007"));

            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumn: "Id",
                keyValue: Guid.Parse("20000000-0000-0000-0000-000000000008"));

            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumn: "Id",
                keyValue: Guid.Parse("20000000-0000-0000-0000-000000000009"));

            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumn: "Id",
                keyValue: Guid.Parse("20000000-0000-0000-0000-000000000010"));
        }
    }
}
