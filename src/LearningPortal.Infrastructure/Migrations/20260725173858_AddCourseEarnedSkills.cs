using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LearningPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseEarnedSkills : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "QualifyingQuizId",
                table: "InstructorEligibility",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "QualifyingCourseId",
                table: "InstructorEligibility",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstructorEligibility_QualifyingCourseId",
                table: "InstructorEligibility",
                column: "QualifyingCourseId");

            migrationBuilder.AddForeignKey(
                name: "FK_InstructorEligibility_Courses_QualifyingCourseId",
                table: "InstructorEligibility",
                column: "QualifyingCourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InstructorEligibility_Courses_QualifyingCourseId",
                table: "InstructorEligibility");

            migrationBuilder.DropIndex(
                name: "IX_InstructorEligibility_QualifyingCourseId",
                table: "InstructorEligibility");

            migrationBuilder.DropColumn(
                name: "QualifyingCourseId",
                table: "InstructorEligibility");

            migrationBuilder.AlterColumn<Guid>(
                name: "QualifyingQuizId",
                table: "InstructorEligibility",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
