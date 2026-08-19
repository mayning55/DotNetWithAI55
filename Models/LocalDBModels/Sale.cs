using System;

namespace Models.LocalDBModels;


public class Sale
{
    public int? SaleId { get; set; }

    public int? ProductId { get; set; }

    public DateOnly? SaleDate { get; set; }

    public int? Quantity { get; set; }

    public decimal? Price { get; set; }
}
