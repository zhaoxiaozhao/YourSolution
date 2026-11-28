using FluentValidation;

namespace YourSolution.Billing.Application.Commands.VoidInvoice;

public sealed class VoidInvoiceCommandValidator : AbstractValidator<VoidInvoiceCommand>
{
    public VoidInvoiceCommandValidator()
    {
        RuleFor(command => command.InvoiceId)
            .NotEmpty().WithMessage("发票标识不能为空。");
    }
}
