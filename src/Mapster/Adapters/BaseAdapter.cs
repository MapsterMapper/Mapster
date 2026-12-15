using Mapster.Models;
using Mapster.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;

namespace Mapster.Adapters
{
    public abstract class BaseAdapter
    {
        protected virtual int Score => 0;
        protected virtual ObjectType ObjectType => ObjectType.Primitive;
        protected virtual bool CheckExplicitMapping => ObjectType == ObjectType.Class;
        protected virtual bool UseTargetValue => false;

        public virtual int? Priority(PreCompileArgument arg)
        {
            return CanMap(arg) ? Score : (int?)null;
        }

        protected abstract bool CanMap(PreCompileArgument arg);

        public LambdaExpression CreateAdaptFunc(CompileArgument arg)
        {
            //var p = Expression.Parameter(arg.SourceType);
            var body = CreateExpressionBody(arg.Source, null, arg);
            return Expression.Lambda(body,
                    new[] {arg.Source}.Union(arg.Context.ExtraParameters))
                .TrimParameters(1);
        }

        public LambdaExpression CreateAdaptToTargetFunc(CompileArgument arg)
        {
            //var p = Expression.Parameter(arg.SourceType);
           // var p2 = Expression.Parameter(arg.DestinationType);
            var body = CreateExpressionBody(arg.Source, arg.Destination, arg);
            return Expression.Lambda(body,
                    new[] {arg.Source, arg.Destination}.Union(arg.Context.ExtraParameters))
                .TrimParameters(2);
        }

        public TypeAdapterRule CreateRule()
        {
            var Settings = TypeAdapterSettingsFactory.GetSettings;
            Settings.SourceType = this.GetType();
            Settings.DestinationType = this.GetType();
            Settings.ConverterFactory = CreateAdaptFunc;
            Settings.ConverterToTargetFactory = CreateAdaptToTargetFunc;

            var rule = new ReadOnlyTypeAdapterRule(Priority, Settings);

            DecorateRule(rule);
            return rule;
        }

        protected virtual void DecorateRule(TypeAdapterRule rule) { }

        protected virtual bool CanInline(Expression source, Expression? destination, CompileArgument arg)
        {
            if (arg.MapType == MapType.Projection)
                return true;

            //these settings cannot inline for Map/MapToTarget
            if (arg.Settings.PreserveReference == true &&
                arg.SourceType.IsObjectReference() &&
                arg.DestinationType.IsObjectReference())
                return false;
            if (arg.Settings.AfterMappingFactories.Count > 0)
                return false;
            if (arg.Settings.BeforeMappingFactories.Count > 0)
                return false;
            if (arg.Settings.Includes.Count > 0)
                return false;
            if (arg.Settings.AvoidInlineMapping == true)
                return false;

            return true;
        }

        protected virtual Expression CreateExpressionBody(Expression source, Expression? destination, CompileArgument arg)
        {
            if (CheckExplicitMapping && arg.Context.ConfigSnapshot.GetBoolSetting(nameof(TypeAdapterConfig.RequireExplicitMapping))  && !arg.ExplicitMapping)
                throw new InvalidOperationException("Implicit mapping is not allowed (check GlobalSettings.RequireExplicitMapping) and no configuration exists");

            PreparatoryMappingStep(source, destination, arg);

            var oldMaxDepth = arg.Context.MaxDepth;
            var oldDepth = arg.Context.Depth;
            try
            {
                if (!arg.Context.MaxDepth.HasValue && arg.Settings.MaxDepth.HasValue)
                {
                    arg.Context.MaxDepth = arg.Settings.MaxDepth;
                    arg.Context.Depth = 0;
                }
                if (arg.Context.MaxDepth.HasValue)
                {
                    if (ObjectType != ObjectType.Primitive && arg.Context.Depth >= arg.Context.MaxDepth.Value)
                        return arg.DestinationType.CreateDefault(arg);
                    if (ObjectType == ObjectType.Class)
                        arg.Context.Depth++;
                }

                if(arg.Settings.MapToTargetPrimitive == true)
                {
                    // skip inline mapping
                }
                else
                {
                    if (CanInline(source, destination, arg))
                    {
                        var exp = CreateInlineExpressionBody(source, arg);
                        if (exp != null)
                            return exp.To(arg.DestinationType, true);
                    }
                }

                if (arg.Context.Running.Count > 1 && 
                    !arg.Context.ConfigSnapshot.GetBoolSetting(nameof(TypeAdapterConfig.SelfContainedCodeGeneration)) &&
                    !arg.UseDestinationValue &&
                    !arg.Context.IsSubFunction())
                {
                    if (destination == null)
                        return arg.Context.ConfigSnapshot.CreateMapInvokeExpressionBody(source.Type, arg.DestinationType, source);
                    else 
                        return arg.Context.ConfigSnapshot.CreateMapToTargetInvokeExpressionBody(source.Type, arg.DestinationType, source, destination);
                }
                else
                    return CreateBlockExpressionBody(source, destination, arg);
            }
            finally
            {
                arg.Context.Depth = oldDepth;
                arg.Context.MaxDepth = oldMaxDepth;
            }
        }

