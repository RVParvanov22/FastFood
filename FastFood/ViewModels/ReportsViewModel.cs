namespace FastFoodMVC.ViewModels;

public sealed class ReportsViewModel
{
    public int CompletedOrders { get; set; }
    public decimal Revenue { get; set; }
    public int ItemsSold { get; set; }
    public List<MonthlySalesRow> MonthlySales { get; set; } = [];
    public List<ProductSalesRow> TopProducts { get; set; } = [];
}

public sealed class MonthlySalesRow
{
    public string Month { get; set; } = "";
    public int Orders { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class ProductSalesRow
{
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }
}
