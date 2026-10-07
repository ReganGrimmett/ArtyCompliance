using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

/// <summary>
/// Captures an HTTP or HTTPS link from the admitted page without enabling browser disk
/// downloads. Outbound destinations follow the runner's unrestricted network policy.
/// No arbitrary HTTP method, header, body, proxy or caller-chosen path is accepted.
/// </summary>
internal sealed class PlaywrightDownloadCapture
{
    private readonly WebRunnerNetworkPolicy _policy;
    private readonly Func<HttpMessageHandler>? _testTransport;

    internal PlaywrightDownloadCapture(WebRunnerNetworkPolicy policy, Func<HttpMessageHandler>? testTransport = null)
    {
        _policy = policy;
        _testTransport = testTransport;
    }

    internal async Task<WebRunnerDownloadCapture> CaptureAsync(
        IPage page, ArtimationNativeActionRequest request, CancellationToken cancellationToken)
    {
        var binding = request.WebDownload ?? throw Invalid();
        WebRunnerDownloadRules.ValidateBinding(binding, request);
        var link = page.Locator(binding.Declaration.Selector);
        // Fixed DOM inspection only; authored JavaScript is never evaluated.
        if (await link.EvaluateAsync<string>("element => element.tagName").WaitAsync(cancellationToken) != "A")
            throw Invalid();
        var href = await link.GetAttributeAsync("href").WaitAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(href) || href.Length > 4096 ||
            !Uri.TryCreate(new Uri(page.Url), href, out var uri))
            throw Invalid();
        var hosts = WebRunnerRules.NormalizeAllowedHosts(binding.AllowedHosts);
        using var handler = _testTransport?.Invoke() ?? CreatePinnedHandler(hosts);
        using var client = new HttpClient(handler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
        for (var hop = 0; hop <= 5; hop++)
        {
            ValidateUrl(uri, hosts);
            // Recheck all addresses even if this hop can reuse an existing TLS socket.
            await _policy.ResolveDownloadAddressesAsync(uri.DnsSafeHost, hosts, cancellationToken);
            using var message = new HttpRequestMessage(HttpMethod.Get, uri);
            var cookies = await page.Context.CookiesAsync([uri.AbsoluteUri]).WaitAsync(cancellationToken);
            var cookieHeader = string.Join("; ", cookies.Select(cookie => cookie.Name + "=" + cookie.Value));
            if (Encoding.UTF8.GetByteCount(cookieHeader) > 32768 ||
                cookieHeader.Any(character => character is '\r' or '\n'))
                throw Invalid();
            if (cookieHeader.Length != 0) message.Headers.Add("Cookie", cookieHeader);
            message.Headers.TryAddWithoutValidation("Accept", binding.Declaration.ContentType);
            message.Headers.TryAddWithoutValidation("Accept-Encoding", "identity");
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (IsRedirect(response.StatusCode))
            {
                if (hop == 5 || response.Headers.Location is null ||
                    !Uri.TryCreate(uri, response.Headers.Location, out var next))
                    throw Invalid();
                uri = next;
                continue;
            }
            if (response.StatusCode != HttpStatusCode.OK ||
                !string.Equals(response.Content.Headers.ContentType?.MediaType,
                    binding.Declaration.ContentType, StringComparison.OrdinalIgnoreCase) ||
                response.Content.Headers.ContentEncoding.Any(encoding =>
                    !string.Equals(encoding, "identity", StringComparison.OrdinalIgnoreCase)) ||
                response.Content.Headers.ContentLength is 0 ||
                response.Content.Headers.ContentLength > binding.Declaration.MaximumBytes)
                throw Invalid();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var content = await ReadBoundedAsync(stream, binding.Declaration.MaximumBytes, cancellationToken);
            if (response.Content.Headers.ContentLength.HasValue &&
                response.Content.Headers.ContentLength != content.LongLength)
                throw Invalid();
            return new(binding, DateTime.UtcNow, new(binding.Declaration.FileName,
                binding.Declaration.ContentType, content,
                Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant()));
        }
        throw Invalid();
    }

    internal static async Task<byte[]> ReadBoundedAsync(Stream stream, int maximumBytes, CancellationToken cancellationToken)
    {
        if (maximumBytes is < 1 or > WebRunnerDownloadRules.MaximumFileBytes) throw Invalid();
        using var output = new MemoryStream(Math.Min(maximumBytes, 8192));
        var buffer = new byte[Math.Min(maximumBytes + 1, 8192)];
        while (true)
        {
            // Read at most the remaining allowance plus one overflow sentinel byte.
            var count = await stream.ReadAsync(buffer.AsMemory(0,
                (int)Math.Min(buffer.Length, maximumBytes - output.Length + 1)), cancellationToken);
            if (count == 0) break;
            if (output.Length + count > maximumBytes) throw Invalid();
            if (output.Capacity < output.Length + count)
                output.Capacity = (int)Math.Min(maximumBytes, Math.Max(output.Length + count, output.Capacity * 2L));
            output.Write(buffer, 0, count);
        }
        if (output.Length == 0) throw Invalid();
        return output.ToArray();
    }

    private SocketsHttpHandler CreatePinnedHandler(IReadOnlySet<string> hosts) => new()
    {
        AllowAutoRedirect = false, UseProxy = false, UseCookies = false,
        AutomaticDecompression = DecompressionMethods.None, MaxResponseHeadersLength = 32,
        ConnectTimeout = TimeSpan.FromSeconds(15),
        ConnectCallback = async (context, cancellationToken) =>
        {
            var addresses = await _policy.ResolveDownloadAddressesAsync(context.DnsEndPoint.Host, hosts, cancellationToken);
            foreach (var address in addresses)
            {
                var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch (SocketException) { socket.Dispose(); }
                catch { socket.Dispose(); throw; }
            }
            throw new WebRunnerNetworkPolicyException("Download connection failed.");
        }
    };

    private static void ValidateUrl(Uri uri, IReadOnlySet<string> hosts)
    {
        _ = hosts;
        if (uri.AbsoluteUri.Length > 4096 ||
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) || uri.UserInfo.Length != 0)
            throw Invalid();
    }
    private static bool IsRedirect(HttpStatusCode status) =>
        status is HttpStatusCode.MovedPermanently or HttpStatusCode.Redirect or
            HttpStatusCode.RedirectMethod or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;
    private static ArtimationValidationException Invalid() =>
        new("artimation.web_download.capture_invalid", "Governed download capture violates its admitted file or network contract.");
}
