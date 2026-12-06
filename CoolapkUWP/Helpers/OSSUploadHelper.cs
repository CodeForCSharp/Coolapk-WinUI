using CoolapkUWP.Models.Upload;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Helpers
{
    public static class OSSUploadHelper
    {
        private const string callbackVar = "eyJ4OnZhcjEiOiJmYWxzZSJ9";
        private const string callback = "eyJjYWxsYmFja0JvZHlUeXBlIjoiYXBwbGljYXRpb25cL2pzb24iLCJjYWxsYmFja0hvc3QiOiJhcGkuY29vbGFway5jb20iLCJjYWxsYmFja1VybCI6Imh0dHBzOlwvXC9hcGkuY29vbGFway5jb21cL3Y2XC9jYWxsYmFja1wvbW9iaWxlT3NzVXBsb2FkU3VjY2Vzc0NhbGxiYWNrP2NoZWNrQXJ0aWNsZUNvdmVyUmVzb2x1dGlvbj0wJnZlcnNpb25Db2RlPTIxMDIwMzEiLCJjYWxsYmFja0JvZHkiOiJ7XCJidWNrZXRcIjoke2J1Y2tldH0sXCJvYmplY3RcIjoke29iamVjdH0sXCJoYXNQcm9jZXNzXCI6JHt4OnZhcjF9fSJ9";

        private static readonly HttpClient _httpClient = new HttpClient();

        /// <summary>
        /// 使用阿里云 OSS V1 签名直传对象并返回回调响应体，避免依赖非 AOT 兼容的 OSS SDK。
        /// </summary>
        public static async Task<string> OssUploadAsync(
            UploadPrepareInfo prepareInfo,
            UploadFileInfo fileInfo,
            Stream stream,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            byte[] payload = ReadAllBytes(stream);
            byte[] md5Bytes = MD5.HashData(payload);
            string contentMd5 = Convert.ToBase64String(md5Bytes);
            string date = DateTimeOffset.UtcNow.ToString("r", CultureInfo.InvariantCulture);

            string endpoint = prepareInfo.EndPoint
                .Replace("https://", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("http://", string.Empty, StringComparison.OrdinalIgnoreCase)
                .TrimEnd('/');
            string objectKey = fileInfo.UploadFileName.TrimStart('/');
            string escapedKey = string.Join("/", objectKey.Split('/').Select(Uri.EscapeDataString));
            Uri requestUri = new Uri($"https://{prepareInfo.Bucket}.{endpoint}/{escapedKey}");

            SortedDictionary<string, string> ossHeaders = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["x-oss-callback"] = callback,
                ["x-oss-callback-var"] = callbackVar
            };
            if (!string.IsNullOrEmpty(prepareInfo.SecurityToken))
            {
                ossHeaders["x-oss-security-token"] = prepareInfo.SecurityToken;
            }

            StringBuilder canonicalizedHeaders = new StringBuilder();
            foreach (KeyValuePair<string, string> header in ossHeaders)
            {
                canonicalizedHeaders.Append(header.Key).Append(':').Append(header.Value.Trim()).Append('\n');
            }

            string canonicalizedResource = $"/{prepareInfo.Bucket}/{objectKey}";
            string stringToSign = $"PUT\n{contentMd5}\n{contentType}\n{date}\n{canonicalizedHeaders}{canonicalizedResource}";
            byte[] signatureBytes = HMACSHA1.HashData(
                Encoding.UTF8.GetBytes(prepareInfo.AccessKeySecret),
                Encoding.UTF8.GetBytes(stringToSign));
            string signature = Convert.ToBase64String(signatureBytes);

            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Put, requestUri);
            using ByteArrayContent content = new ByteArrayContent(payload);
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            content.Headers.ContentMD5 = md5Bytes;
            request.Content = content;

            request.Headers.TryAddWithoutValidation("Date", date);
            request.Headers.TryAddWithoutValidation("Authorization", $"OSS {prepareInfo.AccessKeyID}:{signature}");
            foreach (KeyValuePair<string, string> header in ossHeaders)
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }

        private static byte[] ReadAllBytes(Stream stream)
        {
            if (stream is MemoryStream ms && ms.Position == 0)
            {
                return ms.ToArray();
            }

            using MemoryStream buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}
