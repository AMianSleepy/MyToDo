using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DailyApp.Api.Migrations
{
    /// <inheritdoc />
    public partial class WaitInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[WaitInfo]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [WaitInfo] (
                        [WaitId] int NOT NULL IDENTITY(1, 1),
                        [Title] nvarchar(max) NOT NULL,
                        [Content] nvarchar(max) NOT NULL,
                        [Status] int NOT NULL,
                        [CreateTime] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000',
                        CONSTRAINT [PK_WaitInfo] PRIMARY KEY ([WaitId])
                    );
                END
                ELSE IF COL_LENGTH(N'[WaitInfo]', N'CreateTime') IS NULL
                BEGIN
                    ALTER TABLE [WaitInfo] ADD [CreateTime] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF OBJECT_ID(N'[WaitInfo]', N'U') IS NOT NULL AND COL_LENGTH(N'[WaitInfo]', N'CreateTime') IS NOT NULL
                BEGIN
                    DECLARE @var0 sysname;
                    SELECT @var0 = [d].[name]
                    FROM [sys].[default_constraints] [d]
                    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
                    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[WaitInfo]', N'U') AND [c].[name] = N'CreateTime');
                    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [WaitInfo] DROP CONSTRAINT ' + QUOTENAME(@var0) + N';');
                    ALTER TABLE [WaitInfo] DROP COLUMN [CreateTime];
                END;
                """);
        }
    }
}
