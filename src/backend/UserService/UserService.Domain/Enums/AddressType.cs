namespace UserService.Domain.Enums
{
    public enum AddressType
    {
        /// <summary>
        /// A billing address, typically used for invoices and payment.
        /// </summary>
        Billing = 1,

        /// <summary>
        /// A shipping address, used for delivering physical goods.
        /// </summary>
        Shipping = 2,

        /// <summary>
        /// For B2B or composer
        /// </summary>
        Office = 3,

        /// <summary>
        /// Others
        /// </summary>
        Other = 99
    }
}