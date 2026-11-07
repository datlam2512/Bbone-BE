namespace Bbone.Domain;

public static class Roles
{
    public const string Customer = "Customer", Admin = "Admin", Receptionist = "Receptionist", Doctor = "Doctor", ClinicManager = "ClinicManager", Commerce = "Commerce", Finance = "Finance", Editor = "Editor", Reviewer = "Reviewer";
    public static readonly string[] All = [Customer, Admin, Receptionist, Doctor, ClinicManager, Commerce, Finance, Editor, Reviewer];
}
