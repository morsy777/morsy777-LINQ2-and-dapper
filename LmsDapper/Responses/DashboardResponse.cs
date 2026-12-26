namespace LmsDapper.Responses;

public record DashboardResponse(
    int ActiveStudents,
    int OpenSections,
    int UnpaidInvoices
);