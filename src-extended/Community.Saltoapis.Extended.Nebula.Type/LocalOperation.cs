namespace Saltoapis.Nebula.Type
{
    /// <summary>
    /// Specifies a local operation that an app key can perform on an access
    /// point via a mobile phone.
    /// </summary>
    public enum AppKeyLocalOperation
    {
        /// <summary>
        /// Unspecified. This value is not allowed and will be rejected by the API.
        /// </summary>
        [OriginalName("APP_KEY_LOCAL_OPERATION_UNSPECIFIED")] Unspecified = 0,
        /// <summary>
        /// Locally unlocks the access point.
        /// </summary>
        [OriginalName("APP_KEY_LOCAL_OPERATION_UNLOCK")] Unlock = 1,
        /// <summary>
        /// Locally locks the access point.
        /// </summary>
        [OriginalName("APP_KEY_LOCAL_OPERATION_LOCK")] Lock = 2,
        /// <summary>
        /// Locally enables office mode on the access point.
        /// </summary>
        [OriginalName("APP_KEY_LOCAL_OPERATION_OFFICE")] Office = 3,
    }

}
