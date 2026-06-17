using System.Text.Json;
using MailKit;
using MailMessenger.Client.Models;
using MailMessenger.Client.Services;
using MimeKit;

namespace MailMessenger.Client.Tests.Services;

public class MailgramParserTests
{
	private const string MyEmail = "me@yandex.ru";
	private const string PeerEmail = "friend@yandex.ru";

	[Fact]
	public void IsMailgramMessage_ReturnsTrue_WhenProtocolHeaderPresent()
	{
		var mime = CreateMime(withProtocol: true);

		Assert.True(MailgramParser.IsMailgramMessage(mime));
	}

	[Fact]
	public void IsMailgramMessage_ReturnsFalse_WhenProtocolHeaderMissing()
	{
		var mime = CreateMime(withProtocol: false);

		Assert.False(MailgramParser.IsMailgramMessage(mime));
	}

	[Fact]
	public void IsMailgramMessage_IsCaseInsensitiveForHeaderName()
	{
		var mime = new MimeMessage();
		mime.Headers["x-mailgram-protocol"] = Constants.MailgramProtocolValue;

		Assert.True(MailgramParser.IsMailgramMessage(mime));
	}

	[Fact]
	public void TryParseIncoming_ReturnsNull_WhenNotMailgram()
	{
		var mime = CreateMime(withProtocol: false, payload: ValidPayload());

		var result = MailgramParser.TryParseIncoming(mime, new UniqueId(42), MyEmail);

		Assert.Null(result);
	}

	[Fact]
	public void TryParseIncoming_ReturnsNull_WhenBodyIsEmpty()
	{
		var mime = CreateMime(withProtocol: true, payload: null);

		var result = MailgramParser.TryParseIncoming(mime, new UniqueId(1), MyEmail);

		Assert.Null(result);
	}

	[Fact]
	public void TryParseIncoming_ReturnsNull_WhenJsonInvalid()
	{
		var mime = CreateMime(withProtocol: true, rawBody: "{ not json");

		var result = MailgramParser.TryParseIncoming(mime, new UniqueId(1), MyEmail);

		Assert.Null(result);
	}

	[Fact]
	public void TryParseIncoming_ReturnsNull_WhenTypeIsNotMessage()
	{
		var payload = ValidPayload();
		payload.Type = "ping";

		var result = MailgramParser.TryParseIncoming(
			CreateMime(withProtocol: true, payload: payload),
			new UniqueId(1),
			MyEmail);

		Assert.Null(result);
	}

	[Fact]
	public void TryParseIncoming_ReturnsNull_WhenTextMissing()
	{
		var payload = ValidPayload();
		payload.Text = "   ";

		var result = MailgramParser.TryParseIncoming(
			CreateMime(withProtocol: true, payload: payload),
			new UniqueId(1),
			MyEmail);

		Assert.Null(result);
	}

	[Fact]
	public void TryParseIncoming_ParsesValidPlainTextMessage()
	{
		var payload = ValidPayload();
		payload.Text = "Привет!";
		payload.Timestamp = new DateTime(2025, 6, 17, 12, 30, 0, DateTimeKind.Utc);

		var mime = CreateMime(withProtocol: true, payload: payload, messageId: "msg-123");
		var uid = new UniqueId(99);

		var result = MailgramParser.TryParseIncoming(mime, uid, MyEmail);

		Assert.NotNull(result);
		Assert.Equal("msg-123", result.Id);
		Assert.Equal(PeerEmail, result.PeerEmail);
		Assert.Equal("Привет!", result.Text);
		Assert.Equal(new DateTime(2025, 6, 17, 12, 30, 0, DateTimeKind.Utc), result.SentAt);
		Assert.False(result.IsMine);
		Assert.Equal(99, result.ImapUid);
	}

	[Fact]
	public void TryParseIncoming_UsesPayloadId_WhenHeaderMissing()
	{
		var payload = ValidPayload();
		payload.Id = "payload-id-456";

		var mime = CreateMime(withProtocol: true, payload: payload, messageId: null);

		var result = MailgramParser.TryParseIncoming(mime, new UniqueId(1), MyEmail);

		Assert.NotNull(result);
		Assert.Equal("payload-id-456", result.Id);
	}

	[Fact]
	public void TryParseIncoming_NormalizesUnspecifiedTimestampToUtc()
	{
		var payload = ValidPayload();
		payload.Timestamp = new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Unspecified);

		var result = MailgramParser.TryParseIncoming(
			CreateMime(withProtocol: true, payload: payload),
			new UniqueId(1),
			MyEmail);

		Assert.NotNull(result);
		Assert.Equal(DateTimeKind.Utc, result.SentAt.Kind);
		Assert.Equal(new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc), result.SentAt);
	}

	[Fact]
	public void TryParseIncoming_ExtractsPlainTextFromMultipartBody()
	{
		var payload = ValidPayload();
		var json = JsonSerializer.Serialize(payload);

		var mime = new MimeMessage();
		mime.From.Add(MailboxAddress.Parse(PeerEmail));
		mime.To.Add(MailboxAddress.Parse(MyEmail));
		mime.Headers[Constants.MailgramProtocolHeader] = Constants.MailgramProtocolValue;
		mime.Headers[Constants.MailgramIdHeader] = payload.Id;
		mime.Body = new Multipart("mixed")
		{
			new TextPart("plain") { Text = json },
			new TextPart("html") { Text = "<p>ignored</p>" }
		};

		var result = MailgramParser.TryParseIncoming(mime, new UniqueId(5), MyEmail);

		Assert.NotNull(result);
		Assert.Equal(payload.Text, result.Text);
	}

	[Fact]
	public void TryParseIncoming_ResolvesPeerFromTo_WhenFromIsSelf()
	{
		var payload = ValidPayload();
		var mime = CreateMime(withProtocol: true, payload: payload, from: MyEmail, to: PeerEmail);

		var result = MailgramParser.TryParseIncoming(mime, new UniqueId(1), MyEmail);

		Assert.NotNull(result);
		Assert.Equal(PeerEmail, result.PeerEmail);
	}

	private static MailgramPayload ValidPayload() => new()
	{
		Type = Constants.MailgramTypeMessage,
		Id = "id-1",
		Text = "Hello",
		Timestamp = DateTime.UtcNow
	};

	private static MimeMessage CreateMime(
		bool withProtocol,
		MailgramPayload? payload = null,
		string? rawBody = null,
		string? messageId = "msg-1",
		string? from = null,
		string? to = null)
	{
		var mime = new MimeMessage();
		mime.From.Add(MailboxAddress.Parse(from ?? PeerEmail));
		mime.To.Add(MailboxAddress.Parse(to ?? MyEmail));

		if (withProtocol)
		{
			mime.Headers[Constants.MailgramProtocolHeader] = Constants.MailgramProtocolValue;
		}

		if (messageId is not null)
		{
			mime.Headers[Constants.MailgramIdHeader] = messageId;
		}

		if (rawBody is not null)
		{
			mime.Body = new TextPart("plain") { Text = rawBody };
		}
		else if (payload is not null)
		{
			mime.Body = new TextPart("plain")
			{
				Text = JsonSerializer.Serialize(payload)
			};
		}

		return mime;
	}
}
