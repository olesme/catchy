using System.Text;

namespace Catchy
{
    /// <summary>
    /// An exception thrown by a hook (<c>OnAssertion</c>, <c>OnSoftFailure</c> or <c>OnFlush</c>), as passed to
    /// <see cref="AssertionSettings.OnHookError"/> handlers.
    /// </summary>
    public sealed class HookError(string hook, Exception exception, AssertionInfo? info)
    {
        /// <summary>The hook that threw: <c>OnAssertion</c>, <c>OnSoftFailure</c> or <c>OnFlush</c>.</summary>
        public string Hook { get; } = hook;

        public Exception Exception { get; } = exception;

        /// <summary>The assertion the hook was called for; null for <c>OnFlush</c>.</summary>
        public AssertionInfo? Info { get; } = info;
    }

    /// <summary>
    /// Thrown when hooks fail and no <see cref="AssertionSettings.OnHookError"/> handler is set. When the assertion
    /// (or the soft-assertion flush) failed too, its failure is in <see cref="AssertionFailure"/> and in the message.
    /// </summary>
    public sealed class HookException : Exception
    {
        public HookException(string hook, IReadOnlyList<Exception> errors, AssertionException? assertionFailure)
            : base(BuildMessage(hook, errors, assertionFailure),
                   errors.Count == 1 ? errors[0] : new AggregateException(errors))
        {
            Hook = hook;
            Errors = errors;
            AssertionFailure = assertionFailure;
        }

        public string Hook { get; }

        public IReadOnlyList<Exception> Errors { get; }

        public AssertionException? AssertionFailure { get; }

        private static string BuildMessage(string hook, IReadOnlyList<Exception> errors, AssertionException? assertionFailure)
        {
            var sb = new StringBuilder();
            sb.Append(errors.Count == 1 ? $"{hook} hook failed: " : $"{errors.Count} {hook} hooks failed: ");
            sb.Append(string.Join("; ", errors.Select(e => $"{e.GetType().Name}: {e.Message}")));
            if (assertionFailure is not null)
            {
                sb.AppendLine();
                sb.AppendLine();
                sb.Append(assertionFailure.Message);
            }
            return sb.ToString();
        }
    }
}
