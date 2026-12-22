using Mapster.Adapters;
using Mapster.Models;
using Mapster.TypeAdapterConfigs.Builders;
using Mapster.TypeAdapterSetters;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Linq.Expressions;

namespace Mapster.Cache
{
    public partial class SettingsCacheStorage
    {
        #region PrivateMembers 
        private readonly ITypeAdapterConfig _config;
        private readonly object _lock = new();
        private ulong _Version = 0;

        private Func<LambdaExpression, Delegate> _Compiler;
        private TypeAdapterRule DefaultSettingsRule;

        #region Settings 
        private ImmutableArray<TypeAdapterRule> TemplateRules;
        private ImmutableArray<TypeAdapterRule> AdapterRules = ImmutableArray<TypeAdapterRule>.Empty;
        private ImmutableList<TypeAdapterRule> CustomSettingsRules = ImmutableList<TypeAdapterRule>.Empty;
        private ImmutableDictionary<TypeTuple, TypeAdapterRule> RuleMap = ImmutableDictionary<TypeTuple, TypeAdapterRule>.Empty;
        private ImmutableDictionary<string, bool> BoolSettings = ImmutableDictionary<string, bool>.Empty;
        #endregion Settings

        #region Cache
        private readonly ConcurrentDictionary<Type, MappingTypeModel> TypeMemberModelsCache = new();
        private TypeAdapterGlobalConfigSnapshot? _cachedGlobalSnapShot;
        private TypeAdapterConfigSnapshot? _cachedSnapShot;

        private readonly Dictionary<TypeTuple, Delegate> _mapCache = new();
        private readonly Dictionary<TypeTuple, Delegate> _mapToTargetCache = new();
        private readonly Dictionary<TypeTuple, Delegate> _ProjectionCache = new();
        private readonly Dictionary<TypeTuple, Delegate> _dynamicMapCache = new();
        #endregion Cache
        
        private ulong UpdateAndGetVersion() { _Version = ++_Version; return _Version; }
        private void UpdateVersion() { _Version = ++_Version; }

        private static TypeAdapterRule CreateDefaultRule(TypeAdapterSettings? settings = null)
        {
            //Func<PreCompileArgument, int?> priority = arg => -100;

            //return settings == null
            //    ? new TypeAdapterRule(priority)
            //    : new TypeAdapterRule(priority, settings);

            return CreateRuleHelper.CreateDefaultRule(settings);
        }


        private static TypeAdapterRule CreateDestinationTypeRule(TypeTuple key, TypeAdapterSettings? settings = null)
        {
            //Func<PreCompileArgument, int?> priority = arg => arg.DestinationType.GetSubclassDistance(key.Destination, true);

            //return settings == null
            //    ? new TypeAdapterRule(priority)
            //    : new TypeAdapterRule(priority, settings);

            return CreateRuleHelper.CreateDestinationTypeRule(key, settings);
        }
        private TypeAdapterRule CreateTypeTupleRule(TypeTuple key, TypeAdapterSettings? settings = null)
        {
            //Func<PreCompileArgument, int?> priority =
            //    arg =>
            //    {
            //        var score1 = arg.DestinationType.GetSubclassDistance(key.Destination, GetBoolSetting(nameof(TypeAdapterConfig.AllowImplicitDestinationInheritance)));
            //        if (score1 == null)
            //            return null;
            //        var score2 = arg.SourceType.GetSubclassDistance(key.Source, GetBoolSetting(nameof(TypeAdapterConfig.AllowImplicitSourceInheritance)));
            //        if (score2 == null)
            //            return null;
            //        return score1.Value + score2.Value;
            //    };

            //return settings == null
            //    ? new TypeAdapterRule(priority)
            //    : new TypeAdapterRule(priority, settings);

            return CreateRuleHelper.CreateTypeTupleRule(key,
                GetBoolSetting(nameof(TypeAdapterConfig.AllowImplicitDestinationInheritance)),
                GetBoolSetting(nameof(TypeAdapterConfig.AllowImplicitSourceInheritance)),
                settings);
        }

