using System.Collections.Generic;
using System.Linq.Expressions;
using Mapster.Models;

namespace Mapster
{
    public class CompileContext
    {
        public HashSet<TypeTuple> Running { get; } = new();
        public Stack<TypeAdapterConfig> Configs { get; } = new();
        public Stack<TypeTuple> OvverideContexts { get; } = new();
        public TypeAdapterConfig Config => Configs.Peek();
        public int? MaxDepth { get; set; }
        public int Depth { get; set; }
        public HashSet<ParameterExpression> ExtraParameters { get; } = new();
        public HashSet<(Expression param, CompileArgument arg)> NullChecks { get; } = new();

        internal AttributeMetadataCache AttributeMetadata { get; } = new();

        internal bool IsSubFunction()
        {
            return MaxDepth.HasValue || ExtraParameters.Count > 0;
        }

        public CompileContext(TypeAdapterConfig config)
        {
            Configs.Push(config);
        }
    }
}