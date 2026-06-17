using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Security;
using MailMessenger.Client.Services;

namespace MailMessenger.Client.Tests.Services;

public class MailErrorMessagesTests
{
	[Fact]
	public void FromException_ReturnsMessage_ForInvalidOperationException()
	{
		var ex = new InvalidOperationException("Уже выполняется вход.");

		var message = MailErrorMessages.FromException(ex);

		Assert.Equal("Уже выполняется вход.", message);
	}

	[Fact]
	public void FromException_ReturnsMessage_ForArgumentException()
	{
		var ex = new ArgumentException("Укажите получателя.");

		var message = MailErrorMessages.FromException(ex);

		Assert.Equal("Укажите получателя.", message);
	}

	[Fact]
	public void FromException_ReturnsAuthMessage_ForAuthenticationException()
	{
		var message = MailErrorMessages.FromException(new AuthenticationException("bad creds"));

		Assert.Contains("Неверный email или пароль приложения", message);
		Assert.Contains("Яндекс ID", message);
	}

	[Fact]
	public void FromException_ReturnsProtocolMessage_ForImapProtocolException()
	{
		var message = MailErrorMessages.FromException(new ImapProtocolException("protocol error"));

		Assert.Equal("Ошибка протокола IMAP. Проверьте соединение и повторите попытку.", message);
	}

	[Fact]
	public void FromException_ReturnsNetworkMessage_ForIOException()
	{
		var message = MailErrorMessages.FromException(new IOException("network down"));

		Assert.Contains("Нет соединения с сервером Яндекса", message);
	}

	[Fact]
	public void FromException_ReturnsCancelledMessage_ForOperationCanceledException()
	{
		var message = MailErrorMessages.FromException(new OperationCanceledException());

		Assert.Equal("Операция отменена.", message);
	}

	[Fact]
	public void FromException_ReturnsGenericMessage_ForUnknownException()
	{
		var message = MailErrorMessages.FromException(new Exception("something weird"));

		Assert.Equal("Не удалось подключиться: something weird", message);
	}
}
