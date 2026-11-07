namespace Bbone.Api;
/// <summary>Policy names, distinct from account roles. Defined in Hosting/IdentityRegistration.</summary>
public static class ApiPolicies
{
    public const string Export = "Export";
    public const string Admin = "Admin";
    public const string Doctor = "Doctor";
    public const string Commerce = "Commerce";
    public const string Finance = "Finance";
    public const string CommerceOrFinance = "CommerceOrFinance";
    public const string ClinicStaff = "ClinicStaff";
    public const string ClinicManager = "ClinicManager";
    public const string ContentStaff = "ContentStaff";
    public const string Content = "Content";
    public const string ContentReviewer = "ContentReviewer";
    public const string Reporting = "Reporting";
}
