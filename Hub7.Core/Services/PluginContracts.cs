using System;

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
        public void LoadAll(string directory, IPluginHost host)
        {
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }
        }
    }
}
