using Dapper;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using LmsDapper;
using LmsDapper.Models;
using LmsDapper.Models.Academic;
using LmsDapper.Requests;
using LmsDapper.Responses;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;
using ClosedXML.Excel;
using System.Data;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();


string connectionString = configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Missing Connection String");

using var connection = new SqlConnection(connectionString);


// D01:
//string? code = "CS";
//string? title = "data";
//int? CreditHours = 3;

//int pageNumber = 1, pageSize = 10;


string? code = null;
string? title = null;
int? CreditHours = null;

int pageNumber = 2, pageSize = 10;

var sql = """
    SELECT C.Code, C.Title, C.CreditHours, D.Code AS DepartmentCode
    FROM [academic].[Courses] AS C
    INNER JOIN [academic].[Departments] AS D
    ON C.DepartmentId = D.Id
    WHERE 1 = 1
    
    """;

var parameters = new DynamicParameters();

if(!string.IsNullOrWhiteSpace(code))
{
    sql += " AND C.Code LIKE @Code";
    parameters.Add("Code", $"{code}%");

}

if (!string.IsNullOrWhiteSpace(title))
{
    sql += " AND C.Title LIKE @Title";
    parameters.Add("Title", $"%{title}%");
}

if (CreditHours.HasValue)
{
    sql += " AND C.CreditHours >= @CreditHours ";
    parameters.Add("CreditHours", CreditHours.Value);
}

sql += """ 
    ORDER BY C.Title, C.Code 
    OFFSET @Offset ROWS 
    FETCH NEXT @PageSize ROWS ONLY
    """;
parameters.Add("Offset", (pageNumber - 1) * pageSize);
parameters.Add("PageSize", pageSize);

var courses = await connection.QueryAsync<CourseResponse>(
    sql, 
    parameters);

//foreach (var course in courses)
//{
//    Console.WriteLine($"{pageNumber} | {course.Code} | {course.Title} " +
//        $"| {course.CreditHours} | {course.DepartmentCode}");
//}



// D02:
string userSql = """
    SELECT [Id], [FirstName], [Status], [LastLoginAtUtc]
    FROM [identity].[Users]
    WHERE [Email] = @Email
    """;

//var user = await connection.QuerySingleOrDefaultAsync<UserSearchResponse>(
//    userSql, 
//    new { Email = "ghost@simulation.academy" });

var user = await connection.QuerySingleOrDefaultAsync<UserSearchResponse>(
    userSql,
    new { Email = "it.admin@northbridge.edu" });

//if (user is not null)
//{
//    Console.WriteLine($"welcome <{user.FirstName}>");
//}
//else
//{
//    Console.WriteLine("wrong e-mail or password");
//}

/// I used SingleOrDefault to ensure that just exist one user with this email, if there is more than one, then there is a bug
/// while when using FirstOrDefault there is a huge difference, because it returns null when there is no matching rows and it 
/// returns the first matched row if there is more than one match, in current case user's email should not be duplicated.



// D03:
var addCourseSql = """
    IF EXISTS (
        SELECT 1
        FROM [academic].[Courses]
        WHERE Code = @Code
    )
    BEGIN
        SELECT -Id
        FROM [academic].[Courses]
        WHERE Code = @Code;
    END
    ELSE
    BEGIN
        INSERT INTO [academic].[Courses]
            ([DepartmentId], [Code], [Title], [CreditHours])
        OUTPUT INSERTED.Id
        VALUES
            (@DepartmentId, @Code, @Title, @CreditHours);
    END
    """;

var addCourseRequest = new CourseRequest(
    DepartmentId: 1,
    Code: "CS999",
    Title: "Cloud Security",
    CreditHours: 3
);

var courseId = await connection.ExecuteScalarAsync<int>(
    addCourseSql,
    addCourseRequest
);

var courseAlreadyExists = courseId < 0;
courseId = Math.Abs(courseId);

if (courseAlreadyExists)
{
    //Console.WriteLine($"second | create | {addCourseRequest.Code} already exists (Id <{courseId}>)");
}
else
{
    //Console.WriteLine($"first | create | created {addCourseRequest.Code}, Id <{courseId}>");
}


var updateCourseRequest = new CourseRequest(
    DepartmentId: 1,
    Code: "CS999",
    Title: "Cloud Security Engineering",
    CreditHours: 4
);

