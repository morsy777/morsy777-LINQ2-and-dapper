using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using RepoDb;
using System.Data;
using LmsDapper.Models.Identity;

namespace LmsDapper;


public static class B01
{
    public static async Task RunAsync(string connectionString)
    {
        GlobalConfiguration.Setup().UseSqlServer();

        // Step 1: Read Excel File

        string filePath = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "../../../../5- LINQ/LmsLinq/student-updates.xlsx"
            )
        );

        using var workbook = new XLWorkbook(filePath);

        var worksheet = workbook.Worksheet("Students");

        using var connection = new SqlConnection(connectionString);

        await connection.OpenAsync();

        using var transaction =
            (SqlTransaction)await connection.BeginTransactionAsync(
                IsolationLevel.RepeatableRead);

        int totalRows = 0;
        int unknownStudents = 0;
        int invalidGpa = 0;
        int duplicates = 0;
        int updatedRows = 0;

        // string here for StudentNumber
        var updates = new Dictionary<string, StudentUpdate>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Step 2: Load Existing Students Once

            var students = await connection.ExecuteQueryAsync<StudentUpdate>(
                """
                SELECT StudentNumber, CurrentGpa
                FROM [identity].[StudentProfiles]
                """,
                transaction: transaction
            );

            var existingStudents = students.ToDictionary(
                s => s.StudentNumber,
                s => s.CurrentGpa,
                StringComparer.OrdinalIgnoreCase
            );

            // Skip(1) to skip the sheet's header
            foreach (var row in worksheet.RowsUsed().Skip(1))
            {
                totalRows++;

                // Step 3: Read and Clean

                string studentNumber = row.Cell(1).GetString().Trim();

                var gpaCell = row.Cell(2);

                string phone = row.Cell(3).GetString().Trim();

                // Validate Student Number

                if (!existingStudents.TryGetValue(studentNumber, out var currentGpa))
                {
                    unknownStudents++;

                    Console.WriteLine($"Row {row.RowNumber()}: Unknown student number");

                    continue;
                }

                // Step 4: Validate GPA

                decimal? gpa = currentGpa;

                if (!string.IsNullOrWhiteSpace(gpaCell.GetString()))
                {
                    if (!gpaCell.TryGetValue<decimal>(out var newGpa) || newGpa < 0 || newGpa > 4)
                    {
                        invalidGpa++;

                        Console.WriteLine($"Row {row.RowNumber()}: Invalid GPA");

                        continue;
                    }

                    gpa = newGpa;
                }

                // Step 5: Remove Duplicates

                if (updates.ContainsKey(studentNumber))
                {
                    duplicates++;
                }

                // Last valid row wins

                updates[studentNumber] = new StudentUpdate
                {
                    StudentNumber = studentNumber,

                    CurrentGpa = gpa,

                    EmergencyContactPhone =
                        string.IsNullOrWhiteSpace(phone)
                        ? null
                        : phone
                };
            }

            // Step 6: Prepare DataTable

            using var dataTable = new DataTable();

            dataTable.Columns.Add("StudentNumber", typeof(string));
            dataTable.Columns.Add("CurrentGpa", typeof(decimal));
            dataTable.Columns.Add("EmergencyContactPhone", typeof(string));

            foreach (var student in updates.Values)
            {
                dataTable.Rows.Add(
                    student.StudentNumber,
                    (object?)student.CurrentGpa ?? DBNull.Value,
                    (object?)student.EmergencyContactPhone ?? DBNull.Value
                );
            }

            // Execute one Bulk Update

            if (dataTable.Rows.Count > 0)
            {
                updatedRows = await connection.BulkUpdateAsync(
                    "[identity].[StudentProfiles]",
                    dataTable,
                    qualifiers: Field.From("StudentNumber"),
                    transaction: transaction
                );
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        // Step 7: Report

        Console.WriteLine($"Rows in file: {totalRows:N0}");

        Console.WriteLine(
            $"Rejected: {unknownStudents + invalidGpa:N0} " +
            $"({unknownStudents} unknown student number, " +
            $"{invalidGpa} invalid GPA)"
        );

        Console.WriteLine($"Duplicates removed: {duplicates:N0}");

        Console.WriteLine($"Sent to database: {updates.Count:N0}");

        Console.WriteLine($"Updated in database: {updatedRows:N0}");
    }
}