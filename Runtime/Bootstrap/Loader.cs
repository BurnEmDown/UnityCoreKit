using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Logger = UnityCoreKit.Runtime.Core.Utils.Logs.Logger;

namespace UnityCoreKit.Runtime.Bootstrap
{
    /// <summary>
    /// Bootstraps services on startup by running a list of <see cref="ServiceInstaller"/>s,
    /// and keeps itself alive until the first non-bootstrap scene is loaded.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Installers run in list order: first every installer's <see cref="ServiceInstaller.Install"/>,
    /// then every installer's <see cref="ServiceInstaller.InitializeAsync"/>, one at a time.
    /// Later installers override services registered by earlier ones.
    /// </para>
    /// <para>
    /// If no installers are assigned, a default <see cref="CoreServiceInstaller"/> is used,
    /// so the Loader works without any setup.
    /// </para>
    /// </remarks>
    public class Loader : MonoBehaviour
    {
        [Tooltip("Run in order. Later installers override services registered by earlier ones. " +
                 "If empty, a default CoreServiceInstaller is used.")]
        [SerializeField] private List<ServiceInstaller> installers = new();

        [Tooltip("Maximum seconds to wait for each installer's InitializeAsync before continuing startup.")]
        [Min(0f)]
        [SerializeField] private float initializeTimeoutSeconds = 10f;

        private readonly List<ServiceInstaller> activeInstallers = new();

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            SceneManager.sceneLoaded += OnSceneLoaded;

            InstallServices();

            // Kick off asynchronous initialization (e.g. SDK dependency checks)
            StartCoroutine(BootstrapCoroutine());
        }

        /// <summary>
        /// Runs <see cref="ServiceInstaller.Install"/> on every installer, in order.
        /// </summary>
        private void InstallServices()
        {
            activeInstallers.Clear();

            if (installers != null)
            {
                foreach (var installer in installers)
                {
                    if (installer != null)
                        activeInstallers.Add(installer);
                }
            }

            if (activeInstallers.Count == 0)
            {
                Logger.LogWarning("[Loader] No installers assigned. Using a default CoreServiceInstaller.");
                activeInstallers.Add(ScriptableObject.CreateInstance<CoreServiceInstaller>());
            }

            foreach (var installer in activeInstallers)
            {
                try
                {
                    installer.Install();
                }
                catch (Exception e)
                {
                    Logger.LogError($"[Loader] {GetInstallerName(installer)}.Install failed.");
                    Logger.LogException(e);
                }
            }
        }

        /// <summary>
        /// Awaits each installer's <see cref="ServiceInstaller.InitializeAsync"/> in order,
        /// with a timeout per installer, then calls <see cref="OnInitComplete"/>.
        /// </summary>
        private IEnumerator BootstrapCoroutine()
        {
            foreach (var installer in activeInstallers)
            {
                Task initTask;
                try
                {
                    initTask = installer.InitializeAsync() ?? Task.CompletedTask;
                }
                catch (Exception e)
                {
                    Logger.LogError($"[Loader] {GetInstallerName(installer)}.InitializeAsync failed.");
                    Logger.LogException(e);
                    continue;
                }

                float deadline = Time.realtimeSinceStartup + initializeTimeoutSeconds;
                while (!initTask.IsCompleted && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                if (!initTask.IsCompleted)
                {
                    Logger.LogWarning($"[Loader] {GetInstallerName(installer)} did not finish initializing " +
                                      $"within {initializeTimeoutSeconds}s. Continuing startup.");
                }
                else if (initTask.Exception != null)
                {
                    Logger.LogError($"[Loader] {GetInstallerName(installer)}.InitializeAsync failed.");
                    Logger.LogException(initTask.Exception);
                }
            }

            OnInitComplete();
        }

        /// <summary>
        /// Called once all installers have initialized (or timed out).
        /// Override to continue startup, e.g. by loading the first scene.
        /// </summary>
        public virtual void OnInitComplete()
        {
            // TODO: load your first scene here (if Loader lives in a dedicated bootstrap scene)
            // Example:
            // SceneManager.LoadScene("MainMenu");
        }

        private static string GetInstallerName(ServiceInstaller installer)
        {
            return string.IsNullOrEmpty(installer.name) ? installer.GetType().Name : installer.name;
        }

        private void OnSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
        {
            // If this is not the bootstrap scene (index 0), destroy Loader
            if (loadedScene.buildIndex != 0)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }
}
