using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Hub7.Core.Services
{
    public interface IPluginHost
    {
        void RegisterSearchProvider(object provider);
    }

    public interface IHub7Plugin : IDisposable
    {
        string Name { get; }
        string Version { get; }
        string Description { get; }
        void Initialize(IPluginHost host);
    }

    public sealed class PluginManager
    {
        private readonly List<IHub7Plugin> plugins = new List<IHub7Plugin>();

        public IReadOnlyList<IHub7Plugin> Plugins
        {
            get { return plugins.AsReadOnly(); }
        }

        public void LoadAll(string directory, IPluginHost host)
        {
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            foreach (string path in Directory.GetFiles(directory, "*.dll"))
            {
                try
                {
                    Assembly assembly = Assembly.LoadFrom(path);
                    IEnumerable<Type> pluginTypes = assembly.GetTypes()
                        .Where(type => typeof(IHub7Plugin).IsAssignableFrom(type) &&
                                       !type.IsAbstract && type.IsClass);
                    foreach (Type pluginType in pluginTypes)
                    {
                        IHub7Plugin plugin = Activator.CreateInstance(pluginType) as IHub7Plugin;
                        if (plugin == null)
                        {
                            continue;
                        }
                        plugin.Initialize(host);
                        plugins.Add(plugin);
                    }
                }
                catch (Exception)
                {
                    // Ошибка конкретной DLL не должна блокировать загрузку остальных плагинов.
                }
            }
        }

        public void Reload(string directory, IPluginHost host)
        {
            DisposeAll();
            LoadAll(directory, host);
        }

        public void DisposeAll()
        {
            foreach (IHub7Plugin plugin in plugins)
            {
                try
                {
                    plugin.Dispose();
                }
                catch
                {
                }
            }
            plugins.Clear();
        }
    }
}
