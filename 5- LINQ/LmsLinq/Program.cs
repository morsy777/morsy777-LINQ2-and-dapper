using LmsLinq.Data;
using LmsLinq.Models;
using LmsLinq.Responses;
using static System.Net.Mime.MediaTypeNames;
using static System.Net.WebRequestMethods;
using static System.Runtime.CompilerServices.RuntimeHelpers;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

#region Q1 : Q5
// Q1:
var AiCourses = db.CourseList
    .Where(c => c.Code.StartsWith("AI")
        && c.CreditHours >= 3 && c.IsActive
        && c.Modules.Any(m => m.IsPublished))
    .Select(c => new AiCourseResponse(
        c.Code,
        c.Title,
        c.CreditHours,
        c.Modules.Count
    ))
    .OrderByDescending(c => c.CreditHours)
    .ThenBy(c => c.Title);

//foreach (var aiCourse in AiCourses)
//{
//    Console.WriteLine($"{aiCourse.Code} | {aiCourse.Title} " +
//        $"| {aiCourse.CreditHours} | {aiCourse.PublishedModulesCount}");
//}


// Q2:
var instructors = db.InstructorList
    .SelectMany(i => i.SectionAssignments)
    .Where(sa => sa.Section.Term.TermCode == "2026-SPRING")
    .GroupBy(sa => new
    {
        sa.Instructor.User.FirstName,
        sa.Instructor.User.LastName,
        sa.Instructor.AcademicTitle
    })
    .Select(g => new InstructorDetailsResponse(
        g.Key.FirstName,
        g.Key.LastName,
        g.Key.AcademicTitle,
        g.Count(),
        g.Select(sa => sa.Section.CourseId).Distinct().Count()
    ))
    .OrderByDescending(x => x.SectionsCount);


//foreach (var instructor in instructors)
//{
//    Console.WriteLine($"{instructor.FirstName} {instructor.LastName} | " +
//        $"{instructor.AcademicTitle} | {instructor.SectionsCount} | {instructor.DifferentCoursesCount}");
//}


// Q3:
var departmentsReport = db.DepartmentList
    .SelectMany(department => department.Courses)
    .SelectMany(course => course.Sections)
    .SelectMany(section => section.Enrollments,
        (section, enrollment) => new
        {
            section.Term.TermCode,
            DepartmentCode = section.Course.Department.Code,
            enrollment.FinalScore
        }
    )
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .GroupBy(group => new
    {
        group.TermCode,
        group.DepartmentCode
    })
    .Where(group => group.Count() >= 50)
    .Select(group => new DepartmentReportResponse(
        group.Key.TermCode,
        group.Key.DepartmentCode,
        group.Count(),
        group.Average(enrollment => enrollment.FinalScore)
    ))
    .OrderBy(report => report.Term)
    .ThenByDescending(report => report.AverageScore);

//foreach (var department in departmentsReport)
//{
//    Console.WriteLine($"{department.Term} | {department.Department} | " +
//        $"{department.Graded} | {department.AverageScore:F2}");
//}


// Q4:
var outstandingStudents = db.StudentList
    .SelectMany(student => student.Invoices,
        (student, invoice) => new
        {
            student.StudentNumber,
            student.User.FirstName,
            student.User.LastName,
            OwedAmount = invoice.TotalAmount - invoice.PaidAmount
        }
    )
    .GroupBy(group => new
    {
        group.StudentNumber,
        group.FirstName,
        group.LastName,
    })
    .Select(group => new OutstandingStudentResponse(
        group.Key.StudentNumber,
        group.Key.FirstName,
        group.Key.LastName,
        group.Count(),
        group.Sum(owed => owed.OwedAmount)
    ))
    .Where(group => group.Owed > 15000m)
    .OrderByDescending(group => group.Owed);

//foreach (var outstandingStudent in outstandingStudents)
//{
//    Console.WriteLine($"{outstandingStudent.StudentNumber} | {outstandingStudent.FirstName} | " +
//        $"{outstandingStudent.LastName} | {outstandingStudent.InvoicesCount} | {outstandingStudent.Owed}");
//}


