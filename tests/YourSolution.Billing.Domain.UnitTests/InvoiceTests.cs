using Shouldly;
using YourSolution.Billing.Domain;
using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.Billing.Domain.UnitTests;

public sealed class InvoiceTests
{
    [Fact]
    public void Issue_WithValidData_IsIssued()
    {
        var invoice = Invoice.Issue(Guid.NewGuid(), "张三", 199.50m, "cny");

        invoice.Status.ShouldBe(InvoiceStatus.Issued);
        invoice.Amount.Amount.ShouldBe(199.50m);
        invoice.Amount.Currency.ShouldBe("CNY");
        invoice.VoidedAt.ShouldBeNull();
    }

    [Fact]
    public void Issue_WithEmptyOrderId_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Invoice.Issue(Guid.Empty, "张三", 10m, "CNY"));
    }

    [Fact]
    public void Issue_WithNegativeAmount_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Invoice.Issue(Guid.NewGuid(), "张三", -1m, "CNY"));
    }

    [Fact]
    public void Void_ChangesStatusAndSetsVoidedAt()
    {
        var invoice = Invoice.Issue(Guid.NewGuid(), "张三", 10m, "CNY");

        invoice.Void();

        invoice.Status.ShouldBe(InvoiceStatus.Voided);
        invoice.VoidedAt.ShouldNotBeNull();
    }

    [Fact]
    public void Void_Twice_ThrowsDomainException()
    {
        var invoice = Invoice.Issue(Guid.NewGuid(), "张三", 10m, "CNY");
        invoice.Void();

        Should.Throw<DomainException>(invoice.Void).Message.ShouldContain("不能重复作废");
    }
}