var updateCourseSql = """
    UPDATE [academic].[Courses]
    SET
        [Title] = @Title,
        [CreditHours] = @CreditHours
    WHERE
        [Code] = @Code;
    """;

var affectedRows = await connection.ExecuteAsync(
    updateCourseSql,
    updateCourseRequest
);

var run = courseAlreadyExists ? "second" : "first";

if (affectedRows == 0)
{
    //Console.WriteLine($"{run} | update | 0 rows updated: already up to date");
}
else
{
    //Console.WriteLine($"{run} | update | {affectedRows} row updated");
}

var getCourseSql = """
    SELECT
        [Code],
        [Title],
        [CreditHours]
    FROM [academic].[Courses]
    WHERE [Code] = @Code;
    """;

var course = await connection.QuerySingleAsync<NewCourseResponse>(
    getCourseSql,
    new { updateCourseRequest.Code }
);

//Console.WriteLine($"{run} | verify | {course.Code} | {course.Title} | {course.CreditHours} h");



// D04:

var termId = await connection.ExecuteScalarAsync<int>(
    """
        SELECT TOP (1) Id
        FROM [delivery].[AcademicTerms]
        WHERE Status = @Status
        ORDER BY StartDate DESC
    """,
    new { Status = 1 });

var dashboardSql = """
    SELECT
    (
        SELECT COUNT(DISTINCT E.StudentId)
        FROM [delivery].[Enrollments] AS E
        WHERE E.SectionId IN
        (
            SELECT S.Id
            FROM [delivery].[Sections] AS S
            WHERE S.TermId = @TermId
        )
    ) AS [ActiveStudents],

    (
        SELECT COUNT(*)
        FROM [delivery].[Sections] AS S
        WHERE S.TermId = @TermId
    ) AS [OpenSections],

    (
        SELECT COUNT(*)
        FROM [finance].[Invoices] AS I
        WHERE I.PaidAmount < I.TotalAmount
        AND I.TermId = @TermId
    ) AS [UnpaidInvoices];
    """;

var dashboard = await connection.QuerySingleAsync<DashboardResponse>(
    dashboardSql,
    new { Status = 1, TermId = termId }
);

//Console.WriteLine($"{dashboard.ActiveStudents} | {dashboard.OpenSections} | {dashboard.UnpaidInvoices}");


// D05:
var stopwatch = Stopwatch.StartNew();

/// The problem in this code is the N + 1 problem due to the queries in foreach
var currentTermId = await connection.ExecuteScalarAsync<int>(
    """
        SELECT TOP (1) Id
        FROM [delivery].[AcademicTerms]
        WHERE Status = @Status
        ORDER BY StartDate DESC
    """,
    new { Status = 1 });


var sections = await connection.QueryAsync<Section>(
    "SELECT * FROM delivery.Sections WHERE TermId = @TermId",
        new { TermId = currentTermId });


foreach (var section in sections)
{
    var sectionCourse = await connection.QueryFirstAsync<Course>(
    "SELECT * FROM academic.Courses WHERE Id = @Id",
    new { Id = section.CourseId });

    var students = await connection.ExecuteScalarAsync<int>(
    "SELECT COUNT(*) FROM delivery.Enrollments WHERE SectionId = @Id",
    new { Id = section.Id });

    //Console.WriteLine($"{section.SectionCode} | {sectionCourse.Code} | {sectionCourse.Title} | {students}");
}

stopwatch.Stop();

//Console.WriteLine($"Old Execution Time: {stopwatch.ElapsedMilliseconds} ms");

//Console.WriteLine("----------------------------------------------------");
// Optimization
var optimizedStopwatch = Stopwatch.StartNew();
var optimizedCurrentTermId = await connection.ExecuteScalarAsync<int>(
    """
        SELECT TOP (1) Id
        FROM [delivery].[AcademicTerms]
        WHERE Status = @Status
        ORDER BY StartDate DESC
    """,
    new { Status = 1 });

var optimizedQuery = """
        SELECT
        S.SectionCode,
        C.Code,
        C.Title,
        (
            SELECT COUNT(*)
            FROM delivery.Enrollments AS E
            WHERE E.SectionId = S.Id
        ) AS StudentsCount
        FROM delivery.Sections AS S
        INNER JOIN academic.Courses AS C
            ON C.Id = S.CourseId
        WHERE S.TermId = @TermId;
    """;

