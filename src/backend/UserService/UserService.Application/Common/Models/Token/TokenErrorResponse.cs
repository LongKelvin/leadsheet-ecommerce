namespace UserService.Application.Common.Models.Token
{
    public class TokenErrorResponse
    {
        public string Error { get; set; } = "invalid_grant";
        public string ErrorDescription { get; set; } = string.Empty;
    }
}