namespace Shared.Common.Extensions
{
    public static class EnumExtensions
    {
        public static IEnumerable<T> GetAll<T>() where T : Enum
        {
            return Enum.GetValues(typeof(T)).Cast<T>();
        }
    }

}
