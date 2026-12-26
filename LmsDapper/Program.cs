using Dapper;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Wordprocessing;
using LmsDapper.Requests;
using LmsDapper.Responses;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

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
