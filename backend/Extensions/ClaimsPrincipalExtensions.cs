using System.Security.Claims;

namespace backend.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static bool TryGetUserId(this ClaimsPrincipal user, out int userId)
        {
            userId = 0;

            var idValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idValue, out userId);
        }
    }
}
