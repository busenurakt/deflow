namespace MiniOrderApp.Api.Models;

public static class OrderStatuses
{
    public const string Preparing = "Hazırlanıyor";
    public const string Completed = "Tamamlandı";
    public const string Cancelled = "İptal edildi";

    public static readonly string[] All = [Preparing, Completed, Cancelled];
}
