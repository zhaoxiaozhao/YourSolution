using Mediator;
using YourSolution.Billing.Contracts;

namespace YourSolution.Billing.Application.Queries.GetInvoice;

public sealed record GetInvoiceQuery(Guid InvoiceId) : IRequest<InvoiceSummary?>;
