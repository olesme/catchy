namespace Catchy.Sdk
{
    public static class AssertionsAccessors
    {
        public static AssertionPipeline GetPipeline(this ValueAssertions a) => a._pipeline;

        public static TValue GetValue<TValue>(this ValueAssertions<TValue> a)
            => a.GetValue();
        /// <summary>The value, awaiting it first when it is provided asynchronously (once per chain).</summary>
        public static async Task<TValue?> GetValueAsync<TValue>(this ValueAssertions<TValue> a)
        {
            var pipeline = a.GetPipeline();
            await pipeline.ResolveAsync(pipeline.ResolverCount).ConfigureAwait(false);
            return a.GetValue();
        }

        public static TValue GetValue<TSelf, TValue>(this ValueAssertions<TSelf, TValue> a)
            where TSelf : ValueAssertions<TSelf, TValue>
            => a.GetValue();

        /// <summary>The value, awaiting it first when it is provided asynchronously (once per chain).</summary>
        public static async Task<TValue?> GetValueAsync<TSelf, TValue>(this ValueAssertions<TSelf, TValue> a)
            where TSelf : ValueAssertions<TSelf, TValue>
        {
            var pipeline = a.GetPipeline();
            await pipeline.ResolveAsync(pipeline.ResolverCount).ConfigureAwait(false);
            return a.GetValue();
        }

        public static TAssert Op<TAssert>(this TAssert a, CheckOperation op)
            where TAssert : IAssertions
        { ((IAssertions)a).AddOp(op); return a; }

        public static ValueAssertions<T> Op<T>(this ValueAssertions<T> a, Func<ValueAssertions<T>, CheckOperation> opFactory)
        {
            if (a is Catchy.IQuantifiedCapture<T> quantified)
            {
                quantified.AddFactory(opFactory);
                return a;
            }

            // A chain with asynchronously provided values: the check is created when it runs, after awaiting the values
            // created before it (its own, or the one it is projected from).
            var pipeline = a.GetPipeline();
            var resolvers = pipeline.ResolverCount;
            if (resolvers > 0)
            {
                ((IAssertions)a).AddOp(CheckOperation.Deferred(async () =>
                {
                    await pipeline.ResolveAsync(resolvers).ConfigureAwait(false);
                    return opFactory(a);
                }));
                return a;
            }

            // Checks read the value when they are created; for a projected value that must wait until the chain runs.
            if (a.IsProjected)
            {
                ((IAssertions)a).AddOp(CheckOperation.Deferred(() => opFactory(a)));
                return a;
            }

            var op = opFactory(a);
            // Hooks see the value under test as AssertionInfo.Actual. A provider-backed or projected value is only
            // known when the check runs, so it is left to the check.
            if (op.ActualObject is null && !a.HasDeferredValue)
                op = op.WithActual(a.GetValue());
            ((IAssertions)a).AddOp(op);
            return a;
        }

        /// <summary>
        /// Adds a custom assertion to the chain: renders it as <c>.{name}(args)</c> and checks <paramref name="passes"/>
        /// against the value when the chain runs, with <paramref name="failBody"/> as the failure message. Soft or
        /// hard mode, hooks, <c>Because</c>, <c>When</c> and quantified entries (<c>ThatEachOf</c>) apply as to a
        /// built-in assertion. A provider-backed value is awaited once.
        /// </summary>
        /// <example>
        /// <code>
        /// public static ValueAssertions&lt;Order&gt; IsShippable(this ValueAssertions&lt;Order&gt; a)
        ///     => a.Assertion("IsShippable", o => o.Status == OrderStatus.Confirmed,
        ///                    o => $"Expected order {o.Id} to be shippable, but it is {o.Status}");
        /// </code>
        /// </example>
        public static ValueAssertions<T> Assertion<T>(this ValueAssertions<T> a, string name,
            Func<T, bool> passes, Func<T, string> failBody, params string?[] args)
            => AddCustom(a, name, passes, failBody, guard: false, args);

        /// <summary>
        /// Like <see cref="Assertion{T}"/>, for a precondition of the checks after it in the chain (the value exists,
        /// has the right shape). When it fails in soft mode, the rest of the chain is skipped instead of failing again
        /// for the same reason; built-in examples are <c>IsNotNull</c> and <c>IsInstanceOf</c>.
        /// </summary>
        public static ValueAssertions<T> Guard<T>(this ValueAssertions<T> a, string name,
            Func<T, bool> passes, Func<T, string> failBody, params string?[] args)
            => AddCustom(a, name, passes, failBody, guard: true, args);

        private static ValueAssertions<T> AddCustom<T>(ValueAssertions<T> a, string name,
            Func<T, bool> passes, Func<T, string> failBody, bool guard, string?[] args)
        {
            a.Link(name, args);
            return a.Op(x => CheckOperation.Sync(() => passes(x.GetValue()), () => failBody(x.GetValue()), guard: guard));
        }

        public static bool IsSkipped<TAssert>(this TAssert a)
            where TAssert : IAssertions
            => ((IAssertions)a).IsSkipped();

        public static TAssert Link<TAssert>(this TAssert a, string method, params string?[] exprs)
            where TAssert : IAssertions
        {
            var parts = new List<string> { $".{method}(" };
            bool first = true;
            foreach (var e in exprs)
            {
                if (string.IsNullOrEmpty(e)) continue;
                if (!first) parts.Add(", ");
                parts.Add(e!);
                first = false;
            }
            parts.Add(")");
            ((IAssertions)a).AddLinks([.. parts]);
            return a;
        }

        public static TAssert Link<TAssert>(this TAssert a, string method, Type type, params string?[] exprs)
            where TAssert : IAssertions
        {
            var parts = new List<string>
            {
                $".{method}<",
                TypeHelper.FriendlyName(type),
                ">",
                "("
            };
            bool first = true;
            foreach (var e in exprs)
            {
                if (string.IsNullOrEmpty(e)) continue;
                if (!first) parts.Add(", ");
                parts.Add(e!);
                first = false;
            }
            parts.Add(")");
            ((IAssertions)a).AddLinks([.. parts]);
            return a;
        }

        public static TAssert Link<TAssert>(this TAssert a, string method, IEnumerable<Type> types, params string?[] exprs)
            where TAssert : IAssertions
        {
            var parts = new List<string> { $".{method}<" };
            bool first = true;
            foreach (var type in types)
            {
                string typeName = TypeHelper.FriendlyName(type);
                if (string.IsNullOrEmpty(typeName)) continue;
                if (!first) parts.Add(", ");
                parts.Add(typeName);
                first = false;
            }
            parts.Add(">(");
            first = true;
            foreach (var e in exprs)
            {
                if (string.IsNullOrEmpty(e)) continue;
                if (!first) parts.Add(", ");
                parts.Add(e!);
                first = false;
            }
            parts.Add(")");
            ((IAssertions)a).AddLinks([.. parts]);
            return a;
        }

        public static TAssert Skip<TAssert>(this TAssert a, string? reason = null)
    where TAssert : IAssertions
        {
            ((IAssertions)a).Skip(reason);
            return a;
        }

        /// <summary>
        /// Creates a projected assertion context for a sub-value.
        /// Prefer <see cref="DelegateTo{TSelf, TValue}(ValueAssertions{TSelf}, Func{TSelf, TValue}, Action{ValueAssertions{TValue}}, string?, string?[])"/>
        /// for custom DSL methods, so internal delegated links do not leak into the outer chain.
        /// </summary>
        [global::System.Diagnostics.DebuggerHidden, global::System.Diagnostics.StackTraceHidden]
        public static ValueAssertions<TValue> For<TSelf, TValue>(
            this ValueAssertions<TSelf> a,
            Func<TSelf, TValue> select,
            string? propertyName = null)
            where TSelf : notnull
        {
            if (propertyName is not null)
                a.Link(propertyName);
            return new ValueAssertions<TValue>(a.GetPipeline(), Projection(a, select), deferred: true);
        }

        // The projected value is computed when a check reads it, not while the chain is built; a null parent gives
        // default, as a missing member would.
        private static Func<TValue> Projection<TSelf, TValue>(ValueAssertions<TSelf> a, Func<TSelf, TValue> select)
            where TSelf : notnull
            => () => a.GetValue() is { } parent ? select(parent) : default!;

        /// <summary>
        /// Delegates to assertions for a projected sub-value while keeping the outer chain clean.
        /// Any links produced by delegated assertions are scoped and removed after capture.
        /// </summary>
        /// <remarks>
        /// This enables composition of existing assertion methods without polluting the public chain.
        /// Example visible chain: <c>Check.That(product).HasValidSku()</c>
        /// while delegated checks can internally call <c>StartsWith</c>, <c>IsNotEmpty</c>, etc.
        /// </remarks>
        [global::System.Diagnostics.DebuggerHidden, global::System.Diagnostics.StackTraceHidden]
        public static ValueAssertions<TSelf> DelegateTo<TSelf, TValue>(
            this ValueAssertions<TSelf> a,
            Func<TSelf, TValue> select,
            Action<ValueAssertions<TValue>> delegated,
            string? outerMethod = null,
            params string?[] outerExprs)
            where TSelf : notnull
        {
            if (outerMethod is not null)
                a.Link(outerMethod, outerExprs);

            var pipeline = a.GetPipeline();
            var linkCountBefore = pipeline.Links.Count;

            try
            {
                delegated(new ValueAssertions<TValue>(pipeline, Projection(a, select), deferred: true));
            }
            finally
            {
                if (pipeline.Links.Count > linkCountBefore)
                    pipeline.Links.RemoveRange(linkCountBefore, pipeline.Links.Count - linkCountBefore);
            }

            return a;
        }
    }
}
