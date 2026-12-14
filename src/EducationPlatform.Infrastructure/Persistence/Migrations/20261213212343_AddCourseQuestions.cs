using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213212343_AddCourseQuestions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CourseQuestions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                SourceKind = table.Column<int>(type: "integer", nullable: true),
                SourceItemId = table.Column<Guid>(type: "uuid", nullable: true),
                SourceTitle = table.Column<string>(type: "varchar(300)", nullable: true),
                SourceTimeSeconds = table.Column<int>(type: "integer", nullable: true),
                SourceClassroomId = table.Column<Guid>(type: "uuid", nullable: true),
                SourceSenderName = table.Column<string>(type: "varchar(256)", nullable: true),
                SourceExcerpt = table.Column<string>(type: "varchar(100)", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastMessageAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastMessageId = table.Column<Guid>(type: "uuid", nullable: false),
                WaitingSince = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                MessageCount = table.Column<int>(type: "integer", nullable: false),
                StudentMessagesInRow = table.Column<int>(type: "integer", nullable: false),
                HasReply = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseQuestions", x => x.Id);
                table.CheckConstraint("CK_CourseQuestions_Status", "\"Status\" IN (1, 2, 3)");
                table.CheckConstraint("CK_CourseQuestions_WaitingSince", "(\"Status\" = 1) = (\"WaitingSince\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_CourseQuestions_AspNetUsers_StudentId",
                    column: x => x.StudentId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CourseQuestions_Courses_CourseId",
                    column: x => x.CourseId,
                    principalTable: "Courses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CourseQuestionMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                QuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                IsReply = table.Column<bool>(type: "boolean", nullable: false),
                Text = table.Column<string>(type: "varchar(4000)", nullable: false),
                SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EditedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseQuestionMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_CourseQuestionMessages_AspNetUsers_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CourseQuestionMessages_CourseQuestions_QuestionId",
                    column: x => x.QuestionId,
                    principalTable: "CourseQuestions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CourseQuestionMessages_AuthorId",
            table: "CourseQuestionMessages",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_CourseQuestionMessages_QuestionId_SentAt_Id",
            table: "CourseQuestionMessages",
            columns: new[] { "QuestionId", "SentAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseQuestions_CourseId_Status_WaitingSince",
            table: "CourseQuestions",
            columns: new[] { "CourseId", "Status", "WaitingSince" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseQuestions_CourseId_StudentId_LastMessageAt",
            table: "CourseQuestions",
            columns: new[] { "CourseId", "StudentId", "LastMessageAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseQuestions_StudentId",
            table: "CourseQuestions",
            column: "StudentId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CourseQuestionMessages");

        migrationBuilder.DropTable(
            name: "CourseQuestions");
    }
}
