using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);

        builder.Property(order => order.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(order => order.OrderNo)
            .HasColumnName("order_no")
            .HasMaxLength(20)
            .IsRequired();

        // 幂等兜底：订单号全局唯一
        builder.HasIndex(order => order.OrderNo)
            .IsUnique()
            .HasDatabaseName("ux_orders_order_no");

        builder.Property(order => order.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(order => order.MerchantId)
            .HasColumnName("merchant_id")
            .IsRequired();

        builder.Property(order => order.Status)
            .HasConversion(
                status => status.ToCode(),
                code => OrderStatusCodes.FromCode(code))
            .HasColumnName("status")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(order => order.Note)
            .HasColumnName("note")
            .HasMaxLength(200);

        builder.Property(order => order.Currency)
            .HasColumnName("currency")
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(order => order.PackingFeeAmount)
            .HasColumnName("packing_fee")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(order => order.DeliveryFeeAmount)
            .HasColumnName("delivery_fee")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(order => order.DiscountTotalAmount)
            .HasColumnName("discount_total")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(order => order.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.OwnsOne(order => order.Delivery, delivery =>
        {
            delivery.Property(info => info.ReceiverName)
                .HasColumnName("receiver_name")
                .HasMaxLength(50)
                .IsRequired();

            delivery.Property(info => info.Phone)
                .HasColumnName("receiver_phone")
                .HasMaxLength(20)
                .IsRequired();

            delivery.Property(info => info.Address)
                .HasColumnName("receiver_address")
                .HasMaxLength(200)
                .IsRequired();
        });

        builder.Ignore(order => order.ItemsTotal);
        builder.Ignore(order => order.PackingFee);
        builder.Ignore(order => order.DeliveryFee);
        builder.Ignore(order => order.DiscountTotal);
        builder.Ignore(order => order.TotalAmount);
        // 折扣明细留待活动上下文落地时建表；本期只存 discount_total 快照列。
        builder.Ignore(order => order.Discounts);

        builder.OwnsMany(order => order.Items, items =>
        {
            items.ToTable("order_items");
            items.WithOwner().HasForeignKey("order_id");
            items.HasKey(item => item.Id);

            items.Property(item => item.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            items.Property(item => item.MerchantId)
                .HasColumnName("merchant_id")
                .IsRequired();

            items.Property(item => item.ProductId)
                .HasColumnName("product_id")
                .IsRequired();

            items.Property(item => item.ProductName)
                .HasColumnName("product_name")
                .HasMaxLength(100)
                .IsRequired();

            items.Property(item => item.Quantity)
                .HasColumnName("quantity")
                .IsRequired();

            items.OwnsOne(item => item.UnitPrice, price =>
            {
                price.Property(money => money.Amount)
                    .HasColumnName("unit_price")
                    .HasPrecision(18, 2)
                    .IsRequired();

                price.Property(money => money.Currency)
                    .HasColumnName("unit_price_currency")
                    .HasMaxLength(3)
                    .IsRequired();
            });

            items.Ignore(item => item.LineTotal);
        });

        builder.Navigation(order => order.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