// Q5:
var invoicesPerTerm = db.AcademicTermList
    .GroupJoin(
        db.InvoiceList,
        term => term.Id,
        invoice => invoice.TermId,
        (term, invoices) => new
        {
            term,
            invoices
        }
    )
    .SelectMany(academicTerm =>
        academicTerm.invoices.DefaultIfEmpty(),
        (academicTerm, invoices) => new TermInvoicesResponse(
            academicTerm.term.TermCode,
            academicTerm.invoices.Count(),
            academicTerm.invoices.Sum(i => i.TotalAmount),
            academicTerm.invoices.Sum(i => i.PaidAmount)
        )
    );

//foreach (var invoice in invoicesPerTerm)
//{
//    Console.WriteLine($"{invoice.TermCode} | {invoice.Invoices} | {invoice.Billed} | {invoice.Collected} ");
//}
#endregion





#region Q6 : Q10
// Q6:

// Just, Self Join 
var failedEnrollments = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore < enrollment.Section.Course.PassingScore);

var passedEnrollments = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore);

var students = failedEnrollments.Join(
        passedEnrollments,
        failed => new
        {
            failed.StudentId,
            failed.Section.Course.Id
        },
        passed => new
        {
            passed.StudentId,
            passed.Section.Course.Id
        },
        (failed, passed) => new
        {
            failed,
            passed
        }
    )
    .Where(join => join.passed.Section.Term.StartDate > join.failed.Section.Term.StartDate)
    .Select(join => new StudentCourseRetakeResponse(
        join.passed.Student.StudentNumber,
        join.passed.Section.Course.Code,
        join.failed.Section.Term.TermCode,
        join.passed.Section.Term.TermCode,
        join.passed.FinalScore
    ));

//foreach (var student in students)
//{
//    Console.WriteLine($"{student.StudentNumber} | {student.CourseCode} | " +
//        $"{student.FailedIn} | {student.PassedIn} | {student.PassingScore}");
//}


// Q7:
var passedCourseCodes = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Student.StudentNumber == "S202000001" &&
        enrollment.FinalScore.HasValue &&
        enrollment.FinalScore.Value >=
            enrollment.Section.Course.PassingScore)
    .Select(enrollment => enrollment.Section.Course.Code)
    .Distinct();


var recommendedCourses = db.ProgramMembershipList
    .Where(membership => membership.Student.StudentNumber == "S202000001" && membership.IsActive)
    .SelectMany(membership => membership.Program.ProgramCourses)
    .Select(programCourse => new RecommendedProgramCoursesResponse(
        programCourse.RecommendedTerm,
        programCourse.Course.Code,
        programCourse.Course.Title
    ));

var recommendedPrograms = recommendedCourses.ExceptBy(
        passedCourseCodes,
        recommendedCourse => recommendedCourse.CourseCode
    );

//foreach (var program in recommendedPrograms)
//{
//    Console.WriteLine($"{program.RecommendedTerm} | {program.CourseCode} | {program.CourseTitle}");
//}


// Q8:
var busiestSection = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .OrderByDescending(section => section.Enrollments.Count)
    .Select(section => new
    {
        section.Id,
        section.SectionCode
    })
    .FirstOrDefault();

var sectionsStudents = db.EnrollmentList
    .Where(enrollment => busiestSection!.Id == enrollment.SectionId)
    .Select(enrollment => new
    {
        enrollment.Section.SectionCode,
        Role = enrollment.Student.User.UserRoles
            .Select(userRole => userRole.Role.Name)
            .FirstOrDefault(),
        enrollment.Student.User.Email
    });

var sectionsInstructors = db.SectionInstructorList
    .Where(instructor => busiestSection!.Id == instructor.SectionId)
    .Select(sectionsInstructor => new
    {
        sectionsInstructor.Section.SectionCode,
        Role = sectionsInstructor.Instructor.User.UserRoles
            .Select(userRole => userRole.Role.Name)
            .FirstOrDefault(),
        sectionsInstructor.Instructor.User.Email
    });

var results = sectionsStudents
    .UnionBy(
        sectionsInstructors,
        user => user.Email
    );

//foreach (var user in results)
//{
//    Console.WriteLine($"{user.SectionCode} | {user.Role} | {user.Email}");
//}



