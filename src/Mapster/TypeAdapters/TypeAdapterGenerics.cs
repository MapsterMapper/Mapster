using Mapster.TypeAdapterConfigs;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Mapster
{
    public static class FrozenTypeAdapter<TSource, TDestination>
    {
        public static Func<TSource, TDestination> Map = _ => default(TDestination)!;
        public static Func<TSource, TDestination, TDestination> MapToTarget = (_, __) => default(TDestination)!;
    }

    // not impliment
    internal static class FrozenTypeAdapterProjection<TSource, TDestination>
    {
        static FrozenTypeAdapterProjection()
        {
            Expression<Func<TSource, TDestination>> template = src => Default(src);
            Projection = (MethodCallExpression)template.Body;
        }

        public static MethodCallExpression Projection;

        public static TDestination Default(TSource source) => default(TDestination)!;
    }

    public static class FrozenDynamicHelper<TDestination>
    {
        private static readonly ConcurrentDictionary<Type, Func<object, TDestination>> _cache = new();

        public static TDestination Map<TSource> (TSource source)
        {
            return FrozenTypeAdapter<TSource, TDestination>.Map(source);
        }

        public static TDestination Map(object source)
        {
            if (FrozenGlobalConfig.Snapshot != null)
            {
                return _cache.GetOrAdd(
                   source.GetType(),
                   static t =>
                   {
                       var param = MapsterGlobalConfig.GetParamForType(typeof(object)).Source;

                       //update Cache from not include To RuleMapType;
                       FrozenGlobalConfig.Snapshot.GetMapFunction(t, typeof(TDestination));

                       var mapMethod = typeof(FrozenDynamicHelper<TDestination>)
                           .GetMethods(BindingFlags.Public | BindingFlags.Static)
                           .Single(m => m.IsGenericMethodDefinition && m.Name == nameof(Map))
                           .MakeGenericMethod(t);

                       return Expression.Lambda<Func<object, TDestination>>(
                               Expression.Call(mapMethod, Expression.Convert(param, t)),
                               param)
                           .Compile();
                   })
               (source);
            }

            else
                return default(TDestination)!;
        }
    }
}
