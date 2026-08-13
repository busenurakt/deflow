namespace MiniOrderApp.Api.Models;

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Sales = "Sales";
    public const string Warehouse = "Warehouse";

    public static readonly string[] All = [Admin, Sales, Warehouse];
}
