using System.Net;
using System.Text;
using Catchy;
using CatchyCoreTests.Helpers;
using static Catchy.StatelessAlias;

namespace CatchyCoreTests.Assertions.Network;

// Body() and BodyJson() read the response body when the checks run.
public class HttpBodyAssertionsTests
{
    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    [Fact]
    public async Task Body_gives_the_body_as_a_string()
    {
        using var response = Json("{\"success\":true}");
        await Check.That(response).IsSuccessful().And().Body().Contains("success");
    }

    [Fact]
    public async Task BodyJson_gives_the_root_element()
    {
        using var response = Json("{\"id\":7,\"name\":\"Ann\",\"tags\":[\"a\",\"b\"]}");

        await Check.That(response).BodyJson().AtPath("id").Exists();
        await Check.That(response).BodyJson().AtPath("tags").HasArrayLength(2);

        var msg = await Catch.FailureOf(async () => await Check.That(response).BodyJson().AtPath("missing").Exists());
        Assert.Contains("BodyJson()", msg);
    }

    [Fact]
    public async Task A_body_that_is_not_json_is_a_soft_failure()
    {
        using var response = Json("not json");
        var verify = new SoftAsserter();

        await verify.That(response).BodyJson().IsObject();

        Assert.Equal(1, verify.ErrorCount);
    }

    [Fact]
    public async Task Building_the_chain_does_not_read_the_body()
    {
        HttpResponseMessage? none = null;
        _ = Check.That(none).Body().Contains("x"); // no exception: nothing is read until the chain runs
        await Catch.FailureOf(async () => await Check.That(none).Body().Contains("x"));
    }
}
