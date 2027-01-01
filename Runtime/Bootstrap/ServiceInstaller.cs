using System.Threading.Tasks;
using UnityEngine;

namespace UnityCoreKit.Runtime.Bootstrap
{
    /// <summary>
    /// Base class for a set of service registrations that the <see cref="Loader"/> runs at startup.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Installers let each layer (core, optional integrations such as Firebase, other kits,
    /// and the game itself) register its services without editing the <see cref="Loader"/>.
    /// </para>
    /// <para>
    /// The <see cref="Loader"/> runs installers in list order:
    /// </para>
    /// <list type="number">
    ///   <item><see cref="Install"/> is called on every installer, synchronously.</item>
    ///   <item><see cref="InitializeAsync"/> is then awaited on every installer, one at a time.</item>
    /// </list>
    /// <para>
    /// A service registered by a later installer replaces the same service type registered by an
    /// earlier one, so put the core installer first and more specific installers after it.
    /// </para>
    /// </remarks>
    public abstract class ServiceInstaller : ScriptableObject
    {
        /// <summary>
        /// Registers this installer's services in the service container.
        /// Keep this synchronous and fast; do slow or asynchronous work in <see cref="InitializeAsync"/>.
        /// </summary>
        public abstract void Install();

        /// <summary>
        /// Performs asynchronous initialization after all installers have run <see cref="Install"/>,
        /// such as SDK dependency checks or fetching remote data.
        /// </summary>
        /// <returns>
        /// A task that completes when initialization is done. The <see cref="Loader"/> stops waiting
        /// after its timeout and continues startup, so a slow service never blocks the game.
        /// </returns>
        public virtual Task InitializeAsync() => Task.CompletedTask;
    }
}
