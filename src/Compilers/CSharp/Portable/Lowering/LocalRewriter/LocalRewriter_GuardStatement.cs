// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using Microsoft.CodeAnalysis.CSharp.Symbols;
using Microsoft.CodeAnalysis.PooledObjects;

namespace Microsoft.CodeAnalysis.CSharp
{
    internal sealed partial class LocalRewriter
    {
        public override BoundNode VisitGuardStatement(BoundGuardStatement node)
        {
            Debug.Assert(node != null);

            var rewrittenCondition = VisitExpression(node.Condition);
            var rewrittenBody = VisitStatement(node.Body);
            Debug.Assert(rewrittenBody is { });

            // guard (condition) { body }
            //
            // becomes:
            //
            // GotoIfTrue condition afterguard;
            // body;
            // afterguard:
            //
            // Note: body is required to exit the scope, so there's no need for
            // any continuation after the body. The afterguard label is where
            // execution continues when condition is true (guard passes).

            var afterguard = new GeneratedLabelSymbol("afterguard");
            var builder = ArrayBuilder<BoundStatement>.GetInstance();

            builder.Add(new BoundConditionalGoto(rewrittenCondition.Syntax, rewrittenCondition, true, afterguard));
            builder.Add(rewrittenBody);
            builder.Add(BoundSequencePoint.CreateHidden());
            builder.Add(new BoundLabelStatement(node.Syntax, afterguard));

            return new BoundStatementList(node.Syntax, builder.ToImmutableAndFree(), node.HasErrors);
        }
    }
}
