using OpenQA.Selenium;

namespace Catchy.Sdk
{
    /// <summary>
    /// The Selenium part of the waiting checks; the polling itself is <see cref="Polling"/>. Each read is a separate
    /// request to the browser, and an element can go stale or be missing between two of them, so WebDriver errors mean
    /// "not yet" and the next poll reads again.
    /// </summary>
    public static class SeleniumChecks
    {
        /// <summary>WebDriver errors (a stale or missing element) are retried by the next poll.</summary>
        public static bool IsTransient(Exception ex) => ex is WebDriverException;

        /// <summary>A waiting check over a value read from the browser.</summary>
        public static CheckOperation Poll<T>(Func<T> read, Func<T, bool> holds, Func<T?, string> describe,
            AssertionPipeline pipeline, bool isSkipped)
            => Polling.Check(read, holds, describe, pipeline, isSkipped, IsTransient);

        /// <summary>
        /// Finds the element for <paramref name="by"/>, waiting for it to appear; throws <see cref="NoSuchElementException"/>
        /// when none does within the timeout.
        /// </summary>
        public static IWebElement FindWithin(ISearchContext context, By by, AssertionPipeline pipeline)
        {
            try
            {
                return Polling.Until(() => context.FindElement(by), pipeline, ex => ex is NoSuchElementException);
            }
            catch (NoSuchElementException ex)
            {
                throw new NoSuchElementException($"No element found for {by}{Polling.Within(Polling.GetTimeout(pipeline))}", ex);
            }
        }
    }
}