        protected virtual Expression TransformSource(Expression source)
        {
            return source;
        }

        protected Expression CreateBlockExpressionBody(Expression source, Expression? destination, CompileArgument arg)
        {
            if (arg.MapType == MapType.Projection)
                throw new InvalidOperationException("Mapping is invalid for projection");

            var vars = new List<ParameterExpression>();
            var blocks = new List<Expression>();
            var label = Expression.Label(arg.DestinationType);

            var IsInjectedIncludes = InjectIncludesToBlockLines(blocks, vars, label, source, destination, arg);
            
            // Create return result if Includes is not injected
            // If Includes is injected, func block already contains result returns
            if (!IsInjectedIncludes)
            {
                //new TDest();
                Expression transformedSource = source;
                var transform = TransformSource(source);
                if (transform != source)
                {
                    var src = Expression.Variable(transform.Type);
                    vars.Add(src);
                    transformedSource = src;
                }

                var set = CreateBlockInstantiationExpression(transformedSource, destination, arg);

                if (destination != null && (UseTargetValue || arg.UseDestinationValue) && arg.GetConstructUsing()?.Parameters.Count != 2)
                {
                    if (set.Type.IsRecordType())
                        set = set;
                    else if (destination.CanBeNull())
                    {
                        //dest ?? new TDest() { required Member = adapt(source.Member) };
                        set = Expression.Coalesce(destination, CreateInlineWithRequiredMemberOnly(source, arg));
                    }
                    else if (destination.Type.IsValueType && !destination.CanBeNull())
                    {
                        // Destination already exists, and this is a struct, so simply use the destination object
                        set = destination;
                    }

                }

                if (set.NodeType == ExpressionType.Throw)
                {
                    blocks.Add(set);
                }
                else
                {
                    //TDestination result;
                    //if (_source == null)
                    //  return default(TDestination);
                    if (source.CanBeNull())
                    {
                        var compareNull = Expression.Equal(source, Expression.Constant(null, source.Type));
                        blocks.Add(
                            Expression.IfThen(compareNull,
                                Expression.Return(label, arg.DestinationType.CreateDefault(arg)))
                        );
                    }

                    //var result = new TDest();
                    var result = arg.Result; //Expression.Variable(arg.DestinationType, "result");
                    var assign = Expression.Assign(result, set);
                    var assignActions = new List<Expression>();
                    if (transform != source)
                        assignActions.Add(Expression.Assign(transformedSource, transform));
                    assignActions.Add(assign);


                    //before(_source, result, destination);
                    var beforeMappings = arg.Settings.BeforeMappingFactories.Select(it => InvokeMapping(it, source, result, destination, arg, true)).Reverse();
                    assignActions.AddRange(beforeMappings);

                    //result.prop = adapt(_source.prop);
                    var mapping = CreateBlockExpression(transformedSource, result, destination, arg);
                    var settingActions = new List<Expression> { mapping };

                    //after(_source, result, destination);
                    var afterMappings = arg.Settings.AfterMappingFactories.Select(it => InvokeMapping(it, source, result, destination, arg, false)).Reverse();
                    settingActions.AddRange(afterMappings);

                    //return result;
                    settingActions.Add(Expression.Return(label, result));

                    //using (var scope = new MapContextScope()) {
                    //  var references = scope.Context.Reference;
                    //  var key = new ReferenceTuple(_source, typeof(TDestination));
                    //  if (references.TryGetValue(key, out var cache))
                    //      return (TDestination)cache;
                    //
                    //  var result = new TDestination();
                    //  references[_source] = (object)result;
                    //  result.prop = adapt(_source.prop);
                    //  return result;
                    //}

                    if (arg.Settings.PreserveReference == true &&
                        arg.SourceType.IsObjectReference() &&
                        arg.DestinationType.IsObjectReference())
                    {
                        var scope = Expression.Variable(typeof(MapContextScope), "scope");
                        vars.Add(scope);

                        var newScope = Expression.Assign(scope, Expression.New(typeof(MapContextScope)));
                        blocks.Add(newScope);

                        var dictType = typeof(Dictionary<ReferenceTuple, object>);
                        var references = Expression.Variable(dictType, "references");
                        var refContext = Expression.Property(scope, "Context");
                        var refDict = Expression.Property(refContext, "References");
                        var assignReferences = Expression.Assign(references, refDict);

                        var tupleType = typeof(ReferenceTuple);
                        var key = Expression.Variable(tupleType, "key");
                        var assignKey = Expression.Assign(key,
                            Expression.New(tupleType.GetConstructor(new[] { typeof(object), typeof(Type) })!,
                                source,
                                Expression.Constant(arg.DestinationType)));

                        var cache = Expression.Variable(typeof(object), "cache");
                        var tryGetMethod = dictType.GetMethod("TryGetValue", new[] { typeof(ReferenceTuple), typeof(object).MakeByRefType() });
                        var checkHasRef = Expression.Call(references, tryGetMethod!, key, cache);
                        var setResult = Expression.IfThen(
                            checkHasRef,
                            Expression.Return(label, cache.To(arg.DestinationType)));

                        var indexer = dictType.GetProperties().First(item => item.GetIndexParameters().Length > 0);
                        var refAssign = Expression.Assign(
                            Expression.Property(references, indexer, key),
                            Expression.Convert(result, typeof(object)));
                        assignActions.Add(refAssign);

                        var usingBody = Expression.Block(
                            new[] { cache, references, key, result },
                            new Expression[] { assignReferences, assignKey, setResult }
                                .Concat(assignActions)
                                .Concat(settingActions));

                        var dispose = Expression.Call(scope, "Dispose", null);
                        blocks.Add(Expression.TryFinally(usingBody, dispose));
                    }
                    else
                    {
                        vars.Add(result);
                        blocks.AddRange(assignActions);
                        blocks.AddRange(settingActions);
                    }
                }
            }
            // Section for checking the source for null or a type not used in Includes.
            else
            {
                /// fix https://github.com/MapsterMapper/Mapster/issues/928
                /// Not create destination is abstract type if source is null
                if (arg.DestinationType.IsAbstract)
                    blocks.Add(Expression.IfThen(Expression.Equal(source, Expression.Constant(null, arg.SourceType)),
                        Expression.Return(label, arg.DestinationType.CreateDefault(arg))));
            }

            blocks.Add(Expression.Label(label, arg.DestinationType.CreateDefault(arg)));
            return Expression.Block(vars, blocks);
        }