        private TypeAdapterSettings GetSettings(TypeTuple types, bool isForceNewConfig = false)
        {
            TypeAdapterSettings? clonedConfig = null;
            TypeAdapterRule? ruleMap = null;

            if (types.Source == typeof(MapsterCacheMarker)
                && types.Destination == typeof(DefaultOnlySetter))
                return GetDefaultSetterSettings(types, isForceNewConfig);

            RuleMap.TryGetValue(types, out ruleMap);

            if (!isForceNewConfig)
                clonedConfig = ruleMap?.Settings.Clone();
                   
            ruleMap = types.Source == typeof(void)
                ? CreateDestinationTypeRule(types, clonedConfig)
                : CreateTypeTupleRule(types, clonedConfig);


            ruleMap.Settings.StorageVersion = UpdateAndGetVersion();
            //Rules.Add(ruleMap);

            RuleMap = RuleMap.SetItem(types, ruleMap);
                      
            ruleMap.Settings.SourceType = types.Source;
            ruleMap.Settings.DestinationType = types.Destination;

            return ruleMap.Settings;
        }
        private TypeAdapterSettings GetDefaultSetterSettings(TypeTuple types, bool isForceNewConfig = false)
        {
            var clonedConfig = isForceNewConfig ? null :
                DefaultSettingsRule?.Settings.Clone();

            var ruleMap = CreateDefaultRule(clonedConfig);

            ruleMap.Settings.StorageVersion = UpdateAndGetVersion();
            ruleMap.Settings.SourceType = types.Source;
            ruleMap.Settings.DestinationType = types.Destination;

            DefaultSettingsRule = ruleMap;

            return ruleMap.Settings;
        }

        //private void Remove(TypeTuple key)
        //{
        //    RuleMap.TryGetValue(key, out var rule);
        //    if (rule != null)
        //    {
        //       // Rules.Remove(rule);
        //       // RuleMap.Remove(key);
        //    }
        //  //  _mapCache.Remove(key);
        //  //  _mapToTargetCache.Remove(key);
        //  //  _ProjectionCache.Remove(key);
        //  //  _dynamicMapCache.Remove(key);
        //}

        #endregion PrivateMembers


        public ulong Version => _Version;
        public IReadOnlyCollection<TypeAdapterRule> Rules => this;
        public SettingsCacheStorage(ImmutableArray<TypeAdapterRule> ruleTemplates, ITypeAdapterConfig config)
        {
            TemplateRules = ruleTemplates;
            var setting = TypeAdapterSettings.CreateDefault;
            _config = config;
        }

        internal SettingsCacheStorage(ITypeAdapterConfigSnapshot configSnapshot, ITypeAdapterConfig config)
        {
            _Version = configSnapshot.Version;
            DefaultSettingsRule = configSnapshot.DefaultSettingsRule;
            TemplateRules = configSnapshot.TemplateRules;
            AdapterRules = configSnapshot.AdapterRules.ToImmutableArray();
            CustomSettingsRules = configSnapshot.CustomSettingsRules.ToImmutableList();
            RuleMap = configSnapshot.RuleMap.ToImmutableDictionary();
            BoolSettings = configSnapshot.BoolSettings.ToImmutableDictionary();
            _Compiler = configSnapshot.Compiler;
            //CompiledRule = configSnapshot.CompiledRule;
            TypeMemberModelsCache = configSnapshot.TypeMemberModelsCache;
            _config = config;
        }

        public void SetBoolSetting(string name, bool value)
        {
            lock (_lock)
            {
                BoolSettings.TryGetValue(name, out var data);

                if(value != data)
                {
                    BoolSettings = BoolSettings.SetItem(name, value);
                    UpdateVersion();
                }
            }
        }
 

        public bool GetBoolSetting(string name) { BoolSettings.TryGetValue(name, out var data); return data; }

        public void SetCompiler(Func<LambdaExpression, Delegate> compiler)
        {
            lock (_lock)
            {
                _Compiler = compiler;
            }
        }

        public Func<LambdaExpression, Delegate> GetCompiler => _Compiler;
        
