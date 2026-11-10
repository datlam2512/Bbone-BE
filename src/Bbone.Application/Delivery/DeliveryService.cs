using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class DeliveryService(IBboneDb database, IActor actor, ApplicationOperations operations, TimeProvider timeProvider)
{
    DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public Task<Shipment> CreateAsync(ShipmentInput request, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "shipment-create",
        key,
        request,
        async () =>
        {
            var order = Guard.Found(await database.Orders.FindAsync([request.OrderId], cancellationToken));
            Guard.Against(order.CancellationPending, "CANCELLATION_PENDING", "Cần giải quyết yêu cầu hủy trước khi tạo vận đơn.", 409);
            Guard.Against(
                order.Status is not (OrderStatus.Confirmed or OrderStatus.Processing or OrderStatus.Shipped),
                "ORDER_NOT_READY",
                "Đơn chưa sẵn sàng giao.",
                409
            );
            Guard.Against(
                await database.Shipments.AnyAsync(shipment => shipment.OrderId == request.OrderId && !shipment.Terminal, cancellationToken),
                "ACTIVE_SHIPMENT",
                "Đơn đã có vận đơn hoạt động.",
                409
            );
            Guard.Against(
                !request.ReplacesShipmentId.HasValue
                && await database.Shipments.AnyAsync(shipment => shipment.OrderId == order.Id, cancellationToken),
                "REPLACEMENT_REFERENCE_REQUIRED",
                "Cần chỉ rõ vận đơn thay thế; không tạo lại cho đơn đã giao.",
                409
            );
            if (request.ReplacesShipmentId.HasValue)
            {
                var prev = Guard.Found(await database.Shipments.FindAsync([request.ReplacesShipmentId.Value], cancellationToken));
                Guard.Against(
                    prev.OrderId != request.OrderId || prev.Status is not (ShipmentStatus.Returned or ShipmentStatus.Cancelled),
                    "INVALID_REPLACEMENT",
                    "Vận đơn gốc không được thay thế."
                );
                if (prev.Status == ShipmentStatus.Returned)
                {
                    Guard.Against(prev.ReturnDisposition != "Restocked", "RETURN_NOT_INSPECTED", "Hàng hoàn phải được kiểm nhận và nhập bán trước khi gửi lại.", 409);
                    foreach (var line in await database.OrderLines.Where(x => x.OrderId == order.Id).OrderBy(x => x.ProductId).ToListAsync(cancellationToken))
                    {
                        var product = Guard.Found(await database.Products.FindAsync([line.ProductId], cancellationToken));
                        Guard.Against(!product.Active || product.OnHand - product.Reserved < line.Quantity, "INSUFFICIENT_STOCK", "Không đủ hàng để giao lại.", 409);
                        await StockBatchService.ReserveAsync(database, product.Id, order.Id, line.Quantity, Now, cancellationToken);
                        product.Reserved += line.Quantity;
                    }

                    order.InventoryCommitted = false;
                    order.InventoryReleased = false;
                    order.Status = OrderStatus.Processing;
                }
            }

            if (request.Eta.HasValue)
            {
                RequestDates.RequireUtc(request.Eta.Value);
            }

            var s = new Shipment
            {
                OrderId = order.Id,
                Carrier = Guard.Text(request.Carrier, "Hãng vận chuyển", 100),
                TrackingCode = Guard.Text(request.TrackingCode, "Mã vận đơn", 100),
                Eta = request.Eta,
                ReplacesShipmentId = request.ReplacesShipmentId
            };
            database.Shipments.Add(s);
            order.UpdatedAt = Now;
            operations.RecordAudit("ShipmentCreated", s);
            return s;
        },
        cancellationToken
    );

    public async Task<Paged<object>> ListAsync(
        string? search,
        string? carrier,
        ShipmentStatus? status,
        bool? overdue,
        DateTime? from,
        DateTime? to,
        PageRequest pagination,
        CancellationToken cancellationToken
    )
    {
        var q =
        from s in database.Shipments.AsNoTracking()
        join o in database.Orders.AsNoTracking() on s.OrderId equals o.Id
        select new
        {
            s,
            o
        };
        if (search != null)
        {
            var term = search.Trim().ToLower();
            q = q.Where(x => x.s.TrackingCode.ToLower().Contains(term) || x.o.Code.ToLower().Contains(term));
        }

        if (carrier != null)
        {
            q = q.Where(x => x.s.Carrier == carrier);
        }

        if (status.HasValue)
        {
            q = q.Where(x => x.s.Status == status);
        }

        if (overdue == true)
        {
            q = q.Where(x => !x.s.Terminal && x.s.Eta != null && x.s.Eta < Now);
        }

        if (from.HasValue)
        {
            q = q.Where(x => x.s.CreatedAt >= from);
        }

        if (to.HasValue)
        {
            q = q.Where(x => x.s.CreatedAt < to);
        }

        var count = await q.CountAsync(cancellationToken);
        var data = await q.OrderByDescending(x => x.s.CreatedAt).ThenBy(x => x.s.Id).Skip(pagination.Offset).Take(pagination.Limit).ToListAsync(cancellationToken);
        return new(
            data.Select(x => (object)new
                {
                    shipment = x.s,
                    orderCode = x.o.Code,
                    x.o.Recipient,
                    x.o.Phone,
                    x.o.PaymentStatus,
                    x.o.Total,
                    overdue = !x.s.Terminal && x.s.Eta < Now
                })
                .ToList(),
            count,
            pagination.Page,
            pagination.Limit
        );
    }

    public async Task<object> DetailAsync(Guid id, bool customer, CancellationToken cancellationToken)
    {
        var s = Guard.Found(await database.Shipments.AsNoTracking().SingleOrDefaultAsync(shipment => shipment.Id == id, cancellationToken));
        var order = Guard.Found(await database.Orders.AsNoTracking().SingleOrDefaultAsync(order => order.Id == s.OrderId, cancellationToken));
        if (customer)
        {
            Guard.Against(order.UserId != actor.UserId, "NOT_FOUND", "Không tìm thấy dữ liệu.", 404);
        }

        var events = await database.ShipmentEvents.AsNoTracking().Where(x => x.ShipmentId == id).OrderBy(x => x.CreatedAt).ToListAsync(cancellationToken);
        return customer ? new
        {
            shipment = (object)s,
            events = (object)events.Where(x => x.Applied).Select(x => new
                {
                    x.After,
                    x.OccurredAt
                })
        }

        : new
        {
            shipment = (object)s,
            events = (object)events
        };
    }

    public Task<Shipment> ChangeAsync(Guid id, DeliveryChange request, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "shipment-change",
        key,
        new
        {
            id,
            // Persisted idempotency payload key; keep it stable for retries from older versions.
            r = request
        },
        async () =>
        {
            var shipment = Guard.Found(await database.Shipments.FindAsync([id], cancellationToken));
            Guard.Version(shipment, request.Version);
            RequestDates.RequireUtc(request.OccurredAt);
            Guard.Against(
                request.OccurredAt > Now.AddMinutes(5) || request.OccurredAt < shipment.CreatedAt.AddMinutes(-1),
                "INVALID_EVENT_TIME",
                "Thời điểm sự kiện không hợp lệ."
            );
            if (request.Eta.HasValue)
            {
                RequestDates.RequireUtc(request.Eta.Value);
            }

            var before = shipment.Status;
            DeliveryRules.Move(shipment, request.Status, request.Reason, request.EvidenceReference, request.OccurredAt);
            shipment.Eta = request.Eta ?? shipment.Eta;
            AddEvent(
                shipment,
                before,
                request.Status,
                request.Reason,
                request.EvidenceReference,
                request.OccurredAt,
                "Manual",
                Guid.NewGuid().ToString("N"),
                true,
                false
            );
            await ApplyOrder(shipment, cancellationToken);
            operations.RecordAudit("ShipmentStatusChanged", shipment, request.Reason);
            return shipment;
        },
        cancellationToken
    );

    public Task<Shipment> CarrierAsync(CarrierEvent request, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "carrier-callback",
        request.EventId,
        request,
        async () =>
        {
            var shipment = Guard.Found(await database.Shipments.FindAsync([request.ShipmentId], cancellationToken));
            RequestDates.RequireUtc(request.OccurredAt);
            Guard.Against(request.OccurredAt > Now.AddMinutes(5), "INVALID_EVENT_TIME", "Thời điểm tương lai.");
            var before = shipment.Status;
            var last = await database.ShipmentEvents.Where(x => x.ShipmentId == shipment.Id && x.Applied).OrderByDescending(x => x.OccurredAt)
                .FirstOrDefaultAsync(cancellationToken);
            var stale = last != null && request.OccurredAt <= last.OccurredAt;
            var allowed = !stale && DeliveryRules.CanMove(shipment.Status, request.Status);
            var conflict = !stale && shipment.Status != request.Status && !allowed;
            AddEvent(
                shipment,
                before,
                request.Status,
                request.Reason,
                request.EvidenceReference,
                request.OccurredAt,
                "Carrier",
                request.EventId,
                allowed,
                conflict
            );
            if (allowed)
            {
                DeliveryRules.Move(shipment, request.Status, request.Reason, request.EvidenceReference, request.OccurredAt);
                await ApplyOrder(shipment, cancellationToken);
            }

            if (conflict)
            {
                database.OutboxMessages.Add(new OutboxMessage
                    {
                        Kind = "DeliveryConflict",
                        Status = "NeedsReview",
                        Payload = shipment.Id.ToString()
                    });
            }

            operations.RecordAudit(allowed ? "CarrierApplied" : "CarrierIgnored", shipment, conflict ? "StatusConflict" : "");
            return shipment;
        },
        cancellationToken
    );

    void AddEvent(
        Shipment shipment,
        ShipmentStatus before,
        ShipmentStatus after,
        string reason,
        string evidence,
        DateTime occurred,
        string source,
        string eventId,
        bool applied,
        bool review
    ) => database.ShipmentEvents.Add(new ShipmentEvent
        {
            ShipmentId = shipment.Id,
            ActorId = actor.UserId == Guid.Empty ? null : actor.UserId,
            Before = before,
            After = after,
            Reason = Guard.Text(reason, "Lý do", 1000, false),
            EvidenceReference = Guard.Text(evidence, "Chứng từ", 500, false),
            OccurredAt = occurred,
            Source = source,
            ExternalEventId = eventId,
            RawStatus = after.ToString(),
            Applied = applied,
            NeedsReview = review
        });

    async Task ApplyOrder(Shipment shipment, CancellationToken cancellationToken)
    {
        var order = Guard.Found(await database.Orders.FindAsync([shipment.OrderId], cancellationToken));
        if (shipment.Status == ShipmentStatus.HandedOver)
        {
            Guard.Against(order.CancellationPending, "CANCELLATION_PENDING", "Cần giải quyết yêu cầu hủy trước khi bàn giao hàng.", 409);
            Guard.Against(order.InventoryReleased || order.InventoryCommitted, "INVENTORY_CONFLICT", "Không thể xuất kho đơn này.", 409);
            foreach (var l in await database.OrderLines.Where(x => x.OrderId == order.Id).OrderBy(x => x.ProductId).ToListAsync(cancellationToken))
            {
                var product = Guard.Found(await database.Products.FindAsync([l.ProductId], cancellationToken));
                Guard.Against(!product.Active, "PRODUCT_SUSPENDED", "Sản phẩm đang dừng bán/thu hồi; không xuất kho.", 409);
                Guard.Against(product.Reserved < l.Quantity || product.OnHand < l.Quantity, "INVENTORY_CONFLICT", "Tồn kho không khớp.", 409);
                product.Reserved -= l.Quantity;
                product.OnHand -= l.Quantity;
                database.StockMovements.Add(new StockMovement
                    {
                        ProductId = product.Id,
                        ActorId = actor.UserId,
                        Quantity = -l.Quantity,
                        Reason = "ShipmentHandover",
                        ReferenceId = shipment.Id
                    });
            }

            await StockBatchService.FinalizeAsync(database, order.Id, true, cancellationToken);
            order.InventoryCommitted = true;
            order.Status = OrderStatus.Shipped;
        }

        if (shipment.Status == ShipmentStatus.Delivered)
        {
            order.Status = OrderStatus.Delivered;
        } // Returned means warehouse receipt only. Stock is quarantined until explicit inspection.

        if (shipment.Status is ShipmentStatus.HandedOver or ShipmentStatus.OutForDelivery or ShipmentStatus.Delivered or ShipmentStatus.DeliveryFailed or ShipmentStatus.Returned)
        {
            operations.NotifyUser(order.UserId, "Tình trạng giao hàng: " + shipment.Status, "/orders/" + order.Id);
        }
    }

    public Task<ShipmentEvent> ResolveEventAsync(Guid id, Guid version, bool apply, string reason, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "shipment-resolve",
        key,
        new
        {
            id,
            version,
            apply,
            reason
        },
        async () =>
        {
            var conflict = Guard.Found(await database.ShipmentEvents.FindAsync([id], cancellationToken));
            Guard.Version(conflict, version);
            Guard.Against(!conflict.NeedsReview, "EVENT_ALREADY_RESOLVED", "Sự kiện không còn chờ xử lý.", 409);
            var shipment = Guard.Found(await database.Shipments.FindAsync([conflict.ShipmentId], cancellationToken));
            Guard.Text(reason, "Lý do xác minh", 1000);
            Guard.Against(
                apply && !DeliveryRules.CanMove(shipment.Status, conflict.After),
                "REQUIRES_PHYSICAL_RECONCILIATION",
                "Không được ghi đè mốc cuối hoặc bỏ qua bước có ảnh hưởng kho; cần đối soát chứng từ và xử lý theo từng mốc hợp lệ.",
                409
            );
            conflict.NeedsReview = false;
            var correction = new ShipmentEvent
            {
                ShipmentId = shipment.Id,
                ActorId = actor.UserId,
                Source = "Resolution",
                ExternalEventId = Guid.NewGuid().ToString("N"),
                Before = shipment.Status,
                After = apply ? conflict.After : shipment.Status,
                Reason = reason,
                EvidenceReference = conflict.EvidenceReference,
                OccurredAt = Now,
                Applied = apply,
                CorrectionOf = conflict.Id
            };
            if (apply)
            {
                DeliveryRules.Move(shipment, conflict.After, reason, conflict.EvidenceReference, Now);
                await ApplyOrder(shipment, cancellationToken);
            }

            database.ShipmentEvents.Add(correction);
            operations.RecordAudit("DeliveryEventResolved", shipment, reason);
            return correction;
        },
        cancellationToken
    );

    public Task<Shipment> InspectReturnAsync(Guid id, Guid version, bool restock, string evidence, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "shipment-inspect",
        key,
        new
        {
            id,
            version,
            restock,
            evidence
        },
        async () =>
        {
            var shipment = Guard.Found(await database.Shipments.FindAsync([id], cancellationToken));
            Guard.Version(shipment, version);
            Guard.Against(
                shipment.Status != ShipmentStatus.Returned || shipment.InventoryRestocked,
                "RETURN_NOT_AVAILABLE",
                "Hàng chưa hoàn về hoặc đã kiểm nhận.",
                409
            );
            Guard.Text(evidence, "Biên bản kiểm hàng", 500);
            if (restock)
            {
                await StockBatchService.RestoreAsync(database, shipment.OrderId, cancellationToken);
                foreach (var l in await database.OrderLines.Where(x => x.OrderId == shipment.OrderId).OrderBy(x => x.ProductId).ToListAsync(cancellationToken))
                {
                    var product = Guard.Found(await database.Products.FindAsync([l.ProductId], cancellationToken));
                    product.OnHand = checked(product.OnHand + l.Quantity);
                    database.StockMovements.Add(new StockMovement
                        {
                            ProductId = product.Id,
                            ActorId = actor.UserId,
                            Quantity = l.Quantity,
                            Reason = "ReturnInspected:" + evidence,
                            ReferenceId = shipment.Id
                        });
                }
            }

            shipment.InventoryRestocked = true;
            shipment.ReturnDisposition = restock ? "Restocked" : "Quarantined";
            operations.RecordAudit(restock ? "ReturnRestocked" : "ReturnQuarantined", shipment, evidence);
            return shipment;
        },
        cancellationToken
    );
}


