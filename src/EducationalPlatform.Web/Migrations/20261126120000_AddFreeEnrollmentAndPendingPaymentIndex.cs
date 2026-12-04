using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationalPlatform.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddFreeEnrollmentAndPendingPaymentIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1) Free courses: an enrollment no longer needs a payment request.
            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_PaymentRequests_PaymentRequestId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_PaymentRequestId",
                table: "Enrollments");

            migrationBuilder.AlterColumn<int>(
                name: "PaymentRequestId",
                table: "Enrollments",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_PaymentRequestId",
                table: "Enrollments",
                column: "PaymentRequestId",
                unique: true,
                filter: "[PaymentRequestId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_PaymentRequests_PaymentRequestId",
                table: "Enrollments",
                column: "PaymentRequestId",
                principalTable: "PaymentRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 2) One pending request per student and course.
            // Rows that already break the rule would make the index creation fail, so every
            // pending duplicate except the oldest one is rejected first (nothing is deleted).
            migrationBuilder.Sql(@"
UPDATE p
SET p.[Status] = 'Rejected',
    p.[RejectionReason] = N'طلب مكرر (تم رفضه تلقائياً)',
    p.[ReviewedAt] = SYSUTCDATETIME()
FROM [PaymentRequests] AS p
WHERE p.[Status] = 'Pending'
  AND EXISTS (SELECT 1 FROM [PaymentRequests] AS q
              WHERE q.[Status] = 'Pending'
                AND q.[StudentId] = p.[StudentId]
                AND q.[CourseId] = p.[CourseId]
                AND q.[Id] < p.[Id]);");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRequests_StudentId_CourseId_Pending",
                table: "PaymentRequests",
                columns: new[] { "StudentId", "CourseId" },
                unique: true,
                filter: "[Status] = 'Pending'");

            // EF drops a single-column foreign-key index when a wider index starts with the same column.
            // The new (StudentId, CourseId) index above covers every lookup by StudentId.
            migrationBuilder.DropIndex(
                name: "IX_PaymentRequests_StudentId",
                table: "PaymentRequests");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentRequests_StudentId_CourseId_Pending",
                table: "PaymentRequests");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRequests_StudentId",
                table: "PaymentRequests",
                column: "StudentId");

            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_PaymentRequests_PaymentRequestId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_PaymentRequestId",
                table: "Enrollments");

            // This step fails on purpose if free-course enrollments (no payment request) exist:
            // rolling back must not silently delete students' access.
            migrationBuilder.AlterColumn<int>(
                name: "PaymentRequestId",
                table: "Enrollments",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_PaymentRequestId",
                table: "Enrollments",
                column: "PaymentRequestId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_PaymentRequests_PaymentRequestId",
                table: "Enrollments",
                column: "PaymentRequestId",
                principalTable: "PaymentRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