// Q9:
//var studentsNeverPassCoursePre = db.EnrollmentList
//    .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
//        && enrollment.Section.Course.Code.StartsWith("CS"))
//    .SelectMany(enrollment =>
//        enrollment.Section.Course.Prerequisites,
//        (enrollment, prerequisite) => new
//        {
//            enrollment,
//            prerequisite
//        }
//    )
//    .Where(item => !db.EnrollmentList
//        .Any(prevEnrollment => 
//            prevEnrollment.StudentId == item.enrollment.StudentId &&
//            prevEnrollment.Section.CourseId == item.prerequisite.PrerequisiteCourseId &&
//            prevEnrollment.FinalScore >= item.prerequisite.MinimumGradePercent)
//    )
//    .Select(item => new MissingPrerequisiteResponse(
//        item.enrollment.Student.StudentNumber,
//        item.enrollment.Section.Course.Code,
//        item.prerequisite.PrerequisiteCourse.Code,
//        item.prerequisite.MinimumGradePercent
//    ));


// Using lookup here provide better performance, because lookup search with O(1)
var enrollmentsLookup = db.EnrollmentList
    .ToLookup(e => (e.StudentId, e.Section.CourseId));

var studentsNeverPassCoursePre = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.Section.Course.Code.StartsWith("CS"))
    .SelectMany(enrollment =>
        enrollment.Section.Course.Prerequisites,
        (enrollment, prerequisite) => new
        {
            enrollment,
            prerequisite
        }
    )
    .Where(item => !enrollmentsLookup[
            (item.enrollment.StudentId, item.prerequisite.PrerequisiteCourseId)
        ].Any(previousEnrollment => previousEnrollment.FinalScore >= item.prerequisite.MinimumGradePercent)
    )
    .Select(item => new MissingPrerequisiteResponse(
        item.enrollment.Student.StudentNumber,
        item.enrollment.Section.Course.Code,
        item.prerequisite.PrerequisiteCourse.Code,
        item.prerequisite.MinimumGradePercent
    ))
    .Distinct();

//foreach (var student in studentsNeverPassCoursePre)
//{
//    Console.WriteLine($"{student.StudentNumber} | {student.CourseCode} | " +
//        $"{student.PrerequisiteCourseCode} | {student.MinimumGradePercent}");
//}

//Console.WriteLine(studentsNeverPassCoursePre.Count());


// Q10:
var sectionsCount = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING"
        && section.Enrollments
            .Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity) > section.Capacity)
    .ToDictionary(section => section,
        enrollmentsCount => enrollmentsCount.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity)
    )
    .OrderByDescending(pair => pair.Value - pair.Key.Capacity);

//foreach (var section in sectionsCount)
//{
//    Console.WriteLine($"{section.Key.SectionCode} | {section.Key.Course.Code} " +
//        $"| {section.Key.Capacity} | {section.Value} | {section.Value - section.Key.Capacity}");
//}
#endregion


#region Q11 : Q15

// Q11:
var gradeEnrollments = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.Section.Course.Code.StartsWith("CS")
        && enrollment.FinalGrade is not null);

var gradeDistribution = gradeEnrollments
    .GroupBy(group => group.FinalGrade)
    .Select(group => new GradeDistributionResponse(
        group.Key!,
        group.Count(),
        Math.Round((decimal)group.Count() / gradeEnrollments.Count() * 100, 1)
    ))
    .OrderBy(group => group.Grade);

//foreach (var grade in gradeDistribution)
//{
//    Console.WriteLine($"{grade.Grade} | {grade.Students} | {grade.Percent}%");
//}


// Q12:
var studyPathForEveryProgram = db.ProgramList
    .Where(program => program.IsActive)
    .Select(program => new StudyPathResponse(
        program.Code,
        program.Department.Courses
            .Select(course => course.Code)
            .Take(5)
            .Aggregate((current, next) => $"{current}, {next}")
    ))
    .OrderBy(result => result.ProgramCode);


//foreach (var path in studyPathForEveryProgram)
//{
//    Console.WriteLine($"{path.ProgramCode} | {path.StudyPath}");
//}