        private static Expression InvokeMapping(
            Func<CompileArgument, LambdaExpression> mappingFactory,
            Expression source,
            Expression result,
            Expression? destination,
            CompileArgument arg,
            bool setResult)
        {
            var afterMapping = mappingFactory(arg);
            var args = afterMapping.Parameters;

            var mappingParameters = new Expression[args.Count];
            mappingParameters[0] = source.To(args[0].Type);
            mappingParameters[1] = result.To(args[1].Type);
            if (args.Count >= 3)
            {
                mappingParameters[2] = destination?.To(args[2].Type) ?? Expression.Constant(null, args[2].Type);
            }

            var invoke = afterMapping.Apply(arg.MapType, mappingParameters);
            if (invoke.Type != typeof(void) && setResult)
                invoke = ExpressionEx.Assign(result, invoke);
            return invoke;
        }

        protected Expression? CreateInlineExpressionBody(Expression source, CompileArgument arg)
        {
            //_source == null ? default(TDestination) : adapt(_source)

            var exp = CreateInlineExpression(source, arg);
            if (exp == null)
                return null;

            //projection null is handled by EF
            if (arg.MapType != MapType.Projection)
                exp = source.NotNullReturn(exp,arg);

            return exp;
        }

        /// <summary>
        /// BlockExpression for MapToTarget cases
        /// </summary>
        /// <param name="source"></param>
        /// <param name="result"></param>
        /// <param name="destination"></param>
        /// <param name="arg"></param>
        /// <returns></returns>
        protected virtual Expression CreateBlockExpression(Expression source, Expression result, Expression? destination, CompileArgument arg)
        {
            return CreateBlockExpression(source,result,arg);
        }
        protected abstract Expression CreateBlockExpression(Expression source, Expression destination, CompileArgument arg);
        protected abstract Expression? CreateInlineExpression(Expression source, CompileArgument arg);

