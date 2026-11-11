using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class CatalogService(IBboneDb database, IActor actor, ApplicationOperations operations)
{
    public Task<Paged<Clinic>> ClinicsAsync(string? search, PageRequest page, CancellationToken cancellationToken)
    {
        var q = database.Clinics.AsNoTracking().Where(clinic => clinic.Active);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(clinic => clinic.Name.ToLower().Contains(s) || clinic.Address.ToLower().Contains(s));
        }

        return q.OrderBy(clinic => clinic.Name).ThenBy(clinic => clinic.Id).PageAsync(page, cancellationToken);
    }

    public async Task<object> ClinicAsync(Guid id, CancellationToken cancellationToken)
    {
        var c = Guard.Found(await database.Clinics.AsNoTracking().SingleOrDefaultAsync(clinic => clinic.Id == id && clinic.Active, cancellationToken));
        var services = await database.ClinicServices.AsNoTracking().Where(clinicService => clinicService.ClinicId == id && clinicService.Active).ToListAsync(cancellationToken);
        return new
        {
            clinic = c,
            services
        };
    }

    public async Task<Paged<Product>> ProductsAsync(
        string? search,
        string? category,
        string? brand,
        long? min,
        long? max,
        string? sort,
        PageRequest page,
        CancellationToken cancellationToken,
        string? bodyArea = null,
        bool groupSizes = false
    )
    {
        var q = database.Products.AsNoTracking().Where(product => product.Active && product.Published);
        if (groupSizes)
        {
            var groupedIds = database.DirectoryProducts
                .Where(group => group.Sizes.Count(size => size.ManagedProductId != null) > 1)
                .SelectMany(group => group.Sizes).Select(size => size.ManagedProductId);
            q = q.Where(product => !groupedIds.Contains(product.Id));
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(product => product.Name.ToLower().Contains(s) || product.Sku.ToLower().Contains(s));
        }

        if (category != null)
        {
            q = q.Where(product => product.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(bodyArea))
        {
            var area = bodyArea.Trim().ToLowerInvariant();
            Guard.Against(area is not ("đầu gối" or "cổ tay" or "khuỷu tay" or "lưng" or "cổ chân"),
                "INVALID_BODY_AREA", "Vùng cơ thể không hợp lệ.");
            var includesKnee = area == "đầu gối";
            q = q.Where(product => product.Name.ToLower().Contains(area) ||
                product.Category.ToLower().Contains(area) ||
                (includesKnee && (product.Sku == "DAI-AP-LUC" || product.Name.ToLower().Contains("khớp gối"))));
        }

        if (brand != null)
        {
            q = q.Where(product => product.Brand == brand);
        }

        if (min != null)
        {
            q = q.Where(product => product.Price >= min);
        }

        if (max != null)
        {
            q = q.Where(product => product.Price <= max);
        }

        q = sort switch
        {
            "price-asc" => q.OrderBy(product => product.Price).ThenBy(product => product.Id),
            "price-desc" => q.OrderByDescending(product => product.Price).ThenBy(product => product.Id),
            _ => q.OrderByDescending(product => product.CreatedAt).ThenBy(product => product.Id)
        };
        var result = await q.PageAsync(page, cancellationToken);
        if (result.Items.Count == 0) return result;
        var availability = await StockBatchService.AvailabilityAsync(database, result.Items.Select(x => x.Id).ToArray(), DateTime.UtcNow, cancellationToken);
        foreach (var product in result.Items) product.SellableQuantity = availability.TryGetValue(product.Id, out var stock) ? stock : product.OnHand - product.Reserved;
        return result;
    }

    public async Task<Product> ProductAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = Guard.Found(await database.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Active && x.Published, cancellationToken));
        var availability = await StockBatchService.AvailabilityAsync(database, [id], DateTime.UtcNow, cancellationToken);
        product.SellableQuantity = availability.TryGetValue(id, out var stock) ? stock : product.OnHand - product.Reserved;
        return product;
    }

    public async Task<Clinic> SaveClinicAsync(Guid? id, ClinicInput request, CancellationToken cancellationToken)
    {
        var clinic = id.HasValue ? Guard.Found(await database.Clinics.FindAsync([id.Value], cancellationToken)) : new Clinic();
        if (id.HasValue)
        {
            Guard.Version(clinic, request.Version ?? Guid.Empty);
        }

        Guard.Against(request.Latitude.HasValue != request.Longitude.HasValue ||
            request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180,
            "INVALID_COORDINATES", "Nếu nhập tọa độ, cần cung cấp cả vĩ độ và kinh độ hợp lệ.");
        clinic.Name = Guard.Text(request.Name, "Tên cơ sở");
        clinic.Address = Guard.Text(request.Address, "Địa chỉ", 500);
        clinic.Phone = Guard.Text(request.Phone, "Điện thoại", 30);
        if (request.Latitude.HasValue && request.Longitude.HasValue)
        {
            clinic.Latitude = request.Latitude;
            clinic.Longitude = request.Longitude;
        }
        Guard.Against(!request.Active && await database.Appointments.AnyAsync(x => x.ClinicId == clinic.Id &&
            (x.Status == AppointmentStatus.Confirmed || x.Status == AppointmentStatus.CheckedIn || x.Status == AppointmentStatus.InProgress), cancellationToken),
            "AFFECTED_APPOINTMENTS", "Cần xử lý lịch bị ảnh hưởng qua đóng ca trước khi ngừng cơ sở.", 409);
        clinic.Active = request.Active;
        if (!id.HasValue)
        {
            database.Clinics.Add(clinic);
        }

        if (request.ImageUrl != null)
        {
            var url = PublicMedia.ImageUrl(request.ImageUrl);
            var profile = await database.ClinicProfiles.SingleOrDefaultAsync(x => x.ClinicId == clinic.Id, cancellationToken);
            if (profile == null)
            {
                Guard.Against(request.ProfileVersion.HasValue, "VERSION_CONFLICT", "Hồ sơ cơ sở đã thay đổi, vui lòng tải lại.", 409);
                profile = new ClinicProfile { ClinicId = clinic.Id };
                database.ClinicProfiles.Add(profile);
            }
            else Guard.Version(profile, request.ProfileVersion ?? Guid.Empty);
            var old = System.Text.Json.JsonSerializer.Deserialize<string[]>(profile.ImagesJson) ?? [];
            // Replacing the cover preserves all other gallery images and profile text.
            var gallery = old.Skip(1).Where(image => image != url).ToList();
            if (url.Length > 0) gallery.Insert(0, url);
            profile.ImagesJson = System.Text.Json.JsonSerializer.Serialize(gallery);
            clinic.ImageUrl = url;
        }
        operations.RecordAudit(id.HasValue ? "ClinicUpdated" : "ClinicCreated", clinic);
        await database.SaveChangesAsync(cancellationToken);
        return clinic;
    }

    public async Task<ClinicService> SaveServiceAsync(Guid? id, ServiceInput request, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(request.ClinicId, cancellationToken);
        Guard.Found(await database.Clinics.FindAsync([request.ClinicId], cancellationToken));
        var clinicService = id.HasValue ? Guard.Found(await database.ClinicServices.FindAsync([id.Value], cancellationToken)) : new ClinicService
        {
            ClinicId = request.ClinicId
        };
        Guard.Against(clinicService.ClinicId != request.ClinicId, "IMMUTABLE_CLINIC", "Không được chuyển dịch vụ sang cơ sở khác.");
        if (id.HasValue)
        {
            Guard.Version(clinicService, request.Version ?? Guid.Empty);
        }

        Guard.Money(request.Price);
        Guard.Against(request.DurationMinutes < 5 || request.DurationMinutes > 480, "INVALID_DURATION", "Thời lượng không hợp lệ.");
        clinicService.Name = Guard.Text(request.Name, "Tên dịch vụ");
        clinicService.Price = request.Price;
        clinicService.DurationMinutes = request.DurationMinutes;
        clinicService.Active = request.Active;
        if (!id.HasValue)
        {
            database.ClinicServices.Add(clinicService);
        }

        operations.RecordAudit("ServiceSaved", clinicService);
        await database.SaveChangesAsync(cancellationToken);
        return clinicService;
    }

    public async Task<Product> SaveProductAsync(Guid? id, ProductInput request, CancellationToken cancellationToken)
    {
        var product = id.HasValue ? Guard.Found(await database.Products.FindAsync([id.Value], cancellationToken)) : new Product();
        if (id.HasValue)
        {
            Guard.Version(product, request.Version ?? Guid.Empty);
        }

        Guard.Money(request.Price);
        product.Sku = Guard.Text(request.Sku, "SKU", 80).ToUpperInvariant();
        product.Name = Guard.Text(request.Name, "Tên sản phẩm");
        product.Category = Guard.Text(request.Category, "Danh mục", 80);
        product.Brand = Guard.Text(request.Brand, "Thương hiệu", 80);
        product.Description = Guard.Text(request.Description, "Mô tả", 20000, false);
        product.ImageUrl = PublicMedia.ImageUrl(request.ImageUrl);
        product.Price = request.Price;
        product.Active = request.Active;
        product.Published = request.Published;
        Guard.Against(product.Published && product.Description.Length == 0, "INCOMPLETE_PRODUCT", "Thiếu nội dung sản phẩm.");
        if (!id.HasValue)
        {
            database.Products.Add(product);
        }

        operations.RecordAudit("ProductSaved", product);
        await database.SaveChangesAsync(cancellationToken);
        return product;
    }

    public Task<Product> AdjustStockAsync(Guid id, int delta, string reason, Guid version, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "stock-adjust",
        key,
        new
        {
            id,
            delta,
            reason,
            version
        },
        async () =>
        {
            var product = Guard.Found(await database.Products.FindAsync([id], cancellationToken));
            Guard.Version(product, version);
            Guard.Against(delta == 0 || Math.Abs((long)delta) > 1_000_000, "INVALID_QUANTITY", "Số lượng điều chỉnh không hợp lệ.");
            Guard.Against(await database.StockBatches.AnyAsync(x => x.ProductId == id, cancellationToken), "BATCH_TRACKED", "Sản phẩm theo lô phải điều chỉnh qua lô.", 409);
            var total = checked(product.OnHand + delta);
            Guard.Against(total < 0 || total < product.Reserved, "INSUFFICIENT_STOCK", "Tồn mới không đủ cho phần đang giữ.", 409);
            product.OnHand = total;
            database.StockMovements.Add(new StockMovement
                {
                    ProductId = id,
                    ActorId = actor.UserId,
                    Quantity = delta,
                    Reason = Guard.Text(reason, "Lý do", 1000)
                });
            operations.RecordAudit("StockAdjusted", product, reason);
            return product;
        },
        cancellationToken
    );
}




