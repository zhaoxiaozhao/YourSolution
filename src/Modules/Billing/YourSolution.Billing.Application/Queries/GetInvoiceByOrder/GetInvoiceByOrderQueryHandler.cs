using Mediator;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Contracts;

namespace YourSolution.Billing.Application.Queries.GetInvoiceByOrder;

public sealed class GetInvoiceByOrderQueryHandler(IInvoiceReadRepository readRepository)
    : IRequestHandler<GetInvoiceByOrderQuery, InvoiceSummary?>
{
    public ValueTask<InvoiceSummary?> Handle(GetInvoiceByOrderQuery request, CancellationToken cancellationToken)
        => new(readRepository.GetByOrderIdAsync(request.OrderId, cancellationToken));
}