        protected virtual Expression CreateInlineWithRequiredMemberOnly(Expression source, CompileArgument arg)
        {
            return CreateInstantiationExpression(source, arg);
        }


        protected Expression CreateInstantiationExpression(Expression source, CompileArgument arg)
        {
            return CreateInstantiationExpression(source, null, arg);
        }
        protected virtual Expression CreateInstantiationExpression(Expression source, Expression? destination, CompileArgument arg)
        {
            //new TDestination()

            //if there is constructUsing, use constructUsing
            var constructUsing = arg.GetConstructUsing();
            if (constructUsing != null)
            {
                var args = destination == null ? new[] {source} : new[] {source, destination};
                return constructUsing.Apply(arg.MapType, args)
                    .TrimConversion(true)
                    .To(arg.DestinationType);
            }

            //if there is default constructor, use default constructor
            else if (arg.DestinationType.HasDefaultConstructor())
            {
                return Expression.New(arg.DestinationType);
            }

            //if mapToTarget or include derived types, allow mapping & throw exception on runtime
            //instantiation is not needed
            else if (destination != null || arg.Settings.Includes.Count > 0)
            {
                return Expression.Throw(
                   Expression.New(
                       // ReSharper disable once AssignNullToNotNullAttribute
                       typeof(InvalidOperationException).GetConstructor(new[] { typeof(string) }),
                       Expression.Constant("Cannot instantiate type: " + arg.DestinationType.Name)),
                   arg.DestinationType);
            }

            //if mapping to interface, create dynamic type implementing it
            else if (arg.DestinationType.GetTypeInfo().IsInterface)
            {
                return Expression.New(DynamicTypeGenerator.GetTypeForInterface(arg.DestinationType));
            }

            //otherwise throw
            else
            {
                throw new InvalidOperationException($"No default constructor for type '{arg.DestinationType.Name}', please use 'ConstructUsing' or 'MapWith'");
            }
        }

        internal static Expression CreateAdaptExpressionCore(Expression source, Type destinationType, CompileArgument arg, MemberMapping? mapping = null, Expression? destination = null, MapType? mapTypeCtor = null)
        {
            var mapType = mapTypeCtor != null ? mapTypeCtor.Value:
                arg.MapType == MapType.MapToTarget && destination == null ? MapType.Map :
                mapping?.UseDestinationValue == true ? MapType.MapToTarget :
                arg.MapType;
            var extraParams = new HashSet<ParameterExpression>();

            try
            {
                if (mapping != null && mapping.HasSettings())
                {
                    if (arg.Context.ExtraParameters.Add(mapping.Source))
                        extraParams.Add(mapping.Source);
                    if (mapping.Destination != null && arg.Context.ExtraParameters.Add(mapping.Destination))
                        extraParams.Add(mapping.Destination);
                }
                var lambda = arg.Context.ConfigSnapshot.CreateInlineMapExpression(source.Type, destinationType, mapType, arg.Context, mapping);
                var paramList = new List<Expression> {source};
                if (destination != null)
                    paramList.Add(destination);
                paramList.AddRange(lambda.Parameters.Skip(paramList.Count));
                return lambda.IsMultiLine() 
                    ? Expression.Invoke(lambda, paramList.ToArray()) 
                    : lambda.Apply(arg.MapType, paramList.ToArray());
            }
            finally
            {
                arg.Context.ExtraParameters.ExceptWith(extraParams);
            }
        }