var optimizedSections = await connection.QueryAsync<SectionResponse>(
    optimizedQuery,
    new { TermId = optimizedCurrentTermId }
);

foreach (var section in optimizedSections)
{
    //Console.WriteLine($"{section.SectionCode} | {section.Code} | {section.Title} | {section.StudentsCount}");
}



optimizedStopwatch.Stop();
//Console.WriteLine($"New Execution Time: {stopwatch.ElapsedMilliseconds} ms");


// Q06:

var sectionCoursesQuery = """
        SELECT
        S.SectionCode,
        C.Id,
        C.Title
        FROM delivery.Sections AS S
        INNER JOIN academic.Courses AS C
        ON C.Id = S.CourseId
        WHERE S.TermId = @TermId;
    """;

/// Based on the splitOn, Dapper will know the course columns
/// will starts after the second Id in the result table.
var sectionCourses = await connection.QueryAsync<Section, Course, Section>(
    sectionCoursesQuery,
    (section, course) =>
    {
        section.Course = course;
        return section;
    },
    new { TermId = currentTermId }, // I already define currentTermId in D04
    splitOn: "Id"
);

foreach (var section in sectionCourses)
{
    //Console.WriteLine($"{section.SectionCode} | {section.Course.Title}");
}



// D07:
var studentInvoicesQuery = """
        SELECT TOP(10)
    	I.[InvoiceNumber],
        I.[TotalAmount],
    	I.[PaidAmount],
    	SP.[Id],
    	SP.[StudentNumber],
    	U.[Id],
    	U.[FirstName],
    	U.[LastName],
        U.[Email]
        FROM [finance].[Invoices] AS I
        INNER JOIN [identity].[StudentProfiles] AS SP
            ON SP.[Id] = I.[StudentId]
        INNER JOIN [identity].[Users] AS U
            ON U.[Id] = SP.[UserId]
        WHERE I.[TermId] = @TermId AND I.[PaidAmount] < I.[TotalAmount] 
        ORDER BY (I.[TotalAmount] - I.[PaidAmount]) DESC
    """;

var studentInvoices = await connection.QueryAsync<Invoice, StudentProfile, User, Invoice>(
    studentInvoicesQuery,
    (invoice, student, user) =>
    {
        invoice.Student = student;
        invoice.Student.User = user;
        return invoice;
    },
    new { TermId = currentTermId },
    splitOn: "Id,Id"
);

foreach (var invoice in studentInvoices)
{
    //Console.WriteLine($"{invoice.InvoiceNumber} | {invoice.Student.StudentNumber} | " +
    //    $"{invoice.Student.User.FirstName} {invoice.Student.User.LastName} | " +
    //    $"{invoice.Student.User.Email} | {invoice.TotalAmount - invoice.PaidAmount}");
}



//// D08:
//await connection.OpenAsync();

////decimal amount = 500m;
////decimal amount = 0m;
//decimal amount = 2250m;


//if (amount <= 0)
//{
//    Console.WriteLine("rejected: amount must be more than 0");
//    return;
//}

//var oldestInvoiceQuery = """
//    SELECT TOP (1)
//        Id,
//        TotalAmount,
//        PaidAmount,
//        InvoiceNumber
//    FROM finance.Invoices
//    WHERE PaidAmount < TotalAmount
//    ORDER BY CreatedAtUtc ASC
//    """;

//var oldestInvoice = await connection.QueryFirstOrDefaultAsync<InvoicePaymentInfo>(
//    oldestInvoiceQuery);

////if (oldestInvoice is null) return;

//using var transaction = await connection.BeginTransactionAsync();

//try
//{
//    var paymentId = await connection.ExecuteScalarAsync<int>(
//        """
//        INSERT INTO finance.Payments
//            (InvoiceId, Amount, CreatedAtUtc, PaymentMethodId, CreatedByUserId)
//        OUTPUT INSERTED.Id
//        VALUES
//            (@InvoiceId, @Amount, @CreatedAtUtc, @PaymentMethodId, @CreatedByUserId)
//        """,
//        new
//        {
//            InvoiceId = oldestInvoice!.Id,
//            Amount = amount,
//            CreatedAtUtc = DateTime.UtcNow,
//            PaymentMethodId = 1,
//            CreatedByUserId = 1
//        },
//        transaction
//    );

