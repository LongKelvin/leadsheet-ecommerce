namespace UserService.Domain.Enums
{
    public enum UserType
    {
        // Public-facing roles
        Anonymous = 0,      // A visitor who has not logged in or registered.
        Member = 1,         // A standard registered user with an account.
        Composer = 2,       // A user who creates and uploads original music scores.
        Seller = 3,         // A user or entity that lists and sells music scores (could be a Composer, Publisher, or reseller).
        Publisher = 4,      // An entity that represents multiple composers or manages a catalog of scores.
        Affiliate = 5,      // A user who promotes scores and earns commissions.

        // Internal/Administrative roles
        InternalStaff = 6,  // General internal staff with access to operational tools.
        Moderator = 7,      // Internal staff specifically responsible for content moderation (reviews, comments, etc.).
        FinanceStaff = 8,   // Internal staff primarily focused on financial transactions, payouts, and reporting.
        Admin = 9           // The superuser with full administrative control over the system.
    }
}