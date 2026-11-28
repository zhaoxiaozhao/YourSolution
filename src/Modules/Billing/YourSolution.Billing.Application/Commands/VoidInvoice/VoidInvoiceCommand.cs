using Mediator;

namespace YourSolution.Billing.Application.Commands.VoidInvoice;

public sealed record VoidInvoiceCommand(Guid InvoiceId) : IRequest<bool>;
