namespace Bbone.Domain;

public sealed class Product : Entity
{
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int? SellableQuantity { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Description { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public long Price { get; set; }
    public int OnHand { get; set; }
    public int Reserved { get; set; }
    public bool Published { get; set; }
    public bool Active { get; set; } = true;
}