        public TypeAdapterSetter<TSource, TDestination> GetNewConfigSetter<TSource, TDestination>(TypeTuple tuple, ITypeAdapterConfig config)
        {
            lock (_lock)
            {
                Remove(tuple);
                return new TypeAdapterSetter<TSource, TDestination>(GetSettings(tuple,true), config);
            }
        }

        public TypeAdapterSetter GetNewConfigSetter(TypeTuple tuple, ITypeAdapterConfig config)
        {
            lock (_lock)
            {
                Remove(tuple);
                return new TypeAdapterSetter(GetSettings(tuple,true), config);
            }
        }

        public TypeAdapterSetter<TSource, TDestination> GetForTypeSetter<TSource, TDestination>(TypeTuple tuple, ITypeAdapterConfig config)
        {
            lock (_lock)
            {
                return new TypeAdapterSetter<TSource, TDestination>(GetSettings(tuple), config);
            }
        }

        public TypeAdapterSetter GetForTypeSetter(TypeTuple tuple, ITypeAdapterConfig config)
        {
            lock (_lock)
            {
                return new TypeAdapterSetter(GetSettings(tuple), config);
            }
        }

        public TypeAdapterSetter<TDestination> GetForDestinationTypeSetter<TDestination>(TypeTuple tuple, ITypeAdapterConfig config)
        {
            lock (_lock)
            {
                return new TypeAdapterSetter<TDestination>(GetSettings(tuple), config);
            }
        }

        public DestinationTypeOnlySetter GetForDestinationTypeSetter(TypeTuple tuple, ITypeAdapterConfig config)
        {
            lock (_lock)
            {
                return new DestinationTypeOnlySetter(GetSettings(tuple), config);
            }
        }



        public void AddAdapter(BaseAdapter adapter)
        {
            lock (_lock)
            {
                AdapterRules = AdapterRules.Add(adapter.CreateRule());
                UpdateVersion();
            }
        }

        public void AddCustomRule(TypeAdapterRule rule)
        {
            lock (_lock)
            {
                CustomSettingsRules = CustomSettingsRules.Add(rule);
                UpdateVersion();
            }
        }

        public ImmutableDictionary<TypeTuple, TypeAdapterRule> GetRuleMap
        {
            get
            {
                lock (_lock)
                {
                    // need cache 
                    return ImmutableDictionary.CreateRange<TypeTuple, TypeAdapterRule>(RuleMap);
                }
            }
        }

        public ConcurrentDictionary<Type, MappingTypeModel> GetTypeMemberModelsCache => TypeMemberModelsCache;

        public TypeAdapterRule GetCompiledRule(TypeTuple types, TypeAdapterSettings settings)
        {
            var ruleMap = types.Source == typeof(void)
                 ? CreateDestinationTypeRule(types, settings)
                 : CreateTypeTupleRule(types, settings);

            return ruleMap;
        }
             
        public void Clear()
        {
            lock (_lock)
            {
                RuleMap = RuleMap.Clear();
                UpdateVersion();
            }
        }

        public void Remove(TypeTuple types)
        {
            lock (_lock)
            {
                RuleMap = RuleMap.Remove(types);
                UpdateVersion();
            }
        }

        private TypeAdapterGlobalConfigSnapshot GetGlobalSnapShot() 
        {
            lock ( _lock)
            {
                if (_cachedGlobalSnapShot == null || _cachedGlobalSnapShot?.Version != _Version)
                    _cachedGlobalSnapShot = new TypeAdapterGlobalConfigSnapshot()
                    {
                        Version = this._Version,
                        BoolSettings = this.BoolSettings,

                        TemplateRules = this.TemplateRules,
                        AdapterRules = this.AdapterRules,
                        CustomSettingsRules = this.CustomSettingsRules,
                        RuleMap = this.RuleMap,
                        DefaultSettingsRule = this.DefaultSettingsRule,

                        Compiler = _Compiler,
                        Config = _config,
                        TypeMemberModelsCache = this.TypeMemberModelsCache,

                        //CacheCompiledTypesSettings = 
                        //_cachedSnapShot != null 
                        //    && _cachedSnapShot?.DefaultSettingsRule == DefaultSettingsRule
                        //    ? new(
                        //        _cachedSnapShot.CacheCompiledTypesSettings
                        //        .Where(x => !RuleMap.ContainsKey(x.Key))
                        //        )
                        //    : new()
                    };

                return _cachedGlobalSnapShot;
            }
        }


