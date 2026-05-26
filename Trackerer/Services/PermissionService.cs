namespace Trackerer.Services;

public interface IPermissionService
{
    Task<bool> RequestCameraPermissionAsync();
    Task<bool> RequestStoragePermissionAsync();
    Task<bool> RequestMediaPermissionAsync();
}

public class PermissionService : IPermissionService
{
    public async Task<bool> RequestCameraPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();

        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.Camera>();
        }

        return status == PermissionStatus.Granted;
    }

    public async Task<bool> RequestStoragePermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.StorageRead>();

        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.StorageRead>();
        }

        return status == PermissionStatus.Granted;
    }

    public async Task<bool> RequestMediaPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Media>();

        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.Media>();
        }

        return status == PermissionStatus.Granted;
    }
}
