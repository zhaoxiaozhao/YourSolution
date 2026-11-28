using Mediator;
using YourSolution.Billing.Contracts;

namespace YourSolution.Billing.Application.Queries.GetInvoiceByOrder;

public sealed record GetInvoiceByOrderQuery(Guid OrderId) : IRequest<InvoiceSummary?>;