        private TypeAdapterConfigSnapshot GetSnapShot()
        {
            lock (_lock)
            {
                if (_cachedSnapShot == null || _cachedSnapShot?.Version != _Version)
                    _cachedSnapShot = new TypeAdapterConfigSnapshot()
                    {
                        Version = this._Version,
                        BoolSettings = this.BoolSettings,

                        TemplateRules = this.TemplateRules,
                        AdapterRules = this.AdapterRules,
                        CustomSettingsRules = this.CustomSettingsRules,
                        RuleMap = this.RuleMap,
                        DefaultSettingsRule = this.DefaultSettingsRule,

                        Compiler = _Compiler,
                        Config = _config,
                        TypeMemberModelsCache = this.TypeMemberModelsCache,

                        //CacheCompiledTypesSettings = 
                        //_cachedSnapShot != null 
                        //    && _cachedSnapShot?.DefaultSettingsRule == DefaultSettingsRule
                        //    ? new(
                        //        _cachedSnapShot.CacheCompiledTypesSettings
                        //        .Where(x => !RuleMap.ContainsKey(x.Key))
                        //        )
                        //    : new()
                    };

                return _cachedSnapShot;
            }
        }



        internal TypeAdapterConfigSnapshot ApplyPatch(BuilderTypeAdapterConfig patch)
        {
            lock (_lock)
            {
                var version = UpdateAndGetVersion();

                if(patch.NewRuleMaps.Count != 0 
                    || patch.UpdateRuleMaps.Count != 0)
                {
                    foreach (var item in patch.NewRuleMaps)
                    {
                        item.Value.Settings.StorageVersion = version;
                        item.Value.Settings.IsReadOnly = true;
                    }

                    foreach (var item in patch.UpdateRuleMaps)
                    {
                        if (RuleMap.TryGetValue(item.Key, out var rule))
                        {
                            var settingsClone = rule.Settings.Clone();
                            settingsClone.Apply(item.Value.Settings);
                            settingsClone.StorageVersion = version;
                            settingsClone.IsReadOnly = true;
                            item.Value.Settings = settingsClone;
                        }
                        else
                        {
                            item.Value.Settings.StorageVersion = version;
                            item.Value.Settings.IsReadOnly = true;
                        }
                    }
                    RuleMap = RuleMap.SetItems(patch.NewRuleMaps.Concat(patch.UpdateRuleMaps));
                }


                if(patch.DefaultRule != null)
                {
                    var cloneSettings = DefaultSettingsRule.Settings.Clone();
                    cloneSettings.Apply(patch.DefaultRule.Settings);
                    cloneSettings.StorageVersion = version;
                    cloneSettings.IsReadOnly = true;
                    DefaultSettingsRule = CreateRuleHelper.CreateDefaultRule(cloneSettings);
                }

                if(patch.Compiler != null)
                    _Compiler = patch.Compiler;


                if (patch.InsertAdapterRules.Count != 0)
                {
                    foreach (var item in patch.InsertAdapterRules)
                    {
                        item.Settings.StorageVersion = version;
                        item.Settings.IsReadOnly = true;
                    }

                    AdapterRules = AdapterRules.AddRange(patch.InsertAdapterRules);
                }

                if (patch.InsertCustomRules.Count != 0)
                {
                    foreach (var item in patch.InsertCustomRules)
                    {
                        item.Settings.StorageVersion = version;
                        item.Settings.IsReadOnly = true;
                    }

                    CustomSettingsRules = CustomSettingsRules.AddRange(patch.InsertCustomRules);
                }

                if(patch.BoolSettings.Count != 0)
                    BoolSettings = BoolSettings.SetItems(patch.BoolSettings);

               return GetSnapShot();
            }
        }

        public TypeAdapterGlobalConfigSnapshot GetGlobalSnapshot => GetGlobalSnapShot();

        public TypeAdapterConfigSnapshot GetSnapshot => GetSnapShot();
    }
}
