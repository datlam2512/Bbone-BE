using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Application;

public sealed class CommerceService(
    IBboneDb database,
    IActor actor,
    ApplicationOperations operations,
    TimeProvider timeProvider,
    BusinessPolicyService policies,
    IExternalPayments provider
)
{
    DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public Task<object> MergeCartAsync(CartMergeItem[] items, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync<object>(
        "cart-merge",
        key,
        items,
        async () =>
        {
            Guard.Against(items.Length > 100, "CART_LIMIT", "Tối đa 100 dòng giỏ hàng.");
            var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
            user.UpdatedAt = Now;
            var changes = new List<object>();
            foreach (var group in items.GroupBy(x => x.ProductId).OrderBy(x => x.Key))
            {
                foreach (var x in group)
                {
                    Guard.Quantity(x.Quantity);
                }

                var incoming = group.Sum(x => x.Quantity);
                var product = await database.Products.FindAsync([group.Key], cancellationToken);
                if (product == null || !product.Active || !product.Published)
                {
                    changes.Add(new
                        {
                            productId = group.Key,
                            quantity = 0,
                            reason = "Unavailable"
                        });
                    continue;
                }

                var cartItem = await database.CartItems.SingleOrDefaultAsync(cartItem => cartItem.UserId == actor.UserId && cartItem.ProductId == product.Id, cancellationToken);
                var desired = checked((cartItem?.Quantity ?? 0) + incoming);
                var final = Math.Min(Math.Min(desired, 1000), product.OnHand - product.Reserved);
                if (final > 0)
                {
                    if (cartItem == null)
                    {
                        cartItem = new CartItem
                        {
                            UserId = actor.UserId,
                            ProductId = product.Id
                        };
                        database.CartItems.Add(cartItem);
                    }

                    cartItem.Quantity = final;
                }

                changes.Add(new
                    {
                        productId = group.Key,
                        quantity = final,
                        reason = desired == final ? "Merged" : "StockAdjusted"
                    });
            }

            return new
            {
                items = changes
            };
        },
        cancellationToken
    );

    public async Task<object> CartAsync(CancellationToken cancellationToken) => await (
        from c in database.CartItems.AsNoTracking()
        join p in database.Products.AsNoTracking() on c.ProductId equals p.Id
        where c.UserId == actor.UserId
        orderby c.CreatedAt
        select new
        {
            c.Id,
            c.ProductId,
            c.Quantity,
            c.Version,
            p.Name,
            p.Sku,
            p.Price,
            Available = p.OnHand - p.Reserved,
            p.Active,
            p.Published
        }

    ).ToListAsync(cancellationToken);

    public async Task<CartItem> SetCartAsync(Guid productId, int quantity, Guid? version, CancellationToken cancellationToken)
    {
        Guard.Quantity(quantity);
        var product = Guard.Found(await database.Products.SingleOrDefaultAsync(product => product.Id == productId && product.Active && product.Published, cancellationToken));
        Guard.Against(quantity > product.OnHand - product.Reserved, "INSUFFICIENT_STOCK", "Không đủ tồn khả dụng.", 409);
        var item = await database.CartItems.SingleOrDefaultAsync(cartItem => cartItem.UserId == actor.UserId && cartItem.ProductId == productId, cancellationToken);
        if (item == null)
        {
            Guard.Against(version.HasValue, "VERSION_CONFLICT", "Dòng giỏ không còn tồn tại.", 409);
            item = new CartItem
            {
                UserId = actor.UserId,
                ProductId = productId
            };
            database.CartItems.Add(item);
        }
        else
        {
            Guard.Version(item, version ?? Guid.Empty);
        }

        item.Quantity = quantity;
        await database.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task RemoveCartAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        var cartItem = Guard.Found(await database.CartItems.SingleOrDefaultAsync(cartItem => cartItem.Id == id && cartItem.UserId == actor.UserId, cancellationToken));
        Guard.Version(cartItem, version);
        database.CartItems.Remove(cartItem);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<Quote> QuoteAsync(string? coupon, CancellationToken cancellationToken)
    {
        var lines = await LoadCartLinesAsync(cancellationToken);
        var subtotal = lines.Sum(line => checked(line.Product.Price * line.CartItem.Quantity));
        var discount = await Discount(coupon, subtotal, false, cancellationToken);
        return new(subtotal, discount, (await policies.GetAsync(cancellationToken)).ShippingFee, checked(subtotal - discount + (await policies.GetAsync(cancellationToken)).ShippingFee));
    }

    /// <summary>Load products in one batch, retaining tracking for stock reservations during checkout.</summary>

    private async Task<List<(CartItem CartItem, Product Product)>> LoadCartLinesAsync(CancellationToken cancellationToken)
    {
        var items = await database.CartItems.Where(item => item.UserId == actor.UserId).OrderBy(item => item.ProductId).ToListAsync(cancellationToken);
        Guard.Against(items.Count == 0, "EMPTY_CART", "Giỏ hàng đang trống.");
        var productIds = items.Select(item => item.ProductId).ToArray();
        var products = await database.Products.Where(product => productIds.Contains(product.Id)).ToDictionaryAsync(product => product.Id, cancellationToken);
        var batchAvailability = await StockBatchService.AvailabilityAsync(database, productIds, Now, cancellationToken);
        var lines = new List<(CartItem CartItem, Product Product)>(items.Count);
        foreach (var cartItem in items)
        {
            products.TryGetValue(cartItem.ProductId, out var product);
            product = Guard.Found(product);
            Guard.Quantity(cartItem.Quantity);
            Guard.Against(batchAvailability.TryGetValue(product.Id, out var sellable) && cartItem.Quantity > sellable,
                "INSUFFICIENT_VALID_BATCH_STOCK", "Không đủ tồn còn hạn sử dụng.", 409);
            Guard.Against(
                !product.Active || !product.Published || product.OnHand - product.Reserved < cartItem.Quantity,
                "INSUFFICIENT_STOCK",
                "Sản phẩm không đủ tồn hoặc ngừng bán.",
                409
            );
            lines.Add((cartItem, product));
        }

        return lines;
    }

    async Task<long> Discount(string? code, long subtotal, bool consume, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return 0;
        }

        var normalized = code.Trim().ToUpperInvariant();
        var coupon = await database.Coupons.SingleOrDefaultAsync(coupon => coupon.Code == normalized, cancellationToken);
        if (coupon is null)
            throw new BusinessException("INVALID_COUPON", "Không tìm thấy mã ưu đãi. Hãy kiểm tra lại mã đã nhập.", 409);
        Guard.Against(!coupon.Active, "INVALID_COUPON", "Mã ưu đãi đã ngừng áp dụng.", 409);
        Guard.Against(coupon.ExpiresAt <= Now, "INVALID_COUPON", "Mã ưu đãi đã hết hạn.", 409);
        Guard.Against(coupon.Used >= coupon.Limit, "INVALID_COUPON", "Mã ưu đãi đã hết lượt sử dụng.", 409);
        var minimum = coupon.MinimumSubtotal.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
        Guard.Against(subtotal < coupon.MinimumSubtotal, "INVALID_COUPON",
            $"Mã áp dụng cho đơn có tạm tính từ {minimum} ₫, chưa tính phí giao hàng.", 409);
        if (consume)
        {
            coupon.Used++;
        }

        return Math.Min(coupon.Discount, subtotal);
    }

    public Task<Order> CheckoutAsync(CheckoutRequest request, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "order-create",
        key,
        request,
        async () =>
        {
            Guard.Against(request.Method is not ("COD" or "Online" or "VietQR"), "INVALID_METHOD", "Phương thức không được hỗ trợ.");
            Guard.Against(request.Method != "COD" && !provider.Available, "PAYMENTS_UNAVAILABLE", "Thanh toán online chưa được cấu hình.", 503);
            var lines = await LoadCartLinesAsync(cancellationToken);
            if (request.Method != "COD" && provider.Name != "VietQrSimulation")
            {
                var ids = lines.Select(line => line.Product.Id).ToArray();
                Guard.Against(await database.DirectoryProducts.SelectMany(product => product.Sizes)
                    .AnyAsync(size => size.ManagedProductId.HasValue && ids.Contains(size.ManagedProductId.Value), cancellationToken),
                    "SIMULATION_ONLY", "Giỏ có sản phẩm mô phỏng. Hãy chọn COD để thử đặt hàng.");
            }
            var subtotal = lines.Sum(line => checked(line.Product.Price * line.CartItem.Quantity));
            var discount = await Discount(request.Coupon, subtotal, true, cancellationToken);
            var total = checked(subtotal - discount + (await policies.GetAsync(cancellationToken)).ShippingFee);
            Guard.Against(request.AcceptedTotal != total, "PRICE_CHANGED", "Báo giá đã thay đổi; vui lòng xác nhận lại.", 409);
            var order = new Order
            {
                Code = "OR-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
                UserId = actor.UserId,
                Recipient = Guard.Text(request.Recipient, "Người nhận", 100),
                Phone = ContactValidation.Phone(request.Phone),
                Address = Guard.Text(request.Address, "Địa chỉ", 500),
                PolicyVersion = (await policies.GetAsync(cancellationToken)).Version,
                Method = request.Method,
                Subtotal = subtotal,
                Discount = discount,
                ShippingFee = (await policies.GetAsync(cancellationToken)).ShippingFee,
                Total = total,
                Status = request.Method == "COD" ? OrderStatus.PendingConfirmation : OrderStatus.PendingPayment,
                ExpiresAt = request.Method == "COD" ? null : Now.AddMinutes((await policies.GetAsync(cancellationToken)).PaymentMinutes)
            };
            if (!string.IsNullOrWhiteSpace(request.Coupon))
            {
                var code = request.Coupon.Trim().ToUpperInvariant();
                order.CouponId = (await database.Coupons.SingleAsync(coupon => coupon.Code == code, cancellationToken)).Id;
            }

            database.Orders.Add(order);
            foreach (var (cartItem, product) in lines)
            {
                await StockBatchService.ReserveAsync(database, product.Id, order.Id, cartItem.Quantity, Now, cancellationToken);
                product.Reserved += cartItem.Quantity;
                database.OrderLines.Add(new OrderLine
                    {
                        OrderId = order.Id,
                        ProductId = product.Id,
                        Sku = product.Sku,
                        Name = product.Name,
                        UnitPrice = product.Price,
                        Quantity = cartItem.Quantity
                    });
                database.CartItems.Remove(cartItem);
            }

            operations.RecordAudit("OrderCreated", order);
            operations.NotifyUser(order.UserId, "Đơn hàng đã được tạo", "/orders/" + order.Id);
            return order;
        },
        cancellationToken
    );

    public async Task<Paged<Order>> ListAsync(bool admin, OrderStatus? status, PageRequest pagination, CancellationToken cancellationToken, bool? cancellationPending = null)
    {
        var q = database.Orders.AsNoTracking();
        if (!admin)
        {
            q = q.Where(order => order.UserId == actor.UserId);
        }
        else
        {
            Guard.Against(!actor.Is(Roles.Admin, Roles.Commerce, Roles.Finance), "FORBIDDEN", "Không có quyền.", 403);
        }

        if (status.HasValue)
        {
            q = q.Where(order => order.Status == status);
        }

        if (cancellationPending.HasValue) q = q.Where(order => order.CancellationPending == cancellationPending.Value);
        return await q.OrderByDescending(order => order.CreatedAt).ThenBy(order => order.Id).PageAsync(pagination, cancellationToken);
    }

    public async Task<object> DetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var o = Guard.Found(await database.Orders.AsNoTracking().SingleOrDefaultAsync(order => order.Id == id, cancellationToken));
        Access(o);
        return new
        {
            order = o,
            beneficiary = provider is IBankTransferDetails bank ? bank.Beneficiary : null,
            lines = await database.OrderLines.AsNoTracking().Where(x => x.OrderId == id).ToListAsync(cancellationToken),
            shipments = await database.Shipments.AsNoTracking().Where(shipment => shipment.OrderId == id).ToListAsync(cancellationToken),
            refunds = await database.Refunds.AsNoTracking().Where(refund => database.Payments.Any(payment => payment.Id == refund.PaymentId && payment.OrderId == id)).OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken),
            payments = await database.Payments.AsNoTracking().Where(payment => payment.OrderId == id).Select(payment => new
                {
                    payment.Id,
                    payment.Version,
                    payment.Provider,
                    payment.ProviderReference,
                    receiptEmailStatus = database.OutboxMessages.Where(x => x.Kind == "PaymentReceipt" && x.Payload.ToUpper() == payment.Id.ToString().ToUpper()).OrderByDescending(x => x.CreatedAt).Select(x => x.Status).FirstOrDefault(),
                    payment.Status,
                    payment.Amount,
                    payment.Currency,
                    payment.CheckoutUrl,
                    payment.IsSimulation,
                    payment.CreatedAt
                })
                .ToListAsync(cancellationToken)
        };
    }

    void Access(Order order) => Guard.Against(order.UserId != actor.UserId && !actor.Is(Roles.Admin, Roles.Commerce, Roles.Finance), "NOT_FOUND", "Không tìm thấy dữ liệu.", 404);

    public Task<Order> CancelAsync(Guid id, Guid version, string reason, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "order-cancel",
        key,
        new
        {
            id,
            version,
            reason
        },
        async () =>
        {
            var order = Guard.Found(await database.Orders.FindAsync([id], cancellationToken));
            Guard.Against(order.UserId != actor.UserId, "NOT_FOUND", "Không tìm thấy dữ liệu.", 404);
            Guard.Version(order, version);
            Guard.Text(reason, "Lý do", 1000);
            Guard.Against(
                order.Status is not (OrderStatus.PendingPayment or OrderStatus.PendingConfirmation),
                "INVALID_TRANSITION",
                "Chỉ được yêu cầu hủy trước khi người bán xác nhận đơn.",
                409
            );
            Guard.Against(
                await database.Shipments.AnyAsync(shipment => shipment.OrderId == id && shipment.Status != ShipmentStatus.Cancelled && shipment.Status != ShipmentStatus.NotReady && shipment.Status != ShipmentStatus.Ready, cancellationToken),
                "ACTIVE_SHIPMENT",
                "Đơn đã bàn giao vận chuyển; vui lòng dùng quy trình trả hàng.",
                409
            );
            Guard.Against(order.CancellationPending, "CANCELLATION_PENDING", "Yêu cầu hủy đang chờ người bán duyệt.", 409);
            order.CancellationReason = reason.Trim();
            order.CancellationRequestedAt = Now;
            order.CancellationDecisionReason = "";
            order.CancellationReviewedBy = null;
            // Unpaid online orders have no fulfillment commitment; paid/COD orders require seller review.
            if (order.Status == OrderStatus.PendingPayment && order.PaymentStatus is not (PaymentStatus.Paid or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded))
                await FinalizeCancellationAsync(order, cancellationToken);
            else
            {
                order.CancellationPending = true;
                operations.RecordAudit("OrderCancellationRequested", order, reason);
                operations.NotifyUser(order.UserId, "Yêu cầu hủy đang chờ duyệt", "/tai-khoan/don-hang/" + id);
            }

            return order;
        },
        cancellationToken
    );

    public Task<Order> DecideCancellationAsync(Guid id, CancellationDecision request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("order-cancellation-decision", key, new { id, request }, async () =>
        {
            Guard.Against(!actor.Is(Roles.Admin, Roles.Commerce), "FORBIDDEN", "Cần quyền xử lý đơn hàng.", 403);
            var order = Guard.Found(await database.Orders.FindAsync([id], cancellationToken));
            Guard.Version(order, request.Version);
            Guard.Against(!order.CancellationPending, "INVALID_TRANSITION", "Đơn không có yêu cầu hủy chờ duyệt.", 409);
            Guard.Against(order.UserId == actor.UserId, "SEPARATION_OF_DUTIES", "Không tự duyệt yêu cầu hủy của mình.", 403);
            order.CancellationDecisionReason = Guard.Text(request.Reason, "Lý do quyết định", 1000);
            order.CancellationReviewedBy = actor.UserId;
            if (request.Approve)
            {
                Guard.Against(order.Status != OrderStatus.PendingConfirmation, "INVALID_TRANSITION", "Đơn đã được người bán xác nhận; không còn được hủy.", 409);
                Guard.Against(await database.Shipments.AnyAsync(x => x.OrderId == id && x.Status != ShipmentStatus.Cancelled, cancellationToken),
                    "ACTIVE_SHIPMENT", "Cần hủy vận đơn trước khi duyệt hủy đơn.", 409);
                await FinalizeCancellationAsync(order, cancellationToken);
            }
            order.CancellationPending = false;
            operations.RecordAudit(request.Approve ? "OrderCancellationApproved" : "OrderCancellationRejected", order, request.Reason);
            operations.NotifyUser(order.UserId, request.Approve ? "Người bán đã duyệt hủy đơn" : "Yêu cầu hủy bị từ chối", "/tai-khoan/don-hang/" + id);
            return order;
        }, cancellationToken);

    private async Task FinalizeCancellationAsync(Order order, CancellationToken cancellationToken)
    {
        order.Status = OrderStatus.Cancelled;
        order.CancellationPending = false;
        await ReleaseInventoryAsync(database, order, cancellationToken);
        // A cancellation does not imply money was returned. Finance approves the refund separately.
        foreach (var payment in await database.Payments.Where(x => x.OrderId == order.Id &&
            (x.Status == PaymentStatus.Paid || x.Status == PaymentStatus.PartiallyRefunded)).ToListAsync(cancellationToken))
        {
            var reserved = await database.Refunds.Where(x => x.PaymentId == payment.Id && x.Status != RefundStatus.Rejected && x.Status != RefundStatus.Failed)
                .SumAsync(x => (long?)x.Amount, cancellationToken) ?? 0;
            if (payment.Amount > reserved)
                database.Refunds.Add(new Refund { PaymentId = payment.Id, RequestedBy = order.UserId,
                    Amount = payment.Amount - reserved, Reason = "Hủy đơn: " + order.CancellationReason });
        }
        operations.RecordAudit("OrderCancelled", order, order.CancellationReason);
    }

    public static async Task ReleaseInventoryAsync(IBboneDb database, Order order, CancellationToken cancellationToken)
    {
        if (order.InventoryReleased || order.InventoryCommitted)
        {
            return;
        }

        foreach (var l in await database.OrderLines.Where(x => x.OrderId == order.Id).OrderBy(x => x.ProductId).ToListAsync(cancellationToken))
        {
            var product = Guard.Found(await database.Products.FindAsync([l.ProductId], cancellationToken));
            product.Reserved -= l.Quantity;
        }

        await StockBatchService.FinalizeAsync(database, order.Id, false, cancellationToken);
        order.InventoryReleased = true;
    }

    public async Task<Order> CompleteAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        var order = Guard.Found(await database.Orders.FindAsync([id], cancellationToken));
        Guard.Version(order, version);
        Guard.Against(
            order.Status != OrderStatus.Delivered || order.PaymentStatus != PaymentStatus.Paid,
            "ORDER_NOT_COMPLETABLE",
            "Chỉ hoàn tất đơn đã giao và đã thu đủ tiền.",
            409
        );
        order.Status = OrderStatus.Completed;
        order.CompletedAt = Now;
        operations.RecordAudit("OrderCompleted", order);
        await database.SaveChangesAsync(cancellationToken);
        return order;
    }

    public async Task<Order> ConfirmAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        var order = Guard.Found(await database.Orders.FindAsync([id], cancellationToken));
        Guard.Version(order, version);
        Guard.Against(order.Status != OrderStatus.PendingConfirmation || order.CancellationPending,
            "ORDER_NOT_CONFIRMABLE", "Đơn chưa sẵn sàng hoặc đang chờ giải quyết yêu cầu hủy.", 409);
        Guard.Against(order.Method != "COD" && order.PaymentStatus != PaymentStatus.Paid, "NOT_PAID", "Chưa xác nhận nhận tiền.", 409);
        order.Status = OrderStatus.Confirmed;
        operations.RecordAudit("SellerConfirmedOrder", order);
        operations.NotifyUser(order.UserId, "Người bán đã xác nhận đơn hàng", "/tai-khoan/don-hang/" + id);
        await database.SaveChangesAsync(cancellationToken);
        return order;
    }

    public Task<Payment> ConfirmBankPaymentAsync(Guid id, ConfirmBankPayment request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("confirm-bank-receipt", key, new { id, request }, async () =>
        {
            Guard.Against(!actor.Is(Roles.Admin, Roles.Finance), "FORBIDDEN", "Cần quyền tài chính.", 403);
            var payment = Guard.Found(await database.Payments.FindAsync([id], cancellationToken));
            Guard.Version(payment, request.Version);
            Guard.Against(payment.Provider != "VietQrManual" || payment.IsSimulation || payment.Status != PaymentStatus.Pending,
                "INVALID_PAYMENT", "Chỉ đối soát giao dịch QR thật đang chờ.", 409);
            Guard.Against(payment.Amount != request.Amount, "PAYMENT_MISMATCH", "Số tiền thực nhận không khớp giao dịch.", 409);
            RequestDates.RequireUtc(request.ReceivedAt);
            Guard.Against(request.ReceivedAt > Now.AddMinutes(5) || request.ReceivedAt < payment.CreatedAt.AddMinutes(-5), "INVALID_RECEIPT_TIME", "Thời điểm nhận tiền không hợp lệ.");
            var evidence = Guard.Text(request.BankTransactionId, "Mã giao dịch ngân hàng thực nhận", 100).ToUpperInvariant();
            Guard.Against(await database.Payments.AnyAsync(x => x.Id != id && x.BankEvidenceReference == evidence, cancellationToken), "DUPLICATE_BANK_RECEIPT", "Mã giao dịch đã đối soát cho giao dịch khác.", 409);
            payment.BankEvidenceReference = evidence;
            payment.BankConfirmedBy = actor.UserId;
            payment.Status = PaymentStatus.Paid;
            var order = Guard.Found(await database.Orders.FindAsync([payment.OrderId], cancellationToken));
            Guard.Against(order.UserId == actor.UserId, "SEPARATION_OF_DUTIES", "Không tự đối soát thanh toán của mình.", 403);
            await RecordPaidAsync(payment, order, request.ReceivedAt, cancellationToken);
            operations.RecordAudit("ManualBankReceiptConfirmed", payment, evidence);
            return payment;
        }, cancellationToken);

    private async Task RecordPaidAsync(Payment payment, Order order, DateTime paidAt, CancellationToken cancellationToken)
    {
        payment.PaidAt ??= paidAt;
        order.PaymentStatus = PaymentStatus.Paid;
        if (order.Status == OrderStatus.PendingPayment && order.ExpiresAt > Now && !order.InventoryReleased)
            order.Status = OrderStatus.PendingConfirmation;
        else if (order.Status is OrderStatus.Cancelled or OrderStatus.PendingPayment)
        {
            if (order.Status == OrderStatus.PendingPayment)
            {
                order.Status = OrderStatus.Cancelled;
                await ReleaseInventoryAsync(database, order, cancellationToken);
            }
            database.OutboxMessages.Add(new OutboxMessage { Kind = "Reconciliation", Status = "NeedsReview", Payload = JsonSerializer.Serialize(new { paymentId = payment.Id, reason = "LatePayment" }) });
            var reserved = await database.Refunds.Where(x => x.PaymentId == payment.Id && x.Status != RefundStatus.Failed && x.Status != RefundStatus.Rejected).SumAsync(x => (long?)x.Amount, cancellationToken) ?? 0;
            if (reserved < payment.Amount) database.Refunds.Add(new Refund { PaymentId = payment.Id, RequestedBy = order.UserId, Amount = payment.Amount - reserved, Reason = "Tiền vào sau khi đơn đã hủy hoặc hết hạn" });
        }
        database.OutboxMessages.Add(new OutboxMessage { Kind = "PaymentReceipt", Payload = payment.Id.ToString() });
        operations.NotifyUser(order.UserId, "Thanh toán đã được ghi nhận", "/tai-khoan/don-hang/" + order.Id);
    }

    public async Task<Order> ProcessAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        var order = Guard.Found(await database.Orders.FindAsync([id], cancellationToken));
        Guard.Version(order, version);
        Guard.Against(order.Status != OrderStatus.Confirmed, "INVALID_TRANSITION", "Đơn chưa được xác nhận.", 409);
        Guard.Against(order.CancellationPending, "CANCELLATION_PENDING", "Cần giải quyết yêu cầu hủy trước khi xử lý đơn.", 409);
        order.Status = OrderStatus.Processing;
        operations.RecordAudit("OrderProcessing", order);
        await database.SaveChangesAsync(cancellationToken);
        return order;
    }

    public Task<Payment> CreatePaymentAsync(Guid id, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "payment-create",
        key,
        new { id },
        async () =>
        {
            Guard.Against(!provider.Available, "PAYMENTS_UNAVAILABLE", "Cổng thanh toán chưa cấu hình.", 503);
            var order = Guard.Found(await database.Orders.FindAsync([id], cancellationToken));
            Access(order);
            if (provider.Name != "VietQrSimulation")
            {
                var sampleIds = database.DirectoryProducts.SelectMany(product => product.Sizes)
                    .Select(size => size.ManagedProductId);
                Guard.Against(await database.OrderLines.AnyAsync(line => line.OrderId == id &&
                    sampleIds.Contains(line.ProductId), cancellationToken), "SIMULATION_ONLY",
                    "Đơn mô phỏng chỉ hỗ trợ phương thức thanh toán mô phỏng.");
            }
            Guard.Against(
                order.Method is not ("Online" or "VietQR") || order.Status != OrderStatus.PendingPayment
                || order.ExpiresAt <= Now || order.CancellationPending,
                "PAYMENT_UNAVAILABLE",
                "Đơn không thể thanh toán.",
                409
            );
            var existing = await database.Payments.FirstOrDefaultAsync(payment => payment.OrderId == id && payment.Status == PaymentStatus.Pending, cancellationToken);
            if (existing != null)
            {
                return existing;
            }

            var pay = new Payment
            {
                OrderId = id,
                Amount = order.Total,
                Provider = provider.Name,
                IsSimulation = provider.Name == "VietQrSimulation"
            };
            database.Payments.Add(pay);
            order.PaymentStatus = PaymentStatus.Pending;
            order.UpdatedAt = Now;
            if (pay.IsSimulation || pay.Provider == "VietQrManual")
            {
                var intent = await provider.CreateAsync(pay.Id, pay.Amount, cancellationToken);
                pay.ProviderReference = intent.Reference;
                pay.CheckoutUrl = intent.Url;
            }
            else
            {
                database.OutboxMessages.Add(new OutboxMessage
                    {
                        Kind = "PaymentCreate",
                        Payload = pay.Id.ToString()
                    });
            }

            return pay;
        },
        cancellationToken
    );

    public Task<Payment> PaymentResultAsync(PaymentWebhook request, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "payment-callback",
        request.EventId,
        request,
        async () =>
        {
            var pay = Guard.Found(await database.Payments.FindAsync([request.PaymentId], cancellationToken));
            Guard.Against(pay.Provider == "VietQrManual", "MANUAL_RECONCILIATION_REQUIRED", "Chế độ này cần tài chính đối soát trực tiếp.", 409);
            Guard.Against(
                request.Amount != pay.Amount || request.Currency != "VND"
                || pay.ProviderReference != request.ProviderReference,
                "PAYMENT_MISMATCH",
                "Giao dịch không khớp số tiền hoặc tham chiếu.",
                409
            );
            if (pay.Status is PaymentStatus.Paid or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded)
            {
                return pay;
            }

            Guard.Against(request.Status is not ("Paid" or "Failed"), "INVALID_STATUS", "Trạng thái không hợp lệ.");
            var order = Guard.Found(await database.Orders.FindAsync([pay.OrderId], cancellationToken));
            pay.Status = request.Status == "Paid" ? PaymentStatus.Paid : PaymentStatus.Failed;
            if (pay.Status == PaymentStatus.Paid)
                await RecordPaidAsync(pay, order, Now, cancellationToken);
            else if (order.PaymentStatus != PaymentStatus.Paid)
            {
                order.PaymentStatus = PaymentStatus.Failed;
            }

            operations.RecordAudit("PaymentCallback", pay, request.Status);
            return pay;
        },
        cancellationToken
    );

    public async Task<Order> CollectCodAsync(Guid id, Guid version, string evidence, CancellationToken cancellationToken)
    {
        var order = Guard.Found(await database.Orders.FindAsync([id], cancellationToken));
        Guard.Version(order, version);
        Guard.Text(evidence, "Chứng từ", 500);
        Guard.Against(
            order.Method != "COD" || order.PaymentStatus != PaymentStatus.Unpaid
            || order.Status is not (OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed),
            "COD_UNAVAILABLE",
            "Không thể xác nhận thu COD.",
            409
        );
        order.PaymentStatus = PaymentStatus.Paid;
        var payment = new Payment
            {
                OrderId = id,
                Amount = order.Total,
                Provider = "COD",
                ProviderReference = "COD-" + order.Id,
                Status = PaymentStatus.Paid,
                PaidAt = Now
            };
        database.Payments.Add(payment);
        database.OutboxMessages.Add(new OutboxMessage { Kind = "PaymentReceipt", Payload = payment.Id.ToString() });
        operations.RecordAudit("CodCollected", order, evidence);
        await database.SaveChangesAsync(cancellationToken);
        return order;
    }

    public Task<Refund> RequestRefundAsync(Guid paymentId, long amount, string reason, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "refund-request",
        key,
        new
        {
            paymentId,
            amount,
            reason
        },
        async () =>
        {
            Guard.Against(amount <= 0, "INVALID_AMOUNT", "Số tiền hoàn phải lớn hơn 0.");
            var payment = Guard.Found(await database.Payments.FindAsync([paymentId], cancellationToken));
            var order = Guard.Found(await database.Orders.FindAsync([payment.OrderId], cancellationToken));
            Access(order);
            Guard.Against(order.Status != OrderStatus.Cancelled, "REFUND_NOT_ELIGIBLE", "Hoàn tiền trực tiếp cần đơn đã hủy hợp lệ. Với đơn đã xác nhận/giao, dùng quy trình hỗ trợ hoặc trả hàng.", 409);
            Guard.Against(payment.Status is not (PaymentStatus.Paid or PaymentStatus.PartiallyRefunded), "NOT_PAID", "Giao dịch chưa thu tiền.", 409);
            payment.UpdatedAt = Now;
            var reserved = await database.Refunds.Where(refund => refund.PaymentId == paymentId && refund.Status != RefundStatus.Rejected
                && refund.Status != RefundStatus.Failed)
                .SumAsync(refund => (long?)refund.Amount, cancellationToken) ?? 0;
            Guard.Against(amount > payment.Amount - reserved, "REFUND_LIMIT", "Số tiền vượt số dư có thể hoàn.", 409);
            var refund = new Refund
            {
                PaymentId = paymentId,
                RequestedBy = actor.UserId,
                Amount = amount,
                Reason = Guard.Text(reason, "Lý do", 1000)
            };
            database.Refunds.Add(refund);
            operations.RecordAudit("RefundRequested", refund);
            return refund;
        },
        cancellationToken
    );

    public async Task<Refund> ApproveRefundAsync(Guid id, Guid version, bool approve, string reason, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var refund = Guard.Found(await database.Refunds.FindAsync([id], cancellationToken));
        Guard.Version(refund, version);
        Guard.Against(refund.Status != RefundStatus.Requested, "INVALID_TRANSITION", "Yêu cầu không còn chờ duyệt.", 409);
        Guard.Against(refund.RequestedBy == actor.UserId, "SEPARATION_OF_DUTIES", "Người đề nghị không tự duyệt hoàn.", 403);
        var pay = Guard.Found(await database.Payments.FindAsync([refund.PaymentId], cancellationToken));
        Guard.Against(approve && pay.Provider == "VietQrManual", "MANUAL_REFUND_REQUIRED", "Tài chính cần chuyển khoản thực tế rồi ghi nhận chứng từ hoàn tiền.", 409);
        Guard.Against(
            approve && (!provider.Available || pay.Provider == "COD"),
            "REFUND_ADAPTER_REQUIRED",
            "Cần phương thức hoàn và quy trình đối soát được cấu hình.",
            503
        );
        refund.ApprovedBy = actor.UserId;
        refund.Status = approve ? RefundStatus.Approved : RefundStatus.Rejected;
        if (approve)
        {
            if (pay.IsSimulation)
            {
                refund.ProviderReference = await provider.RefundAsync(refund.Id, pay.ProviderReference, refund.Amount, cancellationToken);
                refund.Status = RefundStatus.Processing;
            }
            else
            {
                database.OutboxMessages.Add(new OutboxMessage
                    {
                        Kind = "RefundCreate",
                        Payload = refund.Id.ToString()
                    });
            }
        }

        operations.RecordAudit(approve ? "RefundApproved" : "RefundRejected", refund, Guard.Text(reason, "Lý do", 1000));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return refund;
    }

    public Task<Refund> RefundResultAsync(RefundWebhook request, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "refund-callback",
        request.EventId,
        request,
        async () =>
        {
            var refund = Guard.Found(await database.Refunds.FindAsync([request.RefundId], cancellationToken));
            Guard.Against(
                refund.Amount != request.Amount || refund.ProviderReference != request.ProviderReference,
                "REFUND_MISMATCH",
                "Thông tin hoàn không khớp.",
                409
            );
            if (refund.Status == RefundStatus.Succeeded)
            {
                return refund;
            }

            Guard.Against(
                refund.Status != RefundStatus.Processing || request.Status is not ("Succeeded" or "Failed"),
                "INVALID_TRANSITION",
                "Kết quả hoàn không hợp lệ.",
                409
            );
            refund.Status = request.Status == "Succeeded" ? RefundStatus.Succeeded : RefundStatus.Failed;
            var pay = Guard.Found(await database.Payments.FindAsync([refund.PaymentId], cancellationToken));
            if (refund.Status == RefundStatus.Succeeded)
            {
                refund.SucceededAt ??= Now;
                var prior = await database.Refunds.Where(x => x.PaymentId == pay.Id && x.Status == RefundStatus.Succeeded && x.Id != refund.Id).SumAsync(refund => (long?)refund.Amount, cancellationToken) ?? 0;
                Guard.Against(prior + refund.Amount > pay.Amount, "REFUND_LIMIT", "Vượt số tiền thu.", 409);
                pay.Status = prior + refund.Amount == pay.Amount ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
                var order = Guard.Found(await database.Orders.FindAsync([pay.OrderId], cancellationToken));
                order.PaymentStatus = pay.Status;
                operations.NotifyUser(order.UserId, "Kết quả hoàn tiền đã cập nhật", "/orders/" + order.Id);
            }

            operations.RecordAudit("RefundCallback", refund, request.Status);
            return refund;
        },
        cancellationToken
    );
}






