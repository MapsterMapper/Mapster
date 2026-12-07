using Mapster.Adapters;
using Mapster.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq.Expressions;

namespace Mapster
{
    public static class MapsterGlobalConfig
    {
        public static ImmutableArray<TypeAdapterRule> RulesTemplate { get; } = RuleTemplateBuilder().ToImmutable();
        public static Func<LambdaExpression, Delegate> DefaultCompiler = lambda => lambda.Compile();

        public static TypeAdapterConfig GlobalSettings { get; } = new TypeAdapterConfig();


        internal static FuncParamsGroup GetParamForType(Type type)
        {
           return _funcParamsForTypes.GetOrAdd(type, new FuncParamsGroup(type));
        }

        internal static FuncParamsGroup GetParamForType<Type>()
        {
            return _funcParamsForTypes.GetOrAdd(typeof(Type), new FuncParamsGroup(typeof(Type)));
        }

        private static ConcurrentDictionary<Type, FuncParamsGroup> _funcParamsForTypes = new();
        private static ImmutableArray<TypeAdapterRule>.Builder RuleTemplateBuilder()
        {
            var result = ImmutableArray.CreateBuilder<TypeAdapterRule>();

            result.Add(new PrimitiveAdapter().CreateRule());                //-210
            result.Add(new ClassAdapter().CreateRule());                    //-200
            result.Add(new NotSelfCreationAdapter().CreateRule());          //-150          
            result.Add(new RecordTypeAdapter2().CreateRule());              //-149
            result.Add(new ReadOnlyInterfaceAdapter().CreateRule());        //-148
            result.Add(new CollectionAdapter().CreateRule());               //-125
            result.Add(new DictionaryAdapter().CreateRule());               //-124
            result.Add(new ArrayAdapter().CreateRule());                    //-123
            result.Add(new MultiDimensionalArrayAdapter().CreateRule());    //-122
            result.Add(new ObjectAdapter().CreateRule());                   //-111
            result.Add(new StringAdapter().CreateRule());                   //-110
            result.Add(new EnumAdapter().CreateRule());                     //-109
            result.Add(new NullableAdapter().CreateRule());                 // 0

            //fallback rules
            result.Add(new ReadOnlyTypeAdapterRule((arg => -200), TypeAdapterSettingsFactory.GetFallBackReadOnlySettings));

            //dictionary accessor
            var dSettings = TypeAdapterSettingsFactory.GetRuleMapSettings(new TypeTuple(typeof(DictionaryAdapter), typeof(DictionaryAdapter)));
            //dSettings.SourceType = typeof(DictionaryAdapter);
            //dSettings.DestinationType = typeof(DictionaryAdapter);
            dSettings.ValueAccessingStrategies.Add(ValueAccessingStrategy.CustomResolverForDictionary);
            dSettings.ValueAccessingStrategies.Add(ValueAccessingStrategy.Dictionary);

            
            result.Add(
                    new ReadOnlyTypeAdapterRule(
                        (arg => arg.SourceType.GetDictionaryType()?.GetGenericArguments()[0] == typeof(string) ? DictionaryAdapter.DefaultScore : (int?)null),
                        dSettings)
                    );

           return result;
        }

    }
}
