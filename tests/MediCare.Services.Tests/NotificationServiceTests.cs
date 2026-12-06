using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Implementations;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Tests;

public class NotificationServiceTests
{
    [Fact]
    public async Task CreateAsync_SavesNotification_ThenPushesItToTheUser()
    {
        RecordingNotificationRepository repository = new();
        RecordingNotifier notifier = new();
        NotificationService service = new(repository, notifier);

        await service.CreateAsync(
            userId: 7,
            type: NotificationType.DoctorApplication,
            title: "New Doctor Application",
            message: "A doctor applied.",
            link: "/Admin/Doctors?status=Pending");

        Notification saved = Assert.Single(repository.Added);
        Assert.Equal(7, saved.UserId);
        Assert.Equal(NotificationType.DoctorApplication, saved.Type);
        Assert.Equal("New Doctor Application", saved.Title);
        Assert.Equal("A doctor applied.", saved.Message);
        Assert.Equal("/Admin/Doctors?status=Pending", saved.Link);
        Assert.False(saved.IsRead);

        (int userId, NotificationDto pushed) = Assert.Single(notifier.Sent);
        Assert.Equal(7, userId);
        Assert.Equal("New Doctor Application", pushed.Title);
        Assert.Equal("A doctor applied.", pushed.Message);
        Assert.Equal("DoctorApplication", pushed.Type);
        Assert.Equal("/Admin/Doctors?status=Pending", pushed.Link);
    }

    private sealed class RecordingNotificationRepository : INotificationRepository
    {
        public List<Notification> Added { get; } = new();

        public Task AddAsync(Notification notification)
        {
            notification.NotificationId = Added.Count + 1;
            Added.Add(notification);
            return Task.CompletedTask;
        }

        public Task<List<Notification>> GetListAsync(int userId, bool unreadOnly, int page, int pageSize)
        {
            return Task.FromResult(Added.Where(item => item.UserId == userId).ToList());
        }

        public Task<int> CountAsync(int userId, bool unreadOnly)
        {
            return Task.FromResult(Added.Count(item => item.UserId == userId));
        }

        public Task<Notification?> GetByIdAsync(int notificationId, int userId)
        {
            return Task.FromResult(
                Added.SingleOrDefault(item =>
                    item.NotificationId == notificationId && item.UserId == userId));
        }

        public Task SaveChangesAsync()
        {
            return Task.CompletedTask;
        }

        public Task MarkAllAsReadAsync(int userId)
        {
            foreach (Notification notification in Added.Where(item => item.UserId == userId))
            {
                notification.IsRead = true;
            }

            return Task.CompletedTask;
        }
    }

    private sealed class RecordingNotifier : IRealTimeNotifier
    {
        public List<(int UserId, NotificationDto Notification)> Sent { get; } = new();

        public Task SendAsync(int userId, NotificationDto notification)
        {
            Sent.Add((userId, notification));
            return Task.CompletedTask;
        }
    }
}
