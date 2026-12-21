using Hub7.Core.Services;

namespace Hub7.Plugins.Sample
{
    public sealed class SamplePlugin : IHub7Plugin
    {
        public string Name { get { return "Пример плагина"; } }
        public string Version { get { return "1.0"; } }
        public string Description { get { return "Пример плагина Hub7."; } }

        public void Initialize(IPluginHost host)
        {
        }

        public void Dispose()
        {
        }
    }
}
