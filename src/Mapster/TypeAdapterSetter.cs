using Mapster.Adapters;
using Mapster.Models;
using Mapster.TypeAdapterSetters;
using Mapster.Utils;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Mapster
{
    [AdaptWith(AdaptDirectives.DestinationAsRecord)]
    public class TypeAdapterSetter : DestinationTypeOnlySetter
    {
        //protected const string SourceParameterName = "source";
        //protected const string ResultParameterName = "result";
        //protected const string DestinationParameterName = "destination";

        public new ISourceToDestinationTypeAdapterSettings Settings => OriginSettings;
       // public readonly TypeAdapterConfig Config;
        public TypeAdapterSetter(TypeAdapterSettings OriginSettings, ITypeAdapterConfigRuleProducer config): base(OriginSettings,config)
        {
           
        }
    }
    public static class TypeAdapterSetterExtensions
    {
        internal static void CheckCompiled<TSetter>(this TSetter setter) where TSetter : DefaultOnlySetter
        {
            if (setter.Settings.Compiled)
                throw new InvalidOperationException("TypeAdapter.Adapt was already called, please clone or create new TypeAdapterConfig.");
        }

        public static TSetter IsLegasyIgnoreParameterNameMatching<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.IsLegasyIgnoreParameterNameMatching = value;
            return setter;
        }

        public static TSetter AddDestinationTransform<TSetter, TDestinationMember>(this TSetter setter, Expression<Func<TDestinationMember, TDestinationMember>> transform) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.DestinationTransforms.Add(new DestinationTransform
            {
                Condition = t => t == typeof(TDestinationMember),
                TransformFunc = _ => transform,
            });
            return setter;
        }

        public static TSetter AddDestinationTransform<TSetter>(this TSetter setter, DestinationTransform transform) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.DestinationTransforms.Add(transform);
            return setter;
        }

        public static TSetter Ignore<TSetter>(this TSetter setter, params string[] names) where TSetter : DestinationTypeOnlySetter
        {
            setter.CheckCompiled();

            foreach (var name in names)
            {
                setter.Settings.Ignore[name] = new IgnoreDictionary.IgnoreItem();
            }
            return setter;
        }

        public static TSetter IgnoreAttribute<TSetter>(this TSetter setter, params Type[] types) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            foreach (var type in types)
            {
                setter.Settings.ShouldMapMember.Add((member, _) => member.HasCustomAttribute(type) ? (bool?)false : null);
            }
            return setter;
        }

        public static TSetter IgnoredClear<TSetter>(this TSetter setter) where TSetter : DestinationTypeOnlySetter
        {
            setter.CheckCompiled();
            setter.Settings.Ignore.Clear();

            return setter;
        }

        public static TSetter IgnoredRemove<TSetter>(this TSetter setter, params string[] names) where TSetter : DestinationTypeOnlySetter
        {
            setter.CheckCompiled();

            foreach (var name in names)
            {
                setter.Settings.Ignore.TryRemove(name, out _);
            }
            return setter;
        }

        public static TSetter IncludeAttribute<TSetter>(this TSetter setter, params Type[] types) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            foreach (var type in types)
            {
                setter.Settings.ShouldMapMember.Add((member, _) => member.HasCustomAttribute(type) ? (bool?)true : null);
            }
            return setter;
        }

        public static TSetter IgnoreMember<TSetter>(this TSetter setter, Func<IMemberModel, MemberSide, bool> predicate) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.ShouldMapMember.Add((member, side) => predicate(member, side) ? (bool?)false : null);
            return setter;
        }

        public static TSetter IncludeMember<TSetter>(this TSetter setter, Func<IMemberModel, MemberSide, bool> predicate) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.ShouldMapMember.Add((member, side) => predicate(member, side) ? (bool?)true : null);
            return setter;
        }

        public static TSetter ShallowCopyForSameType<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.ShallowCopyForSameType = value;
            return setter;
        }

        public static TSetter DirectAssignmentForSameType<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.DirectAssignmentForSameType = value;
            return setter;
        }

        public static TSetter EnumMappingStrategy<TSetter>(this TSetter setter, EnumMappingStrategy strategy) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.MapEnumByName = strategy == Mapster.EnumMappingStrategy.ByName;
            return setter;
        }

        public static TSetter IgnoreNullValues<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.IgnoreNullValues = value;
            return setter;
        }

        public static TSetter PreserveReference<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.PreserveReference = value;
            return setter;
        }

        public static TSetter NameMatchingStrategy<TSetter>(this TSetter setter, NameMatchingStrategy value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.NameMatchingStrategy = value;
            return setter;
        }

        public static TSetter Map<TSetter, TSourceMember>(
            this TSetter setter, string memberName,
            Expression<Func<TSourceMember>> source) where TSetter : TypeAdapterSetter
        {
            setter.CheckCompiled();

            var invoker = Expression.Lambda(source.Body, Expression.Parameter(typeof(object)));
            setter.Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = memberName,
                Invoker = invoker,
                Condition = null
            });

            return setter;
        }

        public static TSetter Map<TSetter, TSource, TSourceMember>(
            this TSetter setter, string memberName,
            Expression<Func<TSource, TSourceMember>> source) where TSetter : TypeAdapterSetter
        {
            setter.CheckCompiled();

            setter.Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = memberName,
                SourceMemberName = source.GetMemberPath(noError: true),
                Invoker = source,
                Condition = null
            });

            return setter;
        }

        public static TSetter Map<TSetter>(
            this TSetter setter, string destinationMemberName, string sourceMemberName) where TSetter : DestinationTypeOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = destinationMemberName,
                SourceMemberName = sourceMemberName,
                Condition = null
            });

            return setter;
        }

        public static TSetter EnableNonPublicConstructors<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.EnableNonPublicConstructors = value;
            return setter;
        }

        public static TSetter EnableNonPublicMembers<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.EnableNonPublicMembers = value;
            return setter;
        }

        public static TSetter IgnoreNonMapped<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.IgnoreNonMapped = value;
            return setter;
        }

        public static TSetter AvoidInlineMapping<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.AvoidInlineMapping = value;
            return setter;
        }

        public static TSetter RequireDestinationMemberSource<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.RequireDestinationMemberSource = value ? Enums.DestinationMemebers.AllMembers : Enums.DestinationMemebers.None;
            return setter;
        }

        public static TSetter RequireDestinationMemberSource<TSetter>(this TSetter setter, Enums.DestinationMemebers value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.RequireDestinationMemberSource = value;
            return setter;
        }

        public static TSetter GetMemberName<TSetter>(this TSetter setter, Func<IMemberModel, string?> func) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.GetMemberNames.Add((member, _) => func(member));
            return setter;
        }

        public static TSetter GetMemberName<TSetter>(this TSetter setter, Func<IMemberModel, MemberSide, string?> func) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.GetMemberNames.Add(func);
            return setter;
        }

        public static TSetter MapToConstructor<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.MapToConstructor = value ? "*" : null;
            return setter;
        }

        public static TSetter MaxDepth<TSetter>(this TSetter setter, int? value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.MaxDepth = value;
            return setter;
        }

        public static TSetter Unflattening<TSetter>(this TSetter setter, bool value) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.Unflattening = value;
            return setter;
        }

        public static TSetter UseDestinationValue<TSetter>(this TSetter setter, Func<IMemberModel, bool> func) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.UseDestinationValues.Add(func);
            return setter;
        }

        public static TSetter Include<TSetter>(this TSetter setter, Type sourceType, Type destType) where TSetter : TypeAdapterSetter
        {
            setter.CheckCompiled();

            Type baseSourceType = setter.Settings.SourceType ?? typeof(void);
            Type baseDestinationType = setter.Settings.DestinationType ?? typeof(void);

            if (baseSourceType.IsOpenGenericType() && baseDestinationType.IsOpenGenericType())
            {
                if (!sourceType.IsAssignableToGenericType(baseSourceType))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");
                if (!destType.IsAssignableToGenericType(baseDestinationType))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }
            else
            {
                if (!baseSourceType.GetTypeInfo().IsAssignableFrom(sourceType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");

                if (!baseDestinationType.GetTypeInfo().IsAssignableFrom(destType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }

            setter.Config.AddRule(
                new ReadOnlyTypeAdapterRule(
                        (arg =>
                        arg.SourceType == sourceType &&
                        arg.DestinationType == destType ? (int?)100 : null)
                    )
                );

            setter.Settings.Includes.Add(new TypeTuple(sourceType, destType));

            return setter;
        }

        public static TSetter Inherits<TSetter>(this TSetter setter, Type baseSourceType, Type baseDestinationType) where TSetter : TypeAdapterSetter
        {
            setter.CheckCompiled();
                      
            Type derivedSourceType = setter.Settings.SourceType ?? typeof(void);
            Type derivedDestinationType = setter.Settings.DestinationType ?? typeof(void);

            if(baseSourceType.IsOpenGenericType() && baseDestinationType.IsOpenGenericType())
            {
                if (!derivedSourceType.IsAssignableToGenericType(baseSourceType))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");
                if (!derivedDestinationType.IsAssignableToGenericType(baseDestinationType))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }
            else
            {
                if (!baseSourceType.GetTypeInfo().IsAssignableFrom(derivedSourceType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");

                if (!baseDestinationType.GetTypeInfo().IsAssignableFrom(derivedDestinationType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }

            ////if (setter.Config.RuleMap.TryGetValue(new TypeTuple(baseSourceType, baseDestinationType), out var rule))
            //{
            //    setter.Settings.Apply(rule.Settings);
            //}

            setter.Settings.Inherits.Add(new TypeTuple(baseSourceType, baseDestinationType));

            return setter;
        }

        public static TSetter ApplyAdaptAttribute<TSetter>(this TSetter setter, BaseAdaptAttribute attr) where TSetter : TypeAdapterSetter
        {
            if (attr.IgnoreAttributes != null)
                setter.IgnoreAttribute(attr.IgnoreAttributes);
            if (attr.IgnoreNoAttributes != null)
            {
                setter.IgnoreMember((member, _) => !member.GetCustomAttributesData()
                    .Select(it => it.GetAttributeType())
                    .Intersect(attr.IgnoreNoAttributes)
                    .Any());
            }
            if (attr.IgnoreNamespaces != null)
            {
                foreach (var ns in attr.IgnoreNamespaces)
                {
                    setter.IgnoreMember((member, _) => member.Type.Namespace?.StartsWith(ns) == true);
                }
            }
            if (attr.MaxDepth > 0)
                setter.MaxDepth(attr.MaxDepth);
            if (attr.GetBooleanSettingValues(nameof(attr.IgnoreNullValues)) != null)
                setter.IgnoreNullValues(attr.IgnoreNullValues);
            if (attr.GetBooleanSettingValues(nameof(attr.MapToConstructor)) != null)
                setter.MapToConstructor(attr.MapToConstructor);
            if (attr.GetBooleanSettingValues(nameof(attr.PreserveReference)) != null)
                setter.PreserveReference(attr.PreserveReference);
            if (attr.GetBooleanSettingValues(nameof(attr.ShallowCopyForSameType)) != null)
                setter.ShallowCopyForSameType(attr.ShallowCopyForSameType);
            if (attr.GetBooleanSettingValues(nameof(attr.RequireDestinationMemberSource)) != null)
                setter.RequireDestinationMemberSource(attr.RequireDestinationMemberSource);
            return setter;
        }

        public static TSetter IsFinalized<TSetter>(this TSetter setter) where TSetter : DefaultOnlySetter
        {
            setter.CheckCompiled();

            setter.Settings.IsReadOnly = true;
            return setter;
        }
    }

    public class TypeAdapterSetter<TDestination> : DestinationTypeOnlySetter
    {
        internal TypeAdapterSetter(TypeAdapterSettings settings, ITypeAdapterConfigRuleProducer parentConfig)
            : base(settings, parentConfig)
        { }

        public TypeAdapterSetter<TDestination> Ignore(params Expression<Func<TDestination, object?>>[] members)
        {
            this.CheckCompiled();

            foreach (var member in members)
            {
                Settings.Ignore[member.GetMemberPath()!] = new IgnoreDictionary.IgnoreItem();
            }
            return this;
        }

        public TypeAdapterSetter<TDestination> DefaultValue(Expression<Func<TDestination, TDestination>> defaultValue)
        {
            this.CheckCompiled();

            Settings.CustomDefaultValue = defaultValue.Body;

            return this;
        }

        public TypeAdapterSetter<TDestination> Map<TDestinationMember, TSourceMember>(
            Expression<Func<TDestination, TDestinationMember>> member,
            Expression<Func<TSourceMember>> source)
        {
            this.CheckCompiled();

            var invoker = Expression.Lambda(source.Body, Expression.Parameter(typeof(object)));
            if (member.IsIdentity())
            {
                Settings.ExtraSources.Add((ResolverSourceInput)invoker);
                return this;
            }

            Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = member.GetMemberPath()!,
                Invoker = invoker,
                Condition = null
            });
            return this;
        }

        public TypeAdapterSetter<TDestination> Map<TDestinationMember>(
            Expression<Func<TDestination, TDestinationMember>> destinationMember,
            string sourceMemberName)
        {
            this.CheckCompiled();

            if (destinationMember.IsIdentity())
            {
                Settings.ExtraSources.Add((ResolverSourceInput)sourceMemberName);
                return this;
            }

            Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = destinationMember.GetMemberPath()!,
                SourceMemberName = sourceMemberName,
                Condition = null
            });

            return this;
        }

        public TypeAdapterSetter<TDestination> ConstructUsing(Expression<Func<TDestination>> constructUsing)
        {
            this.CheckCompiled();

            Settings.ConstructUsingFactory = arg => constructUsing;

            return this;
        }

        public TypeAdapterSetter<TDestination> BeforeMapping(Action<TDestination> action)
        {
            this.CheckCompiled();

            Settings.BeforeMappingFactories.Add(arg =>
            {
                var p1 = Expression.Parameter(arg.SourceType, SourceParameterName);
                var p2 = Expression.Parameter(arg.DestinationType, ResultParameterName);
                var actionType = action.GetType();
                var actionExp = Expression.Constant(action, actionType);
                var invoke = Expression.Call(actionExp, "Invoke", null, p2);
                return Expression.Lambda(invoke, p1, p2);
            });
            return this;
        }

        public TypeAdapterSetter<TDestination> AfterMapping(Action<TDestination> action)
        {
            this.CheckCompiled();

            Settings.AfterMappingFactories.Add(arg =>
            {
                var p1 = Expression.Parameter(arg.SourceType, SourceParameterName);
                var p2 = Expression.Parameter(arg.DestinationType, ResultParameterName);
                var actionType = action.GetType();
                var actionExp = Expression.Constant(action, actionType);
                var invoke = Expression.Call(actionExp, "Invoke", null, p2);
                return Expression.Lambda(invoke, p1, p2);
            });
            return this;
        }

        public TypeAdapterSetter<TDestination> MapToConstructor(ConstructorInfo ctor)
        {
            this.CheckCompiled();

            if (ctor != null)
            {
                if (!typeof(TDestination).GetTypeInfo().IsAssignableFrom(ctor.DeclaringType!.GetTypeInfo()))
                    throw new ArgumentException("Constructor cannot be assigned to type TDestination", nameof(ctor));

                if (ctor.DeclaringType!.GetTypeInfo().IsAbstract)
                    throw new ArgumentException("Constructor of abstract type cannot be created", nameof(ctor));
            }

            Settings.MapToConstructor = ctor;
            return this;
        }

        public TypeAdapterSetter<TDestination> BeforeMappingInline(Expression<Action<TDestination>> action)
        {
            this.CheckCompiled();

            var lambda = Expression.Lambda(action.Body,
                Expression.Parameter(typeof(object), SourceParameterName),
                action.Parameters[0]);
            Settings.BeforeMappingFactories.Add(arg => lambda);

            return this;
        }

        public TypeAdapterSetter<TDestination> AfterMappingInline(Expression<Action<TDestination>> action)
        {
            this.CheckCompiled();

            var lambda = Expression.Lambda(action.Body,
                Expression.Parameter(typeof(object), SourceParameterName),
                action.Parameters[0]);
            Settings.AfterMappingFactories.Add(arg => lambda);
            return this;
        }

        public TypeAdapterSetter<TDestination> UseDestinationValue<TDestinationMember>(Expression<Func<TDestination, TDestinationMember>> destinationMember)
        {
            this.CheckCompiled();
            var memberName = destinationMember.GetMemberPath()!;

            if (memberName != null)
                Settings.UseDestinationMembers.Add(memberName);

            return this;
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Minor Code Smell", "S4136:Method overloads should be grouped together", Justification = "<Pending>")]
    public class TypeAdapterSetter<TSource, TDestination> : TypeAdapterSetter<TDestination>
    {
        public new ISourceToDestinationTypeAdapterSettings Settings => OriginSettings;

        internal TypeAdapterSetter(TypeAdapterSettings settings, ITypeAdapterConfigRuleProducer parentConfig)
            : base(settings, parentConfig)
        { }

        #region replace for chaining

        public new TypeAdapterSetter<TSource, TDestination> Ignore(params Expression<Func<TDestination, object?>>[] members)
        {
            return (TypeAdapterSetter<TSource, TDestination>)base.Ignore(members);
        }

        public TypeAdapterSetter<TDestination> IgnoredRemove(params Expression<Func<TDestination, object?>>[] members)
        {
            this.CheckCompiled();

            foreach (var member in members)
            {
                Settings.Ignore.TryRemove(member.GetMemberPath()!, out _);
            }
            return this;
        }
        public new TypeAdapterSetter<TSource, TDestination> Map<TDestinationMember, TSourceMember>(
            Expression<Func<TDestination, TDestinationMember>> member,
            Expression<Func<TSourceMember>> source)
        {
            return (TypeAdapterSetter<TSource, TDestination>)base.Map(member, source);
        }

        public new TypeAdapterSetter<TSource, TDestination> Map<TDestinationMember>(
            Expression<Func<TDestination, TDestinationMember>> destinationMember,
            string sourceMemberName)
        {
            return (TypeAdapterSetter<TSource, TDestination>)base.Map(destinationMember, sourceMemberName);
        }

        public new TypeAdapterSetter<TSource, TDestination> ConstructUsing(Expression<Func<TDestination>> constructUsing)
        {
            return (TypeAdapterSetter<TSource, TDestination>)base.ConstructUsing(constructUsing);
        }

        public new TypeAdapterSetter<TSource, TDestination> BeforeMapping(Action<TDestination> action)
        {
            return (TypeAdapterSetter<TSource, TDestination>)base.BeforeMapping(action);
        }

        public new TypeAdapterSetter<TSource, TDestination> AfterMapping(Action<TDestination> action)
        {
            return (TypeAdapterSetter<TSource, TDestination>)base.AfterMapping(action);
        }

        public new TypeAdapterSetter<TSource, TDestination> MapToConstructor(ConstructorInfo ctor)
        {
            return (TypeAdapterSetter<TSource, TDestination>) base.MapToConstructor(ctor);
        }

        public new TypeAdapterSetter<TSource, TDestination> BeforeMappingInline(Expression<Action<TDestination>> action)
        {
            return (TypeAdapterSetter<TSource, TDestination>)base.BeforeMappingInline(action);
        }

        public new TypeAdapterSetter<TSource, TDestination> AfterMappingInline(Expression<Action<TDestination>> action)
        {
            return (TypeAdapterSetter<TSource, TDestination>) base.AfterMappingInline(action);
        }

        #endregion
                
        public TypeAdapterSetter<TSource, TDestination> MapUsing<TDestinationMember, TSourceMember>(
            Expression<Func<TDestination, TDestinationMember>> member,
            Expression<Func<TSource, TSourceMember>> source,
            Action<OverrideTypesSetter<TSourceMember, TDestinationMember>>? configAction = null)
        {
            this.CheckCompiled();

            var invoker = Expression.Lambda(source.Body, Expression.Parameter(typeof(TSource)));
            ISourceToDestinationTypeAdapterSettings? overrideSettings = null;

            if (configAction != null)
            {
                var Tempsetter = new OverrideTypesSetter<TSourceMember, TDestinationMember>(this.Config);
                configAction(Tempsetter);

                overrideSettings = Tempsetter.Settings;
            }

            if (member.IsIdentity())
            {
                Settings.ExtraSources.Add(new ResolverSourceInput(invoker, (OverrideTypesSettings?)overrideSettings));
                return this;
            }

            Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = member.GetMemberPath()!,
                Invoker = invoker,
                Condition = null,
                OvverideSettings = overrideSettings
            });
            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> ReMap<TDestinationMember, TSourceMember>(
            Expression<Func<TDestination, TDestinationMember>> member,
            Expression<Func<TSource, TSourceMember>> source,
            bool SkipDestinationTransforms = false)
        {
            this.CheckCompiled();

            

            var invoker = Expression.Lambda(source.Body, Expression.Parameter(typeof(TSource)));
            ISourceToDestinationTypeAdapterSettings? overrideSettings = null;
                        
            var Tempsetter = new OverrideTypesSetter<TSourceMember, TDestinationMember>(this.Config);
            overrideSettings = Tempsetter.Settings;
                            

            if (SkipDestinationTransforms)
                Tempsetter.SkipDestinationTransforms();

            if (member.IsIdentity())
            {
                Tempsetter._Settings.ReMapExtraSource = true;

                Settings.ExtraSources.Add(new ResolverSourceInput(invoker, (OverrideTypesSettings?)overrideSettings, true));
                return this;
            }

            this.Settings.ReMapDestinationMembers.Add(member.GetMemberPath()!);

            Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = member.GetMemberPath()!,
                Invoker = invoker,
                Condition = null,
                OvverideSettings = overrideSettings
            });
            return this;
        }



        public TypeAdapterSetter<TSource, TDestination> IgnoreIf(
            Expression<Func<TSource, TDestination, bool>> condition,
            params Expression<Func<TDestination, object>>[] members)
        {
            this.CheckCompiled();

            foreach (var member in members)
            {
                var name = member.GetMemberPath()!;
                Settings.Ignore.Merge(name, new IgnoreDictionary.IgnoreItem(condition, false));
            }
            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> IgnoreIf(
            Expression<Func<TSource, TDestination, bool>> condition,
            params string[] members)
        {
            this.CheckCompiled();

            foreach (var member in members)
            {
                Settings.Ignore.Merge(member, new IgnoreDictionary.IgnoreItem(condition, false));
            }
            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> Map<TDestinationMember, TSourceMember>(
            Expression<Func<TDestination, TDestinationMember>> member,
            Expression<Func<TSource, TSourceMember>> source, Expression<Func<TSource, bool>>? shouldMap = null)
        {
            this.CheckCompiled();

            var sourceName = source.GetMemberPath(noError: true);
            if (member.IsIdentity())
            {
                Settings.ExtraSources.Add(new ResolverSourceInput(source));
                return this;
            }

            Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = member.GetMemberPath()!,
                SourceMemberName = sourceName,
                Invoker = source,
                Condition = shouldMap
            });
            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> Map<TSourceMember>(
            string memberName,
            Expression<Func<TSource, TSourceMember>> source, Expression<Func<TSource, bool>>? shouldMap = null)
        {
            this.CheckCompiled();

            Settings.Resolvers.Add(new InvokerModel
            {
                DestinationMemberName = memberName,
                SourceMemberName = source.GetMemberPath(noError: true),
                Invoker = source,
                Condition = shouldMap
            });

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> ConstructUsing(Expression<Func<TSource, TDestination>> constructUsing)
        {
            this.CheckCompiled();

            Settings.ConstructUsingFactory = arg => constructUsing;

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> ConstructUsing(Expression<Func<TSource, TDestination?, TDestination>> constructUsing)
        {
            this.CheckCompiled();

            Settings.ConstructUsingFactory = arg => constructUsing;

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> MapWith(Expression<Func<TSource, TDestination>> converterFactory, bool applySettings = false,  
            bool disableCustomConvertersSrcNullPropagation = false)
        {
            this.CheckCompiled();

            if (applySettings)
            {
                var adapter = new DelegateAdapter(converterFactory);
                Settings.ConverterFactory = adapter.CreateAdaptFunc;
                Settings.ConverterToTargetFactory ??= adapter.CreateAdaptToTargetFunc;
            }
            else
            {
                Settings.ConverterFactory = arg => converterFactory;
                if (Settings.ConverterToTargetFactory == null)
                {
                    var dest = Expression.Parameter(typeof(TDestination));
                    Settings.ConverterToTargetFactory = arg => Expression.Lambda(converterFactory.Body, converterFactory.Parameters[0], dest);
                }
            }

            if(converterFactory.Parameters[0].Type.CanBeNull() 
                && Config.ActivateCustomConvertersSrcNullPropagation 
                && !disableCustomConvertersSrcNullPropagation)
            {
                var check = new NullCheckFinder(converterFactory.Parameters[0]);
                check.Visit(converterFactory.Body);
                
                if (!check.FoundNullCheck)
                    Settings.ApplyCustomConverterFactoryNullPropagation = true;
            }

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> MapToTargetWith(Expression<Func<TSource, TDestination, TDestination>> converterFactory, bool applySettings = false,
            bool disableCustomConvertersSrcNullPropagation = false)
        {
            this.CheckCompiled();

            if (typeof(TSource).IsMapsterPrimitive() || typeof(TDestination).IsMapsterPrimitive())
            {
                this.Settings.MapToTargetPrimitive = true;
            }

            if (applySettings)
            {
                var adapter = new DelegateAdapter(converterFactory);
                Settings.ConverterToTargetFactory = adapter.CreateAdaptToTargetFunc;
            }
            else
                Settings.ConverterToTargetFactory = arg => converterFactory;

            if (converterFactory.Parameters[0].Type.CanBeNull()
                && Config.ActivateCustomConvertersSrcNullPropagation
                && !disableCustomConvertersSrcNullPropagation)
            {
                var check = new NullCheckFinder(converterFactory.Parameters[0]);
                check.Visit(converterFactory.Body);

                if (!check.FoundNullCheck)
                    Settings.ApplyCustomConverterFactoryNullPropagation = true;
            }

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> BeforeMapping(Action<TSource, TDestination> action)
        {
            this.CheckCompiled();

            Settings.BeforeMappingFactories.Add(arg =>
            {
                var p1 = Expression.Parameter(arg.SourceType, SourceParameterName);
                var p2 = Expression.Parameter(arg.DestinationType, ResultParameterName);
                var actionType = action.GetType();
                var actionExp = Expression.Constant(action, actionType);
                var invoke = Expression.Call(actionExp, "Invoke", null, p1, p2);
                return Expression.Lambda(invoke, p1, p2);
            });
            return this;
        }

        /// <summary>
        /// Specifies a custom action to be executed before mapping has completed.
        /// </summary>
        /// <param name="action">
        /// The action to be executed. The action must have the following signature:<br/>
        /// <para>void Action(TSource source, TDestination result, TDestination? destination)</para>
        /// Where *source* is the source object, *result* is the final mapping destination and *destination* is the optional target object (e.g. var result = source.Adapt(destination)).
        /// </param>
        /// <returns>
        /// The current <see cref="TypeAdapterSetter{TSource, TDestination}"/> instance.
        /// </returns>
        public TypeAdapterSetter<TSource, TDestination> BeforeMapping(Action<TSource, TDestination, TDestination?> action)
        {
            this.CheckCompiled();

            Settings.BeforeMappingFactories.Add(arg =>
            {
                var p1 = Expression.Parameter(arg.SourceType, SourceParameterName);
                var p2 = Expression.Parameter(arg.DestinationType, ResultParameterName);
                var p3 = Expression.Parameter(arg.DestinationType, DestinationParameterName);
                var actionType = action.GetType();
                var actionExp = Expression.Constant(action, actionType);
                var invoke = Expression.Call(actionExp, "Invoke", null, p1, p2, p3);

                return Expression.Lambda(invoke, p1, p2, p3);
            });

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> AfterMapping(Action<TSource, TDestination> action)
        {
            this.CheckCompiled();

            Settings.AfterMappingFactories.Add(arg =>
            {
                var p1 = Expression.Parameter(arg.SourceType, SourceParameterName);
                var p2 = Expression.Parameter(arg.DestinationType, ResultParameterName);
                var actionType = action.GetType();
                var actionExp = Expression.Constant(action, actionType);
                var invoke = Expression.Call(actionExp, "Invoke", null, p1, p2);
                return Expression.Lambda(invoke, p1, p2);
            });
            return this;
        }

        /// <summary>
        /// Specifies a custom action to be executed after mapping has completed.
        /// </summary>
        /// <param name="action">
        /// The action to be executed. The action must have the following signature:<br/>
        /// <para>void Action(TSource source, TDestination result, TDestination? destination)</para>
        /// Where *source* is the source object, *result* is the final mapping destination and *destination* is the optional target object (e.g. var result = source.Adapt(destination)).
        /// </param>
        /// <returns>
        /// The current <see cref="TypeAdapterSetter{TSource, TDestination}"/> instance.
        /// </returns>
        public TypeAdapterSetter<TSource, TDestination> AfterMapping(Action<TSource, TDestination, TDestination?> action)
        {
            this.CheckCompiled();

            Settings.AfterMappingFactories.Add(arg =>
            {
                var p1 = Expression.Parameter(arg.SourceType, SourceParameterName);
                var p2 = Expression.Parameter(arg.DestinationType, ResultParameterName);
                var p3 = Expression.Parameter(arg.DestinationType, DestinationParameterName);
                var actionType = action.GetType();
                var actionExp = Expression.Constant(action, actionType);
                var invoke = Expression.Call(actionExp, "Invoke", null, p1, p2, p3);

                return Expression.Lambda(invoke, p1, p2, p3);
            });

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> BeforeMappingInline(Expression<Action<TSource, TDestination>> action)
        {
            this.CheckCompiled();

            Settings.BeforeMappingFactories.Add(arg => action);
            return this;
        }

        /// <summary>
        /// Specifies a custom inline action to be executed before mapping has completed.
        /// </summary>
        /// <param name="action">
        /// The action to be executed. The action must have the following signature:<br/>
        /// <para>void Action(TSource source, TDestination result, TDestination? destination)</para>
        /// Where *source* is the source object, *result* is the final mapping destination and *destination* is the optional target object (e.g. var result = source.Adapt(destination)).
        /// </param>
        /// <returns>
        /// The current <see cref="TypeAdapterSetter{TSource, TDestination}"/> instance.
        /// </returns>
        public TypeAdapterSetter<TSource, TDestination> BeforeMappingInline(Expression<Action<TSource, TDestination, TDestination?>> action)
        {
            this.CheckCompiled();

            Settings.BeforeMappingFactories.Add(arg => action);
            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> AfterMappingInline(Expression<Action<TSource, TDestination>> action)
        {
            this.CheckCompiled();

            Settings.AfterMappingFactories.Add(arg => action);
            return this;
        }

        /// <summary>
        /// Specifies a custom inline action to be executed after mapping has completed.
        /// </summary>
        /// <param name="action">
        /// The action to be executed. The action must have the following signature:<br/>
        /// <para>void Action(TSource source, TDestination result, TDestination? destination)</para>
        /// Where *source* is the source object, *result* is the final mapping destination and *destination* is the optional target object (e.g. var result = source.Adapt(destination)).
        /// </param>
        /// <returns>
        /// The current <see cref="TypeAdapterSetter{TSource, TDestination}"/> instance.
        /// </returns>
        public TypeAdapterSetter<TSource, TDestination> AfterMappingInline(Expression<Action<TSource, TDestination, TDestination?>> action)
        {
            this.CheckCompiled();

            Settings.AfterMappingFactories.Add(arg => action);
            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> Include<TDerivedSource, TDerivedDestination>()
            where TDerivedSource: class, TSource
            where TDerivedDestination: class, TDestination
        {
            this.CheckCompiled();

            Type baseSourceType = Settings.SourceType ?? typeof(void);
            Type baseDestinationType = Settings.DestinationType ?? typeof(void);

            var sourceType = typeof(TDerivedSource);
            var destType = typeof(TDerivedDestination);

            if (baseSourceType.IsOpenGenericType() && baseDestinationType.IsOpenGenericType())
            {
                if (!sourceType.IsAssignableToGenericType(baseSourceType))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");
                if (!destType.IsAssignableToGenericType(baseDestinationType))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }
            else
            {
                if (!baseSourceType.GetTypeInfo().IsAssignableFrom(sourceType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");

                if (!baseDestinationType.GetTypeInfo().IsAssignableFrom(destType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }

            //Config.AddRule(new ReadOnlyTypeAdapterRule
            //(
            //    (arg =>
            //    arg.SourceType == sourceType &&
            //    arg.DestinationType == destType ? (int?)100 : null)
            //));

            Settings.Includes.Add(new TypeTuple(sourceType, destType));

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> Inherits<TBaseSource, TBaseDestination>()
        {
            this.CheckCompiled();

           // return this.Inherits(typeof(TBaseSource), typeof(TBaseDestination));

            Type derivedSourceType = Settings.SourceType ?? typeof(void);
            Type derivedDestinationType = Settings.DestinationType ?? typeof(void);

            var baseSourceType = typeof(TBaseSource);
            var baseDestinationType = typeof(TBaseDestination);

            if (baseSourceType.IsOpenGenericType() && baseDestinationType.IsOpenGenericType())
            {
                if (!derivedSourceType.IsAssignableToGenericType(baseSourceType))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");
                if (!derivedDestinationType.IsAssignableToGenericType(baseDestinationType))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }
            else
            {
                if (!baseSourceType.GetTypeInfo().IsAssignableFrom(derivedSourceType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TSource must be inherited from TBaseSource.");

                if (!baseDestinationType.GetTypeInfo().IsAssignableFrom(derivedDestinationType.GetTypeInfo()))
                    throw new InvalidCastException("In order to use inherits, TDestination must be inherited from TBaseDestination.");
            }

            Settings.Inherits.Add(TypeTuple.Create<TBaseSource, TBaseDestination>());

            //if (Config.RuleMap.TryGetValue(new TypeTuple(baseSourceType, baseDestinationType), out var rule))
            //{
            //    Settings.Apply(rule.Settings);
            //}

            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> Fork(Action<ITypeAdapterConfig> action)
        {
            this.CheckCompiled();

            Settings.Fork = action;
            return this;
        }

        public TypeAdapterSetter<TSource, TDestination> GenerateMapper(MapType mapType)
        {
            this.CheckCompiled();

            Settings.GenerateMapper = mapType;
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> TwoWays()
        {
            return new TwoWaysTypeAdapterSetter<TSource, TDestination>(Config);
        }

        public void Compile()
        {
            Config.CompileToSettingsSetters(typeof(TSource), typeof(TDestination));
        }

        public void CompileProjection()
        {
            Config.CompileProjectionToSettingsSetters(typeof(TSource), typeof(TDestination));
        }
    }

    public class TwoWaysTypeAdapterSetter<TSource, TDestination>
    {
        public TypeAdapterSetter<TSource, TDestination> SourceToDestinationSetter { get; }
        public TypeAdapterSetter<TDestination, TSource> DestinationToSourceSetter { get; }

        public TwoWaysTypeAdapterSetter(ITypeAdapterConfigRuleProducer config)
        {
            SourceToDestinationSetter = config.TwoWaysForType<TSource, TDestination>();
            DestinationToSourceSetter = config.TwoWaysForType<TDestination, TSource>();

            DestinationToSourceSetter.Unflattening(true);
            DestinationToSourceSetter.Settings.SkipDestinationMemberCheck = true;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> AddDestinationTransform<TDestinationMember>(Expression<Func<TDestinationMember, TDestinationMember>> transform)
        {
            SourceToDestinationSetter.AddDestinationTransform(transform);
            if (typeof(TSource) != typeof(TDestination))
                DestinationToSourceSetter.AddDestinationTransform(transform);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> AddDestinationTransform(DestinationTransform transform)
        {
            SourceToDestinationSetter.AddDestinationTransform(transform);
            if (typeof(TSource) != typeof(TDestination))
                DestinationToSourceSetter.AddDestinationTransform(transform);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Ignore(params string[] names)
        {
            SourceToDestinationSetter.Ignore(names);
            foreach (var name in names)
            {
                DestinationToSourceSetter.IgnoreMember((model, _) => model.Name == name);
            }
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> IgnoreAttribute(params Type[] types)
        {
            SourceToDestinationSetter.IgnoreAttribute(types);
            DestinationToSourceSetter.IgnoreAttribute(types);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> IncludeAttribute(params Type[] types)
        {
            SourceToDestinationSetter.IncludeAttribute(types);
            DestinationToSourceSetter.IncludeAttribute(types);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> IgnoreMember(Func<IMemberModel, MemberSide, bool> predicate)
        {
            SourceToDestinationSetter.IgnoreMember(predicate);
            DestinationToSourceSetter.IgnoreMember((model, side) => predicate(model, side == MemberSide.Source ? MemberSide.Destination : MemberSide.Source));
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> IncludeMember(Func<IMemberModel, MemberSide, bool> predicate)
        {
            SourceToDestinationSetter.IncludeMember(predicate);
            DestinationToSourceSetter.IncludeMember((model, side) => predicate(model, side == MemberSide.Source ? MemberSide.Destination : MemberSide.Source));
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> ShallowCopyForSameType(bool value)
        {
            SourceToDestinationSetter.ShallowCopyForSameType(value);
            DestinationToSourceSetter.ShallowCopyForSameType(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> EnumMappingStrategy(EnumMappingStrategy strategy)
        {
            SourceToDestinationSetter.EnumMappingStrategy(strategy);
            DestinationToSourceSetter.EnumMappingStrategy(strategy);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> IgnoreNullValues(bool value)
        {
            SourceToDestinationSetter.IgnoreNullValues(value);
            DestinationToSourceSetter.IgnoreNullValues(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> PreserveReference(bool value)
        {
            SourceToDestinationSetter.PreserveReference(value);
            DestinationToSourceSetter.PreserveReference(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> NameMatchingStrategy(NameMatchingStrategy value)
        {
            SourceToDestinationSetter.NameMatchingStrategy(value);
            DestinationToSourceSetter.NameMatchingStrategy(new NameMatchingStrategy
            {
                SourceMemberNameConverter = value.DestinationMemberNameConverter,
                DestinationMemberNameConverter = value.SourceMemberNameConverter,
            });
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Map<TSourceMember>(
            string memberName,
            Expression<Func<TSource, TSourceMember>> source)
        {
            SourceToDestinationSetter.Map(memberName, source);
            DestinationToSourceSetter.Map(source, memberName);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Map(string destinationMemberName, string sourceMemberName)
        {
            SourceToDestinationSetter.Map(destinationMemberName, sourceMemberName);
            DestinationToSourceSetter.Map(sourceMemberName, destinationMemberName);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> EnableNonPublicMembers(bool value)
        {
            SourceToDestinationSetter.EnableNonPublicMembers(value);
            DestinationToSourceSetter.EnableNonPublicMembers(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> IgnoreNonMapped(bool value)
        {
            SourceToDestinationSetter.IgnoreNonMapped(value);
            DestinationToSourceSetter.IgnoreNonMapped(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> AvoidInlineMapping(bool value)
        {
            SourceToDestinationSetter.AvoidInlineMapping(value);
            DestinationToSourceSetter.AvoidInlineMapping(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> GetMemberName(Func<IMemberModel, string?> func)
        {
            SourceToDestinationSetter.GetMemberName(func);
            DestinationToSourceSetter.GetMemberName(func);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> GetMemberName(Func<IMemberModel, MemberSide, string?> func)
        {
            SourceToDestinationSetter.GetMemberName(func);
            DestinationToSourceSetter.GetMemberName((model, side) => func(model, side == MemberSide.Source ? MemberSide.Destination : MemberSide.Source));
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> MapToConstructor(bool value)
        {
            SourceToDestinationSetter.MapToConstructor(value);
            DestinationToSourceSetter.MapToConstructor(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Ignore(params Expression<Func<TDestination, object?>>[] members)
        {
            foreach (var member in members)
            {
                var path = member.GetMemberPath()!;
                Ignore(path);
            }
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Map<TDestinationMember>(
            Expression<Func<TDestination, TDestinationMember>> destinationMember,
            string sourceMemberName)
        {
            SourceToDestinationSetter.Map(destinationMember, sourceMemberName);
            DestinationToSourceSetter.Map(sourceMemberName, destinationMember);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Map<TDestinationMember, TSourceMember>(
            Expression<Func<TDestination, TDestinationMember>> member,
            Expression<Func<TSource, TSourceMember>> source)
        {
            SourceToDestinationSetter.Map(member, source);
            DestinationToSourceSetter.Map(source, member);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Include<TDerivedSource, TDerivedDestination>()
            where TDerivedSource : class, TSource
            where TDerivedDestination : class, TDestination
        {
            SourceToDestinationSetter.Include<TDerivedSource, TDerivedDestination>();
            DestinationToSourceSetter.Include<TDerivedDestination, TDerivedSource>();
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Inherits<TBaseSource, TBaseDestination>()
        {
            SourceToDestinationSetter.Inherits<TBaseSource, TBaseDestination>();
            DestinationToSourceSetter.Inherits<TBaseDestination, TBaseSource>();
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> MaxDepth(int value)
        {
            SourceToDestinationSetter.MaxDepth(value);
            DestinationToSourceSetter.MaxDepth(value);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> Fork(Action<ITypeAdapterConfig> action)
        {
            SourceToDestinationSetter.Fork(action);
            DestinationToSourceSetter.Fork(action);
            return this;
        }

        public TwoWaysTypeAdapterSetter<TSource, TDestination> GenerateMapper(MapType mapType)
        {
            SourceToDestinationSetter.GenerateMapper(mapType);
            DestinationToSourceSetter.GenerateMapper(mapType);
            return this;
        }
    }
}
