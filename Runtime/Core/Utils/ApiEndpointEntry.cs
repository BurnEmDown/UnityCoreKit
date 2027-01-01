using System;

namespace UnityCoreKit.Runtime.Core.Utils
{
    /// <summary>
    /// Inspector-friendly mapping from a logical API endpoint name to a path
    /// relative to the backend's base URL (Unity can't serialize dictionaries).
    /// </summary>
    [Serializable]
    public class ApiEndpointEntry
    {
        /// <summary>Logical endpoint name used in code, e.g. <c>"login"</c>.</summary>
        public string key;

        /// <summary>Path relative to the base URL, e.g. <c>"/auth/login"</c>.</summary>
        public string path;
    }
}
