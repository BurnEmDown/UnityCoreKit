using System.Threading.Tasks;
using UnityCoreKit.Runtime.Bootstrap;
using UnityEngine;

namespace UnityCoreKit.Runtime.Core.DefaultServices.Firebase
{
    /// <summary>
    /// Replaces the analytics, remote config and crash reporting stubs with
    /// Firebase implementations, once Firebase's dependency check succeeds.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Add this installer to the Loader's list <b>after</b> the core installer.
    /// </para>
    /// <para>
    /// <c>FIREBASE_INSTALLED</c> is defined automatically when the Firebase App package
    /// (<c>com.google.firebase.app</c>) is installed through the Package Manager. If you installed
    /// Firebase as a <c>.unitypackage</c>, add <c>FIREBASE_INSTALLED</c> to the project's
    /// Scripting Define Symbols yourself. Without it, this installer does nothing and the stubs stay active.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "FirebaseServiceInstaller", menuName = "UnityCoreKit/Installers/Firebase Services", order = 10)]
    public class FirebaseServiceInstaller : ServiceInstaller
    {
        /// <inheritdoc />
        public override void Install()
        {
            // Nothing to register synchronously: Firebase services are only registered in
            // InitializeAsync, after the dependency check succeeds. Until then, the stubs
            // registered by the core installer stay active.
        }

        /// <inheritdoc />
        public override Task InitializeAsync()
        {
            return FirebaseInitializer.InitializeAndOverrideServicesAsync();
        }
    }
}
