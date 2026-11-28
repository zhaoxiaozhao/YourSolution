using Mediator;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Domain;
using YourSolution.BuildingBlocks.Application.Exceptions;

namespace YourSolution.Billing.Application.Commands.VoidInvoice;

public sealed class VoidInvoiceCommandHandler(
    IInvoiceRepository invoices,
    IInvoiceUnitOfWork unitOfWork)
    : IRequestHandler<VoidInvoiceCommand, bool>
{
    public async ValueTask<bool> Handle(VoidInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await invoices.GetByIdAsync(request.InvoiceId, cancellationToken)
                      ?? throw new NotFoundException("发票", request.InvoiceId);

        invoice.Void();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
