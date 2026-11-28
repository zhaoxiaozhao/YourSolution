using Shouldly;
using YourSolution.Billing.Application.Commands.VoidInvoice;
using YourSolution.Billing.Application.UnitTests.Fakes;
using YourSolution.Billing.Domain;
using YourSolution.BuildingBlocks.Application.Exceptions;

namespace YourSolution.Billing.Application.UnitTests.Commands;

public sealed class VoidInvoiceCommandHandlerTests
{
    private readonly FakeInvoiceRepository _repository = new();
    private readonly FakeInvoiceUnitOfWork _unitOfWork = new();

    private VoidInvoiceCommandHandler CreateHandler() => new(_repository, _unitOfWork);

    [Fact]
    public async Task Handle_WithExistingInvoice_VoidsAndSaves()
    {
        var invoice = Invoice.Issue(Guid.NewGuid(), "李四", 88m, "CNY");
        _repository.Invoices[invoice.Id] = invoice;

        var result = await CreateHandler().Handle(new VoidInvoiceCommand(invoice.Id), CancellationToken.None);

        result.ShouldBeTrue();
        invoice.Status.ShouldBe(InvoiceStatus.Voided);
        _unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WithUnknownInvoice_ThrowsNotFoundException()
    {
        await Should.ThrowAsync<NotFoundException>(
            async () => await CreateHandler().Handle(new VoidInvoiceCommand(Guid.NewGuid()), CancellationToken.None));
    }
}
