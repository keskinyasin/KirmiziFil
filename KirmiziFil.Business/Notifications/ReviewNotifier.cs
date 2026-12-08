using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Notifications;

public class ReviewNotifier : IReviewNotifier
{
    private readonly IPushNotificationService _push;
    private readonly UserManager<AppUser> _users;
    private readonly ILogger<ReviewNotifier> _logger;

    public ReviewNotifier(IPushNotificationService push, UserManager<AppUser> users, ILogger<ReviewNotifier> logger)
    {
        _push = push;
        _users = users;
        _logger = logger;
    }

    public static string KindSlug(ShareTarget target) => target switch
    {
        ShareTarget.Workshop => "atolyeler",
        ShareTarget.Event => "etkinlikler",
        _ => "blog"
    };

    private static string KindName(ShareTarget target) => target switch
    {
        ShareTarget.Workshop => "Atölye",
        ShareTarget.Event => "Etkinlik",
        _ => "Blog yazısı"
    };

    public async Task AfterContentSaveAsync(ShareTarget target, int id, string title, int? createdByUserId,
        ContentSaveAction action, string? reviewNote, ContentActorDto actor, bool wasPending)
    {
        await SafeAsync(async () =>
        {
            var kind = KindSlug(target);

            if (action == ContentSaveAction.SubmitForReview && !actor.IsAdmin)
            {
                await _push.SendToAdminsAsync(new PushPayloadDto(
                    $"Onay bekliyor · {KindName(target)}",
                    $"{await NameAsync(actor.UserId)}: {title}",
                    $"/admin/onay/{kind}/{id}",
                    $"review-{kind}-{id}"));
                return;
            }

            var decided = action is ContentSaveAction.Publish or ContentSaveAction.RequestChanges;

            if (actor.IsAdmin && decided && wasPending && createdByUserId is int editor && editor != actor.UserId)
            {
                var approved = action == ContentSaveAction.Publish;

                await _push.SendToUserAsync(editor, new PushPayloadDto(
                    approved ? "Onaylandı ✓" : "Düzeltme istendi",
                    approved ? $"{title} yayına girdi." : $"{title}: {Shorten(reviewNote)}",
                    $"/admin/{kind}/{id}",
                    $"decision-{kind}-{id}"));
            }
        });
    }

    public async Task ShareSubmittedAsync(ShareTarget target, int id, string title, int editorUserId)
    {
        await SafeAsync(async () =>
        {
            var kind = KindSlug(target);

            await _push.SendToAdminsAsync(new PushPayloadDto(
                "Onay bekliyor · Paylaşım",
                $"{await NameAsync(editorUserId)}: {title}",
                $"/admin/paylas/{kind}/{id}",
                $"review-share-{kind}-{id}"));
        });
    }

    public async Task ShareDecidedAsync(ShareTarget target, int id, string title, int? editorUserId, int actorUserId, bool approved, string? note)
    {
        if (editorUserId is not int editor || editor == actorUserId)
        {
            return;
        }

        await SafeAsync(async () =>
        {
            var kind = KindSlug(target);

            await _push.SendToUserAsync(editor, new PushPayloadDto(
                approved ? "Paylaşım onaylandı ✓" : "Paylaşımda düzeltme istendi",
                approved ? $"{title}: görselleri indirip paylaşabilirsin." : $"{title}: {Shorten(note)}",
                $"/admin/paylas/{kind}/{id}",
                $"decision-share-{kind}-{id}"));
        });
    }

    private async Task<string> NameAsync(int userId)
    {
        return (await _users.FindByIdAsync(userId.ToString()))?.DisplayName ?? "Bir editör";
    }

    private static string Shorten(string? text)
    {
        var value = (text ?? "").Trim();
        return value.Length <= 120 ? value : value[..117] + "…";
    }

    private async Task SafeAsync(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Onay bildirimi gönderilemedi.");
        }
    }
}
