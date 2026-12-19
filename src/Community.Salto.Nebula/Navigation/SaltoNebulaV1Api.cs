using Community.Salto.Nebula.Resources;
using Saltoapis.Nebula.AccessRight.V1;
using Saltoapis.Nebula.File.V1;
using Saltoapis.Nebula.User.V1;

namespace Community.Salto.Nebula.Navigation;

public sealed class SaltoNebulaV1Api
{
    public SaltoNebulaV1Api(
        UserService.UserServiceClient users,
        FileService.FileServiceClient files,
        AccessRightService.AccessRightServiceClient accessRights,
        string parent)
    {
        Users = new UsersResource(users, parent);
        UserAccessRights = new UserAccessRightsResource(users, parent);
        Files = new FilesResource(files, parent);
        AccessRights = new AccessRightsResource(accessRights, parent);
    }

    public UsersResource Users { get; }

    public UserAccessRightsResource UserAccessRights { get; }

    public FilesResource Files { get; }

    public AccessRightsResource AccessRights { get; }
}