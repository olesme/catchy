using System.Collections;
using System.Reflection;
using Microsoft.Playwright;

namespace Catchy.Sdk
{
    /// <summary>
    /// Names the Playwright calls a check makes after the check: in a Playwright trace they appear under the chain's text
    /// (<c>Check.That(locator).IsVisible()</c>) at the line that wrote it, instead of at a frame inside Catchy.
    /// </summary>
    /// <remarks>
    /// Playwright takes a call's title and location from its API zone, and a call made while a zone is set reuses that
    /// zone; this sets one around the check, the way Playwright's own <c>Expect</c> names itself. The zone is internal to
    /// Playwright (<c>ChannelOwner._connection</c>, <c>Connection.ApiZone</c>, <c>ApiZone</c>, <c>StackFrame</c>); it is
    /// bound once, and a Playwright version without it fails with a message naming the missing member.
    /// </remarks>
    public static class PwTrace
    {
        private static readonly Lazy<Binding> Bound = new(() => Binding.Create(), LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>Throws when the installed Playwright lacks the API zone; for a test that guards the binding.</summary>
        public static void EnsureAvailable() => _ = Bound.Value;

        /// <summary>Whether <paramref name="target"/> is an object of Playwright's, whose calls a trace records.</summary>
        public static bool CanName(object? target) => target is not null && Bound.Value.IsPlaywrightObject(target);

        /// <summary>
        /// Runs the chain of <paramref name="pipeline"/> in a zone titled with its text and located at its source, so
        /// every Playwright call its checks make on <paramref name="target"/> appears under it in the trace. A target
        /// that is not Playwright's own (an implementation of the interface written for a test) has no trace, so the
        /// chain runs as it is.
        /// </summary>
        public static void NameChain(AssertionPipeline pipeline, object? target)
        {
            if (!CanName(target)) return;
            pipeline.AddExecutionWrapper(async (p, next) =>
                await InZoneAsync(target!, ChainRenderer.Render(p.Links, int.MaxValue).chain, p.Source,
                    async () => { await next().ConfigureAwait(false); return true; }).ConfigureAwait(false));
        }

        /// <summary>
        /// Runs <paramref name="action"/> with the Playwright calls it makes on <paramref name="target"/> (a page, frame,
        /// locator or browser context) titled <paramref name="title"/> at <paramref name="source"/>. Inside a zone that
        /// is already set, the outer one stays.
        /// </summary>
        public static async Task<T> InZoneAsync<T>(object target, string title, SourceLocation source, Func<Task<T>> action)
        {
            var b = Bound.Value;
            var zones = b.ZonesOf(target);
            if (zones.Value is IList current && current.Count > 0 && current[0] is not null)
                return await action().ConfigureAwait(false);

            var zone = b.Zone(title, source);
            if (zones.Value is IList existing && existing.Count > 0)
            {
                existing[0] = zone;
                try { return await action().ConfigureAwait(false); }
                finally { existing[0] = null; }
            }

            var list = (IList)Activator.CreateInstance(b.ZoneListType)!;
            list.Add(zone);
            zones.Value = list;
            try { return await action().ConfigureAwait(false); }
            finally { list[0] = null; }
        }

        // Connection.ApiZone: an AsyncLocal<List<ApiZone?>>, read and written through its Value property.
        private sealed class ZoneSlot(object asyncLocal, PropertyInfo valueProperty)
        {
            public object? Value
            {
                get => valueProperty.GetValue(asyncLocal);
                set => valueProperty.SetValue(asyncLocal, value);
            }
        }

        private sealed class Binding
        {
            private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            public Type ZoneListType { get; private init; } = null!;
            private FieldInfo ConnectionField { get; init; } = null!;
            private PropertyInfo ZonesProperty { get; init; } = null!;
            private PropertyInfo AsyncLocalValue { get; init; } = null!;
            private Type ZoneType { get; init; } = null!;
            private Type FrameType { get; init; } = null!;
            private Type FrameListType { get; init; } = null!;
            private PropertyInfo ZoneTitle { get; init; } = null!;
            private PropertyInfo ZoneInternal { get; init; } = null!;
            private PropertyInfo ZoneFrames { get; init; } = null!;
            private PropertyInfo FrameFile { get; init; } = null!;
            private PropertyInfo FrameLine { get; init; } = null!;
            private PropertyInfo FrameFunction { get; init; } = null!;

            public static Binding Create()
            {
                var asm = typeof(IPage).Assembly;
                var version = asm.GetName().Version;
                InvalidOperationException Missing(string what) => new(
                    $"Catchy.Playwright names its checks in Playwright traces through Playwright's internal API zone, and " +
                    $"Microsoft.Playwright {version} has no {what}. This Playwright version is not supported by this Catchy.Playwright version yet.");
                Type T(string name) => asm.GetType(name) ?? throw Missing($"type {name}");
                PropertyInfo P(Type t, string name) => t.GetProperty(name, Any) ?? throw Missing($"property {t.Name}.{name}");

                var owner = T("Microsoft.Playwright.Transport.ChannelOwner");
                var connection = T("Microsoft.Playwright.Transport.Connection");
                var zone = T("Microsoft.Playwright.Transport.ApiZone");
                var frame = T("Microsoft.Playwright.Transport.Protocol.StackFrame");
                var zones = P(connection, "ApiZone");

                return new Binding
                {
                    ConnectionField = owner.GetField("_connection", Any) ?? throw Missing("field ChannelOwner._connection"),
                    ZonesProperty = zones,
                    AsyncLocalValue = zones.PropertyType.GetProperty("Value") ?? throw Missing("Connection.ApiZone.Value"),
                    ZoneListType = typeof(List<>).MakeGenericType(zone),
                    ZoneType = zone,
                    FrameType = frame,
                    FrameListType = typeof(List<>).MakeGenericType(frame),
                    ZoneTitle = P(zone, "Title"),
                    ZoneInternal = P(zone, "Internal"),
                    ZoneFrames = P(zone, "Frames"),
                    FrameFile = P(frame, "File"),
                    FrameLine = P(frame, "Line"),
                    FrameFunction = P(frame, "Function"),
                };
            }

            public bool IsPlaywrightObject(object target)
            {
                var owner = target is ILocator locator ? locator.Page : target;
                return owner is not null && ConnectionField.DeclaringType!.IsInstanceOfType(owner);
            }

            public ZoneSlot ZonesOf(object target)
            {
                var owner = target is ILocator locator ? locator.Page : target;
                var connection = ConnectionField.GetValue(owner)
                    ?? throw new ArgumentException($"PwTrace needs a Playwright object, not {target.GetType().FullName}.", nameof(target));
                return new ZoneSlot(ZonesProperty.GetValue(connection)!, AsyncLocalValue);
            }

            public object Zone(string title, SourceLocation source)
            {
                var frames = (IList)Activator.CreateInstance(FrameListType)!;
                if (!string.IsNullOrEmpty(source.File))
                {
                    var frame = Activator.CreateInstance(FrameType, nonPublic: true)!;
                    FrameFile.SetValue(frame, source.File);
                    FrameLine.SetValue(frame, source.Line);
                    FrameFunction.SetValue(frame, source.Member);
                    frames.Add(frame);
                }

                var zone = Activator.CreateInstance(ZoneType, nonPublic: true)!;
                ZoneTitle.SetValue(zone, title);
                ZoneInternal.SetValue(zone, false);
                ZoneFrames.SetValue(zone, frames);
                return zone;
            }
        }
    }
}
