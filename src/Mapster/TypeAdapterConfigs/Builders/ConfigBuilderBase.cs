using Mapster.Adapters;
using System;
using System.Collections.Generic;

namespace Mapster.TypeAdapterConfigs.Builders
{
    /// <summary>
    /// Common base for all builder flavors. Holds the shared engine;
    /// the flavor itself is defined by which feature markers the
    /// concrete builder implements.
    /// </summary>
    public abstract class ConfigBuilderBase : IConfigBuilderStepsCore
    {
        private readonly ConfigBuilderEngine _engine = new();

        protected static Action<TypeAdapterSetter> WhenSetupActionEmpty = _ => { };

        void IConfigBuilderStepsCore.RegisterPropertyStep<T>(
            string propertyKey, string displayValue, T value, Action<BuilderTypeAdapterConfig, T> apply)
            => _engine.AddPropertyStep(propertyKey, displayValue, value, apply);

        void IConfigBuilderStepsCore.RegisterMappingStep(
            MappingKind kind, string name, Type sourceType, Type destinationType, bool twoWays, Action<BuilderTypeAdapterConfig> apply)
            => _engine.AddMappingStep(kind, name, sourceType, destinationType, twoWays, apply);

        void IConfigBuilderStepsCore.RegisterStep(string name, Action<BuilderTypeAdapterConfig> apply)
            => _engine.AddStep(name, apply);

        public void RegisterAdapterStep<TAdapter>(string name, Func<TAdapter> adapterFactory, Action<BuilderTypeAdapterConfig, TAdapter> apply) where TAdapter : BaseAdapter
            => _engine.AddAdapterStep(name, adapterFactory, apply);

        public IReadOnlyList<string> GetSteps() => _engine.GetSteps();

        protected (BuilderTypeAdapterConfig Config, IReadOnlyList<string> Steps) InitBuild() => _engine.InitBuild();

        public virtual (BuilderTypeAdapterConfig Config, IReadOnlyList<string> Steps) Build() => _engine.Build();

        
    }
}
