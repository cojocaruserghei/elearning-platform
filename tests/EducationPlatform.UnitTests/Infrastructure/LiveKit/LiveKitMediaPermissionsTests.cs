using EducationPlatform.Infrastructure.LiveKit;

namespace EducationPlatform.UnitTests.Infrastructure.LiveKit;

// 016 data-model.md "Observer token": one assertion per grant.
public sealed class LiveKitMediaPermissionsTests
{
    private readonly Guid classroomId = Guid.NewGuid();

    [Fact]
    public void CreateObserverGrants_IsHidden() =>
        Assert.True(LiveKitMediaPermissions.CreateObserverGrants(classroomId).Hidden);

    [Fact]
    public void CreateObserverGrants_CanSubscribe() =>
        Assert.True(LiveKitMediaPermissions.CreateObserverGrants(classroomId).CanSubscribe);

    [Fact]
    public void CreateObserverGrants_CannotPublish() =>
        Assert.False(LiveKitMediaPermissions.CreateObserverGrants(classroomId).CanPublish);

    [Fact]
    public void CreateObserverGrants_CannotPublishData() =>
        Assert.False(LiveKitMediaPermissions.CreateObserverGrants(classroomId).CanPublishData);

    [Fact]
    public void CreateObserverGrants_HasNoPublishSources() =>
        Assert.Empty(LiveKitMediaPermissions.CreateObserverGrants(classroomId).CanPublishSources);

    [Fact]
    public void CreateObserverGrants_IsNotARoomAdmin() =>
        Assert.False(LiveKitMediaPermissions.CreateObserverGrants(classroomId).RoomAdmin);

    [Fact]
    public void CreateObserverGrants_JoinsTheClassroomRoom()
    {
        var grants = LiveKitMediaPermissions.CreateObserverGrants(classroomId);

        Assert.True(grants.RoomJoin);
        Assert.Equal($"classroom-{classroomId:N}", grants.Room);
    }
}
