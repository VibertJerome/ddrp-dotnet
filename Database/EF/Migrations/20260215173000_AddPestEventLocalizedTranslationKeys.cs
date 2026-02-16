using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ddrp_Dotnet.Ef.Migrations
{
    /// <inheritdoc />
    public partial class AddPestEventLocalizedTranslationKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CommentsEn",
                schema: "ddrp",
                table: "PestEvent",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CommentsFr",
                schema: "ddrp",
                table: "PestEvent",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StageEventEn",
                schema: "ddrp",
                table: "PestEvent",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StageEventFr",
                schema: "ddrp",
                table: "PestEvent",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.Sql(
                """
                IF DB_ID(N'Pmfl') IS NOT NULL
                BEGIN
                    UPDATE pe
                    SET
                        pe.[StageEventFr] = stageFr.[OverloadedText],
                        pe.[StageEventEn] = stageEn.[OverloadedText],
                        pe.[CommentsFr] = commentsFr.[OverloadedText],
                        pe.[CommentsEn] = commentsEn.[OverloadedText]
                    FROM [ddrp].[PestEvent] pe
                    LEFT JOIN [Pmfl].[ui].[LabelOverloads] stageFr
                        ON stageFr.[Key] = COALESCE(pe.[StageEventLabelKey], CONCAT('ddrp:pestevent:', pe.[Id], ':stage-event-label'))
                       AND stageFr.[Culture] = 'fr'
                    LEFT JOIN [Pmfl].[ui].[LabelOverloads] stageEn
                        ON stageEn.[Key] = COALESCE(pe.[StageEventLabelKey], CONCAT('ddrp:pestevent:', pe.[Id], ':stage-event-label'))
                       AND stageEn.[Culture] = 'en'
                    LEFT JOIN [Pmfl].[ui].[LabelOverloads] commentsFr
                        ON commentsFr.[Key] = COALESCE(pe.[CommentsKey], CONCAT('ddrp:pestevent:', pe.[Id], ':comments'))
                       AND commentsFr.[Culture] = 'fr'
                    LEFT JOIN [Pmfl].[ui].[LabelOverloads] commentsEn
                        ON commentsEn.[Key] = COALESCE(pe.[CommentsKey], CONCAT('ddrp:pestevent:', pe.[Id], ':comments'))
                       AND commentsEn.[Culture] = 'en';
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CommentsEn",
                schema: "ddrp",
                table: "PestEvent");

            migrationBuilder.DropColumn(
                name: "CommentsFr",
                schema: "ddrp",
                table: "PestEvent");

            migrationBuilder.DropColumn(
                name: "StageEventEn",
                schema: "ddrp",
                table: "PestEvent");

            migrationBuilder.DropColumn(
                name: "StageEventFr",
                schema: "ddrp",
                table: "PestEvent");
        }
    }
}
