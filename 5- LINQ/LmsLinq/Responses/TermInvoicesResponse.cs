namespace LmsLinq.Responses;

public record TermInvoicesResponse(
    string TermCode,
    int Invoices,
    decimal Billed,
    decimal Collected
);