namespace CactiShop.Contracts.Orders;

public static class DeliveryPolicy
{
    public const decimal Threshold = 600m;
    public static bool AllowsDelivery(decimal total) => total > Threshold;
}
