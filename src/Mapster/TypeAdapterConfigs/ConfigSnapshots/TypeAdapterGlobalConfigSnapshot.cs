using Mapster.Models;
using Mapster.TypeAdapterConfigs.ConfigSnapshots;
using System;
using System.Linq.Expressions;

namespace Mapster
{
    public sealed class TypeAdapterGlobalConfigSnapshot : BaseNotStrictConfigSnapshot
    {
        private static readonly Expression _self = 
           Expression.Property(
               Expression.Property(null, typeof(MapsterGlobalConfig).GetProperty(nameof(MapsterGlobalConfig.GlobalSettings))!), 
               nameof(MapsterGlobalConfig.GlobalSettings.GetGlobalSnapshot));

        #region CacheFunc
        protected override Expression CreateSelfExpression() => _self;

        protected override void InvalidateGenericCacheInvokeMappers(TypeTuple tuple, MapType mapType)
        {
            //
        }

        protected override void InvalidateGenericCacheMapFunc(TypeTuple tuple)
        {
            var field = typeof(TypeAdapter<,>).MakeGenericType(tuple.Source, tuple.Destination).GetField("Map");
            field!.SetValue(null, _mapDict[tuple]);
        }

        protected override bool TryGetInvokeCacheDynamicMapFunc(Type destinationType, Expression p1, out Expression? invoker)
        {
            invoker = null;

            return false;
        }

        protected override bool TryGetInvokeGenericCacheMapFunc(TypeTuple tuple, out Expression? invoker)
        {
            var property = typeof(TypeAdapter<,>).MakeGenericType(tuple.Source, tuple.Destination).GetField("Map");
            invoker = Expression.Field(null, property);
            return true;
        }

        protected override bool TryGetInvokeGenericCacheMapToTargetFunc(TypeTuple tuple, out Expression? invoker)
        {
            invoker = null;
            return false;
        }

        #endregion CacheFunc

    }
}
