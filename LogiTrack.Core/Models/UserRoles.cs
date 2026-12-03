namespace LogiTrack.Core.Models;

public static class UserRoles
{
    public const string Manager = "Manager";
    public const string Admin = "Admin";
    public const string ManagerOrAdmin = Manager + "," + Admin;
}
