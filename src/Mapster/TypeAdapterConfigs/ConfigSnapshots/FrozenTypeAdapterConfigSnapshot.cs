using Mapster.Models;
using Mapster.TypeAdapterConfigs;
using Mapster.TypeAdapterConfigs.Builders;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Mapster
{
    public class FrozenTypeAdapterConfigSnapshot : BaseConfigSnapshot
    {
        private static readonly Expression _self =
               Expression.Field(null, typeof(FrozenGlobalConfig).GetField(nameof(FrozenGlobalConfig.Snapshot))!);

        internal FrozenTypeAdapterConfigSnapshot(BuilderTypeAdapterConfig init) 
        {
            TemplateRules = MapsterGlobalConfig.RulesTemplate;
            Compiler = init.Compiler;
            BoolSettings = init.BoolSettings.ToImmutableDictionary();
            RuleMap = init.NewRuleMaps;
            DefaultSettingsRule = init.DefaultRule;
            AdapterRules = init.InsertAdapterRules;
            CustomSettingsRules = init.InsertCustomRules;
        }
        internal FrozenTypeAdapterConfigSnapshot(FrozenTypeAdapterConfigSnapshot old, BuilderTypeAdapterConfig patch) 
        {

        }



        #region Cache
        internal readonly ConcurrentDictionary<TypeTuple, Delegate> _mapDict = new();
        internal readonly ConcurrentDictionary<TypeTuple, Delegate> _mapToTargetDict = new();
        internal readonly ConcurrentDictionary<TypeTuple, MethodCallExpression> _projectionDict = new();

        // Legasy from supported standart mapping pipeline
        internal readonly ConcurrentDictionary<TypeTuple, Delegate> _dynamicMapDict = new();

        /// <summary>
        /// Automatically generated mappers for types
        /// </summary>
        internal readonly ConcurrentDictionary<TypeTuple,byte> _NotRuleMapMappers = new();

        protected override Expression CreateSelfExpression() => _self;
        protected override void InvalidateGenericCacheMapFunc(TypeTuple tuple)
        {
            var field = typeof(FrozenTypeAdapter<,>).MakeGenericType(tuple.Source, tuple.Destination).GetField("Map");
            field!.SetValue(null, _mapDict[tuple]);
        }

        private void InvalidateGenericCacheMapToTargetFunc(TypeTuple tuple)
        {
            var field = typeof(FrozenTypeAdapter<,>).MakeGenericType(tuple.Source, tuple.Destination).GetField("MapToTarget");
            field!.SetValue(null, _mapToTargetDict[tuple]);
        }

        protected override bool TryGetInvokeCacheDynamicMapFunc(Type destinationType, Expression p1, out Expression? invoker)
        {
            var dispatch = typeof(FrozenDynamicHelper<>).MakeGenericType(destinationType)
                                  .GetMethod(nameof(FrozenDynamicHelper<object>.Map),
                                    BindingFlags.Public | BindingFlags.Static, null,
                                    new[] { typeof(object) }, null)!;
            invoker = Expression.Call(dispatch, p1);

            return true;
        }

        protected override bool TryGetInvokeGenericCacheMapFunc(TypeTuple tuple, out Expression? invoker)
        {
            var field = typeof(FrozenTypeAdapter<,>).MakeGenericType(tuple.Source, tuple.Destination).GetField("Map");
            invoker = Expression.Field(null, field!);
            return true;
        }

        protected override bool TryGetInvokeGenericCacheMapToTargetFunc(TypeTuple tuple, out Expression? invoker)
        {
            var field = typeof(FrozenTypeAdapter<,>).MakeGenericType(tuple.Source, tuple.Destination).GetField("MapToTarget");
            invoker = Expression.Field(null, field!);

            return true;
        }


        protected override Delegate AddOrGetMapFuncFromCache(TypeTuple tuple, bool forceAdd = false)
        {
            if (!_mapDict.TryGetValue(tuple, out var del))
            {
                del = AddToHash(_mapDict, tuple, tuple => Compiler(CreateMapExpression(tuple, MapType.Map)));
                if (!RuleMap.ContainsKey(tuple))
                {
                    _NotRuleMapMappers[tuple] = new byte();
                    InvalidateGenericCacheMapFunc(tuple);
                }    
            }    
                

            return del;
        }

        protected override Delegate AddOrGetMapToTargetFuncFromCache(TypeTuple tuple, bool forceAdd = false)
        {
            if (!_mapToTargetDict.TryGetValue(tuple, out var del))
            {
                del = AddToHash(_mapToTargetDict, tuple, tuple => Compiler(CreateMapExpression(tuple, MapType.MapToTarget)));

                if (!RuleMap.ContainsKey(tuple))
                {
                    _NotRuleMapMappers[tuple] = new byte();
                    InvalidateGenericCacheMapToTargetFunc(tuple);
                }
            }
                

            return del;
        }

        protected override MethodCallExpression AddOrGetProjectionFuncFromCache(TypeTuple tuple, bool forceAdd = false)
        {
            if (!RuleMap.ContainsKey(tuple))
                _NotRuleMapMappers[tuple] = new byte();

            if (!_projectionDict.TryGetValue(tuple, out var del))
                del = AddToHash(_projectionDict, tuple, CreateProjectionCallExpression);

            return del;
        }

        // Legasy from supported standart mapping pipeline
        protected override Func<object, TDestination> AddOrGetGetDynamicMapFunction<TDestination>(Type sourceType, bool forceAdd = false)
        {
            var tuple = new TypeTuple(sourceType, typeof(TDestination));

            if (!RuleMap.ContainsKey(tuple))
                _NotRuleMapMappers[tuple] = new byte();

            if (!_dynamicMapDict.TryGetValue(tuple, out var del))
                del = AddToHash(_dynamicMapDict, tuple, tuple => Compiler(CreateDynamicMapExpression(tuple)));

            return (Func<object, TDestination>)del;
        }

        protected override void InvalidateGenericCacheInvokeMappers(TypeTuple tuple, MapType mapType)
        {
            if (!RuleMap.ContainsKey(tuple))
            {
                if (mapType == MapType.MapToTarget && !_mapToTargetDict.ContainsKey(tuple))
                    AddOrGetMapToTargetFuncFromCache(tuple);
                if (mapType == MapType.Map && !_mapDict.ContainsKey(tuple))
                    AddOrGetMapFuncFromCache(tuple);
            }
        }

        #endregion Cache

        #region Compile

        /// <summary>
        /// Validates and cache mapping instructions.
        /// </summary>
        /// <param name="failFast">A boolean parameter that determines whether exceptions should be thrown immediately when mapping errors occur or whether to collect and aggregate them. The default value is true.</param>
        /// <exception cref="AggregateException"></exception>
        public void Compile(bool failFast = true)
        {
            var exceptions = new List<Exception>();
            var keys = RuleMap.Keys.ToList();

            foreach (var key in keys)
            {
                try
                {
                    if (key.Source == typeof(void))
                        continue;

                    if (key.Source.ContainsGenericParameters || key.Destination.ContainsGenericParameters)
                        continue;

                    _mapDict[key] = Compiler(CreateMapExpression(key, MapType.Map));
                    _mapToTargetDict[key] = Compiler(CreateMapExpression(key, MapType.MapToTarget));

                    InvalidateGenericCacheMapFunc(key);
                    InvalidateGenericCacheMapToTargetFunc(key);
                }
                catch (Exception ex)
                {
                    if (failFast)
                    {
                        throw;
                    }

                    exceptions.Add(ex);
                }
            }

            if (exceptions.Count > 0)
            {
                throw new AggregateException(exceptions);
            }
        }

        /// <summary>
        /// Validates and cache mapping instructions for queryable.
        /// </summary>
        public void CompileProjection()
        {
            var keys = RuleMap.Keys.ToList();
            foreach (var key in keys)
            {
                _projectionDict[key] = CreateProjectionCallExpression(key);
            }
        }

        #endregion Compile
    }
}
