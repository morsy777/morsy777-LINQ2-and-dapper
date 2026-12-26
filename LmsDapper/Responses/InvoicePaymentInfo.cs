namespace LmsDapper.Responses;

public record InvoicePaymentInfo(
    long Id,
    decimal TotalAmount,
    decimal PaidAmount,
    string InvoiceNumber
);