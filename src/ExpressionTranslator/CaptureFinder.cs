using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace ExpressionDebugger
{
    internal sealed class CaptureFinder : ExpressionVisitor
    {
        private readonly HashSet<ParameterExpression> _declared = new HashSet<ParameterExpression>();
        private bool _hasCapture;

        public static bool HasCapture(LambdaExpression node)
        {
            var finder = new CaptureFinder();
            finder.Visit(node);
            return finder._hasCapture;
        }

        protected override Expression VisitLambda<T>(Expression<T> node)
        {
            var added = node.Parameters.Where(_declared.Add).ToList();
            var result = base.VisitLambda(node);
            _declared.ExceptWith(added);
            return result;
        }

        protected override Expression VisitBlock(BlockExpression node)
        {
            var added = node.Variables.Where(_declared.Add).ToList();
            var result = base.VisitBlock(node);
            _declared.ExceptWith(added);
            return result;
        }

        protected override CatchBlock VisitCatchBlock(CatchBlock node)
        {
            var added = node.Variable != null && _declared.Add(node.Variable);
            var result = base.VisitCatchBlock(node);
            if (added)
                _declared.Remove(node.Variable!);
            return result;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (!_declared.Contains(node))
                _hasCapture = true;
            return node;
        }
    }
}
