using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Kiota.BearerAuthenticationProvider.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class BearerAuthenticationProviderTests : HostedUnitTest
{
    public BearerAuthenticationProviderTests(Host host) : base(host)
    {
    }

    [Test]
    public async ValueTask Filtered_host_array_is_independent_of_the_caller(CancellationToken cancellationToken)
    {
        string[] hosts = ["api.example.com", " ", "files.example.com"];
        var provider = new BearerAuthenticationProvider("test", hosts);
        hosts[2] = "other.example.com";
        var request = new RequestInformation { URI = new System.Uri("https://files.example.com") };

        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);
        await Assert.That(request.Headers.ContainsKey("Authorization")).IsTrue();

        request.URI = new System.Uri("https://other.example.com");
        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);
        await Assert.That(request.Headers.ContainsKey("Authorization")).IsFalse();
    }

    [Test]
    public async ValueTask Repeated_authentication_replaces_stale_headers_and_keeps_original_hosts(CancellationToken cancellationToken)
    {
        string[] hosts = ["api.example.com"];
        var provider = new BearerAuthenticationProvider("test", hosts);
        hosts[0] = "other.example.com";
        var request = new RequestInformation { URI = new System.Uri("https://api.example.com/path") };
        request.Headers.Add("Authorization", "stale");

        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);
        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);
        await Assert.That(request.Headers["Authorization"].Single()).IsEqualTo("Bearer test");

        request.URI = new System.Uri("https://other.example.com/path");
        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);
        await Assert.That(request.Headers.ContainsKey("Authorization")).IsFalse();
    }

    [Test]
    public async ValueTask Adds_token_only_for_allowed_https_hosts(CancellationToken cancellationToken)
    {
        var provider = new BearerAuthenticationProvider("secret", "api.example.com");
        var request = new RequestInformation { URI = new System.Uri("https://api.example.com/v1/items") };

        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);

        await Assert.That(request.Headers.TryGetValue("Authorization", out IEnumerable<string>? values)).IsTrue();
        await Assert.That(values!.Single()).IsEqualTo("Bearer secret");

        request.URI = new System.Uri("https://attacker.example/v1/items");
        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);

        await Assert.That(request.Headers.ContainsKey("Authorization")).IsFalse();
    }

    [Test]
    public async ValueTask Does_not_send_token_over_plain_http_by_default(CancellationToken cancellationToken)
    {
        var provider = new BearerAuthenticationProvider("secret", "api.example.com");
        var request = new RequestInformation { URI = new System.Uri("http://api.example.com/v1/items") };

        await provider.AuthenticateRequestAsync(request, cancellationToken: cancellationToken);

        await Assert.That(request.Headers.ContainsKey("Authorization")).IsFalse();
    }
}
