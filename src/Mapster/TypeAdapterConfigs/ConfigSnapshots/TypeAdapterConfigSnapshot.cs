using Mapster.Models;
using Mapster.TypeAdapterConfigs.ConfigSnapshots;
using System;
using System.Linq.Expressions;

namespace Mapster
{
    public class TypeAdapterConfigSnapshot : BaseNotStrictConfigSnapshot
    {
        protected override Expression CreateSelfExpression()
        {
            return Expression.Constant(this);
        }

        protected override void InvalidateGenericCacheInvokeMappers(TypeTuple tuple, MapType mapType)
        {
           //
        }

        protected override void InvalidateGenericCacheMapFunc(TypeTuple tuple)
        {
            // skip not access to global static cache 
        }

        protected override bool TryGetInvokeCacheDynamicMapFunc(Type destinationType, Expression p1, out Expression? invoker)
        {
            invoker = null;
            return false;
        }

        protected override bool TryGetInvokeGenericCacheMapFunc(TypeTuple tuple, out Expression? invoker)
        {
           invoker = null;
           return false;
        }

        protected override bool TryGetInvokeGenericCacheMapToTargetFunc(TypeTuple tuple, out Expression? invoker)
        {
            invoker = null;
            return false;
        }
    }
}