//    var rowsAffected = await connection.ExecuteAsync(
//        """
//        UPDATE finance.Invoices
//        SET PaidAmount = PaidAmount + @Amount
//        WHERE Id = @Id
//          AND TotalAmount - PaidAmount >= @Amount
//        """,
//        new
//        {
//            oldestInvoice.Id,
//            Amount = amount
//        },
//        transaction
//    );

//    if (rowsAffected == 0)
//    {
//        await transaction.RollbackAsync();

//        var paymentCount = await connection.ExecuteScalarAsync<int>(
//            """
//            SELECT COUNT(*)
//            FROM finance.Payments
//            WHERE InvoiceId = @InvoiceId
//            """,
//            new { InvoiceId = oldestInvoice.Id }
//        );

//        //Console.WriteLine($"Rollback | Invoice: {oldestInvoice.Id} | Payments saved: {paymentCount}");

//        //Console.WriteLine("rolled back: payment is more than the remaining amount");

//        return;
//    }

//    var remainingAmount =
//        oldestInvoice.TotalAmount - oldestInvoice.PaidAmount - amount;

//    if (remainingAmount == 0)
//    {
//        await connection.ExecuteAsync(
//            """
//            UPDATE finance.Invoices
//            SET Status = @PaidStatus
//            WHERE Id = @Id
//            """,
//            new
//            {
//                Id = oldestInvoice.Id,
//                PaidStatus = 2
//            },
//            transaction
//        );

//        //Console.WriteLine($"payment {paymentId} recorded, invoice {oldestInvoice.InvoiceNumber} is fully paid");
//    }
//    else
//    {
//        //Console.WriteLine($"payment {paymentId} recorded, remaining {remainingAmount} EGP");
//    }

//    await transaction.CommitAsync();
//}
//catch
//{
//    await transaction.RollbackAsync();
//    throw;
//}




// D09:

var termStatsQuery = """
        SELECT 
    	A.[TermCode] AS [Term],
    	SUM(CASE WHEN ES.[Code] = @Enrolled  THEN 1 ELSE 0 END) AS [Enrolled],
    	SUM(CASE WHEN ES.[Code] = @Completed THEN 1 ELSE 0 END) AS [Completed],
    	SUM(CASE WHEN ES.[Code] = @Failed THEN 1 ELSE 0 END) AS [Failed],
    	AVG(E.[FinalScore]) AS [AverageScore]
        FROM [delivery].[Enrollments] AS E
        INNER JOIN [ref].[EnrollmentStatuses] AS ES
    	    ON E.EnrollmentStatusId = ES.[Id]
        INNER JOIN [delivery].[Sections] AS S
    	    ON E.[SectionId] = S.Id
        INNER JOIN [academic].[Courses] AS C
    	    ON C.Id = S.CourseId
        INNER JOIN [delivery].[AcademicTerms] AS A
    	    ON S.[TermId] = A. [Id]
        WHERE C.Code = @Code AND E.[FinalScore] IS NOT NULL
        GROUP BY A.[TermCode]
        HAVING COUNT(*) >= @MinEnrollmentCount
    """;

// Code = CS101, MinEnrollmentCount = 20, Enrolled = ENROLLED, Completed = COMPLETED, Failed = FAILED

var termStats = await connection.QueryAsync<TermStats>(
    termStatsQuery,
    new
    {
        Enrolled = "ENROLLED",
        Completed = "COMPLETED",
        Failed = "FAILED",
        Code = "CS101",
        MinEnrollmentCount = 20
    }
);

//foreach (var term in termStats)
//{
//    Console.WriteLine($"{term.Term} | {term.Enrolled} | {term.Completed} | {term.Failed} | {term.AverageScore}");
//}


// D10:
string[] codes = ["CS999", "OLD101", "OLD102"];

string sqlCodes = """
    UPDATE [academic].[Courses]
    SET IsActive = 0
    WHERE Code IN @Codes AND IsActive = 1;
    """;

var first = await connection.ExecuteAsync(sqlCodes, new { Codes = codes });
//Console.WriteLine($"{first} course retired");

var second = await connection.ExecuteAsync(sqlCodes, new { Codes = codes });
//Console.WriteLine($"{second} course retired");

/// 1 course retired
/// 0 course retired
/// 


#region Part C
// B01
await B01.RunAsync(connectionString);


#endregion