        protected Expression CreateAdaptExpression(Expression source, Type destinationType, CompileArgument arg, Expression? destination = null)
        {
            return CreateAdaptExpression(source, destinationType, arg, null, destination);
        }
        internal Expression CreateAdaptExpression(Expression source, Type destinationType, CompileArgument arg, MemberMapping? mapping, Expression? destination = null)
        {
            Expression _source = source;

            if (_source.Type == destinationType && arg.MapType == MapType.Projection)
                return _source;

            TypeAdapterRule? rule;
            var tuple = new TypeTuple(_source.Type, destinationType);
            arg.Context.ConfigSnapshot.RuleMap.TryGetValue(tuple, out rule);

            //adapt(_source);
            var notUsingDestinationValue = mapping is not { UseDestinationValue: true };
            Expression exp;

            if (_source.Type == destinationType && arg.Settings.ShallowCopyForSameType == true
                && notUsingDestinationValue && rule == null)
                exp = _source;
            else
                exp = CreateAdaptExpressionCore(_source, destinationType, arg, mapping, destination);

            //// NullablePropagation when for member using Custom converter MapWith 
            //if (notUsingDestinationValue && arg.MapType != MapType.Projection
            //   && mapping != null && mapping.Getter.CanBeNull())
            //    exp = mapping.Getter.NotNullReturn(exp);

            //transform(adapt(_source));
            if (notUsingDestinationValue)
            {
                var settings = mapping?.OverrideSettings ?? arg.Settings;

                var transform = settings.DestinationTransforms.Find(it => it.Condition(exp.Type));
                if (transform != null)
                    exp = transform.TransformFunc(exp.Type).Apply(arg.MapType, exp);
            }
            else
            {
                if (exp.NodeType != ExpressionType.Invoke)
                {
                    var argExt = new CompileArgument
                    {
                        DestinationType = arg.DestinationType,
                        SourceType = arg.DestinationType,
                        MapType = MapType.MapToTarget,
                        Context = arg.Context,
                    };

                    return CreateAdaptExpressionCore(exp, destinationType, argExt, mapping, destination).To(destinationType);
                }
            }

            return exp.To(destinationType);
        }

        /// <summary>
        /// Inject Includes adapters to current mapperFunc block
        /// </summary>
        /// <param name="blockLines"></param>
        /// <param name="vars"></param>
        /// <param name="label"></param>
        /// <param name="source"></param>
        /// <param name="destination"></param>
        /// <param name="arg"></param>
        /// <returns>return True is Any of Includes was successfully injected </returns>
        private bool InjectIncludesToBlockLines(List<Expression> blockLines, List<ParameterExpression> vars, LabelTarget label, Expression source, Expression destination, CompileArgument arg)
        {
            bool result = false;

            //var drvdSource = _source as TDerivedSource
            //if (drvdSource != null)
            //  return adapt<TSource, TDest>(drvdSource);
            foreach (var tuple in arg.Settings.Includes)
            {
                TypeTuple itemTuple = tuple;

                if (tuple.Source.IsOpenGenericType() && tuple.Destination.IsOpenGenericType())
                {
                    var genericArg = source.Type.GetGenericArguments();
                    itemTuple = new TypeTuple(tuple.Source.MakeGenericType(genericArg), tuple.Destination.MakeGenericType(genericArg));
                }

                //same type, no redirect to prevent endless loop
                if (itemTuple.Source == arg.SourceType)
                    continue;

                //type is not compatible, no redirect
                if (!arg.SourceType.GetTypeInfo().IsAssignableFrom(itemTuple.Source.GetTypeInfo()))
                    continue;

                var drvdSource = Expression.Variable(itemTuple.Source);
                vars.Add(drvdSource);

                var drvdSourceAssign = Expression.Assign(
                    drvdSource,
                    Expression.TypeAs(source, itemTuple.Source));
                blockLines.Add(drvdSourceAssign);
                var cond = Expression.NotEqual(drvdSource, Expression.Constant(null, itemTuple.Source));

                ParameterExpression? drvdDest = null;
                if (destination != null)
                {
                    drvdDest = Expression.Variable(itemTuple.Destination);
                    vars.Add(drvdDest);

                    var drvdDestAssign = Expression.Assign(
                        drvdDest,
                        Expression.TypeAs(destination, itemTuple.Destination));
                    blockLines.Add(drvdDestAssign);

                    // fix by https://github.com/MapsterMapper/Mapster/issues/794
                    // This can be removed if it does not cause any other bugs.
                    // cond = Expression.AndAlso(
                    //     cond,
                    //     Expression.NotEqual(drvdDest, Expression.Constant(null, tuple.Destination)));
                }

                var adaptExpr = CreateAdaptExpressionCore(drvdSource, itemTuple.Destination, arg, destination: drvdDest);
                var adapt = Expression.Return(label, adaptExpr);
                var ifExpr = Expression.IfThen(cond, adapt);
                blockLines.Add(ifExpr);

                result = true;
            }

            return result; 
        }

        protected virtual void PreparatoryMappingStep(Expression source, Expression? destination, CompileArgument arg)
        {

        }

        protected virtual Expression CreateBlockInstantiationExpression(Expression source, Expression? destination, CompileArgument arg)
        {
            return CreateInstantiationExpression(source, destination, arg);
        }
    }
}
