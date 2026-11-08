namespace Saltoapis.Nebula.Type
{
    /// <summary>Holder for reflection information generated from salto/nebula/type/local_operation.proto</summary>
    public static partial class LocalOperationReflection
    {
        /// <summary>File descriptor for salto/nebula/type/local_operation.proto</summary>
        public static FileDescriptor Descriptor
        {
            get => descriptor;}

        private static FileDescriptor descriptor;

        static LocalOperationReflection()
        {
            byte[] descriptorData = System.Convert.FromBase64String(
                string.Concat(
                  "CidzYWx0by9uZWJ1bGEvdHlwZS9sb2NhbF9vcGVyYXRpb24ucHJvdG8SEXNh",
                  "bHRvLm5lYnVsYS50eXBlKqkBChRBcHBLZXlMb2NhbE9wZXJhdGlvbhInCiNB",
                  "UFBfS0VZX0xPQ0FMX09QRVJBVElPTl9VTlNQRUNJRklFRBAAEiIKHkFQUF9L",
                  "RVlfTE9DQUxfT1BFUkFUSU9OX1VOTE9DSxABEiAKHEFQUF9LRVlfTE9DQUxf",
                  "T1BFUkFUSU9OX0xPQ0sQAhIiCh5BUFBfS0VZX0xPQ0FMX09QRVJBVElPTl9P",
                  "RkZJQ0UQA0LcAQoZY29tLnNhbHRvYXBpcy5uZWJ1bGEudHlwZUITTG9jYWxP",
                  "cGVyYXRpb25Qcm90b1ABWlRnaXRodWIuY29tL3NhbHRvYXBpcy1pbnRlcm5h",
                  "bC9zYWx0b2FwaXMtZ28vbmVidWxhL3R5cGUvbG9jYWxvcGVyYXRpb247bG9j",
                  "YWxvcGVyYXRpb26qAhVTYWx0b2FwaXMuTmVidWxhLlR5cGXKAhVTYWx0b2Fw",
                  "aXNcTmVidWxhXFR5cGXiAiFHUEJNZXRhZGF0YVxTYWx0b2FwaXNcTmVidWxh",
                  "XFR5cGViBnByb3RvMw=="));
            descriptor = FileDescriptor.FromGeneratedCode(descriptorData,
                [],
                new GeneratedClrTypeInfo([typeof(AppKeyLocalOperation),], null, null));
        }
    }

}
