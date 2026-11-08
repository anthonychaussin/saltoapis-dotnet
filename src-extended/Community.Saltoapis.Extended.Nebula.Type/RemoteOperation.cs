namespace Saltoapis.Nebula.Type
{
    /// <summary>
    /// Specifies a remote operation that an app key can perform on an access
    /// point via a mobile phone.
    /// </summary>
    public enum AppKeyRemoteOperation
    {
        /// <summary>
        /// Unspecified. This value is not allowed and will be rejected by the API.
        /// </summary>
        [OriginalName("APP_KEY_REMOTE_OPERATION_UNSPECIFIED")] Unspecified = 0,
        /// <summary>
        /// Remotely locks the access point.
        /// </summary>
        [OriginalName("APP_KEY_REMOTE_OPERATION_LOCK")] Lock = 1,
        /// <summary>
        /// Remotely unlocks the access point.
        /// </summary>
        [OriginalName("APP_KEY_REMOTE_OPERATION_UNLOCK")] Unlock = 2,
    }

}
