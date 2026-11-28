using Mediator;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Contracts;

namespace YourSolution.Billing.Application.Queries.GetInvoice;

public sealed class GetInvoiceQueryHandler(IInvoiceReadRepository readRepository)
    : IRequestHandler<GetInvoiceQuery, InvoiceSummary?>
{
    public ValueTask<InvoiceSummary?> Handle(GetInvoiceQuery request, CancellationToken cancellationToken)
        => new(readRepository.GetByIdAsync(request.InvoiceId, cancellationToken));
}
