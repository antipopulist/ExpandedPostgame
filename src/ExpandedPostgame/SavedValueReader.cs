using Newtonsoft.Json.Linq;
namespace Reman.ExpandedPostgame
{
    internal static class SavedValueReader
    {
        internal static T Read<T>(object value) where T:class,new()
        {
            if(value==null)return new T();
            if(value is T typed)return typed;
            if(value is JToken token)return token.ToObject<T>() ?? new T();
            throw new System.InvalidCastException("Unexpected saved value type: "+value.GetType().FullName);
        }
    }
}