// Q13:
var courseSectionStatistics = db.CourseList
    .Where(course => course.Code.StartsWith("CS") 
        && course.Sections
            .Count(section => section.Term.TermCode == "2026-SPRING") > 1)
    .Select(course => new
    {
        course.Code,
        Sections = course.Sections
            .Where(section => section.Term.TermCode == "2026-SPRING")
    })
    .Select(course =>
    {
        var busiestSection = course.Sections.MaxBy(section => section.Enrollments.Count)!;
        var quietestSection = course.Sections.MinBy(section => section.Enrollments.Count)!;

        return new CourseSectionStatisticsResponse(
            course.Code,

            busiestSection.SectionCode,
            busiestSection.Enrollments.Count,

            quietestSection.SectionCode,
            quietestSection.Enrollments.Count
        );
    });


//foreach (var course in courseSectionStatistics)
//{
//    Console.WriteLine($"{course.CourseCode} | {course.BusiestSection} | {course.BusiestSectionStudentsCount} " +
//        $"| {course.QuietestSection} | {course.QuietestSectionStudentsCount}");
//}


// Q14:
var enrolledCsStudents = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Course.Code == "CS101"
        && enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.EnrollmentStatus.Code == "ENROLLED")
    .OrderBy(enrollment => enrollment.Student.User.LastName)
    .ThenBy(enrollment => enrollment.Student.User.FirstName)
    .Select(enrollment => enrollment.Student.StudentNumber)
    .Chunk(40);

var csExamHallSeats = enrolledCsStudents
    .Select((hall, index) => new ExamHallSeatingResponse(
        index + 1,
        hall.Length,
        hall.FirstOrDefault()!,
        hall.LastOrDefault()!
    ));

//foreach (var hall in csExamHallSeats)
//{
//    Console.WriteLine($"Hall {hall.HallNumber} | {hall.StudentsCount} " +
//        $"| {hall.FirstStudentNumber} | {hall.LastStudentNumber}");
//}


// Q15:
int pageSize = 10, pageNumber = 3;

var studentsLeadboard = db.StudentList
    .Select(student => new
    {
        student.StudentNumber,
        FullName = student.User.FirstName + " " + student.User.LastName,
        student.CurrentGpa
    })
    .OrderByDescending(student => student.CurrentGpa)
    .ThenBy(student => student.StudentNumber)
    .Index()
    .Select(student => new StudentsLeaderboardResponse(
        student.Index + 1,
        student.Item.StudentNumber,
        student.Item.FullName,
        student.Item.CurrentGpa
    ))
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize);

//foreach (var student in studentsLeadboard)
//{
//    Console.WriteLine($"{student.Rank} | {student.StudentNumber} | {student.FullName} | {student.Gpa}");
//}

#endregion


#region Q16 : Q20

// Q16:

var termAverages = db.EnrollmentList
    .Where(enrollment => enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => new
    {
        CourseCode = enrollment.Section.Course.Code,
        enrollment.Section.Term.TermCode
    })
    .Select(group => new
    {
        group.Key.CourseCode,
        group.Key.TermCode,
        Average = group.Average(enrollment => enrollment.FinalScore)
    })
    .OrderBy(item => item.TermCode);


//var result = termAverages
//    .Take(termAverages.Count() - 1)
//    .Zip(termAverages.TakeLast(termAverages.Count() - 1));

var result = termAverages
    .AsEnumerable()
    .GroupBy(item => item.CourseCode)
    .SelectMany(courseGroup =>
    {
        var orderedTerms = courseGroup
            .OrderBy(item => item.TermCode);

        return orderedTerms
            .TakeLast(orderedTerms.Count() - 1)
            .Zip(orderedTerms.Take(orderedTerms.Count() - 1));
    });

//foreach (var (lastTerm, currentTerm) in result)
//{
//    Console.WriteLine($"{currentTerm.CourseCode} {currentTerm.TermCode} " +
//        $"{currentTerm.Average:F2} {currentTerm.Average - lastTerm.Average:F2}");
//}


// Q17:
var studentsPaiedWithWallet = db.StudentList
    .SelectMany(student =>
        student.Invoices,
        (student, invoice) => new
        {
            student,
            invoice
        }
    )
    .SelectMany(item =>
        item.invoice.Payments,
        (item, payment) => new
        {
            item.student,
            payment
        }
    )
    .Where(item => item.payment.PaymentMethod.Code == "WALLET")
    .Select(item => item.student.Id)
    .Distinct()
    .ToHashSet();

