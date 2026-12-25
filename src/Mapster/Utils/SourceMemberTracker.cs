using Mapster.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace Mapster.Utils
{
    /// <summary>
    /// Finds which members of the source are used while a class mapping is built,
    /// to support the RequireSourceMemberDestination validation.
    /// </summary>
    internal sealed class SourceMemberTracker : ExpressionVisitor
    {
        private readonly ParameterExpression _source;
        private readonly CompileArgument _arg;
        private readonly ILookup<string, string> _sourceNamesByMemberName;

        /// <summary>
        /// Names of the source members found so far.
        /// </summary>
        public HashSet<string> MappedMembers { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Creates a tracker for one pass over the destination members.
        /// </summary>
        /// <param name="source">Source parameter of the mapping.</param>
        /// <param name="arg">Compile argument of the mapping.</param>
        public SourceMemberTracker(ParameterExpression source, CompileArgument arg)
        {
            _source = source;
            _arg = arg;
            _sourceNamesByMemberName = GetSourceMembers(arg).ToLookup(
                member => member.GetMemberName(MemberSide.Source, arg.Settings.GetMemberNames, arg.Settings.NameMatchingStrategy.SourceMemberNameConverter, arg),
                member => member.Name);
        }

        /// <summary>
        /// Checks whether source members of the mapping must be validated.
        /// </summary>
        public static bool IsRequired(CompileArgument arg)
        {
            var required = arg.Settings.RequireSourceMemberDestination ??
                           arg.Context.Config.RequireSourceMemberDestination;

            //keys of a dictionary are unknown until runtime,
            //and IgnoreNonMapped is an explicit request to drop everything else
            return required &&
                   arg.Settings.IgnoreNonMapped != true &&
                   arg.SourceType.GetDictionaryType() == null;
        }

        /// <summary>
        /// Gets names of the source members that are neither used by the mapping nor ignored.
        /// </summary>
        public static List<string> GetUnmappedMembers(CompileArgument arg)
        {
            return GetSourceMembers(arg)
                .Select(member => member.Name)
                .Distinct()
                .Where(name => !arg.MappedSourceMembers.Contains(name))
                .Where(name => !arg.Settings.Ignore.TryGetValue(name, out var ignore) || ignore.Condition != null)
                .ToList();
        }

        private static IEnumerable<IMemberModelEx> GetSourceMembers(CompileArgument arg)
        {
            return arg.SourceType.GetFieldsAndProperties(true, arg.Context.AttributeMetadata)
                .Where(member => member.ShouldMapMember(arg, MemberSide.Source))
                //compiler generated member of record, visible when EnableNonPublicMembers is set
                .Where(member => member.Name != "EqualityContract" || member.AccessModifier == AccessModifier.Public);
        }

        /// <summary>
        /// Marks source members that have the same name as the destination member.
        /// </summary>
        public void MarkSameName(IMemberModel destinationMember)
        {
            var name = destinationMember.GetMemberName(MemberSide.Destination, _arg.Settings.GetMemberNames, _arg.Settings.NameMatchingStrategy.DestinationMemberNameConverter, _arg);
            MappedMembers.UnionWith(_sourceNamesByMemberName[name]);
        }

        /// <summary>
        /// Marks source members that are passed down when the whole source is mapped to a member, eg. Map(dest => dest.Child, src => src).
        /// </summary>
        public void MarkWholeSource(Expression? getter, Type destinationMemberType)
        {
            if (getter is ConditionalExpression conditional)
            {
                MarkWholeSource(conditional.IfTrue, destinationMemberType);
                MarkWholeSource(conditional.IfFalse, destinationMemberType);
                return;
            }

            if (getter == null || TrimConversion(getter) != _source)
                return;

            if (destinationMemberType.IsAssignableFrom(_source.Type))
            {
                MappedMembers.UnionWith(_sourceNamesByMemberName.SelectMany(names => names));
                return;
            }

            var type = Nullable.GetUnderlyingType(destinationMemberType) ?? destinationMemberType;
            foreach (var member in type.GetFieldsAndProperties(true, _arg.Context.AttributeMetadata))
            {
                if (member.ShouldMapMember(_arg, MemberSide.Destination))
                    MarkSameName(member);
            }
        }

        /// <summary>
        /// Marks source members that are read by resolvers of a nested destination path, eg. Map(dest => dest.Child.Name, src => src.Name).
        /// </summary>
        public void MarkUsedBy(IEnumerable<InvokerModel> nextResolvers)
        {
            foreach (var resolver in nextResolvers)
            {
                Visit(resolver.Invoker?.Body);
                Visit(resolver.Condition?.Body);
            }
        }

        /// <summary>
        /// Marks source members that are read by ConstructUsing.
        /// </summary>
        public void MarkUsedByConstructor(LambdaExpression? constructUsing)
        {
            if (constructUsing != null)
                Visit(constructUsing.Apply(_arg.MapType, _source));
        }

        /// <inheritdoc />
        protected override Expression VisitMember(MemberExpression node)
        {
            if (TrimConversion(node.Expression) == _source)
                MappedMembers.Add(node.Member.Name);

            return base.VisitMember(node);
        }

        private static Expression? TrimConversion(Expression? node)
        {
            while (node is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked or ExpressionType.TypeAs } unary)
                node = unary.Operand;
            return node;
        }
    }
}
