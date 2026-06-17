using MailMessenger.Client.Models;
using MailMessenger.Client.Services;

namespace MailMessenger.Client.Tests.Services;

public class LocalDbTests : IDisposable
{
	private readonly string dbPath;
	private readonly LocalDb db;

	public LocalDbTests()
	{
		dbPath = Path.Combine(Path.GetTempPath(), $"mailmessenger-test-{Guid.NewGuid():N}.db3");
		db = new LocalDb(dbPath);
	}

	public void Dispose()
	{
		GC.SuppressFinalize(this);
		if (File.Exists(dbPath))
		{
			try
			{
				File.Delete(dbPath);
			}
			catch
			{
				// ignore cleanup errors on Windows when file is still locked
			}
		}
	}

	[Fact]
	public async Task UpsertContactAsync_CreatesAndUpdatesContact()
	{
		await db.InitAsync();

		var created = await db.UpsertContactAsync("Friend@Yandex.RU", "Друг");
		var updated = await db.UpsertContactAsync("friend@yandex.ru", "Новый ник");

		Assert.Equal("friend@yandex.ru", created.Email);
		Assert.Equal("Друг", created.Nickname);
		Assert.Equal(created.Id, updated.Id);
		Assert.Equal("Новый ник", updated.Nickname);
	}

	[Fact]
	public async Task AddMessageAsync_StoresMessageAndUpdatesContact()
	{
		await db.InitAsync();
		await db.UpsertContactAsync("peer@test.ru", "Peer");

		var message = new ChatMessage
		{
			Id = "m-1",
			PeerEmail = "peer@test.ru",
			Text = "Hello",
			SentAt = DateTime.UtcNow,
			IsMine = false
		};

		await db.AddMessageAsync(message);

		var history = await db.GetHistoryAsync("peer@test.ru");
		var contacts = await db.GetContactsAsync();
		var contact = contacts.Single(c => c.Email == "peer@test.ru");

		Assert.Single(history);
		Assert.Equal("Hello", history[0].Text);
		Assert.Equal("Hello", contact.LastMessage);
		Assert.Equal(1, contact.UnreadCount);
	}

	[Fact]
	public async Task AddMessageAsync_DoesNotDuplicateMessages()
	{
		await db.InitAsync();

		var message = new ChatMessage
		{
			Id = "dup-1",
			PeerEmail = "a@b.ru",
			Text = "once",
			SentAt = DateTime.UtcNow,
			IsMine = true
		};

		await db.AddMessageAsync(message);
		await db.AddMessageAsync(message);

		Assert.True(await db.ExistsMessageAsync("dup-1"));
		Assert.Single(await db.GetHistoryAsync("a@b.ru"));
	}

	[Fact]
	public async Task ResetUnreadAsync_ClearsUnreadCount()
	{
		await db.InitAsync();
		await db.UpsertContactAsync("peer@test.ru");
		await db.AddMessageAsync(new ChatMessage
		{
			Id = "m-2",
			PeerEmail = "peer@test.ru",
			Text = "ping",
			SentAt = DateTime.UtcNow,
			IsMine = false
		});

		await db.ResetUnreadAsync("peer@test.ru");

		var contact = (await db.GetContactsAsync()).Single();
		Assert.Equal(0, contact.UnreadCount);
	}

	[Fact]
	public async Task GetContactsAsync_OrdersPinnedAndUnreadFirst()
	{
		await db.InitAsync();

		await db.UpsertContactAsync("z@test.ru", "Zed");
		await db.UpsertContactAsync("a@test.ru", "Amy");
		await db.AddMessageAsync(new ChatMessage
		{
			Id = "m-z",
			PeerEmail = "z@test.ru",
			Text = "z",
			SentAt = DateTime.UtcNow.AddMinutes(-5),
			IsMine = false
		});
		await db.AddMessageAsync(new ChatMessage
		{
			Id = "m-a",
			PeerEmail = "a@test.ru",
			Text = "a",
			SentAt = DateTime.UtcNow,
			IsMine = false
		});

		await db.SetPinnedAsync("z@test.ru", true);

		var contacts = await db.GetContactsAsync();

		Assert.Equal("z@test.ru", contacts[0].Email);
		Assert.True(contacts[0].IsPinned);
	}

	[Fact]
	public async Task DeleteChatAsync_RemovesMessagesAndContact()
	{
		await db.InitAsync();
		await db.UpsertContactAsync("gone@test.ru");
		await db.AddMessageAsync(new ChatMessage
		{
			Id = "m-del",
			PeerEmail = "gone@test.ru",
			Text = "bye",
			SentAt = DateTime.UtcNow,
			IsMine = true
		});
		await db.AddAttachmentAsync(new MessageAttachment
		{
			MessageId = "m-del",
			LocalPath = "/tmp/file.png",
			FileName = "file.png"
		});

		await db.DeleteChatAsync("gone@test.ru");

		Assert.Empty(await db.GetContactsAsync());
		Assert.Empty(await db.GetHistoryAsync("gone@test.ru"));
		Assert.Empty(await db.GetAttachmentsAsync("m-del"));
	}

	[Fact]
	public async Task LastSeenUid_PersistsValue()
	{
		await db.InitAsync();

		Assert.Equal(0, await db.GetLastSeenUidAsync());

		await db.SetLastSeenUidAsync(12345);

		Assert.Equal(12345, await db.GetLastSeenUidAsync());
	}

	[Fact]
	public async Task AvatarAndWallpaper_RoundTrip()
	{
		await db.InitAsync();

		await db.SetContactAvatarAsync("user@test.ru", "/avatars/user.png");
		await db.SetChatWallpaperAsync("user@test.ru", "/wallpapers/chat.png");

		Assert.Equal("/avatars/user.png", await db.GetContactAvatarAsync("user@test.ru"));
		Assert.Equal("/wallpapers/chat.png", await db.GetChatWallpaperAsync("user@test.ru"));

		await db.SetContactAvatarAsync("user@test.ru", null);
		await db.SetChatWallpaperAsync("user@test.ru", null);

		Assert.Null(await db.GetContactAvatarAsync("user@test.ru"));
		Assert.Null(await db.GetChatWallpaperAsync("user@test.ru"));
	}
}