var studentsInvoicess = db.StudentList
    .Where(student => studentsPaiedWithWallet.Contains(student.Id)
        && student.Invoices.Any(invoice => invoice.PaidAmount < invoice.TotalAmount))
    .Select(student => new
        {
            student.StudentNumber,
            FullName = student.User.FirstName + " " + student.User.LastName,
            Invoices = student.Invoices.Count(invoice => invoice.PaidAmount < invoice.TotalAmount),
            Remaining = student.Invoices
            .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
            .Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
        }
    )
    .OrderByDescending(result => result.Remaining);

//foreach (var item in studentsInvoicess)
//{
//    Console.WriteLine(item);
//}


// Q18:
var studentsAtRisk = db.EnrollmentList
    .Select(enrollment => new StudentsAtRiskResponse(
        enrollment.Student.StudentNumber,
        enrollment.Section.Course.Code,
        enrollment.EnrollmentStatus.Code,
        enrollment.EnrolledAtUtc
    ))
    .OrderByDescending(student => student.EnrolledAtUtc)
    .DistinctBy(student => student.StudentNumber)
    .Where(student => student.EnrollmentStatusCode == "DROPPED"
        || student.EnrollmentStatusCode == "WITHDRAWN");


//foreach (var student in studentsAtRisk)
//{
//    Console.WriteLine($"{student.StudentNumber} | {student.CourseCode} | " +
//        $"{student.EnrollmentStatusCode} | {student.EnrolledAtUtc:yyyy-MM-dd}");
//}

//Console.WriteLine(studentsAtRisk.Count());


// Q19:
var topHardersQuestions = db.QuestionList
    .Where(question => question.AttemptAnswers.Count >= 50)
    .Select(question => new HardestQuestionResponse(
        question.Id,
        question.Prompt.Substring(0, 30),
        question.AttemptAnswers.Count,
        Math.Round(
            question.AttemptAnswers.Count(answer => answer.SelectedChoice!.IsCorrect) * 100.0 /
            question.AttemptAnswers.Count , 1)
    ))
    .OrderBy(result => result.CorrectPercentage)
    .Take(10);

//foreach (var question in topHardersQuestions)
//{
//    Console.WriteLine($"{question.Id} | {question.Prompt} | " +
//        $"{question.Answers} | {question.CorrectPercentage}");
//}


// Q20:
var programs = db.EnrollmentList
    .Where(enrollment => enrollment.ProgramMembership.IsActive)
    .Where(enrollment => enrollment.ProgramMembership.Program.ProgramCourses
        .Any(programCourse =>
            programCourse.IsRequired &&
            programCourse.RecommendedTerm == 1))
    .Where(enrollment => enrollment.ProgramMembership.Program.ProgramCourses
        .Where(programCourse =>
            programCourse.IsRequired &&
            programCourse.RecommendedTerm == 1)
        .All(programCourse =>
            db.EnrollmentList.Any(studentEnrollment =>
                studentEnrollment.Student.Id == enrollment.Student.Id
                && studentEnrollment.Section.Course.Id == programCourse.CourseId
                && studentEnrollment.FinalScore.HasValue
                && studentEnrollment.FinalScore.Value >= programCourse.Course.PassingScore)))
    .Select(enrollment => new
    {
        enrollment.ProgramMembership.Program.Code,
        enrollment.Student.StudentNumber,
        FullName = enrollment.Student.User.FirstName + " " +
                   enrollment.Student.User.LastName,
        FirstTermCourses = enrollment.ProgramMembership.Program.ProgramCourses
            .Where(programCourse =>
                programCourse.IsRequired &&
                programCourse.RecommendedTerm == 1 &&
                db.EnrollmentList.Any(studentEnrollment =>
                    studentEnrollment.Student.Id == enrollment.Student.Id
                    && studentEnrollment.Section.Course.Id == programCourse.CourseId
                    && studentEnrollment.FinalScore.HasValue
                    && studentEnrollment.FinalScore.Value >= programCourse.Course.PassingScore))
            .Count()
    })
    .Distinct();

foreach (var item in programs)
{
    Console.WriteLine(item);
}

#endregion