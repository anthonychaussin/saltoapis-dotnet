namespace Saltoapis.Nebula.Type
{
    /// <summary>Holder for reflection information generated from salto/nebula/type/remote_operation.proto</summary>
    public static partial class RemoteOperationReflection
    {
        /// <summary>File descriptor for salto/nebula/type/remote_operation.proto</summary>
        public static FileDescriptor Descriptor
        {
            get => descriptor;}

        private static FileDescriptor descriptor;

        static RemoteOperationReflection()
        {
            byte[] descriptorData = System.Convert.FromBase64String(
                string.Concat(
                  "CihzYWx0by9uZWJ1bGEvdHlwZS9yZW1vdGVfb3BlcmF0aW9uLnByb3RvEhFz",
                  "YWx0by5uZWJ1bGEudHlwZSqJAQoVQXBwS2V5UmVtb3RlT3BlcmF0aW9uEigK",
                  "JEFQUF9LRVlfUkVNT1RFX09QRVJBVElPTl9VTlNQRUNJRklFRBAAEiEKHUFQ",
                  "UF9LRVlfUkVNT1RFX09QRVJBVElPTl9MT0NLEAESIwofQVBQX0tFWV9SRU1P",
                  "VEVfT1BFUkFUSU9OX1VOTE9DSxACQt8BChljb20uc2FsdG9hcGlzLm5lYnVs",
                  "YS50eXBlQhRSZW1vdGVPcGVyYXRpb25Qcm90b1ABWlZnaXRodWIuY29tL3Nh",
                  "bHRvYXBpcy1pbnRlcm5hbC9zYWx0b2FwaXMtZ28vbmVidWxhL3R5cGUvcmVt",
                  "b3Rlb3BlcmF0aW9uO3JlbW90ZW9wZXJhdGlvbqoCFVNhbHRvYXBpcy5OZWJ1",
                  "bGEuVHlwZcoCFVNhbHRvYXBpc1xOZWJ1bGFcVHlwZeICIUdQQk1ldGFkYXRh",
                  "XFNhbHRvYXBpc1xOZWJ1bGFcVHlwZWIGcHJvdG8z"));
            descriptor = FileDescriptor.FromGeneratedCode(descriptorData,
                [],
                new GeneratedClrTypeInfo([typeof(AppKeyRemoteOperation),], null, null));
        }
    }

}
